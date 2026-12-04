class_name CoreDecks
extends RefCounted

func runner_deck(db: CardDb) -> Array:
	return _filtered([
		["01033", 1], ["01034", 3], ["01035", 2], ["01036", 3],
		["01038", 2], ["01040", 2], ["01041", 1], ["01042", 2],
		["01043", 3], ["01044", 2], ["01045", 2], ["01046", 2],
		["01047", 1], ["01048", 2], ["01049", 3], ["01050", 3],
		["01051", 3], ["01052", 2], ["01053", 3], ["01019", 3],
	], db)

func corp_deck(db: CardDb) -> Array:
	return _filtered([
		["01093", 1], ["01094", 3], ["01095", 2], ["01106", 3],
		["01107", 3], ["01103", 3], ["01113", 3], ["01111", 3],
		["01112", 2], ["01104", 2], ["01102", 1], ["01109", 2],
		["01108", 2], ["01096", 1], ["01110", 3], ["01098", 3],
		["01100", 2], ["01105", 1], ["01091", 2], ["01092", 1],
		["01083", 2],
	], db)

func _filtered(entries: Array, db: CardDb) -> Array:
	var result: Array = []
	for e in entries:
		var code: String = str(e[0])
		var count: int = int(e[1])
		if not db.has_card(code):
			continue
		result.append([code, count])
	return result
