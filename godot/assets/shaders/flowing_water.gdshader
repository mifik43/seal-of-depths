shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;

// Four travelling wave slopes in world metres. Normal gradients transform
// into view space, so highlights move coherently across the actual basin.
varying vec3 world_pos;
uniform vec3 deep_tint : source_color = vec3(0.055, 0.105, 0.112);
uniform vec3 edge_tint : source_color = vec3(0.27, 0.34, 0.39);
uniform float wave_scale : hint_range(0.1, 3.0) = 1.0;
uniform float water_roughness : hint_range(0.06, 0.5) = 0.14;
void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    vec2 p = world_pos.xz * wave_scale;
    vec2 d0 = normalize(vec2(0.83,0.56));
    vec2 d1 = normalize(vec2(-0.31,0.95));
    vec2 d2 = normalize(vec2(0.63,-0.77));
    vec2 d3 = normalize(vec2(-0.98,0.19));
    float a0 = dot(p,d0)*7.6 - TIME*2.7;
    float a1 = dot(p,d1)*15.9 - TIME*3.1;
    float a2 = dot(p,d2)*24.1 - TIME*4.8;
    float a3 = dot(p,d3)*3.9 - TIME*1.35;
    vec2 slope = .075*d0*cos(a0)+.032*d1*cos(a1)
               + .017*d2*cos(a2)+.052*d3*cos(a3);
    vec3 world_up_view = normalize((VIEW_MATRIX * vec4(0.,1.,0.,0.)).xyz);
    float horizontal = smoothstep(.2,.8,abs(dot(normalize(NORMAL),world_up_view)));
    vec3 wave_view = normalize((VIEW_MATRIX * vec4(-slope.x,1.,-slope.y,0.)).xyz);
    NORMAL = normalize(mix(NORMAL, wave_view, horizontal*.72));
    float f = pow(1.0-clamp(abs(dot(NORMAL,VIEW)),0.0,1.0),5.0);
    float ripple = sin(a0)*.05 + sin(a1)*.025 + sin(a3)*.035;
    ALBEDO=mix(deep_tint*(1.0+ripple),edge_tint,f*.82);
    ROUGHNESS=clamp(water_roughness+abs(slope.x+slope.y)*.18,.08,.42);
    METALLIC=0.0;
    SPECULAR=.6;
}
