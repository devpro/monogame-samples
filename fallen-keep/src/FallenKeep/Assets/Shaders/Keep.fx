// Light of the keep: a pale sun under a storm, mist that lies low, wind in the grass, and the finish of the whole picture.

#define VS vs_3_0
#define PS ps_3_0

#define BONES 60
#define LAMPS 16
// is how many lamps the simple light knows
#define FEW_LAMPS 5

static const float PI = 3.14159265;

float4x4 World;
float4x4 ViewProjection;
float4x3 Bones[BONES];
float3 Eye;
float Time;

float3 SunDirection;
float3 SunColor;
float3 SkyLight;
float3 GroundLight;

float FogDensity;
float FogLevel;
float FogFall;
float3 FogCool;
float3 FogWarm;

float4x4 NearShadow;
float4x4 FarShadow;

// holds the place of each light, and its reach
float4 LampPlaces[LAMPS];
float3 LampColors[LAMPS];

float3 Knight;
float3 Tint;
float Shine;
float GrassReach;
float GrassShare;
float ShadowSize;
// is one divided by the size above, because a division here would move the edges of the shadows a little
float ShadowTexel;

// says how the picture is finished
float2 Texel;
float2 Direction;
float Fade;
float4x4 SkyTurn;

texture ColorMap;
texture NormalMap;
texture SurfaceMap;
texture RockColor;
texture RockNormal;
texture PathColor;
texture PathNormal;
texture NoiseMap;
texture NearMap;
texture FarMap;

