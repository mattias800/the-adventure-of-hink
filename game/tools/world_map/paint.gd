extends Node
## Paints the world map's tile layers from its ASCII map. Run by tools/world_map/build.py --paint:
##
##   Godot --headless --path game res://tools/world_map/paint.tscn -- map=res://...txt scene=res://...tscn
##
## build.py writes the scene with empty layers; this fills them and writes each layer's
## tile_map_data line back into the .tscn.

## Overworld_01_alt_2.tres: terrain set 0 (roads, trees, walls), set 2 (ground). The lakes tileset
## has one terrain, water with a beach.
const TERRAIN := {
	"=": [0, 0], "b": [0, 6], "T": [0, 4], "P": [0, 5], "H": [0, 7], "#": [0, 8],
	",": [2, 0], ":": [2, 2], "%": [2, 5], "~": [0, 0],
}
## Mountains: a 2x2 peak, small rocks for the cells left over, and the two 4x2 landmarks.
const PEAK := Vector2i(15, 27)
const ROCKS := [Vector2i(25, 27), Vector2i(26, 27)]
const CRATER := Vector2i(21, 27)
const SNOW_PEAK_TOP := [Vector2i(22, 30), Vector2i(23, 30)]
const SNOW_PEAK_BOTTOM := Vector2i(21, 31)

## The village's houses, as they were and burnt (the same houses, damaged), used in turn.
const HOUSES := [Vector2i(32, 12), Vector2i(36, 12), Vector2i(33, 12), Vector2i(37, 12), Vector2i(34, 12), Vector2i(38, 12)]
const HOUSES_BURNT := [Vector2i(32, 29), Vector2i(36, 29), Vector2i(33, 29), Vector2i(37, 29), Vector2i(34, 29), Vector2i(38, 29)]

## Cells painted past the map's edges, so water and forests run on instead of closing at the edge.
const MARGIN := 3
## Ground under roads and portals: the most common of these among the neighbours.
const SOILS := [",", ":", "%"]

var grid: Array[String] = []
var gates := {}
var portals := {}


func _ready() -> void:
	var args := {}
	for a in OS.get_cmdline_user_args():
		var kv := a.split("=", true, 1)
		if kv.size() == 2:
			args[kv[0]] = kv[1]
	read_map(args["map"])
	var scene_path: String = args["scene"]
	var root: Node = load(scene_path).instantiate()

	var every := cells_where(func(_c): return true)
	var ground: TileMapLayer = root.get_node("Ground")
	for c in every:
		ground.set_cell(c, 0, Vector2i(posmod(c.x * 7 + c.y * 13 + c.x * c.y, 7), 0))

	var under := func(glyph: String): return func(c): return glyph_at(c) == glyph or \
		(gates.has(glyph_at(c)) and gates[glyph_at(c)]["under"] == glyph)
	var soil := soil_map()
	for g in SOILS:
		paint(root.get_node("Ash" if g == "," else "Soil"), cells_where(func(c): return soil.get(c, "") == g), g)
	var water := cells_where(func(c): return under.call("~").call(c) or glyph_at(c) == "b" or \
		(portals.has(glyph_at(c)) and portals[glyph_at(c)].has("water")))
	paint(root.get_node("Water"), water, "~")
	paint(root.get_node("Trees"), cells_where(func(c): return glyph_at(c) == "T"), "T")
	paint(root.get_node("DeadTrees"), cells_where(func(c): return glyph_at(c) == "P"), "P")
	paint(root.get_node("Buildings"), cells_where(func(c): return glyph_at(c) == "#"), "#")
	paint(root.get_node("Mountains"), cells_where(func(c): return glyph_at(c) in ["^", "V", "S"]), "^")

	# The village's houses, as it was and burnt.
	var village := cells_where(func(c): return glyph_at(c) == "H" or \
		(portals.has(glyph_at(c)) and portals[glyph_at(c)].get("icon") == "village"))
	for i in village.size():
		root.get_node("Village").set_cell(village[i], 0, HOUSES[i % HOUSES.size()])
		root.get_node("VillageBurnt").set_cell(village[i], 0, HOUSES_BURNT[i % HOUSES_BURNT.size()])

	# A broken bridge's end: the tile of a bridge that goes on into the water, alone.
	var scratch := TileMapLayer.new()
	scratch.tile_set = root.get_node("Bridges").tile_set
	for c in cells_where(func(c): return portals.has(glyph_at(c)) and portals[glyph_at(c)].has("bridge")):
		for d in [Vector2i.UP, Vector2i.DOWN, Vector2i.LEFT, Vector2i.RIGHT]:
			if c + d in water:
				scratch.clear()
				scratch.set_cells_terrain_connect([c, c + d, c + d * 2], 0, 6)
				root.get_node("Bridges").set_cell(c, 0, scratch.get_cell_atlas_coords(c), scratch.get_cell_alternative_tile(c))
				break
	scratch.free()

	# Each path on its own layers: road, bridge, and what stands there while it is closed.
	for path in root.get_node("Paths").get_children():
		var road := []
		var bridge := []
		var closed := {}
		for p: Vector2 in path.get("Points"):
			var c := Vector2i(int(p.x) / 16, int(p.y) / 16)
			var g := glyph_at(c)
			if g == "b" or (gates.has(g) and gates[g]["look"] == "b") or (portals.has(g) and portals[g].has("bridge")):
				bridge.append(c)
			else:
				road.append(c)
			if gates.has(g) and gates[g]["closed"] != "":
				closed[gates[g]["closed"]] = closed.get(gates[g]["closed"], []) + [c]
		paint(path.get_node("Road"), road, "=")
		if path.has_node("Bridge"):
			paint(path.get_node("Bridge"), bridge, "b")
		for look in closed:
			paint(path.get_node("Closed"), closed[look], look)

	save_layers(root, scene_path)
	get_tree().quit()


