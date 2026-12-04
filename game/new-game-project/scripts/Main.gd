class_name Main
extends Control

enum ModalKind { None, Rules, Log, GameOver, TutorialDone }

const MODE_FREE := 0
const MODE_TUTORIAL := 1
const MODE_STORY := 2
const RUNNER := 0
const CORP := 1

var _game := GameEngine.new()
var _tutorial: Tutorial = null
var _human_side: int = RUNNER
var _mode: int = -1
var _selected_uid: String = ""
var _choosing_server_for_install: bool = false
var _ai_busy: bool = false
var _root: Control = null
var _overlay: Control = null
var _modal_host: Control = null
var _toast_host: Control = null
var _background: NeonBackground = null
var _game_over_shown: bool = false
var _tutorial_complete_shown: bool = false
var _clock: float = 0.0
var _session: int = 0
var _modal_kind: int = ModalKind.None
var _toast_tween: Tween = null
var _progress := Progress.new()

func _ready() -> void:
	if FileAccess.file_exists("res://selftest.flag"):
		SelfTest.new().run()
		get_tree().quit()
		return

	_progress.load()
	theme = UiTheme.create_theme()

	_background = NeonBackground.new()
	_background.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	add_child(_background)

	_root = Control.new()
	_root.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	_root.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	add_child(_root)

	_overlay = Control.new()
	_overlay.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	_overlay.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	add_child(_overlay)

	_modal_host = Control.new()
	_modal_host.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	_modal_host.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	_overlay.add_child(_modal_host)

	_toast_host = Control.new()
	_toast_host.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	_toast_host.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	_overlay.add_child(_toast_host)

	_show_menu()

	# screenshot / smoke-test harness flags
	if FileAccess.file_exists("res://shot.flag"):
		_start_free(RUNNER)
	elif FileAccess.file_exists("res://shot-corp.flag"):
		_start_free(CORP)
	elif FileAccess.file_exists("res://shot-tut.flag"):
		_start_tutorial()
	elif FileAccess.file_exists("res://shot-run.flag"):
		_start_free(RUNNER)
		_action(func() -> String: return _game.start_run(RUNNER, "HQ"))
	elif FileAccess.file_exists("res://shot-select.flag"):
		_start_free(RUNNER)
		if _human_hand().size() > 0:
			_selected_uid = _human_hand()[0].uid
			_refresh()

func _process(delta: float) -> void:
	_clock += delta

func _unhandled_input(event: InputEvent) -> void:
	if not (event is InputEventKey):
		return
	var key: InputEventKey = event
	if not key.pressed or key.echo:
		return

	if key.keycode == KEY_ESCAPE:
		_handle_escape()
		get_viewport().set_input_as_handled()
		return

	if key.keycode == KEY_H or key.keycode == KEY_F1:
		if _mode >= 0:
			_show_rules_modal()
		get_viewport().set_input_as_handled()
		return

	if _mode < 0 or _modal_kind != ModalKind.None or _ai_busy:
		return

	if key.keycode == KEY_1 and _my_turn():
		_action(func() -> String: return _game.gain_credit(_human_side))
		get_viewport().set_input_as_handled()
	elif key.keycode == KEY_2 and _my_turn():
		_action(func() -> String: return _game.draw(_human_side))
		get_viewport().set_input_as_handled()
	elif key.keycode == KEY_E and _my_turn():
		_end_turn()
		get_viewport().set_input_as_handled()

func _handle_escape() -> void:
	if _modal_kind == ModalKind.Rules or _modal_kind == ModalKind.Log or _modal_kind == ModalKind.TutorialDone:
		_close_modal()
		return
	if _modal_kind == ModalKind.GameOver:
		return
	if _choosing_server_for_install:
		_choosing_server_for_install = false
		_refresh()
		return
	if _selected_uid != "":
		_selected_uid = ""
		_refresh()

func _clear_ui() -> void:
	for child in _root.get_children():
		_root.remove_child(child)
		child.queue_free()

func _clear_modal() -> void:
	_modal_kind = ModalKind.None
	for child in _modal_host.get_children():
		_modal_host.remove_child(child)
		child.queue_free()

func _clear_toasts() -> void:
	if _toast_tween != null:
		_toast_tween.kill()
		_toast_tween = null
	for child in _toast_host.get_children():
		_toast_host.remove_child(child)
		child.queue_free()

# ---------------------------------------------------------------- navigation

func _show_menu() -> void:
	_session += 1
	_mode = -1
	_tutorial = null
	_selected_uid = ""
	_choosing_server_for_install = false
	_ai_busy = false
	_game_over_shown = false
	_tutorial_complete_shown = false
	_close_modal()
	_clear_toasts()
	_clear_ui()
	if _background != null:
		_background.subtle = false
	_build_menu()

func _show_story() -> void:
	_session += 1
	_mode = -1
	_tutorial = null
	_selected_uid = ""
	_choosing_server_for_install = false
	_ai_busy = false
	_close_modal()
	_clear_ui()
	if _background != null:
		_background.subtle = false
	_build_story_screen()

func _start_tutorial() -> void:
	_session += 1
	_mode = MODE_TUTORIAL
	_tutorial = Tutorial.new()
	_tutorial.start(_game)
	_human_side = _tutorial.get_current().human_side
	_selected_uid = ""
	_choosing_server_for_install = false
	_ai_busy = false
	_game_over_shown = false
	_tutorial_complete_shown = false
	_close_modal()
	_clear_toasts()
	_clear_ui()
	if _background != null:
		_background.subtle = true
	_refresh()

func _start_free(side: int) -> void:
	_session += 1
	_mode = MODE_FREE
	_tutorial = null
	_human_side = side
	_selected_uid = ""
	_choosing_server_for_install = false
	_ai_busy = false
	_game_over_shown = false
	_tutorial_complete_shown = false
	_close_modal()
	_clear_toasts()

	var db := CardDb.get_instance()
	var decks := CoreDecks.new()
	var runner_deck := decks.runner_deck(db)
	var corp_deck := decks.corp_deck(db)
	_game.start(MODE_FREE, runner_deck, corp_deck, "01033", "01093")
	if _background != null:
		_background.subtle = true
	_refresh()
	if _game.s.current != _human_side:
		_run_ai()

func _restart() -> void:
	if _mode == MODE_TUTORIAL or _tutorial != null:
		_start_tutorial()
	else:
		_start_free(_human_side)

func _refresh() -> void:
	if _mode < 0:
		return
	var sel := _find_card(_selected_uid)
	_selected_uid = sel.uid if sel != null else ""
	_clear_ui()
	_build_game()
	_maybe_show_end_modals()

# ---------------------------------------------------------------- actions

func _my_turn() -> bool:
	return _mode >= 0 and not _ai_busy and _game.s.winner < 0 and _game.s.current == _human_side and _game.s.run == null

func _human_hand() -> Array:
	return _game.runner.hand if _human_side == RUNNER else _game.corp.hand

func _selected_card() -> CardInstance:
	return _find_card(_selected_uid)

func _find_card(uid: String) -> CardInstance:
	if uid.is_empty():
		return null
	var cards: Array = []
	cards.append_array(_game.runner.installed)
	cards.append_array(_game.runner.scored)
	cards.append_array(_game.runner.discard)
	cards.append_array(_game.corp.scored)
	cards.append_array(_game.corp.discard)
	for server in _game.corp.servers:
		cards.append_array(server.ice)
		cards.append_array(server.root)
	cards.append_array(_human_hand())
	if _game.runner.identity != null:
		cards.append(_game.runner.identity)
	if _game.corp.identity != null:
		cards.append(_game.corp.identity)
	for c in cards:
		if c.uid == uid:
			return c
	return null

func _is_visible_to_human(card: CardInstance) -> bool:
	if card == null:
		return false
	if card.data.is_identity:
		return true
	if card.data.side == "Runner":
		return true
	if _human_side == CORP:
		return true
	if card.rezzed:
		return true
	if _game.corp.scored.has(card):
		return true
	if _game.corp.discard.has(card):
		return true
	return false

func _card_location(card: CardInstance) -> String:
	if card == _game.runner.identity:
		return "Личность хакера"
	if card == _game.corp.identity:
		return "Личность корпорации"
	if _human_hand().has(card):
		return "В руке"
	if _game.runner.installed.has(card):
		return "В риге"
	for server in _game.corp.servers:
		if server.ice.has(card) or server.root.has(card):
			return "Сервер: " + _server_display_name(server)
	if _game.runner.scored.has(card) or _game.corp.scored.has(card):
		return "Засчитанные агенды"
	if _game.runner.discard.has(card) or _game.corp.discard.has(card):
		return "В архиве"
	return "В колоде"

func _select_card(uid: String) -> void:
	_choosing_server_for_install = false
	_selected_uid = "" if _selected_uid == uid else uid
	_refresh()

func _action(action: Callable) -> void:
	var before := _capture_snapshot()
	var error: String = action.call()
	if error != null and error.strip_edges() != "":
		_game.add_log("! " + error)
		_show_toast(error, UiTheme.red)
		_refresh()
		return
	_after_action()
	_animate_change(before)

func _capture_snapshot() -> Dictionary:
	var corp_root := 0
	var corp_ice := 0
	for srv in _game.corp.servers:
		corp_root += srv.root.size()
		corp_ice += srv.ice.size()
	return {
		"runner_hand": _game.runner.hand.size(),
		"runner_installed": _game.runner.installed.size(),
		"runner_score": _game.runner.score,
		"corp_hand": _game.corp.hand.size(),
		"corp_root": corp_root,
		"corp_ice": corp_ice,
		"corp_score": _game.corp.score,
		"turn": _game.s.turn,
		"run_server": _game.s.run.server.server_name if _game.s.run != null else null,
		"run_stage": _game.s.run.stage if _game.s.run != null else GameEngine.RunStage.None,
	}

func _animate_change(before: Dictionary) -> void:
	if _background == null:
		return
	var now := _capture_snapshot()
	if now["runner_score"] > before["runner_score"]:
		_background.burst(Vector2(size.x * 0.5, size.y), UiTheme.green)
	if now["corp_score"] > before["corp_score"]:
		_background.burst(Vector2(size.x * 0.5, 0), UiTheme.purple)
	if now["runner_installed"] > before["runner_installed"]:
		_background.burst(Vector2(size.x * 0.5, size.y * 0.72), UiTheme.green)
	if now["corp_root"] + now["corp_ice"] > before["corp_root"] + before["corp_ice"]:
		_background.burst(Vector2(size.x * 0.5, size.y * 0.28), UiTheme.orange)
	if now["run_server"] != before["run_server"] and now["run_server"] != null:
		_background.burst(Vector2(size.x * 0.5, size.y * 0.45), UiTheme.magenta)
	if now["turn"] != before["turn"]:
		_background.burst(Vector2(0, size.y * 0.5), UiTheme.cyan)
	if now["runner_hand"] < before["runner_hand"] and now["runner_score"] == before["runner_score"] and now["corp_root"] + now["corp_ice"] == before["corp_root"] + before["corp_ice"]:
		_background.burst(Vector2(size.x * 0.5, size.y * 0.85), UiTheme.gold)

func _after_action() -> void:
	if _tutorial != null:
		if _tutorial.on_action():
			if _tutorial.is_completed():
				_progress.complete_tutorial()
			else:
				_human_side = _tutorial.get_current().human_side
				_selected_uid = ""
				_choosing_server_for_install = false
	_refresh()
	if _tutorial == null and _game.s.winner < 0 and _game.s.current != _human_side:
		_run_ai()