sampler2D ColorSampler = sampler_state { Texture = <ColorMap>; MinFilter = Anisotropic; MagFilter = Linear; MipFilter = Linear; MaxAnisotropy = 16; AddressU = Wrap; AddressV = Wrap; };
sampler2D NormalSampler = sampler_state { Texture = <NormalMap>; MinFilter = Anisotropic; MagFilter = Linear; MipFilter = Linear; MaxAnisotropy = 16; AddressU = Wrap; AddressV = Wrap; };
sampler2D SurfaceSampler = sampler_state { Texture = <SurfaceMap>; MinFilter = Anisotropic; MagFilter = Linear; MipFilter = Linear; MaxAnisotropy = 16; AddressU = Wrap; AddressV = Wrap; };
sampler2D RockColorSampler = sampler_state { Texture = <RockColor>; MinFilter = Anisotropic; MagFilter = Linear; MipFilter = Linear; MaxAnisotropy = 16; AddressU = Wrap; AddressV = Wrap; };
sampler2D RockNormalSampler = sampler_state { Texture = <RockNormal>; MinFilter = Anisotropic; MagFilter = Linear; MipFilter = Linear; MaxAnisotropy = 16; AddressU = Wrap; AddressV = Wrap; };
sampler2D PathColorSampler = sampler_state { Texture = <PathColor>; MinFilter = Anisotropic; MagFilter = Linear; MipFilter = Linear; MaxAnisotropy = 16; AddressU = Wrap; AddressV = Wrap; };
sampler2D PathNormalSampler = sampler_state { Texture = <PathNormal>; MinFilter = Anisotropic; MagFilter = Linear; MipFilter = Linear; MaxAnisotropy = 16; AddressU = Wrap; AddressV = Wrap; };
sampler2D NoiseSampler = sampler_state { Texture = <NoiseMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Linear; AddressU = Wrap; AddressV = Wrap; };
sampler2D NearSampler = sampler_state { Texture = <NearMap>; MinFilter = Point; MagFilter = Point; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D FarSampler = sampler_state { Texture = <FarMap>; MinFilter = Point; MagFilter = Point; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D ScreenSampler = sampler_state { Texture = <ColorMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D BloomSampler = sampler_state { Texture = <NormalMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };

float3 ToLight(float3 color)
{
    return pow(abs(color), 2.2);
}

float Noise(float2 place)
{
    return tex2D(NoiseSampler, place).r;
}

float ReadShadow(sampler2D map, float4x4 projection, float3 place, float bias, bool isFull, out float inside)
{
    float4 spot = mul(float4(place, 1), projection);
    float2 uv = spot.xy * float2(0.5, -0.5) + 0.5;
    float2 edge = abs(spot.xy);
    inside = saturate((0.96 - max(edge.x, edge.y)) * 16);
    float light = 0;
    // mixes the places around with their share, so that the border of a shadow is soft and does not crawl
    float2 grid = uv * ShadowSize - 0.5;
    float2 part = frac(grid);
    float2 corner = (floor(grid) + 0.5) * ShadowTexel;
    if (!isFull)
    {
        float4 four;
        four.x = step(spot.z - bias, tex2Dlod(map, float4(corner, 0, 0)).r);
        four.y = step(spot.z - bias, tex2Dlod(map, float4(corner + float2(1, 0) * ShadowTexel, 0, 0)).r);
        four.z = step(spot.z - bias, tex2Dlod(map, float4(corner + float2(0, 1) * ShadowTexel, 0, 0)).r);
        four.w = step(spot.z - bias, tex2Dlod(map, float4(corner + float2(1, 1) * ShadowTexel, 0, 0)).r);
        return lerp(lerp(four.x, four.y, part.x), lerp(four.z, four.w, part.x), part.y);
    }

    for (int y = -1; y <= 2; y++)
    {
        for (int x = -1; x <= 2; x++)
        {
            float2 share = float2(x == -1 ? 1 - part.x : x == 2 ? part.x : 1, y == -1 ? 1 - part.y : y == 2 ? part.y : 1);
            light += share.x * share.y * step(spot.z - bias, tex2Dlod(map, float4(corner + float2(x, y) * ShadowTexel, 0, 0)).r);
        }
    }

    return light / 9;
}

float GetSun(float3 place, float3 normal, bool isFull)
{
    float slope = 1 - saturate(dot(normal, SunDirection));
    float nearInside, farInside;
    float close = ReadShadow(NearSampler, NearShadow, place + normal * 0.03, 0.00004 + 0.0001 * slope, isFull, nearInside);
    float wide = ReadShadow(FarSampler, FarShadow, place + normal * 0.3, 0.0003 + 0.0006 * slope, isFull, farInside);
    // lets the shadows of the clouds pass over the land
    float cloud = smoothstep(0.34, 0.56, Noise(place.xz * 0.0021 + Time * 0.0016));
    return lerp(lerp(1, wide, farInside), close, nearInside) * lerp(0.35, 1, cloud);
}

float3 GetFogColor(float3 way)
{
    float toward = saturate(dot(way, SunDirection) * 0.5 + 0.5);
    return lerp(FogCool, FogWarm, pow(toward, 3));
}

float3 AddFog(float3 light, float3 place)
{
    float3 way = place - Eye;
    float distance = length(way);
    way /= max(distance, 0.001);
    // follows the mist along the look, because it is thick in the valleys and thin around the towers
    float start = exp(-max(Eye.y - FogLevel, -20) * FogFall);
    float rise = way.y * FogFall * distance;
    float amount = FogDensity * start * distance * (abs(rise) > 0.001 ? (1 - exp(-clamp(rise, -8, 40))) / rise : 1);
    amount += distance * 0.0009;
    return lerp(light, GetFogColor(way), 1 - exp(-amount));
}

float3 GetSkyLight(float3 normal)
{
    return lerp(GroundLight, SkyLight, normal.y * 0.5 + 0.5);
}

float3 GetReflection(float3 way, float roughness)
{
    // guesses the storm all around: dark ground, a bright band at the horizon, and a grey sky
    float band = exp(-abs(way.y - 0.08) * lerp(7, 2, roughness));
    float3 color = lerp(GroundLight * 0.5, SkyLight * 0.9, smoothstep(-0.25, 0.3, way.y));
    return color + GetFogColor(way) * band * 0.6;
}

float3 GetLamps(float3 place, float3 normal, bool isFull)
{
    float3 light = 0;
    [unroll]
    for (int i = 0; i < (isFull ? LAMPS : FEW_LAMPS); i++)
    {
        float3 way = LampPlaces[i].xyz - place;
        float distance = length(way);
        float reach = saturate(1 - distance / LampPlaces[i].w);
        light += LampColors[i] * reach * reach / (1 + distance * distance * 0.12) * saturate(dot(normal, way / max(distance, 0.01)) * 0.7 + 0.3);
    }

    return light;
}

// Lets the fires shine on steel and on wet stone.
float3 GetLampShine(float3 place, float3 normal, float3 eye, float alpha)
{
    float3 light = 0;
    for (int i = 0; i < LAMPS; i++)
    {
        float3 way = LampPlaces[i].xyz - place;
        float distance = max(length(way), 0.01);
        way /= distance;
        float reach = saturate(1 - distance / LampPlaces[i].w);
        float half2 = saturate(dot(normal, normalize(eye + way)));
        float spread = half2 * half2 * (alpha * alpha - 1) + 1;
        // holds the highlight back, as for the sun
        light += LampColors[i] * reach * reach / (1 + distance * distance * 0.12) * min(alpha * alpha / (PI * spread * spread) * 0.5, 3) * saturate(dot(normal, way) * 4);
    }

    return light;
}

float3 Shade(float3 place, float3 normal, float3 color, float occlusion, float roughness, float metallic, float sun, bool isFull)
{
    float3 eye = normalize(Eye - place);
    float3 halfway = normalize(eye + SunDirection);
    float normalEye = max(abs(dot(normal, eye)), 0.001);
    float normalSun = saturate(dot(normal, SunDirection));
    float normalHalf = saturate(dot(normal, halfway));
    float alpha = max(roughness * roughness, 0.02);
    float spread = normalHalf * normalHalf * (alpha * alpha - 1) + 1;
    // holds the highlight back, so that no edge of the armour dazzles
    float highlight = min(alpha * alpha / (PI * spread * spread) * 0.25 / max(normalEye * 0.5 + normalSun * 0.5, 0.05), 6);
    float3 mirror = lerp(0.04, color, metallic);
    float3 diffuse = color * (1 - metallic);
    float3 edge = mirror + (max(1 - roughness, mirror) - mirror) * pow(1 - normalEye, 5);
    float3 result = (diffuse + mirror * highlight) * SunColor * normalSun * sun;
    result += (diffuse + mirror * 0.35) * GetLamps(place, normal, isFull);
    if (isFull)
    {
        result += mirror * GetLampShine(place, normal, eye, max(alpha, 0.05));
    }

    result += diffuse * GetSkyLight(normal) * occlusion;
    return result + edge * GetReflection(reflect(-eye, normal), roughness) * occlusion;
}

// Turns the normal of an image into the world without stored axes: it finds them from how the image changes on the screen.
float3 Bump(float3 normal, float3 place, float2 uv, float3 bump)
{
    float3 dx = ddx(place);
    float3 dy = ddy(place);
    float2 ux = ddx(uv);
    float2 uy = ddy(uv);
    float3 across = cross(dy, normal);
    float3 along = cross(normal, dx);
    // keeps the same side when the picture is drawn upside down into a texture
    float side = dot(dx, across) < 0 ? -1 : 1;
    float3 tangent = (across * ux.x + along * uy.x) * side;
    float3 binormal = (across * ux.y + along * uy.y) * side;
    float size = rsqrt(max(max(dot(tangent, tangent), dot(binormal, binormal)), 1e-12));
    return normalize(tangent * size * bump.x - binormal * size * bump.y + normal * bump.z);
}

float3 ReadBump(sampler2D map, float2 uv)
{
    return tex2D(map, uv).xyz * 2 - 1;
}

struct SolidInput
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
};

struct SkinInput
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float4 Joints : BLENDINDICES0;
    float4 Weights : BLENDWEIGHT0;
};

struct Pixel
{
    float4 Position : SV_POSITION;
    float3 Normal : TEXCOORD0;
    float2 Uv : TEXCOORD1;
    float3 Place : TEXCOORD2;
    float4 Color : TEXCOORD3;
};

Pixel SolidVS(SolidInput input)
{
    Pixel output;
    float4 place = mul(float4(input.Position, 1), World);
    output.Position = mul(place, ViewProjection);
    output.Normal = mul(input.Normal, (float3x3)World);
    output.Uv = input.Uv;
    output.Place = place.xyz;
    output.Color = input.Color;
    return output;
}

float4x3 GetSkin(SkinInput input)
{
    return Bones[input.Joints.x] * input.Weights.x + Bones[input.Joints.y] * input.Weights.y
        + Bones[input.Joints.z] * input.Weights.z + Bones[input.Joints.w] * input.Weights.w;
}

Pixel SkinVS(SkinInput input)
{
    Pixel output;
    float4x3 skin = GetSkin(input);
    float4 place = mul(float4(mul(float4(input.Position, 1), skin), 1), World);
    output.Position = mul(place, ViewProjection);
    output.Normal = mul(mul(input.Normal, (float3x3)skin), (float3x3)World);
    output.Uv = input.Uv;
    output.Place = place.xyz;
    output.Color = 1;
    return output;
}

// Draws walls, rocks and models. The alpha of a corner tells how much moss may grow there.
float4 PaintSolid(Pixel input, bool isFull)
{
    float3 flat = normalize(input.Normal);
    float3 surface = tex2D(SurfaceSampler, input.Uv).rgb;
    float3 normal = Bump(flat, input.Place, input.Uv, ReadBump(NormalSampler, input.Uv));
    float3 color = ToLight(tex2D(ColorSampler, input.Uv).rgb) * input.Color.rgb * Tint;
    // stains the stone in large spots, because the eye finds the repeat of an image on a wide wall
    float stain = Noise(input.Place.xz * 0.031 + input.Place.y * 0.017);
    float streak = Noise(float2((input.Place.x + input.Place.z) * 0.11, input.Place.y * 0.012));
    color *= lerp(1, 0.55 + 0.9 * stain, input.Color.a) * lerp(1, 0.68 + 0.6 * streak, input.Color.a);
    float moss = input.Color.a * smoothstep(0.45, 0.9, flat.y + stain * 0.5) * 0.7;
    color = lerp(color, float3(0.055, 0.062, 0.022), moss);
    float3 light = Shade(input.Place, normal, color, surface.r, max(surface.g, 0.25), surface.b, GetSun(input.Place, flat, isFull), isFull);
    return float4(AddFog(light, input.Place), 1);
}

// Draws the armour, whose image gives the color of its shine instead of a metal.
float4 PaintArmour(Pixel input, bool isFull)
{
    float3 flat = normalize(input.Normal);
    float3 normal = Bump(flat, input.Place, input.Uv, ReadBump(NormalSampler, input.Uv));
    float3 color = ToLight(tex2D(ColorSampler, input.Uv).rgb) * Tint;
    float3 shine = ToLight(tex2D(SurfaceSampler, input.Uv).rgb);
    float strength = saturate(dot(shine, 0.6));
    float3 light = Shade(input.Place, normal, color + shine * 0.3 * Tint, 1, lerp(0.75, Shine, strength), 0.25 + 0.6 * strength, GetSun(input.Place, flat, isFull), isFull);
    return float4(AddFog(light, input.Place), 1);
}

// Draws a body whose image tells which parts are a metal, and cuts the holes of its torn cloth.
float4 PaintBody(Pixel input, bool isFull)
{
    float4 image = tex2D(ColorSampler, input.Uv);
    clip(image.a - 0.5);
    float3 flat = normalize(input.Normal);
    float3 normal = Bump(flat, input.Place, input.Uv, ReadBump(NormalSampler, input.Uv));
    float3 surface = tex2D(SurfaceSampler, input.Uv).rgb;
    float3 light = Shade(input.Place, normal, ToLight(image.rgb) * Tint, surface.r, max(surface.g, 0.25), surface.b * 0.85, GetSun(input.Place, flat, isFull), isFull);
    return float4(AddFog(light, input.Place), 1);
}

float3 ReadSides(sampler2D map, float3 place, float3 share)
{
    return tex2D(map, place.zy).rgb * share.x + tex2D(map, place.xz).rgb * share.y + tex2D(map, place.xy).rgb * share.z;
}

// Mixes the ground: grass on the flat parts, rock on the steep ones, and earth on the path, which the red of a corner marks.
float4 PaintLand(Pixel input, bool isFull)
{
    float3 flat = normalize(input.Normal);
    float2 uv = input.Place.xz * 0.23;
    float wide = Noise(input.Place.xz * 0.011);
    float fine = Noise(input.Place.xz * 0.09);
    float3 grass = ToLight(tex2D(ColorSampler, uv).rgb) * lerp(float3(0.42, 0.46, 0.36), float3(0.80, 0.68, 0.44), wide);
    float3 bump = ReadBump(NormalSampler, uv);
    float path = smoothstep(0.35, 0.65, input.Color.r + (fine - 0.5) * 0.5);
    // greys the earth, whose red and green are too gay for this land
    float3 earth = ToLight(tex2D(PathColorSampler, uv * 1.1).rgb);
    earth = lerp(dot(earth, float3(0.4, 0.5, 0.1)), earth, 0.35) * float3(0.98, 0.86, 0.70);
    float3 color = lerp(grass, earth, path);
    bump = lerp(bump, ReadBump(PathNormalSampler, uv * 1.1), path);
    float3 normal = normalize(flat + float3(bump.x, 0, -bump.y) * 0.8);

    float rock = smoothstep(0.80, 0.68, flat.y + (fine - 0.5) * 0.16);
    float3 share = pow(abs(flat), 4);
    share /= share.x + share.y + share.z;
    float3 spot = input.Place * 0.13;
    float3 stone = ToLight(ReadSides(RockColorSampler, spot, share)) * lerp(0.45, 1.0, Noise(float2(input.Place.x + input.Place.z, input.Place.y * 3) * 0.013)) ;
    stone = lerp(dot(stone, 0.333), stone, 0.4) * float3(0.62, 0.66, 0.72);
    float3 edges = ReadSides(RockNormalSampler, spot, share) * 2 - 1;
    color = lerp(color, stone, rock);
    normal = normalize(lerp(normal, normalize(flat + float3(edges.x, -edges.y, edges.x) * 0.9), rock));
    float3 light = Shade(input.Place, normal, color, 0.9, 0.92, 0, GetSun(input.Place, flat, isFull), isFull);
    return float4(AddFog(light, input.Place), 1);
}

// Draws the rock of the cave: stone on the walls, trodden earth on the ground, and water that stands in its low places.
float4 PaintCave(Pixel input, bool isFull)
{
    float3 flat = normalize(input.Normal);
    float3 share = pow(abs(flat), 4);
    share /= share.x + share.y + share.z;
    float3 spot = input.Place * 0.21;
    float3 stone = ToLight(ReadSides(RockColorSampler, spot, share));
    stone = lerp(dot(stone, 0.333), stone, 0.5) * float3(0.86, 0.86, 0.84) * lerp(0.6, 1.1, Noise(float2(input.Place.x + input.Place.z, input.Place.y * 2) * 0.021));
    float3 edges = ReadSides(RockNormalSampler, spot, share) * 2 - 1;
    float3 normal = normalize(flat + float3(edges.x, -edges.y, edges.x) * 0.9);
    float ground = smoothstep(0.55, 0.88, flat.y);
    float3 earth = ToLight(tex2D(PathColorSampler, input.Place.xz * 0.25).rgb);
    earth = lerp(dot(earth, float3(0.4, 0.5, 0.1)), earth, 0.3) * float3(0.72, 0.66, 0.58);
    float3 color = lerp(stone, earth, ground * 0.75);
    float water = smoothstep(0.50, 0.66, Noise(input.Place.xz * 0.037 + 0.2)) * ground;
    color *= lerp(1, 0.35, water);
    normal = normalize(lerp(normal, flat, water * 0.93));
    float3 light = Shade(input.Place, normal, color, input.Color.r, lerp(0.88, 0.16, water), 0, GetSun(input.Place, flat, isFull), isFull);
    return float4(AddFog(light, input.Place), 1);
}

// Draws what shines by itself. Its light does not depend on the place, or it would be dark in the depths.
float4 GlowPS(Pixel input) : COLOR0
{
    return float4(AddFog(Tint * input.Color.rgb * (0.62 + 0.38 * abs(normalize(input.Normal).y)), input.Place), 1);
}

// Gives the strength of the wind, whose gusts cross the land. It mixes waves, because a vertex cannot read an image here.
float GetWind(float2 place)
{
    float along = dot(place, float2(0.88, 0.48));
    float across = dot(place, float2(-0.48, 0.88));
    float gust = sin(along * 0.16 - Time * 1.05 + sin(across * 0.09 + Time * 0.12) * 1.8);
    float small = sin(along * 0.43 - Time * 1.9 + sin(across * 0.31) * 1.4);
    return 0.45 + gust * 0.26 + small * 0.12;
}

struct GrassInput
{
    float3 Position : POSITION0;
    float2 Uv : TEXCOORD0;
    float4 Spot : TEXCOORD1;
    float4 Look : TEXCOORD2;
};

// Bends the grass with the gusts of the wind, and pushes it aside around the knight.
Pixel GrassVS(GrassInput input)
{
    Pixel output;
    float3 root = input.Spot.xyz;
    float distance = length(root - Eye);
    // gives up the blades one by one with the distance and widens the rest, so that none appears at once
    float share = saturate(1.08 - pow(saturate(distance / GrassReach), 0.55)) * GrassShare;
    float size = input.Spot.w * smoothstep(input.Look.z, input.Look.z + 0.08, share);
    float width = (1 + distance * 0.05) / sqrt(GrassShare);
    float3 blade = float3(input.Position.x * width, input.Position.y, input.Position.z * width);
    blade = float3(blade.x * input.Look.x - blade.z * input.Look.y, blade.y, blade.x * input.Look.y + blade.z * input.Look.x) * size;
    float wind = GetWind(root.xz);
    float tremble = sin(Time * 2.6 + root.x * 1.7 + root.z * 1.3) * 0.05;
    float bend = input.Uv.y * input.Uv.y;
    float3 lean = float3(1, 0, 0.55) * (wind * 0.95 - 0.12 + tremble) * bend * size;
    float2 aside = root.xz - Knight.xz;
    float push = saturate(1 - length(aside) / 0.9) * saturate(1 - abs(root.y - Knight.y));
    lean.xz += normalize(aside + 0.001) * push * bend * 0.6 * size;
    float3 place = root + blade + lean;
    place.y -= (dot(lean, lean) * 0.5 + push * 0.35 * bend * size) ;
    output.Position = mul(float4(place, 1), ViewProjection);
    output.Normal = normalize(float3(lean.x * 0.4, 1, lean.z * 0.4));
    output.Uv = input.Uv;
    output.Place = place;
    output.Color = float4(input.Look.w, wind, 0, 0);
    return output;
}

float4 PaintGrass(Pixel input, bool isFull)
{
    float wide = Noise(input.Place.xz * 0.011);
    float fine = Noise(input.Place.xz * 0.045 + 0.3);
    float3 low = float3(0.030, 0.036, 0.011);
    float3 high = lerp(float3(0.082, 0.100, 0.030), float3(0.27, 0.185, 0.062), saturate(wide * 1.9 - 0.55 + (input.Color.r - 0.5) * 0.7));
    // opens small pale flowers on a few tufts, in patches
    float flower = step(0.90, input.Color.r) * smoothstep(0.40, 0.55, fine) * smoothstep(0.88, 0.95, input.Uv.y) * saturate(1.4 - length(input.Place - Eye) / 45);
    high = lerp(high, float3(0.40, 0.36, 0.25), flower);
    float3 color = lerp(low, high, input.Uv.y);
    float sun = GetSun(input.Place, float3(0, 1, 0), isFull);
    float3 way = normalize(input.Place - Eye);
    // lets the sun shine through the blades that stand against it
    float through = pow(saturate(dot(way, SunDirection)), 3) * 1.6 + 0.35;
    float3 light = color * SunColor * sun * (0.55 + through * input.Uv.y);
    light += color * GetSkyLight(float3(0, 1, 0)) * (0.35 + 0.65 * input.Uv.y);
    light += color * GetLamps(input.Place, float3(0, 1, 0), isFull);
    return float4(AddFog(light, input.Place), 1);
}

Pixel LeafVS(SolidInput input)
{
    Pixel output;
    float3 place = input.Position;
    float wind = GetWind(place.xz);
    place += float3(1, -0.2, 0.55) * (wind * 0.55 + sin(Time * 2.1 + place.x * 2 + place.y * 3) * 0.05) * input.Color.a;
    output.Position = mul(float4(place, 1), ViewProjection);
    output.Normal = input.Normal;
    output.Uv = input.Uv;
    output.Place = place;
    output.Color = input.Color;
    return output;
}

float4 PaintLeaf(Pixel input, bool isFull)
{
    float4 leaf = tex2D(ColorSampler, input.Uv);
    clip(leaf.a - 0.4);
    float3 color = ToLight(leaf.rgb) * input.Color.rgb;
    float3 normal = normalize(input.Normal);
    float sun = GetSun(input.Place, normal, isFull);
    float through = pow(saturate(dot(normalize(input.Place - Eye), SunDirection)), 3) * 1.3 + 0.3;
    float3 light = color * SunColor * sun * (saturate(dot(normal, SunDirection) * 0.6 + 0.4) + through) + color * GetSkyLight(normal);
    return float4(AddFog(light, input.Place), 1);
}

struct ScreenPixel
{
    float4 Position : SV_POSITION;
    float2 Uv : TEXCOORD0;
    float3 Way : TEXCOORD1;
};

ScreenPixel ScreenVS(float3 position : POSITION0, float2 uv : TEXCOORD0)
{
    ScreenPixel output;
    output.Position = float4(position.xy, 1, 1);
    output.Uv = uv;
    float4 far = mul(float4(position.xy, 1, 1), SkyTurn);
    output.Way = far.xyz / far.w;
    return output;
}

float GetClouds(float2 place)
{
    float drift = Time * 0.0011;
    float2 bend = float2(Noise(place * 0.35 + drift), Noise(place * 0.35 + 0.37)) - 0.5;
    place += bend * 0.35;
    float value = Noise(place * 0.27 + drift) * 0.52 + Noise(place * 0.61 + drift * 1.7) * 0.27;
    return value + Noise(place * 1.53 + drift * 2.6) * 0.14 + Noise(place * 3.7 + drift * 4) * 0.07;
}

// Paints a storm that moves slowly, with a pale hole around the sun.
float4 SkyPS(ScreenPixel input) : COLOR0
{
    float3 way = normalize(input.Way);
    float toward = saturate(dot(way, SunDirection));
    float height = max(way.y, 0.02);
    float2 place = way.xz / (height + 0.16) * 0.42;
    float cloud = GetClouds(place);
    // looks at the clouds a little closer to the sun, which tells the side that it lights
    float lit = saturate((cloud - GetClouds(place + normalize(SunDirection.xz) * 0.045)) * 5 + 0.45);
    float thick = smoothstep(0.36, 0.66, cloud);
    float3 open = lerp(float3(0.42, 0.47, 0.52), float3(1.5, 1.22, 0.78), pow(toward, 5));
    float3 dark = lerp(float3(0.075, 0.088, 0.105), float3(0.42, 0.34, 0.24), pow(toward, 4));
    float3 bright = lerp(float3(0.30, 0.33, 0.36), float3(1.35, 1.08, 0.70), pow(toward, 3));
    float3 color = lerp(open, lerp(dark, bright, lit), thick * 0.93);
    color += float3(1.0, 0.78, 0.45) * pow(toward, 60) * 0.7 * (1 - thick * 0.6);
    color = lerp(GetFogColor(way), color, smoothstep(-0.02, 0.34, way.y));
    return float4(color, 1);
}

struct MistInput
{
    float3 Position : POSITION0;
    float4 Color : COLOR0;
    float2 Uv : TEXCOORD0;
};

struct MistPixel
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 Uv : TEXCOORD0;
    float3 Place : TEXCOORD1;
};

