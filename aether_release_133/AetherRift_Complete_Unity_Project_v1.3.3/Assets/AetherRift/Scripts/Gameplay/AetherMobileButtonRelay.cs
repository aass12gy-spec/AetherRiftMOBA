using UnityEngine;

namespace AetherRift
{
    /// <summary>UI Button and virtual-joystick event bridge for Android touch controls.</summary>
    public sealed class AetherMobileButtonRelay : MonoBehaviour
    {
        [SerializeField] private AetherPlayerController player;
        private Vector2 currentMove;

        public void SetMoveX(float value) { currentMove.x = Mathf.Clamp(value, -1f, 1f); PushMove(); }
        public void SetMoveY(float value) { currentMove.y = Mathf.Clamp(value, -1f, 1f); PushMove(); }
        public void SetMove(Vector2 value) { currentMove = Vector2.ClampMagnitude(value, 1f); PushMove(); }
        public void StopMove() { currentMove = Vector2.zero; PushMove(); }
        public void Aim(Vector2 value) { if (player != null) player.SetAimInput(value); }
        public void CastSlot0() { if (player != null) player.CastAbility(0); }
        public void CastSlot1() { if (player != null) player.CastAbility(1); }
        public void CastSlot2() { if (player != null) player.CastAbility(2); }
        public void CastUltimate() { if (player != null) player.CastAbility(3); }
        public void BasicAttack() { if (player != null) player.BasicAttackNearest(); }

        public void Bind(AetherPlayerController controller) { player = controller; }
        private void PushMove() { if (player != null) player.SetMoveInput(currentMove); }
    }
}
