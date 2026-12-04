using System;
using System.Collections.Generic;
using Godot;

namespace Netrunner;

/// <summary>Procedural card illustration. No external art required.</summary>
public sealed partial class CardArt : Control
{
    private Color _accent = UiTheme.Cyan;
    private string _type = "Event";
    private string _code = "";
    private bool _back;
    private bool _facedown;
    private int _seed = 1;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    public void Configure(CardData data, bool facedown)
    {
        _code = data.Code;
        _accent = UiTheme.TypeColor(data);
        _type = data.Type;
        _facedown = facedown;
        _back = false;
        _seed = StableHash(data.Code);
        QueueRedraw();
    }

    public void ConfigureBack(Color accent)
    {
        _accent = accent;
        _back = true;
        _facedown = false;
        _seed = 1337;
        QueueRedraw();
    }

    private static int StableHash(string text)
    {
        var hash = 17;
        foreach (var c in text) hash = unchecked(hash * 31 + c);
        return Math.Abs(hash);
    }

    public override void _Draw()
    {
        var size = Size;
        if (size.X < 8 || size.Y < 8) return;

        // Vertical gradient background.
        var top = new Color(0.018f, 0.032f, 0.058f);
        var bottom = _accent.Darkened(0.72f);
        const int strips = 36;
        for (var i = 0; i < strips; i++)
        {
            var t = i / (float)(strips - 1);
            var color = top.Lerp(bottom, t);
            DrawRect(new Rect2(0, size.Y * i / strips, size.X, size.Y / strips + 1), color);
        }

        // Diagonal facet.
        DrawColoredPolygon(new[]
        {
            new Vector2(0, size.Y), new Vector2(size.X, 0),
            new Vector2(size.X, size.Y * 0.42f), new Vector2(0, size.Y)
        }, new Color(_accent, 0.055f));

        if (_back || _facedown)
        {
            DrawBack(size);
            return;
        }

        // Grid.
        var grid = new Color(_accent, 0.055f);
        var step = Math.Max(10f, size.X / 10f);
        for (var x = step; x < size.X; x += step)
            DrawLine(new Vector2(x, 0), new Vector2(x, size.Y), grid, 1);
        for (var y = step; y < size.Y; y += step)
            DrawLine(new Vector2(0, y), new Vector2(size.X, y), grid, 1);

        var rng = new Random(_seed);
        // Distant moons / megastructures.
        for (var i = 0; i < 3; i++)
        {
            var center = new Vector2(size.X * (0.18f + (float)rng.NextDouble() * 0.64f),
                size.Y * (0.12f + (float)rng.NextDouble() * 0.55f));
            var radius = size.X * (0.07f + (float)rng.NextDouble() * 0.10f);
            for (var ring = 4; ring >= 1; ring--)
                DrawCircle(center, radius * ring / 4f, new Color(_accent, 0.025f));
            DrawCircle(center, radius, new Color(_accent, 0.16f));
            DrawArc(center, radius * 1.35f, 0, Mathf.Tau, 32, new Color(_accent, 0.3f), 1, true);
        }

        // Circuit traces.
        for (var i = 0; i < 4; i++)
        {
            var x = size.X * (0.08f + (float)rng.NextDouble() * 0.84f);
            var y = size.Y * (0.1f + (float)rng.NextDouble() * 0.8f);
            var pts = new List<Vector2> { new(x, y) };
            var dir = rng.Next(2) == 0 ? 1 : -1;
            for (var k = 0; k < 3; k++)
            {
                x += dir * size.X * (0.08f + (float)rng.NextDouble() * 0.12f);
                y += (float)rng.NextDouble() > 0.5f ? size.Y * 0.09f : -size.Y * 0.07f;
                pts.Add(new Vector2(Mathf.Clamp(x, 2, size.X - 2), Mathf.Clamp(y, 2, size.Y - 2)));
            }
            DrawPolyline(pts.ToArray(), new Color(_accent, 0.20f), Math.Max(1, size.X * 0.008f), true);
            foreach (var p in pts)
                DrawCircle(p, Math.Max(1.2f, size.X * 0.014f), new Color(_accent, 0.55f));
        }

        DrawTypeIcon(size, _accent);

        // Scanlines.
        for (var y = 0f; y < size.Y; y += 3f)
            DrawRect(new Rect2(0, y, size.X, 1), new Color(0, 0, 0, 0.055f));

        // Inner vignette.
        DrawRect(new Rect2(0, 0, size.X, 1), new Color(1, 1, 1, 0.08f));
        DrawRect(new Rect2(0, size.Y - 1, size.X, 1), new Color(0, 0, 0, 0.4f));
    }

