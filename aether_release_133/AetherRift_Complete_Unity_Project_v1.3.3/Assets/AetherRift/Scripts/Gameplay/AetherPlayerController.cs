using UnityEngine;

namespace AetherRift
{
    /// <summary>Touch-UI friendly player movement and four ability calls. UI buttons call the public methods.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherPlayerController : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float moveSpeed = 5.3f;
        [SerializeField] private Transform aimOrigin;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private AetherAbilityController abilities;
        private CharacterController characterController;
        private AetherNavigationMotor navigationMotor;
        private AetherUnitVitals vitals;
        private AetherHeroAnimationBridge animationBridge;
        private Vector2 moveInput;
        private Vector2 aimInput = Vector2.right;
        private readonly Collider[] targetBuffer = new Collider[48];

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            navigationMotor = GetComponent<AetherNavigationMotor>();
            if (navigationMotor == null) navigationMotor = gameObject.AddComponent<AetherNavigationMotor>();
            if (characterController == null) characterController = gameObject.AddComponent<CharacterController>();
            vitals = GetComponent<AetherUnitVitals>();
            abilities = abilities != null ? abilities : GetComponent<AetherAbilityController>();
            animationBridge = GetComponentInChildren<AetherHeroAnimationBridge>();
            if (gameplayCamera == null) gameplayCamera = Camera.main;
        }

        public void SetMoveInput(Vector2 value) { moveInput = Vector2.ClampMagnitude(value, 1f); }
        public void SetMoveSpeed(float value) { moveSpeed = Mathf.Max(0.5f, value); }
        public void AddMoveSpeed(float value) { moveSpeed = Mathf.Max(0.5f, moveSpeed + value); }
        public void SetAimInput(Vector2 value) { if (value.sqrMagnitude > 0.01f) aimInput = value.normalized; }
        public void ResetAfterRespawn()
        {
            moveInput = Vector2.zero;
            if (animationBridge != null) animationBridge.SetLocomotion(0f);
        }

        public void CastAbility(int slot)
        {
            if (abilities == null || vitals == null || !vitals.IsAlive) return;
            Vector3 forward = GetWorldDirection(aimInput);
            float range = abilities.GetCastRange(slot);
            Vector3 aimPoint = transform.position + forward * Mathf.Max(0.5f, Mathf.Min(7f, range * 0.82f));
            abilities.TryCast(slot, aimPoint);
        }

        public void BasicAction(AetherUnitVitals target)
        {
            if (vitals != null && vitals.IsAlive) vitals.TryBasicAttack(target);
        }

        public void BasicAttackNearest()
        {
            if (vitals == null || !vitals.IsAlive) return;
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, vitals.BasicRange + 1.5f, targetBuffer, Physics.AllLayers, QueryTriggerInteraction.Collide);
            AetherUnitVitals nearest = null;
            float distance = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                AetherUnitVitals candidate = targetBuffer[i] != null ? targetBuffer[i].GetComponentInParent<AetherUnitVitals>() : null;
                if (candidate == null || !candidate.IsAlive || candidate.Team == vitals.Team ||
                    (candidate.Team == AetherTeam.Neutral && candidate.UnitKind != AetherUnitKind.Neutral)) continue;
                float d = Vector3.Distance(transform.position, candidate.transform.position);
                if (d < distance) { distance = d; nearest = candidate; }
            }
            if (nearest != null) vitals.TryBasicAttack(nearest);
        }

        private void Update()
        {
            if (animationBridge == null) animationBridge = GetComponentInChildren<AetherHeroAnimationBridge>(true);
#if (UNITY_EDITOR || UNITY_STANDALONE) && ENABLE_LEGACY_INPUT_MANAGER
            if (moveInput.sqrMagnitude < 0.001f)
                moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
            if (vitals != null && !vitals.IsAlive)
            {
                moveInput = Vector2.zero;
                if (animationBridge != null) animationBridge.SetLocomotion(0f);
                return;
            }
            Vector3 direction = GetWorldDirection(moveInput);
            if (direction.sqrMagnitude > 0.001f)
            {
                direction = navigationMotor != null ? navigationMotor.GetSteeredDirection(direction) : direction;
                characterController.Move(direction * moveSpeed * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 12f * Time.deltaTime);
            }
            Vector3 horizontalVelocity = characterController.velocity;
            horizontalVelocity.y = 0f;
            if (animationBridge != null) animationBridge.SetLocomotion(horizontalVelocity.magnitude);
        }

        private Vector3 GetWorldDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.001f) return Vector3.zero;
            Vector3 forward = gameplayCamera != null ? gameplayCamera.transform.forward : Vector3.forward;
            Vector3 right = gameplayCamera != null ? gameplayCamera.transform.right : Vector3.right;
            forward.y = 0f; right.y = 0f;
            forward.Normalize(); right.Normalize();
            return (right * input.x + forward * input.y).normalized;
        }
    }
}