MistPixel MistVS(MistInput input)
{
    MistPixel output;
    output.Position = mul(float4(input.Position, 1), ViewProjection);
    output.Color = input.Color;
    output.Uv = input.Uv;
    output.Place = input.Position;
    return output;
}

float4 MistPS(MistPixel input) : COLOR0
{
    float2 middle = input.Uv * 2 - 1;
    float round = saturate(1 - dot(middle, middle));
    float shape = Noise(input.Uv * 0.35 + input.Color.rg * 7 + Time * 0.006) * Noise(input.Uv * 0.8 + input.Color.gb * 5 - Time * 0.004);
    float3 way = input.Place - Eye;
    float distance = length(way);
    float amount = round * round * saturate(shape * 3.2 - 0.35) * input.Color.a * saturate((distance - 5) / 14);
    return float4(GetFogColor(way / distance) * amount, amount);
}

// Lets a flame rise slowly, with a steady strength, because a flicker tires the eyes.
float4 FlamePS(MistPixel input) : COLOR0
{
    float2 uv = float2(input.Uv.x * 2 - 1, 1 - input.Uv.y);
    float wave = Noise(float2(uv.x * 0.12 + input.Color.r, uv.y * 0.16 - Time * 0.22)) - 0.5;
    uv.x += wave * uv.y * 1.3;
    float shape = 1 - abs(uv.x) / max(0.62 * (1 - uv.y) * smoothstep(-0.12, 0.22, uv.y) + 0.02, 0.02);
    float body = saturate(shape * 1.6) * smoothstep(1, 0.35, uv.y + wave * 0.8);
    float3 color = lerp(float3(1.6, 0.34, 0.05), float3(2.6, 1.35, 0.42), saturate(body * 1.3 - uv.y * 0.6));
    return float4(color * body, body * 0.4);
}

