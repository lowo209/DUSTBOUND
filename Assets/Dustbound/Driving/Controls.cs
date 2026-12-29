using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustbound
{
    public static class Controls
    {
        public static Keyboard Keys => Keyboard.current;
        public static Gamepad Pad => Gamepad.current;
        public static Mouse Mouse => UnityEngine.InputSystem.Mouse.current;

        public static bool Press(Key key) => Keys != null && Keys[key].wasPressedThisFrame;

        public static bool Held(Key key) => Keys != null && Keys[key].isPressed;

        public static bool Display => Press(Key.H) || Pad != null && Pad.dpad.down.wasPressedThisFrame;
        public static bool Retry => Held(Key.T) || Pad != null && Pad.dpad.up.isPressed;
        public static bool RetryPressed => Press(Key.T) || Pad != null && Pad.dpad.up.wasPressedThisFrame;
        public static bool NextStage => Press(Key.N) || Pad != null && Pad.buttonWest.wasPressedThisFrame;
        public static bool Reset => Press(Key.R) || Pad != null && Pad.buttonNorth.wasPressedThisFrame;
        public static bool View => Press(Key.C) || Pad != null && Pad.rightShoulder.wasPressedThisFrame;
        public static bool Rear => Held(Key.V) || Pad != null && Pad.leftShoulder.isPressed;
        public static bool Back =>
            Press(Key.Escape)
            || Pad != null && (Pad.startButton.wasPressedThisFrame || Pad.buttonEast.wasPressedThisFrame);
        public static bool Accept =>
            Press(Key.Enter) || Press(Key.NumpadEnter) || Pad != null && Pad.buttonSouth.wasPressedThisFrame;
        public static bool Photo => Press(Key.P) || Pad != null && Pad.selectButton.wasPressedThisFrame;

        public static DriveInput Drive(float dead)
        {
            float x = (Held(Key.D) || Held(Key.RightArrow) ? 1 : 0) - (Held(Key.A) || Held(Key.LeftArrow) ? 1 : 0);
            float g = Held(Key.W) || Held(Key.UpArrow) ? 1 : 0,
                b = Held(Key.S) || Held(Key.DownArrow) ? 1 : 0,
                h = Held(Key.Space) ? 1 : 0;
            var p = Pad;
            if (p != null)
            {
                float axis = p.leftStick.x.ReadUnprocessedValue();
                if (x == 0)
                    x = Mathf.Sign(axis) * Mathf.InverseLerp(dead, .98f, Mathf.Abs(axis));
                g = Mathf.Max(g, p.rightTrigger.ReadValue());
                b = Mathf.Max(b, p.leftTrigger.ReadValue());
                if (p.buttonSouth.isPressed || p.buttonWest.isPressed)
                    h = 1;
            }
            return new DriveInput(x, g, b, h);
        }
    }
}
