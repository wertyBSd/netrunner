class_name GameEngine
extends RefCounted

signal changed

enum Side { Runner, Corp }
enum GameMode { Free, Tutorial, Story }
enum RunStage { None, Approach, Encounter, Access, Finished }

var s: GameState = GameState.new()
var runner: PlayerState = null
var corp: PlayerState = null

var _install_discount: int = 0
var _used_free_install: bool = false
var _used_corp_install_bonus: bool = false
var _net_shield_used: bool = false

func _init() -> void:
	s = GameState.new()
	runner = s.runner
	corp = s.corp

func get_current_player() -> PlayerState:
	return s.get_player(s.current)

func is_human_turn(human_side: int) -> bool:
	return s.current == human_side and s.winner < 0 and s.run == null

func start(mode: int, runner_deck: Array, corp_deck: Array, runner_identity: String = "", corp_identity: String = "") -> void:
	s = GameState.new()
	runner = s.runner
	corp = s.corp
	_install_discount = 0
	_used_free_install = false
	_used_corp_install_bonus = false
	_net_shield_used = false

	_setup_player(runner, runner_deck, runner_identity)
	_setup_player(corp, corp_deck, corp_identity)
	corp.servers.append(Server.new("HQ"))
	corp.servers.append(Server.new("R&D"))
	corp.servers.append(Server.new("Archives"))

	for i in range(5):
		_draw_raw(runner)
		_draw_raw(corp)

	add_log("Игра началась. Хакер: " + runner.player_name + ". Корпорация: " + corp.player_name + ".")

	_begin_turn(0)

func _setup_player(player: PlayerState, deck_entries: Array, identity_code: String) -> void:
	var cards: Array = CardDb.get_instance().build_deck(deck_entries)
	var identity: CardInstance = null
	if identity_code != "":
		identity = CardInstance.from_code(identity_code)
		var rest: Array = []
		for c in cards:
			if c.data.code != identity_code:
				rest.append(c)
		cards = rest
	player.identity = identity
	player.player_name = identity.data.display_name if identity != null and identity.data != null else ""
	var deck_cards: Array = []
	for c in cards:
		if not c.data.is_identity:
			deck_cards.append(c)
	player.deck = deck_cards
	_shuffle(deck_cards)

func set_current_turn(side: int) -> void:
	s.current = side
	s.run = null
	s.winner = -1
	s.get_player(side).clicks = 4
	s.get_player(1 - side).clicks = 0
	_changed()

func get_server(name: String) -> Server:
	for srv in s.corp.servers:
		if srv.server_name == name:
			return srv
	return null

func add_log(message: String) -> void:
	s.log.append("[%d] %s" % [s.turn, message])
	if s.log.size() > 250:
		s.log.remove_at(0)

func _changed() -> void:
	changed.emit()

func _array_remove(arr: Array, value: Variant) -> void:
	var idx: int = arr.find(value)
	if idx >= 0:
		arr.remove_at(idx)

func _shuffle(list: Array) -> void:
	var i: int = list.size() - 1
	while i > 0:
		var j: int = randi() % (i + 1)
		var tmp = list[i]
		list[i] = list[j]
		list[j] = tmp
		i -= 1

func _draw_raw(player: PlayerState) -> void:
	if player.deck.size() == 0:
		if player.side == 0:
			apply_damage(0, 1, "net", "Пустой стек: 1 net damage")
		else:
			add_log("У корпорации закончилась колода R&D.")
		return
	var card = player.deck[0]
	player.deck.remove_at(0)
	player.hand.append(card)

func _begin_turn(side: int) -> void:
	var player: PlayerState = s.get_player(side)
	player.clicks = 4
	_install_discount = 0
	_used_free_install = false
	_used_corp_install_bonus = false
	_net_shield_used = false
	s.current = side
	_draw_raw(player)
	var assets: Array = []
	for c in corp.installed:
		if c.rezzed and (c.data.code == "01109" or c.data.code == "01056"):
			assets.append(c)
	for srv in corp.servers:
		for c in srv.root:
			if c.rezzed and (c.data.code == "01109" or c.data.code == "01056"):
				assets.append(c)
	for asset in assets:
		var amount: int = 3 if asset.data.code == "01056" else 1
		corp.credits += amount
		add_log("«" + asset.data.display_name + "»: +" + str(amount) + " кредитов в начале хода.")
	if side == 0:
		player.credits += 1 + player.bad_publicity
		add_log("Ход хакера: +1 кредит, добор 1 карты.")
	else:
		add_log("Ход корпорации: добор 1 карты.")

