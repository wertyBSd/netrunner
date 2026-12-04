class_name UiTheme
extends RefCounted

const bg: Color = Color(0.0196, 0.0314, 0.0588, 1.0)
const bg2: Color = Color(0.0314, 0.0667, 0.0824, 1.0)
const panel_bg: Color = Color(0.0431, 0.0824, 0.1412, 1.0)
const panel_hi: Color = Color(0.0706, 0.1373, 0.2157, 1.0)
const panel_soft: Color = Color(0.0549, 0.1098, 0.1804, 1.0)
const line: Color = Color(0.1176, 0.2078, 0.3137, 1.0)
const ink: Color = Color(0.914, 0.952, 0.961, 1.0)
const muted: Color = Color(0.541, 0.639, 0.753, 1.0)
const dim: Color = Color(0.357, 0.443, 0.541, 1.0)
const cyan: Color = Color(0.255, 0.9, 1.0, 1.0)
const cyan_deep: Color = Color(0.0784, 0.6078, 0.7216, 1.0)
const magenta: Color = Color(1.0, 0.353, 0.808, 1.0)
const green: Color = Color(0.2078, 1.0, 0.627, 1.0)
const red: Color = Color(1.0, 0.356, 0.451, 1.0)
const gold: Color = Color(1.0, 0.819, 0.4, 1.0)
const purple: Color = Color(0.7098, 0.541, 1.0, 1.0)
const orange: Color = Color(1.0, 0.62, 0.259, 1.0)
const amber: Color = Color(1.0, 0.82, 0.4, 1.0)
const no_border: Color = Color(1, 1, 1, 0.08)
const no_shadow: Color = Color(0, 0, 0, 0.55)

const ARROW: int = Control.CursorShape.CURSOR_ARROW
const POINTING_HAND: int = Control.CursorShape.CURSOR_POINTING_HAND

static var font: Font = null
static var font_bold: Font = null

static func _static_init() -> void:
	var f := SystemFont.new()
	f.font_names = PackedStringArray(["Segoe UI", "Arial", "Noto Sans"])
	f.font_weight = 500
	font = f
	var fb := SystemFont.new()
	fb.font_names = PackedStringArray(["Segoe UI Semibold", "Segoe UI", "Arial", "Noto Sans"])
	fb.font_weight = 700
	font_bold = fb

static func create_theme() -> Theme:
	var theme := Theme.new()
	theme.set_default_font(font)
	theme.set_default_font_size(14)
	theme.set_color("font_color", "Label", ink)
	theme.set_color("font_color", "Button", ink)
	theme.set_color("font_color", "RichTextLabel", ink)
	theme.set_font_size("font_size", "Button", 14)
	return theme

static func faction_color(data: CardData) -> Color:
	if data.faction == "Anarch":
		return Color(1.0, 0.302, 0.427, 1.0)
	if data.faction == "Criminal":
		return Color(0.302, 0.612, 1.0, 1.0)
	if data.faction == "Shaper":
		return Color(0.2078, 1.0, 0.627, 1.0)
	if data.faction == "Haas-Bioroid":
		return Color(0.7098, 0.541, 1.0, 1.0)
	if data.faction == "Jinteki":
		return Color(1.0, 0.356, 0.451, 1.0)
	if data.faction == "NBN":
		return Color(1.0, 0.819, 0.4, 1.0)
	if data.faction == "Weyland Consortium":
		return Color(1.0, 0.62, 0.259, 1.0)
	return green if data.side == "Runner" else red

static func type_color(data: CardData) -> Color:
	if data.type == "Agenda":
		return purple
	if data.type == "ICE":
		return Color(0.3725, 0.784, 1.0, 1.0)
	if data.type == "Program":
		return green
	if data.type == "Hardware":
		return Color(0.302, 0.612, 1.0, 1.0)
	if data.type == "Resource":
		return Color(0.3804, 0.91, 0.78, 1.0)
	if data.type == "Event":
		return Color(1.0, 0.819, 0.4, 1.0)
	if data.type == "Operation":
		return Color(1.0, 0.62, 0.259, 1.0)
	if data.type == "Asset":
		return Color(1.0, 0.722, 0.42, 1.0)
	if data.type == "Upgrade":
		return Color(0.8235, 0.658, 1.0, 1.0)
	if data.type == "Identity":
		return gold
	return muted

