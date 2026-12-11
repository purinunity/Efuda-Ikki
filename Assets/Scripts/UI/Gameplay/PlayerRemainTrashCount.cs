using UnityEngine;
using TMPro;

// 残り手札交換回数を表示するクラス
// 「残」の文字の代わりに、左に置いた交換アイコン(Image)で意味を表すため、数字だけを表示する
public class PlayerRemainTrashCount : MonoBehaviour
{
    private TextMeshProUGUI playerRemainTrashCount;

    // 初期化：TextMeshPro コンポーネント参照を取得する
    private void Awake()
    {
        EnsureText();
    }

    // 残り手札交換回数表示を更新する
    internal void UpdateRemainTrashCount(int remainTrashCount)
    {
        EnsureText();
        if (playerRemainTrashCount == null) return;
        playerRemainTrashCount.text = remainTrashCount.ToString();
    }

    private void EnsureText()
    {
        if (playerRemainTrashCount == null)
        {
            playerRemainTrashCount = GetComponent<TextMeshProUGUI>();
        }
    }
}
