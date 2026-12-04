class_name TutorialStep
extends RefCounted

var title: String = ""
var task: String = ""
var hint: String = ""
var human_side: int = 0
var setup: Callable = Callable()
var done: Callable = Callable()