    private void DrawBack(Vector2 size)
    {
        var accent = _accent;
        for (var i = 0; i < 5; i++)
        {
            var inset = size.X * (0.08f + i * 0.055f);
            var rect = new Rect2(inset, size.Y * 0.5f - inset * 0.7f, size.X - inset * 2, inset * 1.4f);
            DrawRect(rect, new Color(accent, 0.04f + i * 0.02f), false, 1);
        }

        var c = new Vector2(size.X * 0.5f, size.Y * 0.46f);
        var r = size.X * 0.25f;
        for (var ring = 3; ring >= 1; ring--)
            DrawCircle(c, r * ring / 3f, new Color(accent, 0.035f));
        DrawPolyline(new[]
        {
            c + new Vector2(0, -r), c + new Vector2(r, 0),
            c + new Vector2(0, r), c + new Vector2(-r, 0), c + new Vector2(0, -r)
        }, new Color(accent, 0.8f), Math.Max(1.4f, size.X * 0.014f), true);
        DrawPolyline(new[]
        {
            c + new Vector2(0, -r * 0.52f), c + new Vector2(r * 0.52f, 0),
            c + new Vector2(0, r * 0.52f), c + new Vector2(-r * 0.52f, 0), c + new Vector2(0, -r * 0.52f)
        }, new Color(accent, 0.38f), Math.Max(1f, size.X * 0.008f), true);
        DrawCircle(c, Math.Max(2f, size.X * 0.028f), new Color(accent, 0.9f));

        // Hex mesh.
        var mesh = new Color(accent, 0.09f);
        var s = size.X / 7f;
        for (var row = 0; row < 5; row++)
        for (var col = 0; col < 4; col++)
        {
            var center = new Vector2(s * (col + 0.5f) + (row % 2) * s * 0.5f, size.Y * 0.12f + row * s * 0.55f);
            if (center.Y > size.Y * 0.85f) continue;
            var pts = new Vector2[7];
            for (var k = 0; k < 6; k++)
            {
                var a = Mathf.Pi / 3f * k + Mathf.Pi / 6f;
                pts[k] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * 0.34f;
            }
            pts[6] = pts[0];
            DrawPolyline(pts, mesh, 1, true);
        }
    }