func end_turn(side: int) -> String:
	if s.winner >= 0:
		return "Игра завершена."
	if s.current != side:
		return "Сейчас не ваш ход."
	if s.run != null:
		return "Сначала завершите взлом."

	s.runner_made_run_last_turn = (side == 0)
	var player: PlayerState = s.get_player(side)
	var excess: int = max(0, player.hand.size() - player.max_hand_size)
	var discarded: int = 0
	while excess > 0:
		var index: int = -1
		for i in range(player.hand.size()):
			if not player.hand[i].data.is_agenda:
				index = i
				break
		if index < 0:
			break
		var card = player.hand[index]
		player.hand.remove_at(index)
		player.discard.append(card)
		discarded += 1
	if discarded > 0:
		add_log(player.player_name + ": сброс " + str(discarded) + " карт до лимита руки.")

	s.runner_made_run_last_turn = (side == 0)
	s.runner_made_successful_run_last_turn = false
	if side == 1:
		s.turn += 1
	_begin_turn(1 - side)
	_changed()
	return ""

func gain_credit(side: int) -> String:
	var error: String = check_action(side)
	if error != "":
		return error
	var player: PlayerState = s.get_player(side)
	player.clicks -= 1
	player.credits += 1
	add_log(player.player_name + ": +1 кредит (клик).")
	_changed()
	return ""

func gain_credits(side: int, amount: int) -> void:
	var player: PlayerState = s.get_player(side)
	player.credits += amount
	add_log(player.player_name + ": +" + str(amount) + " кредитов.")
	_changed()

func draw(side: int) -> String:
	var error: String = check_action(side)
	if error != "":
		return error
	var player: PlayerState = s.get_player(side)
	player.clicks -= 1
	_draw_raw(player)
	add_log(player.player_name + ": добор карты (клик).")
	_changed()
	return ""

func check_action(side: int) -> String:
	if s.winner >= 0:
		return "Игра завершена."
	if s.current != side:
		return "Сейчас не ваш ход."
	if s.run != null:
		return "Сначала завершите взлом."
	if s.get_player(side).clicks <= 0:
		return "Нет кликов."
	return ""

func install(side: int, uid: String, server_name: String = "") -> String:
	var error: String = check_action(side)
	if error != "":
		return error
	var player: PlayerState = s.get_player(side)
	var card: CardInstance = null
	for c in player.hand:
		if c.uid == uid:
			card = c
			break
	if card == null:
		return "Карты нет в руке."
	var type: String = card.data.type
	var runner_card: bool = type == "Program" or type == "Hardware" or type == "Resource"
	var corp_card: bool = type == "Agenda" or type == "Asset" or type == "Upgrade" or type == "ICE"
	if side == 0 and not runner_card:
		return "Хакер не может установить эту карту."
	if side == 1 and not corp_card:
		return "Корпорация не может установить эту карту."

	var cost: int = max(0, card.data.cost - _install_discount)
	if side == 0 and runner.identity != null and runner.identity.data != null and runner.identity.data.code == "01033" and not _used_free_install and (type == "Program" or type == "Hardware"):
		cost = max(0, cost - 1)
		_used_free_install = true
	if player.credits < cost:
		return "Недостаточно кредитов."
	if side == 0 and player.get_memory_used() + card.data.memory_units > player.get_memory_limit():
		return "Недостаточно памяти (MU)."

	var server: Server = null
	if side == 1:
		if type == "ICE":
			for srv in s.corp.servers:
				if srv.server_name == server_name:
					server = srv
			if server == null:
				return "Выберите сервер для льда."
		else:
			if server_name == "" or server_name == "New":
				var index: int = s.corp.servers.size() - 2
				server = Server.new("Remote " + str(index))
				s.corp.servers.append(server)
			else:
				for srv in s.corp.servers:
					if srv.server_name == server_name and srv.is_remote:
						server = srv
				if server == null:
					return "Агенды и активы ставятся только в удалённый сервер."

	player.clicks -= 1
	player.credits -= cost
	_install_discount = 0
	_array_remove(player.hand, card)
	card.installed = true
	if side == 0:
		player.installed.append(card)
	else:
		if type == "ICE":
			server.ice.append(card)
		else:
			server.root.append(card)

	if side == 0:
		add_log(player.player_name + ": установил «" + card.data.display_name + "» за " + str(cost) + " кредитов.")
	else:
		add_log("Корпорация установила карту в " + server.server_name + ".")
	if side == 1 and corp.identity != null and corp.identity.data != null and corp.identity.data.code == "01054" and not _used_corp_install_bonus:
		_used_corp_install_bonus = true
		corp.credits += 1
		add_log("Хаас-Биороид: +1 кредит за первую установку в ходу.")
	CardEffects.on_install(self, card, side)
	check_win()
	_changed()
	return ""

