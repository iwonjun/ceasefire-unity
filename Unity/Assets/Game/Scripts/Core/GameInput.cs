using UnityEngine;
using UnityEngine.InputSystem;

namespace Ceasefire
{
    /// <summary>키보드·마우스와 게임패드를 한 형태로 모은다. 자동 시험은 Bot을 켜고 값을 직접 넣는다.</summary>
    public static class GameInput
    {
        public struct State
        {
            public Vector2 Move, Look; // Look은 이번 프레임에 돌릴 각도
            public bool Boost, Dash, Jump, Hover, Fire, Saber, Pod, Coolant, Vent, Focus;
        }
        public static bool Bot; public static State BotState; public static bool BotNext;
        public static bool UsingPad { get; private set; }
        static int frame = -1; static State now;

        public static State Now
        {
            get
            {
                if (Bot) return BotState;
                if (frame == Time.frameCount) return now;
                frame = Time.frameCount; now = Read(); return now;
            }
        }
        static State Read()
        {
            var s = new State(); var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
            if (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.2f || g.rightStick.ReadValue().sqrMagnitude > 0.2f || g.buttonSouth.isPressed || g.rightTrigger.isPressed)) UsingPad = true;
            if (k != null && k.anyKey.isPressed || m != null && (m.delta.ReadValue().sqrMagnitude > 9 || m.leftButton.isPressed)) UsingPad = false;
            if (k != null)
            {
                s.Move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                s.Boost = k.leftShiftKey.isPressed; s.Dash = k.leftShiftKey.wasPressedThisFrame; s.Jump = k.spaceKey.wasPressedThisFrame; s.Hover = k.spaceKey.isPressed;
                s.Saber = k.fKey.wasPressedThisFrame; s.Pod = k.qKey.wasPressedThisFrame; s.Coolant = k.eKey.wasPressedThisFrame; s.Vent = k.rKey.wasPressedThisFrame; s.Focus = k.zKey.wasPressedThisFrame;
            }
            float flip = Settings.InvertY ? -1 : 1;
            if (m != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var d = m.delta.ReadValue() * (0.075f * Settings.Mouse); s.Look = new Vector2(d.x, d.y * flip);
                s.Fire |= m.leftButton.isPressed; s.Saber |= m.rightButton.wasPressedThisFrame; s.Focus |= m.middleButton.wasPressedThisFrame;
            }
            if (g != null)
            {
                var mv = g.leftStick.ReadValue(); if (mv.sqrMagnitude > 0.03f) s.Move = mv;
                var lk = g.rightStick.ReadValue(); s.Look += new Vector2(lk.x * Mathf.Abs(lk.x), lk.y * Mathf.Abs(lk.y) * 0.7f * flip) * (210 * Settings.Pad * Time.unscaledDeltaTime);
                s.Boost |= g.leftTrigger.isPressed; s.Dash |= g.leftTrigger.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame; s.Jump |= g.buttonSouth.wasPressedThisFrame; s.Hover |= g.buttonSouth.isPressed;
                s.Fire |= g.rightTrigger.isPressed; s.Saber |= g.buttonWest.wasPressedThisFrame; s.Pod |= g.rightShoulder.wasPressedThisFrame; s.Coolant |= g.leftShoulder.wasPressedThisFrame; s.Vent |= g.buttonNorth.wasPressedThisFrame; s.Focus |= g.rightStickButton.wasPressedThisFrame || g.dpad.up.wasPressedThisFrame;
            }
            if (s.Move.sqrMagnitude > 1) s.Move.Normalize();
            return s;
        }
        /// <summary>대화를 넘기는 입력</summary>
        public static bool Next
        {
            get
            {
                if (Bot) { bool n = BotNext; BotNext = false; return n; }
                var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
                return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame) || m != null && m.leftButton.wasPressedThisFrame || g != null && g.buttonSouth.wasPressedThisFrame;
            }
        }
        public static bool FastForward => !Bot && (Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed || Gamepad.current != null && Gamepad.current.buttonNorth.isPressed);
        public static bool Pause => !Bot && (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        public static string Key(string action)
        {
            if (UsingPad) switch (action) { case "fire": return "RT"; case "saber": return "X"; case "pod": return "RB"; case "coolant": return "LB"; case "vent": return "Y"; case "dash": return "LT"; case "jump": return "A"; case "focus": return "R3"; case "move": return "왼쪽 스틱"; case "look": return "오른쪽 스틱"; case "next": return "A"; case "skip": return "Y"; }
            else switch (action) { case "fire": return "왼쪽 클릭"; case "saber": return "오른쪽 클릭"; case "pod": return "Q"; case "coolant": return "E"; case "vent": return "R"; case "dash": return "Shift"; case "jump": return "Space"; case "focus": return "Z"; case "move": return "W A S D"; case "look": return "마우스"; case "next": return "Space"; case "skip": return "Ctrl"; }
            return action;
        }
    }
}
