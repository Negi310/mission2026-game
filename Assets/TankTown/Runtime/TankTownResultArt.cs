using UnityEngine;
using UnityEngine.UI;

namespace TankTown
{
    internal enum ResultArtKind { Panel, Details, Emblem, Action, Party, Confetti, TitleDecor, TitleAction, Guide, MenuAction, MenuArrow }
    // Pictures on the menu buttons' badges, and the direction of a carousel arrow.
    internal enum MenuIcon { None, Town, BigCity, Candy, Amusement, Help, Play, Home, Retry, Records, Back, Left, Right, Settings }

    // Bright toy-like vector artwork. Decorations never intercept result controls.
    public sealed class TankTownResultArt : MaskableGraphic
    {
        internal static readonly Color Ink = new Color(.16f, .08f, .36f);
        internal static readonly Color Pink = new Color(1, .16f, .48f);
        internal static readonly Color Yellow = new Color(1, .82f, .08f);
        internal static readonly Color Aqua = new Color(.06f, .8f, .95f);
        internal static readonly Color Purple = new Color(.53f, .29f, .91f);
        private static readonly Color[] Palette = { Pink, Yellow, Aqua, Purple, new Color(.36f, .88f, .30f), new Color(1, .49f, .13f) };
        private ResultArtKind kind;
        private MenuIcon icon;
        // Set for carousel cards, which are drawn softer while away from the centre.
        internal bool Dimmable { get; set; }
        private Color accent;
        private float progress, sweep = -1;
        private Rect bounds;

        internal void Initialize(ResultArtKind type, Color highlight)
        { kind = type; accent = highlight; raycastTarget = false; SetVerticesDirty(); }
        internal void SetIcon(MenuIcon value)
        { if (icon == value) return; icon = value; SetVerticesDirty(); }
        internal void SetAccent(Color value)
        { if (accent == value) return; accent = value; SetVerticesDirty(); }
        internal void SetMotion(float value, float time = -1)
        {
            if (Mathf.Approximately(progress, value) && Mathf.Approximately(sweep, time)) return;
            progress = value; sweep = time; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); bounds = rectTransform.rect;
            if (kind == ResultArtKind.Emblem) DrawEmblem(vh);
            else if (kind == ResultArtKind.MenuAction) DrawMenuAction(vh);
            else if (kind == ResultArtKind.MenuArrow) DrawMenuArrow(vh);
            else if (kind == ResultArtKind.Action || kind == ResultArtKind.TitleAction) DrawAction(vh);
            else if (kind == ResultArtKind.Party || kind == ResultArtKind.Confetti) DrawParty(vh);
            else if (kind == ResultArtKind.TitleDecor) DrawTitleDecor(vh);
            else DrawPanel(vh);
        }

        private void DrawTitleDecor(VertexHelper vh)
        {
            float time = Mathf.Max(0, sweep);
            for (int i = 0; i < 9; i++)
            {
                float x = i < 3 ? 32 + i * 288 : i < 6 ? 706 + (i % 3) * 17 : 54 + (i % 3) * 277;
                float y = i < 3 ? 113 : i < 6 ? 255 + i % 3 * 190 : 820;
                Star(vh, x, y + Mathf.Sin(time * 1.4f + i) * 3, 13 + i % 3 * 5, 6 + i % 3 * 2, i * 31, Palette[i % Palette.Length]);
            }
            Line(vh, new Vector2(703, 167), new Vector2(712, 144), 7, Pink);
            Line(vh, new Vector2(729, 185), new Vector2(748, 178), 7, Aqua);
            Circle(vh, 715, 770, 7, Yellow);
        }

