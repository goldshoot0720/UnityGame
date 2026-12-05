// Mobile / touch controls: a virtual joystick (arrow keys) and per-game buttons that inject
// virtual key presses into In, so every game's keyboard logic works unchanged on phones and
// touch browsers. Taps outside the controls still act as the mouse (IMGUI buttons, tap-to-play).
using System.Collections.Generic;
using UnityEngine;

namespace MoeGames
{
    /// <summary>A game's touch layout: optional joystick and buttons (label → key).</summary>
    public class TouchLayout
    {
        public bool Joystick = true;
        /// <summary>Joystick only drives left/right (e.g. kart steering).</summary>
        public bool HorizontalOnly;
        /// <summary>Track one finger on the playfield separately from fingers on the buttons.</summary>
        public bool DragPlayfield;
        public readonly List<(string label, KeyCode key)> Buttons = new List<(string, KeyCode)>();
        public TouchLayout Button(string label, KeyCode key) { Buttons.Add((label, key)); return this; }
        public static TouchLayout TapOnly => new TouchLayout { Joystick = false };
    }

    [DefaultExecutionOrder(-1000)]
    public class TouchPad : MonoBehaviour
    {
        static TouchPad inst;
        static readonly HashSet<KeyCode> held = new HashSet<KeyCode>(), prevHeld = new HashSet<KeyCode>();
        static readonly HashSet<KeyCode> canceled = new HashSet<KeyCode>();
        /// <summary>True once a touch has been seen (or on a mobile platform): the overlay is shown.</summary>
        public static bool Active { get; private set; }
        /// <summary>True while a finger that started on a control is down (the simulated mouse is ignored).</summary>
        public static bool PointerOnControls { get; private set; }
        static TouchLayout Layout => App.I && App.I.Current ? App.I.Current.Touch : null;
        internal static bool HasToolbar => Active && App.I && App.I.Current && !RotationRequired;
        public static bool HasTouches { get; private set; }
        static int dragFinger = -1;
        static Vector2 dragPosition;
        public static bool TryGetDrag(out Vector2 screen)
        {
            screen = dragPosition;
            return dragFinger >= 0 && !In.Blocked;
        }
        public static bool RotationRequired => Active && Screen.height > Screen.width;
        static TouchLayout previousLayout;
        static bool wasGuide, backClick;
        static Vector2 stickCenter, stickPos;
        static int stickFinger = -1;
        static readonly Dictionary<int, KeyCode> fingerKeys = new Dictionary<int, KeyCode>();
        static readonly HashSet<int> controlFingers = new HashSet<int>();

        public static void Ensure()
        {
            if (inst) return;
            var go = new GameObject("MoeTouchPad");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<TouchPad>();
            Active = Application.isMobilePlatform;
#if ENABLE_LEGACY_INPUT_MANAGER
            Input.multiTouchEnabled = true;
#endif
        }

        public static bool Held(KeyCode k) => Active && held.Contains(k);
        public static bool Down(KeyCode k) => Active && held.Contains(k) && !prevHeld.Contains(k);
        public static bool Up(KeyCode k) => Active && !held.Contains(k) && prevHeld.Contains(k) && !canceled.Contains(k);

        // ── layout geometry in GUI (virtual) coordinates ──
        const float StickR = 90f, KnobR = 38f, BtnR = 46f;
        static Vector2 StickHome => new Vector2(150, Gui.H - 150);
        static Rect BackRect => new Rect(Gui.W - 104, -HudFrame.ToolbarHeight + 5, 96, HudFrame.ToolbarHeight - 10);
        static Rect GuideRect => new Rect(BackRect.x - 104, BackRect.y, 96, BackRect.height);

        static Rect ButtonRect(int index)
        {
            int row = index / 3, col = index % 3;
            float x = Gui.W - 90 - col * (BtnR * 2 + 18) - row * 30, y = Gui.H - 90 - row * (BtnR * 2 + 14);
            return new Rect(x - BtnR, y - BtnR, BtnR * 2, BtnR * 2);
        }