    private void DrawTypeIcon(Vector2 size, Color accent)
    {
        var c = new Vector2(size.X * 0.5f, size.Y * 0.5f);
        var r = Math.Min(size.X, size.Y) * 0.30f;
        var glow = new Color(accent, 0.08f);
        var bright = new Color(accent, 0.92f);
        var dark = new Color(0.01f, 0.02f, 0.03f, 0.55f);

        switch (_type)
        {
            case "Agenda":
                Diamond(c + new Vector2(0, 1.5f), r * 1.08f, dark);
                Diamond(c, r, glow);
                Diamond(c, r * 0.92f, bright);
                DrawLine(c + new Vector2(-r * 0.45f, 0), c + new Vector2(r * 0.45f, 0), new Color(0.02f, 0.03f, 0.05f, 0.65f), Math.Max(1.5f, r * 0.10f));
                break;
            case "ICE":
                Hex(c, r, glow, 1.1f);
                Hex(c, r * 0.92f, bright, 1.1f);
                Hex(c, r * 0.45f, new Color(accent, 0.55f), 1.4f);
                break;
            case "Program":
                Tri(c + new Vector2(0, r * 0.12f), r * 1.05f, dark);
                Tri(c, r, bright);
                DrawCircle(c + new Vector2(0, r * 0.28f), r * 0.16f, new Color(0.02f, 0.03f, 0.05f, 0.75f));
                break;
            case "Hardware":
                var rect = new Rect2(c - new Vector2(r * 0.76f, r * 0.76f), new Vector2(r * 1.52f, r * 1.52f));
                DrawRect(rect, dark);
                DrawRect(rect.Grow(-r * 0.10f), bright, false, Math.Max(1.5f, r * 0.10f));
                DrawRect(rect.Grow(-r * 0.34f), new Color(accent, 0.40f), false, Math.Max(1f, r * 0.07f));
                break;
            case "Resource":
                DrawCircle(c, r * 1.12f, glow);
                DrawArc(c, r * 0.98f, 0, Mathf.Tau, 48, bright, Math.Max(1.5f, r * 0.08f), true);
                DrawArc(c, r * 0.58f, 0, Mathf.Tau, 48, new Color(accent, 0.45f), Math.Max(1f, r * 0.06f), true);
                DrawCircle(c, r * 0.16f, bright);
                break;
            case "Event":
                var bolt = new[]
                {
                    c + new Vector2(-r * 0.18f, -r), c + new Vector2(r * 0.58f, -r * 0.12f),
                    c + new Vector2(r * 0.12f, -r * 0.02f), c + new Vector2(r * 0.42f, r),
                    c + new Vector2(-r * 0.50f, r * 0.18f), c + new Vector2(-r * 0.08f, r * 0.06f)
                };
                DrawColoredPolygon(bolt, dark);
                var bolt2 = new Vector2[bolt.Length];
                for (var k = 0; k < bolt.Length; k++) bolt2[k] = c + (bolt[k] - c) * 0.92f;
                DrawColoredPolygon(bolt2, bright);
                break;
            case "Operation":
                for (var k = 0; k < 3; k++)
                {
                    var y = c.Y - r * 0.55f + k * r * 0.55f;
                    DrawPolyline(new[]
                    {
                        new Vector2(c.X - r * 0.62f, y), new Vector2(c.X, y + r * 0.34f),
                        new Vector2(c.X + r * 0.62f, y)
                    }, new Color(accent, 0.92f - k * 0.2f), Math.Max(1.5f, r * 0.11f), true);
                }
                break;
            case "Asset":
                var cube = new Rect2(c - new Vector2(r * 0.68f, r * 0.55f), new Vector2(r * 1.36f, r * 1.10f));
                DrawRect(cube, dark);
                DrawRect(cube, bright, false, Math.Max(1.5f, r * 0.09f));
                DrawLine(cube.Position, cube.Position + new Vector2(r * 0.34f, -r * 0.28f), bright, Math.Max(1.2f, r * 0.07f));
                DrawLine(cube.Position + new Vector2(cube.Size.X, 0), cube.Position + new Vector2(r * 0.34f, -r * 0.28f), bright, Math.Max(1.2f, r * 0.07f));
                DrawLine(cube.End, cube.End + new Vector2(r * 0.34f, -r * 0.28f), bright, Math.Max(1.2f, r * 0.07f));
                break;
            case "Upgrade":
                DrawPolyline(new[]
                {
                    c + new Vector2(0, -r), c + new Vector2(r * 0.84f, 0),
                    c + new Vector2(0, r), c + new Vector2(-r * 0.84f, 0), c + new Vector2(0, -r)
                }, new Color(accent, 0.30f), Math.Max(1.5f, r * 0.12f), true);
                DrawLine(c + new Vector2(0, r * 0.45f), c + new Vector2(0, -r * 0.42f), bright, Math.Max(2f, r * 0.13f));
                DrawPolyline(new[]
                {
                    c + new Vector2(-r * 0.42f, 0), c + new Vector2(0, -r * 0.45f), c + new Vector2(r * 0.42f, 0)
                }, bright, Math.Max(2f, r * 0.13f), true);
                break;
            case "Identity":
                DrawCircle(c, r * 1.1f, glow);
                DrawArc(c, r, 0, Mathf.Tau, 48, bright, Math.Max(1.5f, r * 0.09f), true);
                Diamond(c, r * 0.52f, new Color(accent, 0.75f));
                break;
            default:
                Diamond(c, r, bright);
                break;
        }
    }

    private void Diamond(Vector2 c, float r, Color color)
    {
        DrawColoredPolygon(new[]
        {
            c + new Vector2(0, -r), c + new Vector2(r, 0),
            c + new Vector2(0, r), c + new Vector2(-r, 0)
        }, color);
    }

    private void Tri(Vector2 c, float r, Color color)
    {
        DrawColoredPolygon(new[]
        {
            c + new Vector2(0, -r), c + new Vector2(r * 0.9f, r * 0.72f),
            c + new Vector2(-r * 0.9f, r * 0.72f)
        }, color);
    }

