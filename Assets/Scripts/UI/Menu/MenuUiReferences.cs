using UnityEngine;

/// <summary>Serialized composition references for the menu screen prefabs.</summary>
[DisallowMultipleComponent]
public sealed class MenuUiReferences : MonoBehaviour
{
    [SerializeField] private FirstLaunchLanguage languageSelect;
    [SerializeField] private TitleScreenPanel title;
    [SerializeField] private MainMenuPanel modeSelect;
    [SerializeField] private StageSelectPanel stageSelect;
    [SerializeField] private SpecialCardSelectPanel specialCardSelect;
    [SerializeField] private SettingsPanel settings;

    public FirstLaunchLanguage LanguageSelect => languageSelect;
    public TitleScreenPanel Title => title;
    public MainMenuPanel ModeSelect => modeSelect;
    public StageSelectPanel StageSelect => stageSelect;
    public SpecialCardSelectPanel SpecialCardSelect => specialCardSelect;
    public SettingsPanel Settings => settings;

    private void OnValidate()
    {
        if (languageSelect == null || title == null || modeSelect == null || stageSelect == null ||
            specialCardSelect == null || settings == null)
        {
            Debug.LogWarning("MenuUiReferences: assign all menu screen prefab instances.", this);
        }
    }
}
