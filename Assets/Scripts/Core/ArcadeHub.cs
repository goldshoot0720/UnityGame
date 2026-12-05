using UnityEngine;

namespace MoeGames
{
    /// <summary>Game selection and daily challenge board share the same featured game.</summary>
    internal sealed class ArcadeHub
    {
        internal static readonly Color Ink = Js.Hex("#192337"), Paper = Js.Hex("#f3efdf"),
            Lime = Js.Hex("#dcfc73"), Muted = Js.Hex("#5e6977"), Edge = Js.Hex("#c9c9bb");
        static readonly string[] Scenery = { "stadium", "court", "sky_neon", "bg_final", "stages_1", "bg", null, "table", null, null, "space", null };
        static readonly string[] Objects = { "cast_whale", "cast_glasses", "itembox", "flyer", "roster_hirin", "house", "bolt", "back", "hotel", "hull", "jet", "balloon" };
        readonly Texture2D[] scenery = new Texture2D[12], logos = new Texture2D[12], objects = new Texture2D[12];
        readonly Texture2D[] cast = new Texture2D[Cast.Ids.Length];
        readonly Color[] accents = new Color[12];
        readonly ArcadePassport book;
        bool daily;
        int slot;
        public int Game => daily ? book.DailyGame(slot) : slot + 1;
        int Count => daily ? ArcadePassport.DailyCount : Catalog.All.Count;
        int Columns => daily ? 3 : Gui.W >= 1050 ? 4 : Gui.W >= 720 ? 3 : 2;

        public ArcadeHub(ArcadePassport passport)
        {
            book = passport;
            for (int i = 0; i < cast.Length; i++) cast[i] = Art.Tex("cast_" + Cast.Ids[i], "Shared");
            foreach (var info in Catalog.All)
            {
                int i = info.Number - 1;
                string scope = "Game" + info.Number;
                logos[i] = Art.Tex("logo", scope);
                if (Scenery[i] != null) scenery[i] = Art.Tex(Scenery[i], scope);
                objects[i] = Art.Tex(Objects[i], i < 2 ? "Shared" : scope);
                accents[i] = Js.Hex(info.Color);
            }
        }

        public void Focus(int game)
        {
            if (daily)
                for (int i = 0; i < Count; i++)
                    if (book.DailyGame(i) == game) { slot = i; return; }
            daily = false;
            slot = game - 1;
        }

        void Switch(bool toDaily)
        {
            if (daily == toDaily) return;
            int previous = Game;
            daily = toDaily;
            if (!daily) { slot = previous - 1; return; }
            slot = 0;
            for (int i = 0; i < Count; i++)
                if (!book.HasDaily(book.DailyGame(i))) { slot = i; break; }
        }

        public void Update(App app)
        {
            if (In.Down(KeyCode.Tab)) Switch(!daily);
            int vertical = daily ? 1 : Columns;
            if (In.LeftDown) slot = (slot + Count - 1) % Count;
            if (In.RightDown) slot = (slot + 1) % Count;
            if (In.UpDown) slot = (slot + Count - vertical) % Count;
            if (In.DownDown) slot = (slot + vertical) % Count;
            if (In.Confirm) app.Launch(Game);
            else
            {
                int shortcut = In.DigitDown;
                if (shortcut > 0) app.Launch(shortcut);
            }
        }

        static float Fit(string text, float size, float width)
        {
            float measured = Gui.Measure(text, size).x;
            return Mathf.Min(size, Mathf.Floor(size * width / Mathf.Max(1, measured)));
        }

        // The controller silhouette also identifies the arcade when the game art changes.
        static void Mark(float x, float y)
        {
            Gui.Panel(new Rect(x, y, 44, 36), Lime);
            Gui.Rect(x + 8, y + 16, 12, 4, Ink);
            Gui.Rect(x + 12, y + 12, 4, 12, Ink);
            Gui.Circle(x + 29, y + 20, 2.6f, Ink);
            Gui.Circle(x + 35, y + 15, 2.6f, Ink);
        }

