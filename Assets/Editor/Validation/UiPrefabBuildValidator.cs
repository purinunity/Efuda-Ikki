using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class UiPrefabBuildValidator : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        // Validate the source scene before Unity creates its export copy. The
        // export copy intentionally strips prefab-instance metadata.
        ValidateProjectOrThrow();
    }

    public static void ValidateProjectOrThrow()
    {
        foreach (string path in UiPrefabMigration.ScreenPrefabs.Values)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                throw new BuildFailedException("Missing UI screen prefab: " + path);
        }

        foreach (string path in new[] { GameSceneNavigation.MainScenePath, GameSceneNavigation.BattleGroundScenePath })
        {
            if (!EditorBuildSettings.scenes.Any(item => item.enabled && item.path == path))
                Fail("Required scene is not enabled in Build Settings: " + path);
            Scene scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try { ValidateSceneOrThrow(scene, true); }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        Debug.Log("UI authoring validation passed for both scenes.");
    }

    public static void ValidateSceneOrThrow(Scene scene, bool requireActiveRoots = true)
    {
        GameObject menu = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "MenuCanvas");
        GameObject game = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "GameCanvas");
        bool battleGround = scene.path == GameSceneNavigation.BattleGroundScenePath;
        if (game == null || game.GetComponent<CanvasGroup>() == null || game.GetComponent<GameplayUiReferences>() == null)
            Fail("GameCanvas or its reference aggregate is missing.");
        if (requireActiveRoots && !game.activeSelf) Fail("GameCanvas must remain active on disk.");
        if (battleGround) ValidateBattleGroundComposition(scene, game, menu);
        else
        {
            if (menu == null || menu.GetComponent<CanvasGroup>() == null || menu.GetComponent<MenuUiReferences>() == null)
                Fail("MenuCanvas or its reference aggregate is missing.");
            if (requireActiveRoots && !menu.activeSelf) Fail("MenuCanvas must remain active on disk.");
            UiRootCoordinator coordinator = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<UiRootCoordinator>(true)).SingleOrDefault();
            if (coordinator == null) Fail("UiRootCoordinator is missing.");
        }

        foreach (var item in UiPrefabMigration.ScreenPrefabs)
        {
            if (battleGround && item.Key.StartsWith("MenuCanvas/", StringComparison.Ordinal)) continue;
            GameObject instance = Find(scene, item.Key);
            if (instance == null) Fail("Missing screen instance: " + item.Key);
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance) != item.Value)
                Fail(item.Key + " is not connected to " + item.Value);
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(instance) > 0)
                Fail("Missing Script on " + item.Key);
        }

        var expected = new System.Collections.Generic.Dictionary<string, int>
        {
            { "Deck", 52 }, { "Common", 2 }, { "Trash", 52 },
            { "Player1", 5 }, { "Player2", 5 }, { "SpecialP1", 5 }, { "SpecialP2", 4 }
        };
        foreach (CardArea area in game.GetComponentsInChildren<CardArea>(true))
        {
            if (!expected.TryGetValue(area.name, out int count)) continue;
            SerializedProperty slots = new SerializedObject(area).FindProperty("layoutSlots");
            if (slots == null || slots.arraySize != count) Fail($"{area.name} requires {count} authored slots.");
            for (int i = 0; i < count; i++)
                if (slots.GetArrayElementAtIndex(i).objectReferenceValue == null) Fail($"{area.name} slot {i + 1} is missing.");
        }

        DiscardPreviewPanel preview = game.GetComponentsInChildren<DiscardPreviewPanel>(true).SingleOrDefault();
        ValidateObjectArray(preview, "previewSlots", 52);
        ShowdownCutInPopup showdown = game.GetComponentsInChildren<ShowdownCutInPopup>(true).SingleOrDefault();
        ValidateObjectArray(showdown, "playerRoleEffects", 11);
        ValidateObjectArray(showdown, "cpuRoleEffects", 11);

        int missing = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Sum(value => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(value.gameObject));
        if (missing != 0) Fail(scene.path + " contains " + missing + " missing script(s).");
        UiComponentMigration.ValidateScene(scene);
        NovemberUiAuthoring.ValidateScene(scene);
    }

    private static void ValidateBattleGroundComposition(Scene scene, GameObject game, GameObject menu)
    {
        Component[] components = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Component>(true)).Where(value => value != null).ToArray();
        if (menu != null || components.OfType<TitleUIManager>().Any() || components.OfType<UiRootCoordinator>().Any()
            || components.OfType<GameModeManager>().Any()) Fail("Menu components must not be copied into Battle Ground.");
        if (components.OfType<Camera>().Count() != 1 || components.OfType<AudioListener>().Count() != 1
            || components.OfType<UnityEngine.EventSystems.EventSystem>().Count() != 1)
            Fail("Battle Ground requires one Camera, AudioListener and EventSystem.");
        GameManager manager = components.OfType<GameManager>().SingleOrDefault();
        BattleGroundSceneEntry entry = components.OfType<BattleGroundSceneEntry>().SingleOrDefault();
        if (manager == null || entry == null) Fail("Battle Ground composition root is missing.");
        if (new SerializedObject(entry).FindProperty("gameManager").objectReferenceValue != manager)
            Fail("Battle Ground entry must reference its own GameManager.");
        SerializedObject data = new SerializedObject(manager);
        if (data.FindProperty("titleUIManager").objectReferenceValue != null
            || data.FindProperty("uiRootCoordinator").objectReferenceValue != null)
            Fail("Battle Ground must not reference the main scene's UI controllers.");
        CanvasGroup group = game.GetComponent<CanvasGroup>();
        if (group.alpha != 1f || !group.interactable || !group.blocksRaycasts)
            Fail("Battle Ground canvas must be visible and interactive on disk.");
        foreach (Component component in components)
        {
            SerializedProperty property = new SerializedObject(component).GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                UnityEngine.Object reference = property.objectReferenceValue;
                GameObject target = reference as GameObject;
                if (reference is Component referencedComponent) target = referencedComponent.gameObject;
                if (target != null && target.scene.IsValid() && target.scene != scene)
                    Fail(component.name + "." + property.propertyPath + " references another scene.");
            }
        }
    }

    private static void ValidateObjectArray(UnityEngine.Object target, string field, int count)
    {
        if (target == null) Fail(field + " owner is missing.");
        SerializedProperty property = new SerializedObject(target).FindProperty(field);
        if (property == null || property.arraySize != count) Fail(field + " must contain " + count + " entries.");
        for (int i = 0; i < count; i++)
            if (property.GetArrayElementAtIndex(i).objectReferenceValue == null) Fail(field + " contains a missing reference.");
    }

    private static GameObject Find(Scene scene, string path)
    {
        string[] names = path.Split('/');
        GameObject current = scene.GetRootGameObjects().FirstOrDefault(root => root.name == names[0]);
        for (int i = 1; current != null && i < names.Length; i++)
        {
            Transform child = current.transform.Find(names[i]);
            current = child != null ? child.gameObject : null;
        }
        return current;
    }

    private static void Fail(string message) => throw new BuildFailedException("UI authoring: " + message);
}
