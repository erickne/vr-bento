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
static const float BentoAmbient = 0.64;   // quanto sobra na sombra
static const float BentoSun = 0.42;       // quanto o sol soma

inline float3 BentoShade(float3 n, float shadow)
{
    float sun = saturate(dot(n, BentoSunDir)) * shadow;
    float3 hemi = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb, n.y * 0.5 + 0.5);
    return (BentoAmbient + BentoSun * sun) * lerp(float3(1, 1, 1), hemi, 0.35);
}

inline float BentoFog(float viewDepth)
{
    return saturate((viewDepth - _VrFogRange.x) / max(_VrFogRange.y - _VrFogRange.x, 0.001));
}
#endif