func _end_turn() -> void:
	if not _my_turn():
		return
	_action(func() -> String: return _game.end_turn(_human_side))

func _install_selected() -> void:
	var card := _selected_card()
	if card == null:
		return
	if _human_side == RUNNER:
		_action(func() -> String: return _game.install(RUNNER, card.uid))
		return
	_choosing_server_for_install = true
	_refresh()

func _play_selected() -> void:
	var card := _selected_card()
	if card == null:
		return
	_action(func() -> String: return _game.play(_human_side, card.uid))

func _use_ability_selected() -> void:
	var card := _selected_card()
	if card == null:
		return
	_action(func() -> String: return _game.use_click_ability(_human_side, card.uid))

func _advance_selected() -> void:
	var card := _selected_card()
	if card == null:
		return
	_action(func() -> String: return _game.advance(CORP, card.uid))

func _rez_selected() -> void:
	var card := _selected_card()
	if card == null:
		return
	_action(func() -> String: return _game.rez(CORP, card.uid))

func _is_valid_install_target(server: Server, card: CardInstance) -> bool:
	return card.data.is_ice or server.is_remote

func _try_install_to_server(server_name: String) -> void:
	if not _choosing_server_for_install:
		return
	var card := _selected_card()
	if card == null:
		return
	var server: Server = null
	for srv in _game.corp.servers:
		if srv.server_name == server_name:
			server = srv
	if server == null or not _is_valid_install_target(server, card):
		_show_toast("Нельзя поставить эту карту сюда.", UiTheme.red)
		return
	_choosing_server_for_install = false
	_action(func() -> String: return _game.install(CORP, card.uid, server_name))

func _try_install_new_remote() -> void:
	if not _choosing_server_for_install:
		return
	var card := _selected_card()
	if card == null:
		return
	if card.data.is_ice:
		_show_toast("Лёд ставится на существующий сервер.", UiTheme.red)
		return
	_choosing_server_for_install = false
	_action(func() -> String: return _game.install(CORP, card.uid, "New"))

func _cancel_install() -> void:
	_choosing_server_for_install = false
	_refresh()

# ---------------------------------------------------------------- run actions

func _start_run(server_name: String) -> void:
	if not _my_turn() or _human_side != RUNNER:
		return
	_action(func() -> String: return _game.start_run(RUNNER, server_name))

func _continue_approach() -> void:
	var run = _game.s.run
	if run == null:
		return
	AiController.maybe_rez(_game)
	if _game.s.run != null and _game.s.run.stage == GameEngine.RunStage.Approach:
		_game.approach(RUNNER, false)
	_after_action()

func _jack_out() -> void:
	_action(func() -> String: return _game.jack_out(RUNNER))

func _use_breaker_ability(ability: BreakerAbility) -> void:
	_action(func() -> String: return _game.use_breaker(RUNNER, ability))

func _continue_run() -> void:
	_action(func() -> String: return _game.continue_run(RUNNER))

func _rez_ice(rez: bool) -> void:
	_action(func() -> String: return _game.approach(RUNNER, rez))

# ---------------------------------------------------------------- AI

func _run_ai() -> void:
	if _ai_busy or _tutorial != null or _mode < 0:
		return
	var session := _session
	_ai_busy = true
	_refresh()
	var guard := 0
	while guard < 60:
		guard += 1
		if session != _session or _mode < 0 or _game.s.winner >= 0 or _game.s.current == _human_side:
			break
		if _game.s.run != null:
			if _human_side == CORP:
				if _game.s.run.stage == GameEngine.RunStage.Approach:
					break
				AiController.resolve_run(_game)
			else:
				AiController.maybe_rez(_game)
				if _game.s.run != null and _game.s.run.stage == GameEngine.RunStage.Approach:
					_game.approach(RUNNER, false)
		else:
			AiController.take_turn(_game, _game.s.current)
		_refresh()
		var tree := get_tree()
		if tree != null:
			await tree.create_timer(0.16).timeout
		if session != _session:
			break
	if session == _session:
		_ai_busy = false
		_refresh()

# ---------------------------------------------------------------- toasts / modals

func _show_toast(message: String, color: Color) -> void:
	_clear_toasts()
	var holder := Control.new()
	holder.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	holder.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_TOP_WIDE)
	holder.offset_top = 62
	holder.offset_bottom = 118
	_toast_host.add_child(holder)

	var center := CenterContainer.new()
	center.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	center.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	holder.add_child(center)

	var panel := UiTheme.panel(Color(0.02, 0.035, 0.06, 0.98), Color(color.r, color.g, color.b, 0.75), 10, 1, 18)
	panel.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	center.add_child(panel)

	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 8)
	panel.add_child(UiTheme.padded(row, 12, 6, 14, 6))
	row.add_child(UiTheme.icon_badge("!", color, 24, 13))
	row.add_child(UiTheme.text(message, 11, UiTheme.ink, true))

	panel.modulate = Color(1, 1, 1, 0)
	var tween := panel.create_tween()
	tween.tween_property(panel, "modulate", Color(1, 1, 1, 1), 0.12).set_trans(Tween.TransitionType.TRANS_CUBIC).set_ease(Tween.EaseType.EASE_OUT)
	tween.tween_interval(2.2)
	tween.tween_property(panel, "modulate", Color(1, 1, 1, 0), 0.28).set_trans(Tween.TransitionType.TRANS_CUBIC).set_ease(Tween.EaseType.EASE_IN)
	tween.tween_callback(func() -> void:
		if is_instance_valid(panel):
			panel.queue_free())
	_toast_tween = tween

func _close_modal() -> void:
	_clear_modal()

func _show_modal(title: String, color: Color, content: Control, width: float, height: float, kind: int, dismissible: bool, scrollable: bool = true, show_close: bool = true) -> void:
	_clear_modal()
	_modal_kind = kind

	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.74)
	dim.mouse_filter = Control.MouseFilter.MOUSE_FILTER_STOP
	dim.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	_modal_host.add_child(dim)

	var center := CenterContainer.new()
	center.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	center.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	_modal_host.add_child(center)

	var panel := UiTheme.panel(Color(0.022, 0.038, 0.065, 0.99), Color(color.r, color.g, color.b, 0.55), 16, 1, 30)
	panel.custom_minimum_size = Vector2(width, height)
	panel.mouse_filter = Control.MouseFilter.MOUSE_FILTER_STOP
	panel.modulate = Color(1, 1, 1, 0)
	center.add_child(panel)

	var body := VBoxContainer.new()
	body.add_theme_constant_override("separation", 8)
	panel.add_child(UiTheme.padded(body, 18, 12, 18, 14))

	var header := HBoxContainer.new()
	header.add_theme_constant_override("separation", 8)
	body.add_child(header)
	header.add_child(UiTheme.text(title, 16, color, true))
	header.add_child(UiTheme.h_spacer())
	if show_close:
		header.add_child(UiTheme.mini_button("✕", _close_modal, UiTheme.dim))
	body.add_child(UiTheme.h_divider(Color(color.r, color.g, color.b, 0.30)))

	if scrollable:
		var scroll := ScrollContainer.new()
		scroll.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
		scroll.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
		scroll.horizontal_scroll_mode = ScrollContainer.ScrollMode.SCROLL_MODE_DISABLED
		scroll.vertical_scroll_mode = ScrollContainer.ScrollMode.SCROLL_MODE_AUTO
		scroll.add_theme_stylebox_override("panel", UiTheme.flat(Color(0, 0, 0, 0), Color(0, 0, 0, 0), 0, 0, 0))
		content.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
		content.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
		scroll.add_child(content)
		body.add_child(scroll)
	else:
		content.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
		content.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
		body.add_child(content)

	if dismissible:
		dim.gui_input.connect(func(ev: InputEvent) -> void:
			if ev is InputEventMouseButton and ev.button_index == MOUSE_BUTTON_LEFT and ev.pressed:
				_close_modal())

	var tween := panel.create_tween()
	tween.tween_property(panel, "modulate", Color(1, 1, 1, 1), 0.15).set_trans(Tween.TransitionType.TRANS_CUBIC).set_ease(Tween.EaseType.EASE_OUT)

func _show_rules_modal() -> void:
	_show_modal("Правила Netrunner", UiTheme.cyan, _build_rules_content(), 840, 680, ModalKind.Rules, true)

func _show_log_modal() -> void:
	_show_modal("Журнал игры", UiTheme.cyan, _build_log_content(), 800, 620, ModalKind.Log, true, false)

func _maybe_show_end_modals() -> void:
	if _game.s.winner >= 0:
		if _game_over_shown:
			return
		_game_over_shown = true
		_show_game_over_modal()
		return
	if _tutorial != null and _tutorial.is_completed() and not _tutorial_complete_shown:
		_tutorial_complete_shown = true
		_show_tutorial_complete_modal()

func _show_game_over_modal() -> void:
	var won := _game.s.winner == _human_side
	var color := UiTheme.green if won else UiTheme.red
	var content := VBoxContainer.new()
	content.add_theme_constant_override("separation", 10)

	var icon_center := CenterContainer.new()
	var logo := LogoMark.new()
	logo.custom_minimum_size = Vector2(86, 86)
	logo.accent = color
	logo.accent2 = UiTheme.cyan if won else UiTheme.magenta
	icon_center.add_child(logo)
	content.add_child(icon_center)
	content.add_child(UiTheme.text("Победа!" if won else "Поражение", 30, color, true, HORIZONTAL_ALIGNMENT_CENTER))
	content.add_child(UiTheme.wrapped(_game.s.win_reason, 12, UiTheme.muted))
	content.add_child(UiTheme.h_divider(Color(color.r, color.g, color.b, 0.25)))

	var stats := HBoxContainer.new()
	stats.add_theme_constant_override("separation", 8)
	content.add_child(stats)
	stats.add_child(UiTheme.stat_tile("Хакер", str(_game.runner.score) + "/7", UiTheme.green, "▶"))
	stats.add_child(UiTheme.stat_tile("Корпорация", str(_game.corp.score) + "/6", UiTheme.orange, "▶"))
	stats.add_child(UiTheme.stat_tile("Ход", str(_game.s.turn), UiTheme.cyan, "●"))
	stats.add_child(UiTheme.stat_tile("Взломы", str(_game.s.successful_runs), UiTheme.magenta, "⌁"))

	var buttons := HBoxContainer.new()
	buttons.add_theme_constant_override("separation", 10)
	content.add_child(buttons)
	buttons.add_child(UiTheme.button("В меню", _show_menu, UiTheme.panel_hi, 13))
	buttons.add_child(UiTheme.button("Повторить урок" if _mode == MODE_TUTORIAL else "Новая игра", _restart, Color(color.r, color.g, color.b, 0.35), 13))
	content.add_child(UiTheme.text("Esc — закрыть, результат сохранён в журнале.", 9, UiTheme.dim, false, HORIZONTAL_ALIGNMENT_CENTER))

	_show_modal("Победа" if won else "Поражение", color, content, 620, 440, ModalKind.GameOver, false, false, false)

