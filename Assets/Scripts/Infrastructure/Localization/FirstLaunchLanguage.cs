using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 初回起動時だけ、タイトルの上に重ねて表示する言語選択画面。
/// 表示するかどうかと、選択後にタイトルへ進む処理は TitleUIManager が行う。
/// 2回目以降の起動時に保存済みの言語を適用するのは GameSettings。
/// </summary>
public class FirstLaunchLanguage : MonoBehaviour
{
    [Serializable]
    public class Choice
    {
        public Button button;
        [Tooltip("en / ja / zh-Hans / ko など")]
        public string localeCode;
    }

    [SerializeField] Choice[] choices;

    /// <summary>言語の適用と保存が終わったときに呼ばれる</summary>
    public event Action Completed;

    bool decided;

    void Awake()
    {
        foreach (var c in choices)
        {
            string code = c.localeCode;
            c.button.onClick.AddListener(() =>
            {
                if (decided) return; // 連打対策
                decided = true;
                StartCoroutine(Choose(code));
            });
        }
    }

    void OnEnable() => decided = false;

    IEnumerator Choose(string code)
    {
        yield return LanguageManager.SetLanguage(code);
        Completed?.Invoke();
    }
}
