using System;
using System.Collections.Generic;
using Godot;

namespace Netrunner;

/// <summary>Animated cyber-grid backdrop. Pure drawing, no textures or shaders.</summary>
public sealed partial class NeonBackground : Control
{
    public bool Subtle { get; set; }

    private float _time;
    private readonly (float X, float Y, float Size, float Phase)[] _stars = new (float, float, float, float)[34];
    private readonly List<Line> _lines = new();
    private readonly List<BurstEffect> _bursts = new();

    private struct Line
    {
        public Vector2 From;
        public Vector2 To;
        public Color Color;
        public float Width;
        public float Age;
        public float Life;
    }

    private struct BurstEffect
    {
        public Vector2 Center;
        public Color Color;
        public float Radius;
        public float MaxRadius;
        public float Age;
        public float Life;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = -100;
        var rng = new Random(20261204);
        for (var i = 0; i < _stars.Length; i++)
        {
            _stars[i] = ((float)rng.NextDouble(), (float)rng.NextDouble(),
                0.6f + (float)rng.NextDouble() * 1.6f, (float)rng.NextDouble() * Mathf.Tau);
        }
        SetProcess(true);
        Resized += QueueRedraw;
    }

    /// <summary>Fading neon streak between two points; used for installs and run transitions.</summary>
    public void Pulse(Vector2 from, Vector2 to, Color color, float life = 0.55f)
    {
        if (Size.X < 16 || Size.Y < 16) return;
        if (_lines.Count > 14) _lines.RemoveAt(0);
        _lines.Add(new Line { From = from, To = to, Color = color, Width = 2f, Age = 0, Life = life });
    }

