using UnityEngine;
using UnityEngine.EventSystems;

namespace AetherRift
{
    /// <summary>UI EventSystem-driven virtual stick. It works with touch and mouse pointer events.</summary>
    public sealed class AetherVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private AetherPlayerController player;
        [SerializeField] private RectTransform handle;
        [SerializeField, Min(16f)] private float movementRange = 70f;
        private RectTransform root;
        private Vector2 value;
        private int activePointerId = int.MinValue;

        public void Initialize(AetherPlayerController controller, RectTransform handleTransform)
        {
            player = controller;
            handle = handleTransform;
            root = transform as RectTransform;
        }

        private void Awake()
        {
            root = transform as RectTransform;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId != int.MinValue && activePointerId != eventData.pointerId) return;
            activePointerId = eventData.pointerId;
            UpdateValue(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointerId) UpdateValue(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            activePointerId = int.MinValue;
            value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (player != null) player.SetMoveInput(Vector2.zero);
        }

        private void UpdateValue(PointerEventData eventData)
        {
            if (root == null) root = transform as RectTransform;
            if (root == null) return;
            Vector2 localPoint;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, eventData.position,
                eventData.pressEventCamera, out localPoint)) return;

            value = Vector2.ClampMagnitude(localPoint / Mathf.Max(16f, movementRange), 1f);
            if (handle != null) handle.anchoredPosition = value * movementRange;
            if (player != null) player.SetMoveInput(value);
        }
    }
}