        static Vector2 ToGui(Vector2 screen) => Gui.ScreenToGui(screen);

#if ENABLE_LEGACY_INPUT_MANAGER
        static readonly System.Func<int, Touch> nativeTouch = Input.GetTouch;
        void Update() => ReadTouches(Input.touchCount, nativeTouch);
#endif

        static void ReadTouches(int count, System.Func<int, Touch> sample)
        {
            prevHeld.Clear();
            foreach (var k in held) prevHeld.Add(k);
            held.Clear();
            canceled.Clear();
            HasTouches = count > 0;
            if (HasTouches) Active = true;
            if (!Active) { PointerOnControls = false; return; }
            bool guide = GuideBook.IsOpen;
            var layout = Layout;
            if (layout != previousLayout || guide != wasGuide || RotationRequired)
            {
                held.Clear();
                prevHeld.Clear();
                fingerKeys.Clear();
                stickFinger = dragFinger = -1;
                previousLayout = layout;
                wasGuide = guide;
            }
            bool anyOnControls = false;
            for (int i = 0; i < count; i++)
            {
                var t = sample(i);
                var p = ToGui(t.position);
                if (t.phase == TouchPhase.Began && !RotationRequired)
                {
                    if (HasToolbar && (BackRect.Contains(p) || (!guide && GuideRect.Contains(p))))
                    {
                        fingerKeys[t.fingerId] = BackRect.Contains(p) ? KeyCode.Escape : KeyCode.G;
                        controlFingers.Add(t.fingerId);
                    }
                    else if (!guide && layout != null && Gui.Frame.Pixels.Contains(t.position))
                    {
                        for (int j = 0; j < layout.Buttons.Count; j++)
                            if (Vector2.Distance(p, ButtonRect(j).center) < BtnR * 1.15f)
                            {
                                fingerKeys[t.fingerId] = layout.Buttons[j].key;
                                controlFingers.Add(t.fingerId);
                                break;
                            }
                        if (!controlFingers.Contains(t.fingerId) && layout.Joystick && stickFinger < 0 && Vector2.Distance(p, StickHome) <= StickR * 1.35f)
                        {
                            stickFinger = t.fingerId;
                            stickCenter = p;
                            stickPos = p;
                            controlFingers.Add(t.fingerId);
                        }
                        if (layout.DragPlayfield && dragFinger < 0 && !controlFingers.Contains(t.fingerId))
                            dragFinger = t.fingerId;
                    }
                }
                bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (t.fingerId == dragFinger)
                {
                    dragPosition = t.position;
                    if (ended) dragFinger = -1;
                }
                if (t.fingerId == stickFinger)
                {
                    stickPos = p;
                    if (ended) stickFinger = -1;
                }
                if (fingerKeys.TryGetValue(t.fingerId, out var key))
                {
                    if (!ended) held.Add(key);
                    else
                    {
                        if (t.phase == TouchPhase.Canceled) canceled.Add(key);
                        fingerKeys.Remove(t.fingerId);
                    }
                }
                if (controlFingers.Contains(t.fingerId))
                {
                    anyOnControls = true;
                    if (ended) controlFingers.Remove(t.fingerId);
                }
            }
            if (!HasTouches)
            {
                foreach (var key in fingerKeys.Values) canceled.Add(key);
                stickFinger = dragFinger = -1;
                fingerKeys.Clear();
                controlFingers.Clear();
            }
            if (stickFinger >= 0 && layout != null)
            {
                var d = stickPos - stickCenter;
                if (d.magnitude > StickR) { d = d.normalized * StickR; }
                float dead = StickR * 0.3f;
                if (d.x < -dead) held.Add(KeyCode.LeftArrow);
                if (d.x > dead) held.Add(KeyCode.RightArrow);
                if (!layout.HorizontalOnly)
                {
                    if (d.y < -dead) held.Add(KeyCode.UpArrow);
                    if (d.y > dead) held.Add(KeyCode.DownArrow);
                }
            }
            if (backClick && HasToolbar && !guide) held.Add(KeyCode.Escape);
            backClick = false;
            PointerOnControls = anyOnControls;
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            stickFinger = dragFinger = -1;
            held.Clear();
            prevHeld.Clear();
            fingerKeys.Clear();
            controlFingers.Clear();
            backClick = HasTouches = PointerOnControls = false;
        }

