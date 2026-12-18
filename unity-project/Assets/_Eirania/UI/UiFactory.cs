using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Eirania.UI
{
    public sealed class DebouncedClick : MonoBehaviour
    {
        public static Action OnAnyButtonClicked;
        public float CooldownSeconds = 0.25f;
        private float _lastUnscaledTime = -10f;
        private Action _callback;

        public void Bind(Button button, Action callback, float cooldownSeconds = 0.25f)
        {
            _callback = callback;
            CooldownSeconds = cooldownSeconds;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            if (Time.unscaledTime - _lastUnscaledTime < CooldownSeconds) return;
            _lastUnscaledTime = Time.unscaledTime;
            if (OnAnyButtonClicked != null) OnAnyButtonClicked();
            if (_callback != null) _callback();
        }
    }

    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float RequiredMilliseconds = 3000f;
        public Action<float> OnProgressChanged;
        public Action OnHoldCompleted;

        private bool _isHolding;
        private float _heldMs;
        private bool _fired;

        public void ResetHold()
        {
            _isHolding = false;
            _heldMs = 0f;
            _fired = false;
            if (OnProgressChanged != null) OnProgressChanged(0f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isHolding = true;
            _heldMs = 0f;
            _fired = false;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_fired) ResetHold();
            else _isHolding = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_fired) ResetHold();
            else _isHolding = false;
        }

        private void Update()
        {
            if (!_isHolding || _fired) return;
            _heldMs += Time.unscaledDeltaTime * 1000f;
            if (OnProgressChanged != null) OnProgressChanged(_heldMs);
            if (_heldMs >= RequiredMilliseconds)
            {
                _fired = true;
                _isHolding = false;
                if (OnHoldCompleted != null) OnHoldCompleted();
            }
        }
    }

    /// <summary>
    /// Zero-TMP programmatic uGUI builder using Unity 6's LegacyRuntime.ttf and WCAG-safe styling.
    /// </summary>
    public static class UiFactory
    {
        private static Font _cachedFont;
        private static Sprite _roundedSprite;

        /// <summary>
        /// Procedurally builds a crisp 64x64 anti-aliased 9-sliced rounded-corner sprite (16 px radius)
        /// for warm storybook kid-friendly UI cards and buttons with zero external PNG dependency.
        /// </summary>
        public static Sprite RoundedRectSprite
        {
            get
            {
                if (_roundedSprite != null) return _roundedSprite;
                const int size = 64;
                const float radius = 16f;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.name = "Eirania_RoundedRect64";
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[size * size];
                float inner = size - radius - 1f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - inner));
                        float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - inner));
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _roundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
                return _roundedSprite;
            }
        }

        private static void ApplyRoundedStyle(Image img)
        {
            img.sprite = RoundedRectSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
        }

        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont == null)
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_cachedFont == null)
                    {
                        _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    }
                }
                return _cachedFont;
            }
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform CreateRootCanvas(string name, Color? background = null, int sortOrder = 0)
        {
            EnsureEventSystem();
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();

            if (background.HasValue)
            {
                GameObject bgGo = new GameObject("Background");
                bgGo.transform.SetParent(go.transform, false);
                Image bg = bgGo.AddComponent<Image>();
                bg.color = background.Value;
                StretchFull(bg.rectTransform);
            }

            GameObject safeGo = new GameObject("SafeArea");
            safeGo.transform.SetParent(go.transform, false);
            RectTransform safeRt = safeGo.AddComponent<RectTransform>();
            StretchFull(safeRt);
            safeGo.AddComponent<SafeAreaFitter>();
            return safeRt;
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            ApplyRoundedStyle(img);
            return img;
        }

        public static Text CreateText(
            Transform parent,
            string name,
            string text,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Normal,
            bool bestFit = true,
            int minSize = 14)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text ?? string.Empty;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = alignment;
            t.fontStyle = style;
            t.supportRichText = false;
            t.resizeTextForBestFit = bestFit;
            t.resizeTextMinSize = Mathf.Max(10, Mathf.Min(minSize, fontSize));
            t.resizeTextMaxSize = fontSize;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public static string ApplyEllipsis(string value, int maxChars)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxChars) return value ?? string.Empty;
            if (maxChars <= 3) return value.Substring(0, maxChars);
            return value.Substring(0, maxChars - 3) + "...";
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color bgColor,
            Color textColor,
            Action onClick,
            out Text labelComponent,
            int fontSize = 30,
            float debounceSeconds = 0.25f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            ApplyRoundedStyle(img);

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.12f, 0.18f, 0.30f, 0.24f);
            shadow.effectDistance = new Vector2(0f, -6f);

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.18f, 0.30f, 0.32f);
            outline.effectDistance = new Vector2(2f, -2f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            cb.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.6f);
            btn.colors = cb;

            labelComponent = CreateText(go.transform, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold, true, 16);
            StretchFull(labelComponent.rectTransform, 14f, 8f);

            if (onClick != null)
            {
                DebouncedClick dc = go.AddComponent<DebouncedClick>();
                dc.Bind(btn, onClick, debounceSeconds);
            }
            return btn;
        }

        public static InputField CreateInputField(Transform parent, string name, string placeholderText, int characterLimit = 16, int fontSize = 26)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image bg = go.AddComponent<Image>();
            bg.color = EiraniaTheme.PureWhite;
            ApplyRoundedStyle(bg);
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = EiraniaTheme.DeepNavy;
            outline.effectDistance = new Vector2(2f, -2f);

            InputField field = go.AddComponent<InputField>();
            field.characterLimit = characterLimit;

            Text placeholder = CreateText(go.transform, "Placeholder", placeholderText, fontSize, EiraniaTheme.MutedSlate, TextAnchor.MiddleLeft, FontStyle.Italic, false);
            StretchFull(placeholder.rectTransform, 12f, 6f);

            Text inputText = CreateText(go.transform, "Text", string.Empty, fontSize, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            StretchFull(inputText.rectTransform, 12f, 6f);

            field.placeholder = placeholder;
            field.textComponent = inputText;
            return field;
        }

        public static Slider CreateSlider(Transform parent, string name, float min, float max, float value, bool wholeNumbers)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Slider slider = go.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;

            Image bg = CreatePanel(go.transform, "Background", EiraniaTheme.LockedCard);
            bg.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.65f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.35f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.65f);
            fillAreaRt.offsetMin = new Vector2(10f, 0f);
            fillAreaRt.offsetMax = new Vector2(-10f, 0f);

            Image fill = CreatePanel(fillArea.transform, "Fill", EiraniaTheme.SkyBlueDark);
            StretchFull(fill.rectTransform);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
            StretchFull(handleAreaRt, 16f, 0f);

            Image handle = CreatePanel(handleArea.transform, "Handle", EiraniaTheme.SunGold);
            handle.rectTransform.sizeDelta = new Vector2(36f, 44f);
            Outline ho = handle.gameObject.AddComponent<Outline>();
            ho.effectColor = EiraniaTheme.DeepNavy;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.value = value;
            return slider;
        }

        public static void StretchFull(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        public static void SetAnchors(RectTransform rt, float minX, float minY, float maxX, float maxY, float pad = 0f)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        public static LayoutElement EnsureLayout(GameObject go, float preferredHeight = -1f, float preferredWidth = -1f, float flexibleWidth = -1f, float flexibleHeight = -1f)
        {
            LayoutElement le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (preferredHeight >= 0f) { le.preferredHeight = preferredHeight; le.minHeight = preferredHeight; }
            if (preferredWidth >= 0f) { le.preferredWidth = preferredWidth; le.minWidth = preferredWidth; }
            if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
            if (flexibleHeight >= 0f) le.flexibleHeight = flexibleHeight;
            return le;
        }
    }
}