static func faction_short(faction: String) -> String:
	if faction == "Haas-Bioroid":
		return "HB"
	if faction == "Jinteki":
		return "JN"
	if faction == "NBN":
		return "NBN"
	if faction == "Weyland Consortium":
		return "WY"
	if faction == "Anarch":
		return "AN"
	if faction == "Criminal":
		return "CR"
	if faction == "Shaper":
		return "SH"
	return "??"

static func faction_name(faction: String) -> String:
	if faction == "Haas-Bioroid":
		return "Хаас-Биороид"
	if faction == "Jinteki":
		return "Джинтэки"
	if faction == "NBN":
		return "NBN"
	if faction == "Weyland Consortium":
		return "Weyland"
	if faction == "Anarch":
		return "Анархи"
	if faction == "Criminal":
		return "Криминал"
	if faction == "Shaper":
		return "Шейперы"
	return faction

static func type_label(type: String) -> String:
	if type == "Agenda":
		return "Агенда"
	if type == "ICE":
		return "Лёд"
	if type == "Program":
		return "Программа"
	if type == "Hardware":
		return "Железо"
	if type == "Resource":
		return "Ресурс"
	if type == "Event":
		return "Событие"
	if type == "Operation":
		return "Операция"
	if type == "Asset":
		return "Актив"
	if type == "Upgrade":
		return "Улучшение"
	if type == "Identity":
		return "Личность"
	return type.to_upper()

static func box(bg_color: Color, border: Color = no_border, radius: int = 12, border_width: int = 1, shadow: int = 10, shadow_color: Color = no_shadow) -> StyleBoxFlat:
	var style := StyleBoxFlat.new()
	style.bg_color = bg_color
	style.set_corner_radius_all(radius)
	style.set_border_width_all(border_width)
	style.border_color = border
	if shadow > 0:
		style.shadow_size = shadow
		style.shadow_color = shadow_color
		style.shadow_offset = Vector2(0, 4)
	return style

static func panel(panel_color: Color, border: Color, radius: int, border_width: int, shadow: int) -> PanelContainer:
	var p := PanelContainer.new()
	p.add_theme_stylebox_override("panel", box(panel_color, border, radius, border_width, shadow))
	return p

static func glass(tint: Color, border: Color, radius: int) -> PanelContainer:
	var bg_color := Color(0.035, 0.06, 0.10, 0.88)
	return panel(bg_color, border, radius, 1, 14)

static func flat(bg_color: Color, border: Color, radius: int, border_width: int, shadow: int) -> StyleBoxFlat:
	var style := box(bg_color, border, radius, border_width, shadow)
	style.content_margin_left = 0
	style.content_margin_right = 0
	style.content_margin_top = 0
	style.content_margin_bottom = 0
	return style

static func text(text_value: String, size: int = 14, color: Color = ink, bold: bool = false, align: int = HORIZONTAL_ALIGNMENT_LEFT) -> Label:
	var label := Label.new()
	label.text = text_value
	label.horizontal_alignment = align
	label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	label.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	label.add_theme_font_override("font", font_bold if bold else font)
	label.add_theme_font_size_override("font_size", size)
	label.add_theme_color_override("font_color", color)
	return label

static func wrapped(text_value: String, size: int = 13, color: Color = ink, bold: bool = false) -> Label:
	var label := text(text_value, size, color, bold, HORIZONTAL_ALIGNMENT_FILL)
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND
	return label

static func overline(text_value: String, color: Color = dim, size: int = 10) -> Label:
	return text(text_value.to_upper(), size, color, true, HORIZONTAL_ALIGNMENT_CENTER)

