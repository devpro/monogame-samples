// Light of all the samples: what the stock effects of MonoGame draw, for each pixel, with the shadows of a sun.
// The result is compiled into Scene.mgfxo, see CONTRIBUTING.md.

float4x4 World;
float4x4 ViewProjection;
float4x3 Bones[72];

float4 DiffuseColor;
float3 EmissiveColor;
float3 AmbientColor;
float3 LightColor;
// goes from the ground to the light
float3 LightWay;
float3 Eye;
float3 FogColor;
// is the start of the fog, and one over its length
float2 FogRange;
// is the strength of the highlight, and how small it is
float2 Shine;
// is how strong the uneven tones of a plain ground are
float Grain;
// tells if the place hides what is behind it, and then has a distance for the soft shade
float HoldsDistance;

// stay apart from each other, because a matrix with a row that is never read shifts all that follows it in OpenGL
float4 ShadowSide;
float4 ShadowUp;
float4 ShadowDeep;
// is the share of the light that a shadow takes, the size of the map in pixels, the size of its pixel in the world, and the bias
float4 ShadowForm;

// describe the picture that is read
float2 Texel;
float2 Lens;
// is the reach of the soft shade in the world, its strength, and the distance where it ends
float3 Shade;
// is the tone from which things glow, and the strength of the glow
float2 GlowForm;

// are the lamps that light a wide land: the place of each one, and how far it goes, or zero
float4 Lamps[4];
float3 LampColor;
// is how much a wet ground mirrors the sky
float Wet;

// describe the sky
float3 SkyLow;
float3 SkyHigh;
float3 SkyLight;
float3 SkyWay;
float3 CloudColor;
// is the share of clouds, of stars and of colored mist, then the time
float4 SkyForm;
float3 CornerA;
float3 CornerB;
float3 CornerC;
float3 CornerD;

Texture2D ColorMap;
Texture2D SecondMap;
Texture2D ShadowMap;
Texture2D ScreenMap;
Texture2D OtherMap;
Texture2D DistanceMap;

