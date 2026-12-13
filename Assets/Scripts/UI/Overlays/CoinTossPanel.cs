using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

/// <summary>Scene-authored coin toss overlay. Only the coin animation changes its transform.</summary>
public sealed class CoinTossPanel : MonoBehaviour
{
    private const float SpinDuration = 2.1f;
    private const float ResultDuration = 0.9f;

    [Header("Scene References")]
    [SerializeField] private Image overlayImage;
    [SerializeField] private Image frameImage;
    [SerializeField] private Image coinImage;
    [SerializeField] private TextMeshProUGUI resultText;

    [Header("Assets (訳が未設定のときに使う日本語版)")]
    [SerializeField] private Sprite parentSprite;
    [SerializeField] private Sprite childSprite;
    [SerializeField] private Sprite backgroundSprite;

    [Header("Localization")]
    [Tooltip("コインの親の面(UIImages テーブル)。空欄なら上の Parent Sprite を使う")]
    [SerializeField] private LocalizedSprite localizedParentSprite = new LocalizedSprite();
    [Tooltip("コインの子の面(UIImages テーブル)。空欄なら上の Child Sprite を使う")]
    [SerializeField] private LocalizedSprite localizedChildSprite = new LocalizedSprite();
    [Tooltip("プレイヤーが親になったときの文字(UI テーブル)")]
    [SerializeField] private LocalizedString playerParentText = new LocalizedString();
    [Tooltip("CPU が親になったときの文字(UI テーブル)")]
    [SerializeField] private LocalizedString cpuParentText = new LocalizedString();

    private bool cancelled;
    private bool initialized;
    private Vector2 baseCoinPosition;
    private Quaternion baseCoinRotation;
    private Vector3 baseCoinScale;

    // 今回のコイントスで使う、選択中の言語のコイン画像
    private Sprite currentParentSprite;
    private Sprite currentChildSprite;

    public IEnumerator Show(int parentPlayerIndex)
    {
        Initialize();
        cancelled = false;
        if (coinImage == null || resultText == null) yield break;

        // 選択中の言語のコイン画像を、パネルを表示する前に読み込んでおく
        // (表示後に読み込むと、一瞬だけ日本語の画像が見えてしまうため)
        yield return LoadLocalizedSprites();
        if (cancelled) yield break;

        LocalizeSprite.SetSource(coinImage, currentParentSprite);
        resultText.text = string.Empty;
        gameObject.SetActive(true);

        float elapsed = 0f;
        Sprite previousFace = currentParentSprite;
        while (!cancelled && elapsed < SpinDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / SpinDuration);
            float turns = Mathf.Lerp(0f, 7f, 1f - Mathf.Pow(1f - progress, 1.7f));
            float angle = turns * 360f;
            Sprite face = Mathf.Cos(angle * Mathf.Deg2Rad) >= 0f ? currentParentSprite : currentChildSprite;
            if (face != previousFace)
            {
                LocalizeSprite.SetSource(coinImage, face);
                previousFace = face;
            }
            float roll = Mathf.Sin(progress * Mathf.PI) * 24f;
            coinImage.rectTransform.localRotation =
                baseCoinRotation * Quaternion.Euler(0f, angle, roll);
            float bounce = Mathf.Sin(progress * Mathf.PI) * 48f;
            coinImage.rectTransform.anchoredPosition =
                baseCoinPosition + new Vector2(0f, bounce);
            yield return null;
        }

        if (!cancelled)
        {
            LocalizeSprite.SetSource(coinImage, parentPlayerIndex == 0 ? currentParentSprite : currentChildSprite);
            RestoreCoinTransform();
            resultText.text = GetResultText(parentPlayerIndex);
            float resultElapsed = 0f;
            while (!cancelled && resultElapsed < ResultDuration)
            {
                resultElapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        gameObject.SetActive(false);
    }

    public void CancelDisplay()
    {
        cancelled = true;
        RestoreCoinTransform();
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    // テーブルに設定があれば選択中の言語の画像を、なければ日本語版の画像を使う
    private IEnumerator LoadLocalizedSprites()
    {
        currentParentSprite = parentSprite;
        currentChildSprite = childSprite;

        if (!localizedParentSprite.IsEmpty && !LocalizeSprite.Owns(coinImage, parentSprite))
        {
            var handle = localizedParentSprite.LoadAssetAsync();
            yield return handle;
            if (handle.Result != null) currentParentSprite = handle.Result;
        }

        if (!localizedChildSprite.IsEmpty && !LocalizeSprite.Owns(coinImage, childSprite))
        {
            var handle = localizedChildSprite.LoadAssetAsync();
            yield return handle;
            if (handle.Result != null) currentChildSprite = handle.Result;
        }
    }

    // テーブルに訳文があれば選択中の言語の文字を、なければ日本語を返す
    private string GetResultText(int parentPlayerIndex)
    {
        bool playerIsParent = parentPlayerIndex == 0;
        LocalizedString text = playerIsParent ? playerParentText : cpuParentText;
        string fallback = playerIsParent ? "あなたが親" : "CPUが親";

        if (text.IsEmpty) return fallback;
        string value = text.GetLocalizedString();
        return string.IsNullOrEmpty(value) ? fallback : value;
    }

    private void Initialize()
    {
        if (initialized) return;
        if (overlayImage == null || frameImage == null || coinImage == null || resultText == null ||
            parentSprite == null || childSprite == null || backgroundSprite == null)
        {
            Debug.LogError("CoinTossPanel: scene references are incomplete.", this);
            return;
        }

        initialized = true;
        LocalizeSprite.SetSource(frameImage, backgroundSprite);
        LocalizeSprite.SetSource(coinImage, parentSprite);
        baseCoinPosition = coinImage.rectTransform.anchoredPosition;
        baseCoinRotation = coinImage.rectTransform.localRotation;
        baseCoinScale = coinImage.rectTransform.localScale;
    }

    private void RestoreCoinTransform()
    {
        if (coinImage == null) return;
        coinImage.rectTransform.anchoredPosition = baseCoinPosition;
        coinImage.rectTransform.localRotation = baseCoinRotation;
        coinImage.rectTransform.localScale = baseCoinScale;
    }

    private void OnValidate()
    {
        if (!Application.isPlaying && !string.IsNullOrEmpty(gameObject.scene.path) &&
            (overlayImage == null || frameImage == null || coinImage == null || resultText == null ||
             parentSprite == null || childSprite == null || backgroundSprite == null))
        {
            Debug.LogWarning("CoinTossPanel: assign all scene-authored references.", this);
        }
    }
}