func _show_tutorial_complete_modal() -> void:
	var content := VBoxContainer.new()
	content.add_theme_constant_override("separation", 10)
	var icon_center := CenterContainer.new()
	var logo := LogoMark.new()
	logo.custom_minimum_size = Vector2(80, 80)
	logo.accent = UiTheme.gold
	logo.accent2 = UiTheme.cyan
	icon_center.add_child(logo)
	content.add_child(icon_center)
	content.add_child(UiTheme.text("Обучение завершено", 26, UiTheme.gold, true, HORIZONTAL_ALIGNMENT_CENTER))
	content.add_child(UiTheme.wrapped("Вы прошли все 6 уроков, получили стартовые карты и готовы к свободной игре.", 12, UiTheme.muted))
	content.add_child(UiTheme.h_divider(Color(UiTheme.gold.r, UiTheme.gold.g, UiTheme.gold.b, 0.25)))

	var rewards := HFlowContainer.new()
	rewards.add_theme_constant_override("h_separation", 6)
	rewards.add_theme_constant_override("v_separation", 6)
	var sorted := _progress.unlocked.duplicate()
	sorted.sort()
	var db := CardDb.get_instance()
	for code in sorted:
		var card = db.get_card(code)
		if card != null:
			rewards.add_child(UiTheme.chip(card.display_name, UiTheme.purple, 9))
	if rewards.get_child_count() == 0:
		content.add_child(UiTheme.text("Карты разблокируются в свободной игре.", 10, UiTheme.cyan))
	else:
		content.add_child(rewards)

	var buttons := HBoxContainer.new()
	buttons.add_theme_constant_override("separation", 10)
	content.add_child(buttons)
	buttons.add_child(UiTheme.button("В меню", _show_menu, UiTheme.panel_hi, 13))
	buttons.add_child(UiTheme.button("Свободная игра · Хакер", func() -> void: _start_free(RUNNER), Color(UiTheme.green.r, UiTheme.green.g, UiTheme.green.b, 0.30), 13))
	buttons.add_child(UiTheme.button("Свободная игра · Корпорация", func() -> void: _start_free(CORP), Color(UiTheme.orange.r, UiTheme.orange.g, UiTheme.orange.b, 0.30), 13))

	_show_modal("Глава завершена", UiTheme.gold, content, 720, 450, ModalKind.TutorialDone, true, false)

# ---------------------------------------------------------------- menu

func _build_menu() -> void:
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	margin.add_theme_constant_override("margin_left", 48)
	margin.add_theme_constant_override("margin_right", 48)
	margin.add_theme_constant_override("margin_top", 30)
	margin.add_theme_constant_override("margin_bottom", 26)
	_root.add_child(margin)

	var center := CenterContainer.new()
	margin.add_child(center)
	var box := VBoxContainer.new()
	box.custom_minimum_size = Vector2(1220, 0)
	box.add_theme_constant_override("separation", 18)
	center.add_child(box)

	var hero := HBoxContainer.new()
	hero.add_theme_constant_override("separation", 22)
	box.add_child(hero)
	var logo := LogoMark.new()
	logo.custom_minimum_size = Vector2(108, 108)
	logo.accent = UiTheme.cyan
	logo.accent2 = UiTheme.magenta
	hero.add_child(logo)

	var titles := VBoxContainer.new()
	titles.add_theme_constant_override("separation", 0)
	titles.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	hero.add_child(titles)
	titles.add_child(UiTheme.text("ANDROID: NETRUNNER", 46, UiTheme.ink, true))
	titles.add_child(UiTheme.text("Фанатская игра по мотивам карточной сети Android: Netrunner", 12, UiTheme.cyan))
	titles.add_child(UiTheme.spacer(8))
	titles.add_child(UiTheme.wrapped("Встаньте в роли Хакера или Корпорации. Управляйте кредитами, льдом, тэгами и агендами.", 11, UiTheme.muted))
	titles.add_child(UiTheme.spacer(8))
	var hero_badges := HFlowContainer.new()
	hero_badges.add_theme_constant_override("h_separation", 8)
	hero_badges.add_theme_constant_override("v_separation", 6)
	hero_badges.add_child(UiTheme.chip("6 уроков", UiTheme.gold, 9))
	hero_badges.add_child(UiTheme.chip("CORE SET · 90 карт", UiTheme.cyan, 9))
	hero_badges.add_child(UiTheme.chip("PVE · AI-соперник", UiTheme.green, 9))
	hero_badges.add_child(UiTheme.chip("Процедурная графика", UiTheme.purple, 9))
	titles.add_child(hero_badges)
	hero.add_child(UiTheme.h_spacer(20))

	var hero_buttons := VBoxContainer.new()
	hero_buttons.add_theme_constant_override("separation", 8)
	hero_buttons.alignment = BoxContainer.AlignmentMode.ALIGNMENT_CENTER
	hero.add_child(hero_buttons)
	var rules_button := UiTheme.button("Как играть", _show_rules_modal, UiTheme.cyan, 12)
	rules_button.custom_minimum_size = Vector2(186, 38)
	hero_buttons.add_child(rules_button)
	var story_button := UiTheme.button("Сюжет", _show_story, UiTheme.purple, 12)
	story_button.custom_minimum_size = Vector2(186, 38)
	hero_buttons.add_child(story_button)

	var modes := HBoxContainer.new()
	modes.add_theme_constant_override("separation", 16)
	box.add_child(modes)
	modes.add_child(_build_tutorial_mode_card())
	modes.add_child(_build_story_mode_card())
	modes.add_child(_build_free_mode_card())

	var footer := HBoxContainer.new()
	footer.add_theme_constant_override("separation", 10)
	box.add_child(footer)
	footer.add_child(UiTheme.text("ANDROID: NETRUNNER · FAN PROJECT · NOT AFFILIATED WITH WIZARDS OF THE COAST", 8, UiTheme.dim))
	footer.add_child(UiTheme.h_spacer())
	if _progress.tutorial_completed:
		footer.add_child(UiTheme.chip("Обучение пройдено", UiTheme.green, 9, true))
		footer.add_child(UiTheme.chip("Разблокировано", UiTheme.gold, 9))
	footer.add_child(UiTheme.chip("v0.4", UiTheme.dim, 9))

func _build_tutorial_mode_card() -> Control:
	var progress := 6 if _progress.tutorial_completed else 0
	return _mode_card("Глава 01", "Обучение", UiTheme.gold, "Короткий туториал по кредитам, льду, взлому и агендам.", func(body: VBoxContainer) -> void:
		var row := HBoxContainer.new()
		row.add_theme_constant_override("separation", 6)
		body.add_child(row)
		row.add_child(UiTheme.text("Прогресс", 8, UiTheme.dim, true))
		row.add_child(UiTheme.h_spacer())
		row.add_child(UiTheme.text(str(progress) + "/6", 9, UiTheme.gold, true))
		body.add_child(UiTheme.bar(progress, 6, UiTheme.gold, 6))
		body.add_child(UiTheme.spacer(4))
		body.add_child(UiTheme.wrapped("Пройдите 6 шагов и получите стартовые карты.", 9, UiTheme.muted))
		body.add_child(UiTheme.spacer(6))
		body.add_child(UiTheme.button("Повторить обучение" if _progress.tutorial_completed else "Начать обучение", _start_tutorial, Color(UiTheme.gold.r, UiTheme.gold.g, UiTheme.gold.b, 0.30), 12)))

func _build_story_mode_card() -> Control:
	return _mode_card("Глава 02", "Сюжет", UiTheme.purple, "История с разблокировкой карт по мере прохождения.", func(body: VBoxContainer) -> void:
		var row := HBoxContainer.new()
		row.add_theme_constant_override("separation", 6)
		body.add_child(row)
		row.add_child(UiTheme.text("Разблокировано", 8, UiTheme.dim, true))
		row.add_child(UiTheme.h_spacer())
		row.add_child(UiTheme.text(str(_progress.unlocked.size()), 9, UiTheme.purple, true))
		body.add_child(UiTheme.bar(_progress.unlocked.size(), 4, UiTheme.purple, 6))
		body.add_child(UiTheme.spacer(4))
		body.add_child(UiTheme.wrapped("Обучение открывает первую главу.", 9, UiTheme.muted))
		body.add_child(UiTheme.h_divider(Color(UiTheme.purple.r, UiTheme.purple.g, UiTheme.purple.b, 0.20)))
		var chip_text := "Глава 1 · Открыта" if _progress.tutorial_completed else "Глава 1 · Закрыта"
		body.add_child(UiTheme.chip(chip_text, UiTheme.purple if _progress.tutorial_completed else UiTheme.dim, 8))
		body.add_child(UiTheme.spacer(6))
		body.add_child(UiTheme.button("Открыть сюжет", _show_story, Color(UiTheme.purple.r, UiTheme.purple.g, UiTheme.purple.b, 0.25), 12)))

func _build_free_mode_card() -> Control:
	return _mode_card("Глава 03", "Свободная игра", UiTheme.green, "Сыграйте полный матч против AI. Выберите сторону.", func(body: VBoxContainer) -> void:
		body.add_child(UiTheme.chip("Стартовая колода: KATE · WEYLAND", UiTheme.cyan, 9))
		body.add_child(UiTheme.spacer(4))
		body.add_child(UiTheme.wrapped("45 карт в каждой колоде.", 9, UiTheme.muted))
		body.add_child(UiTheme.spacer(4))
		body.add_child(UiTheme.h_divider(Color(UiTheme.green.r, UiTheme.green.g, UiTheme.green.b, 0.20)))
		body.add_child(UiTheme.text("Ваша сторона", 8, UiTheme.dim, true))
		body.add_child(UiTheme.button("▶  Играть за Хакера", func() -> void: _start_free(RUNNER), Color(UiTheme.green.r, UiTheme.green.g, UiTheme.green.b, 0.30), 12))
		body.add_child(UiTheme.button("▶  Играть за Корпорацию", func() -> void: _start_free(CORP), Color(UiTheme.orange.r, UiTheme.orange.g, UiTheme.orange.b, 0.30), 12)))

func _mode_card(overline: String, title: String, accent: Color, description: String, fill: Callable) -> Control:
	var panel := UiTheme.panel(Color(0.035, 0.060, 0.10, 0.94), Color(accent.r, accent.g, accent.b, 0.30), 14, 1, 12)
	panel.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	panel.custom_minimum_size = Vector2(360, 320)
	var outer := VBoxContainer.new()
	outer.add_theme_constant_override("separation", 6)
	panel.add_child(UiTheme.padded(outer, 16, 14, 16, 14))
	outer.add_child(UiTheme.overline(overline, Color(accent.r, accent.g, accent.b, 0.9)))
	outer.add_child(UiTheme.text(title, 22, UiTheme.ink, true))
	outer.add_child(UiTheme.h_divider(Color(accent.r, accent.g, accent.b, 0.30)))
	outer.add_child(UiTheme.wrapped(description, 11, UiTheme.muted))
	var body := VBoxContainer.new()
	body.add_theme_constant_override("separation", 6)
	body.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	outer.add_child(body)
	fill.call(body)
	return panel