        private void DrawPanel(VertexHelper vh)
        {
            float w = bounds.width, h = bounds.height;
            Rounded(vh, 0, 12, w, h - 12, 48, Ink, Ink);
            Rounded(vh, 0, 0, w, h - 12, 48, Purple, Pink);
            Rounded(vh, 8, 8, w - 16, h - 31, 40, new Color(1, .99f, .94f), new Color(.97f, .94f, 1));
            Rounded(vh, 31, 23, 768, 120, 30, Pink, new Color(.94f, .09f, .51f));
            Star(vh, 832, 66, 29, 13, -12, Yellow);
            Star(vh, w - 48, 146, 18, 8, 12, Aqua);
            for (int i = 0; i < 7; i++) Circle(vh, 890 + i * 50, 34, 7, Palette[i % Palette.Length]);
            if (kind == ResultArtKind.Guide) return;
            if (kind == ResultArtKind.Details)
            {
                Rounded(vh, 34, 170, 818, 190, 30, new Color(1, .94f, .71f), new Color(1, .97f, .84f));
                return;
            }
            Rounded(vh, 33, 172, 851, 329, 36, new Color(1, .85f, .24f), new Color(1, .92f, .57f));
            Rounded(vh, 43, 181, 831, 310, 29, new Color(1, .99f, .89f), new Color(1, .96f, .77f));
            for (int i = 0; i < 20; i++)
            {
                var color = Palette[(i / 3) % Palette.Length];
                Rounded(vh, 63 + i * 39, 456, 30, 13, 6, new Color(.87f, .81f, .72f), new Color(.87f, .81f, .72f));
                if (progress * 20 > i) Rounded(vh, 63 + i * 39, 456, 30, 13, 6, color, color);
            }
            // Confetti surrounds the score, leaving its cream reading area clear.
            Star(vh, 885, 537, 24, 11, 14, Pink);
            Star(vh, 37, 541, 17, 7, -14, Aqua);
            Star(vh, w - 54, h - 58, 23, 10, 17, Yellow);
            Line(vh, new Vector2(918, 531), new Vector2(932, 509), 8, Purple);
            Line(vh, new Vector2(870, 168), new Vector2(881, 146), 7, Aqua);
        }

        private void DrawEmblem(VertexHelper vh)
        {
            float cx = bounds.width * .5f, cy = bounds.height * .5f, r = Mathf.Min(cx, cy);
            Ribbon(vh, cx - 93, cy + 81, 66, 91, -13, Pink);
            Ribbon(vh, cx + 28, cy + 81, 66, 91, 13, Aqua);
            Starburst(vh, cx, cy + 4, r - 3, r - 20, 20, Ink);
            Starburst(vh, cx, cy - 3, r - 4, r - 20, 20, Yellow);
            Circle(vh, cx, cy - 3, r - 30, new Color(1, .58f, .06f));
            Circle(vh, cx, cy - 7, r - 37, new Color(1, .9f, .25f));
            Circle(vh, cx, cy - 11, r - 47, new Color(1, .95f, .55f));
            Star(vh, cx, cy - 83, 26, 12, -90, Pink);
            Star(vh, cx - 55, cy - 68, 13, 6, -90, Purple);
            Star(vh, cx + 55, cy - 68, 13, 6, -90, Aqua);
            Circle(vh, cx - 87, cy + 27, 5, new Color(1, 1, 1, .85f));
            Circle(vh, cx + 89, cy - 24, 7, new Color(1, 1, 1, .85f));
        }

        private void DrawAction(VertexHelper vh)
        {
            float w = bounds.width, h = bounds.height;
            if (kind == ResultArtKind.TitleAction)
            {
                var shadow = new Color(Ink.r, Ink.g, Ink.b, .15f);
                Rounded(vh, 0, 3, w, h - 3, 22, shadow, shadow);
                Rounded(vh, 0, 0, w, h - 5, 22, Color.Lerp(accent, Color.white, .65f), Color.Lerp(accent, Ink, .12f));
                Rounded(vh, 1.5f, 1.5f, w - 3, h - 8, 20.5f, Color.Lerp(accent, Color.white, .13f), accent);
            }
            else
            {
                Rounded(vh, 0, 7, w, h - 7, 22, Ink, Ink);
                Rounded(vh, 0, 0, w, h - 7, 22, Ink, Ink);
                Rounded(vh, 4, 4, w - 8, h - 15, 18, Color.Lerp(accent, Color.white, .13f), accent);
            }
            Line(vh, new Vector2(24, 12), new Vector2(w - 24, 12), 3, new Color(1, 1, 1, .44f));
            Line(vh, new Vector2(w - 28, h / 2 - 8), new Vector2(w - 20, h / 2), 4, Color.white);
            Line(vh, new Vector2(w - 20, h / 2), new Vector2(w - 28, h / 2 + 8), 4, Color.white);
        }

