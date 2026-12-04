class_name CardStack
extends Control

var horizontal: bool = false
var card_width: float = 68
var card_height: float = 86
var step: float = 26

var _cards: Array = []

func _ready() -> void:
	mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	resized.connect(_layout)

func configure(cards: Array, p_card_width: float, p_card_height: float, p_step: float, p_horizontal: bool = false) -> void:
	for old in _cards:
		remove_child(old)
		old.queue_free()
	_cards.clear()

	horizontal = p_horizontal
	card_width = p_card_width
	card_height = p_card_height
	step = p_step
	for card in cards:
		card.size = Vector2(card_width, card_height)
		_cards.append(card)
		add_child(card)

	var count: int = max(0, _cards.size() - 1)
	if horizontal:
		custom_minimum_size = Vector2(card_width + step * count, card_height)
	else:
		custom_minimum_size = Vector2(card_width, card_height + step * count)
	_layout()

func _layout() -> void:
	if _cards.is_empty():
		return
	var width: float = max(size.x, custom_minimum_size.x)
	var height: float = max(size.y, custom_minimum_size.y)
	var count: int = _cards.size() - 1
	for i in range(_cards.size()):
		var card: Control = _cards[i]
		card.size = Vector2(card_width, card_height)
		card.pivot_offset = Vector2(card_width / 2.0, card_height / 2.0)
		if horizontal:
			var total := card_width + step * count
			card.position = Vector2((width - total) / 2.0 + i * step, (height - card_height) / 2.0)
		else:
			var total_v := card_height + step * count
			card.position = Vector2((width - card_width) / 2.0, (height - total_v) / 2.0 + i * step)
		card.z_index = i