func _build_story_screen() -> void:
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	margin.add_theme_constant_override("margin_left", 48)
	margin.add_theme_constant_override("margin_right", 48)
	margin.add_theme_constant_override("margin_top", 28)
	margin.add_theme_constant_override("margin_bottom", 28)
	_root.add_child(margin)

	var scroll := ScrollContainer.new()
	scroll.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	scroll.horizontal_scroll_mode = ScrollContainer.ScrollMode.SCROLL_MODE_DISABLED
	margin.add_child(scroll)

	var box := VBoxContainer.new()
	box.custom_minimum_size = Vector2(1180, 0)
	box.add_theme_constant_override("separation", 14)
	scroll.add_child(box)

	var header := HBoxContainer.new()
	header.add_theme_constant_override("separation", 12)
	box.add_child(header)
	header.add_child(UiTheme.button("← В меню", _show_menu, Color(UiTheme.panel_hi.r, UiTheme.panel_hi.g, UiTheme.panel_hi.b, 0.9), 11))
	header.add_child(UiTheme.text("Сюжетная кампания", 24, UiTheme.purple, true))
	header.add_child(UiTheme.h_spacer())
	header.add_child(UiTheme.chip("Карт открыто: " + str(_progress.unlocked.size()), UiTheme.purple, 9))

	var hero := UiTheme.panel(Color(0.055, 0.035, 0.09, 0.90), Color(UiTheme.purple.r, UiTheme.purple.g, UiTheme.purple.b, 0.35), 14, 1, 12)
	box.add_child(hero)
	var hero_row := HBoxContainer.new()
	hero_row.add_theme_constant_override("separation", 18)
	hero.add_child(UiTheme.padded(hero_row, 18, 14, 18, 14))
	var hero_logo := LogoMark.new()
	hero_logo.custom_minimum_size = Vector2(86, 86)
	hero_logo.accent = UiTheme.purple
	hero_logo.accent2 = UiTheme.magenta
	hero_row.add_child(hero_logo)
	var hero_text := VBoxContainer.new()
	hero_text.add_theme_constant_override("separation", 3)
	hero_text.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	hero_row.add_child(hero_text)
	hero_text.add_child(UiTheme.text("Мир синтетиков", 26, UiTheme.ink, true))
	hero_text.add_child(UiTheme.wrapped("Вы — хакер в мире мегакорпораций. Обучение открывает первую главу.", 11, UiTheme.muted))
	hero_text.add_child(UiTheme.text("Глава 1 доступна" if _progress.tutorial_completed else "Сначала пройдите обучение", 9, UiTheme.gold if _progress.tutorial_completed else UiTheme.dim, true))
	hero_row.add_child(UiTheme.chip("Открыта" if _progress.tutorial_completed else "Закрыта", UiTheme.green if _progress.tutorial_completed else UiTheme.dim, 8))

	var chapters := HBoxContainer.new()
	chapters.add_theme_constant_override("separation", 14)
	box.add_child(chapters)
	chapters.add_child(_story_chapter("Глава 01", "Пробуждение сети", UiTheme.cyan, "Взломайте первые серверы.", _progress.tutorial_completed))
	chapters.add_child(_story_chapter("Глава 02", "Теневой базар", UiTheme.purple, "Контрабанда и тэги.", false))
	chapters.add_child(_story_chapter("Глава 03", "Корпоративная война", UiTheme.orange, "Станьте корпорацией.", false))

	var unlocks := UiTheme.panel(Color(0.035, 0.060, 0.10, 0.90), Color(UiTheme.purple.r, UiTheme.purple.g, UiTheme.purple.b, 0.25), 14, 1, 10)
	box.add_child(unlocks)
	var unlock_box := VBoxContainer.new()
	unlock_box.add_theme_constant_override("separation", 8)
	unlocks.add_child(UiTheme.padded(unlock_box, 14, 10, 14, 12))
	var unlock_header := HBoxContainer.new()
	unlock_header.add_theme_constant_override("separation", 8)
	unlock_box.add_child(unlock_header)
	unlock_header.add_child(UiTheme.text("Разблокированные карты", 12, UiTheme.purple, true))
	unlock_header.add_child(UiTheme.h_spacer())
	unlock_header.add_child(UiTheme.button("Свободная игра", func() -> void: _start_free(RUNNER), Color(UiTheme.purple.r, UiTheme.purple.g, UiTheme.purple.b, 0.25), 11))
	var flow := HFlowContainer.new()
	flow.add_theme_constant_override("h_separation", 6)
	flow.add_theme_constant_override("v_separation", 6)
	var db := CardDb.get_instance()
	if _progress.unlocked.is_empty():
		flow.add_child(UiTheme.text("Пока нет разблокированных карт.", 10, UiTheme.dim))
	else:
		for code in _progress.unlocked:
			var card = db.get_card(code)
			if card != null:
				flow.add_child(UiTheme.chip(card.display_name, UiTheme.purple, 9))
	unlock_box.add_child(flow)

func _story_chapter(number: String, title: String, accent: Color, description: String, available: bool) -> Control:
	var panel := UiTheme.panel(Color(0.035, 0.060, 0.10, 0.92), Color(accent.r, accent.g, accent.b, 0.30 if available else 0.12), 14, 1, 10)
	panel.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	panel.custom_minimum_size = Vector2(360, 190)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 6)
	panel.add_child(UiTheme.padded(box, 14, 12, 14, 12))
	box.add_child(UiTheme.overline(number, Color(accent.r, accent.g, accent.b, 0.9 if available else 0.45)))
	box.add_child(UiTheme.text(title, 17, UiTheme.ink if available else UiTheme.dim, true))
	box.add_child(UiTheme.h_divider(Color(accent.r, accent.g, accent.b, 0.20)))
	box.add_child(UiTheme.wrapped(description, 10, UiTheme.muted if available else UiTheme.dim))
	box.add_child(UiTheme.h_spacer(1))
	box.add_child(UiTheme.chip("Доступна" if available else "Закрыта", accent if available else UiTheme.dim, 8))
	if not available:
		var button := UiTheme.button("Открыть главу", func() -> void: pass, Color(accent.r, accent.g, accent.b, 0.20), 11)
		button.disabled = true
		button.tooltip_text = "Будет доступно после предыдущей главы."
		box.add_child(button)
	return panel

# ---------------------------------------------------------------- game

func _build_game() -> void:
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
	margin.add_theme_constant_override("margin_left", 14)
	margin.add_theme_constant_override("margin_right", 14)
	margin.add_theme_constant_override("margin_top", 10)
	margin.add_theme_constant_override("margin_bottom", 10)
	_root.add_child(margin)

	var outer := VBoxContainer.new()
	outer.add_theme_constant_override("separation", 8)
	margin.add_child(outer)
	outer.add_child(_build_top_bar())

	var body := HBoxContainer.new()
	body.add_theme_constant_override("separation", 10)
	body.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	outer.add_child(body)

	var board := VBoxContainer.new()
	board.add_theme_constant_override("separation", 0)
	board.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	board.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	body.add_child(board)

	board.add_child(_build_corp_zone())
	board.add_child(_build_firewall())
	if _game.s.run != null:
		board.add_child(_build_run_banner())
	board.add_child(_build_runner_zone())
	board.add_child(_build_hand_area())

	body.add_child(_build_rail())

func _build_top_bar() -> Control:
	var panel := UiTheme.panel(Color(0.030, 0.055, 0.090, 0.96), Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.18), 12, 1, 10)
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 10)
	panel.add_child(UiTheme.padded(row, 12, 7, 12, 7))

	var logo := LogoMark.new()
	logo.custom_minimum_size = Vector2(34, 34)
	logo.accent = UiTheme.cyan
	logo.accent2 = UiTheme.magenta
	row.add_child(logo)
	var title := VBoxContainer.new()
	title.add_theme_constant_override("separation", 0)
	title.add_child(UiTheme.text("ANDROID: NETRUNNER", 13, UiTheme.ink, true))
	title.add_child(UiTheme.overline(_mode_label(), UiTheme.cyan, 8))
	row.add_child(title)
	row.add_child(UiTheme.v_divider(Color(UiTheme.line.r, UiTheme.line.g, UiTheme.line.b, 0.8), 26))

	var turn_side := _game.s.get_player(_game.s.current)
	var turn_color := UiTheme.green if _game.s.current == RUNNER else UiTheme.orange
	row.add_child(UiTheme.icon_badge("▶" if _game.s.current == RUNNER else "⌁", turn_color, 28, 13))
	var turn_box := VBoxContainer.new()
	turn_box.add_theme_constant_override("separation", 0)
	row.add_child(turn_box)
	turn_box.add_child(UiTheme.text("Ход " + ("хакера" if _game.s.current == RUNNER else "корпорации"), 11, turn_color, true))
	turn_box.add_child(UiTheme.text("ход " + str(_game.s.turn) + " · " + str(turn_side.credits) + "¤ · " + str(turn_side.clicks) + "●", 9, UiTheme.dim))

	row.add_child(UiTheme.h_spacer())
	row.add_child(_build_click_pips(turn_side.clicks, 4, turn_color))
	row.add_child(UiTheme.chip("¤ " + str(turn_side.credits), UiTheme.gold, 10))
	row.add_child(UiTheme.chip("▶ " + str(_game.runner.score) + "/7 · " + str(_game.corp.score) + "/6", UiTheme.purple, 10))
	if _ai_busy:
		row.add_child(UiTheme.chip("ИИ думает…", UiTheme.magenta, 9, true))
	elif _game.s.winner >= 0:
		row.add_child(UiTheme.chip("Игра окончена", UiTheme.gold, 9, true))

	row.add_child(UiTheme.mini_button("Правила", _show_rules_modal, UiTheme.cyan, true, "H / F1"))
	row.add_child(UiTheme.mini_button("Журнал", _show_log_modal, UiTheme.cyan))
	row.add_child(UiTheme.mini_button("В меню", _show_menu, UiTheme.dim))
	return panel

func _mode_label() -> String:
	if _tutorial != null:
		return "Обучение · шаг " + str(_tutorial.get_index() + 1) + "/" + str(_tutorial.get_count())
	if _mode == MODE_FREE:
		return "Свободная игра · " + ("хакер" if _human_side == RUNNER else "корпорация")
	return "Игра"

func _build_click_pips(value: int, max_value: int, color: Color) -> Control:
	var row := HBoxContainer.new()
	row.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	row.add_theme_constant_override("separation", 4)
	for i in range(max_value):
		var pip := PanelContainer.new()
		pip.custom_minimum_size = Vector2(13, 13)
		pip.mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
		var style := StyleBoxFlat.new()
		style.bg_color = Color(color.r, color.g, color.b, 0.85) if i < value else Color(1, 1, 1, 0.05)
		style.border_color = color if i < value else Color(1, 1, 1, 0.12)
		style.set_corner_radius_all(6)
		style.set_border_width_all(1)
		pip.add_theme_stylebox_override("panel", style)
		row.add_child(pip)
	return row

