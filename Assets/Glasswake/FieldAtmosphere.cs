using UnityEngine;
using UnityEngine.UI;

namespace Glasswake
{
    public sealed class FieldAtmosphere
    {
        private const int CellSize = 44;
        private const float FrameSeconds = .125f;
        private readonly RegionMap region;
        private readonly Vector2 viewport;
        private readonly float scale;
        private readonly bool flakes;
        private readonly bool meadowOnly;
        private readonly bool lava;
        private readonly Sprite[] frames;
        private readonly Sprite[] ripples;
        private readonly Image[] sprites = new Image[20];
        private Vector2 lastOrigin;
        private int lastTick = -1;

        public FieldAtmosphere(GlasswakeView ui, RectTransform parent, RegionMap region,
            string mapArt, Vector2 viewport, float scale)
        {
            this.region = region;
            this.viewport = viewport;
            this.scale = scale;
            flakes = mapArt == "frostmere";
            meadowOnly = mapArt == "overworld";
            lava = mapArt == "sunfall";
            string kind = mapArt switch
            {
                "copperwood" => "leaf",
                "frostmere" => "snow",
                "sunfall" => "ember",
                _ => "butterfly"
            };
            frames = new[] { ui.SpriteFor("air_" + kind + "_0"), ui.SpriteFor("air_" + kind + "_1") };
            ripples = new Sprite[4];
            for (int i = 0; i < ripples.Length; i++) ripples[i] = ui.SpriteFor("air_ripple_" + i);
            for (int i = 0; i < sprites.Length; i++)
                sprites[i] = ui.Picture("air_" + kind + "_0", 0, 0, 15, 11, parent);
        }

        public void Draw(Vector2 origin, float seconds)
        {
            int tick = Mathf.FloorToInt(seconds / FrameSeconds);
            if (lastTick == tick && lastOrigin == origin) return;
            lastTick = tick;
            lastOrigin = origin;
            float time = tick * FrameSeconds;
            Vector2 end = origin + viewport / scale;
            int used = 0;
            for (int row = Mathf.FloorToInt(origin.y / CellSize); row <= end.y / CellSize && used < sprites.Length; row++)
            for (int col = Mathf.FloorToInt(origin.x / CellSize); col <= end.x / CellSize && used < sprites.Length; col++)
            {
                int hash = unchecked((9689 * col + 2671 * row + 5197) ^ ((col + 17) * (row + 43) * 1327));
                int pattern = hash & 2047;
                if (pattern % 6 < 2) continue;
                var home = new Vector2(col * CellSize + 7 + pattern % 29, row * CellSize + 8 + (pattern / 19) % 26);
                bool water = !lava && region.IsWater(home);
                if (!water && meadowOnly && !region.IsMeadow(home)) continue;

                float rhythm = time * (.8f + pattern % 5 * .1f) + pattern * .011f;
                float sway = Mathf.Sin(rhythm * 1.3f) * 6;
                float rise = flakes ? Mathf.Repeat(time * 4 + pattern, 26) - 13 : Mathf.Cos(rhythm * .82f) * 5;
                Vector2 world = water ? home : home + new Vector2(Mathf.Round(sway), Mathf.Round(rise));
                Vector2 screen = (world - origin) * scale;
                if (screen.x < 0 || screen.x > viewport.x - 15 || screen.y < 0 || screen.y > viewport.y - 11)
                    continue;
                var image = sprites[used++];
                image.rectTransform.anchoredPosition = new Vector2(Mathf.Round(screen.x), -Mathf.Round(screen.y));
                image.sprite = water ? ripples[(tick / 2 + pattern) & 3] : frames[(tick + pattern) & 1];
                image.enabled = image.sprite != null;
                image.color = new Color(1, 1, 1, water ? .7f : flakes ? .62f : .78f);
            }
            for (; used < sprites.Length; used++)
                sprites[used].enabled = false;
        }
    }
}