func advance(side: int, uid: String) -> String:
	var error: String = check_action(side)
	if error != "":
		return error
	if side != 1:
		return "Только корпорация продвигает карты."
	var card: CardInstance = null
	for srv in s.corp.servers:
		if srv.is_remote:
			for c in srv.root:
				if c.uid == uid:
					card = c
	if card == null:
		return "Карты нет в удалённом сервере."
	if not can_advance(card):
		return "Эта карта не может быть продвинута."
	if corp.credits < 1:
		return "Недостаточно кредитов."
	corp.clicks -= 1
	corp.credits -= 1
	card.advancements += 1
	var advance_server: Server = null
	for srv in s.corp.servers:
		if srv.root.has(card):
			advance_server = srv
			break
	add_log("Корпорация продвинула карту в " + str(advance_server.server_name if advance_server != null else "сервере") + " (+1 маркер).")
	if card.data.is_agenda and card.advancements >= effective_advancement_cost(card):
		score_agenda(card)
	_changed()
	return ""

func can_advance(card: CardInstance) -> bool:
	return card.data.is_agenda or card.data.code == "01056" or card.data.code == "01069" or card.data.code == "01057" or card.data.code == "01103" or card.data.code == "01108"

func effective_advancement_cost(card: CardInstance) -> int:
	var cost: int = card.data.advancement_cost
	if card.data.is_agenda:
		cost = cost - corp.astro_tokens
	var server: Server = null
	for srv in s.corp.servers:
		if srv.root.has(card):
			server = srv
			break
	if server != null:
		for c in server.root:
			if c.data.code == "01092" and c.rezzed:
				cost -= 1
	return max(1, cost)

func score_agenda(card: CardInstance) -> void:
	var server: Server = null
	for srv in s.corp.servers:
		if srv.root.has(card):
			server = srv
			break
	if server != null:
		_array_remove(server.root, card)
	corp.scored.append(card)
	corp.score += card.data.agenda_points
	add_log("Корпорация засчитала «" + card.data.display_name + "»: +" + str(card.data.agenda_points) + " очка.")
	CardEffects.on_score(self, card)
	check_win()

func play(side: int, uid: String) -> String:
	var error: String = check_action(side)
	if error != "":
		return error
	var player: PlayerState = s.get_player(side)
	var card: CardInstance = null
	for c in player.hand:
		if c.uid == uid:
			card = c
			break
	if card == null:
		return "Карты нет в руке."
	if card.data.type != "Event" and card.data.type != "Operation":
		return "Эта карта не играется как событие."
	if player.credits < card.data.cost:
		return "Недостаточно кредитов."
	player.clicks -= 1
	player.credits -= card.data.cost
	_array_remove(player.hand, card)
	player.discard.append(card)
	add_log(player.player_name + ": сыграл «" + card.data.display_name + "».")
	CardEffects.on_play(self, card, side)
	check_win()
	_changed()
	return ""

func rez(side: int, uid: String) -> String:
	var error: String = check_action(side)
	if error != "":
		return error
	if side != 1:
		return "Только корпорация активирует карты."
	var card: CardInstance = null
	for srv in s.corp.servers:
		for c in srv.ice:
			if c.uid == uid:
				card = c
		for c in srv.root:
			if c.uid == uid:
				card = c
	if card == null:
		return "Карты нет на столе."
	if card.rezzed:
		return "Карта уже активирована."
	if corp.credits < card.data.cost:
		return "Недостаточно кредитов на активацию."
	corp.clicks -= 1
	corp.credits -= card.data.cost
	card.rezzed = true
	add_log("Корпорация активировала «" + card.data.display_name + "» за " + str(card.data.cost) + " кредитов.")
	CardEffects.on_rez(self, card)
	_changed()
	return ""

