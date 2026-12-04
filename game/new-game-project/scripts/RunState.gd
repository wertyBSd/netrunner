class_name RunState
extends RefCounted

const STAGE_NONE: int = 0
const STAGE_APPROACH: int = 1
const STAGE_ENCOUNTER: int = 2
const STAGE_ACCESS: int = 3
const STAGE_FINISHED: int = 4

var server: Server = null
var ice_index: int = 0
var stage: int = 1
var boost: int = 0
var broken: int = 0
var extra_access: int = 0
var successful: bool = false
var jacked_out: bool = false

func _init(p_server: Server, p_ice_index: int) -> void:
	server = p_server
	ice_index = p_ice_index

func get_ice_card() -> CardInstance:
	if ice_index >= 0 and ice_index < server.ice.size():
		return server.ice[ice_index]
	return null
