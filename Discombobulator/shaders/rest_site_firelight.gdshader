// Campfire rim light for the Discombobulator's rest-site rig, matching the painted rim the base characters' rest-site
// Spine loops carry (lime in Act 1, gold in Act 2, cyan in Act 3). Two materials use it: one on the Visuals node (the
// gnome) and one on the Gun node (the contraption); every part sprite picks it up through use_parent_material.
//
// A pixel is lit when it sits in a thin band just inside the sprite's edge on the side facing the fire: the dark
// outline (the outermost few texels) is kept, the band behind it is pushed to the rim colour. fire_dir is in screen
// (canvas) space; RestSiteRig.cs keeps it pointing at the fire, so rotated, mirrored and flipped parts all light on
// the correct side, and fades glow to 0 when the room puts the fire out (as the base characters' light_off track does).
//
// Back row only (mask_on = 1): pixels over the background log are hidden, so the room's own log shows in front of the
// contraption. The log's texture and inverse canvas transform are passed in by RestSiteRig.cs.
shader_type canvas_item;

uniform vec4 rim_color : source_color = vec4(0.855, 0.894, 0.275, 1.0);
uniform vec2 fire_dir = vec2(1.0, -0.35);
uniform float outline_texels = 3.0;   // left dark: the art's outline
uniform float band_texels = 3.0;      // lit band behind the outline
uniform float strength = 0.9;
uniform float glow = 1.0;             // 1 = fire lit, 0 = fire out

uniform float mask_on = 0.0;
uniform sampler2D mask_tex : filter_linear;
uniform vec2 mask_ix = vec2(1.0, 0.0);   // inverse of the log's canvas transform (columns x, y, origin)
uniform vec2 mask_iy = vec2(0.0, 1.0);
uniform vec2 mask_io = vec2(0.0, 0.0);
uniform vec2 mask_size = vec2(1.0, 1.0); // the log TextureRect's size

varying vec2 local_dir;
varying vec2 world_pos;
varying vec4 modulate;

void vertex() {
	mat2 m = mat2(MODEL_MATRIX[0].xy, MODEL_MATRIX[1].xy);
	local_dir = normalize(inverse(m) * normalize(fire_dir));
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
	modulate = COLOR;
}

void fragment() {
	vec4 c = texture(TEXTURE, UV);
	vec2 step_uv = local_dir * TEXTURE_PIXEL_SIZE;
	float near_a = texture(TEXTURE, UV + step_uv * outline_texels).a;
	float far_a = texture(TEXTURE, UV + step_uv * (outline_texels + band_texels)).a;
	float rim = c.a * near_a * (1.0 - far_a) * strength * glow;
	vec4 col = vec4(mix(c.rgb, rim_color.rgb, clamp(rim, 0.0, 1.0)), c.a) * modulate;
	if (mask_on > 0.5) {
		vec2 muv = (mask_ix * world_pos.x + mask_iy * world_pos.y + mask_io) / mask_size;
		if (muv.x >= 0.0 && muv.x <= 1.0 && muv.y >= 0.0 && muv.y <= 1.0) {
			col.a *= 1.0 - smoothstep(0.3, 0.7, texture(mask_tex, muv).a);
		}
	}
	COLOR = col;
}