        /// <summary>Drawn by App on top of everything.</summary>
        internal static void Draw()
        {
            if (!Active) return;
            var frame = Gui.Frame;
            // Cover the pixels outside the safe area, including the camera's previous viewport after rotation.
            var topLeft = frame.ToGui(new Vector2(0, Screen.height));
            var bottomRight = frame.ToGui(new Vector2(Screen.width, 0));
            float top = HasToolbar ? -HudFrame.ToolbarHeight : 0;
            if (topLeft.x < 0) Gui.Rect(topLeft.x, topLeft.y, -topLeft.x, bottomRight.y - topLeft.y, ArcadeHub.Ink);
            if (bottomRight.x > Gui.W) Gui.Rect(Gui.W, topLeft.y, bottomRight.x - Gui.W, bottomRight.y - topLeft.y, ArcadeHub.Ink);
            if (topLeft.y < top) Gui.Rect(0, topLeft.y, Gui.W, top - topLeft.y, ArcadeHub.Ink);
            if (bottomRight.y > Gui.H) Gui.Rect(0, Gui.H, Gui.W, bottomRight.y - Gui.H, ArcadeHub.Ink);
            if (RotationRequired)
            {
                Gui.Rect(0, 0, Gui.W, Gui.H, new Color(0, 0, 0, 0.85f));
                Gui.Label("請將手機轉為橫向", Gui.W / 2, Gui.H / 2 - 20, 40, Js.Hex("#ffe066"), 0.5f, 0.5f, Color.black);
                var phone = new Rect(Gui.W / 2 - 48, Gui.H / 2 + 30, 96, 50);
                Gui.Panel(phone, ArcadeHub.Ink, ArcadeHub.Paper);
                Gui.Circle(phone.xMax - 11, phone.center.y, 3, ArcadeHub.Lime);
                return;
            }
            var faint = new Color(1, 1, 1, 0.18f);
            var ring = new Color(1, 1, 1, 0.45f);
            if (HasToolbar)
            {
                Gui.Rect(0, top, Gui.W, HudFrame.ToolbarHeight, ArcadeHub.Ink);
                Gui.Label(App.I.Current.Info.Title, 18, top * .5f, 20, ArcadeHub.Paper, 0, .5f);
                if (!GuideBook.IsOpen)
                {
                    if (Gui.Button(GuideRect, "指南", 19, ArcadeHub.Ink)) GuideBook.OpenCurrent();
                    if (Gui.Button(BackRect, "返回", 19, ArcadeHub.Ink)) backClick = true;
                }
                else
                {
                    Gui.BeginModal();
                    if (Gui.Button(BackRect, "繼續", 19, ArcadeHub.Ink)) GuideBook.Close();
                    Gui.EndModal();
                }
            }
            if (GuideBook.IsOpen || Layout == null) return;
            if (Layout.Joystick)
            {
                var c = stickFinger >= 0 ? stickCenter : StickHome;
                Gui.Circle(c.x, c.y, StickR, faint);
                Gui.Ring(c.x, c.y, StickR, 3, ring);
                var k = stickFinger >= 0 ? c + Vector2.ClampMagnitude(stickPos - stickCenter, StickR) : c;
                Gui.Circle(k.x, k.y, KnobR, new Color(1, 1, 1, 0.5f));
            }
            for (int i = 0; i < Layout.Buttons.Count; i++)
            {
                var b = Layout.Buttons[i];
                var center = ButtonRect(i).center;
                bool on = held.Contains(b.key);
                Gui.Circle(center.x, center.y, BtnR, on ? new Color(1, 0.9f, 0.4f, 0.6f) : faint);
                Gui.Ring(center.x, center.y, BtnR, 3, ring);
                Gui.Label(b.label, center.x, center.y, b.label.Length > 2 ? 16 : 20, Color.white, 0.5f, 0.5f, Color.black);
            }
        }
    }
}
