using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EfudaIkki.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class DecemberRevisionTests
{
    private const string Art = "Assets/Sprite/production/title&cpu_lose/";
    private const string CardPath = "Assets/Prefabs/Cards/Card.prefab";
    private IProgressRepository original;

    [Test]
    public void TitleAndDefeatedOpponentsUseProvidedIllustrations()
    {
        var title = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Menu/Title.prefab").GetComponent<Image>();
        Assert.That(AssetDatabase.GetAssetPath(title.sprite), Is.EqualTo("Assets/Sprite/production/イラスト/タイトル絵.png"));
        Assert.That(title.preserveAspect, Is.True);
        Assert.That(title.color, Is.EqualTo(Color.white));
        var assets = AssetDatabase.LoadAssetAtPath<MatchResultVisualAssets>("Assets/Data/UI/MatchResultVisualAssets.asset");
        for (int level = 1; level <= 9; level++)
        {
            string name = level == 9 ? "ゲームマスター" : "CPU" + "①②③④⑤⑥⑦⑧"[level - 1];
            Assert.That(AssetDatabase.GetAssetPath(assets.GetCpuDefeatSprite(level, null)), Is.EqualTo(Art + name + ".png"));
        }
        Assert.That(assets.GetCpuDefeatSprite(0, title.sprite), Is.SameAs(title.sprite));
        Assert.That(assets.GetCpuDefeatSprite(10, title.sprite), Is.SameAs(title.sprite));
    }

    [Test]
    public void BattleGroundLabelsHaveLocalizedTextAndFonts()
    {
        var keys = new List<string>();
        foreach (var name in new[] { "Gameplay", "SurrenderConfirmation" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/UI/Game/{name}.prefab");
            foreach (var label in prefab.GetComponentsInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>(true))
            {
                var key = label.StringReference.TableEntryReference.Key;
                if (key == null || !key.StartsWith("bg_")) continue;
                keys.Add(key);
                Assert.That(label.GetComponent<LocalizeTmpFont>(), Is.Not.Null);
                Assert.That(label.OnUpdateString.GetPersistentTarget(0), Is.SameAs(label.GetComponent<TMPro.TMP_Text>()));
                Assert.That(label.OnUpdateString.GetPersistentMethodName(0), Is.EqualTo("set_text"));
            }
        }
        Assert.That(keys, Is.EquivalentTo(new[] { "bg_surrender", "bg_question", "bg_confirm", "bg_cancel" }));
        foreach (string code in new[] { "ja", "en", "ko", "zh-Hans" })
        {
            var table = AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>(
                $"Assets/Localization/UI_{code}.asset");
            foreach (var key in keys)
                Assert.That(table.GetEntry(key)?.LocalizedValue, Is.Not.Null.And.Not.Empty, code + key);
        }
    }

    private static T Find<T>() where T : Component => Object.FindObjectOfType<T>(true);

    [TestCase("ja", "jp")]
    [TestCase("en", "en")]
    [TestCase("ko", "kr")]
    [TestCase("zh-Hans", "zh-Han")]
    public void ShowdownTablesCoverBothSidesAndAllSpecialCards(string code, string folder)
    {
        var images = AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.AssetTable>(
            $"Assets/Localization/UIImages_{code}.asset");
        var strings = AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>(
            $"Assets/Localization/UI_{code}.asset");
        foreach (var side in new[] { "p", "c" })
        {
            var prefix = side == "p" ? "プレイヤー役" : "CPU役";
            for (int i = 1; i <= 11; ++i)
                Assert.That(AssetDatabase.GUIDToAssetPath(images.GetEntry(i + side).Guid),
                    Is.EqualTo($"Assets/Sprite/production/ui/cut_in/role/{prefix}{folder}/{i}.png"));
        }
        foreach (var key in new[] { "special", "勝", "負", "分", "次へ", "次_hover", "option_panel",
                     "surrender_button", "surrender_button_hover" })
            Assert.That(AssetDatabase.LoadAssetAtPath<Sprite>(
                AssetDatabase.GUIDToAssetPath(images.GetEntry(key).Guid)), Is.Not.Null, key);
        foreach (var card in SpecialCardCatalog.Entries)
            Assert.That(strings.GetEntry(card.DisplayName)?.LocalizedValue, Is.Not.Null.And.Not.Empty, card.DisplayName);
        foreach (var key in new[] { "special_call_player", "special_call_cpu" })
            Assert.That(strings.GetEntry(key)?.LocalizedValue, Does.Contain("{0}"), key);
    }

    [TestCase("Showdown", "Stage/NextButton", 0.5f, 0f)]
    [TestCase("MatchResult", "CpuDefeatScreen/NextButton", 1f, -20f)]
    public void NextButtonUsesSharedPrefabAndExpectedPosition(string panel, string path, float y, float offset)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/UI/Game/{panel}.prefab");
        var button = root.transform.Find(path).GetComponent<Button>();
        var rect = (RectTransform)button.transform;
        Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(button.gameObject),
            Is.EqualTo("Assets/Prefabs/UI/Components/NextButton.prefab"));
        Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(0, y)));
        Assert.That(rect.anchorMax, Is.EqualTo(rect.anchorMin));
        Assert.That(rect.pivot, Is.EqualTo(rect.anchorMin));
        Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(20, offset)));
        Assert.That(rect.sizeDelta, Is.EqualTo(new Vector2(200, 100)));
        Assert.That(button.GetComponent<LocalizeSprite>(), Is.Not.Null);
        Component owner = panel == "Showdown" ? (Component)root.GetComponent<ShowdownCutInPopup>()
            : root.GetComponent<MatchResultPanel>();
        Assert.That(new SerializedObject(owner).FindProperty("nextButton").objectReferenceValue, Is.SameAs(button));
    }

    private const string OriginalScene = "EfudaIkki.DecemberTests.Scene";

    private static void OpenMainScene()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorSceneManager.sceneCount != 1 || scene.isDirty)
            Assert.Ignore("Run with one clean scene to preserve the current Editor setup.");
        SessionState.SetString(OriginalScene, scene.path);
        EditorSceneManager.OpenScene(GameSceneNavigation.MainScenePath);
    }

    private void Unlock()
    {
        original = GameProgressStore.Repository;
        GameProgressStore.Repository = new MemoryProgress();
        GameProgressStore.UnlockAllProgress();
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        if (!Application.isPlaying) yield break;
        if (original != null) GameProgressStore.Repository = original;
        yield return new ExitPlayMode();
        var path = SessionState.GetString(OriginalScene, "");
        SessionState.EraseString(OriginalScene);
        if (string.IsNullOrEmpty(path)) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        else EditorSceneManager.OpenScene(path);
    }

    [UnityTest]
    public IEnumerator SelectionStaysInSyncOnReentry()
    {
        OpenMainScene();
        yield return new EnterPlayMode();
        Unlock();
        yield return null;
        var title = Find<TitleUIManager>();
        Assert.That(title.titleScreenPanel.GetComponent<Image>().sprite.name, Is.EqualTo("タイトル絵"));
        Find<TitleScreenPanel>().titleButton.onClick.Invoke();
        Assert.That(title.modeSelectPanel.gameObject.activeInHierarchy, Is.True);
        title.SelectIkkiMode();
        for (int visit = 1; visit <= 2; visit++)
        {
            title.SelectStage(0);
            yield return null;
            var panel = new SerializedObject(Find<SpecialCardSelectPanel>());
            var area = (LimitedSelectableCardArea)panel.FindProperty("selectionCardArea").objectReferenceValue;
            var selected = GameModeManager.GetGameModeData().SelectedSpecialCardDatas;
            Assert.That(selected, Is.Empty);
            var expected = new HashSet<CardData>();
            foreach (int index in new[] {0, 0, 0, 1, 2, 3, 4, 2, 4})
            {
                Card card = area.cardsInArea[index];
                if (!expected.Remove(card.CardData) && expected.Count < 4) expected.Add(card.CardData);
                card.GetComponent<Button>().onClick.Invoke();
                yield return null;
                string context = $"visit {visit}, card {index}";
                Assert.That(area.cardsInArea.Where(c => c.IsSelected).Select(c => c.CardData), Is.EquivalentTo(expected), context);
                Assert.That(selected, Is.EquivalentTo(expected), context);
                var counter = (TMPro.TMP_Text)panel.FindProperty("selectedCountText").objectReferenceValue;
                Assert.That(counter.text, Is.EqualTo(expected.Count + "/4"), context);
                var images = panel.FindProperty("selectedDisplayImages");
                var visible = Enumerable.Range(0, images.arraySize)
                    .Select(i => (Image)images.GetArrayElementAtIndex(i).objectReferenceValue)
                    .Where(image => image.color.a > 0).Select(image => image.sprite);
                Assert.That(visible, Is.EquivalentTo(expected.Select(data => data.Image)), context);
            }
            if (visit == 1) title.BackFromSpecialCardSelect();
            else
            {
                ((Button)panel.FindProperty("startGameButton").objectReferenceValue).onClick.Invoke();
                yield return null;
                Assert.That(Find<GameManager>().gameState.PlayerStates[0].SpecialCards.Select(c => c.CardData),
                    Is.EquivalentTo(expected));
                yield return VerifyNoSpecialCard(false);
            }
        }
    }

    [UnityTest]
    public IEnumerator BattleGroundStackEndsAtOrigin()
    {
        OpenMainScene();
        yield return new EnterPlayMode();
        Unlock();
        yield return null;
        Find<TitleUIManager>().SelectBattleGroundMode();
        for (int frame = 0; frame < 600 && !GameSceneNavigation.IsBattleGroundScene; frame++) yield return null;
        Assert.That(GameSceneNavigation.IsBattleGroundScene, Is.True);
        yield return null;
        yield return null;
        Assert.That(GameModeManager.GetGameModeData().Mode, Is.EqualTo(GameModeData.GameMode.BattleGroundMode));
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath);
        float ready = Time.realtimeSinceStartup + 10;
        var ui = Find<UIManager>();
        var player = (SpecialCardArea)ui.player1Special;
        var cpu = (SpecialCardArea)ui.player2Special;
        while (Time.realtimeSinceStartup < ready &&
               (player.cardsInArea.Count != 5 || player.cardsInArea.Any(c => !c.MoveComplete))) yield return null;
        Assert.That(player.cardsInArea.Count, Is.EqualTo(5));
        Assert.That(cpu.cardsInArea.Count, Is.EqualTo(4));
        AssertTop(player);
        AssertTop(cpu);
        yield return VerifyNoSpecialCard(true);
        foreach (string who in new[] {"player", "cpu"})
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/UI/Components/" + who + "_special_card_area.prefab"));
            var area = root.GetComponent<SpecialCardArea>();
            var cards = new List<Card>();
            for (int i = 0; i < area.LayoutSlots.Count; i++)
            {
                var card = Object.Instantiate(prefab, root.transform).GetComponent<Card>();
                card.SetCardData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/Data/Cards/Special/sp_no_use.asset"));
                cards.Add(card);
                area.SetCards(cards, 0);
                AssertTop(area);
                area.SetCardsBySpeed(cards, 1000, 1000);
                AssertTop(area);
                area.ResetSelectionTo(card);
                AssertTop(area);
            }
            area.ResetForNewMatch(true);
            area.SetCards(cards, 0);
            var top = area.cardsInArea.Last();
            area.ResetSelectionTo(top);
            top.GetComponent<Button>().onClick.Invoke();
            float stop = Time.realtimeSinceStartup + 2;
            while (Time.realtimeSinceStartup < stop && area.cardsInArea.Any(c => !c.MoveComplete)) yield return null;
            Assert.That(area.cardsInArea.Last(), Is.Not.SameAs(top));
            AssertTop(area);
            area.SetUsedCards(new[] {top});
            area.ResetForNewMatch(true);
            area.SetCardsBySpeed(cards, 1000, 1000);
            AssertTop(area);
            Object.Destroy(root);
        }
    }

    private static void AssertTop(SpecialCardArea area)
    {
        var slot = (RectTransform)area.cardsInArea.Last().transform.parent;
        Assert.That(slot.anchoredPosition, Is.EqualTo(Vector2.zero), area.name + " count " + area.cardsInArea.Count);
    }

    [UnityTest]
    public IEnumerator LocalizedSpritesMatchAllFourTables()
    {
        OpenMainScene();
        yield return new EnterPlayMode();
        Unlock();
        yield return LocalizationSettings.InitializationOperation;
        yield return null;
        var title = Find<TitleUIManager>();
        title.ShowStageSelect();
        var buttons = Find<StageSelectPanel>().stageButtons;
        Assert.That(buttons.Length, Is.EqualTo(9));
        var assets = AssetDatabase.LoadAssetAtPath<MatchResultVisualAssets>("Assets/Data/UI/MatchResultVisualAssets.asset");
        var result = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/UI/Game/MatchResult.prefab"), buttons[0].GetComponentInParent<Canvas>().rootCanvas.transform).GetComponent<MatchResultPanel>();
        var fields = new SerializedObject(result);
        var background = (Image)fields.FindProperty("resultBackground").objectReferenceValue;
        var cpu = (Image)fields.FindProperty("cpuCharacterImage").objectReferenceValue;
        result.SetCharacterSprites(null, assets.loseBackground);
        float deadline = Time.realtimeSinceStartup + 10;
        while (LanguageManager.RestoringSavedLanguage && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(LanguageManager.RestoringSavedLanguage, Is.False);
        var playerSpecial = (Image)fields.FindProperty("playerSpecialImage").objectReferenceValue;
        var cpuSpecial = (Image)fields.FindProperty("cpuSpecialImage").objectReferenceValue;
        var summary = (TMPro.TMP_Text)fields.FindProperty("summaryText").objectReferenceValue;
        var action = (TMPro.TMP_Text)fields.FindProperty("continueButtonText").objectReferenceValue;
        var normalNone = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/production/cards/special/no_special_card.png");
        var bgNone = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/production/battle_ground/cards/special/no_special_card.png");
        var originalAspect = cpu.preserveAspect;
        var originalLocale = LocalizationSettings.SelectedLocale;
        try
        {
            foreach (string code in new[] {"en", "ko", "zh-Hans", "ja"})
            {
                var locale = LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == code);
                LocalizationSettings.SelectedLocale = locale;
                var op = LocalizationSettings.AssetDatabase.GetTableAsync("UIImages", locale);
                yield return op;
                var table = op.Result;
                Sprite Expected(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(
                    AssetDatabase.GUIDToAssetPath(table.GetEntry(key).Guid));
                for (int i = 0; i < buttons.Length; i++)
                {
                    string key = "CPU" + (i + 1) + "_win";
                    var button = buttons[i];
                    yield return WaitForSprite(button.image, Expected(key), code + key);
                    var hover = Expected(key + "_hover");
                    Assert.That(hover, Is.Not.Null);
                    for (int frame = 0; frame < 180 && button.spriteState.highlightedSprite != hover; frame++)
                        yield return null;
                    Assert.That(button.spriteState.highlightedSprite, Is.SameAs(hover), code + key);
                    Assert.That(button.spriteState.pressedSprite, Is.SameAs(hover), code + key);
                    var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                    button.OnPointerEnter(pointer);
                    Assert.That(button.image.overrideSprite, Is.SameAs(hover), code + key);
                    button.OnPointerExit(pointer);
                    Assert.That(button.image.overrideSprite, Is.SameAs(Expected(key)), code + key);
                }
                foreach (bool won in new[] {true, false})
                {
                    var round = new MatchRoundResult(1, 0, 10, 100, 100, 10, 0,
                        playerSpecialCardSprite: won ? normalNone : bgNone,
                        cpuSpecialCardSprite: won ? bgNone : normalNone);
                    var show = result.Show(4, new[] { round }, won, null, streak: (2, 17));
                    Assert.That(show.MoveNext(), Is.True);
                    var next = (Button)fields.FindProperty("nextButton").objectReferenceValue;
                    var artwork = (Image)fields.FindProperty("defeatArtwork").objectReferenceValue;
                    Assert.That(next.isActiveAndEnabled, Is.EqualTo(won));
                    Assert.That(artwork.sprite, Is.SameAs(won ? assets.GetCpuDefeatSprite(4, null) : null));
                    if (won)
                    {
                        yield return null;
                        Assert.That(show.MoveNext(), Is.True);
                        yield return WaitForSprite(next.image, Expected("次へ"), code);
                        Assert.That(next.spriteState.highlightedSprite, Is.SameAs(Expected("次_hover")), code);
                        next.onClick.Invoke();
                        Assert.That(artwork.isActiveAndEnabled, Is.False);
                    }
                    yield return WaitForSprite(background, Expected(won ? "result_win" : "result_lose"), code);
                    Assert.That(cpu.sprite, Is.SameAs(won ? assets.GetCpuDefeatSprite(4, null) : assets.loseBackground));
                    Assert.That(cpu.preserveAspect, Is.EqualTo(won || originalAspect));
                    Canvas.ForceUpdateCanvases();
                    var uv = cpu.canvasRenderer.GetMesh().uv;
                    Assert.That(uv.Max(v => v.x) - uv.Min(v => v.x),
                        Is.EqualTo(won ? 1f / 3.5f : 1f).Within(0.001f), code);
                    yield return WaitForSprite(playerSpecial, Expected("no_special"), code);
                    yield return WaitForSprite(cpuSpecial, Expected("no_special"), code);
                    var ui = LocalizationSettings.StringDatabase.GetTableAsync("UI", locale);
                    yield return ui;
                    var label = ui.Result.GetEntry(won ? "bg_next" : "bg_menu").LocalizedValue;
                    var record = ui.Result.GetEntry("bg_summary").GetLocalizedString(2, 17);
                    float until = Time.realtimeSinceStartup + 5;
                    while (Time.realtimeSinceStartup < until && (summary.text != record || action.text != label))
                        yield return null;
                    Assert.That(action.text, Is.EqualTo(label), code);
                    Assert.That(summary.text, Is.EqualTo(record).And.Contains("17"), code);
                    LocalizeSprite.SetSource(cpuSpecial, assets.loseBackground);
                    Assert.That(cpuSpecial.overrideSprite, Is.SameAs(assets.loseBackground));
                    result.CancelDisplay();
                    Assert.That(cpu.preserveAspect, Is.EqualTo(originalAspect));
                    Assert.That(show.MoveNext(), Is.False);
                }
            }
        }
        finally
        {
            LocalizationSettings.SelectedLocale = originalLocale;
            Object.Destroy(result.gameObject);
        }
    }

    [UnityTest]
    public IEnumerator LocalizedHandNamesFitTheHudFrame()
    {
        OpenMainScene();
        yield return new EnterPlayMode();
        yield return LocalizationSettings.InitializationOperation;
        var role = Find<PlayerRole>().GetComponent<TMPro.TMP_Text>();
        var original = role.text;
        try
        {
            foreach (string code in new[] { "ja", "en", "ko", "zh-Hans" })
            {
                var locale = LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == code);
                var table = LocalizationSettings.StringDatabase.GetTableAsync("Roles", locale);
                yield return table;
                foreach (string key in HandRoleCatalog.GetDisplayNames())
                {
                    role.text = table.Result.GetEntry(key).GetLocalizedString();
                    role.ForceMeshUpdate(true);
                    string context = code + " " + role.text;
                    Assert.That(role.textInfo.lineCount, Is.EqualTo(1), context);
                    Assert.That(role.isTextOverflowing, Is.False, context);
                    // A larger size lets the descenders in Light and Keep touch the bottom border.
                    Assert.That(role.fontSize, Is.LessThanOrEqualTo(120f), context);
                    foreach (var character in role.textInfo.characterInfo.Take(role.textInfo.characterCount))
                    {
                        if (!char.IsWhiteSpace(character.character))
                            Assert.That(character.isVisible, Is.True, context);
                    }
                    // The white panel is narrower than the roof of the role_frame sprite.
                    float width = role.textBounds.size.x * role.rectTransform.localScale.x;
                    Assert.That(width, Is.InRange(0.01f, 7f), context);
                }
            }
        }
        finally
        {
            role.text = original;
        }
    }

    internal static IEnumerator VerifyNoSpecialCard(bool battleGround)
    {
        yield return LocalizationSettings.InitializationOperation;
        Assert.That(GameSceneNavigation.IsBattleGroundScene, Is.EqualTo(battleGround));
        var ui = Find<UIManager>();
        var stack = ui.player1Special.cardsInArea;
        var card = stack.Single(c => SpecialCardResolver.IsNoUseSpecialCard(c.CardData));
        Assert.That(ui.specialCards1.cardList, Does.Contain(card));
        Assert.That(card.gameObject.activeInHierarchy, Is.True);
        Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(CardPath).GetComponent<LocalizeSprite>(), Is.Null);
        var image = card.GetComponent<Image>();
        var source = battleGround
            ? AssetDatabase.LoadAssetAtPath<BattleGroundVisualAssets>("Assets/Resources/BattleGroundVisualAssets.asset").noSpecialCard
            : card.CardData.Image;
        Assert.That(LocalizeSprite.GetSource(image), Is.SameAs(source));
        Assert.That(LocalizeSprite.Owns(image, source), Is.True);
        var originalLocale = LocalizationSettings.SelectedLocale;
        try
        {
            foreach (string code in new[] {"en", "ko", "zh-Hans", "ja"})
            {
                var locale = LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == code);
                LocalizationSettings.SelectedLocale = locale;
                var op = LocalizationSettings.AssetDatabase.GetTableAsync("UIImages", locale);
                yield return op;
                var expected = AssetDatabase.LoadAssetAtPath<Sprite>(
                    AssetDatabase.GUIDToAssetPath(op.Result.GetEntry("no_special").Guid));
                yield return WaitForSprite(image, expected, code);
                Assert.That(image.overrideSprite, Is.SameAs(expected), code);
                foreach (var other in stack.Where(c => c != card))
                {
                    Assert.That(other.GetComponent<LocalizeSprite>(), Is.Null);
                    Assert.That(other.GetComponent<Image>().sprite, Is.SameAs(other.DisplayFaceSprite));
                }
                if (code == "en")
                {
                    card.gameObject.SetActive(false);
                    Assert.That(image.sprite, Is.SameAs(source));
                    card.gameObject.SetActive(true);
                    yield return WaitForSprite(image, expected, code);
                }
            }
        }
        finally
        {
            card.gameObject.SetActive(true);
            LocalizationSettings.SelectedLocale = originalLocale;
        }
    }

    private static IEnumerator WaitForSprite(Image image, Sprite expected, string description)
    {
        Assert.That(expected, Is.Not.Null, description);
        float deadline = Time.realtimeSinceStartup + 5;
        while (Time.realtimeSinceStartup < deadline && image.sprite != expected) yield return null;
        if (image.sprite != expected)
            Debug.Log($"Sprite mismatch {description} on {image.name} active={image.isActiveAndEnabled} source={AssetDatabase.GetAssetPath(LocalizeSprite.GetSource(image))} locale={LanguageManager.CurrentCode} restoring={LanguageManager.RestoringSavedLanguage}");
        Assert.That(image.sprite, Is.SameAs(expected), description);
    }

    private sealed class MemoryProgress : IProgressRepository
    {
        private readonly Dictionary<string, string> data = new Dictionary<string, string>();
        public string GetString(string key, string fallback) => data.TryGetValue(key, out var value) ? value : fallback;
        public int GetInt(string key, int fallback) => int.TryParse(GetString(key, ""), out int value) ? value : fallback;
        public void SetString(string key, string value) => data[key] = value;
        public void SetInt(string key, int value) => data[key] = value.ToString();
        public void Save() { }
    }
}
