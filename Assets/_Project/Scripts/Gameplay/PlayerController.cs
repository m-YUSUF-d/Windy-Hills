using UnityEngine;
using UnityEngine.InputSystem;

namespace WindyHills.Gameplay
{
    [RequireComponent(typeof(CharacterMotor2D), typeof(CombatController))]
    public class PlayerController : MonoBehaviour
    {
        private CharacterMotor2D _motor;
        private CombatController _combat;

        private void Awake()
        {
            _motor = GetComponent<CharacterMotor2D>();
            _combat = GetComponent<CombatController>();
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            float dir = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += 1f;

            _motor.SetMoveInput(dir);

            if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
            {
                _motor.RequestJump();
            }

            if (kb.jKey.wasPressedThisFrame) _combat.TryCastShadowBolt();
            if (kb.kKey.wasPressedThisFrame) _combat.TryPlaceSealTrap();
            if (kb.lKey.wasPressedThisFrame) _combat.TryTriggerShockwave();
        }
    }
}