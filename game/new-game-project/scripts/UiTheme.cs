using System;
using Godot;

namespace Netrunner;

/// <summary>Central palette, fonts and reusable widgets for the whole interface.</summary>
public static class UiTheme
{
    // ---------- palette ----------
    public static readonly Color Bg = new("#05080f");
    public static readonly Color Bg2 = new("#08111d");
    public static readonly Color PanelBg = new("#0b1524");
    public static readonly Color PanelHi = new("#122338");
    public static readonly Color PanelSoft = new("#0e1c2e");
    public static readonly Color Line = new("#1e3550");
    public static readonly Color Ink = new("#e9f3ff");
    public static readonly Color Muted = new("#8aa4c0");
    public static readonly Color Dim = new("#5b7189");
    public static readonly Color Cyan = new("#41e6ff");
    public static readonly Color CyanDeep = new("#149bb8");
    public static readonly Color Magenta = new("#ff5ad1");
    public static readonly Color Green = new("#35f0a5");
    public static readonly Color Red = new("#ff5d73");
    public static readonly Color Gold = new("#ffd166");
    public static readonly Color Purple = new("#b58cff");
    public static readonly Color Orange = new("#ff9f43");

    public static readonly SystemFont Font = new()
    {
        FontNames = new[] { "Segoe UI", "Arial", "Noto Sans" },
        FontWeight = 500
    };

    public static readonly SystemFont FontBold = new()
    {
        FontNames = new[] { "Segoe UI Semibold", "Segoe UI", "Arial", "Noto Sans" },
        FontWeight = 700
    };

    public static Theme CreateTheme()
    {
        var theme = new Theme
        {
            DefaultFont = Font,
            DefaultFontSize = 14
        };
        theme.SetColor("font_color", "Label", Ink);
        theme.SetColor("font_color", "Button", Ink);
        theme.SetColor("font_color", "RichTextLabel", Ink);
        theme.SetFontSize("font_size", "Button", 14);
        return theme;
    }

    // ---------- card colors ----------
    public static Color FactionColor(CardData data) => data.Faction switch
    {
        "Anarch" => new Color("#ff4d6d"),
        "Criminal" => new Color("#4d9dff"),
        "Shaper" => new Color("#35f0a5"),
        "Haas-Bioroid" => new Color("#b58cff"),
        "Jinteki" => new Color("#ff5d73"),
        "NBN" => new Color("#ffd166"),
        "Weyland Consortium" => new Color("#ff9f43"),
        _ => data.Side == "Runner" ? Green : Red
    };

    public static Color TypeColor(CardData data) => data.Type switch
    {
        "Agenda" => Purple,
        "ICE" => new Color("#5ec8ff"),
        "Program" => Green,
        "Hardware" => new Color("#4d9dff"),
        "Resource" => new Color("#61e8c8"),
        "Event" => new Color("#ffd166"),
        "Operation" => new Color("#ff9f43"),
        "Asset" => new Color("#ffb86b"),
        "Upgrade" => new Color("#d2a8ff"),
        "Identity" => Gold,
        _ => Muted
    };

    public static string FactionShort(string faction) => faction switch
    {
        "Haas-Bioroid" => "HB",
        "Jinteki" => "JN",
        "NBN" => "NBN",
        "Weyland Consortium" => "WY",
        "Anarch" => "AN",
        "Criminal" => "CR",
        "Shaper" => "SH",
        _ => "??"
    };

    public static string FactionName(string faction) => faction switch
    {
        "Haas-Bioroid" => "Хаас-Биороид",
        "Jinteki" => "Джинтэки",
        "NBN" => "NBN",
        "Weyland Consortium" => "Weyland",
        "Anarch" => "Анархи",
        "Criminal" => "Криминал",
        "Shaper" => "Шейпер",
        _ => faction
    };

    public static string TypeLabel(string type) => type switch
    {
        "Agenda" => "АГЕНДА",
        "ICE" => "ЛЁД",
        "Program" => "ПРОГРАММА",
        "Hardware" => "ЖЕЛЕЗО",
        "Resource" => "РЕСУРС",
        "Event" => "СОБЫТИЕ",
        "Operation" => "ОПЕРАЦИЯ",
        "Asset" => "АКТИВ",
        "Upgrade" => "АПГРЕЙД",
        "Identity" => "ЛИЧНОСТЬ",
        _ => type.ToUpperInvariant()
    };