// Draws the souls that wait at the place of a fall: a pale green light, so that it is never taken for a fire.
float4 SoulPS(MistPixel input) : COLOR0
{
    float2 uv = float2(input.Uv.x * 2 - 1, 1 - input.Uv.y);
    float wave = Noise(float2(uv.x * 0.10 + 0.3, uv.y * 0.12 - Time * 0.05));
    float heart = exp(-(uv.x * uv.x * 26 + (uv.y - 0.26) * (uv.y - 0.26) * 60));
    float veil = saturate(1 - abs(uv.x + (wave - 0.5) * uv.y) * 2.2) * smoothstep(1, 0.15, uv.y) * smoothstep(0, 0.12, uv.y) * wave;
    float body = saturate(heart + veil * 0.8);
    return float4(float3(0.62, 1.30, 1.05) * body, body * 0.35);
}

// Draws the dust in a ray of daylight, wide at its foot and soft at its sides.
float4 RayPS(MistPixel input) : COLOR0
{
    float up = 1 - input.Uv.y;
    float across = abs(input.Uv.x * 2 - 1) / lerp(1, 0.55, up);
    float dust = 0.7 + 0.3 * Noise(float2(input.Uv.x * 0.3 + Time * 0.004, up * 0.25 - Time * 0.006));
    float body = pow(saturate(1 - across), 1.4) * smoothstep(0, 0.12, up) * smoothstep(1, 0.8, up) * dust;
    // fades when the look goes through it from close
    body *= saturate((length(input.Place.xz - Eye.xz) - 1.5) / 4);
    return float4(float3(0.62, 0.69, 0.74) * body * 0.32, body * 0.06);
}

