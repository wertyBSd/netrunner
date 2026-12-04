class_name CardWidget
extends RefCounted

const BASE_WIDTH: float = 140.0
const BASE_HEIGHT: float = 176.0

static func build(card: CardInstance, face_down: bool, selected: bool, width: float = BASE_WIDTH, height: float = BASE_HEIGHT, detailed: bool = false) -> Control:
	var data := card.data
	var type_color := UiTheme.type_color(data)
	var faction_color := UiTheme.faction_color(data)
	var border_color := UiTheme.gold if selected else Color(UiTheme.red.r if face_down else type_color.r, UiTheme.red.g if face_down else type_color.g, UiTheme.red.b if face_down else type_color.b, 0.62)

	var wrapper := PanelContainer.new()
	wrapper.custom_minimum_size = Vector2(width, height)
	wrapper.size = Vector2(width, height)
	wrapper.clip_contents = false
	wrapper.mouse_filter = Control.MouseFilter.MOUSE_FILTER_STOP
	wrapper.mouse_default_cursor_shape = Control.CursorShape.CURSOR_POINTING_HAND
	wrapper.add_theme_stylebox_override("panel", UiTheme.box(Color(0, 0, 0, 0), border_color, 12 if selected else 10, 2 if selected else 1, 22 if selected else 12, Color(border_color.r, border_color.g, border_color.b, 0.45 if selected else 0.25)))
	if face_down:
		var tip := "Закрытая карта"
		if card.advancements > 0:
			tip += "\nМаркеры: " + str(card.advancements)
		wrapper.tooltip_text = tip
	else:
		wrapper.tooltip_text = data.display_name + "\n" + UiTheme.type_label(data.type) + " · " + UiTheme.faction_name(data.faction) + "\n\n" + UiTheme.plain(data.text_ru)

	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(width, height)
	panel.size = Vector2(width, height)
	panel.clip_contents = true
	panel.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	var inner := UiTheme.box(Color(0.020, 0.035, 0.060, 0.99), UiTheme.no_border, 9, 0, 0)
	inner.content_margin_left = 2
	inner.content_margin_right = 2
	inner.content_margin_top = 2
	inner.content_margin_bottom = 2
	panel.add_theme_stylebox_override("panel", inner)
	wrapper.add_child(panel)

	var scale := width / BASE_WIDTH
	var content := VBoxContainer.new()
	content.add_theme_constant_override("separation", 0)
	content.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	var margin: int = max(3, int(4 * scale))
	panel.add_child(UiTheme.padded(content, margin, margin, margin, margin))

	if face_down:
		_build_face_down(content, card, height, scale, faction_color)
		UiTheme.make_passive(panel)
		wrapper.mouse_filter = Control.MouseFilter.MOUSE_FILTER_STOP
		return wrapper

	var header := HBoxContainer.new()
	header.add_theme_constant_override("separation", 4)
	header.custom_minimum_size = Vector2(0, 22 * scale)
	content.add_child(header)

	var gem_color := UiTheme.purple if data.is_agenda else type_color
	var gem := UiTheme.panel(Color(gem_color.r, gem_color.g, gem_color.b, 0.18), Color(gem_color.r, gem_color.g, gem_color.b, 0.8), max(9, int(11 * scale)), 1, 0)
	gem.custom_minimum_size = Vector2(22 * scale, 22 * scale)
	var gem_style := StyleBoxFlat.new()
	gem_style.bg_color = Color(gem_color.r, gem_color.g, gem_color.b, 0.16)
	gem_style.border_color = Color(gem_color.r, gem_color.g, gem_color.b, 0.75)
	gem_style.set_corner_radius_all(max(9, int(11 * scale)))
	gem_style.set_border_width_all(1)
	gem.add_theme_stylebox_override("panel", gem_style)
	var gem_center := CenterContainer.new()
	gem_center.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	gem.add_child(gem_center)
	var cost := data.advancement_cost if data.is_agenda else data.cost
	gem_center.add_child(UiTheme.text(str(cost), max(9, int(10 * scale)), gem_color.lightened(0.25), true, HORIZONTAL_ALIGNMENT_CENTER))
	gem.tooltip_text = "Порог агенды" if data.is_agenda else "Стоимость"
	header.add_child(gem)

	var header_spacer := Control.new()
	header_spacer.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	header_spacer.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	header.add_child(header_spacer)
	header.add_child(UiTheme.chip(UiTheme.faction_short(data.faction), faction_color, max(7, int(8 * scale))))

	var title_holder := Control.new()
	title_holder.custom_minimum_size = Vector2(0, 25 * scale)
	title_holder.clip_contents = true
	title_holder.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	content.add_child(title_holder)
	var title := UiTheme.text(data.display_name, max(8, int(10.5 * scale)), UiTheme.ink, true, HORIZONTAL_ALIGNMENT_CENTER)
	title.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	title.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	title.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	title_holder.add_child(title)

	var art := CardArt.new()
	art.custom_minimum_size = Vector2(0, (78 if detailed else 48) * scale)
	art.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	art.configure(data, false)
	content.add_child(art)

	var type_row := HBoxContainer.new()
	type_row.add_theme_constant_override("separation", 4)
	type_row.custom_minimum_size = Vector2(0, 13 * scale)
	content.add_child(type_row)
	var stripe := ColorRect.new()
	stripe.color = type_color
	stripe.custom_minimum_size = Vector2(3, 0)
	stripe.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	type_row.add_child(stripe)
	var type_text := UiTheme.type_label(data.type)
	if data.type == "ICE" and not data.subtype.strip_edges().is_empty():
		type_text = UiTheme.type_label(data.type) + " · " + data.subtype.to_upper()
	type_row.add_child(UiTheme.text(type_text, max(6, int(7.2 * scale)), type_color, true))

	var rules_holder := Control.new()
	rules_holder.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	rules_holder.clip_contents = true
	rules_holder.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	content.add_child(rules_holder)
	var rules := RichTextLabel.new()
	rules.bbcode_enabled = false
	rules.text = UiTheme.plain(data.text_ru) if not data.text_ru.strip_edges().is_empty() else "-"
	rules.fit_content = false
	rules.scroll_active = false
	rules.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	rules.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	rules.clip_contents = true
	rules.add_theme_font_override("normal_font", UiTheme.font)
	rules.add_theme_font_size_override("normal_font_size", max(6, int(6.8 * scale)))
	rules.add_theme_color_override("default_color", Color(UiTheme.ink.r, UiTheme.ink.g, UiTheme.ink.b, 0.88))
	rules.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	rules_holder.add_child(rules)

	var bottom := HBoxContainer.new()
	bottom.add_theme_constant_override("separation", 4)
	bottom.custom_minimum_size = Vector2(0, 15 * scale)
	content.add_child(bottom)

	var subtype := UiTheme.text(data.subtype.to_upper() if not data.subtype.strip_edges().is_empty() else " ", max(6, int(6.4 * scale)), UiTheme.dim)
	subtype.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	subtype.clip_contents = true
	bottom.add_child(subtype)

	for stat in _stats(data):
		if not stat[0].is_empty():
			bottom.add_child(UiTheme.text(stat[0], max(6, int(7 * scale)), stat[1], true))

	UiTheme.make_passive(panel)
	wrapper.mouse_filter = Control.MouseFilter.MOUSE_FILTER_STOP
	return wrapper

