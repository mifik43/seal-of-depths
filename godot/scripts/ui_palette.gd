class_name ExpeditionUIPalette
extends RefCounted
## A shared visual language. Colors never affect a gameplay rule.
const INK:=Color("#0c172d")
const PANEL:=Color("#14243f")
const TEXT:=Color("#f1f5ff")
const MUTED:=Color("#acc2dc")
const GOLD:=Color("#ffd36c")
const JADE:=Color("#54e0b0")
const AQUA:=Color("#54ceff")
const VIOLET:=Color("#bb9bff")
const RUBY:=Color("#ff8588")
const NAV:={"hero":"#eec46b","inventory":"#6cdeae","party":"#aab0ff","map":"#6ed3f0","world":"#9de2b1","system":"#c3a9ff"}
const ACTION:={"attack":"#ff9b67","skill":"#c49bff","guard":"#54d4ee","dodge":"#81dbb4","potion":"#ff8588","ether":"#68caff","retreat":"#f1a5a1","interact":"#f6d46f","run_toggle":"#64dea8","field_ability_1":"#b9a2ff","field_ability_2":"#75c6ff","target_lock":"#7ad9ed","pet_tame":"#a3dea0"}
static var icons:Dictionary={}
static func color(id:String)->Color:
	return Color(NAV.get(id,ACTION.get(id,"#68cbd1")))
static func box(tint:Color,fill:Color,radius:int=10,width:int=1)->StyleBoxFlat:
	var b:=StyleBoxFlat.new()
	b.bg_color=fill
	b.border_color=tint
	b.set_border_width_all(width)
	b.set_corner_radius_all(radius)
	b.set_content_margin_all(9)
	return b
static func paint(b:Button,tint:Color,emphasis:bool=false)->void:
	var normal:=INK.lerp(tint,.16 if emphasis else .09)
	var hover:=INK.lerp(tint,.29)
	var pressed:=INK.lerp(tint,.40)
	b.add_theme_stylebox_override("normal",box(tint.darkened(.40),normal,9))
	b.add_theme_stylebox_override("hover",box(tint,hover,9,2))
	b.add_theme_stylebox_override("pressed",box(tint,pressed,9,2))
	b.add_theme_stylebox_override("hover_pressed",box(tint,pressed,9,2))
	b.add_theme_stylebox_override("disabled",box(Color("#34455f"),Color("#111d30"),9))
	var focus:=box(tint,Color(0,0,0,0),9,2)
	b.add_theme_stylebox_override("focus",focus)
	b.add_theme_color_override("font_color",tint.lightened(.20))
	b.add_theme_color_override("font_hover_color",TEXT)
	b.add_theme_color_override("font_pressed_color",TEXT)
	b.add_theme_color_override("font_disabled_color",Color("#8292aa"))
static func icon(id:String,tint:Color)->Texture2D:
	var key:=id+tint.to_html()
	if icons.has(key):return icons[key]
	var path:String={
		"hero":'<circle cx="24" cy="13" r="7"/><path d="M10 41v-7c0-8 6-13 14-13s14 5 14 13v7z"/><path d="M17 28l7 7 7-7"/>',
		"inventory":'<path d="M16 12V8h16v4M10 18l6-6h16l6 6 3 23H7zM14 24h20v11H14zM22 24h4v11"/>',
		"party":'<circle cx="16" cy="13" r="6"/><circle cx="32" cy="17" r="5"/><path d="M4 40v-7c0-8 5-13 12-13s12 5 12 13v7zM29 25c7-2 15 3 15 10v5H32"/>',
		"map":'<path d="M5 10l13-5 12 6 13-5v32l-13 5-12-6-13 5zM18 5v32M30 11v32"/><circle cx="30" cy="23" r="3"/>',
		"world":'<circle cx="24" cy="24" r="18"/><ellipse cx="24" cy="24" rx="8" ry="18"/><path d="M7 17h34M7 31h34"/>',
		"system":'<path d="M8 12h32M8 24h32M8 36h32"/><circle cx="17" cy="12" r="4" fill="currentColor"/><circle cx="31" cy="24" r="4" fill="currentColor"/><circle cx="21" cy="36" r="4" fill="currentColor"/>',
		"attack":'<path d="M8 40l12-12M28 20L40 8M18 15l15 15M9 10l9 1 19 24-2 5-5-2L7 18z"/>',
		"skill":'<path d="M24 4l5 14 15 6-15 5-5 15-5-15-15-5 15-6z"/>',
		"guard":'<path d="M24 5l16 8v12c0 9-7 15-16 19C15 40 8 34 8 25V13zM24 12v23"/>',
		"dodge":'<path d="M7 13l12 11L7 35M24 13l12 11-12 11"/>',
		"interact":'<path d="M24 5l17 19-17 19L7 24zM24 15v18M15 24h18"/>',
		"potion":'<path d="M17 5h14v12l9 12v13H8V29l9-12zM24 25v12M18 31h12"/>',
		"ether":'<path d="M24 5l14 18-14 20L10 23zM24 14l6 10-6 10-6-10z"/>',
		"retreat":'<path d="M20 9L5 24l15 15M5 24h36"/>'
	}.get(id,'<circle cx="24" cy="24" r="15"/><path d="M24 13v22M13 24h22"/>')
	var svg:='<svg xmlns="http://www.w3.org/2000/svg" width="48" height="48" viewBox="0 0 48 48"><g fill="none" stroke="#'+tint.to_html(false)+'" stroke-width="2.8" stroke-linecap="round" stroke-linejoin="round" color="#'+tint.to_html(false)+'">'+path+'</g></svg>'
	var img:=Image.new()
	if img.load_svg_from_string(svg)!=OK:return null
	var tex:=ImageTexture.create_from_image(img)
	icons[key]=tex
	return tex
