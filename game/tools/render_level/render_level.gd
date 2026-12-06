extends Node2D
## Renders a level (or part of it) to a PNG, with debug overlays.
##
## Needs a window (not --headless), since it reads back a rendered texture:
##   Godot --path game res://tools/render_level/render_level.tscn -- \
##       level=res://world/.../level.tscn out=C:/tmp/level.png [rect=x,y,w,h] [scale=2] [overlay=1]
##
## Without rect, the union of all rooms is rendered.
## Overlay: rooms (yellow), checkpoints (green), portals (magenta), non-climbable solid tiles
## (red tint), a grid every 8 tiles labelled with tile coordinates.

var args := {}


func _ready() -> void:
	for a in OS.get_cmdline_user_args():
		var kv := a.split("=", true, 1)
		args[kv[0]] = kv[1] if kv.size() > 1 else "1"
	_render.call_deferred()


func _render() -> void:
	var level: Node2D = load(args["level"]).instantiate()
	var vp := SubViewport.new()
	vp.transparent_bg = false
	vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	vp.canvas_item_default_texture_filter = Viewport.DEFAULT_CANVAS_ITEM_TEXTURE_FILTER_NEAREST
	add_child(vp)
	vp.add_child(level)

	for c in get_tree().get_nodes_in_group("cameras"):
		if c is Camera2D:
			c.enabled = false
			c.set_process(false)

	var rect: Rect2
	if args.has("rect"):
		var p: PackedStringArray = args["rect"].split(",")
		rect = Rect2(float(p[0]), float(p[1]), float(p[2]), float(p[3]))
	else:
		rect = _rooms_rect(level)
	var s := float(args.get("scale", "1"))

	vp.size = Vector2i(rect.size * s)
	var cam := Camera2D.new()
	cam.anchor_mode = Camera2D.ANCHOR_MODE_FIXED_TOP_LEFT
	cam.position = rect.position
	cam.zoom = Vector2(s, s)
	vp.add_child(cam)
	cam.make_current()

	if args.get("overlay", "1") == "1":
		var ov := Overlay.new()
		ov.level = level
		ov.rect = rect
		ov.z_index = 4000
		vp.add_child(ov)

	# Hide the player, which the GameManager places at a portal.
	var gm := get_node_or_null("/root/GameManager")
	if gm:
		var p = gm.get_node_or_null("Player")
		if p:
			p.visible = args.get("player", "0") == "1"

	# On the world map: every road and place open, as at the end of the game.
	if args.get("paths", "") == "all":
		await get_tree().process_frame
		for path in level.find_children("*", "Node2D", true, false):
			if path.get_parent() and path.get_parent().name == "Paths":
				for part in ["Road", "Bridge"]:
					if path.has_node(part):
						path.get_node(part).visible = true
				if path.has_node("Closed"):
					path.get_node("Closed").visible = false
		for portal in get_tree().get_nodes_in_group("portals"):
			portal.visible = true

	for i in 10:
		await RenderingServer.frame_post_draw
	vp.get_texture().get_image().save_png(args["out"])
	print("Saved ", args["out"], " rect=", rect, " size=", vp.size)
	get_tree().quit()


func _rooms_rect(level: Node) -> Rect2:
	var r := Rect2()
	var first := true
	for room in _find_rooms(level):
		var cs: CollisionShape2D = room.get_node_or_null("CollisionShape2D")
		if cs == null or not (cs.shape is RectangleShape2D):
			continue
		var size: Vector2 = cs.shape.size * cs.global_scale.abs()
		var rr := Rect2(cs.global_position - size / 2, size)
		r = rr if first else r.merge(rr)
		first = false
	return r.grow(16)


static func _find_rooms(n: Node) -> Array:
	var out := []
	for c in n.get_children():
		if c.is_in_group("rooms") or (c.get_script() and str(c.get_script().resource_path).ends_with("Room.cs")):
			out.append(c)
		out.append_array(_find_rooms(c))
	return out


class Overlay extends Node2D:
	var level: Node
	var rect: Rect2

	func _draw() -> void:
		var font := ThemeDB.fallback_font
		# Non-climbable solid tiles.
		for layer in _layers(level):
			var ts: TileSet = layer.tile_set
			if ts == null:
				continue
			var has_climb := false
			for i in ts.get_custom_data_layers_count():
				if ts.get_custom_data_layer_name(i) == "climbable":
					has_climb = true
			for cell in layer.get_used_cells():
				var td: TileData = layer.get_cell_tile_data(cell)
				if td == null or ts.get_physics_layers_count() == 0 or td.get_collision_polygons_count(0) == 0:
					continue
				var climb: bool = has_climb and td.get_custom_data("climbable")
				if not climb:
					var p: Vector2 = layer.to_global(layer.map_to_local(cell))
					var ts_size: Vector2 = Vector2(ts.tile_size) * layer.global_scale
					draw_rect(Rect2(p - ts_size / 2, ts_size), Color(1, 0, 0, 0.45))
		# Grid every 8 tiles, labelled with tile coordinates.
		var x0 := int(floor(rect.position.x / 64.0)) * 64
		var y0 := int(floor(rect.position.y / 64.0)) * 64
		for x in range(x0, int(rect.end.x) + 1, 64):
			draw_line(Vector2(x, rect.position.y), Vector2(x, rect.end.y), Color(1, 1, 1, 0.15))
			draw_string(font, Vector2(x + 1, rect.position.y + 7), str(x / 8), HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color(1, 1, 1, 0.8))
		for y in range(y0, int(rect.end.y) + 1, 64):
			draw_line(Vector2(rect.position.x, y), Vector2(rect.end.x, y), Color(1, 1, 1, 0.15))
			draw_string(font, Vector2(rect.position.x + 1, y - 1), str(y / 8), HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color(1, 1, 1, 0.8))
		_draw_nodes(level, font)

	func _draw_nodes(n: Node, font: Font) -> void:
		for c in n.get_children():
			if c is Area2D:
				var color := Color.TRANSPARENT
				var sp := str(c.get_script().resource_path) if c.get_script() else ""
				if sp.ends_with("Room.cs"):
					color = Color(1, 1, 0, 0.9)
				elif sp.ends_with("Checkpoint.cs"):
					color = Color(0, 1, 0, 0.9)
				elif c.is_in_group("portals"):
					color = Color(1, 0, 1, 0.9)
				if color.a > 0:
					for cs in c.get_children():
						if cs is CollisionShape2D and cs.shape is RectangleShape2D:
							var size: Vector2 = cs.shape.size * cs.global_scale.abs()
							draw_rect(Rect2(cs.global_position - size / 2, size), color, false, 1.0)
					draw_string(font, c.global_position + Vector2(2, -2), c.name, HORIZONTAL_ALIGNMENT_LEFT, -1, 6, color)
			elif c.is_in_group("portals") and c is Node2D:
				draw_circle(c.global_position, 3, Color(1, 0, 1))
				draw_string(font, c.global_position + Vector2(4, -4), c.name, HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color(1, 0, 1))
			_draw_nodes(c, font)

	static func _layers(n: Node) -> Array:
		var out := []
		for c in n.get_children():
			if c is TileMapLayer and c.collision_enabled and c.visible:
				out.append(c)
			out.append_array(_layers(c))
		return out