        private void DrawParty(VertexHelper vh)
        {
            float w = bounds.width, h = bounds.height;
            var center = new Vector2(w * .5f, h * .40f);
            // A fixed sunburst adds energy without rotating the entire background.
            for (int i = 0; kind == ResultArtKind.Party && i < 24; i++)
            {
                float a = i * Mathf.PI * 2 / 24;
                Triangle(vh, center, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1200,
                    center + new Vector2(Mathf.Cos(a + .12f), Mathf.Sin(a + .12f)) * 1200,
                    new Color(1, 1, 1, .10f));
            }
            float time = Mathf.Max(0, sweep);
            if (kind == ResultArtKind.Confetti && sweep < 0) return;
            // Finite confetti, then gently bobbing border stars. No rapid flashes.
            if (kind == ResultArtKind.Confetti && time < 4.5f)
            {
                for (int i = 0; i < 76; i++)
                {
                    float delay = (i % 13) * .035f, t = time - delay;
                    if (t < 0) continue;
                    float startX = i % 2 == 0 ? 25 : w - 25, direction = i % 2 == 0 ? 1 : -1;
                    float x = startX + direction * (90 + (i * 37 % 480)) * t + Mathf.Sin(i + t * 3) * 15;
                    float y = h - 80 - (350 + i * 53 % 480) * t + 185 * t * t;
                    // Keep the score, captions, medal digits and clickable controls clear.
                    if ((x > 100 && x < 955 && y > 245 && y < 510) ||
                        (x > 100 && x < 875 && y > 80 && y < 215) ||
                        (x > 130 && x < 900 && y > 565 && y < 640) ||
                        (x > 1040 && x < 1290 && y > 320 && y < 520) ||
                        (x > 100 && x < 1350 && y > 640 && y < 855)) continue;
                    var color = Palette[i % Palette.Length]; color.a = 1 - Mathf.Clamp01((t - 3.0f) / .8f);
                    if (y < -35 || y > h + 35 || x < -35 || x > w + 35 || color.a <= 0) continue;
                    float angle = i * 41 + t * (55 + i % 5 * 18);
                    if (i % 4 == 0) Star(vh, x, y, 13, 6, angle, color);
                    else Chip(vh, x, y, 9 + i % 5, 5, angle, color);
                }
            }
            for (int i = 0; kind == ResultArtKind.Party && i < 12; i++)
            {
                float x = i < 6 ? 22 + i % 3 * 17 : w - 22 - i % 3 * 17;
                float y = 90 + i % 6 * 140 + Mathf.Sin(time * 1.6f + i) * 5;
                Star(vh, x, y, 13 + i % 3 * 4, 6 + i % 3, i * 27, Palette[i % Palette.Length]);
            }
        }

        // Menu cards: a chunky toy button with a glossy face and a picture badge.
        // focus (0-1) is how centred the card is in its carousel; the centred card wears a white ring and a soft glow.
        private void DrawMenuAction(VertexHelper vh)
        {
            // Cards beside the centred one are drawn in a softer tone, so the choice stands out without fading to a muddle.
            var own = accent;
            if (Dimmable)
            {
                float lum = accent.r * .3f + accent.g * .59f + accent.b * .11f;
                accent = Color.Lerp(accent, new Color(lum * .9f + .08f, lum * .92f + .1f, lum * .9f + .16f), .38f * (1 - Mathf.Clamp01(progress)));
            }
            try { DrawMenuCard(vh); } finally { accent = own; }
        }

