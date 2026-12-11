using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VerityShooter.Core
{
    /// <summary>
    /// Small input facade. Gameplay uses the new Input System when it is enabled and
    /// gracefully falls back to the legacy Input Manager while the editor is being
    /// restarted after switching Active Input Handling to "Both".
    /// </summary>
    public static class InputAdapter
    {
        public static Vector2 Move { get; private set; }
        public static Vector2 Look { get; private set; }
        public static bool JumpPressed { get; private set; }
        public static bool SprintHeld { get; private set; }
        public static bool CrouchHeld { get; private set; }
        public static bool FireHeld { get; private set; }
        public static bool FirePressed { get; private set; }
        public static bool ReloadPressed { get; private set; }
        public static bool PausePressed { get; private set; }
        public static bool InteractPressed { get; private set; }
        public static bool ColaPressed { get; private set; }
        public static bool TurretPressed { get; private set; }
        public static bool HealPressed { get; private set; }
        public static bool BossCheatPressed { get; private set; }
        public static int WeaponSlotPressed { get; private set; } = -1;

        public static void Poll()
        {
            Move = Vector2.zero;
            Look = Vector2.zero;
            JumpPressed = false;
            SprintHeld = false;
            CrouchHeld = false;
            FireHeld = false;
            FirePressed = false;
            ReloadPressed = false;
            PausePressed = false;
            InteractPressed = false;
            ColaPressed = false;
            TurretPressed = false;
            HealPressed = false;
            BossCheatPressed = false;
            WeaponSlotPressed = -1;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;

            if (kb != null)
            {
                float x = 0f;
                float y = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
                Move = new Vector2(x, y);

                JumpPressed = kb.spaceKey.wasPressedThisFrame;
                SprintHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                CrouchHeld = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
                ReloadPressed = kb.rKey.wasPressedThisFrame;
                PausePressed = kb.escapeKey.wasPressedThisFrame;
                InteractPressed = kb.eKey.wasPressedThisFrame;
                ColaPressed = kb.qKey.wasPressedThisFrame;
                TurretPressed = kb.fKey.wasPressedThisFrame;
                HealPressed = kb.gKey.wasPressedThisFrame;
                BossCheatPressed = kb.vKey.wasPressedThisFrame;

                if (kb.digit1Key.wasPressedThisFrame) WeaponSlotPressed = 0;
                else if (kb.digit2Key.wasPressedThisFrame) WeaponSlotPressed = 1;
                else if (kb.digit3Key.wasPressedThisFrame) WeaponSlotPressed = 2;
                else if (kb.digit4Key.wasPressedThisFrame) WeaponSlotPressed = 3;
                else if (kb.digit5Key.wasPressedThisFrame) WeaponSlotPressed = 4;
                else if (kb.digit6Key.wasPressedThisFrame) WeaponSlotPressed = 5;
            }

            if (mouse != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Look = mouse.delta.ReadValue();
                }
                FireHeld = mouse.leftButton.isPressed;
                FirePressed = mouse.leftButton.wasPressedThisFrame;
            }

            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f) Move = stick;
                if (pad.rightStick.ReadValue().sqrMagnitude > 0.04f)
                {
                    Look += pad.rightStick.ReadValue() * 9f;
                }
                JumpPressed |= pad.buttonSouth.wasPressedThisFrame;
                SprintHeld |= pad.leftStickButton.isPressed;
                CrouchHeld |= pad.buttonEast.isPressed;
                FireHeld |= pad.rightTrigger.ReadValue() > 0.35f;
                FirePressed |= pad.rightTrigger.wasPressedThisFrame;
                ReloadPressed |= pad.buttonWest.wasPressedThisFrame;
                PausePressed |= pad.startButton.wasPressedThisFrame;
                InteractPressed |= pad.buttonNorth.wasPressedThisFrame;
                if (pad.dpad.up.wasPressedThisFrame) WeaponSlotPressed = 0;
                if (pad.dpad.right.wasPressedThisFrame) WeaponSlotPressed = 1;
                if (pad.dpad.down.wasPressedThisFrame) WeaponSlotPressed = 2;
                if (pad.dpad.left.wasPressedThisFrame) WeaponSlotPressed = 3;
            }
#else
            float x = 0f;
            float y = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            Move = new Vector2(x, y);

            JumpPressed = Input.GetKeyDown(KeyCode.Space);
            SprintHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            CrouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            ReloadPressed = Input.GetKeyDown(KeyCode.R);
            PausePressed = Input.GetKeyDown(KeyCode.Escape);
            InteractPressed = Input.GetKeyDown(KeyCode.E);
            ColaPressed = Input.GetKeyDown(KeyCode.Q);
            TurretPressed = Input.GetKeyDown(KeyCode.F);
            HealPressed = Input.GetKeyDown(KeyCode.G);
            BossCheatPressed = Input.GetKeyDown(KeyCode.V);
            FireHeld = Input.GetMouseButton(0);
            FirePressed = Input.GetMouseButtonDown(0);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 12f;
            }

            for (int i = 0; i < 6; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    WeaponSlotPressed = i;
                    break;
                }
            }
#endif
        }
    }
}
