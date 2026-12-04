class_name CardInstance
extends RefCounted

var uid: String = ""
var data: CardData = null
var advancements: int = 0
var rezzed: bool = false
var installed: bool = false
var hosted_counters: int = 0

static var _next_uid: int = 0

static func create(data: CardData) -> CardInstance:
	_next_uid += 1
	var c := CardInstance.new()
	c.uid = "c%d" % _next_uid
	c.data = data
	return c

static func from_code(code: String) -> CardInstance:
	return create(CardDb.get_instance().get_card(code))