struct DepthPixel
{
    float4 Position : SV_POSITION;
    float2 Uv : TEXCOORD0;
    float Depth : TEXCOORD1;
};

DepthPixel DepthVS(SolidInput input)
{
    DepthPixel output;
    output.Position = mul(mul(float4(input.Position, 1), World), ViewProjection);
    output.Uv = input.Uv;
    output.Depth = output.Position.z;
    return output;
}

DepthPixel SkinDepthVS(SkinInput input)
{
    DepthPixel output;
    output.Position = mul(mul(float4(mul(float4(input.Position, 1), GetSkin(input)), 1), World), ViewProjection);
    output.Uv = input.Uv;
    output.Depth = output.Position.z;
    return output;
}

float4 DepthPS(DepthPixel input) : COLOR0
{
    return float4(input.Depth, 0, 0, 1);
}

float4 LeafDepthPS(DepthPixel input) : COLOR0
{
    clip(tex2D(ColorSampler, input.Uv).a - 0.4);
    return float4(input.Depth, 0, 0, 1);
}

float4 BrightPS(ScreenPixel input) : COLOR0
{
    float3 color = 0;
    color += tex2D(ScreenSampler, input.Uv + Texel * float2(-1, -1)).rgb;
    color += tex2D(ScreenSampler, input.Uv + Texel * float2(1, -1)).rgb;
    color += tex2D(ScreenSampler, input.Uv + Texel * float2(-1, 1)).rgb;
    color += tex2D(ScreenSampler, input.Uv + Texel * float2(1, 1)).rgb;
    color = min(color / 4, 4);
    float light = max(color.r, max(color.g, color.b));
    return float4(color * smoothstep(0.6, 1.6, light), 1);
}

