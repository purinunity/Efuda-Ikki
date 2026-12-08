using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

/// <summary>Renders the HUD through authored references; owns no match state.</summary>
internal sealed class GameplayHudView : IDisposable
{
    // 訳文を登録した String Table と、そのキー
    private const string TableName = "UI";
    private const string RoundKey = "round_label";   // 例: 第{0}局 / Round {0}
    private const string StreakKey = "streak_label"; // 例: {0}人抜き / {0} Wins

    private readonly MonoBehaviour owner;
    private readonly TextMeshProUGUI round, playerLife, cpuLife, streak;
    private readonly PlayerRole role;
    private readonly PlayerRemainTrashCount remaining;
    private readonly Image playerMarker, cpuMarker;
    private readonly GameObject ikkiView, streakView;

    // 最後に表示した数字(言語が切り替わったときの再表示に使う)
    private int lastRound = -1;
    private int lastWins = -1;

    public GameplayHudView(MonoBehaviour owner, TextMeshProUGUI round, PlayerRole role,
        TextMeshProUGUI playerLife, TextMeshProUGUI cpuLife, PlayerRemainTrashCount remaining,
        Image playerMarker, Image cpuMarker, GameObject ikkiView, GameObject streakView, TextMeshProUGUI streak)
    {
        this.owner = owner;
        this.round = round;
        this.role = role;
        this.playerLife = playerLife;
        this.cpuLife = cpuLife;
        this.remaining = remaining;
        this.playerMarker = playerMarker;
        this.cpuMarker = cpuMarker;
        this.ikkiView = ikkiView;
        this.streakView = streakView;
        this.streak = streak;

        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
    }

    /// <summary>不要になったとき(UIManager の破棄時)に呼ぶ</summary>
    public void Dispose()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    public void Render(GameUiSnapshot snapshot, bool battleGround, int wins, float duration)
    {
        SetMode(battleGround);
        if (battleGround) SetStreak(wins);
        else SetRound(snapshot.RoundNumber);
        playerLife.text = snapshot.PlayerLifePoints.ToString();
        cpuLife.text = snapshot.CpuLifePoints.ToString();
        role.SetRole(snapshot.PlayerRoleName, duration);
        remaining.UpdateRemainTrashCount(snapshot.RemainingTrashTurns);
    }

    public void SetMode(bool battleGround)
    {
        if (ikkiView != null) ikkiView.SetActive(!battleGround);
        if (streakView != null) streakView.SetActive(battleGround);
    }

    public void SetStreak(int wins)
    {
        wins = Mathf.Max(0, wins);
        lastWins = wins;
        if (streak != null) streak.text = Format(StreakKey, wins, wins + "人抜き");
    }

    public void SetParent(int parentIndex)
    {
        if (playerMarker == null || cpuMarker == null)
            Debug.LogError("UIManager: parent markers are not assigned in the scene.", owner);
        if (playerMarker != null) playerMarker.gameObject.SetActive(parentIndex == 0);
        if (cpuMarker != null) cpuMarker.gameObject.SetActive(parentIndex == 1);
    }

    private void SetRound(int roundNumber)
    {
        lastRound = roundNumber;
        if (round != null) round.text = Format(RoundKey, roundNumber, "第" + roundNumber + "局");
    }

    // 言語が切り替わったら、表示中の数字のまま文章だけ切り替える
    private void OnLocaleChanged(Locale locale)
    {
        if (lastRound >= 0) SetRound(lastRound);
        if (lastWins >= 0) SetStreak(lastWins);
    }

    // テーブルの訳文の {0} に数字を入れて返す。訳文がなければ日本語(fallback)を返す
    private static string Format(string key, int value, string fallback)
    {
        if (!LocalizationSettings.InitializationOperation.IsDone) return fallback;

        StringTable table = LocalizationSettings.StringDatabase.GetTable(TableName);
        StringTableEntry entry = table != null ? table.GetEntry(key) : null;
        if (entry == null || string.IsNullOrEmpty(entry.LocalizedValue)) return fallback;

        return entry.GetLocalizedString(value);
    }
}