        public void Draw(App app)
        {
            float w = Gui.W, outer = Mathf.Max(w < 720 ? 16 : 32, (w - 1376) / 2);
            float width = w - outer * 2;
            Gui.Rect(0, 0, w, Gui.H, Paper);
            Gui.Rect(0, 0, w, 62, Ink);
            Mark(outer, 13);
            Gui.Label("萌友遊戲大廳", outer + 56, 31, 26, Paper, 0, .5f);
            string tally = $"完賽 {book.FinishCount}/12　首勝 {book.WinCount}/12";
            Gui.Label(tally, w - outer, 31, w < 600 ? 13 : 17, Lime, 1, .5f);

            var info = Catalog.Get(Game);
            int index = Game - 1;
            var hero = new Rect(outer, 79, width, 239);
            float split = hero.width * (w < 720 ? .63f : .49f);
            var poster = new Rect(hero.x + split, hero.y, hero.width - split, hero.height);
            Gui.Rect(hero, Ink);
            DrawPoster(poster, index, true);
            float x = hero.x + (w < 720 ? 14 : 26);
            float space = poster.x - x - 16;
            Gui.Label($"GAME  {Game:00}   /   {info.Genre}", x, hero.y + 31, Fit(info.Genre, 16, space * .55f), Lime, 0, .5f);
            Gui.Label(info.Title, x, hero.y + 78, Fit(info.Title, 42, space), Paper, 0, .5f);
            Gui.Label(info.Blurb, x, hero.y + 113, w < 720 ? 14 : 17, Js.Hex("#dae0e1"), 0, 0, null, space, false);
            float buttonW = Mathf.Min(150, (space - 8) * .55f);
            var play = new Rect(x, hero.yMax - 64, buttonW, 44);
            if (Action(play, "開始遊戲", true)) { app.Launch(Game); return; }
            if (Action(new Rect(play.xMax + 8, play.y, Mathf.Min(116, space - buttonW - 8), 44), "指南", false)) GuideBook.Open(Game);

            float libraryW = w < 720 ? 100 : 140;
            var library = new Rect(outer, 332, libraryW, 45);
            var mission = new Rect(library.xMax + 8, library.y, libraryW + 20, library.height);
            Tab(library, "全部遊戲", false);
            Tab(mission, "每日挑戰", true);
            if (w >= 700)
                Gui.Label(daily ? $"今日完賽　{book.DailyScore} / 3" : $"{Catalog.All.Count} 款遊戲", w - outer, 354, 16, Muted, 1, .5f);
            Gui.Rect(outer, 380, width, 2, Edge);

            if (daily) DrawDaily(outer, width);
            else DrawLibrary(outer, width);
            string hint = TouchPad.Active ? "點選遊戲預覽，再按「開始遊戲」" : "方向鍵選擇　 Enter 開始　 G 指南　 Tab 切換　 1–9 快速進入";
            Gui.Label(hint, w * .5f, 701, w < 720 ? 12 : 15, Muted);
        }

        void DrawPoster(Rect rect, int i, bool feature = false)
        {
            Gui.Rect(rect, Color.Lerp(Ink, accents[i], .7f));
            if (scenery[i])
            {
                Gui.Texture(rect, scenery[i], null, ScaleMode.ScaleAndCrop);
                Gui.Rect(rect, new Color(.06f, .09f, .16f, .24f));
            }
            else
            {
                GUI.BeginGroup(rect);
                float r = rect.height * .78f;
                Gui.Circle(rect.width * .80f, rect.height * .32f, r, Color.Lerp(Ink, accents[i], .88f));
                Gui.Ring(rect.width * .80f, rect.height * .32f, r, 8, Paper);
                Gui.Texture(new Rect(0, rect.height * .50f, rect.width * .29f, rect.height * .58f), objects[i], new Color(1, 1, 1, .8f));
                GUI.EndGroup();
            }
            bool withCast = feature && rect.width >= 380 && cast[i % cast.Length];
            if (withCast)
                Gui.Texture(new Rect(rect.x + rect.width * .68f, rect.y + rect.height * .15f, rect.width * .30f, rect.height * .81f), cast[i % cast.Length]);
            Gui.Texture(new Rect(rect.x + rect.width * .05f, rect.y + rect.height * .12f, rect.width * (withCast ? .63f : .9f), rect.height * .76f), logos[i]);
            Gui.Rect(rect.x, rect.y, 4, rect.height, Lime);
        }

