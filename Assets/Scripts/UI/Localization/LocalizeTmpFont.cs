using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

/// <summary>
/// 選択中の言語に合わせて、TextMeshPro のフォントを自動で差し替える。
/// 文字を表示する TextMeshPro オブジェクトに付け、Font 欄で Asset Table のエントリを選ぶ。
/// 縁取りなどの専用マテリアルを使いたい場合は、Materials 欄に各言語フォント用のマテリアルを入れておく。
/// フォント差し替え時に、そのフォント用のマテリアルが自動で選ばれる。
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class LocalizeTmpFont : MonoBehaviour
{
    [Serializable]
    public class LocalizedTmpFont : LocalizedAsset<TMP_FontAsset> { }

    [SerializeField] LocalizedTmpFont font = new LocalizedTmpFont();

    [Tooltip("各言語フォント用のマテリアル(例: 白縁マテリアル)。空なら各フォントの標準マテリアルを使う。")]
    [SerializeField] Material[] materials = Array.Empty<Material>();

    TMP_Text text;

    void Awake() => text = GetComponent<TMP_Text>();

    void OnEnable() => font.AssetChanged += OnFontChanged;

    void OnDisable() => font.AssetChanged -= OnFontChanged;

    void OnFontChanged(TMP_FontAsset value)
    {
        if (value == null) return;

        // フォントを差し替えると、マテリアルはそのフォントの標準マテリアルに戻る
        text.font = value;

        // このフォント用のマテリアルが登録されていれば、それに置き換える
        var material = FindMaterialFor(value);
        if (material != null) text.fontSharedMaterial = material;
    }

    /// <summary>
    /// materials の中から、指定フォントの文字画像(アトラス)を使っているマテリアルを探す。
    /// TextMeshPro の Material Preset 一覧と同じ判定方法。
    /// </summary>
    Material FindMaterialFor(TMP_FontAsset fontAsset)
    {
        if (materials == null) return null;

        foreach (var material in materials)
        {
            if (material == null || !material.HasProperty(ShaderUtilities.ID_MainTex)) continue;
            if (material.GetTexture(ShaderUtilities.ID_MainTex) == fontAsset.atlasTexture) return material;
        }
        return null;
    }
}
