extends SceneTree

func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() != 2:
		push_error("Usage: pack.gd <source_dir> <output_pck>")
		quit(1)
		return

	var source_dir := args[0]
	var output_pck := args[1]
	var packer := PCKPacker.new()
	var start_error := packer.pck_start(output_pck)
	if start_error != OK:
		push_error("Failed to start pck: %s" % error_string(start_error))
		quit(start_error)
		return

	var files: PackedStringArray = []
	_collect_files(source_dir, source_dir, files)
	files.sort()

	for relative_path in files:
		var absolute_path := source_dir.path_join(relative_path)
		var add_error := packer.add_file("res://%s" % relative_path, absolute_path)
		if add_error != OK:
			push_error("Failed to add %s: %s" % [relative_path, error_string(add_error)])
			quit(add_error)
			return

	var flush_error := packer.flush()
	if flush_error != OK:
		push_error("Failed to finalize pck: %s" % error_string(flush_error))
		quit(flush_error)
		return

	print("Packed %d files into %s" % [files.size(), output_pck])
	quit(0)

func _collect_files(root_dir: String, current_dir: String, files: PackedStringArray) -> void:
	var dir := DirAccess.open(current_dir)
	if dir == null:
		return

	dir.list_dir_begin()
	while true:
		var entry := dir.get_next()
		if entry.is_empty():
			break
		if entry == "." or entry == "..":
			continue

		var absolute_path := current_dir.path_join(entry)
		if dir.current_is_dir():
			_collect_files(root_dir, absolute_path, files)
			continue

		var relative_path := absolute_path.trim_prefix(root_dir + "/")
		files.append(relative_path)
	dir.list_dir_end()
