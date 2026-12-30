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
    private PresentationFrameMonitor presentationMonitor;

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
        presentationMonitor = new PresentationFrameMonitor();
        yield return null;

        Object.FindObjectOfType<TitleUIManager>(true).SelectBattleGroundMode();
        Assert.That(GameSceneNavigation.TryOpenBattleGround(), Is.False, "Double clicks must not queue another load.");
        yield return WaitForScene(GameSceneNavigation.BattleGroundScenePath);
        yield return WaitForRun();
        yield return presentationMonitor.WaitForVisible();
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
        presentationMonitor.ShowTooltip();
        ButtonProperty(result, "continueButton").onClick.Invoke();
        yield return WaitForScene(GameSceneNavigation.MainScenePath);
        yield return null;
        presentationMonitor.AssertHealthy();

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
        yield return presentationMonitor.WaitForVisible();
        AssertSceneRun(100, 100);
        Assert.That(GameModeManager.GetGameModeData().CurrentWinStreak, Is.Zero);
        Assert.That(presentationMonitor.LoadedScenes, Is.EqualTo(2));
    }

    [UnityTest]
    public IEnumerator LockedDedicatedScene_ReturnsToMainMenuWithoutUnlocking()
    {
        SaveSceneSetup();
        EditorSceneManager.OpenScene(GameSceneNavigation.MainScenePath, OpenSceneMode.Single);
        yield return new EnterPlayMode();
        UseMemoryProgress(false);
        presentationMonitor = new PresentationFrameMonitor();
        yield return null;
        Assert.That(GameSceneNavigation.TryOpenBattleGround(), Is.False);
        // Opening the scene directly must enforce the same unlock condition.
        yield return LoadSceneForTest(GameSceneNavigation.BattleGroundScenePath);
        yield return WaitForScene(GameSceneNavigation.MainScenePath);
        yield return null;
        Assert.That(GameProgressStore.IsBattleGroundUnlocked, Is.False);
        Assert.That(Object.FindObjectOfType<TitleUIManager>(true).modeSelectPanel.transform.parent.gameObject.activeSelf, Is.True);
        presentationMonitor.AssertHealthy();
        Assert.That(presentationMonitor.LoadedScenes, Is.EqualTo(1));
        Assert.That(presentationMonitor.VisibleSamples, Is.Zero, "A locked direct launch must never expose gameplay.");
    }

    [UnityTest]
    public IEnumerator DirectUnlockedScene_StartsAFreshRunAndVictoryStaysInDedicatedScene()
    {
        SaveSceneSetup();
        EditorSceneManager.OpenScene(GameSceneNavigation.MainScenePath, OpenSceneMode.Single);
        yield return new EnterPlayMode();
        UseMemoryProgress(true);
        presentationMonitor = new PresentationFrameMonitor();
        yield return null;
        // Create captured locals only after EnterPlayMode's domain reload.
        // Unity cannot restore the compiler-generated closure across that reload.
        yield return VerifyDirectUnlockedScene();
        yield return presentationMonitor.WaitForVisible();
        presentationMonitor.AssertHealthy();
    }

    [UnityTest]
    public IEnumerator CancelAndDisable_HideGameplayBeforeRestoringNormalTheme()
    {
        SaveSceneSetup();
        EditorSceneManager.OpenScene(GameSceneNavigation.MainScenePath, OpenSceneMode.Single);
        yield return new EnterPlayMode();
        UseMemoryProgress(true);
        presentationMonitor = new PresentationFrameMonitor();
        yield return VerifyCancellationAndDisable();
    }

    private IEnumerator VerifyCancellationAndDisable()
    {
        yield return LoadSceneForTest(GameSceneNavigation.BattleGroundScenePath);
        yield return WaitForRun();
        yield return presentationMonitor.WaitForVisible();
        GameManager manager = Object.FindObjectOfType<GameManager>(true);
        presentationMonitor.ShowTooltip();
        GameSessionFlow flow = SessionFlow(manager);
        var presentationField = typeof(GameSessionFlow).GetField("presentation",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.That(presentationField, Is.Not.Null);
        var views = (ISessionPresentation)presentationField.GetValue(flow);
        IEnumerator delayedCoinToss = views.CoinToss(0);
        flow.Cancel();
        Assert.That(delayedCoinToss.MoveNext(), Is.False,
            "A coin toss created before cancellation must not reopen gameplay on its first MoveNext.");
        presentationMonitor.AssertHiddenAndRestored();
        yield return null;
        yield return null;
        presentationMonitor.AssertHiddenAndRestored();

        // Reload a fresh run to exercise OnDisable independently of explicit cancellation.
        yield return LoadSceneForTest(GameSceneNavigation.BattleGroundScenePath);
        yield return WaitForRun();
        yield return presentationMonitor.WaitForVisible();
        manager = Object.FindObjectOfType<GameManager>(true);
        presentationMonitor.ShowTooltip();
        manager.enabled = false;
        presentationMonitor.AssertHiddenAndRestored();
        yield return null;
        yield return null;
        presentationMonitor.AssertHiddenAndRestored();
        Assert.That(presentationMonitor.LoadedScenes, Is.EqualTo(2));
    }

    private IEnumerator VerifyDirectUnlockedScene()
    {
        var stale = new GameModeData(GameModeData.GameMode.BattleGroundMode);
        stale.IncrementWinStreak();
        GameModeManager.SetGameModeData(stale);
        yield return LoadSceneForTest(GameSceneNavigation.BattleGroundScenePath);
        yield return WaitForRun();
        yield return presentationMonitor.WaitForVisible();
        AssertSceneRun(100, 100);
        Assert.That(GameModeManager.GetGameModeData().CurrentWinStreak, Is.Zero);

        // Inject only the completed-match outcome; real session, result and scene routing continue.
        int visibleBeforeVictory = presentationMonitor.VisibleSamples;
        GameManager manager = CompleteMatchAsVictory();
        yield return WaitFor(() => Object.FindObjectOfType<MatchResultPanel>(true).gameObject.activeInHierarchy);
        var panel = new SerializedObject(Object.FindObjectOfType<MatchResultPanel>(true));
        var next = ButtonProperty(panel, "nextButton");
        var proceed = ButtonProperty(panel, "continueButton");
        yield return WaitFor(() => next.isActiveAndEnabled && next.interactable);
        Assert.That(proceed.isActiveAndEnabled, Is.False);
        proceed.onClick.Invoke();
        yield return null;
        Assert.That(next.isActiveAndEnabled, Is.True);
        next.onClick.Invoke();
        Assert.That(proceed.isActiveAndEnabled, Is.True);
        proceed.onClick.Invoke();
        yield return WaitFor(() => manager.gameState.PlayerStates.Count == 2 && manager.gameState.PlayerStates[1].LifePoints == 115);
        AssertSceneRun(100, 115);
        Assert.That(GameProgressStore.BestBattleGroundStreak, Is.EqualTo(1));
        Assert.That(Object.FindObjectOfType<BattleGroundRewardPanel>(true).gameObject.activeInHierarchy, Is.False);
        yield return null;
        presentationMonitor.AssertHealthy();
        Assert.That(presentationMonitor.VisibleSamples, Is.GreaterThan(visibleBeforeVictory),
            "The next opponent must also reach a rendered Battle Ground frame.");
        yield return DecemberRevisionTests.VerifyNoSpecialCard(true);
    }

    [UnityTearDown]
    public IEnumerator RestoreState()
    {
        // Unsubscribe before ExitPlayMode's domain reload, including assertion failures.
        presentationMonitor?.Dispose();
        presentationMonitor = null;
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

    private static GameSessionFlow SessionFlow(GameManager manager)
    {
        var field = typeof(GameManager).GetField("sessionFlow",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null);
        var flow = (GameSessionFlow)field.GetValue(manager);
        Assert.That(flow, Is.Not.Null);
        return flow;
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

    // Observe actual Single scene loads before Start and every Canvas render boundary.
    // Store callback failures for the test coroutine instead of throwing into Unity's event loop.
    private sealed class PresentationFrameMonitor : IDisposable
    {
        private readonly BattleGroundVisualAssets assets = Resources.Load<BattleGroundVisualAssets>("BattleGroundVisualAssets");
        private GameplayUiReferences references;
        private CanvasGroup group;
        private UIManager ui;
        private GameManager manager;
        private CharacterManager characters;
        private GameObject ikkiView, streakView;
        private Sprite originalBackground, originalFrame;
        private string failure;
        private int currentVisibleSamples;

        public int LoadedScenes { get; private set; }
        public int VisibleSamples { get; private set; }

        public PresentationFrameMonitor()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            Canvas.willRenderCanvases += OnWillRenderCanvases;
        }

        public void Dispose()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Canvas.willRenderCanvases -= OnWillRenderCanvases;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != GameSceneNavigation.BattleGroundScenePath) return;
            Observe(() =>
            {
                Require(mode == LoadSceneMode.Single, "Expected a real Single scene load.");
                LoadedScenes++;
                currentVisibleSamples = 0;
                references = Components<GameplayUiReferences>(scene).Single();
                group = references.GetComponent<CanvasGroup>();
                ui = Components<UIManager>(scene).Single();
                manager = Components<GameManager>(scene).Single();
                characters = Components<CharacterManager>(scene).Single();
                var data = new SerializedObject(ui);
                ikkiView = (GameObject)data.FindProperty("ikkiRoundView").objectReferenceValue;
                streakView = (GameObject)data.FindProperty("battleGroundStreakView").objectReferenceValue;
                originalBackground = ui.BattleBackgroundImage.sprite;
                originalFrame = ui.RoundFrameImage.sprite;
                Require(assets != null, "Battle Ground visual assets are missing.");
                Require(group != null, "GameCanvas has no authored CanvasGroup.");
                RequireHidden(); // sceneLoaded runs after Awake, before the entry's delayed Start.
            });
        }

        private void OnWillRenderCanvases()
        {
            if (references == null) return;
            Observe(() =>
            {
                if (group.alpha == 0f)
                {
                    RequireHidden();
                    return;
                }
                Require(group.alpha == 1f && group.interactable && group.blocksRaycasts,
                    "Gameplay must be either fully hidden with input blocked or fully ready.");
                Require(ui.BattleBackgroundImage.sprite == assets.battleBackground,
                    "A visible frame exposed the normal battle background.");
                Require(ui.RoundFrameImage.sprite == assets.roundCounterFrame,
                    "A visible frame exposed the normal round frame.");
                Require(characters.GetPlayerSprite() == assets.playerCharacter,
                    "A visible frame exposed the normal player character.");
                int level = GameModeManager.GetGameModeData().CurrentLevel;
                Require(characters.GetCpuSprite() == assets.cpuCharacters[Mathf.Clamp(level - 1, 0, assets.cpuCharacters.Length - 1)],
                    "A visible frame exposed the normal CPU character.");
                Require(references.BattleGroundHud.gameObject.activeInHierarchy &&
                    !ikkiView.activeInHierarchy && streakView.activeInHierarchy,
                    "A visible frame exposed the normal mode HUD or hid the Battle Ground HUD.");
                Require(manager.gameState.PlayerStates.Count == 2 &&
                    manager.gameState.PlayerStates.All(player => player.SpecialCards.Count == 4),
                    "Gameplay became visible before its initial deal was ready.");
                if (currentVisibleSamples == 0)
                    Require(!ui.UIUpdateInProgress, "Gameplay became visible before the initial layout completed.");
                currentVisibleSamples++;
                VisibleSamples++;
            });
        }

        private void RequireHidden()
        {
            Require(group.alpha == 0f && !group.interactable && !group.blocksRaycasts,
                "Initialization or theme restoration exposed gameplay or accepted input.");
            Require(references.SpecialCardTooltip.GetComponent<CanvasGroup>().alpha == 0f,
                "A tooltip remained visible outside the hidden gameplay canvas.");
        }

        public IEnumerator WaitForVisible()
        {
            yield return WaitFor(() => currentVisibleSamples > 0 || failure != null);
            AssertHealthy();
            Assert.That(currentVisibleSamples, Is.GreaterThan(0), "No prepared gameplay frame was observed.");
        }

        public void ShowTooltip()
        {
            SpecialCardTooltip.Show(this, assets.noSpecialCard, new Vector2(400f, 400f));
            Assert.That(references.SpecialCardTooltip.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
        }

        public void AssertHiddenAndRestored()
        {
            Observe(RequireHidden);
            AssertHealthy();
            Assert.That(ui.BattleBackgroundImage.sprite, Is.SameAs(originalBackground));
            Assert.That(ui.RoundFrameImage.sprite, Is.SameAs(originalFrame));
            Assert.That(characters.GetPlayerSprite(), Is.SameAs(characters.PlayerSprite));
            Assert.That(characters.GetCpuSprite(), Is.SameAs(characters.CPUSprite[characters.CpuNumber]));
        }

        public void AssertHealthy() => Assert.That(failure, Is.Null, failure);

        private void Observe(Action observation)
        {
            if (failure != null) return;
            try { observation(); }
            catch (Exception exception) { failure = "Frame " + Time.frameCount + ": " + exception.Message; }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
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
