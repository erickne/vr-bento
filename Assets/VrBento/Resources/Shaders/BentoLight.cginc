// Luz comum dos shaders do jogo: sol fixo com sombra, céu por cima e chão por baixo, e neblina própria.
#ifndef BENTO_LIGHT_INCLUDED
#define BENTO_LIGHT_INCLUDED

// Neblina própria: as variantes de fog do Unity são removidas do build quando a cena salva está vazia.
fixed4 _VrFogColor;
float4 _VrFogRange; // x = início, y = fim
// Luz de hemisfério: tom do céu (normal para cima) e do chão (normal para baixo).
fixed4 _VrSkyTint;
fixed4 _VrGroundTint;

// A mesma direção da luz criada pelo LookSetup (que só existe para fazer a sombra).
static const float3 BentoSunDir = normalize(float3(0.4, 0.8, 0.3));
static const float BentoAmbient = 0.74;   // quanto sobra na sombra
static const float BentoSun = 0.40;       // quanto o sol soma

// Escuro do tema (0 = dia, 1 = breu) e até quatro luzes quentes (fogueira, lanterna): xyz = lugar, w = raio.
float _VrDark;
float4 _VrGlow[4];
static const float3 BentoNight = float3(0.30, 0.36, 0.58);  // luz da lua
static const float3 BentoWarm = float3(1.18, 1.02, 0.80);   // luz de fogo

inline float BentoGlow(float3 world)
{
    float glow = 0;
    for (int i = 0; i < 4; i++)
    {
        float reach = 1.0 - saturate(distance(world, _VrGlow[i].xyz) / max(_VrGlow[i].w, 0.001));
        glow = max(glow, reach * reach * (3.0 - 2.0 * reach));
    }
    return glow;
}

inline float3 BentoShade(float3 n, float shadow, float3 world)
{
    float sun = saturate(dot(n, BentoSunDir)) * shadow;
    float3 hemi = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb, n.y * 0.5 + 0.5);
    float3 day = (BentoAmbient + BentoSun * sun) * lerp(float3(1, 1, 1), hemi, 0.35);
    return day * lerp(float3(1, 1, 1), lerp(BentoNight, BentoWarm, BentoGlow(world)), _VrDark);
}

inline float BentoFog(float viewDepth)
{
    return saturate((viewDepth - _VrFogRange.x) / max(_VrFogRange.y - _VrFogRange.x, 0.001));
}
#endif
