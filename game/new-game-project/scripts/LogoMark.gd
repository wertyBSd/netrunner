class_name LogoMark
extends Control

var accent: Color = UiTheme.cyan
var accent2: Color = UiTheme.magenta

func _ready() -> void:
	mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE

func _draw() -> void:
	var s: float = min(size.x, size.y)
	var c := size / 2.0
	draw_circle(c, s * 0.46, Color(accent.r, accent.g, accent.b, 0.06))
	draw_circle(c, s * 0.36, Color(accent.r, accent.g, accent.b, 0.05))
	var outer := PackedVector2Array([
		c + Vector2(0, -s * 0.40), c + Vector2(s * 0.40, 0),
		c + Vector2(0, s * 0.40), c + Vector2(-s * 0.40, 0), c + Vector2(0, -s * 0.40)
	])
	draw_polyline(outer, Color(accent.r, accent.g, accent.b, 0.9), max(1.5, s * 0.045), true)
	var inner := PackedVector2Array([
		c + Vector2(0, -s * 0.22), c + Vector2(s * 0.22, 0),
		c + Vector2(0, s * 0.22), c + Vector2(-s * 0.22, 0), c + Vector2(0, -s * 0.22)
	])
	draw_polyline(inner, Color(accent2.r, accent2.g, accent2.b, 0.9), max(1.0, s * 0.03), true)
	draw_line(c + Vector2(-s * 0.4, 0), c + Vector2(-s * 0.22, 0), Color(accent.r, accent.g, accent.b, 0.5), 1)
	draw_line(c + Vector2(s * 0.22, 0), c + Vector2(s * 0.4, 0), Color(accent.r, accent.g, accent.b, 0.5), 1)
	draw_circle(c, max(1.5, s * 0.05), Color(1, 1, 1, 1))
