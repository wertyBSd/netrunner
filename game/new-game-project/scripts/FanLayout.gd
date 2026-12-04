class_name FanLayout
extends Control

var card_width: float = CardWidget.BASE_WIDTH
var card_height: float = CardWidget.BASE_HEIGHT

var _cards: Array = []
var _bases: Dictionary = {}
var _tweens: Dictionary = {}
var _hovered: Control = null
var _selected: Control = null

func _ready() -> void:
	mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	clip_contents = false
	resized.connect(layout)

func add_card(card: Control) -> void:
	card.size = Vector2(card_width, card_height)
	_cards.append(card)
	add_child(card)

func layout() -> void:
	if _cards.is_empty():
		return
	var width: float = max(size.x, 320.0)
	var base_y: float = max(0.0, size.y - card_height - 2.0)
	var spacing: float = 0.0
	if _cards.size() > 1:
		spacing = min(card_width * 0.92, (width - card_width - 12.0) / (_cards.size() - 1))
	var max_rot: float = min(9.0, 2.8 * (_cards.size() - 1))
	var mid: float = (_cards.size() - 1) / 2.0

	for i in range(_cards.size()):
		var card: Control = _cards[i]
		var t: float = 0.0 if _cards.size() <= 1 else (i - mid) / max(1.0, mid)
		var x: float = width / 2.0 + (i - mid) * spacing - card_width / 2.0
		var y: float = base_y + absf(t) * 7.0
		var rot: float = deg_to_rad(t * max_rot)
		_bases[card] = {"pos": Vector2(x, y), "rot": rot, "z": i}
		card.pivot_offset = Vector2(card_width / 2.0, card_height)
		_apply(card, card == _hovered, card == _selected and card != _hovered, true)

func set_selected(card: Control) -> void:
	var old := _selected
	_selected = card
	if old != null and old != card:
		_apply(old, false, false, false)
	if card != null:
		_apply(card, card == _hovered, true, false)

func set_hover(card: Control, hovered: bool) -> void:
	if hovered:
		_hovered = card
	elif _hovered == card:
		_hovered = null
	_apply(card, hovered, card == _selected, false)

func _apply(card: Control, hovered: bool, selected: bool, instant: bool) -> void:
	if not _bases.has(card):
		return
	var base: Dictionary = _bases[card]
	var pos: Vector2 = base["pos"]
	var rot: float = base["rot"]
	var scale: float = 1.0
	var z: int = base["z"]
	if selected:
		pos += Vector2(0, -13)
		rot = 0
		scale = 1.025
		z = 60 + base["z"]
	if hovered:
		pos += Vector2(0, -24)
		rot = 0
		scale = 1.06
		z = 120 + base["z"]

	card.z_index = z
	if instant:
		if _tweens.has(card):
			var running: Tween = _tweens[card]
			running.kill()
			_tweens.erase(card)
		card.position = pos
		card.rotation = rot
		card.scale = Vector2(scale, scale)
		return

	if _tweens.has(card):
		var old_tween: Tween = _tweens[card]
		old_tween.kill()
	var tween: Tween = create_tween().set_parallel()
	tween.set_trans(Tween.TransitionType.TRANS_CUBIC).set_ease(Tween.EaseType.EASE_OUT)
	tween.tween_property(card, "position", pos, 0.15)
	tween.tween_property(card, "rotation", rot, 0.15)
	tween.tween_property(card, "scale", Vector2(scale, scale), 0.15)
	_tweens[card] = tween