func read_map(path: String) -> void:
	for line in FileAccess.get_file_as_string(path).split("\n"):
		line = line.strip_edges(false, true)
		if line.begins_with(";"):
			var words := line.substr(1).split(" ", false)
			if words.size() > 2 and words[0] == "gate":
				var g := {"under": ".", "closed": "", "look": "="}
				for w in words.slice(3):
					var kv := w.split("=", true, 1)
					if kv.size() == 2:
						g[kv[0]] = kv[1]
				gates[words[1]] = g
			elif words.size() > 2 and words[0] == "portal":
				var p := {"name": words[2]}
				for w in words.slice(3):
					var kv := w.split("=", true, 1)
					p[kv[0]] = kv[1] if kv.size() == 2 else true
				portals[words[1]] = p
		elif line != "":
			grid.append(line)


## Past the edges, the nearest edge cell (portals and gates excepted).
func glyph_at(c: Vector2i) -> String:
	var inside := c.y >= 0 and c.y < grid.size() and c.x >= 0 and c.x < grid[0].length()
	var g := grid[clampi(c.y, 0, grid.size() - 1)][clampi(c.x, 0, grid[0].length() - 1)]
	if not inside and (portals.has(g) or gates.has(g)):
		return "."
	return g


func cells_where(pred: Callable) -> Array:
	var out := []
	for y in range(-MARGIN, grid.size() + MARGIN):
		for x in range(-MARGIN, grid[0].length() + MARGIN):
			if pred.call(Vector2i(x, y)):
				out.append(Vector2i(x, y))
	return out


## Which soil each cell has: its own glyph, or for roads, portals and gates in a soil patch, the
## soil most of their neighbours have (so a road doesn't cut the patch in two).
func soil_map() -> Dictionary:
	var soil := {}
	for c in cells_where(func(c): return glyph_at(c) in SOILS):
		soil[c] = glyph_at(c)
	var between := cells_where(func(c): return glyph_at(c) == "=" or portals.has(glyph_at(c)) or gates.has(glyph_at(c)))
	for _pass in 4:
		for c in between:
			var count := {}
			for dy in [-1, 0, 1]:
				for dx in [-1, 0, 1]:
					var n: String = soil.get(c + Vector2i(dx, dy), "")
					if n != "":
						count[n] = count.get(n, 0) + 1
			for g in count:
				if count[g] >= 3:
					soil[c] = g
	return soil