    private void Hex(Vector2 c, float r, Color color, float width)
    {
        var pts = new Vector2[7];
        for (var k = 0; k < 6; k++)
        {
            var a = Mathf.Pi / 3f * k - Mathf.Pi / 2f;
            pts[k] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }
        pts[6] = pts[0];
        DrawPolyline(pts, color, Math.Max(1.2f, r * 0.09f) * width, true);
    }
}

/// <summary>Builds a complete card face or card back from data.</summary>
public static class CardWidget
{
    public const float BaseWidth = 140f;
    public const float BaseHeight = 176f;

    public static Control Build(CardInstance card, bool faceDown, bool selected,
        float width = BaseWidth, float height = BaseHeight, bool detailed = false)
    {
        var data = card.Data;
        var typeColor = UiTheme.TypeColor(data);
        var factionColor = UiTheme.FactionColor(data);
        var borderColor = selected ? UiTheme.Gold : new Color(faceDown ? UiTheme.Red : typeColor, 0.62f);

        // Outer wrapper owns the neon border and shadow; the inner panel owns the card face.
        // Splitting them keeps Godot from clipping the outer glow.
        var wrapper = new PanelContainer();
        wrapper.CustomMinimumSize = new Vector2(width, height);
        wrapper.Size = new Vector2(width, height);
        wrapper.ClipContents = false;
        wrapper.MouseFilter = Control.MouseFilterEnum.Stop;
        wrapper.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        wrapper.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0, 0, 0, 0), borderColor,
            selected ? 12 : 10, selected ? 2 : 1, selected ? 22 : 12,
            new Color(borderColor, selected ? 0.45f : 0.25f)));
        wrapper.TooltipText = faceDown
            ? "Скрытая карта корпорации" + (card.Advancements > 0 ? $"\nМаркеров: {card.Advancements}" : "")
            : $"{data.DisplayName}\n{UiTheme.TypeLabel(data.Type)} · {UiTheme.FactionName(data.Faction)}\n\n{UiTheme.Plain(data.TextRu)}";

        var panel = new PanelContainer();
        panel.CustomMinimumSize = new Vector2(width, height);
        panel.Size = new Vector2(width, height);
        panel.ClipContents = true;
        panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        var inner = UiTheme.Box(new Color(0.020f, 0.035f, 0.060f, 0.99f), null, 9, 0, 0);
        inner.ContentMarginLeft = 2;
        inner.ContentMarginRight = 2;
        inner.ContentMarginTop = 2;
        inner.ContentMarginBottom = 2;
        panel.AddThemeStyleboxOverride("panel", inner);
        wrapper.AddChild(panel);

        var scale = width / BaseWidth;
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 0);
        content.MouseFilter = Control.MouseFilterEnum.Ignore;
        panel.AddChild(UiTheme.Padded(content, Math.Max(3, (int)(4 * scale)), Math.Max(3, (int)(4 * scale)),
            Math.Max(3, (int)(4 * scale)), Math.Max(3, (int)(4 * scale))));

        if (faceDown)
        {
            BuildFaceDown(panel, content, card, width, height, scale, factionColor);
            UiTheme.MakePassive(panel);
            wrapper.MouseFilter = Control.MouseFilterEnum.Stop;
            return wrapper;
        }

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 4);
        header.CustomMinimumSize = new Vector2(0, 22 * scale);
        content.AddChild(header);

        var gemColor = data.IsAgenda ? UiTheme.Purple : typeColor;
        var gem = UiTheme.Panel(new Color(gemColor, 0.18f), new Color(gemColor, 0.8f),
            Math.Max(9, (int)(11 * scale)), 1, 0);
        gem.CustomMinimumSize = new Vector2(22 * scale, 22 * scale);
        var gemStyle = new StyleBoxFlat { BgColor = new Color(gemColor, 0.16f), BorderColor = new Color(gemColor, 0.75f) };
        gemStyle.SetCornerRadiusAll(Math.Max(9, (int)(11 * scale)));
        gemStyle.SetBorderWidthAll(1);
        gem.AddThemeStyleboxOverride("panel", gemStyle);
        var gemCenter = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        gem.AddChild(gemCenter);
        var cost = data.IsAgenda ? data.AdvancementCost : data.Cost;
        gemCenter.AddChild(UiTheme.Text(cost.ToString(), Math.Max(9, (int)(10 * scale)),
            gemColor.Lightened(0.25f), true, HorizontalAlignment.Center));
        gem.TooltipText = data.IsAgenda ? "Требуется маркеров" : "Стоимость";
        header.AddChild(gem);

        var headerSpacer = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        header.AddChild(headerSpacer);
        header.AddChild(UiTheme.Chip(UiTheme.FactionShort(data.Faction), factionColor, Math.Max(7, (int)(8 * scale))));

        var titleHolder = new Control
        {
            CustomMinimumSize = new Vector2(0, 25 * scale),
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        content.AddChild(titleHolder);
        var title = UiTheme.Text(data.DisplayName, Math.Max(8, (int)(10.5f * scale)),
            UiTheme.Ink, true, HorizontalAlignment.Center);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        title.VerticalAlignment = VerticalAlignment.Center;
        title.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        titleHolder.AddChild(title);

        var art = new CardArt { CustomMinimumSize = new Vector2(0, (detailed ? 78 : 48) * scale) };
        art.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        art.Configure(data, false);
        content.AddChild(art);

        var typeRow = new HBoxContainer();
        typeRow.AddThemeConstantOverride("separation", 4);
        typeRow.CustomMinimumSize = new Vector2(0, 13 * scale);
        content.AddChild(typeRow);
        typeRow.AddChild(new ColorRect
        {
            Color = typeColor,
            CustomMinimumSize = new Vector2(3, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore
        });
        var typeText = data.Type == "ICE" && !string.IsNullOrWhiteSpace(data.Subtype)
            ? UiTheme.TypeLabel(data.Type) + " · " + data.Subtype.ToUpperInvariant()
            : UiTheme.TypeLabel(data.Type);
        typeRow.AddChild(UiTheme.Text(typeText, Math.Max(6, (int)(7.2f * scale)), typeColor, true));

        var rulesHolder = new Control
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        content.AddChild(rulesHolder);
        var rules = new RichTextLabel
        {
            BbcodeEnabled = false,
            Text = string.IsNullOrWhiteSpace(data.TextRu) ? "—" : UiTheme.Plain(data.TextRu),
            FitContent = false,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipContents = true
        };
        rules.AddThemeFontOverride("normal_font", UiTheme.Font);
        rules.AddThemeFontSizeOverride("normal_font_size", Math.Max(6, (int)(6.8f * scale)));
        rules.AddThemeColorOverride("default_color", new Color(UiTheme.Ink, 0.88f));
        rules.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        rulesHolder.AddChild(rules);

        var bottom = new HBoxContainer();
        bottom.AddThemeConstantOverride("separation", 4);
        bottom.CustomMinimumSize = new Vector2(0, 15 * scale);
        content.AddChild(bottom);

        var subtype = UiTheme.Text(string.IsNullOrWhiteSpace(data.Subtype) ? " " : data.Subtype.ToUpperInvariant(),
            Math.Max(6, (int)(6.4f * scale)), UiTheme.Dim);
        subtype.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        subtype.ClipContents = true;
        bottom.AddChild(subtype);

        foreach (var stat in Stats(data))
        {
            if (!string.IsNullOrWhiteSpace(stat.Item1))
                bottom.AddChild(UiTheme.Text(stat.Item1, Math.Max(6, (int)(7 * scale)), stat.Item2, true));
        }

        UiTheme.MakePassive(panel);
        wrapper.MouseFilter = Control.MouseFilterEnum.Stop;
        return wrapper;
    }

    private static void BuildFaceDown(PanelContainer panel, VBoxContainer content, CardInstance card,
        float width, float height, float scale, Color factionColor)
    {
        var art = new CardArt();
        art.ConfigureBack(factionColor);
        art.CustomMinimumSize = new Vector2(0, height - 40 * scale);
        art.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        art.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        content.AddChild(art);

        var bottom = new HBoxContainer();
        bottom.AddThemeConstantOverride("separation", 4);
        bottom.CustomMinimumSize = new Vector2(0, 18 * scale);
        content.AddChild(bottom);

        var label = UiTheme.Text("КОРПОРАЦИЯ", Math.Max(6, (int)(7 * scale)), new Color(factionColor, 0.9f), true);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        bottom.AddChild(label);

        if (card.Advancements > 0)
            bottom.AddChild(UiTheme.Chip("â—† " + card.Advancements, UiTheme.Purple, Math.Max(7, (int)(7.5f * scale)), true));
        else
            bottom.AddChild(UiTheme.Chip("?", new Color(factionColor, 0.8f), Math.Max(7, (int)(7.5f * scale))));
    }

    private static IEnumerable<(string, Color)> Stats(CardData data)
    {
        switch (data.Type)
        {
            case "ICE":
                yield return ($"СИЛА {data.Strength}", UiTheme.Cyan);
                break;
            case "Program":
                yield return ($"MU {data.MemoryUnits}", UiTheme.Green);
                break;
            case "Agenda":
                yield return ($"{data.AgendaPoints} AP", UiTheme.Purple);
                break;
            case "Asset":
            case "Upgrade":
                if (data.TrashCost >= 0) yield return ($"ðŸ—‘ {data.TrashCost}", UiTheme.Orange);
                break;
            case "Identity":
                if (data.BaseLink > 0) yield return ($"LINK {data.BaseLink}", UiTheme.Cyan);
                break;
        }
    }
}

