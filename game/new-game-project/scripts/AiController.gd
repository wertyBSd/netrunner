class_name AiController
extends RefCounted

static func take_turn(game: GameEngine, side: int) -> void:
	var guard: int = 0
	while guard < 24 and game.s.winner < 0 and game.s.current == side and game.s.run == null:
		guard += 1
		if game.s.get_player(side).clicks <= 0:
			break
		if side == 0:
			runner_action(game)
		else:
			corp_action(game)
	if game.s.winner < 0 and game.s.current == side and game.s.run == null:
		game.end_turn(side)

static func runner_action(game: GameEngine) -> void:
	var p := game.runner

	for code in ["01050", "01019", "01049"]:
		var card := _hand_find_code(p.hand, code)
		if card != null and p.credits >= card.data.cost and game.play(0, card.uid) == "":
			return

	for card in p.installed:
		if (card.data.code == "01044" or card.data.code == "01053") and game.use_click_ability(0, card.uid) == "":
			return

	var ice_types: Array = []
	for srv in game.corp.servers:
		for ice in srv.ice:
			ice_types.append(game.ice_type(ice))
	var priorities := ["code gate", "barrier", "sentry"]
	for type in priorities:
		if _installed_has_subtype(p, type):
			continue
		var breaker: CardInstance = null
		var best_cost := 999
		for c in p.hand:
			if c.data.type == "Program" and c.data.subtype.to_lower().contains(type):
				if c.data.cost < best_cost:
					best_cost = c.data.cost
					breaker = c
		if breaker == null:
			continue
		var discount := 1 if p.identity != null and p.identity.data != null and p.identity.data.code == "01033" else 0
		if p.credits >= breaker.data.cost - discount and p.get_memory_used() + breaker.data.memory_units <= p.get_memory_limit():
			if game.install(0, breaker.uid) == "":
				return

	for card in p.hand:
		if (card.data.code == "01038" or card.data.code == "01041" or card.data.code == "01052") and p.credits >= card.data.cost:
			if game.install(0, card.uid) == "":
				return

	if p.credits < 6 and p.clicks > 1:
		if game.gain_credit(0) == "":
			return

	if p.hand.size() <= 3:
		var drawer := _hand_find_code(p.hand, "01034")
		if drawer != null and game.play(0, drawer.uid) == "":
			return
		if game.draw(0) == "":
			return

	var targets := game.corp.servers.duplicate()
	targets.sort_custom(func(a: Server, b: Server) -> bool:
		var ka := _server_key(a)
		var kb := _server_key(b)
		return ka < kb)
	for server in targets:
		if game.start_run(0, server.server_name) == "":
			return

	if game.gain_credit(0) == "":
		return
	game.draw(0)

static func should_rez(game: GameEngine, ice: CardInstance) -> bool:
	if ice.rezzed or game.corp.credits < ice.data.cost:
		return false
	var server: Server = game.s.run.server if game.s.run != null else null
	var valuable := server != null and (server.is_remote or server.server_name == "HQ" or server.server_name == "R&D")
	return valuable and game.corp.credits >= ice.data.cost + (1 if ice.data.cost > 4 else 0)

static func maybe_rez(game: GameEngine) -> void:
	var run = game.s.run
	if run == null or run.stage != GameEngine.RunStage.Approach:
		return
	var ice = run.get_ice_card()
	if ice != null and not ice.rezzed and should_rez(game, ice):
		game.approach(0, true)

static func resolve_run(game: GameEngine) -> void:
	var guard: int = 0
	while guard < 20 and game.s.run != null and game.s.winner < 0:
		guard += 1
		var run = game.s.run
		if run.stage == GameEngine.RunStage.Approach:
			game.approach(0, false)
			continue
		if run.stage != GameEngine.RunStage.Encounter:
			break
		var ice = run.get_ice_card()
		if ice == null:
			break
		var abilities: Array = []
		for a in game.breaker_abilities():
			if game.runner.credits >= a.cost:
				abilities.append(a)
		var ice_strength: int = ice.data.strength + ice.advancements
		if run.boost < ice_strength:
			var boost: BreakerAbility = null
			var best_cost := 999
			for a in abilities:
				if a.is_boost and a.cost < best_cost:
					best_cost = a.cost
					boost = a
			if boost != null and game.use_breaker(0, boost) == "":
				continue
		var total := game.subroutine_count(ice)
		if run.broken < total:
			var breaker: BreakerAbility = null
			for a in abilities:
				if not a.is_boost and (a.ice_type == "ice" or a.ice_type == game.ice_type(ice)):
					breaker = a
					break
			if breaker != null and game.use_breaker(0, breaker) == "":
				continue
		if game.continue_run(0) != "":
			break

