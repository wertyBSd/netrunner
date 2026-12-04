class_name SelfTest
extends RefCounted

func run() -> void:
	var db: CardDb = CardDb.get_instance()
	print("SELFTEST cards=" + str(db.all_cards.size()) + " core=" + str(db.core_cards.size()))
	var decks: Array = Progress.new().build()
	var runner_deck: Array = decks[0]
	var corp_deck: Array = decks[1]
	print("SELFTEST decks runner=" + str(_deck_size(runner_deck)) + " corp=" + str(_deck_size(corp_deck)))

	var game: GameEngine = GameEngine.new()
	game.start(0, runner_deck, corp_deck)
	var i: int = 0
	while i < 300 and game.s.winner < 0:
		i += 1
		if game.s.run != null:
			AiController.maybe_rez(game)
			if game.s.run != null and game.s.current == 1 and game.s.run.stage == GameEngine.RunStage.Approach:
				game.approach(1, false)
			if game.s.run != null and game.s.current == 0:
				AiController.resolve_run(game)
		else:
			AiController.take_turn(game, game.s.current)
	print("SELFTEST result winner=" + str(game.s.winner) + " reason=" + game.s.win_reason + " turn=" + str(game.s.turn) + " runner=" + str(game.s.runner.score) + " corp=" + str(game.s.corp.score) + " runs=" + str(game.s.successful_runs))
	for line in game.s.log.slice(max(0, game.s.log.size() - 8)):
		print("LOG " + line)

	test_tutorial()
	print("SELFTEST OK")

func _deck_size(deck: Array) -> int:
	var total: int = 0
	for e in deck:
		total += int(e[1])
	return total

func test_tutorial() -> void:
	var game: GameEngine = GameEngine.new()
	var tutorial: Tutorial = Tutorial.new()
	tutorial.start(game)

	game.gain_credit(0)
	if not tutorial.on_action():
		print("SELFTEST tutorial stuck at " + str(tutorial.get_index()))
		return
	print("SELFTEST tutorial step " + str(tutorial.get_index()) + "/" + str(tutorial.get_count()) + " after credit")

	var corroder: CardInstance = null
	for c in game.s.runner.hand:
		if c.data.code == "01007":
			corroder = c
	if corroder != null:
		game.install(0, corroder.uid)
	if not tutorial.on_action():
		print("SELFTEST tutorial stuck at " + str(tutorial.get_index()))
		return
	print("SELFTEST tutorial step " + str(tutorial.get_index()) + "/" + str(tutorial.get_count()) + " after install corroder")

	game.start_run(0, "HQ")
	game.approach(0, false)
	var abilities: Array = game.breaker_abilities()
	var boost = null
	for a in abilities:
		if a.is_boost:
			boost = a
			break
	if boost != null:
		game.use_breaker(0, boost)
	var barrier_breaker = null
	for a in abilities:
		if not a.is_boost and a.ice_type == "barrier":
			barrier_breaker = a
			break
	if barrier_breaker != null:
		game.use_breaker(0, barrier_breaker)
	if game.continue_run(0) != "":
		print("SELFTEST tutorial stuck at continue_run")
		return
	if not tutorial.on_action():
		print("SELFTEST tutorial stuck at " + str(tutorial.get_index()))
		return
	print("SELFTEST tutorial step " + str(tutorial.get_index()) + "/" + str(tutorial.get_count()) + " after run HQ")

	var agenda: CardInstance = null
	for c in game.s.corp.hand:
		if c.data.is_agenda:
			agenda = c
	if agenda != null:
		game.install(1, agenda.uid, "New")
	if not tutorial.on_action():
		print("SELFTEST tutorial stuck at " + str(tutorial.get_index()))
		return
	print("SELFTEST tutorial step " + str(tutorial.get_index()) + "/" + str(tutorial.get_count()) + " after install agenda")

	var remote_agenda: CardInstance = null
	for srv in game.s.corp.servers:
		if srv.is_remote:
			for c in srv.root:
				if c.data.is_agenda:
					remote_agenda = c
	if remote_agenda != null:
		game.advance(1, remote_agenda.uid)
		if game.s.winner < 0:
			game.advance(1, remote_agenda.uid)
	if not tutorial.on_action():
		print("SELFTEST tutorial stuck at " + str(tutorial.get_index()))
		return
	print("SELFTEST tutorial step " + str(tutorial.get_index()) + "/" + str(tutorial.get_count()) + " after score agenda")

	var stolen: CardInstance = null
	for srv in game.s.corp.servers:
		if srv.is_remote:
			for c in srv.root:
				if c.data.is_agenda:
					stolen = c
	if stolen != null:
		game.start_run(0, "Remote 1")
		game.approach(0, false)
		var sentry_ice: CardInstance = null
		for srv in game.s.corp.servers:
			if srv.is_remote:
				for ice in srv.ice:
					if ice.data.type == "ICE" and (ice.data.subtype.to_lower().contains("sentry") or ice.data.subtype.to_lower().contains("code gate")):
						sentry_ice = ice
		if sentry_ice != null:
			var sentry_abilities: Array = game.breaker_abilities()
			var sentry_breaker = null
			for a in sentry_abilities:
				if not a.is_boost and a.ice_type != "ice":
					sentry_breaker = a
					break
			if sentry_breaker != null:
				for guard in range(6):
					if game.s.run != null and game.s.run.stage == GameEngine.RunStage.Encounter and game.s.run.broken < game.subroutine_count(sentry_ice):
						game.use_breaker(0, sentry_breaker)
					else:
						break
		if game.continue_run(0) != "":
			print("SELFTEST tutorial stuck at steal agenda")
			return
	if not tutorial.on_action():
		print("SELFTEST tutorial stuck at " + str(tutorial.get_index()))
		return
	print("SELFTEST tutorial step " + str(tutorial.get_index()) + "/" + str(tutorial.get_count()) + " after steal agenda")
	print("SELFTEST tutorial completed=" + str(tutorial.is_completed()))