/// <summary>Overlapping stack for ICE lanes, server roots and the rig.</summary>
public sealed partial class CardStack : Control
{
    public bool Horizontal { get; set; }
    public float CardWidth { get; private set; } = 68;
    public float CardHeight { get; private set; } = 86;
    public float Step { get; private set; } = 26;

    private readonly List<Control> _cards = new();

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += Layout;
    }

    public void Configure(IEnumerable<Control> cards, float cardWidth, float cardHeight, float step,
        bool horizontal = false)
    {
        foreach (var old in _cards)
        {
            RemoveChild(old);
            old.QueueFree();
        }
        _cards.Clear();

        Horizontal = horizontal;
        CardWidth = cardWidth;
        CardHeight = cardHeight;
        Step = step;
        foreach (var card in cards)
        {
            card.Size = new Vector2(cardWidth, cardHeight);
            _cards.Add(card);
            AddChild(card);
        }

        var count = Math.Max(0, _cards.Count - 1);
        CustomMinimumSize = horizontal
            ? new Vector2(cardWidth + step * count, cardHeight)
            : new Vector2(cardWidth, cardHeight + step * count);
        Layout();
    }

    public void Layout()
    {
        if (_cards.Count == 0) return;
        var width = Math.Max(Size.X, CustomMinimumSize.X);
        var height = Math.Max(Size.Y, CustomMinimumSize.Y);
        var count = _cards.Count - 1;
        for (var i = 0; i < _cards.Count; i++)
        {
            var card = _cards[i];
            card.Size = new Vector2(CardWidth, CardHeight);
            card.PivotOffset = new Vector2(CardWidth / 2f, CardHeight / 2f);
            if (Horizontal)
            {
                var total = CardWidth + Step * count;
                card.Position = new Vector2((width - total) / 2f + i * Step, (height - CardHeight) / 2f);
            }
            else
            {
                var total = CardHeight + Step * count;
                card.Position = new Vector2((width - CardWidth) / 2f, (height - total) / 2f + i * Step);
            }
            card.ZIndex = i;
        }
    }
}

