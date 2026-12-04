class_name CardArt
extends Control

var _accent: Color = UiTheme.cyan
var _type: String = "Event"
var _code: String = ""
var _back: bool = false
var _facedown: bool = false
var _seed: int = 1

func _ready() -> void:
	mouse_filter = Control.MouseFilter.MOUSE_FILTER_IGNORE
	clip_contents = true

func configure(data: CardData, facedown: bool) -> void:
	_code = data.code
	_accent = UiTheme.type_color(data)
	_type = data.type
	_facedown = facedown
	_back = false
	_seed = _stable_hash(data.code)
	queue_redraw()

func configure_back(accent: Color) -> void:
	_accent = accent
	_back = true
	_facedown = false
	_seed = 1337
	queue_redraw()

func _stable_hash(text: String) -> int:
	var hash_value: int = 17
	for i in range(text.length()):
		hash_value = (hash_value * 31 + text.unicode_at(i)) & 0x7FFFFFFF
	return hash_value

func _draw() -> void:
	var sz := size
	if sz.x < 8 or sz.y < 8:
		return

	var top := Color(0.018, 0.032, 0.058)
	var bottom := _accent.darkened(0.72)
	var strips: int = 36
	for i in range(strips):
		var t: float = i / float(strips - 1)
		var color := top.lerp(bottom, t)
		draw_rect(Rect2(0, sz.y * i / strips, sz.x, sz.y / strips + 1), color)

	draw_colored_polygon(PackedVector2Array([
		Vector2(0, sz.y), Vector2(sz.x, 0),
		Vector2(sz.x, sz.y * 0.42), Vector2(0, sz.y)
	]), Color(_accent.r, _accent.g, _accent.b, 0.055))

	if _back or _facedown:
		_draw_back(sz)
		return

	var grid := Color(_accent.r, _accent.g, _accent.b, 0.055)
	var step: float = max(10.0, sz.x / 10.0)
	var x: float = step
	while x < sz.x:
		draw_line(Vector2(x, 0), Vector2(x, sz.y), grid, 1)
		x += step
	var y: float = step
	while y < sz.y:
		draw_line(Vector2(0, y), Vector2(sz.x, y), grid, 1)
		y += step

	var rng := RandomNumberGenerator.new()
	rng.seed = _seed
	for i in range(3):
		var center := Vector2(sz.x * (0.18 + rng.randf() * 0.64), sz.y * (0.12 + rng.randf() * 0.55))
		var radius: float = sz.x * (0.07 + rng.randf() * 0.10)
		for ring in range(4, 0, -1):
			draw_circle(center, radius * ring / 4.0, Color(_accent.r, _accent.g, _accent.b, 0.025))
		draw_circle(center, radius, Color(_accent.r, _accent.g, _accent.b, 0.16))
		draw_arc(center, radius * 1.35, 0, TAU, 32, Color(_accent.r, _accent.g, _accent.b, 0.3), 1, true)

	for i in range(4):
		var px: float = sz.x * (0.08 + rng.randf() * 0.84)
		var py: float = sz.y * (0.1 + rng.randf() * 0.8)
		var pts: PackedVector2Array = PackedVector2Array([Vector2(px, py)])
		var dir: int = 1 if rng.randi() % 2 == 0 else -1
		for k in range(3):
			px += dir * sz.x * (0.08 + rng.randf() * 0.12)
			py += sz.y * 0.09 if rng.randf() > 0.5 else -sz.y * 0.07
			pts.append(Vector2(clampf(px, 2, sz.x - 2), clampf(py, 2, sz.y - 2)))
		draw_polyline(pts, Color(_accent.r, _accent.g, _accent.b, 0.20), max(1.0, sz.x * 0.008), true)
		for p in pts:
			draw_circle(p, max(1.2, sz.x * 0.014), Color(_accent.r, _accent.g, _accent.b, 0.55))

	_draw_type_icon(sz, _accent)

	var yy: float = 0.0
	while yy < sz.y:
		draw_rect(Rect2(0, yy, sz.x, 1), Color(0, 0, 0, 0.055))
		yy += 3.0

	draw_rect(Rect2(0, 0, sz.x, 1), Color(1, 1, 1, 0.08))
	draw_rect(Rect2(0, sz.y - 1, sz.x, 1), Color(0, 0, 0, 0.4))