float4 BlurPS(ScreenPixel input) : COLOR0
{
    float3 color = tex2D(ScreenSampler, input.Uv).rgb * 0.16;
    float total = 0.16;
    for (int i = 1; i <= 7; i++)
    {
        float share = 0.16 * exp(-i * i / 18.0);
        color += (tex2D(ScreenSampler, input.Uv + Direction * i * 1.5).rgb + tex2D(ScreenSampler, input.Uv - Direction * i * 1.5).rgb) * share;
        total += share * 2;
    }

    return float4(color / total, 1);
}

// Brings the light into what a screen can show, as a film does, with cool shadows and warm lights.
float4 FinishPS(ScreenPixel input) : COLOR0
{
    float3 color = tex2D(ScreenSampler, input.Uv).rgb + tex2D(BloomSampler, input.Uv).rgb * 0.45;
    color *= 1.15;
    color = saturate((color * (2.51 * color + 0.03)) / (color * (2.43 * color + 0.59) + 0.14));
    color = pow(abs(color), 1 / 2.2);
    float grey = dot(color, float3(0.3, 0.59, 0.11));
    color = lerp(grey, color, 0.92);
    color += lerp(float3(-0.008, 0.0, 0.014), float3(0.014, 0.004, -0.014), grey);
    float2 corner = input.Uv * 2 - 1;
    color *= 1 - 0.28 * pow(saturate(dot(corner, corner) * 0.5), 1.5);
    // hides the steps between the greys of the sky
    color += (frac(sin(dot(input.Uv, float2(12.9898, 78.233))) * 43758.5453) - 0.5) / 255;
    return float4(color * Fade, 1);
}