static func rich(bbcode: String, size: int = 13, color: Color = ink, fit_content: bool = false) -> RichTextLabel:
	var r := RichTextLabel.new()
	r.bbcode_enabled = true
	r.fit_content = fit_content
	r.scroll_active = false
	r.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	r.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	r.text = bbcode
	r.add_theme_font_override("normal_font", font)
	r.add_theme_font_override("bold_font", font_bold)
	r.add_theme_font_size_override("normal_font_size", size)
	r.add_theme_font_size_override("bold_font_size", size)
	r.add_theme_color_override("default_color", color)
	return r

static func button(text_value: String, action: Callable, tint: Color = panel_hi, font_size: int = 14, bold: bool = true) -> Button:
	var base_color: Color = tint
	var b := Button.new()
	b.text = text_value
	b.focus_mode = Control.FocusMode.FOCUS_NONE
	b.custom_minimum_size = Vector2(0, 38)
	b.mouse_default_cursor_shape = Control.CursorShape.CURSOR_POINTING_HAND
	b.add_theme_font_override("font", font_bold if bold else font)
	b.add_theme_font_size_override("font_size", font_size)
	b.add_theme_color_override("font_color", ink)
	b.add_theme_color_override("font_hover_color", Color(1, 1, 1, 1))
	b.add_theme_color_override("font_pressed_color", Color(1, 1, 1, 1))
	b.add_theme_color_override("font_disabled_color", Color(1, 1, 1, 0.3))
	b.add_theme_stylebox_override("normal", box(base_color, Color(base_color.r, base_color.g, base_color.b, 0.9), 9, 1, 2))
	b.add_theme_stylebox_override("hover", box(base_color.lightened(0.12), cyan, 9, 1, 8))
	b.add_theme_stylebox_override("pressed", box(base_color.darkened(0.12), cyan, 9, 2, 2))
	b.add_theme_stylebox_override("disabled", box(Color(0.08, 0.11, 0.16, 0.7), Color(1, 1, 1, 0.08), 9, 1, 0))
	if action.is_valid():
		b.pressed.connect(action)
	return b

static func mini_button(text_value: String, action: Callable, tint: Color = panel_hi, enabled: bool = true, tooltip: String = "") -> Button:
	var color: Color = tint
	var b := Button.new()
	b.text = text_value
	b.focus_mode = Control.FocusMode.FOCUS_NONE
	b.custom_minimum_size = Vector2(0, 23)
	b.disabled = not enabled
	b.tooltip_text = tooltip
	b.mouse_default_cursor_shape = Control.CursorShape.CURSOR_POINTING_HAND if enabled else Control.CursorShape.CURSOR_ARROW
	b.add_theme_font_override("font", font_bold)
	b.add_theme_font_size_override("font_size", 9)
	b.add_theme_color_override("font_color", ink)
	b.add_theme_color_override("font_hover_color", Color(1, 1, 1, 1))
	b.add_theme_color_override("font_disabled_color", Color(1, 1, 1, 0.25))
	b.add_theme_stylebox_override("normal", box(Color(color.r, color.g, color.b, 0.2), Color(color.r, color.g, color.b, 0.55), 6, 1, 0))
	b.add_theme_stylebox_override("hover", box(Color(color.r, color.g, color.b, 0.38), color, 6, 1, 4))
	b.add_theme_stylebox_override("pressed", box(Color(color.r, color.g, color.b, 0.48), color, 6, 2, 0))
	b.add_theme_stylebox_override("disabled", box(Color(1, 1, 1, 0.03), Color(1, 1, 1, 0.07), 6, 1, 0))
	if action.is_valid():
		b.pressed.connect(action)
	return b

static func stat_tile(label: String, value: String, color: Color, glyph: String = "") -> PanelContainer:
	var p := panel(Color(0.035, 0.06, 0.10, 0.9), Color(color.r, color.g, color.b, 0.2), 8, 1, 0)
	var box_container := VBoxContainer.new()
	box_container.add_theme_constant_override("separation", 0)
	p.add_child(padded(box_container, 8, 4, 8, 4))
	var top := HBoxContainer.new()
	top.add_theme_constant_override("separation", 4)
	box_container.add_child(top)
	if not glyph.is_empty():
		top.add_child(icon_badge(glyph, color, 32, 15))
	top.add_child(text(label.to_upper(), 8, dim, true))
	box_container.add_child(text(value, 17, color, true))
	return p

