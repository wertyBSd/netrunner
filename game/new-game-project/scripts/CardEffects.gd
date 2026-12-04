class_name CardEffects
extends RefCounted

static func on_play(game: GameEngine, card: CardInstance, side: int) -> void:
	if side == 1 and game.corp.identity != null and game.corp.identity.data != null and game.corp.identity.data.code == "01093" and card.data.subtype.to_lower().contains("transaction"):
		game.gain_credits(1, 1)

	if card.data.code == "01050":
		game.gain_credits(0, 9)
	elif card.data.code == "01019":
		game.gain_credits(0, 3)
	elif card.data.code == "01049":
		game.gain_credits(0, 2)
	elif card.data.code == "01034":
		game.draw_many(0, 3)
	elif card.data.code == "01035":
		game.set_install_discount(3)
	elif card.data.code == "01036":
		game.start_run_from_event("R&D", 2)
	elif card.data.code == "01002":
		game.move_to_hand_from_discard(0, "01034")

	elif card.data.code == "01110":
		game.gain_credits(1, 9)
	elif card.data.code == "01098":
		game.gain_credits(1, 3)
	elif card.data.code == "01083":
		game.draw_many(1, 3)
	elif card.data.code == "01059":
		game.add_clicks(1, 2)
	elif card.data.code == "01100":
		var targets: Array = []
		for srv in game.s.corp.servers:
			for c in srv.root:
				if game.can_advance(c):
					targets.append(c)
		var limited: Array = []
		for t in targets:
			if limited.size() >= 2:
				break
			limited.append(t)
		for target in limited:
			target.advancements += 1
		if limited.size() > 0:
			game.add_log("Груз из Кагуа: +1 маркер на " + str(limited.size()) + " карт.")
	elif card.data.code == "01058":
		game.move_to_hand_from_discard(1, "01110")
	elif card.data.code == "01072":
		if game.s.runner_made_run_last_turn:
			game.apply_damage(0, 1, "net", "Neural EMP")
		else:
			game.add_log("Neural EMP: хакер не делал взлом в прошлом ходу.")
	elif card.data.code == "01099":
		if game.s.runner.tags > 0:
			game.apply_damage(0, 4, "meat", "Выжженная земля")
		else:
			game.add_log("Выжженная земля: хакер не помечен, эффект не сработал.")
	elif card.data.code == "01086":
		if game.do_trace(3):
			game.give_tag(0, 1, "SEA Source")
	elif card.data.code == "01084":
		if game.s.runner.tags > 0:
			game.add_log("Закрытые счета: хакер потерял " + str(game.s.runner.credits) + " кредитов.")
			game.s.runner.credits = 0
	else:
		if not card.data.text_en.is_empty():
			game.add_log("«" + card.data.display_name + "»: эффект не реализован, карта разыграна.")

static func on_install(game: GameEngine, card: CardInstance, side: int) -> void:
	if card.data.code == "01053" or card.data.code == "01056":
		card.hosted_counters = 12
	elif card.data.code == "01108":
		card.hosted_counters = 3
	elif card.data.code == "01001":
		if game.s.corp.deck.size() > 0:
			var top = game.s.corp.deck[0]
			game.s.corp.deck.remove_at(0)
			game.s.corp.discard.append(top)
			game.add_log("Нойз: верхняя карта R&D отправлена в архив.")

static func on_rez(game: GameEngine, card: CardInstance) -> void:
	if card.data.code == "01092":
		game.add_log("Район СанСан: агенды в этом сервере требуют на 1 маркер меньше.")

static func on_score(game: GameEngine, card: CardInstance) -> void:
	if card.data.code == "01081":
		game.add_astro_token()
	elif card.data.code == "01082":
		game.give_tag(0, 2, "Экстренные новости")
	elif card.data.code == "01094":
		game.gain_credits(1, 7)
		game.s.corp.bad_publicity += 1
	elif card.data.code == "01095":
		game.give_tag(0, 1, "Награда за голову")
	elif card.data.code == "01055":
		game.gain_credits(1, 3)
	elif card.data.code == "01106":
		game.gain_credits(1, 3)
	if game.s.corp.identity != null and game.s.corp.identity.data != null and game.s.corp.identity.data.code == "01067":
		game.apply_damage(0, 1, "net", "Джинтэки: агенда засчитана")

static func on_steal(game: GameEngine, card: CardInstance) -> void:
	if game.s.corp.identity != null and game.s.corp.identity.data != null and game.s.corp.identity.data.code == "01067":
		game.apply_damage(0, 1, "net", "Джинтэки: агенда украдена")
	if card.data.code == "01081":
		game.add_log("Украден АстроСкрипт — маркеры корпорации не увеличиваются.")

static func on_access(game: GameEngine, card: CardInstance, server: Server, run: RunState) -> bool:
	if card.data.code == "01069":
		if game.s.corp.credits >= 1 and card.advancements > 0:
			game.s.corp.credits -= 1
			game.apply_damage(0, card.advancements * 2, "net", "Проект Майский жук")
			return true
	elif card.data.code == "01070":
		if game.s.corp.credits >= 4 and server.server_name != "Archives":
			game.s.corp.credits -= 4
			game.apply_damage(0, 3, "net", "Ловушка!")
			game.give_tag(0, 1, "Ловушка!")
			return true
	elif card.data.code == "01087":
		if card.advancements > 0:
			game.give_tag(0, card.advancements, "Призрачный отдел")
			return true
	elif card.data.code == "01057":
		if game.s.corp.credits >= 2 and card.advancements > 0:
			game.s.corp.credits -= 2
			var victim: CardInstance = null
			for c in game.s.runner.installed:
				if c.data.type == "Program":
					victim = c
					break
			if victim != null:
				var victim_index: int = game.s.runner.installed.find(victim)
				if victim_index >= 0:
					game.s.runner.installed.remove_at(victim_index)
				game.s.runner.discard.append(victim)
				game.add_log("Агрессивный секретарь: утилизирована «" + victim.data.display_name + "».")
			return true
	return false