func paint(layer: TileMapLayer, cells: Array, glyph: String) -> void:
	if cells.is_empty() or glyph == "":
		return
	if glyph == "^":
		paint_mountains(layer, cells)
		return
	var t: Array = TERRAIN[glyph]
	var typed: Array[Vector2i] = []
	typed.assign(cells)
	layer.set_cells_terrain_connect(typed, t[0], t[1])
	# A cell on its own (a one-cell bridge or palisade) gets no tile: paint it as the middle of a short
	# line through it, on a scratch layer, and take that tile. The line runs along its neighbours in
	# cells, or across the road for what stands on it.
	for c: Vector2i in cells:
		if layer.get_cell_source_id(c) != -1:
			continue
		var along := Vector2i.DOWN
		for d in [Vector2i.LEFT, Vector2i.RIGHT]:
			if c + d in cells or (glyph != "b" and (portals.has(glyph_at(c + d)) or glyph_at(c + d) in ["=", "b"])):
				along = Vector2i.RIGHT
		if glyph in ["H", "T", "#"]:
			along = Vector2i(along.y, along.x)
		var scratch := TileMapLayer.new()
		scratch.tile_set = layer.tile_set
		scratch.set_cells_terrain_connect([c - along, c, c + along], t[0], t[1])
		layer.set_cell(c, scratch.get_cell_source_id(c), scratch.get_cell_atlas_coords(c), scratch.get_cell_alternative_tile(c))
		scratch.free()


func paint_mountains(layer: TileMapLayer, cells: Array) -> void:
	var left := {}
	for c in cells:
		left[c] = true
	# The landmarks first: the top-left cell of each 4x2 block of V or S.
	for c in cells:
		for glyph in ["V", "S"]:
			if glyph_at(c) == glyph and glyph_at(c + Vector2i.LEFT) != glyph and glyph_at(c + Vector2i.UP) != glyph:
				for dy in 2:
					for dx in 4:
						left.erase(c + Vector2i(dx, dy))
				if glyph == "V":
					for dy in 2:
						for dx in 4:
							layer.set_cell(c + Vector2i(dx, dy), 0, CRATER + Vector2i(dx, dy))
				else:
					for dx in 4:
						layer.set_cell(c + Vector2i(dx, 1), 0, SNOW_PEAK_BOTTOM + Vector2i(dx, 0))
					layer.set_cell(c + Vector2i(1, 0), 0, SNOW_PEAK_TOP[0])
					layer.set_cell(c + Vector2i(2, 0), 0, SNOW_PEAK_TOP[1])
					left[c] = true
					left[c + Vector2i(3, 0)] = true
	# Then 2x2 peaks wherever a whole aligned block is mountain, rocks elsewhere.
	for c in left.keys():
		if c.x % 2 == 0 and c.y % 2 == 0:
			var block := [c, c + Vector2i(1, 0), c + Vector2i(0, 1), c + Vector2i(1, 1)]
			if block.all(func(b): return left.has(b)):
				for i in 4:
					layer.set_cell(block[i], 0, PEAK + Vector2i(i % 2, i / 2))
				for b in block:
					left.erase(b)
	for c in left.keys():
		layer.set_cell(c, 0, ROCKS[posmod(c.x * 3 + c.y, ROCKS.size())])


func save_layers(root: Node, scene_path: String) -> void:
	var lines := FileAccess.get_file_as_string(scene_path).split("\n")
	var layers := []
	collect_layers(root, layers)
	for layer: TileMapLayer in layers:
		var parent_path := str(root.get_path_to(layer.get_parent()))
		var header := '[node name="%s" type="TileMapLayer" parent="%s"]' % [layer.name, parent_path]
		var at := lines.find(header)
		if at < 0:
			push_error("layer %s not found in the scene" % header)
			continue
		for i in range(at + 1, lines.size()):
			if lines[i].begins_with("tile_map_data = "):
				var data := layer.tile_map_data
				lines[i] = 'tile_map_data = PackedByteArray("%s")' % (Marshalls.raw_to_base64(data) if data.size() > 0 else "AAA=")
				break
	var f := FileAccess.open(scene_path, FileAccess.WRITE)
	f.store_string("\n".join(lines))
	print("painted %d layers" % layers.size())


func collect_layers(node: Node, out: Array) -> void:
	for child in node.get_children():
		if child is TileMapLayer:
			out.append(child)
		collect_layers(child, out)