func trash_installed(side: int, uid: String) -> String:
	if s.winner >= 0:
		return "Игра завершена."
	if side != 0:
		return "Только хакер утилизирует чужие карты."
	var card: CardInstance = null
	for srv in s.corp.servers:
		for c in srv.ice:
			if c.uid == uid:
				card = c
		for c in srv.root:
			if c.uid == uid:
				card = c
	if card == null:
		return "Карты нет на столе."
	for srv in s.corp.servers:
		if srv.ice.has(card):
			_array_remove(srv.ice, card)
		elif srv.root.has(card):
			_array_remove(srv.root, card)
	corp.discard.append(card)
	add_log("Хакер утилизировал «" + card.data.display_name + "».")
	_changed()
	return ""

func start_run(side: int, server_name: String) -> String:
	var error: String = check_action(side)
	if error != "":
		return error
	if side != 0:
		return "Взломы делает только хакер."
	var server: Server = get_server(server_name)
	runner.clicks -= 1
	s.runner_made_run_last_turn = true
	s.run = RunState.new(server, server.ice.size() - 1)
	add_log("Хакер начал взлом сервера " + server.server_name + ".")
	if s.run.get_ice_card() == null:
		access(server)
		_changed()
	return ""

func start_run_from_event(server_name: String, extra_access: int = 0) -> String:
	var server: Server = get_server(server_name)
	s.runner_made_run_last_turn = true
	var run: RunState = RunState.new(server, server.ice.size() - 1)
	run.extra_access = extra_access
	s.run = run
	add_log("Событие: взлом сервера " + server.server_name + ".")
	if s.run.get_ice_card() == null:
		access(server)
		_changed()
	return ""

func use_click_ability(side: int, uid: String) -> String:
	var error: String = check_action(side)
	if error != "":
		return error
	var player: PlayerState = s.get_player(side)
	var card: CardInstance = null
	for c in player.installed:
		if c.uid == uid:
			card = c
			break
	if card == null and side == 1:
		for srv in s.corp.servers:
			for c in srv.root:
				if c.uid == uid:
					card = c
	if card == null:
		return "Карты нет на столе."
	if card.data.code == "01044":
		player.clicks -= 1
		gain_credits(0, 2)
	elif card.data.code == "01053":
		if card.hosted_counters <= 0:
			return "На карте нет кредитов."
		player.clicks -= 1
		card.hosted_counters -= 2
		gain_credits(0, min(2, card.hosted_counters + 2))
	elif card.data.code == "01108":
		if card.hosted_counters <= 0:
			return "Карта уже использована."
		player.clicks -= 1
		card.hosted_counters -= 1
		add_log("Melinite Mining Corp.: осталось кликов " + str(card.hosted_counters) + ".")
		if card.hosted_counters == 0:
			gain_credits(1, 7)
	else:
		return "У этой карты нет способности за клик."
	_changed()
	return ""

func jack_out(side: int) -> String:
	if s.run == null or s.current != side:
		return "Нельзя уйти из этого взлома."
	if s.run.stage != RunStage.Approach:
		return "После встречи с льдом уйти нельзя."
	s.run.jacked_out = true
	add_log("Хакер прервал взлом.")
	s.run = null
	_changed()
	return ""

func approach(side: int, rez: bool) -> String:
	var run: RunState = s.run
	if run == null or s.current != side:
		return "Нет активного взлома."
	if run.stage != RunStage.Approach:
		return "Не сейчас."
	if run.ice_index < 0:
		access(run.server)
		_changed()
		return ""
	var ice: CardInstance = run.get_ice_card()
	if ice != null and (ice.rezzed or (rez and corp.credits >= ice.data.cost)):
		if not ice.rezzed:
			corp.credits -= ice.data.cost
			ice.rezzed = true
			add_log("Корпорация активировала «" + ice.data.display_name + "».")
		run.stage = RunStage.Encounter
		run.broken = 0
		run.boost = 0
		add_log("Встреча с льдом «" + ice.data.display_name + "» (сила " + str(ice.data.strength + ice.advancements) + ").")
	else:
		if not ice.rezzed:
			add_log("Лёд «" + ice.data.display_name + "» не активирован — взлом продолжается.")
		run.ice_index -= 1
		if run.ice_index < 0:
			access(run.server)
	_changed()
	return ""

