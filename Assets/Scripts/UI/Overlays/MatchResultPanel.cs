using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

public sealed class MatchRoundResult
{
    public int RoundNumber { get; }
    public int WinnerIndex { get; }
    public int Damage { get; }
    public int PlayerLifeBefore { get; }
    public int PlayerLifeAfter { get; }
    public int CpuLifeBefore { get; }
    public int CpuLifeAfter { get; }
    public string PlayerRoleName { get; }
    public int PlayerScore { get; }
    public string CpuRoleName { get; }
    public int CpuScore { get; }
    public IReadOnlyList<Sprite> PlayerHandSprites { get; }
    public IReadOnlyList<Sprite> CpuHandSprites { get; }
    public IReadOnlyList<Sprite> CommonCardSprites { get; }
    public Sprite PlayerSpecialCardSprite { get; }
    public Sprite CpuSpecialCardSprite { get; }

    public MatchRoundResult(
        int roundNumber,
        int winnerIndex,
        int damage,
        int playerLifeBefore,
        int playerLifeAfter,
        int cpuLifeBefore,
        int cpuLifeAfter,
        string playerRoleName = "なし",
        int playerScore = 0,
        string cpuRoleName = "なし",
        int cpuScore = 0,
        IReadOnlyList<Sprite> playerHandSprites = null,
        IReadOnlyList<Sprite> cpuHandSprites = null,
        IReadOnlyList<Sprite> commonCardSprites = null,
        Sprite playerSpecialCardSprite = null,
        Sprite cpuSpecialCardSprite = null)
    {
        RoundNumber = roundNumber;
        WinnerIndex = winnerIndex;
        Damage = damage;
        PlayerLifeBefore = playerLifeBefore;
        PlayerLifeAfter = playerLifeAfter;
        CpuLifeBefore = cpuLifeBefore;
        CpuLifeAfter = cpuLifeAfter;
        PlayerRoleName = playerRoleName ?? "なし";
        PlayerScore = Mathf.Max(0, playerScore);
        CpuRoleName = cpuRoleName ?? "なし";
        CpuScore = Mathf.Max(0, cpuScore);
        PlayerHandSprites = playerHandSprites ?? new Sprite[0];
        CpuHandSprites = cpuHandSprites ?? new Sprite[0];
        CommonCardSprites = commonCardSprites ?? new Sprite[0];
        PlayerSpecialCardSprite = playerSpecialCardSprite;
        CpuSpecialCardSprite = cpuSpecialCardSprite;
    }
}

/// <summary>
/// Displays match results using slots authored in latest.unity. Layout belongs
/// to the scene; runtime code changes content and visibility only.
/// </summary>
public sealed class MatchResultPanel : MonoBehaviour
{
    private static readonly Color BackdropColor = new Color(0.03f, 0.035f, 0.04f, 0.92f);
    private static readonly Color AccentColor = new Color(0.88f, 0.72f, 0.32f, 1f);