func _draw_back(sz: Vector2) -> void:
	var accent := _accent
	for i in range(5):
		var inset: float = sz.x * (0.08 + i * 0.055)
		var rect := Rect2(inset, sz.y * 0.5 - inset * 0.7, sz.x - inset * 2, inset * 1.4)
		draw_rect(rect, Color(accent.r, accent.g, accent.b, 0.04 + i * 0.02), false, 1)

	var c := Vector2(sz.x * 0.5, sz.y * 0.46)
	var r: float = sz.x * 0.25
	for ring in range(3, 0, -1):
		draw_circle(c, r * ring / 3.0, Color(accent.r, accent.g, accent.b, 0.035))
	draw_polyline(PackedVector2Array([
		c + Vector2(0, -r), c + Vector2(r, 0),
		c + Vector2(0, r), c + Vector2(-r, 0), c + Vector2(0, -r)
	]), Color(accent.r, accent.g, accent.b, 0.8), max(1.4, sz.x * 0.014), true)
	draw_polyline(PackedVector2Array([
		c + Vector2(0, -r * 0.52), c + Vector2(r * 0.52, 0),
		c + Vector2(0, r * 0.52), c + Vector2(-r * 0.52, 0), c + Vector2(0, -r * 0.52)
	]), Color(accent.r, accent.g, accent.b, 0.38), max(1.0, sz.x * 0.008), true)
	draw_circle(c, max(2.0, sz.x * 0.028), Color(accent.r, accent.g, accent.b, 0.9))

	var mesh := Color(accent.r, accent.g, accent.b, 0.09)
	var s: float = sz.x / 7.0
	for row in range(5):
		for col in range(4):
			var center := Vector2(s * (col + 0.5) + (row % 2) * s * 0.5, sz.y * 0.12 + row * s * 0.55)
			if center.y > sz.y * 0.85:
				continue
			var pts := PackedVector2Array()
			for k in range(6):
				var a: float = PI / 3.0 * k + PI / 6.0
				pts.append(center + Vector2(cos(a), sin(a)) * s * 0.34)
			pts.append(pts[0])
			draw_polyline(pts, mesh, 1, true)