func _build_corp_zone() -> Control:
	var panel := UiTheme.panel(Color(0.075, 0.045, 0.035, 0.70), Color(UiTheme.orange.r, UiTheme.orange.g, UiTheme.orange.b, 0.24), 12, 1, 10)
	panel.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	panel.size_flags_stretch_ratio = 1.08

	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 4)
	panel.add_child(UiTheme.padded(box, 8, 5, 8, 6))

	var header := HBoxContainer.new()
	header.add_theme_constant_override("separation", 8)
	box.add_child(header)
	header.add_child(UiTheme.icon_badge("⌁", UiTheme.orange, 30, 14))
	var identity := VBoxContainer.new()
	identity.add_theme_constant_override("separation", 0)
	header.add_child(identity)
	identity.add_child(UiTheme.overline("Корпорация", UiTheme.orange, 8))
	var corp_name := _game.corp.identity.data.display_name if _game.corp.identity != null and _game.corp.identity.data != null else "Корпорация"
	var name := UiTheme.text(corp_name, 12, UiTheme.ink, true)
	name.tooltip_text = name.text
	identity.add_child(name)

	header.add_child(_build_click_pips(_game.corp.clicks, 4, UiTheme.orange))
	header.add_child(UiTheme.chip("¤ " + str(_game.corp.credits), UiTheme.gold, 10))
	header.add_child(UiTheme.chip("▶ " + str(_game.corp.score) + "/6", UiTheme.purple, 10))
	header.add_child(UiTheme.chip("Рука " + str(_game.corp.hand.size()) + "/" + str(_game.corp.max_hand_size), UiTheme.cyan, 9))
	header.add_child(UiTheme.chip("R&D " + str(_game.corp.deck.size()), UiTheme.dim, 9))
	if _game.corp.tags > 0:
		header.add_child(UiTheme.chip("TAG " + str(_game.corp.tags), UiTheme.red, 9))
	header.add_child(UiTheme.h_spacer())

	var score_box := VBoxContainer.new()
	score_box.add_theme_constant_override("separation", 2)
	score_box.custom_minimum_size = Vector2(130, 0)
	header.add_child(score_box)
	score_box.add_child(UiTheme.text("Агенды " + str(_game.corp.scored.size()) + " · " + str(_game.corp.score) + "/6", 8, UiTheme.dim, true))
	score_box.add_child(UiTheme.bar(_game.corp.score, 6, UiTheme.purple, 5))

	if _choosing_server_for_install:
		header.add_child(UiTheme.chip("Выберите сервер", UiTheme.gold, 9, true))
		header.add_child(UiTheme.mini_button("Отмена", _cancel_install, UiTheme.dim))

	var scroll := ScrollContainer.new()
	scroll.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	scroll.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.ScrollMode.SCROLL_MODE_AUTO
	scroll.vertical_scroll_mode = ScrollContainer.ScrollMode.SCROLL_MODE_DISABLED
	scroll.add_theme_stylebox_override("panel", UiTheme.flat(Color(0, 0, 0, 0), Color(0, 0, 0, 0), 0, 0, 0))
	box.add_child(scroll)

	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 8)
	row.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	row.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	scroll.add_child(row)

	for server in _game.corp.servers:
		row.add_child(_build_server_column(server))

	if _choosing_server_for_install and _selected_card() != null and not _selected_card().data.is_ice:
		row.add_child(_build_new_remote_column())

	var remote_count := 0
	for srv in _game.corp.servers:
		if srv.is_remote:
			remote_count += 1
	if remote_count == 0 and not _choosing_server_for_install:
		var hint := UiTheme.panel(Color(0.05, 0.07, 0.10, 0.45), Color(UiTheme.orange.r, UiTheme.orange.g, UiTheme.orange.b, 0.12), 10, 1, 0)
		hint.custom_minimum_size = Vector2(148, 0)
		var hint_box := VBoxContainer.new()
		hint_box.alignment = BoxContainer.AlignmentMode.ALIGNMENT_CENTER
		hint.add_child(UiTheme.padded(hint_box, 10, 10, 10, 10))
		hint_box.add_child(UiTheme.text("Нет удалённых\nсерверов", 9, UiTheme.dim, true, HORIZONTAL_ALIGNMENT_CENTER))
		hint_box.add_child(UiTheme.text("Корпорация ставит\nагенды в Remote.", 8, UiTheme.dim, false, HORIZONTAL_ALIGNMENT_CENTER))
		row.add_child(hint)

	row.add_child(_build_corp_side_panel())
	return panel

func _build_corp_side_panel() -> Control:
	var panel := UiTheme.panel(Color(0.030, 0.045, 0.070, 0.42), Color(UiTheme.orange.r, UiTheme.orange.g, UiTheme.orange.b, 0.10), 10, 1, 0)
	panel.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	panel.custom_minimum_size = Vector2(230, 0)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 5)
	panel.add_child(UiTheme.padded(box, 12, 9, 12, 9))

	box.add_child(UiTheme.overline("Корпоративные данные", Color(UiTheme.orange.r, UiTheme.orange.g, UiTheme.orange.b, 0.7)))
	var ice_count := 0
	var root_count := 0
	var remote_count := 0
	for srv in _game.corp.servers:
		ice_count += srv.ice.size()
		root_count += srv.root.size()
		if srv.is_remote:
			remote_count += 1
	var stats := HBoxContainer.new()
	stats.add_theme_constant_override("separation", 6)
	box.add_child(stats)
	stats.add_child(UiTheme.chip("Лёд " + str(ice_count), UiTheme.cyan, 8))
	stats.add_child(UiTheme.chip("Карты " + str(root_count), UiTheme.orange, 8))
	stats.add_child(UiTheme.chip("REMOTE " + str(remote_count), UiTheme.purple, 8))
	box.add_child(UiTheme.spacer(2))
	box.add_child(UiTheme.h_divider(Color(UiTheme.orange.r, UiTheme.orange.g, UiTheme.orange.b, 0.14)))
	if _human_side == RUNNER:
		box.add_child(UiTheme.text("Вы играете за хакера", 9, UiTheme.green, true))
		box.add_child(UiTheme.wrapped("Выберите сервер для взлома. Следите за скрытым льдом.", 9, UiTheme.dim))
	else:
		box.add_child(UiTheme.text("Вы играете за корпорацию", 9, UiTheme.orange, true))
		box.add_child(UiTheme.wrapped("Ставьте лёд на HQ и R&D. Продвигайте агенды в Remote.", 9, UiTheme.dim))
	box.add_child(UiTheme.h_spacer(1))
	if _human_side == RUNNER:
		box.add_child(UiTheme.text("Подсказка: ломайте лёд своими программами.", 8, UiTheme.gold))
	else:
		box.add_child(UiTheme.text("Подсказка: активируйте лёд перед взломом.", 8, UiTheme.gold))
	return panel

func _build_server_column(server: Server) -> Control:
	var remote := server.is_remote
	var header_color := UiTheme.orange if remote else UiTheme.cyan
	var selected := _selected_card()
	var valid_target: bool = _choosing_server_for_install and selected != null and _is_valid_install_target(server, selected)
	var border := UiTheme.line
	if _choosing_server_for_install:
		var accent_color := UiTheme.green if valid_target else UiTheme.red
		border = Color(accent_color.r, accent_color.g, accent_color.b, 0.75 if valid_target else 0.35)
	else:
		border = Color(header_color.r, header_color.g, header_color.b, 0.24)
	var panel := UiTheme.panel(Color(0.028, 0.050, 0.080, 0.78), border, 10, 1, 4)
	panel.custom_minimum_size = Vector2(150, 0)
	panel.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL

	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 3)
	panel.add_child(UiTheme.padded(box, 5, 4, 5, 5))

	var head := HBoxContainer.new()
	head.add_theme_constant_override("separation", 4)
	box.add_child(head)
	var head_text := UiTheme.text(_server_display_name(server), 8, header_color, true)
	head_text.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	head_text.clip_text = true
	head.add_child(head_text)
	var root_count := server.ice.size() + server.root.size()
	if root_count > 0:
		head.add_child(UiTheme.text(str(root_count), 8, UiTheme.dim, true))

	var ice_cards: Array = []
	var ice_reversed: Array = server.ice.duplicate()
	ice_reversed.reverse()
	for c in ice_reversed:
		ice_cards.append(_build_server_card(c, 68, 86))
	if ice_cards.size() > 0:
		box.add_child(UiTheme.text("Лёд", 7, Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.7), true))
		var stack := CardStack.new()
		stack.configure(ice_cards, 68, 86, 28, false)
		box.add_child(stack)
	else:
		box.add_child(_empty_lane("Нет льда", UiTheme.cyan, 48))

	var root_cards: Array = []
	for c in server.root:
		root_cards.append(_build_server_card(c, 68, 86))
	if root_cards.size() > 0:
		box.add_child(UiTheme.text("Сервер", 7, Color(UiTheme.orange.r, UiTheme.orange.g, UiTheme.orange.b, 0.7), true))
		var stack := CardStack.new()
		stack.configure(root_cards, 68, 86, 30, true)
		box.add_child(stack)
	else:
		box.add_child(_empty_lane("Пусто", UiTheme.orange, 40))

	box.add_child(UiTheme.h_spacer(1))
	if not _choosing_server_for_install and _human_side == RUNNER and _my_turn():
		var has_agenda := false
		for c in server.root:
			if c.data.is_agenda and _is_visible_to_human(c):
				has_agenda = true
		box.add_child(UiTheme.mini_button("Взлом", func() -> void: _start_run(server.server_name), UiTheme.gold if has_agenda else UiTheme.cyan))
	elif _choosing_server_for_install:
		box.add_child(UiTheme.text("Поставить сюда" if valid_target else "Недоступно", 7, UiTheme.green if valid_target else UiTheme.red, true, HORIZONTAL_ALIGNMENT_CENTER))

	if _choosing_server_for_install:
		var overlay := ColorRect.new()
		var accent_color2 := UiTheme.green if valid_target else UiTheme.red
		overlay.color = Color(accent_color2.r, accent_color2.g, accent_color2.b, 0.10 if valid_target else 0.06)
		overlay.mouse_filter = Control.MouseFilter.MOUSE_FILTER_STOP
		overlay.mouse_default_cursor_shape = Control.CursorShape.CURSOR_POINTING_HAND
		overlay.tooltip_text = ("Поставить в " + _server_display_name(server)) if valid_target else "Нельзя поставить сюда"
		overlay.set_anchors_and_offsets_preset(Control.LayoutPreset.PRESET_FULL_RECT)
		panel.add_child(overlay)
		overlay.gui_input.connect(func(ev: InputEvent) -> void:
			if ev is InputEventMouseButton and ev.button_index == MOUSE_BUTTON_LEFT and ev.pressed:
				_try_install_to_server(server.server_name))

	return panel

func _build_server_card(card: CardInstance, width: float, height: float) -> Control:
	var face_down := not _is_visible_to_human(card)
	var widget := CardWidget.build(card, face_down, card.uid == _selected_uid, width, height)
	if not _choosing_server_for_install:
		widget.gui_input.connect(func(ev: InputEvent) -> void:
			if ev is InputEventMouseButton and ev.button_index == MOUSE_BUTTON_LEFT and ev.pressed:
				_select_card(card.uid))
	return widget

func _empty_lane(text_value: String, color: Color, height_value: float) -> Control:
	var lane := UiTheme.panel(Color(1, 1, 1, 0.018), Color(color.r, color.g, color.b, 0.12), 7, 1, 0)
	lane.custom_minimum_size = Vector2(0, height_value)
	var center := CenterContainer.new()
	lane.add_child(center)
	center.add_child(UiTheme.text(text_value, 8, Color(color.r, color.g, color.b, 0.55), true))
	return lane

func _build_new_remote_column() -> Control:
	var panel := UiTheme.panel(Color(UiTheme.green.r, UiTheme.green.g, UiTheme.green.b, 0.06), Color(UiTheme.green.r, UiTheme.green.g, UiTheme.green.b, 0.55), 10, 1, 6)
	panel.custom_minimum_size = Vector2(150, 0)
	panel.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	panel.mouse_filter = Control.MouseFilter.MOUSE_FILTER_STOP
	panel.mouse_default_cursor_shape = Control.CursorShape.CURSOR_POINTING_HAND
	panel.tooltip_text = "Создать новый удалённый сервер"

	var center := CenterContainer.new()
	panel.add_child(center)
	var box := VBoxContainer.new()
	box.alignment = BoxContainer.AlignmentMode.ALIGNMENT_CENTER
	center.add_child(box)
	box.add_child(UiTheme.text("+ Новый", 13, UiTheme.green, true, HORIZONTAL_ALIGNMENT_CENTER))
	box.add_child(UiTheme.text("удалённый\nсервер", 9, UiTheme.green, true, HORIZONTAL_ALIGNMENT_CENTER))
	box.add_child(UiTheme.spacer(5))
	box.add_child(UiTheme.text("поставить сюда", 8, UiTheme.dim, false, HORIZONTAL_ALIGNMENT_CENTER))

	panel.gui_input.connect(func(ev: InputEvent) -> void:
		if ev is InputEventMouseButton and ev.button_index == MOUSE_BUTTON_LEFT and ev.pressed:
			_try_install_new_remote())
	return panel

