class_name CardDb
extends RefCounted

static var _instance: CardDb = null

static func get_instance() -> CardDb:
	if _instance == null:
		_instance = CardDb.new()
	return _instance

var all_cards: Array = []
var core_cards: Array = []
var _by_code: Dictionary = {}

func _init() -> void:
	var cards := CardData.load_all()
	all_cards = cards
	var core: Array = []
	for c in cards:
		_by_code[c.code] = c
		if c.set_code == "core":
			core.append(c)
	core_cards = core

func get_card(code: String) -> CardData:
	return _by_code.get(code, null)

func has_card(code: String) -> bool:
	return _by_code.has(code)

func build_deck(entries: Array) -> Array:
	var deck: Array = []
	for e in entries:
		var code: String = str(e[0])
		var count: int = int(e[1])
		var card: CardData = get_card(code)
		if card == null:
			continue
		for i in range(count):
			deck.append(CardInstance.create(card))
	return deck
