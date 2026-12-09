using UnityEngine;

namespace AetherRift
{
    /// <summary>Isometric MOBA camera with editor mouse controls and touch-friendly public pan/zoom methods.</summary>
    public sealed class MobaCameraRig : MonoBehaviour
    {
        public static MobaCameraRig Active { get; private set; }
        public Transform target;
        [Min(20f)] public float height = 78f;
        [Range(35f, 78f)] public float pitch = 58f;
        [Min(10f)] public float panSpeed = 32f;
        [Min(20f)] public float minHeight = 42f;
        [Min(100f)] public float maxHeight = 105f;
        public Vector2 arenaBounds = new Vector2(57f, 42f);
        private Vector2 touchPan;
        private float shakeRemaining;
        private float shakeDuration;
        private float shakeStrength;

        private void OnEnable() { Active = this; }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 focus = target.position;
#if (UNITY_EDITOR || UNITY_STANDALONE) && ENABLE_LEGACY_INPUT_MANAGER
            float x = Input.GetAxisRaw("Horizontal");
            float z = Input.GetAxisRaw("Vertical");
            focus += new Vector3(x, 0f, z) * panSpeed * Time.deltaTime;
            if (Input.mouseScrollDelta.y != 0f) Zoom(-Input.mouseScrollDelta.y * 4f);
#endif
            focus += new Vector3(touchPan.x, 0f, touchPan.y) * panSpeed * Time.deltaTime;
            touchPan = Vector2.zero;
            focus.x = Mathf.Clamp(focus.x, -arenaBounds.x, arenaBounds.x);
            focus.z = Mathf.Clamp(focus.z, -arenaBounds.y, arenaBounds.y);
            Vector3 cameraPosition = focus + Vector3.up * height + Vector3.back * (height * 0.60f);
            if (shakeRemaining > 0f)
            {
                shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.deltaTime);
                float envelope = shakeDuration <= 0f ? 0f : shakeRemaining / shakeDuration;
                float phase = Time.unscaledTime * 47f;
                Vector3 shake = new Vector3(Mathf.Sin(phase), Mathf.Cos(phase * 0.83f), 0f) * shakeStrength * envelope;
                cameraPosition += shake;
            }
            else shakeStrength = 0f;
            transform.position = cameraPosition;
            transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public void Pan(Vector2 normalizedDirection) { touchPan = Vector2.ClampMagnitude(normalizedDirection, 1f); }
        public void AddImpactShake(float intensity, float duration)
        {
            intensity = Mathf.Clamp(intensity, 0f, 0.8f);
            duration = Mathf.Clamp(duration, 0.03f, 0.5f);
            shakeStrength = Mathf.Clamp(shakeStrength + intensity, 0f, 0.85f);
            shakeRemaining = Mathf.Max(shakeRemaining, duration);
            shakeDuration = Mathf.Max(shakeDuration, duration);
        }
        public void Zoom(float delta) { height = Mathf.Clamp(height + delta, minHeight, maxHeight); }

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }
    }
}