func ice_type(ice: CardInstance) -> String:
	var sub: String = ice.data.subtype.to_lower()
	if sub.contains("barrier"):
		return "barrier"
	if sub.contains("sentry"):
		return "sentry"
	if sub.contains("code gate"):
		return "code gate"
	if sub.contains("tracer"):
		return "tracer"
	return "ice"

func subroutine_count(ice: CardInstance) -> int:
	var text: String = ice.data.text_en + "\n" + ice.data.text_ru
	var parts: Array = text.split("[Subroutine]")
	return max(1, parts.size() - 1)

func breaker_abilities() -> Array:
	var result: Array = []
	for card in runner.installed:
		if card.data.type != "Program":
			continue
		var lines: Array = (card.data.text_en + "\n" + card.data.text_ru).split("\n")
		for raw in lines:
			var line: String = raw.strip_edges()
			var boost_match: RegExMatch = _reg_ex_find(line, "(\\d+)\\[Credits\\]:\\s*\\+(\\d+)\\s*strength")
			if boost_match != null:
				var cost_v: int = int(boost_match.get_string(1).to_int())
				var amount_v: int = int(boost_match.get_string(2).to_int())
				result.append(_make_ability(card, true, cost_v, amount_v, "", "+%d силы (%d¤)" % [amount_v, cost_v]))
				continue
			var breaker_match: RegExMatch = _reg_ex_find(line, "(\\d+)\\[Credits\\]:\\s*Break\\s+(?:up to \\d+\\s+)?(barrier|sentry|code gate|tracer|ice)(?:\\s*subroutine)?")
			if breaker_match != null:
				var cost_b: int = int(breaker_match.get_string(1).to_int())
				var ice_type_value: String = breaker_match.get_string(2)
				result.append(_make_ability(card, false, cost_b, 0, ice_type_value, "Сломать " + ice_type_value + " (" + str(cost_b) + "¤)"))
	return result

func _make_ability(card: CardInstance, is_boost: bool, cost: int, amount: int, ice_type_value: String, label: String) -> BreakerAbility:
	var ability: BreakerAbility = BreakerAbility.new()
	ability.card = card
	ability.is_boost = is_boost
	ability.cost = cost
	ability.amount = amount
	ability.ice_type = ice_type_value
	ability.label = label
	return ability

func _reg_ex_find(text: String, pattern: String) -> RegExMatch:
	var re: RegEx = RegEx.new()
	re.compile(pattern)
	return re.search(text)

func use_breaker(side: int, ability: BreakerAbility) -> String:
	var run: RunState = s.run
	if run == null or side != 0 or run.stage != RunStage.Encounter:
		return "Сейчас нельзя использовать взломщик."
	var ice: CardInstance = run.get_ice_card()
	if ice == null:
		return "Нет льда."
	if runner.credits < ability.cost:
		return "Недостаточно кредитов."
	if not ability.is_boost and ability.ice_type != "ice" and ability.ice_type != ice_type(ice):
		return "Этот взломщик не подходит к данному льду."
	if not ability.is_boost and run.broken >= subroutine_count(ice):
		return "Все подпрограммы уже сломаны."

	runner.credits -= ability.cost
	if ability.is_boost:
		run.boost += ability.amount
	else:
		run.broken += 1
	add_log("Хакер: «" + ability.card.data.display_name + "» → " + ability.label + ".")
	_changed()
	return ""

func continue_run(side: int) -> String:
	var run: RunState = s.run
	if run == null or side != 0 or run.stage != RunStage.Encounter:
		return "Сейчас не встреча с льдом."
	var ice: CardInstance = run.get_ice_card()
	if ice == null:
		return "Нет льда."
	var total: int = subroutine_count(ice)
	var ended: bool = false
	var i: int = run.broken
	while i < total and not ended:
		ended = _resolve_subroutine(ice, i + 1)
		if not ended:
			i += 1
	if ended:
		add_log("Взлом остановлен подпрограммой льда.")
		s.run = null
		_changed()
		return ""
	run.ice_index -= 1
	run.boost = 0
	run.broken = 0
	if run.ice_index < 0:
		access(run.server)
	else:
		run.stage = RunStage.Approach
	_changed()
	return ""