func _build_firewall() -> Control:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 8)
	row.custom_minimum_size = Vector2(0, 22)
	var line := UiTheme.h_divider(Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.16))
	line.size_flags_vertical = Control.SizeFlags.SIZE_SHRINK_CENTER
	row.add_child(line)
	var center := HBoxContainer.new()
	center.add_theme_constant_override("separation", 5)
	center.add_child(UiTheme.text("⌁", 8, Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.65), true))
	center.add_child(UiTheme.text("БАРЬЕР", 8, Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.65), true))
	center.add_child(UiTheme.text("⌁", 8, Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.65), true))
	row.add_child(center)
	line = UiTheme.h_divider(Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.16))
	line.size_flags_vertical = Control.SizeFlags.SIZE_SHRINK_CENTER
	row.add_child(line)
	return row

func _build_run_banner() -> Control:
	var run = _game.s.run
	var panel := UiTheme.panel(Color(0.06, 0.035, 0.08, 0.85), Color(UiTheme.magenta.r, UiTheme.magenta.g, UiTheme.magenta.b, 0.40), 8, 1, 6)
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 8)
	panel.add_child(UiTheme.padded(row, 10, 3, 10, 3))
	row.add_child(UiTheme.icon_badge("⌁", UiTheme.magenta, 22, 11))
	row.add_child(UiTheme.text("Взлом", 9, UiTheme.magenta, true))
	var server = run.server
	row.add_child(UiTheme.text(_server_display_name(server), 10, UiTheme.ink, true))
	row.add_child(UiTheme.text("·", 9, UiTheme.dim))
	row.add_child(UiTheme.text(_run_stage_label(run.stage), 9, UiTheme.cyan, true))
	var ice = run.get_ice_card()
	if ice != null:
		row.add_child(UiTheme.text("·", 9, UiTheme.dim))
		row.add_child(UiTheme.text(ice.data.display_name if _is_visible_to_human(ice) else "закрытый лёд", 9, UiTheme.muted))
		if run.stage == GameEngine.RunStage.Encounter:
			row.add_child(UiTheme.chip("Сила " + str(ice.data.strength + ice.advancements), UiTheme.cyan, 8))
			row.add_child(UiTheme.chip("Подпрограмм " + str(run.broken) + "/" + str(_game.subroutine_count(ice)), UiTheme.magenta, 8))
	row.add_child(UiTheme.h_spacer())
	if _game.s.current == RUNNER:
		row.add_child(UiTheme.chip("Хакер взламывает", UiTheme.green, 8, true))
	return panel

func _run_stage_label(stage: int) -> String:
	match stage:
		GameEngine.RunStage.Approach:
			return "Подход"
		GameEngine.RunStage.Encounter:
			return "Встреча"
		GameEngine.RunStage.Access:
			return "Доступ"
		GameEngine.RunStage.Finished:
			return "Завершён"
		_:
			return "·"

func _build_runner_zone() -> Control:
	var panel := UiTheme.panel(Color(0.035, 0.070, 0.060, 0.68), Color(UiTheme.green.r, UiTheme.green.g, UiTheme.green.b, 0.24), 12, 1, 10)
	panel.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL

	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 4)
	panel.add_child(UiTheme.padded(box, 8, 5, 8, 6))

	var header := HBoxContainer.new()
	header.add_theme_constant_override("separation", 8)
	box.add_child(header)
	header.add_child(UiTheme.icon_badge("▶", UiTheme.green, 30, 14))
	var identity := VBoxContainer.new()
	identity.add_theme_constant_override("separation", 0)
	header.add_child(identity)
	identity.add_child(UiTheme.overline("Хакер", UiTheme.green, 8))
	var runner_name := _game.runner.identity.data.display_name if _game.runner.identity != null and _game.runner.identity.data != null else "Хакер"
	var name := UiTheme.text(runner_name, 12, UiTheme.ink, true)
	name.tooltip_text = name.text
	identity.add_child(name)

	header.add_child(UiTheme.chip("¤ " + str(_game.runner.credits), UiTheme.gold, 10))
	header.add_child(UiTheme.chip("● " + str(_game.runner.clicks), UiTheme.green, 10))
	header.add_child(UiTheme.chip("▶ " + str(_game.runner.score) + "/7", UiTheme.purple, 10))
	header.add_child(UiTheme.chip("MU " + str(_game.runner.get_memory_used()) + "/" + str(_game.runner.get_memory_limit()), UiTheme.cyan, 9))
	header.add_child(UiTheme.chip("LINK " + str(_game.runner.get_link()), UiTheme.cyan, 9))
	if _game.runner.tags > 0:
		header.add_child(UiTheme.chip("TAG " + str(_game.runner.tags), UiTheme.red, 9))
	header.add_child(UiTheme.chip("Рука " + str(_game.runner.hand.size()), UiTheme.dim, 9))
	header.add_child(UiTheme.h_spacer())

	var score_box := VBoxContainer.new()
	score_box.add_theme_constant_override("separation", 2)
	score_box.custom_minimum_size = Vector2(130, 0)
	header.add_child(score_box)
	score_box.add_child(UiTheme.text("Украдено " + str(_game.runner.scored.size()) + " · " + str(_game.runner.score) + "/7", 8, UiTheme.dim, true))
	score_box.add_child(UiTheme.bar(_game.runner.score, 7, UiTheme.green, 5))

	var scroll := ScrollContainer.new()
	scroll.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	scroll.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.ScrollMode.SCROLL_MODE_AUTO
	scroll.vertical_scroll_mode = ScrollContainer.ScrollMode.SCROLL_MODE_DISABLED
	scroll.custom_minimum_size = Vector2(0, 98)
	scroll.add_theme_stylebox_override("panel", UiTheme.flat(Color(0, 0, 0, 0), Color(0, 0, 0, 0), 0, 0, 0))
	box.add_child(scroll)

	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	row.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	scroll.add_child(row)

	if _game.runner.installed.is_empty():
		row.add_child(_rig_slot("Программы", "процессоры + MU", UiTheme.green))
		row.add_child(_rig_slot("Железо", "импланты и прочее", Color("#4d9dff")))
		row.add_child(_rig_slot("Ресурсы", "связи и финансы", UiTheme.cyan))
	for card in _game.runner.installed:
		var widget := CardWidget.build(card, false, card.uid == _selected_uid, 74, 92)
		widget.size_flags_horizontal = Control.SizeFlags.SIZE_SHRINK_BEGIN
		widget.size_flags_vertical = Control.SizeFlags.SIZE_SHRINK_CENTER
		widget.gui_input.connect(func(ev: InputEvent, c=card) -> void:
			if ev is InputEventMouseButton and ev.button_index == MOUSE_BUTTON_LEFT and ev.pressed:
				_select_card(c.uid))
		row.add_child(widget)

	if _game.runner.scored.size() > 0:
		row.add_child(UiTheme.v_divider(Color(UiTheme.green.r, UiTheme.green.g, UiTheme.green.b, 0.20), 76))
		var stolen := VBoxContainer.new()
		stolen.add_theme_constant_override("separation", 2)
		stolen.add_child(UiTheme.text("Украдено", 8, UiTheme.dim, true))
		var flow := HFlowContainer.new()
		flow.add_theme_constant_override("h_separation", 4)
		flow.add_theme_constant_override("v_separation", 4)
		for agenda in _game.runner.scored:
			flow.add_child(UiTheme.chip(agenda.data.display_name, UiTheme.purple, 8))
		stolen.add_child(flow)
		row.add_child(stolen)

	return panel

func _build_hand_area() -> Control:
	var holder := VBoxContainer.new()
	holder.add_theme_constant_override("separation", 0)
	holder.custom_minimum_size = Vector2(0, 192)
	holder.size_flags_vertical = Control.SizeFlags.SIZE_FILL

	var header := HBoxContainer.new()
	header.add_theme_constant_override("separation", 8)
	holder.add_child(header)
	header.add_child(UiTheme.text("Рука", 9, UiTheme.dim, true))
	header.add_child(UiTheme.text(str(_human_hand().size()) + "/" + str(_game.s.get_player(_human_side).max_hand_size), 9, UiTheme.ink, true))
	header.add_child(UiTheme.text("·", 9, UiTheme.dim))
	header.add_child(UiTheme.text("наведи и нажми для выбора", 8, UiTheme.dim))
	header.add_child(UiTheme.h_spacer())
	if _human_hand().size() > _game.s.get_player(_human_side).max_hand_size:
		header.add_child(UiTheme.chip("Лимит руки!", UiTheme.red, 8, true))
	header.add_child(UiTheme.text("1 ● кредит · 2 ● добор · E ● конец хода", 8, UiTheme.dim))

	var fan := FanLayout.new()
	fan.card_width = 126
	fan.card_height = 158
	fan.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	fan.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	fan.custom_minimum_size = Vector2(0, 166)
	holder.add_child(fan)

	var selected_widget: Control = null
	for card in _human_hand():
		var widget := CardWidget.build(card, false, card.uid == _selected_uid, 126, 158)
		widget.gui_input.connect(func(ev: InputEvent, c=card) -> void:
			if ev is InputEventMouseButton and ev.button_index == MOUSE_BUTTON_LEFT and ev.pressed:
				_select_card(c.uid))
		widget.mouse_entered.connect(func(w=widget) -> void: fan.set_hover(w, true))
		widget.mouse_exited.connect(func(w=widget) -> void: fan.set_hover(w, false))
		fan.add_card(widget)
		if card.uid == _selected_uid:
			selected_widget = widget
	fan.layout()
	fan.set_selected(selected_widget)
	return holder

func _build_rail() -> Control:
	var scroll := ScrollContainer.new()
	scroll.custom_minimum_size = Vector2(258, 0)
	scroll.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.ScrollMode.SCROLL_MODE_DISABLED
	scroll.vertical_scroll_mode = ScrollContainer.ScrollMode.SCROLL_MODE_AUTO
	scroll.add_theme_stylebox_override("panel", UiTheme.flat(Color(0, 0, 0, 0), Color(0, 0, 0, 0), 0, 0, 0))

	var rail := VBoxContainer.new()
	rail.add_theme_constant_override("separation", 8)
	rail.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	scroll.add_child(rail)

	if _tutorial != null:
		rail.add_child(_build_tutorial_panel())
	if _game.s.run != null:
		rail.add_child(_build_run_panel())
	if _selected_card() != null:
		rail.add_child(_build_inspector_panel())
	rail.add_child(_build_base_actions_panel())
	if _selected_card() == null:
		rail.add_child(_build_inspector_hint())
	rail.add_child(_build_log_peek())
	return scroll

func _build_inspector_hint() -> Control:
	var panel := UiTheme.panel(Color(0.030, 0.050, 0.080, 0.62), Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.14), 10, 1, 0)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 3)
	panel.add_child(UiTheme.padded(box, 10, 6, 10, 8))
	box.add_child(UiTheme.overline("Инспектор", UiTheme.dim))
	box.add_child(UiTheme.text("Ничего не выбрано", 10, UiTheme.muted, true))
	box.add_child(UiTheme.wrapped("Выберите карту в руке или на столе, чтобы увидеть эффекты и доступные действия.", 8, UiTheme.dim))
	return panel

