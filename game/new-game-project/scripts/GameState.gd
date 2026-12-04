class_name GameState
extends RefCounted

const MODE_FREE: int = 0
const MODE_TUTORIAL: int = 1
const MODE_STORY: int = 2

var runner: PlayerState = null
var corp: PlayerState = null
var current: int = 0
var turn: int = 1
var runner_made_run_last_turn: bool = false
var runner_made_successful_run_last_turn: bool = false
var successful_runs: int = 0
var run: RunState = null
var winner: int = -1
var win_reason: String = ""
var log: Array = []
var mode: int = 0

func _init() -> void:
	runner = PlayerState.new(0)
	corp = PlayerState.new(1)

func get_player(side: int) -> PlayerState:
	return runner if side == 0 else corp
