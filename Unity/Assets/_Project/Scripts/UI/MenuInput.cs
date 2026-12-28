using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectTroll.UI
{
    /// <summary>
    /// Menu navigation from keyboard and gamepad, read once per frame in unscaled time (works
    /// while paused). Directions repeat when held.
    /// </summary>
    public static class MenuInput
    {
        public static bool Up, Down, Left, Right, Confirm, Back, Pause;

        private static int frame = -1;
        private static Vector2Int heldDir;
        private static float nextRepeat;
        private const float FirstDelay = 0.35f, RepeatEvery = 0.09f;

        public static void Poll()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            Up = Down = Left = Right = Confirm = Back = Pause = false;

            var kb = Keyboard.current;
            var pad = Gamepad.current;
            Vector2Int dir = Vector2Int.zero;
            if (kb != null)
            {
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) dir.y += 1;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) dir.y -= 1;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) dir.x -= 1;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) dir.x += 1;
                Confirm |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame
                           || kb.spaceKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame;
                Back |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame;
                Pause |= kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
            }
            if (pad != null)
            {
                Vector2 s = pad.leftStick.ReadValue();
                if (s.y > 0.5f || pad.dpad.up.isPressed) dir.y += 1;
                if (s.y < -0.5f || pad.dpad.down.isPressed) dir.y -= 1;
                if (s.x < -0.5f || pad.dpad.left.isPressed) dir.x -= 1;
                if (s.x > 0.5f || pad.dpad.right.isPressed) dir.x += 1;
                Confirm |= pad.buttonSouth.wasPressedThisFrame;
                Back |= pad.buttonEast.wasPressedThisFrame;
                Pause |= pad.startButton.wasPressedThisFrame;
            }
            dir.x = Mathf.Clamp(dir.x, -1, 1);
            dir.y = Mathf.Clamp(dir.y, -1, 1);

            float now = Time.unscaledTime;
            bool fire = false;
            if (dir != heldDir)
            {
                heldDir = dir;
                fire = dir != Vector2Int.zero;
                nextRepeat = now + FirstDelay;
            }
            else if (dir != Vector2Int.zero && now >= nextRepeat)
            {
                fire = true;
                nextRepeat = now + RepeatEvery;
            }
            if (fire)
            {
                Up = dir.y > 0; Down = dir.y < 0; Left = dir.x < 0; Right = dir.x > 0;
            }
        }
    }
}