    /// <summary>Expanding neon burst at a point; used for scores, steals and runs.</summary>
    public void Burst(Vector2 center, Color color, float life = 0.6f)
    {
        if (Size.X < 16 || Size.Y < 16) return;
        if (_bursts.Count > 6) _bursts.RemoveAt(0);
        _bursts.Add(new BurstEffect { Center = center, Color = color, Radius = 8, MaxRadius = 70, Age = 0, Life = life });
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        for (var i = _lines.Count - 1; i >= 0; i--)
        {
            var line = _lines[i];
            line.Age += (float)delta;
            if (line.Age >= line.Life) _lines.RemoveAt(i);
            else _lines[i] = line;
        }
        for (var i = _bursts.Count - 1; i >= 0; i--)
        {
            var burst = _bursts[i];
            burst.Age += (float)delta;
            if (burst.Age >= burst.Life) _bursts.RemoveAt(i);
            else _bursts[i] = burst;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = Size;
        if (size.X < 16 || size.Y < 16) return;
        var fade = Subtle ? 0.55f : 1f;

        var top = new Color(0.016f, 0.028f, 0.052f);
        var bottom = new Color(0.028f, 0.052f, 0.086f);
        const int strips = 44;
        for (var i = 0; i < strips; i++)
        {
            var t = i / (float)(strips - 1);
            var color = top.Lerp(bottom, t);
            DrawRect(new Rect2(0, size.Y * i / strips, size.X, size.Y / strips + 1), color);
        }

        DrawGlow(new Vector2(size.X * 0.18f, size.Y * 0.24f), Math.Min(size.X, size.Y) * 0.42f, new Color(UiTheme.Cyan, 0.055f * fade));
        DrawGlow(new Vector2(size.X * 0.84f, size.Y * 0.70f), Math.Min(size.X, size.Y) * 0.38f, new Color(UiTheme.Magenta, 0.040f * fade));
        DrawGlow(new Vector2(size.X * 0.55f, size.Y * 0.50f), Math.Min(size.X, size.Y) * 0.55f, new Color(UiTheme.Purple, 0.022f * fade));

        var step = 62f;
        var offset = (_time * 9f) % step;
        var grid = new Color(UiTheme.Cyan, 0.035f * fade);
        var major = new Color(UiTheme.Cyan, 0.06f * fade);
        var index = 0;
        for (var x = -step + offset; x < size.X + step; x += step, index++)
            DrawLine(new Vector2(x, 0), new Vector2(x, size.Y), index % 4 == 0 ? major : grid, 1);
        index = 0;
        for (var y = -step + offset; y < size.Y + step; y += step, index++)
            DrawLine(new Vector2(0, y), new Vector2(size.X, y), index % 4 == 0 ? major : grid, 1);

        foreach (var star in _stars)
        {
            var twinkle = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(_time * 0.7f + star.Phase));
            var color = new Color(UiTheme.Ink, 0.20f * twinkle * fade);
            DrawCircle(new Vector2(star.X * size.X, star.Y * size.Y), star.Size, color);
        }

        var bandY = (_time * 28f) % (size.Y + 240f) - 120f;
        for (var i = 0; i < 24; i++)
        {
            var alpha = (1f - i / 24f) * 0.012f * fade;
            DrawRect(new Rect2(0, bandY + i * 2f, size.X, 2f), new Color(UiTheme.Cyan, alpha));
        }

        foreach (var line in _lines)
        {
            var t = Mathf.Clamp(line.Age / line.Life, 0f, 1f);
            var alpha = (1f - t) * 0.8f;
            var head = line.From.Lerp(line.To, t);
            var tail = line.From.Lerp(line.To, Mathf.Max(0f, t - 0.35f));
            DrawLine(tail, head, new Color(line.Color, alpha), line.Width, true);
            DrawCircle(head, 3.5f * (1f - t) + 1f, new Color(line.Color, alpha));
        }

        foreach (var burst in _bursts)
        {
            var t = Mathf.Clamp(burst.Age / burst.Life, 0f, 1f);
            var alpha = (1f - t) * 0.85f;
            var radius = burst.MaxRadius * Mathf.SmoothStep(0f, 1f, t);
            DrawCircle(burst.Center, radius * 0.35f, new Color(burst.Color, alpha * 0.30f));
            DrawCircle(burst.Center, radius, new Color(burst.Color, alpha * 0.16f));
            DrawCircle(burst.Center, radius * 0.55f, new Color(burst.Color, alpha * 0.55f));
        }

        var sweep = (_time * 0.16f) % 1f;
        var sweepY = sweep * (size.Y + 80f) - 40f;
        for (var i = 0; i < 18; i++)
        {
            var a = (1f - i / 18f) * 0.018f * fade;
            DrawRect(new Rect2(0, sweepY + i * 2f, size.X, 2f), new Color(UiTheme.Cyan, a));
        }

        var diag = new Color(UiTheme.Magenta, 0.025f * fade);
        for (var i = 0; i < 4; i++)
        {
            var x = size.X * (0.08f + i * 0.26f);
            DrawLine(new Vector2(x, 0), new Vector2(x - size.Y * 0.18f, size.Y), diag, 1);
        }

        for (var i = 0; i < 18; i++)
        {
            var a = (1f - i / 18f) * 0.032f;
            DrawRect(new Rect2(0, i * 4f, size.X, 4f), new Color(0, 0, 0, a));
            DrawRect(new Rect2(0, size.Y - (i + 1) * 4f, size.X, 4f), new Color(0, 0, 0, a));
            DrawRect(new Rect2(i * 4f, 0, 4f, size.Y), new Color(0, 0, 0, a * 0.7f));
            DrawRect(new Rect2(size.X - (i + 1) * 4f, 0, 4f, size.Y), new Color(0, 0, 0, a * 0.7f));
        }
    }

    private void DrawGlow(Vector2 center, float radius, Color color)
    {
        for (var i = 5; i >= 1; i--)
        {
            var a = color.A * (1f - (i - 1) / 5f) * 0.55f;
            DrawCircle(center, radius * i / 5f, new Color(color.R, color.G, color.B, a));
        }
    }
}