func _build_tutorial_panel() -> Control:
	var step := _tutorial.get_current()
	var panel := UiTheme.glass(UiTheme.gold, Color(UiTheme.gold.r, UiTheme.gold.g, UiTheme.gold.b, 0.42), 12)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 4)
	panel.add_child(UiTheme.padded(box, 11, 8, 11, 9))

	var head := HBoxContainer.new()
	head.add_theme_constant_override("separation", 6)
	box.add_child(head)
	head.add_child(UiTheme.overline("Обучение", UiTheme.gold))
	head.add_child(UiTheme.h_spacer())
	head.add_child(UiTheme.chip(str(_tutorial.get_index() + 1) + "/" + str(_tutorial.get_count()), UiTheme.gold, 8, true))
	box.add_child(UiTheme.text(step.title, 12, UiTheme.ink, true))
	box.add_child(UiTheme.wrapped(step.task, 10, Color(UiTheme.ink.r, UiTheme.ink.g, UiTheme.ink.b, 0.92)))
	box.add_child(UiTheme.pips(_tutorial.get_index(), _tutorial.get_count(), UiTheme.gold, 7, 4))
	box.add_child(UiTheme.h_divider(Color(UiTheme.gold.r, UiTheme.gold.g, UiTheme.gold.b, 0.20)))
	box.add_child(UiTheme.text("Подсказка", 8, UiTheme.dim, true))
	box.add_child(UiTheme.wrapped(step.hint, 9, UiTheme.muted))
	return panel

func _build_run_panel() -> Control:
	var run: RunState = _game.s.run
	var run_server: Server = run.server
	var panel := UiTheme.glass(UiTheme.magenta, Color(UiTheme.magenta.r, UiTheme.magenta.g, UiTheme.magenta.b, 0.42), 12)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 5)
	panel.add_child(UiTheme.padded(box, 11, 8, 11, 9))

	var head := HBoxContainer.new()
	head.add_theme_constant_override("separation", 6)
	box.add_child(head)
	head.add_child(UiTheme.overline("Взлом", UiTheme.magenta))
	head.add_child(UiTheme.h_spacer())
	head.add_child(UiTheme.chip(_run_stage_label(run.stage), UiTheme.cyan, 8, true))
	box.add_child(UiTheme.text("Сервер: " + _server_display_name(run_server), 11, UiTheme.ink, true))

	var ice: CardInstance = run.get_ice_card()
	if ice != null:
		var visible := _is_visible_to_human(ice)
		box.add_child(UiTheme.text(ice.data.display_name if visible else "закрытый лёд", 11, UiTheme.ink if visible else UiTheme.dim, true))
		if visible:
			var chips := HFlowContainer.new()
			chips.add_theme_constant_override("h_separation", 4)
			chips.add_theme_constant_override("v_separation", 4)
			chips.add_child(UiTheme.chip("Сила " + str(ice.data.strength + ice.advancements), UiTheme.cyan, 8))
			chips.add_child(UiTheme.chip("▶ " + str(_game.subroutine_count(ice)), UiTheme.magenta, 8))
			chips.add_child(UiTheme.chip(UiTheme.type_label(ice.data.type), UiTheme.cyan, 8))
			if run.stage == GameEngine.RunStage.Encounter:
				chips.add_child(UiTheme.chip("Подпрограмм " + str(run.broken) + "/" + str(_game.subroutine_count(ice)), UiTheme.green if run.broken >= _game.subroutine_count(ice) else UiTheme.orange, 8))
			box.add_child(chips)

	if run.stage == GameEngine.RunStage.Approach:
		if _human_side == CORP and ice != null and not ice.rezzed:
			var can_rez: bool = _game.corp.credits >= ice.data.cost
			box.add_child(UiTheme.text("Можете активировать лёд перед взломом.", 9, UiTheme.muted))
			box.add_child(_rail_button("Активировать · " + str(ice.data.cost) + "¤", func() -> void: _rez_ice(true), can_rez, UiTheme.orange, "" if can_rez else "Недостаточно кредитов."))
			box.add_child(_rail_button("Не активировать", func() -> void: _rez_ice(false), true, UiTheme.dim))
		elif _human_side == RUNNER:
			var approach_text := "Нет льда. Можно продолжить взлом." if ice == null else "Лёд впереди. Корпорация может активировать его."
			box.add_child(UiTheme.text(approach_text, 9, UiTheme.muted))
			box.add_child(_rail_button("Продолжить подход", _continue_approach, true, UiTheme.cyan))
			box.add_child(_rail_button("Отступить", _jack_out, true, UiTheme.dim))
	elif run.stage == GameEngine.RunStage.Encounter and _human_side == RUNNER:
		var ice_strength: int = (ice.data.strength + ice.advancements) if ice != null else 0
		box.add_child(UiTheme.text("Сила взломщика +" + str(run.boost) + " · сила льда: " + str(ice_strength), 9, UiTheme.muted))
		var abilities := _game.breaker_abilities()
		for ability in abilities:
			var applicable: bool = ability.is_boost or ability.ice_type == "ice" or (ice != null and ability.ice_type == _game.ice_type(ice))
			var not_broken: bool = ability.is_boost or ice == null or run.broken < _game.subroutine_count(ice)
			var enabled: bool = applicable and not_broken and _game.runner.credits >= ability.cost
			var reason := ""
			if not applicable:
				reason = "Программа не подходит к этому льду."
			elif not not_broken:
				reason = "Все подпрограммы уже сломаны."
			elif _game.runner.credits < ability.cost:
				reason = "Недостаточно кредитов."
			box.add_child(_rail_button(ability.label.to_upper(), func() -> void: _use_breaker_ability(ability), enabled, UiTheme.cyan if ability.is_boost else UiTheme.magenta, reason))
		if abilities.is_empty():
			box.add_child(UiTheme.wrapped("Нет взломщиков. Лёд нельзя сломать.", 9, UiTheme.red))
		box.add_child(_rail_button("Продолжить", _continue_run, true, UiTheme.cyan))
	elif _human_side != RUNNER:
		box.add_child(UiTheme.wrapped("Хакер действует. Дождитесь завершения взлома.", 9, UiTheme.dim))
	return panel

func _build_inspector_panel() -> Control:
	var card := _selected_card()
	var panel := UiTheme.glass(UiTheme.cyan, Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.26), 12)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 5)
	panel.add_child(UiTheme.padded(box, 11, 8, 11, 9))

	var head := HBoxContainer.new()
	head.add_theme_constant_override("separation", 6)
	box.add_child(head)
	head.add_child(UiTheme.overline("Инспектор", UiTheme.cyan))
	head.add_child(UiTheme.h_spacer())
	head.add_child(UiTheme.mini_button("✕", func() -> void: _select_card(card.uid), UiTheme.dim, true, "Снять выбор"))

	var visible := _is_visible_to_human(card)
	var preview_center := CenterContainer.new()
	box.add_child(preview_center)
	preview_center.add_child(CardWidget.build(card, not visible, false, 172, 216, true))

	var title := UiTheme.text(card.data.display_name if visible else "Скрытая карта", 12, UiTheme.ink if visible else UiTheme.dim, true, HORIZONTAL_ALIGNMENT_CENTER)
	title.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	box.add_child(title)

	var chips := HFlowContainer.new()
	chips.add_theme_constant_override("h_separation", 4)
	chips.add_theme_constant_override("v_separation", 4)
	box.add_child(chips)
	if visible:
		chips.add_child(UiTheme.chip(UiTheme.type_label(card.data.type), UiTheme.type_color(card.data), 8))
		chips.add_child(UiTheme.chip(UiTheme.faction_name(card.data.faction), UiTheme.faction_color(card.data), 8))
		if card.data.type == "ICE":
			chips.add_child(UiTheme.chip("Сила " + str(card.data.strength), UiTheme.cyan, 8))
		if card.data.is_agenda:
			chips.add_child(UiTheme.chip(str(card.data.agenda_points) + " AP", UiTheme.purple, 8))
		if card.data.type == "Program":
			chips.add_child(UiTheme.chip("MU " + str(card.data.memory_units), UiTheme.green, 8))
	chips.add_child(UiTheme.chip(_card_location(card), UiTheme.dim, 8))
	if card.advancements > 0:
		chips.add_child(UiTheme.chip("▶ " + str(card.advancements), UiTheme.purple, 8, true))
	if card.rezzed:
		chips.add_child(UiTheme.chip("Активировано", UiTheme.green, 8, true))

	var actions := VBoxContainer.new()
	actions.add_theme_constant_override("separation", 4)
	box.add_child(actions)
	_add_card_actions(actions, card)
	return panel

func _add_card_actions(actions: VBoxContainer, card: CardInstance) -> void:
	var visible := _is_visible_to_human(card)
	if not visible:
		actions.add_child(UiTheme.wrapped("Нельзя выбрать скрытую карту.", 9, UiTheme.dim))
		return

	var player := _game.s.get_player(_human_side)
	var in_hand := _human_hand().has(card)
	var type := card.data.type
	var installable := false
	if _human_side == RUNNER:
		installable = type == "Program" or type == "Hardware" or type == "Resource"
	else:
		installable = type == "Agenda" or type == "Asset" or type == "Upgrade" or type == "ICE"

	if in_hand:
		if type == "Event" or type == "Operation":
			var can_play := _my_turn() and player.clicks > 0 and player.credits >= card.data.cost
			actions.add_child(_rail_button("Сыграть · " + str(card.data.cost) + "¤", _play_selected, can_play, UiTheme.gold, _play_reason(card.data.cost, player)))
		elif installable:
			var can_install := _my_turn() and player.clicks > 0 and player.credits >= card.data.cost
			if _human_side == RUNNER and _game.runner.get_memory_used() + card.data.memory_units > _game.runner.get_memory_limit():
				can_install = false
			actions.add_child(_rail_button("Установить · " + str(card.data.cost) + "¤", _install_selected, can_install, UiTheme.green, _install_reason(card, player)))
			if _choosing_server_for_install:
				actions.add_child(_rail_button("Отмена выбора", _cancel_install, true, UiTheme.dim))
		else:
			actions.add_child(UiTheme.wrapped("Эту карту нельзя установить или сыграть.", 9, UiTheme.dim))
		return

	if _game.runner.installed.has(card):
		if card.data.code == "01044" or card.data.code == "01053":
			actions.add_child(_rail_button("Использовать · 1 клик", _use_ability_selected, _my_turn() and player.clicks > 0, UiTheme.green, "" if _my_turn() else "Сейчас не ваш ход."))
		else:
			actions.add_child(UiTheme.wrapped("Карта в риге.", 9, UiTheme.dim))
		return

	var in_server := false
	for srv in _game.corp.servers:
		if srv.ice.has(card) or srv.root.has(card):
			in_server = true
	if in_server and _human_side == CORP:
		var on_remote := false
		for srv in _game.corp.servers:
			if srv.is_remote and srv.root.has(card):
				on_remote = true
		if _game.can_advance(card) and on_remote:
			actions.add_child(_rail_button("Продвинуть · 1¤", _advance_selected, _my_turn() and player.clicks > 0 and player.credits >= 1, UiTheme.purple, _advance_reason(player)))
		if not card.rezzed:
			actions.add_child(_rail_button("Активировать · " + str(card.data.cost) + "¤", _rez_selected, _my_turn() and player.clicks > 0 and player.credits >= card.data.cost, UiTheme.orange, _rez_reason(card, player)))
		if card.data.code == "01108" and card.rezzed:
			actions.add_child(_rail_button("Использовать · 1 клик", _use_ability_selected, _my_turn() and player.clicks > 0, UiTheme.gold, "" if _my_turn() else "Сейчас не ваш ход."))
		return

	if _game.corp.scored.has(card) or _game.runner.scored.has(card):
		actions.add_child(UiTheme.text("Засчитанная агенда: " + str(card.data.agenda_points) + " очк.", 9, UiTheme.purple))
	elif _game.corp.discard.has(card) or _game.runner.discard.has(card):
		actions.add_child(UiTheme.text("Карта в архиве.", 9, UiTheme.dim))
	elif card.data.is_identity:
		actions.add_child(UiTheme.wrapped(UiTheme.plain(card.data.text_ru), 9, UiTheme.muted))