    // ---------- boxes ----------
    public static StyleBoxFlat Box(Color bg, Color? border = null, int radius = 12,
        int borderWidth = 1, int shadow = 10, Color? shadowColor = null)
    {
        var box = new StyleBoxFlat { BgColor = bg };
        box.SetCornerRadiusAll(radius);
        box.SetBorderWidthAll(borderWidth);
        box.BorderColor = border ?? Colors.Transparent;
        if (shadow > 0)
        {
            box.ShadowSize = shadow;
            box.ShadowColor = shadowColor ?? new Color(0, 0, 0, 0.55f);
            box.ShadowOffset = new Vector2(0, 4);
        }
        return box;
    }

    public static PanelContainer Panel(Color bg, Color? border = null, int radius = 12,
        int borderWidth = 1, int shadow = 10)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Box(bg, border, radius, borderWidth, shadow));
        return panel;
    }

    public static PanelContainer Glass(Color tint, Color? border = null, int radius = 14)
    {
        var bg = new Color(0.035f, 0.06f, 0.10f, 0.88f);
        return Panel(bg, border ?? new Color(tint, 0.45f), radius, 1, 14);
    }

    public static StyleBoxFlat Flat(Color bg, Color? border = null, int radius = 8,
        int borderWidth = 1, int shadow = 0)
    {
        var box = Box(bg, border, radius, borderWidth, shadow);
        box.ContentMarginLeft = 0;
        box.ContentMarginRight = 0;
        box.ContentMarginTop = 0;
        box.ContentMarginBottom = 0;
        return box;
    }

    // ---------- text ----------
    public static Label Text(string text, int size = 14, Color? color = null,
        bool bold = false, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = align,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        label.AddThemeFontOverride("font", bold ? FontBold : Font);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Ink);
        return label;
    }

    public static Label Wrapped(string text, int size = 13, Color? color = null, bool bold = false)
    {
        var label = Text(text, size, color, bold);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return label;
    }

    public static Label Overline(string text, Color? color = null, int size = 10)
    {
        var label = Text(text.ToUpperInvariant(), size, color ?? Dim, true);
        label.AddThemeConstantOverride("outline_size", 0);
        return label;
    }

    public static RichTextLabel Rich(string bbcode, int size = 13, Color? color = null,
        bool fitContent = false)
    {
        var rich = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = fitContent,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Text = bbcode
        };
        rich.AddThemeFontOverride("normal_font", Font);
        rich.AddThemeFontOverride("bold_font", FontBold);
        rich.AddThemeFontSizeOverride("normal_font_size", size);
        rich.AddThemeFontSizeOverride("bold_font_size", size);
        rich.AddThemeColorOverride("default_color", color ?? Ink);
        return rich;
    }

    // ---------- buttons ----------
    public static Button Button(string text, Action action, Color? tint = null,
        int fontSize = 14, bool bold = true)
    {
        var baseColor = tint ?? PanelHi;
        var button = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0, 38),
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        button.AddThemeFontOverride("font", bold ? FontBold : Font);
        button.AddThemeFontSizeOverride("font_size", fontSize);
        button.AddThemeColorOverride("font_color", Ink);
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeColorOverride("font_pressed_color", Colors.White);
        button.AddThemeColorOverride("font_disabled_color", new Color(1, 1, 1, 0.3f));
        button.AddThemeStyleboxOverride("normal", Box(baseColor, new Color(baseColor, 0.9f), 9, 1, 2));
        button.AddThemeStyleboxOverride("hover", Box(baseColor.Lightened(0.12f), Cyan, 9, 1, 8));
        button.AddThemeStyleboxOverride("pressed", Box(baseColor.Darkened(0.12f), Cyan, 9, 2, 2));
        button.AddThemeStyleboxOverride("disabled", Box(new Color(0.08f, 0.11f, 0.16f, 0.7f),
            new Color(1, 1, 1, 0.08f), 9, 1, 0));
        button.Pressed += action;
        return button;
    }

    public static Button MiniButton(string text, Action action, Color? tint = null,
        bool enabled = true, string tooltip = "")
    {
        var color = tint ?? PanelHi;
        var button = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0, 23),
            Disabled = !enabled,
            TooltipText = tooltip,
            MouseDefaultCursorShape = enabled ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow
        };
        button.AddThemeFontOverride("font", FontBold);
        button.AddThemeFontSizeOverride("font_size", 9);
        button.AddThemeColorOverride("font_color", Ink);
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeColorOverride("font_disabled_color", new Color(1, 1, 1, 0.25f));
        button.AddThemeStyleboxOverride("normal", Box(new Color(color, 0.20f), new Color(color, 0.55f), 6, 1, 0));
        button.AddThemeStyleboxOverride("hover", Box(new Color(color, 0.38f), color, 6, 1, 4));
        button.AddThemeStyleboxOverride("pressed", Box(new Color(color, 0.48f), color, 6, 2, 0));
        button.AddThemeStyleboxOverride("disabled", Box(new Color(1, 1, 1, 0.03f), new Color(1, 1, 1, 0.07f), 6, 1, 0));
        button.Pressed += action;
        return button;
    }

    public static PanelContainer StatTile(string label, string value, Color color, string glyph = "")
    {
        var panel = Panel(new Color(0.035f, 0.06f, 0.10f, 0.90f), new Color(color, 0.20f), 8, 1, 0);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 0);
        panel.AddChild(Padded(box, 8, 4, 8, 4));
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 4);
        box.AddChild(top);
        if (!string.IsNullOrWhiteSpace(glyph)) top.AddChild(Text(glyph, 11, color, true));
        top.AddChild(Text(label.ToUpperInvariant(), 8, Dim, true));
        box.AddChild(Text(value, 17, color, true));
        return panel;
    }

    public static Button Ghost(string text, Action action, int fontSize = 13)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0, 34),
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        button.AddThemeFontOverride("font", FontBold);
        button.AddThemeFontSizeOverride("font_size", fontSize);
        button.AddThemeColorOverride("font_color", Muted);
        button.AddThemeColorOverride("font_hover_color", Cyan);
        button.AddThemeColorOverride("font_pressed_color", Colors.White);
        button.AddThemeStyleboxOverride("normal", Box(new Color(0, 0, 0, 0), new Color(1, 1, 1, 0.08f), 8, 1, 0));
        button.AddThemeStyleboxOverride("hover", Box(new Color(Cyan, 0.08f), new Color(Cyan, 0.5f), 8, 1, 4));
        button.AddThemeStyleboxOverride("pressed", Box(new Color(Cyan, 0.16f), Cyan, 8, 1, 0));
        button.Pressed += action;
        return button;
    }

    /// <summary>A large two-line action tile used in the action bar.</summary>
    public static Control ActionButton(string glyph, string title, string hint, Color accent,
        Action action, bool enabled = true, string? disabledReason = null)
    {
        var panel = Panel(new Color(0.045f, 0.075f, 0.12f, 0.95f),
            new Color(accent, enabled ? 0.42f : 0.12f), 10, 1, enabled ? 6 : 0);
        panel.CustomMinimumSize = new Vector2(132, 52);
        panel.MouseFilter = Control.MouseFilterEnum.Stop;
        panel.MouseDefaultCursorShape = enabled ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow;
        if (!enabled) panel.Modulate = new Color(1, 1, 1, 0.45f);
        if (!string.IsNullOrWhiteSpace(disabledReason)) panel.TooltipText = disabledReason;

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 10);
        margin.AddThemeConstantOverride("margin_right", 12);
        margin.AddThemeConstantOverride("margin_top", 6);
        margin.AddThemeConstantOverride("margin_bottom", 6);
        panel.AddChild(margin);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 9);
        margin.AddChild(row);

        row.AddChild(IconBadge(glyph, accent, 32, 15));

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 0);
        col.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(col);
        col.AddChild(Text(title, 13, enabled ? Ink : Muted, true));
        if (!string.IsNullOrWhiteSpace(hint))
            col.AddChild(Text(hint, 10, enabled ? accent.Lightened(0.15f) : Dim));

        MakePassive(panel, true);
        panel.MouseFilter = Control.MouseFilterEnum.Stop;
        if (enabled)
        {
            panel.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                    action();
            };
            panel.MouseEntered += () =>
            {
                panel.AddThemeStyleboxOverride("panel",
                    Box(new Color(accent, 0.14f), accent, 10, 1, 10));
            };
            panel.MouseExited += () =>
            {
                panel.AddThemeStyleboxOverride("panel",
                    Box(new Color(0.045f, 0.075f, 0.12f, 0.95f), new Color(accent, 0.42f), 10, 1, 6));
            };
        }
        return panel;
    }

    // ---------- small widgets ----------
    public static PanelContainer Chip(string text, Color color, int fontSize = 11, bool filled = false)
    {
        var chip = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var style = Box(filled ? new Color(color, 0.20f) : new Color(0.035f, 0.06f, 0.10f, 0.92f),
            new Color(color, filled ? 0.65f : 0.35f), 6, 1, 0);
        style.ContentMarginLeft = 7;
        style.ContentMarginRight = 7;
        style.ContentMarginTop = 2;
        style.ContentMarginBottom = 2;
        chip.AddThemeStyleboxOverride("panel", style);
        chip.AddChild(Text(text, fontSize, filled ? color.Lightened(0.2f) : color, true));
        return chip;
    }

    public static PanelContainer Badge(string text, Color color, int fontSize = 10)
    {
        var chip = Chip(text, color, fontSize, true);
        return chip;
    }

    public static PanelContainer IconBadge(string glyph, Color color, int size = 36, int fontSize = 18)
    {
        var badge = new PanelContainer
        {
            CustomMinimumSize = new Vector2(size, size),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        var style = Box(new Color(color, 0.13f), new Color(color, 0.55f), size / 2, 1, 0);
        style.ContentMarginLeft = 0;
        style.ContentMarginRight = 0;
        style.ContentMarginTop = 0;
        style.ContentMarginBottom = 0;
        badge.AddThemeStyleboxOverride("panel", style);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        badge.AddChild(center);
        center.AddChild(Text(glyph, fontSize, color, true, HorizontalAlignment.Center));
        return badge;
    }

    public static Control Pips(int value, int max, Color color, int size = 9, int gap = 4)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", gap);
        for (var i = 0; i < max; i++)
        {
            var dot = new PanelContainer
            {
                CustomMinimumSize = new Vector2(size, size),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            var style = new StyleBoxFlat
            {
                BgColor = i < value ? color : new Color(1, 1, 1, 0.06f),
                BorderColor = i < value ? color.Lightened(0.2f) : new Color(1, 1, 1, 0.12f)
            };
            style.SetCornerRadiusAll(size / 2);
            style.SetBorderWidthAll(1);
            dot.AddThemeStyleboxOverride("panel", style);
            row.AddChild(dot);
        }
        return row;
    }

    public static Control HDivider(Color? color = null)
    {
        return new ColorRect
        {
            Color = color ?? Line,
            CustomMinimumSize = new Vector2(0, 1),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }

    public static Control VDivider(Color? color = null, int height = 0)
    {
        return new ColorRect
        {
            Color = color ?? Line,
            CustomMinimumSize = new Vector2(1, height),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }

    public static Control Spacer(float height = 8)
    {
        return new Control
        {
            CustomMinimumSize = new Vector2(0, height),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }

    public static Control HSpacer(float width = 8)
    {
        return new Control
        {
            CustomMinimumSize = new Vector2(width, 0),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }

    public static MarginContainer Padded(Control child, int left, int top, int right, int bottom)
    {
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", left);
        margin.AddThemeConstantOverride("margin_top", top);
        margin.AddThemeConstantOverride("margin_right", right);
        margin.AddThemeConstantOverride("margin_bottom", bottom);
        margin.MouseFilter = Control.MouseFilterEnum.Ignore;
        margin.AddChild(child);
        return margin;
    }

    public static MarginContainer Padded(Control child, int all) => Padded(child, all, all, all, all);

    public static ProgressBar Bar(float value, float max, Color color, int height = 9)
    {
        var bar = new ProgressBar
        {
            MinValue = 0,
            MaxValue = max,
            Value = value,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0, height),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        bar.AddThemeStyleboxOverride("background", Box(new Color(1, 1, 1, 0.07f), null, height / 2, 0, 0));
        bar.AddThemeStyleboxOverride("fill", Box(color, null, height / 2, 0, 0));
        return bar;
    }

    public static TextureRect GradientTexture(Color top, Color bottom, bool horizontal = false)
    {
        var gradient = new Gradient();
        gradient.AddPoint(0, top);
        gradient.AddPoint(1, bottom);
        var texture = new GradientTexture2D
        {
            Gradient = gradient,
            Width = 8,
            Height = 64,
            Fill = GradientTexture2D.FillEnum.Linear,
            FillFrom = horizontal ? new Vector2(0, 0.5f) : new Vector2(0.5f, 0),
            FillTo = horizontal ? new Vector2(1, 0.5f) : new Vector2(0.5f, 1)
        };
        return new TextureRect
        {
            Texture = texture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }

    public static void MakePassive(Control root, bool includeRoot = false)
    {
        if (includeRoot) root.MouseFilter = Control.MouseFilterEnum.Ignore;
        foreach (var child in root.GetChildren())
        {
            if (child is Control control)
            {
                control.MouseFilter = Control.MouseFilterEnum.Ignore;
                MakePassive(control, false);
            }
        }
    }

    public static string Tokens(string text) => text
        .Replace("[Recurring Credits]", "⟳")
        .Replace("[Credits]", "¤")
        .Replace("[Click]", "⏱")
        .Replace("[Memory Unit]", "MU")
        .Replace("[Link]", "🔗")
        .Replace("[Trash]", "🗑")
        .Replace("[Subroutine]", "◆");

    public static string Plain(string text) => Tokens(text ?? "")
        .Replace("[b]", "").Replace("[/b]", "")
        .Replace("[i]", "").Replace("[/i]", "")
        .Replace("[u]", "").Replace("[/u]", "");

    public static string Esc(string text) => text.Replace("[", "[lb]");
}
