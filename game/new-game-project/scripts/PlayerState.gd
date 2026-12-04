class_name PlayerState
extends RefCounted

const SIDE_RUNNER: int = 0
const SIDE_CORP: int = 1

var side: int = 0
var player_name: String = ""
var credits: int = 0
var clicks: int = 4
var max_hand_size: int = 5
var tags: int = 0
var score: int = 0
var bad_publicity: int = 0
var astro_tokens: int = 0
var identity: CardInstance = null
var deck: Array = []
var hand: Array = []
var discard: Array = []
var scored: Array = []
var installed: Array = []
var servers: Array = []

func _init(p_side: int) -> void:
	side = p_side

func get_link() -> int:
	var base: int = identity.data.base_link if identity != null and identity.data != null else 0
	var extra: int = 0
	for c in installed:
		if c.data.code == "01039" or c.data.code == "01041" or c.data.code == "01052":
			extra += 1 if c.data.code != "01041" else 2
	return base + extra

func get_memory_used() -> int:
	var total: int = 0
	for c in installed:
		total += c.data.memory_units
	return total

func get_memory_limit() -> int:
	var total: int = 4
	for c in installed:
		if c.data.code == "01038" or c.data.code == "01041":
			total += 2 if c.data.code == "01041" else 1
	return total

func get_influence_limit() -> int:
	return identity.data.influence_limit if identity != null and identity.data != null else 0

func all_cards() -> Array:
	var result: Array = []
	result.append_array(hand)
	result.append_array(installed)
	result.append_array(discard)
	result.append_array(scored)
	for s in servers:
		result.append_array(s.ice)
		result.append_array(s.root)
	return result