static func ghost(text_value: String, action: Callable, font_size: int = 13) -> Button:
	var b := Button.new()
	b.text = text_value
	b.focus_mode = Control.FocusMode.FOCUS_NONE
	b.custom_minimum_size = Vector2(0, 34)
	b.mouse_default_cursor_shape = Control.CursorShape.CURSOR_POINTING_HAND
	b.add_theme_font_override("font", font_bold)
	b.add_theme_font_size_override("font_size", font_size)
	b.add_theme_color_override("font_color", muted)
	b.add_theme_color_override("font_hover_color", cyan)
	b.add_theme_color_override("font_pressed_color", Color(1, 1, 1, 1))
	b.add_theme_stylebox_override("normal", box(Color(0, 0, 0, 0), Color(1, 1, 1, 0.08), 8, 1, 0))
	b.add_theme_stylebox_override("hover", box(Color(cyan.r, cyan.g, cyan.b, 0.08), Color(cyan.r, cyan.g, cyan.b, 0.5), 8, 1, 4))
	b.add_theme_stylebox_override("pressed", box(Color(cyan.r, cyan.g, cyan.b, 0.16), cyan, 8, 1, 0))
	if action.is_valid():
		b.pressed.connect(action)
	return b

static func action_button(glyph: String, title: String, hint: String, accent: Color, action: Callable, enabled: bool = true, disabled_reason: String = "") -> Control:
	var p := PanelContainer.new()
	p.add_theme_stylebox_override("panel", box(Color(0.045, 0.075, 0.12, 0.95), Color(accent.r, accent.g, accent.b, 0.42 if enabled else 0.12), 10, 1, 6 if enabled else 0))
	p.custom_minimum_size = Vector2(132, 52)
	p.mouse_filter = Control.MouseFilter.MOUSE_FILTER_STOP
	p.mouse_default_cursor_shape = Control.CursorShape.CURSOR_POINTING_HAND if enabled else Control.CursorShape.CURSOR_ARROW
	if not enabled:
		p.modulate = Color(1, 1, 1, 0.45)
	if not disabled_reason.is_empty():
		p.tooltip_text = disabled_reason
	var margin := MarginContainer.new()
	margin.add_theme_constant_override("margin_left", 10)
	margin.add_theme_constant_override("margin_right", 12)
	margin.add_theme_constant_override("margin_top", 6)
	margin.add_theme_constant_override("margin_bottom", 6)
	p.add_child(margin)
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 9)
	margin.add_child(row)
	row.add_child(icon_badge(glyph, accent, 32, 15))
	var col := VBoxContainer.new()
	col.add_theme_constant_override("separation", 0)
	col.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND
	row.add_child(col)
	col.add_child(text(title, 13, ink if enabled else muted, true))
	if not hint.is_empty():
		col.add_child(text(hint, 10, Color(accent.r, accent.g, accent.b, accent.a * 0.7)))
	return p

static func chip(text_value: String, color: Color, font_size: int = 11, filled: bool = false) -> PanelContainer:
	var result := PanelContainer.new()
	result.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	var style := box(Color(color.r, color.g, color.b, 0.2) if filled else Color(0.035, 0.06, 0.10, 0.92), Color(color.r, color.g, color.b, 0.65 if filled else 0.35), 6, 1, 0)
	style.content_margin_left = 7
	style.content_margin_right = 7
	style.content_margin_top = 2
	style.content_margin_bottom = 2
	result.add_theme_stylebox_override("panel", style)
	result.add_child(text(text_value, font_size, color.lightened(0.2) if filled else color, true))
	return result

static func badge(text_value: String, color: Color, font_size: int = 10) -> PanelContainer:
	return chip(text_value, color, font_size, true)