static func _build_face_down(content: VBoxContainer, card: CardInstance, height: float, scale: float, faction_color: Color) -> void:
	var art := CardArt.new()
	art.configure_back(faction_color)
	art.custom_minimum_size = Vector2(0, height - 40 * scale)
	art.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	art.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	content.add_child(art)

	var bottom := HBoxContainer.new()
	bottom.add_theme_constant_override("separation", 4)
	bottom.custom_minimum_size = Vector2(0, 18 * scale)
	content.add_child(bottom)

	var label := UiTheme.text("Закрыто", max(6, int(7 * scale)), Color(faction_color.r, faction_color.g, faction_color.b, 0.9), true)
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	label.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	bottom.add_child(label)

	if card.advancements > 0:
		bottom.add_child(UiTheme.chip("▶ " + str(card.advancements), UiTheme.purple, max(7, int(7.5 * scale)), true))
	else:
		bottom.add_child(UiTheme.chip("?", Color(faction_color.r, faction_color.g, faction_color.b, 0.8), max(7, int(7.5 * scale))))

static func _stats(data: CardData) -> Array:
	var result: Array = []
	match data.type:
		"ICE":
			result.append(["Сила " + str(data.strength), UiTheme.cyan])
		"Program":
			result.append(["MU " + str(data.memory_units), UiTheme.green])
		"Agenda":
			result.append([str(data.agenda_points) + " AP", UiTheme.purple])
		"Asset", "Upgrade":
			if data.trash >= 0:
				result.append(["🗑 " + str(data.trash), UiTheme.orange])
		"Identity":
			if data.base_link > 0:
				result.append(["LINK " + str(data.base_link), UiTheme.cyan])
	return result