static func corp_action(game: GameEngine) -> void:
	var p := game.corp
	var hand := p.hand

	for code in ["01110", "01098", "01083"]:
		var card := _hand_find_code(hand, code)
		if card != null and p.credits >= card.data.cost and game.play(1, card.uid) == "":
			return

	for srv in p.servers:
		if not srv.is_remote:
			continue
		var agendas: Array = srv.root.duplicate()
		for agenda in agendas:
			if agenda.data.is_agenda and agenda.advancements >= game.effective_advancement_cost(agenda) - 1 and p.credits >= 1:
				if game.advance(1, agenda.uid) == "":
					return

	var advanceable: CardInstance = null
	for srv in p.servers:
		if not srv.is_remote:
			continue
		for c in srv.root:
			if game.can_advance(c) and (c.advancements < game.effective_advancement_cost(c) if c.data.is_agenda else c.advancements < 2):
				if advanceable == null or (c.data.is_agenda and not advanceable.data.is_agenda):
					advanceable = c
	if advanceable != null and p.credits >= 1 and game.advance(1, advanceable.uid) == "":
		return

	var ice: CardInstance = null
	var best_ice_cost := 999
	for c in hand:
		if c.data.type == "ICE" and c.data.cost < best_ice_cost:
			best_ice_cost = c.data.cost
			ice = c
	if ice != null:
		var targets := p.servers.duplicate()
		targets.sort_custom(func(a: Server, b: Server) -> bool:
			var ka := _ice_target_key(a)
			var kb := _ice_target_key(b)
			return ka < kb)
		var target: Server = targets[0] if targets.size() > 0 else null
		if target != null and p.credits >= ice.data.cost:
			if game.install(1, ice.uid, target.server_name) == "":
				if ice.data.cost <= 4 and game.s.run == null:
					game.rez(1, ice.uid)
				return

	var agenda_card: CardInstance = null
	for c in hand:
		if c.data.is_agenda:
			agenda_card = c
			break
	var remote_count := 0
	var remote_with_ice := false
	for srv in p.servers:
		if srv.is_remote:
			remote_count += 1
			if srv.ice.size() > 0:
				remote_with_ice = true
	if agenda_card != null and p.credits >= agenda_card.data.cost and remote_with_ice and remote_count < 3:
		if game.install(1, agenda_card.uid, "New") == "":
			return

	var asset: CardInstance = null
	for c in hand:
		if c.data.code == "01109" or c.data.code == "01108":
			asset = c
			break
	if asset == null:
		for c in hand:
			if c.data.type == "Asset":
				asset = c
				break
	if asset != null and p.credits >= asset.data.cost + 1:
		if game.install(1, asset.uid, "New") == "":
			var installed: CardInstance = null
			for srv in p.servers:
				for c in srv.root:
					if c.data.code == asset.data.code:
						installed = c
			if installed != null and p.credits >= installed.data.cost + 1:
				game.rez(1, installed.uid)
			return

	if p.credits < 8 and game.gain_credit(1) == "":
		return
	if p.hand.size() < 4 and game.draw(1) == "":
		return
	game.gain_credit(1)

static func _hand_find_code(hand: Array, code: String) -> CardInstance:
	for c in hand:
		if c.data.code == code:
			return c
	return null

static func _installed_has_subtype(p: PlayerState, type: String) -> bool:
	for c in p.installed:
		if c.data.subtype.to_lower().contains(type):
			return true
	return false

static func _server_key(s: Server) -> int:
	var key := 0
	if s.is_remote and _server_has_agenda(s):
		key += 0
	elif s.is_remote:
		key += 1
	else:
		key += 1
	return key

static func _ice_target_key(s: Server) -> int:
	var key := s.ice.size()
	if s.is_remote and _server_has_agenda(s):
		key -= 100
	if s.server_name == "R&D":
		key += 0
	elif s.server_name == "HQ":
		key += 1
	else:
		key += 2
	return key

static func _server_has_agenda(srv: Server) -> bool:
	for c in srv.root:
		if c.data.is_agenda:
			return true
	return false
