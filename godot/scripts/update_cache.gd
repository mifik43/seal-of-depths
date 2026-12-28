class_name ExpeditionUpdateCache
extends RefCounted
## Only the four explicitly named files in a private updater directory
## are touched. No directory walks, wildcard cleanup or game-save access.
const CACHE:="user://android-update"
const MARKER:="manifest.json"
const PARTIAL:="update.partial"
const CHUNK:="chunk.partial"
const READY:="verified.apk"
const BUFFER_SIZE:=256*1024
var path:String
var manifest:Dictionary={}
var received:int=0
var next_index:int=0
var last_error:String=""

func _init(base:String=CACHE)->void:
	path=base

func file(name:String)->String:
	assert(name in [MARKER,PARTIAL,CHUNK,READY])
	return path.path_join(name)

func remove(name:String)->void:
	if FileAccess.file_exists(file(name)):
		DirAccess.remove_absolute(file(name))

func clear()->void:
	for name in [CHUNK,PARTIAL,READY,MARKER]:
		remove(name)
	received=0
	next_index=0

func discard_installed(installed:int)->void:
	var data:Variant=JSON.parse_string(FileAccess.get_file_as_string(file(MARKER))) if FileAccess.file_exists(file(MARKER)) else null
	if typeof(data)==TYPE_DICTIONARY and typeof(data.get("version_code")) in [TYPE_INT,TYPE_FLOAT] and int(data.version_code)<=installed:
		clear()

func prepare(data:Dictionary)->bool:
	last_error=""
	manifest=data.duplicate(true)
	if DirAccess.make_dir_recursive_absolute(path)!=OK:
		last_error="cache_directory";return false
	remove(CHUNK)
	var marker:=JSON.stringify(manifest)
	if not FileAccess.file_exists(file(MARKER)) or FileAccess.get_file_as_string(file(MARKER))!=marker:
		clear()
		var out:=FileAccess.open(file(MARKER),FileAccess.WRITE)
		if out==null:
			last_error="cache_marker_open";return false
		out.store_string(marker)
		out.flush()
		var marker_error:=out.get_error()
		out.close()
		if marker_error!=OK:
			last_error="cache_marker_write";return false
	received=0
	next_index=0
	# A complete APK is still re-hashed before using it again.
	if FileAccess.file_exists(file(READY)):
		if length(READY)==int(manifest.size):
			received=int(manifest.size);next_index=manifest.chunks.size()
			return true
		remove(READY)
	if FileAccess.file_exists(file(PARTIAL)):
		var n:=length(PARTIAL)
		var total:=0
		for i in range(manifest.chunks.size()):
			if n==total:
				received=total;next_index=i;return true
			total+=int(manifest.chunks[i].size)
		if n==total:
			received=total;next_index=manifest.chunks.size();return true
		# Interrupted append did not finish a full chunk. Restart rather
		# than trusting an incomplete boundary.
		remove(PARTIAL)
	return true

func length(name:String)->int:
	var handle:=FileAccess.open(file(name),FileAccess.READ)
	if handle==null:return -1
	var n:=handle.get_length()
	handle.close()
	return n

func accept_chunk()->bool:
	last_error=""
	if next_index>=manifest.chunks.size():
		last_error="unexpected_chunk";return false
	var expected:=int(manifest.chunks[next_index].size)
	if length(CHUNK)!=expected:
		last_error="chunk_size";remove(CHUNK);return false
	var src:=FileAccess.open(file(CHUNK),FileAccess.READ)
	var dst:=FileAccess.open(file(PARTIAL),FileAccess.READ_WRITE if received>0 else FileAccess.WRITE)
	if src==null or dst==null:
		if src!=null:src.close()
		if dst!=null:dst.close()
		last_error="chunk_open";return false
	if received>0 and dst.get_length()!=received:
		src.close();dst.close();last_error="partial_size";return false
	dst.seek(received)
	var remaining:=expected
	while remaining>0:
		var data:=src.get_buffer(mini(remaining,BUFFER_SIZE))
		if data.is_empty():break
		dst.store_buffer(data)
		if dst.get_error()!=OK:break
		remaining-=data.size()
	dst.flush()
	var ok:=remaining==0 and dst.get_error()==OK and dst.get_position()==received+expected
	if not ok:
		# Preserve the previous completed boundary, if storage allows it.
		# On restart prepare() independently checks exact boundaries.
		if dst.resize(received)==OK:dst.flush()
	src.close();dst.close()
	remove(CHUNK)
	if not ok:
		last_error="chunk_write";return false
	received+=expected;next_index+=1
	return true

func completed_file()->String:
	return READY if FileAccess.file_exists(file(READY)) else PARTIAL

func verify_complete()->bool:
	if received!=int(manifest.size) or next_index!=manifest.chunks.size():return false
	var name:=completed_file()
	if length(name)!=received:return false
	var input:=FileAccess.open(file(name),FileAccess.READ)
	if input==null:return false
	var prefix:=input.get_buffer(4)
	input.close()
	return prefix==PackedByteArray([80,75,3,4]) and FileAccess.get_sha256(file(name))==String(manifest.sha256)

func finalize()->bool:
	last_error=""
	if not verify_complete():
		clear();last_error="apk_sha256_or_size";return false
	if completed_file()==READY:return true
	if DirAccess.rename_absolute(file(PARTIAL),file(READY))!=OK:
		last_error="apk_rename";return false
	return true