        private void DrawMenuCard(VertexHelper vh)
        {
            float w = bounds.width, h = bounds.height, focus = Mathf.Clamp01(progress), time = Mathf.Max(0, sweep);
            float depth = Mathf.Clamp(h * .09f, 5, 10), faceH = h - depth, r = Mathf.Min(30, faceH * .34f);
            var deep = Color.Lerp(accent, Ink, .58f);
            var frame = Color.Lerp(accent, Ink, .3f);
            if (focus > .01f)
            {
                // A glow that fades away from the card, and a white ring hugging it so the edge reads as one bold line.
                const float gap = 0, ring = 4, glow = 12, reach = gap + ring + glow;
                var soft = Color.Lerp(accent, Color.white, .45f); soft.a = .5f * focus;
                var clear = soft; clear.a = 0;
                RoundedRing(vh, -reach, -reach, w + reach * 2, h + reach * 2, r + reach, reach, soft, clear);
                var white = new Color(1, 1, 1, focus);
                RoundedRing(vh, -gap - ring, -gap - ring, w + (gap + ring) * 2, h + (gap + ring) * 2, r + gap + ring, ring, white, white);
            }
            var shadow = new Color(Ink.r, Ink.g, Ink.b, .26f);
            Rounded(vh, 4, depth + 5, w - 8, faceH, r, shadow, shadow);
            Rounded(vh, 0, depth, w, faceH, r, deep, Color.Lerp(deep, Ink, .25f));
            Rounded(vh, 0, 0, w, faceH, r, Color.white, Color.Lerp(Color.white, accent, .3f));
            const float rim = 3, band = 5;
            Rounded(vh, rim, rim, w - rim * 2, faceH - rim * 2, r - rim, Color.Lerp(frame, Color.white, .12f), frame);
            float fx = rim + band, fy = rim + band, fw = w - fx * 2, fh = faceH - fy * 2, fr = Mathf.Max(4, r - rim - band);
            Rounded(vh, fx, fy, fw, fh, fr, Color.Lerp(accent, Color.white, .3f), Color.Lerp(accent, deep, .16f));
            var shade = new Color(Ink.r, Ink.g, Ink.b, .16f);
            Rounded(vh, fx + 2, fy + fh * .55f, fw - 4, fh * .45f - 1, Mathf.Max(3, fr - 2), new Color(Ink.r, Ink.g, Ink.b, 0), shade);
            Rounded(vh, fx + 6, fy + 3, fw - 12, fh * .42f, Mathf.Max(3, fr - 3), new Color(1, 1, 1, .36f), new Color(1, 1, 1, .05f));
            if (icon != MenuIcon.None) Badge(vh, fx + fh * .5f + 4, fy + fh * .5f, fh * .38f, deep);
            if (focus > .5f)
            {
                // A soft shine passes over the centred card about every two seconds.
                float slant = fh * .45f, width = 26, travel = fw - fr * 2 - width - slant;
                float x = fx + fr + slant + Mathf.Repeat(time * .55f, 1.15f) / 1.15f * travel;
                if (travel > 0)
                {
                    var shine = new Color(1, 1, 1, .28f * (focus - .5f) * 2);
                    Quad(vh, new Vector2(x, fy), new Vector2(x + width, fy), new Vector2(x + width - slant, fy + fh), new Vector2(x - slant, fy + fh), shine);
                }
            }
        }

        // Round arrow buttons beside a carousel.
        private void DrawMenuArrow(VertexHelper vh)
        {
            float w = bounds.width, h = bounds.height, size = Mathf.Min(w, h - 6), cx = w * .5f, cy = size * .5f;
            float rr = size * .5f;
            var shadow = new Color(Ink.r, Ink.g, Ink.b, .3f);
            Circle(vh, cx + 2, cy + 8, rr, shadow);
            Circle(vh, cx, cy + 5, rr, new Color(.04f, .1f, .2f));
            Circle(vh, cx, cy, rr, Color.white);
            Circle(vh, cx, cy, rr - 3.5f, new Color(.11f, .22f, .36f));
            Circle(vh, cx, cy - rr * .1f, rr - 9, new Color(.17f, .32f, .5f));
            Rounded(vh, cx - rr * .45f, cy - rr * .72f, rr * .9f, rr * .38f, rr * .19f, new Color(1, 1, 1, .3f), new Color(1, 1, 1, .02f));
            float s = rr * .42f, d = icon == MenuIcon.Left ? -1 : 1;
            Triangle(vh, new Vector2(cx + d * s * 1.05f, cy), new Vector2(cx - d * s * .7f, cy - s), new Vector2(cx - d * s * .7f, cy + s), Color.white);
        }

