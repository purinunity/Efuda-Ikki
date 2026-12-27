using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class EscOptionTests
{
    private const string PrefabPath = "Assets/Prefabs/UI/Game/EscOption.prefab";
    private const string LanguagePath = "Assets/Prefabs/UI/Menu/LanguageSelect.prefab";

    [Test]
    public void WindowMatchesTheLanguageSelectWindow()
    {
        var window = (RectTransform)Load(PrefabPath).transform.Find("Content/Window");
        var language = (RectTransform)Load(LanguagePath).transform.Find("Window");
        Assert.That(window.sizeDelta, Is.EqualTo(language.sizeDelta));
        Assert.That(window.localScale, Is.EqualTo(language.localScale));
        Assert.That(window.anchoredPosition, Is.EqualTo(language.anchoredPosition));
    }

    [Test]
    public void VolumeBarsAreFullyWired()
    {
        VolumeBar[] bars = Load(PrefabPath).GetComponentsInChildren<VolumeBar>(true);
        Assert.That(bars.Length, Is.EqualTo(2));
        for (int index = 0; index < bars.Length; index++)
        {
            var data = new SerializedObject(bars[index]);
            Assert.That(data.FindProperty("target").enumValueIndex, Is.EqualTo(index));
            Assert.That(data.FindProperty("minusButton").objectReferenceValue, Is.Not.Null);
            Assert.That(data.FindProperty("plusButton").objectReferenceValue, Is.Not.Null);
            SerializedProperty segments = data.FindProperty("segments");
            Assert.That(segments.arraySize, Is.EqualTo(GameSettings.MaxVolumeLevel));
            for (int i = 0; i < segments.arraySize; i++)
                Assert.That(segments.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null);
        }
    }

    [UnityTest]
    public IEnumerator OpensOnlyWhileGameplayIsVisibleAndSharesTheVolume()
    {
        EditorSceneManager.OpenScene(GameSceneNavigation.MainScenePath);
        yield return new EnterPlayMode();
        yield return null;

        var panel = Object.FindObjectOfType<EscOptionPanel>(true);
        var roots = Object.FindObjectOfType<UiRootCoordinator>(true);
        panel.Open();
        Assert.That(panel.IsOpen, Is.False, "Menu screens must not open the in-match options.");

        roots.ShowGameplay();
        panel.Open();
        Assert.That(panel.IsOpen, Is.True);

        int original = GameSettings.Instance.BgmLevel;
        try
        {
            GameSettings.Instance.SetBgmLevel(4);
            panel.Close();
            panel.Open();
            var data = new SerializedObject(panel.GetComponentsInChildren<VolumeBar>(true)[0]);
            var plus = (Button)data.FindProperty("plusButton").objectReferenceValue;
            var minus = (Button)data.FindProperty("minusButton").objectReferenceValue;
            plus.onClick.Invoke();
            Assert.That(GameSettings.Instance.BgmLevel, Is.EqualTo(5));
            // クリック後に「選択中」となってホバー画像が残らないこと
            Assert.That(plus.navigation.mode, Is.EqualTo(Navigation.Mode.None));
            Assert.That(minus.navigation.mode, Is.EqualTo(Navigation.Mode.None));
        }
        finally
        {
            GameSettings.Instance.SetBgmLevel(original);
        }

        roots.ShowMenu();
        yield return null;
        yield return null;
        Assert.That(panel.IsOpen, Is.False);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SurrenderReturnsToTheMenuAtOnceAndAnotherMatchCanStart()
    {
        EditorSceneManager.OpenScene(GameSceneNavigation.MainScenePath);
        yield return new EnterPlayMode();
        yield return null;

        var panel = Object.FindObjectOfType<EscOptionPanel>(true);
        var title = Object.FindObjectOfType<TitleUIManager>(true);
        var roots = Object.FindObjectOfType<UiRootCoordinator>(true);
        var result = Object.FindObjectOfType<MatchResultPanel>(true);
        var surrender = (Button)new SerializedObject(panel).FindProperty("surrenderButton").objectReferenceValue;
        Assert.That(surrender.gameObject.activeSelf, Is.False);

        for (int visit = 0; visit < 2; visit++)
        {
            title.SelectStage(0);
            title.StartGame();
            yield return null;
            Assert.That(roots.IsGameplayVisible, Is.True);

            panel.Open();
            Assert.That(EscOptionPanel.IsBlockingInput, Is.True);
            Assert.That(surrender.gameObject.activeInHierarchy, Is.True);
            surrender.onClick.Invoke();

            Assert.That(panel.IsOpen, Is.False);
            Assert.That(EscOptionPanel.IsBlockingInput, Is.False);
            Assert.That(roots.IsGameplayVisible, Is.False);
            Assert.That(title.modeSelectPanel.gameObject.activeInHierarchy, Is.True);
            Assert.That(result.gameObject.activeInHierarchy, Is.False);
            yield return null;
        }
        yield return new ExitPlayMode();
    }

    private static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);
}
