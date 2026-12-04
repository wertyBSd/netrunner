class_name NeonBackground
extends Control

var subtle: bool = false

var _time: float = 0.0
var _stars: Array = []
var _lines: Array = []
var _bursts: Array = []

func _init() -> void:
	_stars = _make_stars()

func _make_stars() -> Array:
	var result: Array = []
	var rng := RandomNumberGenerator.new()
	rng.seed = 20261204
	for i in range(34):
		result.append({
			"x": rng.randf_range(0.0, 1.0),
			"y": rng.randf_range(0.0, 1.0),
			"size": rng.randf_range(0.6, 2.2),
			"phase": rng.randf_range(0.0, 6.28),
		})
	return result

func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	z_index = -100
	set_process(true)
	resized.connect(_on_resized)

func _on_resized() -> void:
	queue_redraw()

func _process(delta: float) -> void:
	_time += delta
	for i in range(_lines.size() - 1, -1, -1):
		var line: Dictionary = _lines[i]
		line["age"] += delta
		if line["age"] >= line["life"]:
			_lines.remove_at(i)
		else:
			_lines[i] = line
	for i in range(_bursts.size() - 1, -1, -1):
		var burst: Dictionary = _bursts[i]
		burst["age"] += delta
		if burst["age"] >= burst["life"]:
			_bursts.remove_at(i)
		else:
			_bursts[i] = burst
	queue_redraw()

func _draw() -> void:
	var sz := size
	if sz.x < 16 or sz.y < 16:
		return
	var fade: float = 0.55 if subtle else 1.0

	var top := Color(0.016, 0.028, 0.052, 1.0)
	var bottom := Color(0.028, 0.052, 0.086, 1.0)
	var strips: int = 44
	for i in range(strips):
		var t: float = i / float(strips - 1)
		var color := top.lerp(bottom, t)
		draw_rect(Rect2(0, size.y * t, size.x, size.y / strips + 1), color)

	draw_glow(Vector2(size.x * 0.18, size.y * 0.24), min(size.x, size.y) * 0.42, Color(0.255, 0.9, 1.0, 0.055 * fade))
	draw_glow(Vector2(size.x * 0.84, size.y * 0.7), min(size.x, size.y) * 0.38, Color(1.0, 0.353, 0.816, 0.04 * fade))
	draw_glow(Vector2(size.x * 0.55, size.y * 0.5), min(size.x, size.y) * 0.55, Color(0.71, 0.55, 1.0, 0.022 * fade))

	var step: float = 62.0
	var offset: float = fmod(_time * 9.0, step)
	var grid := Color(0.255, 0.9, 1.0, 0.035 * fade)
	var major := Color(0.255, 0.9, 1.0, 0.06 * fade)
	var index: int = 0
	for x in range(-int(step) + int(offset), int(size.x) + int(step) + 1, int(step)):
		draw_line(Vector2(x, 0), Vector2(x, size.y), major if index % 4 == 0 else grid, 1.0)
		index += 1
	index = 0
	for y in range(-int(step) + int(offset), int(size.y) + int(step) + 1, int(step)):
		draw_line(Vector2(0, y), Vector2(size.x, y), major if index % 4 == 0 else grid, 1.0)
		index += 1

	for star in _stars:
		var twinkle: float = 0.35 + 0.65 * (0.5 + 0.5 * sin(_time * 0.7 + star["phase"]))
		var color := Color(0.914, 0.952, 1.0, 0.2 * twinkle * fade)
		draw_circle(Vector2(star["x"] * size.x, star["y"] * size.y), star["size"], color)

	var band_y: float = fmod(_time * 28.0, size.y + 240.0) - 120.0
	for i in range(24):
		var alpha: float = (1.0 - i / 24.0) * 0.012 * fade
		draw_rect(Rect2(0, band_y + i * 2.0, size.x, 2.0), Color(0.255, 0.9, 1.0, alpha))

	for line in _lines:
		var t: float = clampf(line["age"] / line["life"], 0.0, 1.0)
		var alpha: float = (1.0 - t) * 0.8
		var head: Vector2 = line["from"].lerp(line["to"], t)
		var tail: Vector2 = line["from"].lerp(line["to"], max(0.0, t - 0.35))
		draw_line(tail, head, Color(line["color"].r, line["color"].g, line["color"].b, alpha), line["width"], true)
		draw_circle(head, 3.5 * (1.0 - t) + 1.0, Color(line["color"].r, line["color"].g, line["color"].b, alpha))

	for burst in _bursts:
		var bt: float = clampf(burst["age"] / burst["life"], 0.0, 1.0)
		var bradius: float = burst["max_radius"] * smoothstep(0.0, 1.0, bt)
		draw_circle(burst["center"], bradius * 0.35, Color(burst["color"].r, burst["color"].g, burst["color"].b, bt * 0.3))
		draw_circle(burst["center"], bradius, Color(burst["color"].r, burst["color"].g, burst["color"].b, bt * 0.16))
		draw_circle(burst["center"], bradius * 0.55, Color(burst["color"].r, burst["color"].g, burst["color"].b, bt * 0.55))

	var sweep: float = fmod(_time * 0.16, 1.0)
	var sweep_y: float = sweep * (size.y + 80.0) - 40.0
	for i in range(18):
		var a: float = (1.0 - i / 18.0) * 0.018 * fade
		draw_rect(Rect2(0, sweep_y + i * 2.0, size.x, 2.0), Color(0.255, 0.9, 1.0, a))

	var diag := Color(1.0, 0.353, 0.816, 0.025 * fade)
	for i in range(4):
		var x: float = size.x * (0.08 + i * 0.26)
		draw_line(Vector2(x, 0), Vector2(x - size.y * 0.18, size.y), diag, 1.0)

	for i in range(18):
		var a: float = (1.0 - i / 18.0) * 0.032
		draw_rect(Rect2(0, i * 4.0, size.x, 4.0), Color(0, 0, 0, a))
		draw_rect(Rect2(0, size.y - (i + 1) * 4.0, size.x, 4.0), Color(0, 0, 0, a))
		draw_rect(Rect2(i * 4.0, 0, 4.0, size.y), Color(0, 0, 0, a * 0.7))
		draw_rect(Rect2(size.x - (i + 1) * 4.0, 0, 4.0, size.y), Color(0, 0, 0, a * 0.7))

func draw_glow(center: Vector2, radius: float, color: Color) -> void:
	for i in range(5, 0, -1):
		var a: float = color.a * (1.0 - float(i - 1) / 5.0) * 0.55
		draw_circle(center, radius * float(i) / 5.0, Color(color.r, color.g, color.b, a))

func pulse(from: Vector2, to: Vector2, color: Color, life: float = 0.55) -> void:
	if size.x < 16 or size.y < 16:
		return
	while _lines.size() > 14:
		_lines.remove_at(0)
	_lines.append({
		"from": from,
		"to": to,
		"color": color,
		"width": 2.0,
		"age": 0.0,
		"life": life,
	})

func burst(center: Vector2, color: Color, life: float = 0.6) -> void:
	if size.x < 16 or size.y < 16:
		return
	while _bursts.size() > 6:
		_bursts.remove_at(0)
	_bursts.append({
		"center": center,
		"color": color,
		"radius": 8.0,
		"max_radius": 70.0,
		"age": 0.0,
		"life": life,
	})