func _draw_type_icon(sz: Vector2, accent: Color) -> void:
	var c := Vector2(sz.x * 0.5, sz.y * 0.5)
	var r: float = min(sz.x, sz.y) * 0.30
	var glow := Color(accent.r, accent.g, accent.b, 0.08)
	var bright := Color(accent.r, accent.g, accent.b, 0.92)
	var dark := Color(0.01, 0.02, 0.03, 0.55)

	match _type:
		"Agenda":
			_diamond(c + Vector2(0, 1.5), r * 1.08, dark)
			_diamond(c, r, glow)
			_diamond(c, r * 0.92, bright)
			draw_line(c + Vector2(-r * 0.45, 0), c + Vector2(r * 0.45, 0), Color(0.02, 0.03, 0.05, 0.65), max(1.5, r * 0.10))
		"ICE":
			_hex(c, r, glow, 1.1)
			_hex(c, r * 0.92, bright, 1.1)
			_hex(c, r * 0.45, Color(accent.r, accent.g, accent.b, 0.55), 1.4)
		"Program":
			_tri(c + Vector2(0, r * 0.12), r * 1.05, dark)
			_tri(c, r, bright)
			draw_circle(c + Vector2(0, r * 0.28), r * 0.16, Color(0.02, 0.03, 0.05, 0.75))
		"Hardware":
			var rect := Rect2(c - Vector2(r * 0.76, r * 0.76), Vector2(r * 1.52, r * 1.52))
			draw_rect(rect, dark)
			draw_rect(rect.grow(-r * 0.10), bright, false, max(1.5, r * 0.10))
			draw_rect(rect.grow(-r * 0.34), Color(accent.r, accent.g, accent.b, 0.40), false, max(1.0, r * 0.07))
		"Resource":
			draw_circle(c, r * 1.12, glow)
			draw_arc(c, r * 0.98, 0, TAU, 48, bright, max(1.5, r * 0.08), true)
			draw_arc(c, r * 0.58, 0, TAU, 48, Color(accent.r, accent.g, accent.b, 0.45), max(1.0, r * 0.06), true)
			draw_circle(c, r * 0.16, bright)
		"Event":
			var bolt := PackedVector2Array([
				c + Vector2(-r * 0.18, -r), c + Vector2(r * 0.58, -r * 0.12),
				c + Vector2(r * 0.12, -r * 0.02), c + Vector2(r * 0.42, r),
				c + Vector2(-r * 0.50, r * 0.18), c + Vector2(-r * 0.08, r * 0.06)
			])
			draw_colored_polygon(bolt, dark)
			var bolt2 := PackedVector2Array()
			for k in range(bolt.size()):
				bolt2.append(c + (bolt[k] - c) * 0.92)
			draw_colored_polygon(bolt2, bright)
		"Operation":
			for k in range(3):
				var yy: float = c.y - r * 0.55 + k * r * 0.55
				draw_polyline(PackedVector2Array([
					Vector2(c.x - r * 0.62, yy), Vector2(c.x, yy + r * 0.34),
					Vector2(c.x + r * 0.62, yy)
				]), Color(accent.r, accent.g, accent.b, 0.92 - k * 0.2), max(1.5, r * 0.11), true)
		"Asset":
			var cube := Rect2(c - Vector2(r * 0.68, r * 0.55), Vector2(r * 1.36, r * 1.10))
			draw_rect(cube, dark)
			draw_rect(cube, bright, false, max(1.5, r * 0.09))
			draw_line(cube.position, cube.position + Vector2(r * 0.34, -r * 0.28), bright, max(1.2, r * 0.07))
			draw_line(cube.position + Vector2(cube.size.x, 0), cube.position + Vector2(r * 0.34, -r * 0.28), bright, max(1.2, r * 0.07))
			draw_line(cube.end, cube.end + Vector2(r * 0.34, -r * 0.28), bright, max(1.2, r * 0.07))
		"Upgrade":
			draw_polyline(PackedVector2Array([
				c + Vector2(0, -r), c + Vector2(r * 0.84, 0),
				c + Vector2(0, r), c + Vector2(-r * 0.84, 0), c + Vector2(0, -r)
			]), Color(accent.r, accent.g, accent.b, 0.30), max(1.5, r * 0.12), true)
			draw_line(c + Vector2(0, r * 0.45), c + Vector2(0, -r * 0.42), bright, max(2.0, r * 0.13))
			draw_polyline(PackedVector2Array([
				c + Vector2(-r * 0.42, 0), c + Vector2(0, -r * 0.45), c + Vector2(r * 0.42, 0)
			]), bright, max(2.0, r * 0.13), true)
		"Identity":
			draw_circle(c, r * 1.1, glow)
			draw_arc(c, r, 0, TAU, 48, bright, max(1.5, r * 0.09), true)
			_diamond(c, r * 0.52, Color(accent.r, accent.g, accent.b, 0.75))
		_:
			_diamond(c, r, bright)

func _diamond(c: Vector2, r: float, color: Color) -> void:
	draw_colored_polygon(PackedVector2Array([
		c + Vector2(0, -r), c + Vector2(r, 0),
		c + Vector2(0, r), c + Vector2(-r, 0)
	]), color)

func _tri(c: Vector2, r: float, color: Color) -> void:
	draw_colored_polygon(PackedVector2Array([
		c + Vector2(0, -r), c + Vector2(r * 0.9, r * 0.72),
		c + Vector2(-r * 0.9, r * 0.72)
	]), color)

func _hex(c: Vector2, r: float, color: Color, width: float) -> void:
	var pts := PackedVector2Array()
	for k in range(6):
		var a: float = PI / 3.0 * k - PI / 2.0
		pts.append(c + Vector2(cos(a), sin(a)) * r)
	pts.append(pts[0])
	draw_polyline(pts, color, max(1.2, r * 0.09) * width, true)
