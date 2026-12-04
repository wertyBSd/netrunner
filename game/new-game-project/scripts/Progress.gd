class_name Progress
extends RefCounted

var unlocked: Array = []
var tutorial_completed: bool = false

const TUTORIAL_REWARDS: Array = ["02087", "02104", "02056", "05014"]

func load() -> void:
	unlocked = []
	tutorial_completed = false

func complete_tutorial() -> void:
	tutorial_completed = true
	for code in TUTORIAL_REWARDS:
		unlocked.append(code)

func unlock(code: String) -> void:
	unlocked.append(code)

func build() -> Array:
	var db: CardDb = CardDb.get_instance()
	var runner: Array = CoreDecks.new().runner_deck(db)
	var corp: Array = CoreDecks.new().corp_deck(db)
	for code in unlocked:
		var card: CardData = db.get_card(code)
		if card == null or card.is_identity:
			continue
		var replace_code: String = "01049"
		if card.side == "Runner":
			if card.type == "Event":
				replace_code = "01049"
			elif card.type == "Program":
				replace_code = "01051"
			elif card.type == "Hardware":
				replace_code = "01038"
			elif card.type == "Resource":
				replace_code = "01052"
		else:
			if card.type == "ICE":
				replace_code = "01111"
			elif card.type == "Agenda":
				replace_code = "01106"
			elif card.type == "Asset":
				replace_code = "01096"
			elif card.type == "Operation":
				replace_code = "01083"
			elif card.type == "Upgrade":
				replace_code = "01091"
		var replaced: bool = false
		var list: Array = runner
		for e in list:
			if str(e[0]) == code:
				replaced = true
		if not replaced:
			for i in range(list.size()):
				if str(list[i][0]) == replace_code and int(list[i][1]) > 1:
					list[i][1] = int(list[i][1]) - 1
					list.append([code, 1])
					replaced = true
					break
		if not replaced:
			var list2: Array = corp
			for e in list2:
				if str(e[0]) == code:
					replaced = true
			if not replaced:
				for i in range(list2.size()):
					if str(list2[i][0]) == replace_code and int(list2[i][1]) > 1:
						list2[i][1] = int(list2[i][1]) - 1
						list2.append([code, 1])
	return [runner, corp]
