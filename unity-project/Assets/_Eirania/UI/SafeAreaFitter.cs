using UnityEngine;

namespace Eirania.UI
{
    /// <summary>
    /// Clamps a child panel to Screen.safeArea across Android aspect ratios (20:9 phone to 4:3 tablet).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private ScreenOrientation _lastOrientation;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea ||
                _lastScreenSize.x != Screen.width ||
                _lastScreenSize.y != Screen.height ||
                _lastOrientation != Screen.orientation)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_rect == null) _rect = GetComponent<RectTransform>();
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            _lastOrientation = Screen.orientation;

            ApplySafeAreaRect(safe, Screen.width, Screen.height);
        }

        public void ApplySafeAreaRect(Rect safe, int screenWidth, int screenHeight)
        {
            if (_rect == null) _rect = GetComponent<RectTransform>();
            if (screenWidth <= 0 || screenHeight <= 0) return;

            Vector2 anchorMin = new Vector2(Mathf.Clamp01(safe.x / screenWidth), Mathf.Clamp01(safe.y / screenHeight));
            Vector2 anchorMax = new Vector2(Mathf.Clamp01((safe.x + safe.width) / screenWidth), Mathf.Clamp01((safe.y + safe.height) / screenHeight));
            _rect.anchorMin = anchorMin;
            _rect.anchorMax = anchorMax;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
