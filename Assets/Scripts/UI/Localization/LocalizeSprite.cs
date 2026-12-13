using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

[RequireComponent(typeof(Image)), DisallowMultipleComponent]
public class LocalizeSprite : MonoBehaviour
{
    [SerializeField] private LocalizedSprite normal = new LocalizedSprite();
    [SerializeField] private LocalizedSprite highlighted = new LocalizedSprite();
    [SerializeField] private LocalizedSprite locked = new LocalizedSprite();
    [SerializeField] private bool setNativeSize;

    [Serializable]
    private class SourceMapping
    {
        public Sprite source;
        [Tooltip("UIImages のキー。未登録の言語は元の Sprite を表示します。")]
        public string key;
    }

    [Tooltip("元絵が動的に変わる Image 用。設定すると元 Sprite ごとに翻訳します。")]
    [SerializeField] private SourceMapping[] sourceMappings = Array.Empty<SourceMapping>();

    private Image image;
    private Button button;
    private Sprite sourceSprite;
    private SpriteState sourceState;
    private Sprite explicitOverride;
    private Sprite lastOverride;
    private bool hidden;
    private bool isLocked;
    private Sprite normalSprite, highlightedSprite, lockedSprite;
    private readonly Dictionary<Sprite, Sprite> translated = new Dictionary<Sprite, Sprite>();
    private bool MapsSources => sourceMappings != null && sourceMappings.Length > 0;
    public bool IsLocked => isLocked;

    private void Capture()
    {
        if (image != null) return;
        image = GetComponent<Image>();
        button = GetComponent<Button>();
        if (button == null) button = GetComponentInParent<Button>();
        if (button != null && button.targetGraphic != image) button = null;
        sourceSprite = image.sprite;
        if (button != null) sourceState = button.spriteState;
    }

    public static Sprite GetSource(Image target)
    {
        if (!target.TryGetComponent<LocalizeSprite>(out var view)) return target.sprite;
        view.Capture();
        return view.sourceSprite;
    }

    public static SpriteState GetState(Button target)
    {
        if (target.targetGraphic is Image graphic && graphic.TryGetComponent<LocalizeSprite>(out var view))
        {
            view.Capture();
            return view.sourceState;
        }
        return target.spriteState;
    }

    public static bool Owns(Image target, Sprite source, bool hover = false)
    {
        if (target == null || !target.TryGetComponent<LocalizeSprite>(out var view) || !view.enabled) return false;
        if (!view.MapsSources) return !(hover ? view.highlighted : view.normal).IsEmpty;
        return view.KeyFor(source) != null;
    }

    public static void SetSource(Image target, Sprite sprite)
    {
        if (!target.TryGetComponent<LocalizeSprite>(out var view))
        {
            target.sprite = sprite;
            return;
        }
        view.Capture();
        view.sourceSprite = sprite;
        view.hidden = sprite == null;
        if (view.hidden)
        {
            view.explicitOverride = null;
            target.overrideSprite = null;
        }
        view.Apply();
    }

    public static void SetState(Button target, SpriteState state)
    {
        if (target.targetGraphic is Image graphic && graphic.TryGetComponent<LocalizeSprite>(out var view))
        {
            view.Capture();
            view.sourceState = state;
            view.Apply();
        }
        else target.spriteState = state;
    }

    public static void SetOverride(Image target, Sprite sprite)
    {
        if (!target.TryGetComponent<LocalizeSprite>(out var view))
        {
            target.overrideSprite = sprite;
            return;
        }
        view.Capture();
        view.explicitOverride = sprite;
        view.lastOverride = view.ResolveOverride(sprite);
        target.overrideSprite = view.lastOverride;
    }

    private void OnEnable()
    {
        Capture();
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        if (!MapsSources)
        {
            if (!normal.IsEmpty) normal.AssetChanged += OnNormalChanged;
            if (!highlighted.IsEmpty) highlighted.AssetChanged += OnHighlightedChanged;
            if (!locked.IsEmpty) locked.AssetChanged += OnLockedChanged;
        }
        Apply();
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        if (normal.HasChangeHandler) normal.AssetChanged -= OnNormalChanged;
        if (highlighted.HasChangeHandler) highlighted.AssetChanged -= OnHighlightedChanged;
        if (locked.HasChangeHandler) locked.AssetChanged -= OnLockedChanged;
        StopAllCoroutines();
        translated.Clear();
        normalSprite = highlightedSprite = lockedSprite = null;
        if (image != null) Apply();
    }

