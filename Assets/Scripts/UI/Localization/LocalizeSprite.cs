using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

[RequireComponent(typeof(Image)), DisallowMultipleComponent]
public class LocalizeSprite : MonoBehaviour, IMeshModifier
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
    private sealed class Resolution
    {
        public bool Complete;
        public Sprite Sprite;
    }

    private readonly Dictionary<(TableReference, TableEntryReference), Resolution> requests =
        new Dictionary<(TableReference, TableEntryReference), Resolution>();
    private readonly HashSet<Sprite> pendingGraphics = new HashSet<Sprite>();
    private LocalizedSprite presentationNormal, presentationHover;
    private Locale requestLocale;
    private bool applying;
    private bool mainWasPending;
    private bool MapsSources => sourceMappings != null && sourceMappings.Length > 0;
    public bool IsLocked => isLocked;

    // Result and tooltip presenters choose their keys at runtime. Use the same
    // resolver and rendering gate as an Inspector binding, including when an
    // Image has mappings for only some of its source sprites.
    public static LocalizeSprite Present(Image target, LocalizedSprite main, LocalizedSprite hover = null)
    {
        if (!target.TryGetComponent<LocalizeSprite>(out var view))
            view = target.gameObject.AddComponent<LocalizeSprite>();
        view.Capture();
        view.presentationNormal = main;
        view.presentationHover = hover;
        if (main != null && !main.IsEmpty) view.hidden = false;
        view.Apply();
        return view;
    }

    public void EndPresentation()
    {
        presentationNormal = presentationHover = null;
        Apply();
    }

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
        Debug.Log($"[SetOverride] {target.name} → {(sprite != null ? sprite.name : "null")}", target);
        if (!target.TryGetComponent<LocalizeSprite>(out var view))
        {
            target.overrideSprite = sprite;
            return;
        }
        view.Capture();
        view.explicitOverride = sprite;
        view.lastOverride = sprite;
        target.overrideSprite = sprite;
        view.Apply();
    }

    private void OnEnable()
    {
        Capture();
        LanguageManager.ImageLanguageChanged += RefreshLanguage;
        Canvas.preWillRenderCanvases += CheckLocaleBeforeRendering;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        requestLocale = LocalizationSettings.SelectedLocaleAsync.Result;
        Apply();
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        LanguageManager.ImageLanguageChanged -= RefreshLanguage;
        Canvas.preWillRenderCanvases -= CheckLocaleBeforeRendering;
        StopAllCoroutines();
        requests.Clear();
        if (image != null) Apply();
    }

    private void OnLocaleChanged(Locale _) => RefreshLanguage();

    // Localization may defer its change event until the new locale's preload
    // finishes. Invalidate the old mesh before the first canvas draw instead.
    private void CheckLocaleBeforeRendering()
    {
        var selected = LocalizationSettings.SelectedLocaleAsync;
        if (selected.IsDone && selected.Result != requestLocale) RefreshLanguage();
    }

    private void RefreshLanguage()
    {
        var locale = LocalizationSettings.SelectedLocaleAsync.Result;
        if (requestLocale != locale)
        {
            StopAllCoroutines();
            requests.Clear();
            requestLocale = locale;
        }
        Apply();
    }

    public void SetLocked(bool value)
    {
        Capture();
        isLocked = value;
        Apply();
    }

    private string KeyFor(Sprite source)
    {
        foreach (var mapping in sourceMappings)
            if (mapping != null && mapping.source == source && !string.IsNullOrEmpty(mapping.key)) return mapping.key;
        return null;
    }

    private Sprite Resolve(Sprite source, LocalizedSprite reference = null, Sprite pendingFallback = null)
    {
        if (!isActiveAndEnabled) return source;
        string key = MapsSources && source != null ? KeyFor(source) : null;
        if (key == null && (reference == null || reference.IsEmpty)) return source;
        TableReference table = key != null ? (TableReference)"UIImages" : reference.TableReference;
        TableEntryReference entry = key != null ? (TableEntryReference)key : reference.TableEntryReference;
        if (!LanguageManager.RestoringSavedLanguage)
        {
            if (!requests.TryGetValue((table, entry), out var result))
            {
                result = new Resolution();
                requests.Add((table, entry), result);
                StartCoroutine(Load(table, entry, result));
            }
            if (result.Complete) return result.Sprite != null ? result.Sprite : source;
        }
        var pending = source != null ? source : pendingFallback;
        pendingGraphics.Add(pending);
        return pending;
    }

    private IEnumerator Load(TableReference tableReference, TableEntryReference key, Resolution result)
    {
        var operation = LocalizationSettings.AssetDatabase.GetTableAsync(tableReference, requestLocale);
        if (!operation.IsDone) yield return operation;
        var table = operation.IsValid() ? operation.Result : null;
        var entry = table != null ? table.GetEntryFromReference(key) : null;
        if (entry != null && !entry.IsEmpty)
        {
            var asset = table.GetAssetAsync<Sprite>(key);
            if (!asset.IsDone) yield return asset;
            result.Sprite = asset.IsValid() ? asset.Result : null;
        }
        result.Complete = true;
        if (!applying) Apply();
    }

    private LocalizedSprite HoverReference => !MapsSources && !highlighted.IsEmpty ? highlighted : presentationHover;

    // Keep the sprite itself for layout and raycasts. Suppress only its mesh
    // while its lookup is pending, including the active Selectable override.
    public void ModifyMesh(VertexHelper vertices)
    {
        if (isActiveAndEnabled && image != null && pendingGraphics.Contains(image.overrideSprite)) vertices.Clear();
    }

    public void ModifyMesh(Mesh mesh)
    {
        if (isActiveAndEnabled && image != null && pendingGraphics.Contains(image.overrideSprite)) mesh.Clear();
    }

    private void Apply()
    {
        if (image == null) return;
        applying = true;
        bool wasPending = pendingGraphics.Count != 0;
        pendingGraphics.Clear();
        // Selectable can clear a press/hover override without going through SetOverride.
        if (explicitOverride != null && image.overrideSprite != lastOverride) explicitOverride = null;
        LocalizedSprite mainReference = presentationNormal;
        if (!MapsSources && isLocked) mainReference = locked;
        else if (!MapsSources && !normal.IsEmpty) mainReference = normal;
        if (!isLocked && HoverReference != null && sourceSprite != null && sourceSprite == sourceState.pressedSprite)
            mainReference = HoverReference;
        Sprite main = hidden ? null : Resolve(sourceSprite, mainReference);
        bool mainPending = pendingGraphics.Contains(main);
        bool mainChanged = image.sprite != main;
        if (mainChanged) image.sprite = main;
        if (setNativeSize && main != null && !mainPending && (mainChanged || mainWasPending)) image.SetNativeSize();
        mainWasPending = mainPending;
        if (button != null)
        {
            var state = sourceState;
            if (!MapsSources && isLocked)
            {
                button.transition = Selectable.Transition.None;
                image.overrideSprite = null;
            }
            else if (!hidden)
            {
                var hover = HoverReference;
                if (hover != null && !hover.IsEmpty) button.transition = Selectable.Transition.SpriteSwap;
                state.highlightedSprite = Resolve(state.highlightedSprite, hover, main);
                state.pressedSprite = Resolve(state.pressedSprite, hover, main);
                state.selectedSprite = !MapsSources && !highlighted.IsEmpty ? null :
                    Resolve(state.selectedSprite, state.selectedSprite != null ? hover : null);
                state.disabledSprite = Resolve(state.disabledSprite);
            }
            if (hidden) state = default;
            if (!button.spriteState.Equals(state)) button.spriteState = state;
        }
        if (explicitOverride != null)
        {
            var hover = explicitOverride == sourceState.pressedSprite || explicitOverride == sourceState.highlightedSprite;
            lastOverride = Resolve(explicitOverride, hover ? HoverReference : null);
            image.overrideSprite = lastOverride;
        }
        applying = false;
        if (wasPending || pendingGraphics.Count != 0) image.SetVerticesDirty();
    }
}
