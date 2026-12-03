extends Node
## Inspect and edit a level's TileMapLayer from the command line, keeping the .tscn diff small.
##
##   Godot --headless --path game res://tools/tiles/tile_tool.tscn -- scene=res://... [layer=Ground] ops="..."
##
## ops is a ';'-separated list, applied in order:
##   dump:x0,y0,x1,y1             print the cells (tile coordinates, inclusive) as ASCII
##   stone:x0,y0,x1,y1            replace cells with non-climbable carved stone blocks
##   terrain:T:x0,y0,x1,y1        paint terrain T (0 Ground, 1 Grass, 2 Bridge) with autotiling
##   erase:x0,y0,x1,y1            clear cells
##   save                         write the layer's tile_map_data back into the .tscn
## After stone/erase, neighbouring terrain cells are re-autotiled so their edges match.
##
## Dump legend: . empty, G Ground, g Grass, b Bridge, S stone, # other solid, o other.

const STONE_SOURCE := 0
const STONE_TILES := [Vector2i(0, 11), Vector2i(3, 11)]

var scene_path: String
var layer_name := "Ground"
var level: Node
var layer: TileMapLayer


func _ready() -> void:
	var args := {}
	for a in OS.get_cmdline_user_args():
		var kv := a.split("=", true, 1)
		args[kv[0]] = kv[1] if kv.size() > 1 else "1"
	scene_path = args["scene"]
	layer_name = args.get("layer", "Ground")
	level = load(scene_path).instantiate()
	layer = level.get_node(layer_name)
	for op in String(args.get("ops", "")).split(";", false):
		_run(op.strip_edges())
	get_tree().quit()


func _rect(s: String) -> Rect2i:
	var p := s.split(",")
	var a := Vector2i(int(p[0]), int(p[1]))
	var b := Vector2i(int(p[2]), int(p[3]))
	return Rect2i(a, b - a + Vector2i.ONE)


func _cells(r: Rect2i) -> Array[Vector2i]:
	var out: Array[Vector2i] = []
	for y in range(r.position.y, r.end.y):
		for x in range(r.position.x, r.end.x):
			out.append(Vector2i(x, y))
	return out


func _run(op: String) -> void:
	var parts := op.split(":")
	match parts[0]:
		"dump":
			_dump(_rect(parts[1]))
		"stone":
			var cells := _cells(_rect(parts[1]))
			for c in cells:
				var t: Vector2i = STONE_TILES[(c.x + c.y) % STONE_TILES.size() if (c.x + c.y) >= 0 else 0]
				layer.set_cell(c, STONE_SOURCE, t)
			_reterrain_around(cells)
		"erase":
			var cells := _cells(_rect(parts[1]))
			for c in cells:
				layer.erase_cell(c)
			_reterrain_around(cells)
		"terrain":
			layer.set_cells_terrain_connect(_cells(_rect(parts[2])), 0, int(parts[1]), false)
		"save":
			_save()
		_:
			push_error("unknown op " + op)


func _terrain_of(c: Vector2i) -> int:
	var td := layer.get_cell_tile_data(c)
	if td == null or td.terrain_set != 0:
		return -1
	return td.terrain


func _reterrain_around(changed: Array[Vector2i]) -> void:
	var changed_set := {}
	for c in changed:
		changed_set[c] = true
	var by_terrain := {}
	for c in changed:
		for dy in range(-1, 2):
			for dx in range(-1, 2):
				var n := c + Vector2i(dx, dy)
				if changed_set.has(n):
					continue
				var t := _terrain_of(n)
				if t >= 0:
					if not by_terrain.has(t):
						by_terrain[t] = {}
					by_terrain[t][n] = true
	for t in by_terrain:
		var cells: Array[Vector2i] = []
		cells.assign(by_terrain[t].keys())
		# set_cells_terrain_path keeps the change local; connect would also rewrite the neighbours' neighbours.
		for c in cells:
			layer.set_cells_terrain_connect([c], 0, t, true)


func _dump(r: Rect2i) -> void:
	var header := "      "
	for x in range(r.position.x, r.end.x):
		header += str(abs(x) % 10)
	print(header)
	for y in range(r.position.y, r.end.y):
		var line := "%5d " % y
		for x in range(r.position.x, r.end.x):
			line += _char(Vector2i(x, y))
		print(line)


func _char(c: Vector2i) -> String:
	if layer.get_cell_source_id(c) == -1:
		return "."
	var td := layer.get_cell_tile_data(c)
	var ac := layer.get_cell_atlas_coords(c)
	if layer.get_cell_source_id(c) == STONE_SOURCE and ac.y == 11 and ac.x <= 3:
		return "S"
	if td and td.terrain_set == 0 and td.terrain >= 0:
		return ["G", "g", "b"][td.terrain]
	if td and layer.tile_set.get_physics_layers_count() > 0 and td.get_collision_polygons_count(0) > 0:
		return "#"
	return "o"


func _save() -> void:
	var data := Marshalls.raw_to_base64(layer.tile_map_data)
	var f := FileAccess.open(scene_path, FileAccess.READ)
	var text := f.get_as_text()
	f.close()
	var lines := text.split("\n")
	var header := '[node name="%s"' % layer.name
	var parent := str(level.get_path_to(layer.get_parent()))
	var in_node := false
	var replaced := false
	for i in lines.size():
		var l: String = lines[i]
		if l.begins_with("[node "):
			in_node = l.begins_with(header) and (('parent="%s"' % parent) in l)
		elif in_node and l.begins_with("tile_map_data = PackedByteArray("):
			lines[i] = 'tile_map_data = PackedByteArray("%s")' % data
			replaced = true
			break
	if not replaced:
		push_error("tile_map_data line for %s not found" % layer.name)
		return
	f = FileAccess.open(scene_path, FileAccess.WRITE)
	f.store_string("\n".join(lines))
	f.close()
	print("saved ", scene_path)