static func icon_badge(glyph: String, color: Color, size: int = 36, font_size: int = 18) -> PanelContainer:
	var b := PanelContainer.new()
	b.custom_minimum_size = Vector2(size, size)
	b.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	var style := box(Color(color.r, color.g, color.b, 0.13), Color(color.r, color.g, color.b, 0.55), size / 2, 1, 0)
	style.content_margin_left = 0
	style.content_margin_right = 0
	style.content_margin_top = 0
	style.content_margin_bottom = 0
	b.add_theme_stylebox_override("panel", style)
	var center := CenterContainer.new()
	center.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	b.add_child(center)
	center.add_child(text(glyph, font_size, color, true, HORIZONTAL_ALIGNMENT_CENTER))
	return b

static func pips(value: int, max_value: int, color: Color, size: int = 9, gap: int = 4) -> HBoxContainer:
	var row := HBoxContainer.new()
	row.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	row.add_theme_constant_override("separation", gap)
	for i in range(max_value):
		var dot := PanelContainer.new()
		dot.custom_minimum_size = Vector2(size, size)
		dot.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
		var style := StyleBoxFlat.new()
		style.bg_color = color if i < value else Color(1, 1, 1, 0.06)
		style.border_color = color.lightened(0.2) if i < value else Color(1, 1, 1, 0.12)
		style.set_corner_radius_all(size / 2)
		style.set_border_width_all(1)
		dot.add_theme_stylebox_override("panel", style)
		row.add_child(dot)
	return row

static func h_divider(color: Color = line) -> ColorRect:
	var rect := ColorRect.new()
	rect.color = color
	rect.custom_minimum_size = Vector2(0, 1)
	rect.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	return rect

static func v_divider(color: Color = line, height: int = 0) -> ColorRect:
	var rect := ColorRect.new()
	rect.color = color
	rect.custom_minimum_size = Vector2(1, height)
	rect.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	return rect

static func spacer(height: float = 8) -> Control:
	var control := Control.new()
	control.custom_minimum_size = Vector2(0, height)
	control.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	return control

static func h_spacer(width: float = 8) -> Control:
	var control := Control.new()
	control.custom_minimum_size = Vector2(width, 0)
	control.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND
	control.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	return control

static func padded(child: Control, left: int, top: int, right: int, bottom: int) -> MarginContainer:
	var margin := MarginContainer.new()
	margin.add_theme_constant_override("margin_left", left)
	margin.add_theme_constant_override("margin_right", right)
	margin.add_theme_constant_override("margin_top", top)
	margin.add_theme_constant_override("margin_bottom", bottom)
	margin.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	margin.add_child(child)
	return margin

static func bar(value: float, max_value: float, color: Color, height: int = 9) -> ProgressBar:
	var result := ProgressBar.new()
	result.min_value = 0
	result.max_value = max_value
	result.value = value
	result.show_percentage = false
	result.custom_minimum_size = Vector2(0, height)
	result.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	result.add_theme_stylebox_override("background", flat(Color(1, 1, 1, 0.07), Color(0, 0, 0, 0), height / 2, 0, 0))
	result.add_theme_stylebox_override("fill", flat(color, Color(0, 0, 0, 0), height / 2, 0, 0))
	return result

static func make_passive(root: Control, include_root: bool = false) -> void:
	if include_root:
		root.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	for child in root.get_children():
		if child is Control:
			var control := child as Control
			control.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
			make_passive(control, false)

static func tokens(text_value: String) -> String:
	return text_value.replace("[Recurring Credits]", "↻3").replace("[Credits]", "¤").replace("[Click]", "●").replace("[Memory Unit]", "MU").replace("[Link]", "🔗").replace("[Trash]", "🗑").replace("[Subroutine]", "▶")

static func plain(text_value: String) -> String:
	return tokens(text_value).replace("[b]", "").replace("[/b]", "").replace("[i]", "").replace("[/i]", "").replace("[u]", "").replace("[/u]", "")

static func esc(text_value: String) -> String:
	return text_value.replace("[", "[lb]")
