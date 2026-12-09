using UnityEngine;

namespace AetherRift
{
    /// <summary>Keeps touch HUD elements inside the platform safe area on notched displays.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherSafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private int lastWidth;
        private int lastHeight;

        private void Awake()
        {
            rectTransform = transform as RectTransform;
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight || Screen.safeArea != lastSafeArea)
                ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            if (rectTransform == null) rectTransform = transform as RectTransform;
            if (rectTransform == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            rectTransform.anchorMin = new Vector2(min.x / Screen.width, min.y / Screen.height);
            rectTransform.anchorMax = new Vector2(max.x / Screen.width, max.y / Screen.height);
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            lastSafeArea = safe;
            lastWidth = Screen.width;
            lastHeight = Screen.height;
        }
    }
}