/// <summary>Hand fan: overlapping, rotated cards with hover/selection lift.</summary>
public sealed partial class FanLayout : Control
{
    public float CardWidth = CardWidget.BaseWidth;
    public float CardHeight = CardWidget.BaseHeight;

    private readonly List<Control> _cards = new();
    private readonly Dictionary<Control, (Vector2 Pos, float Rot, int Z)> _bases = new();
    private readonly Dictionary<Control, Tween> _tweens = new();
    private Control? _hovered;
    private Control? _selected;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = false;
        Resized += Layout;
    }

    public void AddCard(Control card)
    {
        card.Size = new Vector2(CardWidth, CardHeight);
        _cards.Add(card);
        AddChild(card);
    }

    public void Layout()
    {
        if (_cards.Count == 0) return;
        var width = Math.Max(Size.X, 320);
        var baseY = Math.Max(0, Size.Y - CardHeight - 2);
        var spacing = _cards.Count <= 1 ? 0 :
            Math.Min(CardWidth * 0.92f, (width - CardWidth - 12) / (_cards.Count - 1));
        var maxRot = Math.Min(9f, 2.8f * (_cards.Count - 1));
        var mid = (_cards.Count - 1) / 2f;

        for (var i = 0; i < _cards.Count; i++)
        {
            var card = _cards[i];
            var t = _cards.Count <= 1 ? 0f : (i - mid) / Math.Max(1f, mid);
            var x = width / 2f + (i - mid) * spacing - CardWidth / 2f;
            var y = baseY + Mathf.Abs(t) * 7f;
            var rot = Mathf.DegToRad(t * maxRot);
            _bases[card] = (new Vector2(x, y), rot, i);
            card.PivotOffset = new Vector2(CardWidth / 2f, CardHeight);
            Apply(card, card == _hovered, card == _selected && card != _hovered, true);
        }
        if (_cards.Count > 0)
        {
            var c0 = _cards[0];
        }
    }

    public void SetSelected(Control? card)
    {
        var old = _selected;
        _selected = card;
        if (old != null && old != card) Apply(old, false, false, false);
        if (card != null) Apply(card, card == _hovered, true, false);
    }

    public void SetHover(Control card, bool hovered)
    {
        if (hovered) _hovered = card;
        else if (_hovered == card) _hovered = null;
        Apply(card, hovered, card == _selected, false);
    }

    private void Apply(Control card, bool hovered, bool selected, bool instant)
    {
        if (!_bases.TryGetValue(card, out var b)) return;
        var pos = b.Pos;
        var rot = b.Rot;
        var scale = 1f;
        var z = b.Z;
        if (selected)
        {
            pos += new Vector2(0, -13);
            rot = 0;
            scale = 1.025f;
            z = 60 + b.Z;
        }
        if (hovered)
        {
            pos += new Vector2(0, -24);
            rot = 0;
            scale = 1.06f;
            z = 120 + b.Z;
        }

        card.ZIndex = z;
        if (instant)
        {
            if (_tweens.TryGetValue(card, out var running))
            {
                running.Kill();
                _tweens.Remove(card);
            }
            card.Position = pos;
            card.Rotation = rot;
            card.Scale = new Vector2(scale, scale);
            return;
        }

        if (_tweens.TryGetValue(card, out var oldTween)) oldTween.Kill();
        var tween = CreateTween().SetParallel();
        tween.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(card, "position", pos, 0.15);
        tween.TweenProperty(card, "rotation", rot, 0.15);
        tween.TweenProperty(card, "scale", new Vector2(scale, scale), 0.15);
        _tweens[card] = tween;
    }
}

