using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 対戦中に Esc キーで開閉する簡易オプション。
/// 音量の変更・保存はオプションメニューと同じ VolumeBar / GameSettings が行う。
/// Esc を受け取り続けるため、このオブジェクト自体は常にアクティブにし、content だけを表示・非表示にする。
/// 開いている間は後ろの操作を受け付けないが、対戦の進行は止めない。
/// </summary>
[DisallowMultipleComponent]
public sealed class EscOptionPanel : MonoBehaviour
{
    [Tooltip("表示・非表示を切り替える中身(後ろのクリックを防ぐ透明な板と、設定ウィンドウ)")]
    [SerializeField] private GameObject content;

    private CanvasGroup gameplayGroup;   // GameCanvas の表示状態。メニュー表示中は alpha が 0 になる
    private GameplayUiReferences references;

    public bool IsOpen => content != null && content.activeSelf;

    private void Awake()
    {
        gameplayGroup = GetComponentInParent<CanvasGroup>();
        references = GetComponentInParent<GameplayUiReferences>();
        if (content == null || gameplayGroup == null || references == null)
            Debug.LogError("EscOptionPanel: references are incomplete.", this);
        Close();
    }

    private void Update()
    {
        // 対戦画面が閉じられたら一緒に閉じる(次の対戦に開いたまま持ち越さない)
        if (IsOpen && !IsGameplayVisible)
        {
            Close();
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (content == null || !IsGameplayVisible || IsResultVisible) return;
        // 直前に押したボタンが、Enter / Space で後ろから反応しないようにする
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        content.SetActive(true);
    }

    public void Close()
    {
        if (content != null) content.SetActive(false);
    }

    private bool IsGameplayVisible =>
        gameplayGroup != null && gameplayGroup.alpha > 0.99f && gameplayGroup.interactable;

    private bool IsResultVisible =>
        references != null && references.MatchResultPanel != null &&
        references.MatchResultPanel.gameObject.activeInHierarchy;
}
