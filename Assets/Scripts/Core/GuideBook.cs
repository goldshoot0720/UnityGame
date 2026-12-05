// In-game guide / strategy book (遊戲指南・攻略). Each game provides a GameGuide subclass in its
// own folder; the book opens from the hub, from any title screen, or with G, pauses the game
// (timeScale 0) and blocks game input while open. The same text exports to Docs/Guides/GameN.md.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MoeGames
{
    public abstract class GameGuide
    {
        public abstract int Number { get; }
        /// <summary>Tabs: (title, body). Body lines starting with "・" are bullets, "■" are sub-headings.</summary>
        public abstract (string title, string body)[] Sections { get; }

        public string ToMarkdown()
        {
            var info = Catalog.Get(Number);
            var sb = new StringBuilder();
            sb.Append("# ").Append(info?.Title ?? ("Game" + Number)).Append(" 遊戲指南・攻略\n\n");
            if (info != null) sb.Append("> ").Append(info.Genre).Append("｜").Append(info.Blurb).Append("\n\n");
            foreach (var (title, body) in Sections)
            {
                sb.Append("## ").Append(title).Append("\n\n");
                foreach (var raw in body.Split('\n'))
                {
                    string line = raw.TrimEnd();
                    if (line.StartsWith("■")) sb.Append("### ").Append(line.Substring(1).Trim()).Append('\n');
                    else if (line.StartsWith("・")) sb.Append("- ").Append(line.Substring(1).Trim()).Append('\n');
                    else sb.Append(line).Append('\n');
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }

    public static class GuideBook
    {
        static readonly Dictionary<int, GameGuide> guides = new Dictionary<int, GameGuide>();
        static bool scanned;
        public static bool IsOpen { get; private set; }
        static GameGuide open;
        static (string title, string body)[] sections;
        static string[] lines;
        static int tab;
        static bool dragging;
        static float measuredWidth = -1, totalHeight;
        static float[] heights;
        static void SelectTab(int index)
        {
            tab = index;
            lines = sections[index].body.Split('\n');
            scroll = 0;
            dragging = false;
            measuredWidth = -1;
        }
        static float scroll;
        static float savedScale = 1f;

        public static GameGuide Get(int n)
        {
            if (!scanned)
            {
                scanned = true;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    string an = asm.GetName().Name;
                    if (!an.StartsWith("MoeGames.Game") && an != "Assembly-CSharp") continue;
                    Type[] types;
                    try { types = asm.GetTypes(); }
                    catch (System.Reflection.ReflectionTypeLoadException e) { types = e.Types; }
                    foreach (var t in types)
                    {
                        if (t == null || t.IsAbstract || !typeof(GameGuide).IsAssignableFrom(t)) continue;
                        try
                        {
                            var g = (GameGuide)Activator.CreateInstance(t);
                            guides[g.Number] = g;
                        }
                        catch { /* skip broken guide */ }
                    }
                }
            }
            return guides.TryGetValue(n, out var gg) ? gg : null;
        }

        public static bool Has(int n) => Get(n) != null;

        public static void Open(int n)
        {
            var g = Get(n);
            if (g == null) { App.I?.Toast("這款遊戲的指南還在撰寫中"); return; }
            open = g;
            sections = g.Sections;
            SelectTab(0);
            if (!IsOpen) savedScale = Time.timeScale;
            IsOpen = true;
            Gui.ModalOpen = true;
            Time.timeScale = 0f;
            Gui.Swallow();
        }

        /// <summary>Open the guide of the running game (or the focused hub card).</summary>
        public static void OpenCurrent()
        {
            var app = App.I;
            if (app == null) return;
            Open(app.Current ? app.Current.Number : app.HubFocus + 1);
        }

        public static void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            open = null;
            In.ConsumeFrame();
            Gui.ModalOpen = false;
            Time.timeScale = savedScale;
            Gui.Swallow();
        }

        /// <summary>Called by App every frame (raw input, since game input is blocked).</summary>
        internal static void Tick()
        {
            if (!IsOpen)
            {
                if (!In.Blocked && In.RawDown(KeyCode.G)) OpenCurrent();
                return;
            }
            if (In.RawDown(KeyCode.Escape) || In.RawDown(KeyCode.G) || TouchPad.Down(KeyCode.Escape)) { Close(); return; }
            int n = sections.Length;
            if (In.RawDown(KeyCode.RightArrow) || In.RawDown(KeyCode.D) || In.RawDown(KeyCode.Tab)) SelectTab((tab + 1) % n);
            if (In.RawDown(KeyCode.LeftArrow) || In.RawDown(KeyCode.A)) SelectTab((tab + n - 1) % n);
            float dt = Time.unscaledDeltaTime;
            if (In.RawHeld(KeyCode.DownArrow) || In.RawHeld(KeyCode.S)) scroll += 500 * dt;
            if (In.RawHeld(KeyCode.UpArrow) || In.RawHeld(KeyCode.W)) scroll -= 500 * dt;
            scroll -= In.RawScroll * 40f;
            scroll = Mathf.Max(0, scroll);
        }

        internal static void Draw()
        {
            if (!IsOpen || open == null) return;
            Gui.BeginModal();
            float W = Gui.W, H = Gui.H;
            Gui.Rect(0, 0, W, H, new Color(.03f, .05f, .09f, .89f));
            var info = Catalog.Get(open.Number);
            float pw = Mathf.Min(1152, W - 32), px = (W - pw) / 2;
            var sheet = new Rect(px, 24, pw, H - 48);
            Gui.Panel(sheet, ArcadeHub.Paper);
            Gui.Rect(px, 24, pw, 88, ArcadeHub.Ink);
            Gui.Rect(px, 24, 5, 88, ArcadeHub.Lime);
            Gui.Label($"遊戲指南   /   {info.Number:00}", px + 22, 48, 15, ArcadeHub.Lime, 0, .5f);
            float titleSize = Mathf.Min(29, 29 * (pw - 140) / Mathf.Max(1, Gui.Measure(info.Title, 29).x));
            Gui.Label(info.Title, px + 22, 82, titleSize, ArcadeHub.Paper, 0, .5f);
            if (Gui.Button(new Rect(sheet.xMax - 108, 44, 88, 44), "關閉", 18, ArcadeHub.Ink))
            {
                Gui.EndModal();
                Close();
                return;
            }

            bool narrow = pw < 720;
            float side = narrow ? 0 : Mathf.Min(224, pw * .23f);
            float gap = narrow ? 3 : 8;
            for (int i = 0; i < sections.Length; i++)
            {
                float tw = narrow ? (pw - 24 - (sections.Length - 1) * gap) / sections.Length : side - 24;
                var r = narrow ? new Rect(px + 12 + i * (tw + gap), 122, tw, 42)
                               : new Rect(px + 12, 132 + i * (48 + gap), tw, 48);
                bool selected = i == tab;
                Gui.Panel(r, selected ? ArcadeHub.Ink : Gui.Hover(r) ? ArcadeHub.Edge : ArcadeHub.Paper);
                float size = Mathf.Min(18, 18 * (tw - 8) / Mathf.Max(1, Gui.Measure(sections[i].title, 18).x));
                Gui.Label(sections[i].title, narrow ? r.center.x : r.x + 16, r.center.y, size,
                    selected ? ArcadeHub.Lime : ArcadeHub.Ink, narrow ? .5f : 0, .5f);
                if (Gui.Clicked(r)) { SelectTab(i); Sfx.Click(); }
            }

            if (!narrow) Gui.Rect(px + side, 126, 1, sheet.height - 122, ArcadeHub.Edge);
            float bx = px + side + 20, by = narrow ? 182 : 134;
            var body = new Rect(bx, by, sheet.xMax - bx - 24, sheet.yMax - by - 66);
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0) dragging = body.Contains(ev.mousePosition);
            if (ev.type == EventType.MouseUp) dragging = false;
            if (ev.type == EventType.MouseDrag && dragging)
            {
                scroll -= ev.delta.y;
                ev.Use();
            }

            float available = body.width - 14;
            if (measuredWidth != available)
            {
                measuredWidth = available;
                heights = new float[lines.Length];
                totalHeight = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    heights[i] = LineHeight(lines[i], available);
                    totalHeight += heights[i];
                }
            }
            float maxScroll = Mathf.Max(0, totalHeight - body.height);
            scroll = Mathf.Clamp(scroll, 0, maxScroll);
            GUI.BeginGroup(body);
            float y = -scroll;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                float height = heights[i];
                if (line.Length > 0 && y + height > 0 && y < body.height)
                {
                    bool head = line.StartsWith("■");
                    float indent = line.StartsWith("・") ? 8 : 0;
                    Gui.Label(head ? line.Substring(1).Trim() : line, indent, y, head ? 23 : 18,
                        ArcadeHub.Ink, 0, 0, null, available - indent, head);
                }
                y += height;
            }
            GUI.EndGroup();
            if (maxScroll > 0)
            {
                float thumb = body.height * body.height / totalHeight;
                Gui.Rect(body.xMax - 4, body.y, 4, body.height, ArcadeHub.Edge);
                Gui.Rect(body.xMax - 4, body.y + (body.height - thumb) * scroll / maxScroll, 4, thumb, ArcadeHub.Muted);
                var prev = new Rect(sheet.xMax - 184, sheet.yMax - 54, 76, 42);
                var next = new Rect(prev.xMax + 8, prev.y, 76, 42);
                if (Gui.Button(prev, "上頁", 16, ArcadeHub.Ink, enabled: scroll > 0)) scroll = Mathf.Max(0, scroll - body.height * .85f);
                if (Gui.Button(next, "下頁", 16, ArcadeHub.Ink, enabled: scroll < maxScroll)) scroll = Mathf.Min(maxScroll, scroll + body.height * .85f);
            }
            string hint = TouchPad.Active ? "上下滑動閱讀" : "← → 切換分頁　↑ ↓ 捲動";
            Gui.Label(hint, bx, sheet.yMax - 32, narrow ? 12 : 15, ArcadeHub.Muted, 0, .5f);
            Gui.EndModal();
        }

        static float LineHeight(string line, float width)
        {
            if (line.Length == 0) return 14;
            bool head = line.StartsWith("■");
            float indent = line.StartsWith("・") ? 8 : 0;
            return Gui.WrappedHeight(head ? line.Substring(1).Trim() : line, head ? 23 : 18, width - indent, head)
                + (head ? 11 : 7);
        }
    }
}