        static bool Action(Rect r, string label, bool primary)
        {
            bool over = Gui.Hover(r);
            Gui.Panel(r, primary ? (over ? Color.white : Lime) : (over ? Muted : Ink), primary ? Lime : Muted);
            Gui.Label(label, r.center.x, r.center.y, 18, primary ? Ink : Paper);
            if (!Gui.Clicked(r)) return false;
            Sfx.Click();
            return true;
        }

        void Tab(Rect r, string title, bool isDaily)
        {
            bool selected = daily == isDaily;
            if (selected || Gui.Hover(r)) Gui.Panel(r, selected ? Ink : Edge);
            Gui.Label(title, r.center.x, r.center.y, 19, selected ? Paper : Ink);
            if (Gui.Clicked(r)) { Switch(isDaily); Sfx.Click(); }
        }

        void DrawLibrary(float left, float width)
        {
            int cols = Columns, rows = (Count + cols - 1) / cols;
            const float gap = 8;
            float cw = (width - (cols - 1) * gap) / cols, ch = (284 - (rows - 1) * gap) / rows;
            for (int i = 0; i < Count; i++)
            {
                var g = Catalog.All[i];
                var r = new Rect(left + i % cols * (cw + gap), 394 + i / cols * (ch + gap), cw, ch);
                SelectCard(r, i);
                bool selected = slot == i;
                Gui.Panel(r, selected ? Ink : Color.white, selected || Gui.Hover(r) ? Ink : Edge);
                float inset = ch < 50 ? 7 : 12, badge = Mathf.Min(40, ch - 16);
                var num = new Rect(r.x + inset, r.center.y - badge / 2, badge, badge);
                Gui.Panel(num, selected ? Lime : Color.Lerp(Paper, accents[i], .26f));
                Gui.Label(g.Number.ToString("00"), num.center.x, num.center.y, Mathf.Min(19, badge * .52f), Ink);
                float x = num.xMax + 10, room = r.xMax - x - 8;
                if (cw >= 220 && ch >= 60)
                {
                    float radius = Mathf.Min(30, ch * .32f);
                    float artX = r.xMax - radius - 10;
                    Gui.Circle(artX, r.center.y, radius, Color.Lerp(selected ? Ink : Paper, accents[i], selected ? .38f : .18f));
                    Gui.Texture(new Rect(artX - radius, r.center.y - radius, 2 * radius, 2 * radius), objects[i]);
                    room = artX - radius - x - 5;
                }
                string title = g.Title.Substring(2);
                Gui.Label(title, x, r.center.y - (ch < 50 ? 0 : 11), Fit(title, 21, room), selected ? Paper : Ink, 0, .5f);
                if (ch >= 50)
                {
                    string meta = g.Genre + (book.HasWin(g.Number) ? "  /  首勝" : book.HasFinish(g.Number) ? "  /  完賽" : "");
                    Gui.Label(meta, x, r.center.y + 15, Fit(meta, 14, room), selected ? Lime : Muted, 0, .5f);
                }
            }
        }

        void SelectCard(Rect r, int i)
        {
            if (Gui.Clicked(r)) { slot = i; Sfx.Click(); }
        }

        void DrawDaily(float left, float width)
        {
            Gui.Label("完成以下三款遊戲，各取得一枚今日印章。", left, 410, Gui.W < 720 ? 15 : 19, Ink, 0, .5f);
            float cw = (width - 20) / 3;
            for (int i = 0; i < Count; i++)
            {
                int game = book.DailyGame(i);
                var info = Catalog.Get(game);
                var r = new Rect(left + i * (cw + 10), 438, cw, 240);
                SelectCard(r, i);
                Gui.Panel(r, slot == i ? Ink : Color.white, slot == i ? Ink : Edge);
                DrawPoster(new Rect(r.x + 5, r.y + 5, r.width - 10, 131), game - 1);
                float x = r.x + 12;
                Gui.Label(info.Title, x, r.y + 161, Fit(info.Title, 22, cw - 24), slot == i ? Paper : Ink, 0, .5f);
                string state = book.HasDaily(game) ? "已完賽" : game == 4 ? "完成一個關卡結算" : "完成一場比賽";
                Gui.Label(state, x, r.y + 202, Fit(state, 16, cw - 24), slot == i ? Lime : Muted, 0, .5f);
            }
        }
    }
}