func _resolve_subroutine(ice: CardInstance, index: int) -> bool:
	var text: String = ice.data.text_en + "\n" + ice.data.text_ru
	var parts: Array = text.split("[Subroutine]")
	var body: String = text
	if parts.size() > index:
		body = parts[index]
	var lower: String = body.to_lower()
	if ice.data.code == "01090":
		if runner.credits >= 3:
			runner.credits -= 3
			add_log("Tollbooth: хакер заплатил 3 кредита.")
			return false
		add_log("Tollbooth: не хватает 3 кредитов — взлом остановлен.")
		return true
	if ice.data.code == "01064":
		var victim: CardInstance = null
		for c in runner.installed:
			if c.data.type == "Program":
				victim = c
				break
		if victim != null:
			_array_remove(runner.installed, victim)
			runner.discard.append(victim)
			add_log("Rototurret: утилизирована программа «" + victim.data.display_name + "».")
		return true
	if ice.data.code == "01075":
		apply_damage(0, 3, "net", "Chum")
		return false
	if lower.contains("end the run") or lower.contains("заверши взлом") or lower.contains("прерви взлом"):
		add_log("Подпрограмма: конец взлома.")
		return true
	var damage_match: RegExMatch = _reg_ex_find(body, "(\\d+)\\s*(net|meat|brain)\\s*damage")
	if damage_match != null:
		apply_damage(0, int(damage_match.get_string(1).to_int()), damage_match.get_string(2), "Подпрограмма «" + ice.data.display_name + "»")
		return false
	if lower.contains("do 3 net damage") or lower.contains("нанеси 3 net damage"):
		apply_damage(0, 3, "net", "Подпрограмма «" + ice.data.display_name + "»")
		return false
	var trace_match: RegExMatch = _reg_ex_find(body, "trace\\s*(\\d+)")
	if trace_match != null:
		if do_trace(int(trace_match.get_string(1).to_int())):
			give_tag(0, 1, "след")
		return false
	if lower.contains("give the runner 1 tag") or lower.contains("дай хакеру 1 тэг"):
		give_tag(0, 1, "подпрограмма")
		return false
	if lower.contains("trash") and lower.contains("program"):
		var victim2: CardInstance = null
		for c in runner.installed:
			if c.data.type == "Program":
				victim2 = c
				break
		if victim2 != null:
			_array_remove(runner.installed, victim2)
			runner.discard.append(victim2)
			add_log("Подпрограмма: утилизирована программа «" + victim2.data.display_name + "».")
		return false
	add_log("Подпрограмма «" + ice.data.display_name + "»: эффект не реализован, взлом продолжается.")
	return false

func access(server: Server) -> void:
	var run: RunState = s.run
	if run == null:
		return
	var accessed: Array = []
	if server.server_name == "HQ":
		if corp.hand.size() > 0:
			accessed.append(corp.hand[randi() % corp.hand.size()])
	elif server.server_name == "R&D":
		var count: int = 1 + run.extra_access
		for i in range(count):
			if corp.deck.size() > 0:
				accessed.append(corp.deck[0])
				corp.deck.remove_at(0)
	elif server.server_name == "Archives":
		accessed.append_array(corp.discard)
	else:
		accessed.append_array(server.root)

	run.stage = RunStage.Access
	run.successful = true
	add_log("Хакер получает доступ к " + server.server_name + ": " + str(accessed.size()) + " карт.")
	for card in accessed:
		if card.data.is_agenda:
			if not _try_steal(card, server):
				continue
		else:
			var handled: bool = CardEffects.on_access(self, card, server, run)
			if not handled and card.data.trash >= 0 and runner.credits >= card.data.trash:
				runner.credits -= card.data.trash
				_remove_card(card)
				corp.discard.append(card)
			add_log("Хакер утилизировал «" + card.data.display_name + "» за " + str(card.data.trash) + " кредитов.")
		check_win()
	s.runner_made_successful_run_last_turn = true
	s.successful_runs += 1
	s.run = null
	_changed()

