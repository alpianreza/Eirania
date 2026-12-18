using System;
using System.Collections;
using System.Collections.Generic;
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

    /// <summary>
    /// Squishy toy-like spring bounce when a child taps a button (unscaled time, zero GC).
    /// </summary>
    public sealed class UiSpringBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsInteracting => _isPressed || Time.unscaledTime < _reboundUntil;
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _targetScale = Vector3.one;
        private bool _captured;
        private bool _isPressed;
        private float _reboundUntil;

        private void OnEnable()
        {
            if (!_captured) { _baseScale = transform.localScale; _captured = true; }
            _isPressed = false;
            _reboundUntil = 0f;
            _targetScale = _baseScale;
            transform.localScale = _baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            _targetScale = new Vector3(_baseScale.x * 1.05f, _baseScale.y * 0.90f, 1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            _reboundUntil = Time.unscaledTime + 0.24f;
            _targetScale = _baseScale;
            transform.localScale = new Vector3(_baseScale.x * 0.96f, _baseScale.y * 1.06f, 1f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isPressed) return;
            _isPressed = false;
            _reboundUntil = Time.unscaledTime + 0.20f;
            _targetScale = _baseScale;
        }

        private void Update()
        {
            if (!IsInteracting) return;
            if ((transform.localScale - _targetScale).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));
            }
            else if (!_isPressed)
            {
                transform.localScale = _baseScale;
            }
        }
    }

    /// <summary>
    /// Gentle breathing scale pulse for primary CTA buttons and playful stickers.
    /// </summary>
    public sealed class UiPulse : MonoBehaviour
    {
        public float Amplitude = 0.035f;
        public float Speed = 2.6f;
        public float Phase = 0f;
        private Vector3 _baseScale = Vector3.one;
        private bool _captured;
        private UiSpringBounce _bounce;

        private void OnEnable()
        {
            if (!_captured) { _baseScale = transform.localScale; _captured = true; }
            _bounce = GetComponent<UiSpringBounce>();
        }

        private void Update()
        {
            if (_bounce != null && _bounce.IsInteracting) return;
            float s = 1f + Mathf.Sin(Time.unscaledTime * Speed + Phase) * Amplitude;
            transform.localScale = _baseScale * s;
        }
    }

    /// <summary>
    /// Allows a child to either TAP a choice card (normal Button click) OR DRAG-AND-DROP
    /// it onto a target drop zone (e.g. the glowing LetterCard). Snaps back smoothly on release.
    /// </summary>
    public sealed class UiDragChoice : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform DropTarget;
        public Action OnDroppedOnTarget;
        public Action<bool> OnHoverTargetChanged;

        private RectTransform _rt;
        private Canvas _canvas;
        private Vector3 _originLocalPos;
        private int _originSibling;
        private bool _dragging;
        private bool _returning;
        private bool _hovering;
        private bool _originCaptured;
        private Button _button;
        private Vector2 _dragOffset;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _button = GetComponent<Button>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_rt == null || (_button != null && !_button.interactable)) return;
            _canvas = GetComponentInParent<Canvas>();
            if (!_originCaptured)
            {
                _originLocalPos = _rt.localPosition;
                _originSibling = _rt.GetSiblingIndex();
                _originCaptured = true;
            }
            _dragging = true;
            _returning = false;
            _hovering = false;
            _rt.SetAsLastSibling();
            RectTransform parentRt = _rt.parent as RectTransform;
            if (parentRt != null)
            {
                Vector2 localPt;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, eventData.position, eventData.pressEventCamera, out localPt))
                {
                    _dragOffset = (Vector2)_rt.localPosition - localPt;
                }
            }
            _rt.localScale = new Vector3(1.06f, 1.06f, 1f);
            // Suppress Button click when dragging meaningfully
            eventData.eligibleForClick = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || _rt == null) return;
            RectTransform parentRt = _rt.parent as RectTransform;
            if (parentRt != null)
            {
                Vector2 localPt;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, eventData.position, eventData.pressEventCamera, out localPt))
                {
                    _rt.localPosition = new Vector3(localPt.x + _dragOffset.x, localPt.y + _dragOffset.y, _originLocalPos.z);
                }
            }
            bool over = IsOverDropTarget(eventData);
            if (over != _hovering)
            {
                _hovering = over;
                if (OnHoverTargetChanged != null) OnHoverTargetChanged(_hovering);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _dragging = false;
            bool over = IsOverDropTarget(eventData);
            if (_hovering)
            {
                _hovering = false;
                if (OnHoverTargetChanged != null) OnHoverTargetChanged(false);
            }
            _rt.localScale = Vector3.one;
            _rt.localPosition = _originLocalPos;
            _rt.SetSiblingIndex(_originSibling);
            _originCaptured = false;
            _returning = false;
            if (over && OnDroppedOnTarget != null)
            {
                OnDroppedOnTarget();
            }
        }

        public void ResetOrigin()
        {
            if (_rt != null && _originCaptured)
            {
                _rt.localPosition = _originLocalPos;
                _rt.localScale = Vector3.one;
            }
            _dragging = false;
            _returning = false;
            _hovering = false;
            _originCaptured = false;
        }

        private bool IsOverDropTarget(PointerEventData eventData)
        {
            if (DropTarget == null || !DropTarget.gameObject.activeInHierarchy) return false;
            // Generous hit padding for toddlers (80 px)
            Vector2 localPt;
            Camera cam = (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? _canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(DropTarget, eventData.position, cam, out localPt)) return false;
            Rect r = DropTarget.rect;
            r.xMin -= 80f; r.xMax += 80f; r.yMin -= 80f; r.yMax += 80f;
            return r.Contains(localPt);
        }

        private void Update()
        {
            if (!_returning || _rt == null) return;
            _rt.localPosition = Vector3.Lerp(_rt.localPosition, _originLocalPos, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));
            if ((_rt.localPosition - _originLocalPos).sqrMagnitude < 1f)
            {
                _rt.localPosition = _originLocalPos;
                _returning = false;
            }
        }
    }

    /// <summary>
    /// Calm drifting motion for decorative sky clouds and twinkling star stickers.
    /// </summary>
    public sealed class UiFloatDecor : MonoBehaviour
    {
        public float DriftX = 0f;
        public float BobY = 6f;
        public float BobSpeed = 1.1f;
        public float TwinkleMin = 1f;
        public float Phase = 0f;
        private RectTransform _rt;
        private Graphic _graphic;
        private Vector2 _basePos;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _graphic = GetComponent<Graphic>();
            if (_rt != null) _basePos = _rt.anchoredPosition;
        }

        private void Update()
        {
            float t = Time.unscaledTime + Phase;
            if (_rt != null)
            {
                Vector2 p = _basePos;
                p.y += Mathf.Sin(t * BobSpeed) * BobY;
                if (Mathf.Abs(DriftX) > 0.01f)
                {
                    float offset = ((Time.unscaledTime * DriftX + Phase * 90f) % 2400f) - 1200f;
                    p.x = offset;
                }
                _rt.anchoredPosition = p;
            }
            if (_graphic != null && TwinkleMin < 0.99f)
            {
                Color c = _graphic.color;
                c.a = Mathf.Lerp(TwinkleMin, 1f, 0.5f + 0.5f * Mathf.Sin(t * (BobSpeed * 1.9f)));
                _graphic.color = c;
            }
        }
    }

    /// <summary>
    /// Lightweight self-destroying confetti/star burst for joyful celebration moments.
    /// </summary>
    public sealed class UiConfettiParticle : MonoBehaviour
    {
        public Vector2 Velocity;
        public float Spin;
        public float Life = 1.0f;
        private float _age;
        private RectTransform _rt;
        private Graphic _g;
        private Color _baseCol;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _g = GetComponent<Graphic>();
            if (_g != null) _baseCol = _g.color;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            if (_age >= Life) { Destroy(gameObject); return; }
            Velocity.y -= 920f * dt;
            if (_rt != null)
            {
                _rt.anchoredPosition += Velocity * dt;
                _rt.Rotate(0f, 0f, Spin * dt);
            }
            if (_g != null)
            {
                Color c = _baseCol;
                c.a = Mathf.Clamp01(1f - (_age / Life) * (_age / Life));
                _g.color = c;
            }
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
    /// Playful, tactile storybook uGUI builder backed by static Nunito OFL fonts,
    /// procedurally generated plush 9-sliced rounded sprites, chunky 3D button lips,
    /// glossy highlights, spring-bounce feedback, and animated sky/star decor.
    /// </summary>
    public static class UiFactory
    {
        private static Font _fontRegular;
        private static Font _fontSemiBold;
        private static Font _fontBold;
        private static Font _fontExtraBold;
        private static Font _fontBlack;
        private static Font _fallbackFont;

        private static Sprite _roundedSprite;
        private static Sprite _pillSprite;
        private static Sprite _circleSprite;
        private static Sprite _starSprite;
        private static Sprite _cloudSprite;
        private static Sprite _skyBackdropSprite;

        private static Font FallbackFont
        {
            get
            {
                if (_fallbackFont == null)
                {
                    _fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_fallbackFont == null) _fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _fallbackFont;
            }
        }

        public static Font RegularFont
        {
            get
            {
                if (_fontRegular == null) _fontRegular = Resources.Load<Font>("Fonts/Nunito-Regular");
                return _fontRegular != null ? _fontRegular : FallbackFont;
            }
        }

        public static Font SemiBoldFont
        {
            get
            {
                if (_fontSemiBold == null) _fontSemiBold = Resources.Load<Font>("Fonts/Nunito-SemiBold");
                return _fontSemiBold != null ? _fontSemiBold : RegularFont;
            }
        }

        public static Font DefaultFont
        {
            get
            {
                if (_fontBold == null) _fontBold = Resources.Load<Font>("Fonts/Nunito-Bold");
                return _fontBold != null ? _fontBold : SemiBoldFont;
            }
        }

        public static Font DisplayFont
        {
            get
            {
                if (_fontExtraBold == null) _fontExtraBold = Resources.Load<Font>("Fonts/Nunito-ExtraBold");
                return _fontExtraBold != null ? _fontExtraBold : DefaultFont;
            }
        }

        public static Font BlackFont
        {
            get
            {
                if (_fontBlack == null) _fontBlack = Resources.Load<Font>("Fonts/Nunito-Black");
                return _fontBlack != null ? _fontBlack : DisplayFont;
            }
        }

        private static Sprite BuildRoundedSprite(string name, int size, float radius)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = name;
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
                    float alpha = Mathf.Clamp01(radius - dist + 0.6f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        public static Sprite RoundedRectSprite
        {
            get
            {
                if (_roundedSprite == null) _roundedSprite = BuildRoundedSprite("Eirania_Rounded128", 128, 34f);
                return _roundedSprite;
            }
        }

        public static Sprite PillSprite
        {
            get
            {
                if (_pillSprite == null) _pillSprite = BuildRoundedSprite("Eirania_Pill128", 128, 56f);
                return _pillSprite;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite == null) _circleSprite = BuildRoundedSprite("Eirania_Circle96", 96, 46f);
                return _circleSprite;
            }
        }

        public static Sprite StarSprite
        {
            get
            {
                if (_starSprite != null) return _starSprite;
                const int s = 64;
                Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[s * s];
                float half = (s - 1) * 0.5f;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float ux = Mathf.Abs(x - half) / half;
                        float uy = Mathf.Abs(y - half) / half;
                        // Cute rounded 4-point sparkle star using superellipse (p = 0.55)
                        float d = Mathf.Pow(ux, 0.55f) + Mathf.Pow(uy, 0.55f);
                        float a = Mathf.Clamp01((0.94f - d) * 8.0f);
                        px[y * s + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _starSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
                return _starSprite;
            }
        }

        public static Sprite CloudSprite
        {
            get
            {
                if (_cloudSprite != null) return _cloudSprite;
                const int w = 192;
                const int h = 96;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[w * h];
                // 4 overlapping fluffy puffs + soft flat base
                Vector3[] puffs = new Vector3[]
                {
                    new Vector3(54f, 40f, 32f),
                    new Vector3(92f, 54f, 38f),
                    new Vector3(132f, 42f, 30f),
                    new Vector3(94f, 34f, 36f),
                };
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float minD = 999f;
                        for (int i = 0; i < puffs.Length; i++)
                        {
                            float dx = x - puffs[i].x;
                            float dy = y - puffs[i].y;
                            float d = Mathf.Sqrt(dx * dx + dy * dy) - puffs[i].z;
                            if (d < minD) minD = d;
                        }
                        if (x >= 46 && x <= 140 && y >= 18 && y <= 40) minD = Mathf.Min(minD, -2f);
                        float a = Mathf.Clamp01(0.5f - minD * 0.45f);
                        // Gentle cream-blue bottom tint for plush depth
                        float shade = Mathf.Lerp(0.95f, 1.0f, Mathf.Clamp01(y / 64f));
                        byte rb = (byte)Mathf.RoundToInt(shade * 255f);
                        byte gb = (byte)Mathf.RoundToInt(Mathf.Lerp(0.97f, 1.0f, Mathf.Clamp01(y / 64f)) * 255f);
                        px[y * w + x] = new Color32(rb, gb, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _cloudSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
                return _cloudSprite;
            }
        }

        public static Sprite SkyBackdropSprite
        {
            get
            {
                if (_skyBackdropSprite != null) return _skyBackdropSprite;
                const int w = 256;
                const int h = 144;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float v = (float)y / (h - 1);
                    for (int x = 0; x < w; x++)
                    {
                        float u = (float)x / (w - 1);
                        Color sky = v > 0.55f
                            ? Color.Lerp(EiraniaTheme.SkyMid, EiraniaTheme.SkyTop, (v - 0.55f) / 0.45f)
                            : Color.Lerp(EiraniaTheme.SkyHorizon, EiraniaTheme.SkyMid, v / 0.55f);

                        // Warm glowing sun disc in upper-left-center
                        float sdx = (u - 0.14f) * 1.77f;
                        float sdy = v - 0.80f;
                        float sd = Mathf.Sqrt(sdx * sdx + sdy * sdy);
                        sky = Color.Lerp(sky, new Color(1f, 0.96f, 0.72f, 1f), Mathf.Clamp01(0.28f - sd) * 1.4f);

                        // Soft subtle polka sparkles in sky
                        float gx = Mathf.Repeat(u * 14f, 1f) - 0.5f;
                        float gy = Mathf.Repeat(v * 8f, 1f) - 0.5f;
                        float gd = Mathf.Sqrt(gx * gx + gy * gy);
                        if (gd < 0.06f && v > 0.30f) sky = Color.Lerp(sky, Color.white, 0.12f);

                        // Far & near rolling storybook green hills
                        float hillFarY = 0.24f + 0.07f * Mathf.Sin(u * Mathf.PI * 2.1f + 0.4f);
                        float hillNearY = 0.15f + 0.06f * Mathf.Cos(u * Mathf.PI * 2.6f - 0.8f);
                        float fMask = Mathf.Clamp01((hillFarY - v) * 90f);
                        float nMask = Mathf.Clamp01((hillNearY - v) * 90f);
                        Color col = Color.Lerp(sky, Color.Lerp(EiraniaTheme.HillFar, new Color(0.62f, 0.86f, 0.56f, 1f), v * 2f), fMask);
                        col = Color.Lerp(col, Color.Lerp(new Color(0.32f, 0.68f, 0.38f, 1f), EiraniaTheme.HillNear, v * 5f), nMask);
                        px[y * w + x] = col;
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _skyBackdropSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
                return _skyBackdropSprite;
            }
        }

        private static void ApplyRoundedStyle(Image img, bool pill = false)
        {
            img.sprite = pill ? PillSprite : RoundedRectSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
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

        /// <summary>
        /// Places a cheerful illustrated sky-with-rolling-hills backdrop behind a 2D UI canvas.
        /// </summary>
        public static void AddStorybookSkyBackdrop(Transform safeParent, bool includeCloudsAndStars = true)
        {
            Transform canvasRoot = safeParent.parent != null ? safeParent.parent : safeParent;
            GameObject bgGo = new GameObject("StorybookSkyBackdrop");
            bgGo.transform.SetParent(canvasRoot, false);
            bgGo.transform.SetAsFirstSibling();
            Image bg = bgGo.AddComponent<Image>();
            bg.sprite = SkyBackdropSprite;
            bg.color = Color.white;
            bg.raycastTarget = false;
            StretchFull(bg.rectTransform);
            // Hide plain solid background if CreateRootCanvas made one
            Transform oldBg = canvasRoot.Find("Background");
            if (oldBg != null) oldBg.gameObject.SetActive(false);

            if (includeCloudsAndStars) AddSkyDecor(bgGo.transform);
        }

        /// <summary>
        /// Adds calm drifting fluffy white clouds and twinkling golden 4-point star stickers.
        /// </summary>
        public static void AddSkyDecor(Transform parent)
        {
            Vector3[] clouds = new Vector3[]
            {
                new Vector3(-620f, 410f, 1.45f),
                new Vector3(140f, 455f, 1.15f),
                new Vector3(720f, 385f, 1.35f),
            };
            for (int i = 0; i < clouds.Length; i++)
            {
                GameObject cg = new GameObject("Cloud_" + i);
                cg.transform.SetParent(parent, false);
                Image ci = cg.AddComponent<Image>();
                ci.sprite = CloudSprite;
                ci.color = new Color(1f, 1f, 1f, 0.88f);
                ci.raycastTarget = false;
                RectTransform rt = ci.rectTransform;
                rt.sizeDelta = new Vector2(220f * clouds[i].z, 110f * clouds[i].z);
                rt.anchoredPosition = new Vector2(clouds[i].x, clouds[i].y);
                UiFloatDecor fd = cg.AddComponent<UiFloatDecor>();
                fd.DriftX = 11f + i * 3.5f;
                fd.BobY = 7f;
                fd.BobSpeed = 0.7f + i * 0.2f;
                fd.Phase = i * 2.1f;
            }

            Vector3[] stars = new Vector3[]
            {
                new Vector3(-820f, 320f, 42f),
                new Vector3(-360f, 460f, 32f),
                new Vector3(470f, 445f, 38f),
                new Vector3(840f, 300f, 44f),
                new Vector3(-110f, 380f, 28f),
            };
            for (int i = 0; i < stars.Length; i++)
            {
                AddStarSticker(parent, new Vector2(stars[i].x, stars[i].y), stars[i].z, i % 2 == 0 ? EiraniaTheme.SunGold : Color.white, i * 1.1f);
            }
        }

        public static Image AddStarSticker(Transform parent, Vector2 anchoredPos, float size, Color color, float phase = 0f)
        {
            GameObject sg = new GameObject("StarSticker");
            sg.transform.SetParent(parent, false);
            Image si = sg.AddComponent<Image>();
            si.sprite = StarSprite;
            si.color = color;
            si.raycastTarget = false;
            si.rectTransform.sizeDelta = new Vector2(size, size);
            si.rectTransform.anchoredPosition = anchoredPos;
            UiFloatDecor fd = sg.AddComponent<UiFloatDecor>();
            fd.BobY = 5f;
            fd.BobSpeed = 1.6f;
            fd.TwinkleMin = 0.42f;
            fd.Phase = phase;
            return si;
        }

        public static void SpawnConfettiBurst(Transform parent, Vector2 origin, int count = 20)
        {
            Color[] palette = new Color[]
            {
                EiraniaTheme.SunGold, EiraniaTheme.CandySky, EiraniaTheme.CandyMint,
                EiraniaTheme.CandyPeach, EiraniaTheme.CandyPink, EiraniaTheme.CandyLavender
            };
            for (int i = 0; i < count; i++)
            {
                GameObject pg = new GameObject("Confetti_" + i);
                pg.transform.SetParent(parent, false);
                Image pi = pg.AddComponent<Image>();
                pi.sprite = (i % 3 == 0) ? StarSprite : CircleSprite;
                pi.color = palette[i % palette.Length];
                pi.raycastTarget = false;
                float sz = UnityEngine.Random.Range(18f, 34f);
                pi.rectTransform.sizeDelta = new Vector2(sz, sz);
                pi.rectTransform.anchoredPosition = origin;
                UiConfettiParticle cp = pg.AddComponent<UiConfettiParticle>();
                float ang = UnityEngine.Random.Range(25f, 155f) * Mathf.Deg2Rad;
                float spd = UnityEngine.Random.Range(320f, 760f);
                cp.Velocity = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 180f);
                cp.Spin = UnityEngine.Random.Range(-280f, 280f);
                cp.Life = UnityEngine.Random.Range(0.75f, 1.25f);
            }
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            ApplyRoundedStyle(img, false);
            return img;
        }

        public static Image CreateStoryCard(Transform parent, string name, Color fillColor, Color borderColor, float lipDepth = 10f)
        {
            Image card = CreatePanel(parent, name, fillColor);
            Shadow lip = card.gameObject.AddComponent<Shadow>();
            lip.effectColor = new Color(borderColor.r, borderColor.g, borderColor.b, 0.32f);
            lip.effectDistance = new Vector2(0f, -lipDepth);
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(3.5f, -3.5f);
            return card;
        }

        public static Image CreatePillBadge(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            ApplyRoundedStyle(img, true);
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = EiraniaTheme.Darken(color, 0.38f);
            sh.effectDistance = new Vector2(0f, -6f);
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(0.12f, 0.18f, 0.30f, 0.35f);
            ol.effectDistance = new Vector2(2f, -2f);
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
            // Use genuine static Nunito weight TTFs (avoid blurry faux-bold synthesis!)
            bool wantBold = (style == FontStyle.Bold || style == FontStyle.BoldAndItalic);
            if (wantBold && fontSize >= 56) t.font = BlackFont;
            else if (wantBold && fontSize >= 32) t.font = DisplayFont;
            else if (wantBold) t.font = DefaultFont;
            else t.font = SemiBoldFont;
            t.fontStyle = (style == FontStyle.Italic || style == FontStyle.BoldAndItalic) ? FontStyle.Italic : FontStyle.Normal;

            t.text = text ?? string.Empty;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = alignment;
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
            ApplyRoundedStyle(img, false);

            // Chunky 3D toy button bottom lip + crisp storybook outline
            Shadow lip = go.AddComponent<Shadow>();
            lip.effectColor = EiraniaTheme.Darken(bgColor, 0.36f);
            lip.effectDistance = new Vector2(0f, -9f);

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.18f, 0.30f, 0.42f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);

            // Soft top candy-gloss highlight strip (non-blocking raycast)
            GameObject glossGo = new GameObject("Gloss");
            glossGo.transform.SetParent(go.transform, false);
            Image gloss = glossGo.AddComponent<Image>();
            gloss.sprite = PillSprite;
            gloss.type = Image.Type.Sliced;
            gloss.color = new Color(1f, 1f, 1f, 0.26f);
            gloss.raycastTarget = false;
            SetAnchors(gloss.rectTransform, 0.05f, 0.64f, 0.95f, 0.90f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            cb.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.6f);
            btn.colors = cb;

            go.AddComponent<UiSpringBounce>();

            labelComponent = CreateText(go.transform, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold, true, 16);
            StretchFull(labelComponent.rectTransform, 18f, 10f);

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
            ApplyRoundedStyle(bg, false);
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = EiraniaTheme.DeepNavy;
            outline.effectDistance = new Vector2(2.5f, -2.5f);

            InputField field = go.AddComponent<InputField>();
            field.characterLimit = characterLimit;

            Text placeholder = CreateText(go.transform, "Placeholder", placeholderText, fontSize, EiraniaTheme.MutedSlate, TextAnchor.MiddleLeft, FontStyle.Italic, false);
            StretchFull(placeholder.rectTransform, 16f, 6f);

            Text inputText = CreateText(go.transform, "Text", string.Empty, fontSize, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            StretchFull(inputText.rectTransform, 16f, 6f);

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
            ApplyRoundedStyle(bg, true);
            bg.rectTransform.anchorMin = new Vector2(0f, 0.30f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.70f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.30f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.70f);
            fillAreaRt.offsetMin = new Vector2(10f, 0f);
            fillAreaRt.offsetMax = new Vector2(-10f, 0f);

            Image fill = CreatePanel(fillArea.transform, "Fill", EiraniaTheme.SkyBlue);
            ApplyRoundedStyle(fill, true);
            StretchFull(fill.rectTransform);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
            StretchFull(handleAreaRt, 18f, 0f);

            Image handle = CreatePanel(handleArea.transform, "Handle", EiraniaTheme.SunGold);
            handle.sprite = CircleSprite;
            handle.rectTransform.sizeDelta = new Vector2(46f, 46f);
            Outline ho = handle.gameObject.AddComponent<Outline>();
            ho.effectColor = EiraniaTheme.DeepNavy;
            ho.effectDistance = new Vector2(2.5f, -2.5f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.value = value;
            return slider;
        }

        private static readonly Dictionary<string, Sprite> _iconCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Loads a PNG icon from Resources/Icons/{iconName} as a Sprite (works regardless of TextureImporter mode).
        /// </summary>
        public static Sprite LoadIconSprite(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return null;
            Sprite cached;
            if (_iconCache.TryGetValue(iconName, out cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>("Icons/" + iconName);
            if (tex == null)
            {
                _iconCache[iconName] = null;
                return null;
            }
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "Spr_" + iconName;
            _iconCache[iconName] = sp;
            return sp;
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
