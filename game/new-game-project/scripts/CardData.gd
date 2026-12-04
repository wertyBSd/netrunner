class_name CardData
extends RefCounted

var code: String = ""
var title: String = ""
var title_ru: String = ""
var text_ru: String = ""
var text_en: String = ""
var side: String = ""
var faction: String = ""
var type: String = ""
var subtype: String = ""
var cost: int = 0
var strength: int = 0
var trash: int = -1
var agenda_points: int = 0
var advancement_cost: int = 0
var memory_units: int = 0
var influence: int = 0
var uniqueness: bool = false
var base_link: int = 0
var influence_limit: int = 0
var minimum_deck_size: int = 0
var quantity: int = 0
var set_code: String = ""
var set_name: String = ""
var number: int = 0
var progress: float = 0.0

var is_agenda: bool = false
var is_ice: bool = false
var is_identity: bool = false
var display_name: String = ""

func _init() -> void:
	_refresh()

func _refresh() -> void:
	is_agenda = type == "Agenda"
	is_ice = type == "ICE"
	is_identity = type == "Identity"
	var t_ru := title_ru.strip_edges()
	display_name = t_ru if t_ru.length() > 0 else title

static func _camel(key: String) -> String:
	var out := ""
	var cap := false
	for i in range(key.length()):
		var ch: String = key.substr(i, 1)
		if ch == "_":
			cap = true
			continue
		out += ch.to_upper() if cap else ch
		cap = false
	return out

static func _dict_get(d: Dictionary, key: String, default_value: Variant = null) -> Variant:
	if d.has(key):
		return d[key]
	var camel := _camel(key)
	if d.has(camel):
		return d[camel]
	return default_value

static func load_all() -> Array:
	var file := FileAccess.open("res://data/cards.json", FileAccess.ModeFlags.READ)
	if file == null:
		push_error("Cannot open res://data/cards.json. Run build_game_data.py first.")
		return []
	var parsed = JSON.parse_string(file.get_as_text())
	if parsed == null or typeof(parsed) != TYPE_ARRAY:
		push_error("Cannot parse res://data/cards.json")
		return []
	var result: Array = []
	for entry in parsed:
		var d: Dictionary = entry
		var card := CardData.new()
		card.code = str(_dict_get(d, "code", ""))
		card.title = str(_dict_get(d, "title", ""))
		card.title_ru = str(_dict_get(d, "title_ru", ""))
		card.text_ru = str(_dict_get(d, "text_ru", ""))
		card.text_en = str(_dict_get(d, "text_en", ""))
		card.side = str(_dict_get(d, "side", ""))
		card.faction = str(_dict_get(d, "faction", ""))
		card.type = str(_dict_get(d, "type", ""))
		card.subtype = str(_dict_get(d, "subtype", ""))
		card.cost = int(_dict_get(d, "cost", 0))
		card.strength = int(_dict_get(d, "strength", 0))
		card.trash = int(_dict_get(d, "trash", -1))
		card.agenda_points = int(_dict_get(d, "agenda_points", _dict_get(d, "agendaPoints", 0)))
		card.advancement_cost = int(_dict_get(d, "advancement_cost", _dict_get(d, "advancementCost", 0)))
		card.memory_units = int(_dict_get(d, "memory_units", _dict_get(d, "memoryUnits", 0)))
		card.influence = int(_dict_get(d, "influence", 0))
		card.uniqueness = bool(_dict_get(d, "uniqueness", false))
		card.base_link = int(_dict_get(d, "base_link", _dict_get(d, "baseLink", 0)))
		card.influence_limit = int(_dict_get(d, "influence_limit", _dict_get(d, "influenceLimit", 0)))
		card.minimum_deck_size = int(_dict_get(d, "minimum_deck_size", _dict_get(d, "minimumDeckSize", 0)))
		card.quantity = int(_dict_get(d, "quantity", 0))
		card.set_code = str(_dict_get(d, "set_code", _dict_get(d, "setCode", "")))
		card.set_name = str(_dict_get(d, "set_name", _dict_get(d, "setName", "")))
		card.number = int(_dict_get(d, "number", 0))
		card.progress = float(_dict_get(d, "progress", 0.0))
		card._refresh()
		result.append(card)
	return result