// leaves the filter of the two images to the game
sampler2D ColorSampler : register(s0) = sampler_state { Texture = <ColorMap>; };
sampler2D SecondSampler : register(s1) = sampler_state { Texture = <SecondMap>; };
sampler2D ShadowSampler : register(s2) = sampler_state { Texture = <ShadowMap>; MinFilter = Point; MagFilter = Point; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D ScreenSampler : register(s0) = sampler_state { Texture = <ScreenMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D OtherSampler : register(s1) = sampler_state { Texture = <OtherMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D GlowSampler : register(s2) = sampler_state { Texture = <SecondMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };

sampler2D DistanceSampler : register(s3) = sampler_state { Texture = <DistanceMap>; MinFilter = Point; MagFilter = Point; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };

struct ColorInput { float4 Position : POSITION0; float4 Color : COLOR0; };
struct TextureInput { float4 Position : POSITION0; float4 Color : COLOR0; float2 Uv : TEXCOORD0; };
struct DualInput { float4 Position : POSITION0; float4 Color : COLOR0; float2 Uv : TEXCOORD0; float2 Second : TEXCOORD1; };
struct LitInput { float4 Position : POSITION0; float3 Normal : NORMAL0; float2 Uv : TEXCOORD0; };
struct GroundInput { float4 Position : POSITION0; float3 Normal : NORMAL0; float4 Color : COLOR0; };
struct SkinInput { float4 Position : POSITION0; float3 Normal : NORMAL0; float2 Uv : TEXCOORD0; int4 Joints : BLENDINDICES0; float4 Weights : BLENDWEIGHT0; };

struct Pixel
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    // is one image after the other
    float4 Uv : TEXCOORD0;
    // is the place in the world, then the distance
    float4 Place : TEXCOORD1;
    float3 Normal : TEXCOORD2;
};

// is the color, and one over the distance, which keeps its place under smoke because it is zero there
struct Drawn
{
    float4 Color : COLOR0;
    float4 Distance : COLOR1;
};

struct DepthPixel
{
    float4 Position : SV_POSITION;
    float2 Depth : TEXCOORD0;
};

Pixel Place(float4 position, float3 normal, float4 color, float4 uv)
{
    Pixel output;
    float4 place = mul(position, World);
    output.Position = mul(place, ViewProjection);
    output.Place = float4(place.xyz, output.Position.w);
    output.Normal = mul(normal, (float3x3)World);
    output.Color = color;
    output.Uv = uv;
    return output;
}

DepthPixel PlaceDepth(float4 position)
{
    DepthPixel output;
    output.Position = mul(mul(position, World), ViewProjection);
    output.Depth = output.Position.zw;
    return output;
}

float4x3 GetBones(int4 joints, float4 weights)
{
    return Bones[joints.x] * weights.x + Bones[joints.y] * weights.y + Bones[joints.z] * weights.z + Bones[joints.w] * weights.w;
}

Pixel PlaceColor(ColorInput input) { return Place(input.Position, float3(0, 1, 0), input.Color, 0); }
Pixel PlaceTexture(TextureInput input) { return Place(input.Position, float3(0, 1, 0), input.Color, input.Uv.xyxy); }
Pixel PlaceDual(DualInput input) { return Place(input.Position, float3(0, 1, 0), input.Color, float4(input.Uv, input.Second)); }
Pixel PlaceLit(LitInput input) { return Place(input.Position, input.Normal, 1, input.Uv.xyxy); }

Pixel PlaceGround(GroundInput input) { return Place(input.Position, input.Normal, input.Color, 0); }

Pixel PlaceSkin(SkinInput input)
{
    float4x3 bones = GetBones(input.Joints, input.Weights);
    return Place(float4(mul(input.Position, bones), 1), mul(input.Normal, (float3x3)bones), 1, input.Uv.xyxy);
}

DepthPixel PlaceDepthPlain(ColorInput input) { return PlaceDepth(input.Position); }
DepthPixel PlaceDepthLit(LitInput input) { return PlaceDepth(input.Position); }
DepthPixel PlaceDepthSkin(SkinInput input) { return PlaceDepth(float4(mul(input.Position, GetBones(input.Joints, input.Weights)), 1)); }

// Puts everything out of the picture, for what throws no shadow.
DepthPixel PlaceNowhere(float4 position : POSITION0)
{
    DepthPixel output;
    output.Position = float4(position.xy * 0.0001 + 5, 5, 1);
    output.Depth = 1;
    return output;
}

float4 WriteDepth(DepthPixel input) : COLOR0
{
    return float4(input.Depth.x / input.Depth.y, 0, 0, 1);
}

// Rounds down to a whole number. The compiler makes "floor" from "frac", which is a little wrong under zero,
// and the random numbers below make a jump out of that, so that single pixels flicker.
float2 GetCell(float2 place)
{
    // stretches the number a little, because the compiler takes a plain second rounding away
    return floor(floor(place) * 1.00001 + 0.4);
}

float Hash(float2 cell)
{
    float3 p = frac(float3(cell.xyx) * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float Noise(float2 place)
{
    float2 cell = GetCell(place);
    float2 f = place - cell;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), f.x), f.y);
}

// Tells how much of the sun reaches a place.
float GetSun(float3 place, float3 normal)
{
    float light = 1;
    [branch]
    if (ShadowForm.x > 0)
    {
        // looks a little beside the surface, or it would throw a shadow on itself
        float4 spot = float4(place + normal * ShadowForm.z * 2, 1);
        float3 position = float3(dot(spot, ShadowSide), dot(spot, ShadowUp), dot(spot, ShadowDeep));
        float2 border = abs(position.xy);
        float inside = 1 - smoothstep(0.85, 0.98, max(border.x, border.y));
        float2 pixel = (position.xy * float2(0.5, -0.5) + 0.5) * ShadowForm.y - 0.5;
        float2 start = GetCell(pixel);
        float2 share = pixel - start;
        float depth = position.z - ShadowForm.w;
        float4 rows = 0;
        // reads sixteen places and mixes them, so that the border of a shadow is soft and does not crawl
        [unroll]
        for (int y = 0; y < 4; y++)
        {
            float4 row;
            row.x = tex2Dlod(ShadowSampler, float4((start + float2(-1, y - 1) + 0.5) / ShadowForm.y, 0, 0)).r;
            row.y = tex2Dlod(ShadowSampler, float4((start + float2(0, y - 1) + 0.5) / ShadowForm.y, 0, 0)).r;
            row.z = tex2Dlod(ShadowSampler, float4((start + float2(1, y - 1) + 0.5) / ShadowForm.y, 0, 0)).r;
            row.w = tex2Dlod(ShadowSampler, float4((start + float2(2, y - 1) + 0.5) / ShadowForm.y, 0, 0)).r;
            rows[y] = dot(step(depth, row), float4(1 - share.x, 1, 1, share.x)) / 3;
        }
        light = lerp(1, dot(rows, float4(1 - share.y, 1, 1, share.y)) / 3, inside);
    }
    return light;
}

Drawn Finish(float3 light, float alpha, float distance)
{
    Drawn output;
    float fog = saturate((distance - FogRange.x) * FogRange.y);
    output.Color = float4(lerp(light, FogColor * alpha, fog), alpha);
    // spreads the number over three bytes, because a picture with smooth edges has only one byte for each color in OpenGL
    float3 parts = frac(min(0.25 / max(distance, 0.05), 0.999) * float3(1, 255, 65025));
    output.Distance = float4(parts - float3(parts.yz / 255, 0), 1) * HoldsDistance;
    return output;
}

// Gives a plain surface some matter, in four sizes that each fade before they are finer than a pixel.
float GetGrain(float3 place, float3 normal)
{
    float tone = 1;
    float3 side = abs(normal);
    float2 flat = side.y > 0.5 ? place.xz : side.x > side.z ? place.zy : place.xy;
    float width = length(fwidth(place));
    [branch]
    if (Grain > 0)
    {
        // turns each size by another angle, because noise on one grid looks like cloth
        float2 turned = float2(dot(flat, float2(0.80, 0.60)), dot(flat, float2(-0.60, 0.80)));
        float2 other = float2(dot(flat, float2(0.39, 0.92)), dot(flat, float2(-0.92, 0.39)));
        float sum = (Noise(turned * 0.21) - 0.5) * 0.9;
        sum += (Noise(other * 1.7 + 19) - 0.5) * 0.7 * saturate(1.5 - width * 3);
        sum += (Noise(turned * 6.3 + 7) - 0.5) * 0.55 * saturate(1.5 - width * 12);
        sum += (Noise(other * 15.7 + 3) - 0.5) * 0.5 * saturate(1.5 - width * 28);
        sum += (Noise(flat * 41 + turned * 13) - 0.5) * 0.6 * saturate(1.5 - width * 80);
        tone += sum * Grain;
    }
    return tone;
}

// Draws a color that already holds its light, which a shadow then takes away.
Drawn Paint(Pixel input, float4 color)
{
    color *= DiffuseColor;
    float3 slope = cross(ddx(input.Place.xyz), ddy(input.Place.xyz));
    float3 normal = slope / max(length(slope), 0.0000001);
    normal = dot(normal, Eye - input.Place.xyz) < 0 ? -normal : normal;
    color.rgb *= GetGrain(input.Place.xyz, normal);
    // leaves out what looks away from the sun, because its color is dark already
    float hidden = (1 - GetSun(input.Place.xyz, normal)) * smoothstep(0.02, 0.3, dot(normal, LightWay)) * ShadowForm.x;
    // makes a shadow a little cold, because the sky still lights it
    color.rgb *= 1 - hidden * float3(1, 0.96, 0.86);
    return Finish(color.rgb, color.a, input.Place.w);
}

Drawn DrawColor(Pixel input) { return Paint(input, input.Color); }
Drawn DrawTexture(Pixel input) { return Paint(input, input.Color * tex2D(ColorSampler, input.Uv.xy)); }

Drawn DrawDual(Pixel input)
{
    float4 color = tex2D(ColorSampler, input.Uv.xy) * tex2D(SecondSampler, input.Uv.zw);
    color.rgb *= 2;
    return Paint(input, input.Color * color);
}

Drawn DrawLit(Pixel input)
{
    float4 image = tex2D(ColorSampler, input.Uv.xy);
    float3 normal = normalize(input.Normal);
    float3 look = normalize(Eye - input.Place.xyz);
    float facing = dot(normal, LightWay);
    float sun = lerp(1, GetSun(input.Place.xyz, normal), saturate(ShadowForm.x * 1.25)) * saturate(facing);
    // takes more light from the sky than from the ground
    float3 light = AmbientColor * (0.94 + 0.10 * normal.y) + LightColor * sun;
    // lights the borders a little, which parts a model from what is behind it
    float edge = 1 - saturate(dot(normal, look));
    light += AmbientColor * edge * edge * edge * 0.22 * saturate(normal.y + 0.6);
    // stops under white and keeps the hue, because a pale model in a strong light is hard on the eyes
    light *= 0.95 / max(0.95, max(light.r, max(light.g, light.b)));
    image.rgb *= GetGrain(input.Place.xyz, normal);
    float3 color = image.rgb * (light * DiffuseColor.rgb + EmissiveColor);
    color += LightColor * sun * Shine.x * pow(saturate(dot(normal, normalize(look + LightWay))), max(Shine.y, 1));
    float alpha = DiffuseColor.a * image.a;
    return Finish(color * DiffuseColor.a, alpha, input.Place.w);
}

// Gives the slope of soft noise, which moves the light over a surface that is flat.
float2 GetSlope(float2 place)
{
    float here = Noise(place);
    return float2(Noise(place + float2(0.35, 0)) - here, Noise(place + float2(0, 0.35)) - here);
}

// Fades a wide land into the sky behind it, with the light of the sun in the haze.
Drawn FinishFar(float3 color, float3 look, float distance)
{
    float sun = saturate(dot(-look, SkyWay));
    float3 haze = SkyLow + SkyLight * pow(sun, 9) * 0.35;
    float fog = saturate((distance - FogRange.x) * FogRange.y);
    Drawn output = Finish(color, 1, distance);
    output.Color = float4(lerp(color, haze, fog * fog * (3 - 2 * fog)), 1);
    return output;
}

// Adds the light of the lamps around a place.
float3 GetLamps(float3 place, float3 normal)
{
    float sum = 0;
    [unroll]
    for (int i = 0; i < 4; i++)
    {
        float3 away = Lamps[i].xyz - place;
        float share = saturate(1 - dot(away, away) / max(Lamps[i].w * Lamps[i].w, 1));
        sum += share * share * share * saturate(dot(normal, normalize(away)) * 0.6 + 0.4);
    }
    return LampColor * sum;
}

// Draws a wide land. The alpha of its color tells how much of the sun the mountains around it let through.
Drawn DrawGround(Pixel input)
{
    float3 normal = normalize(input.Normal);
    float3 away = Eye - input.Place.xyz;
    float3 look = normalize(away);
    float2 spot = input.Place.xz + input.Place.y * float2(0.71, 0.83);
    // is measured from the distance, because the bumps must fade before they are finer than a pixel
    float distance = length(away);
    // turns each size by another angle, because noise on one grid shows its squares
    float2 turned = float2(dot(spot, float2(0.80, 0.60)), dot(spot, float2(-0.60, 0.80)));
    float2 other = float2(dot(spot, float2(0.39, 0.92)), dot(spot, float2(-0.92, 0.39)));
    float2 bump = GetSlope(turned * 0.071) * 0.8 * saturate(1.3 - distance / 1500);
    bump += GetSlope(other * 0.163 + 2) * 0.8 * saturate(1.3 - distance / 800);
    bump += GetSlope(turned * 0.47 + 9) * 0.8 * saturate(1.3 - distance / 330);
    bump += GetSlope(other * 1.9 + 4) * 0.6 * saturate(1.3 - distance / 90);
    normal = normalize(normal + float3(bump.x, 0, bump.y) * Shine.x);
    float sun = saturate(dot(normal, LightWay)) * input.Color.a * GetSun(input.Place.xyz, normal);
    float3 light = AmbientColor * (0.72 + 0.28 * normal.y) + LightColor * sun;
    // brings back some light from the ground, so that a side in the shade is not flat
    light += LightColor * AmbientColor * 0.35 * saturate(0.6 - normal.y * 0.6);
    light += GetLamps(input.Place.xyz, normal);
    // stops under white, because snow in the sun is hard on the eyes
    light *= 0.95 / max(0.95, max(light.r, max(light.g, light.b)));
    float tone = GetGrain(input.Place.xyz, normal);
    float3 color = input.Color.rgb * DiffuseColor.rgb * light * tone;
    // darkens a wet ground, and lays the sky on it where it is flat
    float edge = 1 - saturate(dot(normal, look));
    float film = Wet * saturate(normal.y * 1.6 - 0.4) * (0.10 + 0.6 * edge * edge * edge);
    color = lerp(color * (1 - Wet * 0.22), lerp(SkyLow, SkyHigh, 0.35), film);
    return FinishFar(color, look, input.Place.w);
}

// Draws calm water, which mirrors the sky. The alpha of its color tells how close the shore is.
Drawn DrawWater(Pixel input)
{
    float3 away = Eye - input.Place.xyz;
    float3 look = normalize(away);
    float distance = length(away);
    float2 spot = input.Place.xz;
    float time = SkyForm.w;
    float2 wave = GetSlope(spot * 0.035 + time * 0.10) * 0.5 * saturate(1.4 - distance / 2600);
    wave += GetSlope(spot * 0.12 - time * float2(0.21, 0.13)) * 0.42 * saturate(1.4 - distance / 900);
    wave += GetSlope(spot * 0.55 + time * float2(0.32, -0.4)) * 0.3 * saturate(1.4 - distance / 200);
    float3 normal = normalize(float3(-wave.x, 1, -wave.y));
    float3 way = reflect(-look, normal);
    way.y = abs(way.y);
    float sun = saturate(dot(way, SkyWay));
    // leaves out the small bright points of real water, because they flicker
    float3 mirror = lerp(SkyLow, SkyHigh, pow(saturate(way.y), 0.6)) + SkyLight * (pow(sun, 9) * 0.35 + pow(sun, 60) * 0.35);
    float light = GetSun(input.Place.xyz, float3(0, 1, 0));
    float3 body = input.Color.rgb * (AmbientColor + LightColor * light * 0.6);
    float edge = 1 - saturate(dot(normal, look));
    float3 color = lerp(body, mirror * lerp(0.8, 1, light), 0.05 + 0.8 * edge * edge * edge * edge);
    float foam = smoothstep(0.5, 0.75, Noise(spot * 0.16 + time * 0.12) * 0.55 + input.Color.a * 0.6) * input.Color.a;
    color = lerp(color, (AmbientColor + LightColor * 0.6) * 0.72, foam * 0.6);
    // lets the water of some shores shine by itself
    color += EmissiveColor * (foam * 0.7 + input.Color.a * 0.3);
    color += GetLamps(input.Place.xyz, float3(0, 1, 0)) * (0.22 + edge * 0.25);
    return FinishFar(color, look, input.Place.w);
}

// Draws slow lava, which is dark where it is cold. The alpha of its color tells how close the shore is.
Drawn DrawLava(Pixel input)
{
    float3 away = Eye - input.Place.xyz;
    float3 look = normalize(away);
    float distance = length(away);
    float2 spot = input.Place.xz;
    float time = SkyForm.w;
    float2 bend = float2(Noise(spot * 0.013 + time * 0.02), Noise(spot * 0.013 + 31 - time * 0.016)) * 3;
    float wide = Noise(spot * 0.021 + bend);
    float2 flow = spot * 0.062 + bend * 1.7 + time * float2(0.05, 0.03);
    // makes veins where the noise passes its middle, and fades the small ones before they are finer than a pixel
    float vein = 1 - abs(Noise(flow) * 2 - 1);
    float small = 1 - abs(Noise(flow * 2.7 + 5) * 2 - 1);
    float fine = saturate(1.3 - distance / 900);
    float heat = pow(vein, 5) * 0.75 + pow(small, 6) * 0.4 * fine + smoothstep(0.55, 0.9, wide) * 0.5 + input.Color.a * 0.3;
    heat = saturate(heat);
    float3 crust = input.Color.rgb * (AmbientColor + LightColor * 0.4) * (0.7 + 0.5 * Noise(spot * 0.35) * fine);
    float3 color = lerp(crust, EmissiveColor * (0.35 + 0.65 * heat), smoothstep(0.12, 0.7, heat));
    return FinishFar(color, look, input.Place.w);
}

struct ScreenPixel
{
    float4 Position : SV_POSITION;
    float2 Uv : TEXCOORD0;
    float3 Way : TEXCOORD1;
};

ScreenPixel PlaceScreen(float4 position : POSITION0, float2 uv : TEXCOORD0)
{
    ScreenPixel output;
    output.Position = float4(position.xy, 0, 1);
    output.Uv = uv;
    output.Way = lerp(lerp(CornerA, CornerB, uv.x), lerp(CornerC, CornerD, uv.x), uv.y);
    return output;
}

// Draws a sky with a soft sun, clouds, stars and colored mist. The sun has no disc that would dazzle.
Drawn DrawSky(ScreenPixel input)
{
    Drawn output;
    float3 way = normalize(input.Way);
    float3 sky = lerp(SkyLow, SkyHigh, pow(saturate(way.y), 0.6));
    float sun = saturate(dot(way, SkyWay));
    sky += SkyLight * (pow(sun, 9) * 0.35 + pow(sun, 90) * 0.3);
    [branch]
    if (SkyForm.z > 0)
    {
        // turns the sky into two flat maps, because one alone would be torn at a pole
        float2 spot = way.xz / (abs(way.y) + 0.6) * 2.4;
        float mist = Noise(spot) * 0.5 + Noise(spot * 2.3 + 11) * 0.27 + Noise(spot * 5.1 + 5) * 0.15 + Noise(spot * 11) * 0.08;
        float veil = smoothstep(0.42, 0.8, mist) * SkyForm.z;
        sky += lerp(SkyLight, CloudColor, Noise(spot * 0.9 + 31)) * veil * 0.42;
    }
    // measures the pixel out of the branch, because the compiler refuses it inside
    float2 field = way.xz / (abs(way.y) + 0.55) * 58;
    float width = max(length(fwidth(field)), 0.05);
    [branch]
    if (SkyForm.y > 0)
    {
        float2 spot = field + step(way.y, 0) * 91;
        float2 cell = GetCell(spot);
        float chance = Hash(cell);
        float2 away = spot - cell - 0.25 - 0.5 * float2(Hash(cell + 7), Hash(cell + 13));
        sky += lerp(float3(0.75, 0.85, 1), float3(1, 0.88, 0.72), Hash(cell + 3)) * smoothstep(0.80, 1, chance) * SkyForm.y * saturate(1.15 - dot(sky, 0.75)) * smoothstep(width * 1.4 + 0.02, 0, length(away));
    }
    [branch]
    if (SkyForm.x > 0)
    {
        float2 spot = way.xz / (max(way.y, 0.001) + 0.16) * 1.5 + SkyForm.w * 0.004;
        float cloud = Noise(spot) * 0.5 + Noise(spot * 2.1 + 7) * 0.26 + Noise(spot * 4.3 + 3) * 0.14 + Noise(spot * 9.1) * 0.07 + Noise(spot * 19.7) * 0.03;
        float cover = smoothstep(0.78 - SkyForm.x * 0.5, 1.02 - SkyForm.x * 0.4, cloud) * smoothstep(0.02, 0.24, way.y);
        // darkens the middle of a cloud, which gives it a body
        sky = lerp(sky, CloudColor * (1.04 - 0.16 * smoothstep(0.55, 0.85, cloud)) + SkyLight * pow(sun, 6) * 0.2, cover * 0.85);
    }
    output.Color = float4(sky, 1);
    output.Distance = 0;
    return output;
}

// Goes to the middle of a pixel of the large picture, because the shade has half its size and would read between two of them,
// which draws lines on a steep wall.
float2 GetMiddle(float2 uv)
{
    return (floor(uv / Texel * 2 + 0.01) + 0.5) * Texel * 0.5;
}

float GetDistance(float2 uv)
{
    uv = GetMiddle(uv);
    return 1 / max(dot(tex2Dlod(DistanceSampler, float4(uv, 0, 0)).rgb, float3(1, 1 / 255.0, 1 / 65025.0)) * 4, 0.0002);
}

float3 GetPoint(float2 uv)
{
    uv = GetMiddle(uv);
    float distance = GetDistance(uv);
    return float3((uv * 2 - 1) * float2(1, -1) * Lens * distance, distance);
}

float3 GetShorter(float3 one, float3 other)
{
    return abs(one.z) < abs(other.z) ? one : other;
}

// Looks around each point for things that stand before it, and darkens it for each one.
float4 DrawShade(ScreenPixel input) : COLOR0
{
    float3 place = GetPoint(input.Uv);
    float2 right = float2(Texel.x, 0);
    float2 down = float2(0, Texel.y);
    // takes the side without a jump, because the edge of a thing has no slope
    float3 across = GetShorter(GetPoint(input.Uv + right) - place, place - GetPoint(input.Uv - right));
    float3 along = GetShorter(GetPoint(input.Uv + down) - place, place - GetPoint(input.Uv - down));
    float3 normal = normalize(cross(across, along));
    normal *= -sign(dot(normal, place));
    float turn = frac(52.9829189 * frac(dot(floor(input.Uv / Texel), float2(0.06711056, 0.00583715)))) * 6.2831853;
    float reach = Shade.x;
    float2 size = min(reach / (place.z * Lens * 2), 0.16);
    float sum = 0;
    [unroll]
    for (int i = 0; i < 14; i++)
    {
        float angle = turn + i * 2.3999632;
        float3 away = GetPoint(input.Uv + float2(cos(angle), sin(angle)) * size * ((i + 0.5) / 14)) - place;
        float far = dot(away, away);
        sum += max(dot(away, normal) - reach * 0.008 - place.z * 0.0024, 0) * reach / (far + reach * reach * 0.02) * saturate(1.4 - far / (reach * reach));
    }
    float light = saturate(1 - sum * 0.10 * Shade.y);
    return float4(lerp(light, 1, smoothstep(Shade.z * 0.5, Shade.z, place.z)), 0, 0, 1);
}

// Smooths the grain of the shade, but not over the edge of a thing.
float4 DrawSmooth(ScreenPixel input) : COLOR0
{
    float here = GetDistance(input.Uv);
    float sum = 0;
    float total = 0.0001;
    [unroll]
    for (int y = -2; y <= 2; y++)
    {
        [unroll]
        for (int x = -2; x <= 2; x++)
        {
            float2 uv = input.Uv + float2(x, y) * Texel;
            float share = saturate(1.05 - abs(GetDistance(uv) - here) / (0.05 + here * 0.03));
            sum += tex2Dlod(OtherSampler, float4(uv, 0, 0)).r * share;
            total += share;
        }
    }
    return float4(sum / total, 0, 0, 1);
}

// Keeps what is bright enough to glow, in half the size.
float4 DrawBright(ScreenPixel input) : COLOR0
{
    float3 sum = 0;
    [unroll]
    for (int i = 0; i < 4; i++)
    {
        float3 color = min(tex2Dlod(ScreenSampler, float4(input.Uv + Texel * (float2(i % 2, floor(i / 2.0)) * 2 - 1), 0, 0)).rgb, 3);
        float strength = max(color.r, max(color.g, color.b));
        sum += color * saturate((strength - GlowForm.x) / (1.05 - GlowForm.x));
    }
    return float4(sum / 4, 1);
}

float4 DrawShrink(ScreenPixel input) : COLOR0
{
    float3 sum = 0;
    [unroll]
    for (int i = 0; i < 4; i++)
    {
        sum += tex2Dlod(ScreenSampler, float4(input.Uv + Texel * (float2(i % 2, floor(i / 2.0)) * 2 - 1), 0, 0)).rgb;
    }
    return float4(sum / 4, 1);
}

float4 DrawGrow(ScreenPixel input) : COLOR0
{
    float3 sum = tex2Dlod(ScreenSampler, float4(input.Uv, 0, 0)).rgb * 4;
    [unroll]
    for (int i = 0; i < 4; i++)
    {
        float2 side = float2(i % 2, floor(i / 2.0)) * 2 - 1;
        sum += tex2Dlod(ScreenSampler, float4(input.Uv + Texel * side, 0, 0)).rgb;
        sum += tex2Dlod(ScreenSampler, float4(input.Uv + Texel * (i < 2 ? float2(side.x, 0) : float2(0, side.x)), 0, 0)).rgb * 2;
    }
    // is added to the larger picture with half its strength
    return float4(sum / 16, 0.5);
}

// Brings the light to what a screen can show: the bright tones bend softly under white, so that nothing dazzles.
float4 DrawFinish(ScreenPixel input) : COLOR0
{
    // reads four places, because a picture finer than the screen would lose pixels
    float4 picture = tex2D(ScreenSampler, input.Uv + Texel * float2(0.4, 0.15));
    picture += tex2D(ScreenSampler, input.Uv + Texel * float2(-0.4, -0.15));
    picture += tex2D(ScreenSampler, input.Uv + Texel * float2(-0.15, 0.4));
    picture += tex2D(ScreenSampler, input.Uv + Texel * float2(0.15, -0.4));
    float3 light = picture.rgb / 4;
    float shade = lerp(1, tex2D(OtherSampler, input.Uv).r, step(0.001, Shade.y));
    // leaves what gives light by itself as it is
    float strength = max(light.r, max(light.g, light.b));
    light *= lerp(shade, 1, smoothstep(0.75, 1.1, strength));
    light += tex2D(GlowSampler, input.Uv).rgb * GlowForm.y;
    float3 above = max(light - 0.78, 0);
    light = min(light, 0.78) + 0.2 * (1 - exp(-above / 0.24));
    float2 corner = input.Uv * 2 - 1;
    light *= 1 - 0.12 * pow(saturate(dot(corner, corner) * 0.5), 1.5);
    // hides the steps between the tones of the sky
    light += (frac(52.9829189 * frac(dot(floor(input.Uv / Texel), float2(0.06711056, 0.00583715)))) - 0.5) / 255;
    return float4(light, 1);
}

#define TECHNIQUE(name, vertex, pixel) technique name { pass { VertexShader = compile vs_3_0 vertex(); PixelShader = compile ps_3_0 pixel(); } }

TECHNIQUE(Color, PlaceColor, DrawColor)
TECHNIQUE(Texture, PlaceTexture, DrawTexture)
TECHNIQUE(Dual, PlaceDual, DrawDual)
TECHNIQUE(Lit, PlaceLit, DrawLit)
TECHNIQUE(Skin, PlaceSkin, DrawLit)
TECHNIQUE(Ground, PlaceGround, DrawGround)
TECHNIQUE(Water, PlaceGround, DrawWater)
TECHNIQUE(Lava, PlaceGround, DrawLava)
TECHNIQUE(DepthPlain, PlaceDepthPlain, WriteDepth)
TECHNIQUE(DepthLit, PlaceDepthLit, WriteDepth)
TECHNIQUE(DepthSkin, PlaceDepthSkin, WriteDepth)
TECHNIQUE(Nowhere, PlaceNowhere, WriteDepth)
TECHNIQUE(Sky, PlaceScreen, DrawSky)
TECHNIQUE(Shade, PlaceScreen, DrawShade)
TECHNIQUE(Smooth, PlaceScreen, DrawSmooth)
TECHNIQUE(Bright, PlaceScreen, DrawBright)
TECHNIQUE(Shrink, PlaceScreen, DrawShrink)
TECHNIQUE(Grow, PlaceScreen, DrawGrow)
TECHNIQUE(Finish, PlaceScreen, DrawFinish)
