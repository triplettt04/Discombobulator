// Campfire rim light for the Discombobulator's rest-site rig, matching the painted rim the base characters' rest-site
// Spine loops carry (lime in Act 1, gold in Act 2, cyan in Act 3). Set on the Visuals node; every part sprite uses it
// through use_parent_material.
//
// A pixel is lit when it sits in a thin band just inside the sprite's edge on the side facing the fire: the dark
// outline (the outermost few texels) is kept, the band behind it is pushed to the rim colour. fire_dir is in screen
// (canvas) space; RestSiteFirelight.cs keeps it pointing at the fire, so rotated, mirrored and flipped parts all
// light on the correct side.
shader_type canvas_item;

uniform vec4 rim_color : source_color = vec4(0.855, 0.894, 0.275, 1.0);
uniform vec2 fire_dir = vec2(1.0, -0.35);
uniform float outline_texels = 3.0;   // left dark: the art's outline
uniform float band_texels = 3.0;      // lit band behind the outline
uniform float strength = 0.9;

varying vec2 local_dir;

void vertex() {
	mat2 m = mat2(MODEL_MATRIX[0].xy, MODEL_MATRIX[1].xy);
	local_dir = normalize(inverse(m) * normalize(fire_dir));
}

void fragment() {
	vec4 c = texture(TEXTURE, UV);
	vec2 step_uv = local_dir * TEXTURE_PIXEL_SIZE;
	float near_a = texture(TEXTURE, UV + step_uv * outline_texels).a;
	float far_a = texture(TEXTURE, UV + step_uv * (outline_texels + band_texels)).a;
	float rim = c.a * near_a * (1.0 - far_a) * strength;
	COLOR = vec4(mix(c.rgb, rim_color.rgb, clamp(rim, 0.0, 1.0)), c.a);
}