        private void Badge(VertexHelper vh, float cx, float cy, float radius, Color ink)
        {
            Dot(vh, cx, cy + 3, radius + 2, new Color(Ink.r, Ink.g, Ink.b, .3f));
            Dot(vh, cx, cy, radius + 2, ink);
            Dot(vh, cx, cy, radius, Color.white);
            Dot(vh, cx, cy, radius - 3, Color.Lerp(accent, Color.white, .82f));
            float s = radius * .62f;
            var light = Color.white;
            switch (icon)
            {
                case MenuIcon.Town:
                    Box(vh, cx - s * .95f, cy - s * .15f, s * .8f, s * .95f, ink);
                    Triangle(vh, new Vector2(cx - s * 1.05f, cy - s * .12f), new Vector2(cx - s * .55f, cy - s * .62f), new Vector2(cx - s * .05f, cy - s * .12f), ink);
                    Box(vh, cx + s * .1f, cy - s * .55f, s * .85f, s * 1.35f, ink);
                    for (int y = 0; y < 3; y++) for (int x = 0; x < 2; x++) Box(vh, cx + s * (.22f + x * .38f), cy - s * (.4f - y * .38f), s * .2f, s * .2f, light);
                    Box(vh, cx - s * .66f, cy + s * .35f, s * .22f, s * .45f, light);
                    break;
                case MenuIcon.BigCity:
                    float[] heights = { 1.05f, 1.6f, 1.25f };
                    for (int i = 0; i < 3; i++)
                    {
                        float left = cx - s * 1.0f + i * s * .68f, top = cy + s * .8f - s * heights[i];
                        Box(vh, left, top, s * .58f, s * heights[i], ink);
                        for (int k = 0; k < Mathf.RoundToInt(heights[i] * 3) - 1; k++) Box(vh, left + s * .2f, top + s * (.16f + k * .3f), s * .18f, s * .14f, light);
                    }
                    break;
                case MenuIcon.Candy:
                    Line(vh, new Vector2(cx, cy + s * .1f), new Vector2(cx + s * .1f, cy + s * 1.05f), s * .2f, ink);
                    Dot(vh, cx, cy - s * .25f, s * .72f, ink);
                    Dot(vh, cx, cy - s * .25f, s * .5f, light);
                    Dot(vh, cx, cy - s * .25f, s * .3f, ink);
                    Dot(vh, cx + s * .06f, cy - s * .28f, s * .12f, light);
                    break;
                case MenuIcon.Amusement:
                    Line(vh, new Vector2(cx, cy - s * .2f), new Vector2(cx - s * .62f, cy + s * 1.0f), s * .17f, ink);
                    Line(vh, new Vector2(cx, cy - s * .2f), new Vector2(cx + s * .62f, cy + s * 1.0f), s * .17f, ink);
                    Dot(vh, cx, cy - s * .2f, s * .82f, ink);
                    Dot(vh, cx, cy - s * .2f, s * .64f, light);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        var arm = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * .66f;
                        Line(vh, new Vector2(cx, cy - s * .2f) - arm, new Vector2(cx, cy - s * .2f) + arm, s * .1f, ink);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4 + Mathf.PI / 8;
                        Dot(vh, cx + Mathf.Cos(a) * s * .78f, cy - s * .2f + Mathf.Sin(a) * s * .78f, s * .14f, accent);
                    }
                    Dot(vh, cx, cy - s * .2f, s * .16f, ink);
                    break;
                case MenuIcon.Help:
                    Arc(vh, new Vector2(cx, cy - s * .38f), s * .46f, 200, 410, s * .28f, ink);
                    Stroke(vh, new Vector2(cx + s * .2f, cy - s * .02f), new Vector2(cx, cy + s * .32f), s * .28f, ink);
                    Dot(vh, cx, cy + s * .74f, s * .18f, ink);
                    break;
                case MenuIcon.Play:
                    Triangle(vh, new Vector2(cx - s * .45f, cy - s * .78f), new Vector2(cx + s * .85f, cy), new Vector2(cx - s * .45f, cy + s * .78f), ink);
                    break;
                case MenuIcon.Home:
                    Triangle(vh, new Vector2(cx - s * .95f, cy - s * .02f), new Vector2(cx, cy - s * .9f), new Vector2(cx + s * .95f, cy - s * .02f), ink);
                    Box(vh, cx - s * .66f, cy - s * .1f, s * 1.32f, s * .95f, ink);
                    Box(vh, cx - s * .17f, cy + s * .3f, s * .34f, s * .55f, light);
                    break;
                case MenuIcon.Retry:
                    Arc(vh, new Vector2(cx, cy), s * .62f, -40, 230, s * .25f, ink);
                    float end = -40 * Mathf.Deg2Rad;
                    var tip = new Vector2(cx + Mathf.Cos(end) * s * .62f, cy + Mathf.Sin(end) * s * .62f);
                    Triangle(vh, tip + new Vector2(-s * .45f, -s * .2f), tip + new Vector2(s * .38f, -s * .38f), tip + new Vector2(s * .08f, s * .42f), ink);
                    break;
                case MenuIcon.Records:
                    Star(vh, cx, cy + s * .05f, s * 1.0f, s * .44f, -90, ink);
                    Star(vh, cx, cy + s * .05f, s * .66f, s * .28f, -90, Yellow);
                    break;
                case MenuIcon.Back:
                    Triangle(vh, new Vector2(cx - s * .95f, cy), new Vector2(cx - s * .1f, cy - s * .72f), new Vector2(cx - s * .1f, cy + s * .72f), ink);
                    Box(vh, cx - s * .2f, cy - s * .26f, s * 1.05f, s * .52f, ink);
                    break;
                case MenuIcon.Settings:
                    // 音量のつまみが3本並んだ形。つまみの位置をずらして、調整できることを表す。
                    float[] knobs = { -.38f, .42f, -.02f };
                    for (int i = 0; i < 3; i++)
                    {
                        float y = cy + (i - 1) * s * .6f, knob = cx + s * knobs[i];
                        Stroke(vh, new Vector2(cx - s * .8f, y), new Vector2(cx + s * .8f, y), s * .15f, ink);
                        Dot(vh, knob, y, s * .27f, ink);
                        Dot(vh, knob, y, s * .13f, light);
                    }
                    break;
            }
        }

        // A thick line with round ends, and an arc of them, so joints never show gaps.
        private void Stroke(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Line(vh, a, b, width, tint); Dot(vh, a.x, a.y, width * .5f, tint); Dot(vh, b.x, b.y, width * .5f, tint);
        }
        private void Arc(VertexHelper vh, Vector2 center, float radius, float from, float to, float width, Color tint)
        {
            const int steps = 12;
            var previous = center + new Vector2(Mathf.Cos(from * Mathf.Deg2Rad), Mathf.Sin(from * Mathf.Deg2Rad)) * radius;
            for (int i = 1; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
                var next = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Stroke(vh, previous, next, width, tint); previous = next;
            }
        }
        private void Dot(VertexHelper vh, float x, float y, float radius, Color tint) => Starburst(vh, x, y, radius, radius, 7, tint);
        private void Box(VertexHelper vh, float x, float y, float w, float h, Color tint)
            => Quad(vh, new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h), tint);
        private void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            Triangle(vh, a, b, c, tint); Triangle(vh, a, c, d, tint);
        }

        private Vector3 Point(float x, float y) => new Vector3(bounds.xMin + x, bounds.yMax - y);
        private void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int n = vh.currentVertCount;
            vh.AddVert(Point(a.x, a.y), tint, Vector2.zero); vh.AddVert(Point(b.x, b.y), tint, Vector2.zero);
            vh.AddVert(Point(c.x, c.y), tint, Vector2.zero); vh.AddTriangle(n, n + 1, n + 2);
        }
        private void Rounded(VertexHelper vh, float x, float y, float w, float h, float radius, Color top, Color bottom)
        {
            radius = Mathf.Min(radius, Mathf.Min(w, h) * .5f);
            int n = vh.currentVertCount;
            vh.AddVert(Point(x + w * .5f, y + h * .5f), Color.Lerp(top, bottom, .5f), Vector2.zero);
            const int segments = 8;
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner < 2 ? x + w - radius : x + radius;
                float cy = corner == 0 || corner == 3 ? y + radius : y + h - radius;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = (-90 + corner * 90 + i * 90f / segments) * Mathf.Deg2Rad;
                    float px = cx + Mathf.Cos(angle) * radius, py = cy + Mathf.Sin(angle) * radius;
                    vh.AddVert(Point(px, py), Color.Lerp(top, bottom, (py - y) / h), Vector2.zero);
                }
            }
            int count = 4 * (segments + 1);
            for (int i = 0; i < count; i++) vh.AddTriangle(n, n + 1 + i, n + 1 + (i + 1) % count);
        }
        // A band along the inside of a rounded rectangle; the outer edge takes outer, the inner edge inner, so it can fade.
        private void RoundedRing(VertexHelper vh, float x, float y, float w, float h, float radius, float thickness, Color inner, Color outer)
        {
            radius = Mathf.Min(radius, Mathf.Min(w, h) * .5f);
            float innerRadius = Mathf.Max(0, radius - thickness);
            int n = vh.currentVertCount;
            const int segments = 8;
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner < 2 ? x + w - radius : x + radius;
                float cy = corner == 0 || corner == 3 ? y + radius : y + h - radius;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = (-90 + corner * 90 + i * 90f / segments) * Mathf.Deg2Rad;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    vh.AddVert(Point(cx + direction.x * radius, cy + direction.y * radius), outer, Vector2.zero);
                    vh.AddVert(Point(cx + direction.x * innerRadius, cy + direction.y * innerRadius), inner, Vector2.zero);
                }
            }
            int count = 4 * (segments + 1);
            for (int i = 0; i < count; i++)
            {
                int a = n + i * 2, b = n + (i + 1) % count * 2;
                vh.AddTriangle(a, b, b + 1); vh.AddTriangle(a, b + 1, a + 1);
            }
        }
        private void Circle(VertexHelper vh, float x, float y, float radius, Color tint)
            => Starburst(vh, x, y, radius, radius, 32, tint);
        private void Star(VertexHelper vh, float x, float y, float outer, float inner, float angle, Color tint)
            => Starburst(vh, x, y, outer, inner, 5, tint, angle);
        private void Starburst(VertexHelper vh, float x, float y, float outer, float inner, int points, Color tint, float angle = -90)
        {
            int n = vh.currentVertCount; vh.AddVert(Point(x, y), tint, Vector2.zero);
            for (int i = 0; i < points * 2; i++)
            {
                float a = (angle + i * 180f / points) * Mathf.Deg2Rad, r = i % 2 == 0 ? outer : inner;
                vh.AddVert(Point(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r), tint, Vector2.zero);
            }
            for (int i = 0; i < points * 2; i++) vh.AddTriangle(n, n + 1 + i, n + 1 + (i + 1) % (points * 2));
        }
        private void Ribbon(VertexHelper vh, float x, float y, float w, float h, float angle, Color tint)
        {
            Chip(vh, x + w * .5f, y + h * .5f, w * .5f, h * .5f, angle, Ink);
            Chip(vh, x + w * .5f, y + h * .5f - 5, w * .5f - 4, h * .5f - 3, angle, tint);
        }
        private void Chip(VertexHelper vh, float x, float y, float rx, float ry, float angle, Color tint)
        {
            var right = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * rx;
            var down = new Vector2(-Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad)) * ry;
            int n = vh.currentVertCount; var c = new Vector2(x, y);
            var p = c - right - down; vh.AddVert(Point(p.x, p.y), tint, Vector2.zero);
            p = c + right - down; vh.AddVert(Point(p.x, p.y), tint, Vector2.zero);
            p = c + right + down; vh.AddVert(Point(p.x, p.y), tint, Vector2.zero);
            p = c - right + down; vh.AddVert(Point(p.x, p.y), tint, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n, n + 2, n + 3);
        }
        private void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        {
            var delta = b - a;
            Chip(vh, (a.x + b.x) * .5f, (a.y + b.y) * .5f, delta.magnitude * .5f, width * .5f,
                Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, tint);
        }
    }
}