    [Header("Scene References")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI summaryText;
    [SerializeField] private Button continueButton;
    [SerializeField] private TextMeshProUGUI continueButtonText;
    [SerializeField] private Image resultBackground;
    [SerializeField] private MatchResultVisualAssets visualAssets;
    [SerializeField] private ShowdownCutInAssetSet sharedUiAssets;
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private TextMeshProUGUI playerRoleText;
    [SerializeField] private TextMeshProUGUI playerScoreText;
    [SerializeField] private TextMeshProUGUI cpuNameText;
    [SerializeField] private TextMeshProUGUI cpuRoleText;
    [SerializeField] private TextMeshProUGUI cpuScoreText;
    [SerializeField] private Image playerCharacterImage;
    [SerializeField] private Image cpuCharacterImage;
    [SerializeField] private List<Image> playerHandImages = new List<Image>();
    [SerializeField] private List<Image> cpuHandImages = new List<Image>();
    [SerializeField] private List<Image> playerCommonImages = new List<Image>();
    [SerializeField] private List<Image> cpuCommonImages = new List<Image>();
    [SerializeField] private Image playerSpecialImage;
    [SerializeField] private Image cpuSpecialImage;

    [SerializeField] private DefeatArtZoom defeatArtZoom;
    [SerializeField] private GameObject cpuDefeatScreen;
    [SerializeField] private Image defeatArtwork;
    [SerializeField] private Button nextButton;
    private LocalizedString streakLabel;
    private LocalizedString actionLabel;
    private Button subscribedContinueButton;
    private Sprite playerCharacterSprite;
    private Sprite cpuCharacterSprite;
    private bool? originalCpuAspect;
    private bool isWaiting;
    private bool initialized;
    private readonly LocalizedSprite background = new LocalizedSprite { TableReference = "UIImages" };
    private readonly LocalizedSprite selectCpu = new LocalizedSprite { TableReference = "UIImages", TableEntryReference = "select_cpu" };
    private readonly LocalizedSprite selectCpuHover = new LocalizedSprite { TableReference = "UIImages", TableEntryReference = "select_cpu_hover" };
    private LocalizeSprite backgroundPresentation, buttonPresentation;

    private void OnEnable()
    {
        WireContinueButton();
        if (nextButton != null) nextButton.onClick.AddListener(DismissDefeat);
    }

    private void OnDisable()
    {
        if (nextButton != null) nextButton.onClick.RemoveListener(DismissDefeat);
        if (cpuDefeatScreen != null) cpuDefeatScreen.SetActive(false);
        StopLocalization();
        UnwireContinueButton();
        if (originalCpuAspect.HasValue && cpuCharacterImage != null)
            cpuCharacterImage.preserveAspect = originalCpuAspect.Value;
        originalCpuAspect = null;
        defeatArtZoom?.SetZoom(1f);
        isWaiting = false;
    }

    private void OnDestroy() => UnwireContinueButton();

    public void SetCharacterSprites(Sprite playerSprite, Sprite cpuSprite)
    {
        playerCharacterSprite = playerSprite;
        cpuCharacterSprite = cpuSprite;
    }

    public IEnumerator Show(
        int cpuLevel,
        IReadOnlyList<MatchRoundResult> results,
        bool playerWon,
        string buttonLabel,
        string summaryOverride = null,
        (int current, int best)? streak = null)
    {
        Initialize();
        if (!initialized)
        {
            yield break;
        }

        Populate(cpuLevel, results, playerWon, buttonLabel, summaryOverride);
        if (streak.HasValue)
            ShowBattleGroundLabels(playerWon, streak.Value.current, streak.Value.best);
        defeatArtwork.sprite = playerWon ? visualAssets.GetCpuDefeatSprite(cpuLevel, null) : null;
        bool showDefeat = defeatArtwork.sprite != null;
        cpuDefeatScreen.SetActive(showDefeat);
        continueButton.gameObject.SetActive(!showDefeat);
        nextButton.interactable = false;
        gameObject.SetActive(true);
        isWaiting = true;
        if (showDefeat)
        {
            // Do not carry the cut-in's submit or pointer release into this screen.
            do { yield return null; }
            while (isWaiting && (Input.GetButton("Submit") || Input.GetMouseButton(0) || Input.touchCount > 0));
            if (!isWaiting) yield break;
            nextButton.interactable = true;
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        }
        else
        {
            continueButton.Select();
        }

        while (isWaiting)
        {
            if (cpuDefeatScreen.activeSelf && Input.GetButtonDown("Submit")) DismissDefeat();
            yield return null;
        }

        gameObject.SetActive(false);
    }

    public void CancelDisplay()
    {
        isWaiting = false;
        if (gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
    }

    private void Initialize()
    {
        if (initialized) return;
        if (!HasRequiredSceneReferences())
        {
            Debug.LogError("MatchResultPanel: scene references are incomplete.", this);
            return;
        }

        initialized = true;
        WireContinueButton();
    }

    private bool HasRequiredSceneReferences()
    {
        return panel != null && resultBackground != null && summaryText != null &&
               cpuDefeatScreen != null && defeatArtwork != null && nextButton != null &&
               visualAssets != null && sharedUiAssets != null &&
               continueButton != null && continueButtonText != null &&
               playerCharacterImage != null && cpuCharacterImage != null &&
               playerHandImages != null && playerHandImages.Count == 5 &&
               cpuHandImages != null && cpuHandImages.Count == 5 &&
               playerCommonImages != null && playerCommonImages.Count == 2 &&
               cpuCommonImages != null && cpuCommonImages.Count == 2 &&
               playerSpecialImage != null && cpuSpecialImage != null;
    }

    private void Populate(
        int cpuLevel,
        IReadOnlyList<MatchRoundResult> results,
        bool playerWon,
        string buttonLabel,
        string summaryOverride)
    {
        StopLocalization();
        var fallbackBackground = playerWon ? visualAssets.winBackground : visualAssets.loseBackground;
        LocalizeSprite.SetSource(resultBackground, fallbackBackground);
        resultBackground.color = fallbackBackground != null ? Color.white : BackdropColor;
        background.TableEntryReference = playerWon ? "result_win" : "result_lose";
        backgroundPresentation = LocalizeSprite.Present(resultBackground, background);

        summaryText.text = summaryOverride ?? string.Empty;
        summaryText.gameObject.SetActive(!string.IsNullOrEmpty(summaryText.text));

        continueButtonText.text = buttonLabel;
        ConfigureContinueButtonVisual(buttonLabel);

        MatchRoundResult playerBest = FindBestResult(results, true);
        MatchRoundResult cpuBest = FindBestResult(results, false);
        SetArtworkSprite(playerCharacterImage, playerCharacterSprite);
        Sprite defeat = playerWon ? visualAssets.GetCpuDefeatSprite(cpuLevel, null) : null;
        // The temporary illustrations are widescreen, while the portrait slot is square.
        originalCpuAspect ??= cpuCharacterImage.preserveAspect;
        cpuCharacterImage.preserveAspect = defeat != null || originalCpuAspect.Value;
        SetArtworkSprite(cpuCharacterImage, defeat != null ? defeat : cpuCharacterSprite);
        defeatArtZoom?.SetZoom(defeat == null ? 1f : cpuLevel == 9 ? 2f : 3.5f);
        PopulateCardRow(playerBest, true, playerHandImages, playerCommonImages, playerSpecialImage);
        PopulateCardRow(cpuBest, false, cpuHandImages, cpuCommonImages, cpuSpecialImage);
    }

    private void ConfigureContinueButtonVisual(string buttonLabel)
    {
        Image image = continueButton.GetComponent<Image>();
        bool characterSelect = !string.IsNullOrEmpty(buttonLabel) && buttonLabel.Contains("キャラクター選択");
        Sprite normal = characterSelect && sharedUiAssets != null ? sharedUiAssets.characterSelectButton : null;
        Sprite pressed = characterSelect && sharedUiAssets != null ? sharedUiAssets.characterSelectButtonPressed : null;

        if (image != null)
        {
            LocalizeSprite.SetSource(image, normal);
            image.color = normal != null ? Color.white : AccentColor;
            image.preserveAspect = normal != null;
        }

        SpriteState state = LocalizeSprite.GetState(continueButton);
        state.highlightedSprite = pressed;
        state.pressedSprite = pressed;
        state.selectedSprite = pressed;
        LocalizeSprite.SetState(continueButton, state);
        continueButton.transition = pressed != null
            ? Selectable.Transition.SpriteSwap
            : Selectable.Transition.ColorTint;
        continueButtonText.gameObject.SetActive(!characterSelect);
        if (characterSelect && image != null)
            buttonPresentation = LocalizeSprite.Present(image, selectCpu, selectCpuHover);
    }

    private void ShowBattleGroundLabels(bool won, int current, int best)
    {
        summaryText.gameObject.SetActive(true);
        SetSummary($"今回 {current}人抜き　最高 {best}人抜き");
        SetAction(won ? "次の対戦へ" : "メニューへ");
        streakLabel = new LocalizedString("UI", "bg_summary") { Arguments = new object[] { current, best } };
        actionLabel = new LocalizedString("UI", won ? "bg_next" : "bg_menu");
        streakLabel.StringChanged += SetSummary;
        actionLabel.StringChanged += SetAction;
    }

    private void SetSummary(string value) => summaryText.text = value;
    private void SetAction(string value) => continueButtonText.text = value;

    private void StopLocalization()
    {
        if (streakLabel != null) streakLabel.StringChanged -= SetSummary;
        if (actionLabel != null) actionLabel.StringChanged -= SetAction;
        streakLabel = actionLabel = null;
        if (backgroundPresentation != null) backgroundPresentation.EndPresentation();
        if (buttonPresentation != null) buttonPresentation.EndPresentation();
        backgroundPresentation = buttonPresentation = null;
    }

    private void WireContinueButton()
    {
        UnwireContinueButton();
        if (continueButton == null) return;
        subscribedContinueButton = continueButton;
        subscribedContinueButton.onClick.AddListener(HandleContinueClicked);
    }

    private void UnwireContinueButton()
    {
        if (subscribedContinueButton != null)
        {
            subscribedContinueButton.onClick.RemoveListener(HandleContinueClicked);
        }
        subscribedContinueButton = null;
    }

    private void DismissDefeat()
    {
        if (!isWaiting || !nextButton.interactable || !cpuDefeatScreen.activeSelf) return;
        cpuDefeatScreen.SetActive(false);
        continueButton.gameObject.SetActive(true);
        continueButton.Select();
    }

    private void HandleContinueClicked()
    {
        if (!cpuDefeatScreen.activeSelf) isWaiting = false;
    }

    private static void PopulateCardRow(
        MatchRoundResult result,
        bool player,
        IReadOnlyList<Image> handImages,
        IReadOnlyList<Image> commonImages,
        Image specialImage)
    {
        SetArtworkSprites(handImages, result != null
            ? (player ? result.PlayerHandSprites : result.CpuHandSprites)
            : null);
        SetArtworkSprites(commonImages, result != null ? result.CommonCardSprites : null);
        SetArtworkSprite(specialImage, result != null
            ? (player ? result.PlayerSpecialCardSprite : result.CpuSpecialCardSprite)
            : null);
    }

    private static void SetArtworkSprites(IReadOnlyList<Image> images, IReadOnlyList<Sprite> sprites)
    {
        if (images == null) return;
        for (int i = 0; i < images.Count; i++)
        {
            SetArtworkSprite(images[i], sprites != null && i < sprites.Count ? sprites[i] : null);
        }
    }

    private static void SetArtworkSprite(Image image, Sprite sprite)
    {
        if (image == null) return;
        LocalizeSprite.SetSource(image, sprite);
        image.color = sprite != null ? Color.white : Color.clear;
    }

    private static MatchRoundResult FindBestResult(IReadOnlyList<MatchRoundResult> results, bool player)
    {
        MatchRoundResult best = null;
        if (results == null) return null;
        foreach (MatchRoundResult result in results)
        {
            if (result == null) continue;
            int score = player ? result.PlayerScore : result.CpuScore;
            int bestScore = best == null ? -1 : player ? best.PlayerScore : best.CpuScore;
            if (score > bestScore) best = result;
        }
        return best;
    }

    private void OnValidate()
    {
        if (Application.isPlaying || !gameObject.scene.IsValid()) return;
        if (!HasRequiredSceneReferences())
        {
            Debug.LogWarning("MatchResultPanel: assign all fixed result slots in the Inspector.", this);
        }
    }
}
