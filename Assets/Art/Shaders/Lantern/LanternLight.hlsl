// Lantern light for the unlit PS1 shaders (Curse of Mökki). Set every frame by LanternLight.cs:
//   _LanternPosition  xyz = lantern position (world), w = 1 on / 0 off
//   _LanternColor     rgb = colour × intensity (flicker included)
//   _LanternParams    x = range (m), y = falloff power, z = bands (0 = smooth, 3–5 = PS1 steps), w = wrap (0 = hard sides … 1 = no shading)
// Used by a Custom Function node (File, function name "Lantern") in the *_Lantern shader graphs:
//   input  PositionWS (Position node, World)
//   output Light (added to the vertex colour before it multiplies the texture)
#ifndef CURSE_LANTERN_LIGHT_INCLUDED
#define CURSE_LANTERN_LIGHT_INCLUDED

float4 _LanternPosition;
float4 _LanternColor;
float4 _LanternParams;

void Lantern_float(float3 PositionWS, float3 Normal, out float4 Light)
{
    Light = float4(0, 0, 0, 0);
#if !defined(SHADERGRAPH_PREVIEW)
    if (_LanternPosition.w < 0.5) return;

    float3 toLight = _LanternPosition.xyz - PositionWS;
    float dist = length(toLight);
    float range = max(_LanternParams.x, 0.001);

    // Distance fade: 1 at the lantern, 0 at Range.
    float atten = saturate(1.0 - dist / range);
    atten = pow(atten, max(_LanternParams.y, 0.01));

    // Optional PS1-style steps instead of a smooth fade.
    float bands = _LanternParams.z;
    if (bands >= 1.0) atten = floor(atten * bands + 0.5) / bands;

    // Faceted (flat) surface normal from screen-space derivatives: low-poly look, no mesh normals needed.
    // float3 n = normalize(cross(ddy(PositionWS), ddx(PositionWS)));
    float3 n = Normal;
    float3 l = toLight / max(dist, 1e-4);
    float facing = abs(dot(n, l));            // abs: works for both sides (foliage cards)
    float shade = lerp(facing, 1.0, saturate(_LanternParams.w));

    Light = float4(_LanternColor.rgb * atten * shade, 0);
#endif
}

#endif