func _play_reason(cost: int, player: PlayerState) -> String:
	if not _my_turn():
		return "Сейчас не ваш ход."
	if player.clicks <= 0:
		return "Нет кликов."
	if player.credits < cost:
		return "Недостаточно кредитов."
	return ""

func _install_reason(card: CardInstance, player: PlayerState) -> String:
	if not _my_turn():
		return "Сейчас не ваш ход."
	if player.clicks <= 0:
		return "Нет кликов."
	if player.credits < card.data.cost:
		return "Недостаточно кредитов."
	if _human_side == RUNNER and _game.runner.get_memory_used() + card.data.memory_units > _game.runner.get_memory_limit():
		return "Недостаточно памяти (MU)."
	return ""

func _advance_reason(player: PlayerState) -> String:
	if not _my_turn():
		return "Сейчас не ваш ход."
	if player.clicks <= 0:
		return "Нет кликов."
	if player.credits < 1:
		return "Нужен 1 кредит."
	return ""

func _rez_reason(card: CardInstance, player: PlayerState) -> String:
	if not _my_turn():
		return "Сейчас не ваш ход."
	if player.clicks <= 0:
		return "Нет кликов."
	if player.credits < card.data.cost:
		return "Недостаточно кредитов."
	return ""

func _build_base_actions_panel() -> Control:
	var panel := UiTheme.glass(UiTheme.cyan, Color(UiTheme.cyan.r, UiTheme.cyan.g, UiTheme.cyan.b, 0.20), 12)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 5)
	panel.add_child(UiTheme.padded(box, 11, 8, 11, 9))

	var head := HBoxContainer.new()
	head.add_theme_constant_override("separation", 6)
	box.add_child(head)
	head.add_child(UiTheme.overline("Действия", UiTheme.cyan))
	head.add_child(UiTheme.h_spacer())
	head.add_child(UiTheme.chip("● " + str(_game.s.get_player(_human_side).clicks), UiTheme.cyan, 8, true))

	var reason := "" if _my_turn() else "Сейчас не ваш ход."
	box.add_child(UiTheme.action_button("¤", "Кредит", "+1 кредит · 1 клик", UiTheme.gold, func() -> void: _action(func() -> String: return _game.gain_credit(_human_side)), _my_turn(), reason))
	box.add_child(UiTheme.action_button("+", "Добор", "Карта · 1 клик", UiTheme.cyan, func() -> void: _action(func() -> String: return _game.draw(_human_side)), _my_turn(), reason))
	box.add_child(UiTheme.action_button("⌁", "Конец хода", "Передать ход · сброс до лимита", UiTheme.magenta, _end_turn, _my_turn(), reason))

	if _my_turn() and _human_side == CORP and not _choosing_server_for_install:
		box.add_child(UiTheme.text("Выберите карту в руке, затем сервер.", 8, UiTheme.dim))
	if _my_turn() and _human_side == RUNNER and _game.s.run == null:
		box.add_child(UiTheme.text("Выберите сервер для взлома.", 8, UiTheme.dim))
	return panel

func _build_log_peek() -> Control:
	var panel := UiTheme.panel(Color(0.025, 0.045, 0.070, 0.82), Color(UiTheme.line.r, UiTheme.line.g, UiTheme.line.b, 0.55), 10, 1, 4)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 3)
	panel.add_child(UiTheme.padded(box, 10, 6, 10, 8))

	var head := HBoxContainer.new()
	head.add_theme_constant_override("separation", 6)
	box.add_child(head)
	head.add_child(UiTheme.overline("Журнал", UiTheme.dim))
	head.add_child(UiTheme.h_spacer())
	head.add_child(UiTheme.mini_button("Все", _show_log_modal, UiTheme.dim))

	var log_arr := _game.s.log
	var start: int = max(0, log_arr.size() - 6)
	if start >= log_arr.size():
		box.add_child(UiTheme.text("Здесь появятся события.", 8, UiTheme.dim))
	for i in range(start, log_arr.size()):
		var line: String = log_arr[i]
		var color := UiTheme.muted
		if line.begins_with("!"):
			color = UiTheme.red
		elif line.begins_with("==="):
			color = UiTheme.gold
		elif line.contains("Хакер"):
			color = Color(UiTheme.green.r, UiTheme.green.g, UiTheme.green.b, 0.85)
		elif line.contains("Корпорация"):
			color = Color(UiTheme.orange.r, UiTheme.orange.g, UiTheme.orange.b, 0.85)
		var text_value := line
		if line.length() > 96:
			text_value = line.substr(0, 93) + "…"
		box.add_child(UiTheme.wrapped(text_value, 8, color))
	return panel

# ---------------------------------------------------------------- helpers

func _rail_button(text_value: String, action: Callable, enabled: bool, tint: Color, disabled_reason: String = "") -> Button:
	var button := UiTheme.button(text_value, action, Color(tint.r, tint.g, tint.b, 0.20), 10)
	button.custom_minimum_size = Vector2(0, 33)
	button.disabled = not enabled
	if disabled_reason.strip_edges() != "":
		button.tooltip_text = disabled_reason
	return button

func _rig_slot(title: String, hint: String, color: Color) -> Control:
	var panel := UiTheme.panel(Color(1, 1, 1, 0.016), Color(color.r, color.g, color.b, 0.13), 8, 1, 0)
	panel.custom_minimum_size = Vector2(176, 66)
	panel.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	var box := VBoxContainer.new()
	box.alignment = BoxContainer.AlignmentMode.ALIGNMENT_CENTER
	panel.add_child(UiTheme.padded(box, 12, 7, 12, 7))
	box.add_child(UiTheme.text(title, 9, Color(color.r, color.g, color.b, 0.75), true))
	box.add_child(UiTheme.text(hint, 8, UiTheme.dim))
	return panel

func _server_display_name(server: Server) -> String:
	match server.server_name:
		"HQ":
			return "HQ · Штаб"
		"R&D":
			return "R&D · Наука"
		"Archives":
			return "Архив"
		_:
			return "REMOTE " + server.server_name.replace("Remote ", "")

func _build_rules_content() -> Control:
	var content := VBoxContainer.new()
	content.add_theme_constant_override("separation", 7)
	content.add_child(UiTheme.text("Цель", 12, UiTheme.cyan, true))
	content.add_child(UiTheme.rich("Хакер достаёт карты, взламывает серверы и собирает [b]7 очков[/b]. Корпорация строит оборону и доводит свои агенды до [b]6 очков[/b].", 11, UiTheme.muted))
	content.add_child(UiTheme.h_divider())
	content.add_child(UiTheme.text("Клики и ход", 12, UiTheme.cyan, true))
	content.add_child(UiTheme.rich("В начале хода даются [b]4 клика[/b].\n● [b]Кредит[/b] — 1 клик, +1 кредит.\n● [b]Добор[/b] — 1 клик, карта.\n● [b]Установка[/b] — 1 клик + кредиты.\n● [b]Взлом[/b] — 1 клик.\n● [b]Продвижение[/b] — 1 клик + 1 кредит.\n● Конец хода — сброс до лимита руки.", 11, UiTheme.muted))
	content.add_child(UiTheme.h_divider())
	content.add_child(UiTheme.text("Взлом", 12, UiTheme.cyan, true))
	content.add_child(UiTheme.rich("[b]Сначала подход, затем встреча, затем доступ.[/b]\nКорпорация может активировать лёд. Подпрограммы ломаются взломщиками.\nДоступ к серверу позволяет украсть агенды или утилизировать карты.", 11, UiTheme.muted))
	content.add_child(UiTheme.h_divider())
	content.add_child(UiTheme.text("Лёд", 12, UiTheme.cyan, true))
	content.add_child(UiTheme.rich("Типы льда: barrier, code gate, sentry. Взломщики ломают подходящие подпрограммы.", 11, UiTheme.muted))
	content.add_child(UiTheme.h_divider())
	content.add_child(UiTheme.text("Агенды", 12, UiTheme.cyan, true))
	content.add_child(UiTheme.rich("Корпорация ставит агенды в удалённые серверы и продвигает их.", 11, UiTheme.muted))
	content.add_child(UiTheme.h_divider())
	content.add_child(UiTheme.text("Урон, тэги, MU", 12, UiTheme.cyan, true))
	content.add_child(UiTheme.rich("Урон сбрасывает карты из руки; пустая рука — поражение (flatline). Память ограничивает число программ.", 11, UiTheme.muted))
	content.add_child(UiTheme.h_divider())
	content.add_child(UiTheme.text("Токены", 12, UiTheme.cyan, true))
	var tokens := HFlowContainer.new()
	tokens.add_theme_constant_override("h_separation", 6)
	tokens.add_theme_constant_override("v_separation", 6)
	tokens.add_child(UiTheme.chip("¤ кредиты", UiTheme.gold, 9))
	tokens.add_child(UiTheme.chip("● клики", UiTheme.cyan, 9))
	tokens.add_child(UiTheme.chip("▶ подпрограммы", UiTheme.magenta, 9))
	tokens.add_child(UiTheme.chip("🗑 утилизация", UiTheme.orange, 9))
	tokens.add_child(UiTheme.chip("MU память", UiTheme.green, 9))
	tokens.add_child(UiTheme.chip("AP очки", UiTheme.purple, 9))
	content.add_child(tokens)
	return content

func _build_log_content() -> Control:
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 6)
	box.add_child(UiTheme.text("Записей: " + str(_game.s.log.size()) + " · ход " + str(_game.s.turn), 9, UiTheme.dim))

	var rich := RichTextLabel.new()
	rich.bbcode_enabled = true
	rich.scroll_active = true
	rich.fit_content = false
	rich.scroll_following = true
	rich.selection_enabled = true
	rich.size_flags_vertical = Control.SizeFlags.SIZE_EXPAND_FILL
	rich.size_flags_horizontal = Control.SizeFlags.SIZE_EXPAND_FILL
	rich.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	rich.add_theme_font_override("normal_font", UiTheme.font)
	rich.add_theme_font_override("bold_font", UiTheme.font_bold)
	rich.add_theme_font_size_override("normal_font_size", 11)
	rich.add_theme_font_size_override("bold_font_size", 11)
	rich.add_theme_color_override("default_color", UiTheme.muted)
	var sb := ""
	var log_arr := _game.s.log
	var start: int = max(0, log_arr.size() - 160)
	for i in range(start, log_arr.size()):
		var line: String = log_arr[i]
		var color := "#8aa4c0"
		if line.begins_with("!"):
			color = "#ff5d73"
		elif line.begins_with("==="):
			color = "#ffd166"
		elif line.contains("Хакер"):
			color = "#9fe8c9"
		elif line.contains("Корпорация"):
			color = "#ffb48a"
		sb += "[color=" + color + "]" + UiTheme.esc(line) + "[/color]\n"
	rich.text = sb if sb != "" else "Пустой журнал."
	box.add_child(rich)
	return box
