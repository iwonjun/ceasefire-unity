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
            public bool Boost, Dash, Roll, Jump, Hover, Fire, Saber, SaberHeld, Pod, Coolant, Vent, Focus, Aim, Missile, Flare, Back, Gun, Blade, PrimaryDown, Use, UseHeld, Shoulder; public float Zoom; // Back은 등 뒤를 돌아보는 동안, Aim, SaberHeld, Missile은 누르고 있는 동안, Zoom은 이번 프레임의 휠(정조준이면 배율, 아니면 바꿔 들기), Gun과 Blade는 총과 칼을 바로 고르는 것
        }
        /// <summary>창 없는 시험에서는 마우스가 잠기지 않는다. 그래도 마우스를 읽게 한다</summary>
        public static bool Loose; public static bool Bot; public static State BotState; public static bool BotNext;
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
            if (k != null && k.anyKey.isPressed || m != null && (m.delta.ReadValue().sqrMagnitude > 9 || m.leftButton.isPressed || m.scroll.ReadValue().y != 0)) UsingPad = false;
            if (k != null)
            {
                s.Move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                s.Boost = k.leftShiftKey.isPressed; s.Dash = k.leftShiftKey.wasPressedThisFrame; s.Roll = k.leftCtrlKey.wasPressedThisFrame || k.cKey.wasPressedThisFrame; s.Jump = k.spaceKey.wasPressedThisFrame; s.Hover = k.spaceKey.isPressed;
                s.UseHeld = k.fKey.isPressed; s.Use = k.fKey.wasPressedThisFrame; s.Shoulder = s.Use && s.Boost; s.Coolant = k.eKey.wasPressedThisFrame; s.Vent = k.rKey.wasPressedThisFrame; s.Focus = k.zKey.wasPressedThisFrame; s.Missile = k.qKey.isPressed || k.vKey.isPressed; s.Flare = k.xKey.wasPressedThisFrame; s.Back = k.tabKey.isPressed && !k.altKey.isPressed;
            }
            float flip = Settings.InvertY ? -1 : 1;
            if (m != null && (Loose || Cursor.lockState == CursorLockMode.Locked))
            {
                var d = m.delta.ReadValue() * (0.075f * Settings.Mouse); s.Look = new Vector2(d.x, d.y * flip);
                s.PrimaryDown = m.leftButton.wasPressedThisFrame; s.Fire |= m.leftButton.isPressed; s.Aim |= m.rightButton.isPressed; s.Zoom = m.scroll.ReadValue().y; s.Focus |= m.middleButton.wasPressedThisFrame;
            }
            if (g != null)
            {
                var mv = g.leftStick.ReadValue(); if (mv.sqrMagnitude > 0.03f) s.Move = mv;
                var lk = g.rightStick.ReadValue(); s.Look += new Vector2(lk.x * Mathf.Abs(lk.x), lk.y * Mathf.Abs(lk.y) * 0.7f * flip) * (210 * Settings.Pad * Time.unscaledDeltaTime);
                s.Aim |= g.leftTrigger.isPressed; if (g.dpad.right.wasPressedThisFrame) s.Zoom = 1; if (g.dpad.left.wasPressedThisFrame) s.Zoom = -1; s.Boost |= g.buttonEast.isPressed || g.leftStickButton.isPressed; s.Roll |= g.buttonEast.wasPressedThisFrame; s.Dash |= g.leftStickButton.wasPressedThisFrame; s.Jump |= g.buttonSouth.wasPressedThisFrame; s.Hover |= g.buttonSouth.isPressed;
                s.Fire |= g.rightTrigger.isPressed; s.Saber |= g.buttonWest.wasPressedThisFrame; s.SaberHeld |= g.buttonWest.isPressed; s.Coolant |= g.leftShoulder.wasPressedThisFrame; s.Vent |= g.buttonNorth.wasPressedThisFrame; s.Focus |= g.rightStickButton.wasPressedThisFrame; s.Missile |= g.rightShoulder.isPressed || g.dpad.up.isPressed; s.Flare |= g.dpad.down.wasPressedThisFrame; s.Back |= g.selectButton.isPressed;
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
        /// <summary>대화를 넘기는 단추를 누르고 있다. 12번의 스위치를 내릴 때 쓴다</summary>
        public static bool Grip
        {
            get
            {
                if (Bot) return BotGrip; var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
                return k != null && (k.spaceKey.isPressed || k.enterKey.isPressed || k.fKey.isPressed) || m != null && m.leftButton.isPressed || g != null && g.buttonSouth.isPressed;
            }
        }
        public static bool BotGrip;
        public static bool InteractHeld => Now.UseHeld || Now.SaberHeld;
        public static bool Interact => Now.Use || Now.Saber;
        public static bool FastForward => !Bot && (Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed || Gamepad.current != null && Gamepad.current.buttonNorth.isPressed);
        public static bool Pause => !Bot && (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        public static string Key(string action)
        {
            if (UsingPad) switch (action) { case "fire": return "RT"; case "aim": return "LT"; case "use": case "saber": return "X"; case "coolant": return "LB"; case "vent": return "Y"; case "dash": return "L3"; case "roll": return "B"; case "jump": return "A"; case "focus": return "R3"; case "missile": return "RB"; case "flare": return "십자키 아래"; case "move": return "왼쪽 스틱"; case "forward": return "왼쪽 스틱 위로"; case "look": return "오른쪽 스틱"; case "next": return "A"; case "skip": return "Y"; case "back": return "보기 단추"; case "swap": return "십자키 좌우"; case "rush": return "부스트 중 X"; }
            else switch (action) { case "fire": return "왼쪽 클릭"; case "aim": return "오른쪽 클릭"; case "use": return "F"; case "saber": return "왼쪽 클릭"; case "coolant": return "E"; case "vent": return "R"; case "dash": return "Shift"; case "roll": return "Ctrl"; case "jump": return "Space"; case "focus": return "Z"; case "missile": return "Q"; case "flare": return "X"; case "move": return "W A S D"; case "forward": return "W"; case "look": return "마우스"; case "next": return "Space"; case "skip": return "Ctrl"; case "back": return "Tab"; case "swap": return "휠"; case "rush": return "가속 중 F / 좌클릭"; }
            return action;
        }
    }
}
