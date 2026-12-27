using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Serialized Unity composition root for a game session.
/// Runtime orchestration lives in GameSessionFlow.
/// </summary>
public class GameManager : MonoBehaviour
{
    public GameState gameState = new GameState();

    [Header("Card Decks")]
    [SerializeField] private Cards allCards;

    [Header("Controllers")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private CPUController cpuController;

    [Header("UI")]
    [SerializeField] private UIManager uiManager;
    [SerializeField] private ShowdownCutInPopup showdownCutInPopup;
    [SerializeField] private MatchResultPanel matchResultPanel;
    [SerializeField] private TitleUIManager titleUIManager;
    [SerializeField] private CharacterManager characterManager;
    [SerializeField] private GameplayUiReferences gameplayUiReferences;
    [SerializeField] private UiRootCoordinator uiRootCoordinator;

    [Header("Special Card Decks")]
    [SerializeField] private Cards specialCardsDeck1;
    [SerializeField] private Cards specialCardsDeck2;

    [Header("CPU Character Settings")]
    [Tooltip("Legacy fallback count. CPU mode progression now uses CpuLevelCatalog.")]
    [SerializeField] private int cpuSpecialCardCount = 4;
    [Tooltip("Per-character CPU difficulty settings. Character Index matches CPU level - 1.")]
    [SerializeField] private List<CpuCharacterSettings> cpuCharacterSettings =
        new List<CpuCharacterSettings>();

    private GameSessionFlow sessionFlow;
    private GameState sessionGameState;
    private Coroutine sessionCoroutine;
    private BattleGroundHud battleGroundHud;
    private EscOptionPanel escOptionPanel;

    private void Start()
    {
        EnsureSessionFlow();
    }

    public void StartGameWithMode(GameModeData modeData)
    {
        uiRootCoordinator?.ShowGameplay();
        EnsureSessionFlow();
        if (!sessionFlow.TryStart(modeData, out IEnumerator routine))
        {
            return;
        }

        battleGroundHud = gameplayUiReferences != null
            ? gameplayUiReferences.BattleGroundHud
            : null;
        if (battleGroundHud == null)
        {
            Debug.LogError("GameManager: BattleGroundHud is not assigned in GameplayUiReferences.", this);
        }
        battleGroundHud?.Configure(
            modeData.Mode == GameModeData.GameMode.BattleGroundMode,
            RequestBattleGroundSurrender);

        // 簡易オプション(Esc)の降参ボタンは、今は通常対戦だけに出す。
        // バトルグラウンドも一本化するときは、この条件を外して常に RequestSurrender を渡す。
        escOptionPanel = gameplayUiReferences != null ? gameplayUiReferences.EscOptionPanel : null;
        if (escOptionPanel != null)
        {
            if (modeData.Mode == GameModeData.GameMode.IkkiMode) escOptionPanel.Configure(RequestSurrender);
            else escOptionPanel.Configure(null);
        }

        sessionCoroutine = StartCoroutine(RunSession(routine));
    }

    private IEnumerator RunSession(IEnumerator routine)
    {
        yield return routine;
        sessionCoroutine = null;
        battleGroundHud?.Configure(false, null);
        if (escOptionPanel != null) escOptionPanel.Configure(null);
    }

    /// <summary>
    /// 簡易オプション(Esc)からの降参。確認画面も結果画面も出さず、すぐにメニューへ戻る。
    /// </summary>
    public void RequestSurrender()
    {
        if (sessionFlow == null || !sessionFlow.IsRunning) return;

        // 先に対戦の進行を止める(止めずに残すと、次に始めた対戦の後片付けをしてしまう)
        if (sessionCoroutine != null)
        {
            StopCoroutine(sessionCoroutine);
            sessionCoroutine = null;
        }
        if (battleGroundHud != null) battleGroundHud.Configure(false, null);
        if (escOptionPanel != null) escOptionPanel.Configure(null);

        // 開いたままの一覧を、次の対戦に持ち越さない
        if (gameplayUiReferences != null)
        {
            if (gameplayUiReferences.RoleListPanel != null) gameplayUiReferences.RoleListPanel.Close();
            if (gameplayUiReferences.DiscardPreviewPanel != null) gameplayUiReferences.DiscardPreviewPanel.Close();
        }

        sessionFlow.AbandonToMainMenu();
    }

    public void RequestBattleGroundSurrender()
    {
        sessionFlow?.RequestBattleGroundSurrender();
    }

    private void EnsureSessionFlow()
    {
        if (gameState == null)
        {
            gameState = new GameState();
        }

        if (sessionFlow != null && ReferenceEquals(sessionGameState, gameState))
        {
            return;
        }

        if (sessionCoroutine != null)
        {
            StopCoroutine(sessionCoroutine);
            sessionCoroutine = null;
        }

        sessionFlow?.Cancel();
        sessionGameState = gameState;
        sessionFlow = new GameSessionFlow(
            this,
            gameState,
            allCards,
            playerController,
            cpuController,
            uiManager,
            characterManager,
            specialCardsDeck1,
            specialCardsDeck2,
            cpuSpecialCardCount,
            cpuCharacterSettings,
            showdownCutInPopup,
            matchResultPanel,
            titleUIManager,
            popup => showdownCutInPopup = popup,
            panel => matchResultPanel = panel,
            gameplayUiReferences: gameplayUiReferences);
    }

    private void OnDisable()
    {
        sessionFlow?.Cancel();
        // Unity objects can keep a managed reference after their native object
        // has been destroyed during player shutdown. Use Unity's null check.
        if (battleGroundHud != null)
        {
            battleGroundHud.Configure(false, null);
        }
        if (escOptionPanel != null) escOptionPanel.Configure(null);
        if (sessionCoroutine != null)
        {
            StopCoroutine(sessionCoroutine);
            sessionCoroutine = null;
        }
    }
}
