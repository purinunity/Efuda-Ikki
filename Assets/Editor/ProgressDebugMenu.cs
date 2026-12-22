#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// テストプレイ用：Unity エディタ上部のメニューからセーブデータを操作する。
/// このファイルは Editor フォルダに置くこと（ゲームのビルドには含まれない）。
/// </summary>
public static class ProgressDebugMenu
{
    [MenuItem("EfudaIkki/Debug/全レベル・全カードを解放")]
    private static void UnlockAll()
    {
        GameProgressStore.ProgressData data = GameProgressStore.UnlockAllProgress();
        Debug.Log($"[Debug] 全解放しました: 最高レベル={data.highestUnlockedIkkiLevel}, " +
                  $"カード={data.unlockedSpecialCardCount}, 全クリア={data.ikkiCleared}");
    }

    [MenuItem("EfudaIkki/Debug/セーブデータを初期状態に戻す")]
    private static void ResetAll()
    {
        if (!EditorUtility.DisplayDialog(
                "セーブデータのリセット",
                "進行状況を初期状態に戻します。よろしいですか？",
                "リセット", "キャンセル"))
        {
            return;
        }

        GameProgressStore.ResetProgress();
        Debug.Log("[Debug] セーブデータを初期状態に戻しました");
    }

    [MenuItem("EfudaIkki/Debug/言語を未選択に戻す（初回起動の確認用）")]
    private static void ForgetLanguage()
    {
        LanguageManager.ForgetChoice();
        Debug.Log("[Debug] 言語を未選択に戻しました。次に再生すると言語選択画面が出ます");
    }
}
#endif