/// <summary>Neon diamond logo used on menus and panels.</summary>
public sealed partial class LogoMark : Control
{
    public Color Accent { get; set; } = UiTheme.Cyan;
    public Color Accent2 { get; set; } = UiTheme.Magenta;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var s = Math.Min(Size.X, Size.Y);
        var c = Size / 2f;
        DrawCircle(c, s * 0.46f, new Color(Accent, 0.06f));
        DrawCircle(c, s * 0.36f, new Color(Accent, 0.05f));
        var outer = new[]
        {
            c + new Vector2(0, -s * 0.40f), c + new Vector2(s * 0.40f, 0),
            c + new Vector2(0, s * 0.40f), c + new Vector2(-s * 0.40f, 0), c + new Vector2(0, -s * 0.40f)
        };
        DrawPolyline(outer, new Color(Accent, 0.9f), Math.Max(1.5f, s * 0.045f), true);
        var inner = new[]
        {
            c + new Vector2(0, -s * 0.22f), c + new Vector2(s * 0.22f, 0),
            c + new Vector2(0, s * 0.22f), c + new Vector2(-s * 0.22f, 0), c + new Vector2(0, -s * 0.22f)
        };
        DrawPolyline(inner, new Color(Accent2, 0.9f), Math.Max(1f, s * 0.03f), true);
        DrawLine(c + new Vector2(-s * 0.4f, 0), c + new Vector2(-s * 0.22f, 0), new Color(Accent, 0.5f), 1);
        DrawLine(c + new Vector2(s * 0.22f, 0), c + new Vector2(s * 0.4f, 0), new Color(Accent, 0.5f), 1);
        DrawCircle(c, Math.Max(1.5f, s * 0.05f), Colors.White);
    }
}