// makes two shaders of each surface, because a choice at each pixel costs as much as the full light
#define LEVELS(name) float4 name##PS(Pixel input) : COLOR0 { return Paint##name(input, true); } float4 name##SimplePS(Pixel input) : COLOR0 { return Paint##name(input, false); }

LEVELS(Solid)
LEVELS(Armour)
LEVELS(Body)
LEVELS(Land)
LEVELS(Cave)
LEVELS(Grass)
LEVELS(Leaf)

#define PASS(name, vertex, pixel) technique name { pass P0 { VertexShader = compile VS vertex(); PixelShader = compile PS pixel(); } }

PASS(Solid, SolidVS, SolidPS)
PASS(SolidSimple, SolidVS, SolidSimplePS)
PASS(Land, SolidVS, LandPS)
PASS(LandSimple, SolidVS, LandSimplePS)
PASS(Cave, SolidVS, CavePS)
PASS(CaveSimple, SolidVS, CaveSimplePS)
PASS(Glow, SolidVS, GlowPS)
PASS(Armour, SkinVS, ArmourPS)
PASS(ArmourSimple, SkinVS, ArmourSimplePS)
PASS(Body, SkinVS, BodyPS)
PASS(BodySimple, SkinVS, BodySimplePS)
PASS(Grass, GrassVS, GrassPS)
PASS(GrassSimple, GrassVS, GrassSimplePS)
PASS(Leaves, LeafVS, LeafPS)
PASS(LeavesSimple, LeafVS, LeafSimplePS)
PASS(Sky, ScreenVS, SkyPS)
PASS(Mist, MistVS, MistPS)
PASS(Flame, MistVS, FlamePS)
PASS(Soul, MistVS, SoulPS)
PASS(Ray, MistVS, RayPS)
PASS(Depth, DepthVS, DepthPS)
PASS(SkinDepth, SkinDepthVS, DepthPS)
PASS(LeafDepth, DepthVS, LeafDepthPS)
PASS(Bright, ScreenVS, BrightPS)
PASS(Blur, ScreenVS, BlurPS)
PASS(Finish, ScreenVS, FinishPS)
