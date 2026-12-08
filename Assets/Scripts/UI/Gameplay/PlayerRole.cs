using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

// プレイヤーの現在の役を表示するクラス(多言語対応版)
// 呼び出し側からは従来どおり日本語の役名が渡される。
// その日本語の役名を String Table のキーとして使い、選択中の言語の訳文に変換して表示する。
public class PlayerRole : MonoBehaviour
{
    [Tooltip("役名の訳文を登録した String Table Collection の名前")]
    [SerializeField] private string roleTableName = "Roles";

    private TextMeshProUGUI roleText; // 役表示用テキストコンポーネント
    private Coroutine rouletteCoroutine;
    // 演出中かどうか（外部から待機に使える）
    public bool IsAnimating => rouletteCoroutine != null;

    // ルーレットで表示する候補役一覧（日本語の表示名 = テーブルのキー）
    private static readonly string[] RoleCandidateKeys = HandRoleCatalog.GetDisplayNames();

    // 現在の役(翻訳前の日本語名)。言語が切り替わったときの再表示に使う
    private string currentRoleKey = string.Empty;

    // 初期化処理：必要なコンポーネント参照を取得する
    private void Awake()
    {
        EnsureText();
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        StartCoroutine(RefreshWhenLocalizationReady());
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    // SetRole: 名前を即時表示するか、duration>0でルーレット演出を行って最終的に正しい役を表示する
    // name には日本語の役名(テーブルのキー)を渡す
    internal void SetRole(string name, float duration = 0f)
    {
        EnsureText();

        string finalKey = name ?? string.Empty;

        // 役が変わっておらず演出中でもなければ、演出せずに表示だけ整える
        if (currentRoleKey == finalKey && rouletteCoroutine == null)
        {
            roleText.text = Translate(finalKey);
            return;
        }

        currentRoleKey = finalKey;

        // 空文字、または即時表示の指定なら演出しない
        if (string.IsNullOrEmpty(finalKey) || duration <= 0f)
        {
            StopRouletteIfRunning();
            roleText.text = Translate(finalKey);
            return;
        }

        // 既に演出中なら停止して再開
        StopRouletteIfRunning();
        rouletteCoroutine = StartCoroutine(RoleRoulette(finalKey, duration));
    }

    private void EnsureText()
    {
        if (roleText == null)
        {
            roleText = GetComponent<TextMeshProUGUI>();
        }
    }

    // 日本語の役名を、選択中の言語の役名に変換する。
    // 訳文が見つからない場合は、渡された日本語名をそのまま返す。
    private string Translate(string key)
    {
        if (string.IsNullOrEmpty(key)) return string.Empty;
        if (!LocalizationSettings.InitializationOperation.IsDone) return key;

        StringTable table = LocalizationSettings.StringDatabase.GetTable(roleTableName);
        StringTableEntry entry = table != null ? table.GetEntry(key) : null;
        if (entry == null || string.IsNullOrEmpty(entry.LocalizedValue)) return key;

        return entry.GetLocalizedString();
    }

    // Localization の準備ができたら、現在の役を選択中の言語で表示し直す
    private IEnumerator RefreshWhenLocalizationReady()
    {
        yield return LocalizationSettings.InitializationOperation;
        if (rouletteCoroutine == null && !string.IsNullOrEmpty(currentRoleKey))
        {
            roleText.text = Translate(currentRoleKey);
        }
    }

    // 言語が切り替わったら、表示中の役をその言語で表示し直す(演出中は演出の最後に反映される)
    private void OnLocaleChanged(Locale locale)
    {
        if (rouletteCoroutine == null && roleText != null)
        {
            roleText.text = Translate(currentRoleKey);
        }
    }

    // ルーレット演出が実行中であれば停止させ、状態をクリアする
    private void StopRouletteIfRunning()
    {
        if (rouletteCoroutine != null)
        {
            StopCoroutine(rouletteCoroutine);
            rouletteCoroutine = null;
        }
    }

    // ルーレット演出コルーチン：候補をランダムに表示し、指定時間の経過後に最終的な役を表示する
    private IEnumerator RoleRoulette(string finalKey, float duration)
    {
        float elapsed = 0f;
        // ルーレットは徐々に高速化して最後に停止
        while (elapsed < duration)
        {
            string candidateKey = RoleCandidateKeys[Random.Range(0, RoleCandidateKeys.Length)];
            roleText.text = Translate(candidateKey);

            // 高速化する間隔（開始はやや遅め、終了に向けて短くする）
            float t = Mathf.Clamp01(elapsed / duration);
            float interval = Mathf.Lerp(0.15f, 0.03f, t);

            yield return new WaitForSeconds(interval);
            elapsed += interval;
        }

        roleText.text = Translate(finalKey);
        rouletteCoroutine = null;
    }

    // オブジェクト破棄時の後処理：演出が残っていれば停止する
    private void OnDestroy()
    {
        StopRouletteIfRunning();
    }
}
