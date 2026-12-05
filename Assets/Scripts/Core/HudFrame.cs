using UnityEngine;

namespace MoeGames
{
    /// <summary>The usable screen area, in bottom-left screen pixels, mapped to the game's top-left HUD coordinates.</summary>
    public readonly struct HudFrame
    {
        public const float ToolbarHeight = 66f;
        public readonly Rect Pixels;
        public readonly float Scale, Width;
        public readonly Vector2 Origin;
        readonly Vector2 screenSize;

        public HudFrame(Vector2 screenSize, Rect safeArea, bool toolbar)
        {
            this.screenSize = screenSize;
            var screen = new Rect(Vector2.zero, screenSize);
            float left = Mathf.Clamp(safeArea.xMin, 0, screen.width), right = Mathf.Clamp(safeArea.xMax, 0, screen.width);
            float bottom = Mathf.Clamp(safeArea.yMin, 0, screen.height), top = Mathf.Clamp(safeArea.yMax, 0, screen.height);
            var safe = right > left && top > bottom ? Rect.MinMaxRect(left, bottom, right, top) : screen;
            Scale = Mathf.Max(1, safe.height) / (Gui.RefH + (toolbar ? ToolbarHeight : 0));
            Width = safe.width / Scale;
            Pixels = new Rect(safe.x, safe.y, safe.width, Gui.RefH * Scale);
            Origin = new Vector2(Pixels.xMin, screen.height - Pixels.yMax);
        }

        public Vector2 ToGui(Vector2 pixel) => new Vector2((pixel.x - Pixels.xMin) / Scale, (Pixels.yMax - pixel.y) / Scale);

        public Rect Viewport(Rect relative) => new Rect(
            (Pixels.x + relative.x * Pixels.width) / screenSize.x, (Pixels.y + relative.y * Pixels.height) / screenSize.y,
            relative.width * Pixels.width / screenSize.x, relative.height * Pixels.height / screenSize.y);
    }
}
