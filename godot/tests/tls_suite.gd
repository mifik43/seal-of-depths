extends SceneTree
func _initialize()->void:
	call_deferred("run")
func run()->void:
	var cert:=X509Certificate.new()
	if cert.load(OS.get_environment("SEAL_TEST_CERT"))!=OK:
		printerr("FAIL: TLS fixture certificate")
		quit(1)
		return
	var peer:=WebSocketPeer.new()
	if peer.connect_to_url("wss://127.0.0.1:19082/rpg",TLSOptions.client(cert))!=OK:
		printerr("FAIL: WSS connect")
		quit(1)
		return
	var deadline:=Time.get_ticks_msec()+6000
	while Time.get_ticks_msec()<deadline:
		peer.poll()
		if peer.get_ready_state()==WebSocketPeer.STATE_OPEN:
			break
		await create_timer(0.05).timeout
	if peer.get_ready_state()!=WebSocketPeer.STATE_OPEN:
		printerr("FAIL: TLS handshake")
		quit(1)
		return
	peer.send_text(JSON.stringify({"type":"join","version":ExpeditionNetworkRules.VERSION,"room":"TLSQA","name":"TLS Test","role":"warrior"}))
	while Time.get_ticks_msec()<deadline:
		peer.poll()
		while peer.get_available_packet_count()>0:
			var data:Variant=JSON.parse_string(peer.get_packet().get_string_from_utf8())
			if typeof(data)==TYPE_DICTIONARY and data.get("type")=="snapshot":
				peer.close()
				print("TLS TESTS: 1/1 passed")
				quit(0)
				return
		await create_timer(0.05).timeout
	printerr("FAIL: encrypted connection did not receive world snapshot")
	quit(1)
