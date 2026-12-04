class_name Tutorial
extends RefCounted

var _game: GameEngine = null
var _steps: Array = []
var _index: int = 0

func _init() -> void:
	_steps = []

	var step1 := TutorialStep.new()
	step1.title = "Урок 1. Получи кредиты"
	step1.task = "Нажми «+1 кредит» хотя бы раз за этот ход. У тебя 4 клика в ход."
	step1.hint = "Смотри на панель справа: базовое действие за 1 клик добавляет 1 кредит."
	step1.human_side = 0
	step1.setup = func(g: GameEngine) -> void:
		_reset(g)
		g.s.runner.credits = 3
		g.s.runner.hand.append(CardInstance.from_code("01050"))
		g.s.corp.servers[0].ice.append(CardInstance.from_code("01113"))
	step1.done = func(g: GameEngine) -> bool:
		return g.s.runner.credits >= 4
	_steps.append(step1)

	var step2 := TutorialStep.new()
	step2.title = "Урок 2. Установи программу"
	step2.task = "Установи Corroder (Анарх, взломщик barrier) в свой «риг»."
	step2.hint = "Выбери карту в руке, затем нажми «Установить». Следи за лимитом памяти (MU)."
	step2.human_side = 0
	step2.setup = func(g: GameEngine) -> void:
		_reset(g)
		g.s.runner.credits = 10
		g.s.runner.hand.append(CardInstance.from_code("01007"))
		g.s.corp.servers[0].ice.append(CardInstance.from_code("01113"))
	step2.done = func(g: GameEngine) -> bool:
		for c in g.s.runner.installed:
			if c.data.code == "01007":
				return true
		return false
	_steps.append(step2)

	var step3 := TutorialStep.new()
	step3.title = "Урок 3. Взлом HQ"
	step3.task = "Сделай взлом HQ, сломай лёд и доберись до карт корпорации."
	step3.hint = "Нажми «Взломать» на HQ. Сначала сломай подпрограммы льда Corroder, затем продолжи взлом."
	step3.human_side = 0
	step3.setup = func(g: GameEngine) -> void:
		_reset(g)
		g.s.runner.credits = 10
		g.s.runner.installed.append(CardInstance.from_code("01007"))
		var ice := CardInstance.from_code("01113")
		ice.rezzed = true
		g.s.corp.servers[0].ice.append(ice)
		g.s.corp.hand.append(CardInstance.from_code("01110"))
	step3.done = func(g: GameEngine) -> bool:
		return g.s.successful_runs >= 1
	_steps.append(step3)

	var step4 := TutorialStep.new()
	step4.title = "Урок 4. Установи агенду"
	step4.task = "Установи агенду в свой удалённый сервер (Remote)."
	step4.hint = "Корпорация ставит агенды только в удалённые серверы. Потом их продвигают."
	step4.human_side = 1
	step4.setup = func(g: GameEngine) -> void:
		_reset(g)
		g.s.corp.credits = 10
		g.s.corp.hand.append(CardInstance.from_code("01094"))
		g.s.runner.installed.append(CardInstance.from_code("01011"))
	step4.done = func(g: GameEngine) -> bool:
		for srv in g.s.corp.servers:
			if srv.is_remote:
				for c in srv.root:
					if c.data.is_agenda:
						return true
		return false
	_steps.append(step4)

	var step5 := TutorialStep.new()
	step5.title = "Урок 5. Продвинь агенду"
	step5.task = "Продвинь агенду до порога и засчитай её."
	step5.hint = "За продвижение нужен 1 кредит и 1 клик. Когда маркеров достаточно, агенда засчитывается в очки."
	step5.human_side = 1
	step5.setup = func(g: GameEngine) -> void:
		_reset(g)
		g.s.corp.credits = 10
		var agenda := CardInstance.from_code("01094")
		var server := Server.new("Remote 1")
		server.root.append(agenda)
		g.s.corp.servers.append(server)
		g.s.runner.installed.append(CardInstance.from_code("01011"))
	step5.done = func(g: GameEngine) -> bool:
		return g.s.corp.score >= 1
	_steps.append(step5)

	var step6 := TutorialStep.new()
	step6.title = "Урок 6. Укради агенду"
	step6.task = "Взломай удалённый сервер и укради агенду."
	step6.hint = "Лёд нужно сломать. Нажми «Взломать» на Remote 1, сломай подпрограммы льда и доберись до агенды."
	step6.human_side = 0
	step6.setup = func(g: GameEngine) -> void:
		_reset(g)
		g.s.runner.credits = 10
		g.s.runner.installed.append(CardInstance.from_code("01043"))
		var ice := CardInstance.from_code("01063")
		ice.rezzed = true
		var remote := Server.new("Remote 1")
		remote.ice.append(ice)
		remote.root.append(CardInstance.from_code("01094"))
		g.s.corp.servers.append(remote)
	step6.done = func(g: GameEngine) -> bool:
		return g.s.runner.score >= 1
	_steps.append(step6)

func get_index() -> int:
	return _index

func get_count() -> int:
	return _steps.size()

func get_current() -> TutorialStep:
	return _steps[_index]

func is_completed() -> bool:
	return _index >= _steps.size()

func start(game: GameEngine) -> void:
	_game = game
	_index = 0
	var decks := CoreDecks.new()
	game.start(1, decks.runner_deck(CardDb.get_instance()), decks.corp_deck(CardDb.get_instance()))
	get_current().setup.call(game)
	game.set_current_turn(get_current().human_side)

func on_action() -> bool:
	if is_completed():
		return false
	var step: TutorialStep = get_current()
	if not step.done.call(_game):
		return false
	_index += 1
	if is_completed():
		_game.add_log("Обучение завершено! Украдите агенду в свободной игре.")
		return true
	get_current().setup.call(_game)
	_game.set_current_turn(get_current().human_side)
	_game.add_log("=== " + get_current().title + " ===")
	return true

func _reset(g: GameEngine) -> void:
	g.s.run = null
	g.s.winner = -1
	g.s.successful_runs = 0
	g.s.runner.hand.clear()
	g.s.runner.installed.clear()
	g.s.runner.discard.clear()
	g.s.runner.scored.clear()
	g.s.runner.score = 0
	g.s.corp.hand.clear()
	g.s.corp.installed.clear()
	g.s.corp.discard.clear()
	g.s.corp.scored.clear()
	g.s.corp.score = 0
	g.s.corp.servers.clear()
	g.s.corp.servers.append(Server.new("HQ"))
	g.s.corp.servers.append(Server.new("R&D"))
	g.s.corp.servers.append(Server.new("Archives"))
	for i in range(3):
		g.s.runner.deck.append(CardInstance.from_code("01034"))
	for i in range(3):
		g.s.corp.deck.append(CardInstance.from_code("01110"))
