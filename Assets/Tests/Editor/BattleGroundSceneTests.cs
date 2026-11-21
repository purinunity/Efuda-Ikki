using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EfudaIkki.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class BattleGroundSceneTests
{
    private const string SetupKey = "EfudaIkki.Tests.BattleGroundScene.Setup";
    private IProgressRepository originalRepository;

    [Serializable]
    private sealed class SetupState { public SetupEntry[] scenes; }
    [Serializable]
    private sealed class SetupEntry
    {
        public string path;
        public bool isLoaded, isActive, isSubScene;
    }

    [Test]
    public void DedicatedScene_IsSelfContainedUsesSharedPrefabsAndIsEnabledInBuild()
    {
        Scene scene = EditorSceneManager.OpenScene(GameSceneNavigation.BattleGroundScenePath, OpenSceneMode.Additive);
        try
        {
            Assert.DoesNotThrow(() => UiPrefabBuildValidator.ValidateSceneOrThrow(scene));
            GameManager manager = Components<GameManager>(scene).Single();
            var data = new SerializedObject(manager);
            Assert.That(data.FindProperty("titleUIManager").objectReferenceValue, Is.Null);
            Assert.That(data.FindProperty("uiRootCoordinator").objectReferenceValue, Is.Null);
            Assert.That(Components<TitleUIManager>(scene), Is.Empty);
            Assert.That(Components<UiRootCoordinator>(scene), Is.Empty);
            Assert.That(Components<GameModeManager>(scene), Is.Empty);
            Assert.That(Components<BattleGroundSceneEntry>(scene).Count(), Is.EqualTo(1));
            Assert.That(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path),
                Does.Contain(GameSceneNavigation.MainScenePath).And.Contain(GameSceneNavigation.BattleGroundScenePath));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [UnityTest]
    public IEnumerator SceneRoundTrip_SurrenderReturnsToMenuAndAnotherRunStartsFresh()
    {
        SaveSceneSetup();
        EditorSceneManager.OpenScene(GameSceneNavigation.MainScenePath, OpenSceneMode.Single);
        yield return new EnterPlayMode();
        UseMemoryProgress(true);
        yield return null;

        Object.FindObjectOfType<TitleUIManager>(true).SelectBattleGroundMode();
        Assert.That(GameSceneNavigation.TryOpenBattleGround(), Is.False, "Double clicks must not queue another load.");
        yield return WaitForScene(GameSceneNavigation.BattleGroundScenePath);
        yield return WaitForRun();
        AssertSceneRun(100, 100);
        int persistentModeCount = Object.FindObjectsOfType<GameModeManager>(true)
            .Count(m => m.gameObject.scene.name == "DontDestroyOnLoad");

        // Exercise the scene-authored confirmation buttons, including cancel.
        BattleGroundHud hud = Object.FindObjectOfType<BattleGroundHud>(true);
        var hudData = new SerializedObject(hud);
        ButtonProperty(hudData, "surrenderButton").onClick.Invoke();
        var confirmation = (GameObject)hudData.FindProperty("confirmationRoot").objectReferenceValue;
        Assert.That(confirmation.activeSelf, Is.True);
        ButtonProperty(hudData, "cancelButton").onClick.Invoke();
        Assert.That(confirmation.activeSelf, Is.False);
        ButtonProperty(hudData, "surrenderButton").onClick.Invoke();
        ButtonProperty(hudData, "confirmButton").onClick.Invoke();
        yield return WaitFor(() => Object.FindObjectOfType<MatchResultPanel>(true).gameObject.activeInHierarchy);
        var result = new SerializedObject(Object.FindObjectOfType<MatchResultPanel>(true));
        Assert.That(((TMPro.TextMeshProUGUI)result.FindProperty("summaryText").objectReferenceValue).text,
            Does.Contain("0人抜き"));
        ButtonProperty(result, "continueButton").onClick.Invoke();
        yield return WaitForScene(GameSceneNavigation.MainScenePath);
        yield return null;

        TitleUIManager title = Object.FindObjectOfType<TitleUIManager>(true);
        Assert.That(title.modeSelectPanel.transform.parent.gameObject.activeSelf, Is.True);
        Assert.That(title.titleScreenPanel.transform.parent.gameObject.activeSelf, Is.False);
        Assert.That(GameSceneNavigation.ConsumeMainMenuReturn(), Is.False, "Return intent must be consumed once.");
        Assert.That(Object.FindObjectOfType<UiRootCoordinator>(true).IsGameplayVisible, Is.False);
        Assert.That(Object.FindObjectsOfType<GameSettings>(true).Length, Is.EqualTo(1));
        Assert.That(Object.FindObjectsOfType<GameModeManager>(true)
            .Count(m => m.gameObject.scene.name == "DontDestroyOnLoad"), Is.EqualTo(persistentModeCount));

        title.SelectIkkiMode();
        Assert.That(GameModeManager.GetGameModeData().Mode, Is.EqualTo(GameModeData.GameMode.IkkiMode));
        Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameSceneNavigation.MainScenePath));
        title.SelectBattleGroundMode();
        yield return WaitForScene(GameSceneNavigation.BattleGroundScenePath);
        yield return WaitForRun();
        AssertSceneRun(100, 100);
        Assert.That(GameModeManager.GetGameModeData().CurrentWinStreak, Is.Zero);
    }

    [UnityTest]
    public IEnumerator LockedDedicatedScene_ReturnsToMainMenuWithoutUnlocking()
    {
        SaveSceneSetup();
        EditorSceneManager.OpenScene(GameSceneNavigation.MainScenePath, OpenSceneMode.Single);
        yield return new EnterPlayMode();
        UseMemoryProgress(false);
        yield return null;
        Assert.That(GameSceneNavigation.TryOpenBattleGround(), Is.False);
        // Opening the scene directly must enforce the same unlock condition.
        yield return LoadSceneForTest(GameSceneNavigation.BattleGroundScenePath);
        yield return WaitForScene(GameSceneNavigation.MainScenePath);
        yield return null;
        Assert.That(GameProgressStore.IsBattleGroundUnlocked, Is.False);
        Assert.That(Object.FindObjectOfType<TitleUIManager>(true).modeSelectPanel.transform.parent.gameObject.activeSelf, Is.True);
    }

    [UnityTest]
    public IEnumerator DirectUnlockedScene_StartsAFreshRunAndVictoryStaysInDedicatedScene()
    {
        SaveSceneSetup();
        EditorSceneManager.OpenScene(GameSceneNavigation.MainScenePath, OpenSceneMode.Single);
        yield return new EnterPlayMode();
        UseMemoryProgress(true);
        yield return null;
        // Create captured locals only after EnterPlayMode's domain reload.
        // Unity cannot restore the compiler-generated closure across that reload.
        yield return VerifyDirectUnlockedScene();
    }

    private static IEnumerator VerifyDirectUnlockedScene()
    {
        var stale = new GameModeData(GameModeData.GameMode.BattleGroundMode);
        stale.IncrementWinStreak();
        GameModeManager.SetGameModeData(stale);
        yield return LoadSceneForTest(GameSceneNavigation.BattleGroundScenePath);
        yield return WaitForRun();
        AssertSceneRun(100, 100);
        Assert.That(GameModeManager.GetGameModeData().CurrentWinStreak, Is.Zero);

        // Inject only the completed-match outcome; real session, result and scene routing continue.
        GameManager manager = CompleteMatchAsVictory();
        yield return WaitFor(() => Object.FindObjectOfType<MatchResultPanel>(true).gameObject.activeInHierarchy);
        ButtonProperty(new SerializedObject(Object.FindObjectOfType<MatchResultPanel>(true)), "continueButton").onClick.Invoke();
        yield return WaitFor(() => manager.gameState.PlayerStates.Count == 2 && manager.gameState.PlayerStates[1].LifePoints == 115);
        AssertSceneRun(63, 115);
        Assert.That(GameProgressStore.BestBattleGroundStreak, Is.EqualTo(1));
        Assert.That(Object.FindObjectOfType<BattleGroundRewardPanel>(true).gameObject.activeInHierarchy, Is.False);
    }

    [UnityTearDown]
    public IEnumerator RestoreState()
    {
        if (EditorApplication.isPlaying)
        {
            GameManager manager = Object.FindObjectOfType<GameManager>(true);
            if (manager != null) manager.enabled = false;
            if (originalRepository != null) GameProgressStore.Repository = originalRepository;
            yield return new ExitPlayMode();
        }
        string saved = SessionState.GetString(SetupKey, string.Empty);
        SessionState.EraseString(SetupKey);
        if (string.IsNullOrEmpty(saved)) yield break;
        SceneSetup[] setup = JsonUtility.FromJson<SetupState>(saved).scenes.Select(s => new SceneSetup
            { path = s.path, isLoaded = s.isLoaded, isActive = s.isActive, isSubScene = s.isSubScene }).ToArray();
        if (setup.Length > 0 && setup.All(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
        else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    private void UseMemoryProgress(bool unlocked)
    {
        originalRepository = GameProgressStore.Repository;
        GameProgressStore.Repository = new MemoryRepository();
        if (unlocked) GameProgressStore.UnlockAllProgress();
    }

    private static GameManager CompleteMatchAsVictory()
    {
        GameManager manager = Object.FindObjectOfType<GameManager>(true);
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        Assert.That(manager, Is.Not.Null, "Dedicated scene manager");
        var flowField = typeof(GameManager).GetField("sessionFlow", flags);
        Assert.That(flowField, Is.Not.Null, "Session composition field");
        var flow = (GameSessionFlow)flowField.GetValue(manager);
        Assert.That(flow, Is.Not.Null, "Started scene session");
        var matchField = typeof(GameSessionFlow).GetField("match", flags);
        Assert.That(matchField, Is.Not.Null, "Current match field");
        var match = (MatchFlow)matchField.GetValue(flow);
        Assert.That(match, Is.Not.Null, "Started scene match");
        manager.gameState.PlayerStates[0].SetLifePoints(63);
        match.Surrender();
        var winner = typeof(MatchFlow).GetField("<WinnerIndex>k__BackingField", flags);
        Assert.That(winner, Is.Not.Null, "Winner backing field");
        winner.SetValue(match, 0);
        return manager;
    }

    private static void SaveSceneSetup() => SessionState.SetString(SetupKey,
        JsonUtility.ToJson(new SetupState { scenes = EditorSceneManager.GetSceneManagerSetup().Select(s => new SetupEntry
            { path = s.path, isLoaded = s.isLoaded, isActive = s.isActive, isSubScene = s.isSubScene }).ToArray() }));

    private static IEnumerable<T> Components<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

    private static Button ButtonProperty(SerializedObject owner, string property) =>
        (Button)owner.FindProperty(property).objectReferenceValue;

    private static IEnumerator LoadSceneForTest(string path)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
        Assert.That(operation, Is.Not.Null);
        while (!operation.isDone) yield return null;
        yield return null;
    }
    private static IEnumerator WaitForScene(string path) => WaitFor(() => SceneManager.GetActiveScene().path == path && !GameSceneNavigation.IsLoading);

    private static IEnumerator WaitForRun() => WaitFor(() =>
        Object.FindObjectOfType<GameManager>(true)?.gameState.PlayerStates.Count == 2
        && Object.FindObjectOfType<GameManager>(true).gameState.PlayerStates.All(p => p.SpecialCards.Count == 4));

    private static IEnumerator WaitFor(Func<bool> condition)
    {
        float deadline = Time.realtimeSinceStartup + 30f;
        while (!condition())
        {
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Timed out waiting for scene/session state.");
            yield return null;
        }
    }

    private static void AssertSceneRun(int playerLife, int cpuLife)
    {
        Scene scene = SceneManager.GetActiveScene();
        Assert.That(scene.path, Is.EqualTo(GameSceneNavigation.BattleGroundScenePath));
        Assert.That(SceneManager.sceneCount, Is.EqualTo(1));
        Assert.That(Object.FindObjectsOfType<Camera>(true).Length, Is.EqualTo(1));
        Assert.That(Object.FindObjectsOfType<AudioListener>(true).Length, Is.EqualTo(1));
        Assert.That(Object.FindObjectsOfType<UnityEngine.EventSystems.EventSystem>(true).Length, Is.EqualTo(1));
        Assert.That(Object.FindObjectsOfType<GameSettings>(true).Length, Is.EqualTo(1));
        var states = Object.FindObjectOfType<GameManager>(true).gameState.PlayerStates;
        Assert.That(states.Select(p => p.LifePoints), Is.EqualTo(new[] { playerLife, cpuLife }));
        Assert.That(states.All(p => p.SpecialCards.Count == 4), Is.True);
    }

    private sealed class MemoryRepository : IProgressRepository
    {
        private readonly Dictionary<string, string> strings = new Dictionary<string, string>();
        private readonly Dictionary<string, int> ints = new Dictionary<string, int>();
        public string GetString(string key, string fallback) => strings.TryGetValue(key, out var value) ? value : fallback;
        public int GetInt(string key, int fallback) => ints.TryGetValue(key, out var value) ? value : fallback;
        public void SetString(string key, string value) => strings[key] = value;
        public void SetInt(string key, int value) => ints[key] = value;
        public void Save() { }
    }
}