    private void OnLocaleChanged(Locale locale)
    {
        StopAllCoroutines();
        translated.Clear();
        normalSprite = highlightedSprite = lockedSprite = null;
        Apply();
    }

    public void SetLocked(bool value)
    {
        Capture();
        isLocked = value;
        Apply();
    }

    private void OnNormalChanged(Sprite sprite) { normalSprite = sprite; Apply(); }
    private void OnHighlightedChanged(Sprite sprite) { highlightedSprite = sprite; Apply(); }
    private void OnLockedChanged(Sprite sprite) { lockedSprite = sprite; Apply(); }

    private string KeyFor(Sprite source)
    {
        foreach (var mapping in sourceMappings)
            if (mapping != null && mapping.source == source && !string.IsNullOrEmpty(mapping.key)) return mapping.key;
        return null;
    }

    private Sprite ResolveMapped(Sprite source)
    {
        if (source == null || !isActiveAndEnabled || !MapsSources) return source;
        if (translated.TryGetValue(source, out var value)) return value;
        var key = KeyFor(source);
        if (key != null)
        {
            translated[source] = source;
            StartCoroutine(Load(source, key));
        }
        return source;
    }

    private IEnumerator Load(Sprite source, string key)
    {
        var operation = LocalizationSettings.AssetDatabase.GetTableAsync("UIImages");
        yield return operation;
        var table = operation.Result;
        var entry = table != null ? table.GetEntry(key) : null;
        if (entry == null || entry.IsEmpty) yield break;
        var asset = table.GetAssetAsync<Sprite>(key);
        yield return asset;
        if (asset.Result == null) yield break;
        translated[source] = asset.Result;
        Apply();
    }

    private Sprite ResolveOverride(Sprite sprite)
    {
        if (sprite == null) return null;
        if (!MapsSources && highlightedSprite != null &&
            (sprite == sourceState.pressedSprite || sprite == sourceState.highlightedSprite)) return highlightedSprite;
        return ResolveMapped(sprite);
    }

    private void Apply()
    {
        if (image == null) return;
        // Selectable can clear a press/hover override without going through SetOverride.
        if (explicitOverride != null && image.overrideSprite != lastOverride) explicitOverride = null;
        Sprite main = ResolveMapped(sourceSprite);
        if (!MapsSources)
        {
            var fixedSprite = isLocked ? lockedSprite : normalSprite;
            if (!isLocked && highlightedSprite != null && sourceSprite != null &&
                sourceSprite == sourceState.pressedSprite) fixedSprite = highlightedSprite;
            if (fixedSprite != null) main = fixedSprite;
        }
        if (hidden) main = null;
        if (image.sprite != main)
        {
            image.sprite = main;
            if (setNativeSize && main != null) image.SetNativeSize();
        }
        if (button != null)
        {
            var state = sourceState;
            if (MapsSources)
            {
                state.highlightedSprite = ResolveMapped(state.highlightedSprite);
                state.pressedSprite = ResolveMapped(state.pressedSprite);
                state.selectedSprite = ResolveMapped(state.selectedSprite);
                state.disabledSprite = ResolveMapped(state.disabledSprite);
            }
            else if (isLocked)
            {
                button.transition = Selectable.Transition.None;
                image.overrideSprite = null;
            }
            else if (highlightedSprite != null)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                state.highlightedSprite = state.pressedSprite = highlightedSprite;
                state.selectedSprite = null;
            }
            if (hidden) state = default;
            if (!button.spriteState.Equals(state)) button.spriteState = state;
        }
        if (explicitOverride != null)
        {
            lastOverride = ResolveOverride(explicitOverride);
            image.overrideSprite = lastOverride;
        }
    }
}