func _try_steal(card: CardInstance, server: Server) -> bool:
	var red_herring: bool = false
	for c in server.root:
		if c.data.code == "01091" and c.rezzed:
			red_herring = true
	var cost: int = 5 if red_herring else 0
	if runner.credits < cost:
		add_log("Red Herrings: не хватает 5 кредитов, чтобы украсть агенду.")
		return false
	runner.credits -= cost
	_remove_card(card)
	runner.scored.append(card)
	runner.score += card.data.agenda_points
	add_log("Хакер украл «" + card.data.display_name + "»: +" + str(card.data.agenda_points) + " очка.")
	CardEffects.on_steal(self, card)
	return true

func _remove_card(card: CardInstance) -> void:
	_array_remove(runner.hand, card)
	_array_remove(runner.installed, card)
	_array_remove(runner.deck, card)
	_array_remove(runner.discard, card)
	_array_remove(runner.scored, card)
	_array_remove(corp.hand, card)
	_array_remove(corp.deck, card)
	_array_remove(corp.discard, card)
	_array_remove(corp.scored, card)
	for srv in s.corp.servers:
		var ice_index: int = srv.ice.find(card)
		if ice_index >= 0:
			srv.ice.remove_at(ice_index)
		var root_index: int = srv.root.find(card)
		if root_index >= 0:
			srv.root.remove_at(root_index)

func apply_damage(target: int, amount: int, damage_type: String, reason: String) -> String:
	var player: PlayerState = s.get_player(target)
	if target == 0 and damage_type == "net" and not _net_shield_used and _has_net_shield():
		_net_shield_used = true
		amount = max(0, amount - 1)
		add_log("Сетевой щит: предотвращено 1 net damage.")
	var actual: int = min(amount, player.hand.size())
	for i in range(actual):
		var card = player.hand[player.hand.size() - 1]
		player.hand.remove_at(player.hand.size() - 1)
		player.discard.append(card)
	add_log(reason + ": " + str(amount) + " " + damage_type + " damage (сброшено " + str(actual) + " карт).")
	if amount > actual and target == 0:
		s.winner = 1
		s.win_reason = "Хакер погиб от урона (flatline)."
		add_log(s.win_reason)
	_changed()
	return ""

func _has_net_shield() -> bool:
	for c in runner.installed:
		if c.data.code == "01045":
			return true
	return false

func give_tag(target: int, amount: int, reason: String) -> String:
	var player: PlayerState = s.get_player(target)
	player.tags += amount
	add_log(player.player_name + ": +" + str(amount) + " тэг (" + reason + "). Всего тэгов: " + str(player.tags) + ".")
	_changed()
	return ""

func do_trace(strength: int) -> bool:
	var boost: int = min(corp.credits, max(0, strength + 2 - runner.get_link()))
	var evasion: int = min(runner.credits, max(0, strength + boost - runner.get_link()))
	corp.credits -= boost
	runner.credits -= evasion
	var success: bool = strength + boost > runner.get_link() + evasion
	if success:
		add_log("След " + str(strength) + ": корпорация +" + str(boost) + ", хакер +" + str(evasion) + " → успешно")
	else:
		add_log("След " + str(strength) + ": корпорация +" + str(boost) + ", хакер +" + str(evasion) + " → успешно увернуться")
	_changed()
	return success

func draw_many(side: int, amount: int) -> void:
	var error: String = check_action(side)
	if error != "":
		return
	var player: PlayerState = s.get_player(side)
	player.clicks -= 1
	for i in range(amount):
		_draw_raw(player)

func add_clicks(side: int, amount: int) -> void:
	var player: PlayerState = s.get_player(side)
	player.clicks = min(4, player.clicks + amount)

func set_install_discount(amount: int) -> void:
	_install_discount = amount

func add_astro_token() -> void:
	corp.astro_tokens += 1

func move_to_hand_from_discard(side: int, code: String) -> void:
	var player: PlayerState = s.get_player(side)
	var card: CardInstance = null
	for c in player.discard:
		if c.data.code == code:
			card = c
			break
	if card != null:
		player.discard.remove_at(player.discard.find(card))
		player.hand.append(card)

func check_win() -> void:
	if s.winner >= 0:
		return
	if corp.score >= 6:
		s.winner = 1
		s.win_reason = "Корпорация набрала 6 очков агенд."
		add_log(s.win_reason)
	elif runner.score >= 7:
		s.winner = 0
		s.win_reason = "Хакер набрал 7 очков агенд."
		add_log(s.win_reason)
