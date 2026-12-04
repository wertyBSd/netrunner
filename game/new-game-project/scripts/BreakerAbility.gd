class_name BreakerAbility
extends RefCounted

var card: CardInstance = null
var is_boost: bool = false
var amount: int = 0
var ice_type: String = "ice"
var cost: int = 0
var label: String = ""

func _init() -> void:
	card = null
	is_boost = false
	amount = 0
	ice_type = "ice"
	cost = 0
	label = ""
