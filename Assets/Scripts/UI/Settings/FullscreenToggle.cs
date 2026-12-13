using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// フルスクリーンの ON / OFF ボタン。
/// 「ON」「OFF」が焼き込まれた画像を、状態に合わせて差し替える。
/// </summary>
public class FullscreenToggle : MonoBehaviour
{
    [SerializeField] Button button;

    [Header("ON の画像")]
    [SerializeField] Sprite onNormal;       // 通常時
    [SerializeField] Sprite onHighlighted;  // マウスを乗せた・押した・選択中(グレー版)

    [Header("OFF の画像")]
    [SerializeField] Sprite offNormal;
    [SerializeField] Sprite offHighlighted;

    Image image;

    void Awake()
    {
        image = button.image;
        button.onClick.AddListener(() =>
        {
            GameSettings.Instance.SetFullscreen(!GameSettings.Instance.IsFullscreen);
            Refresh();
        });
    }

    void OnEnable() => Refresh();

    void Refresh()
    {
        bool on = GameSettings.Instance.IsFullscreen;
        Sprite normal = on ? onNormal : offNormal;
        Sprite highlighted = on ? onHighlighted : offHighlighted;

        // 通常時の画像
        LocalizeSprite.SetSource(image, normal);

        // Sprite Swap で使う画像も ON / OFF に合わせて入れ替える
        var state = LocalizeSprite.GetState(button);
        state.highlightedSprite = highlighted;
        state.pressedSprite = highlighted;
        state.selectedSprite = null; // クリック後の「選択中」は通常の見た目にする(マウスを離したらグレーが消える)
        LocalizeSprite.SetState(button, state);
    }
}
