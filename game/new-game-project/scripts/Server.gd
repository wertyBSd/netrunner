class_name Server
extends RefCounted

var server_name: String = ""
var ice: Array = []
var root: Array = []
var is_remote: bool = false

func _init(p_name: String) -> void:
	server_name = p_name
	is_remote = p_name.begins_with("Remote")

func _to_string() -> String:
	return server_name
