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
// ---- Visual de desenho (cartão 40): luz em faixas, brilho de borda e contorno. ----
static const float BentoBandSoft = 0.06;   // meia largura da transição entre faixas (0 = degrau duro)
static const float BentoBandLow = 0.12;    // onde começa a meia luz do sol
static const float BentoBandHigh = 0.55;   // onde começa a luz cheia
static const float BentoRimStart = 0.58;   // 1 - n·v onde a borda começa a brilhar
static const float BentoRimEnd = 0.92;     // 1 - n·v onde a borda brilha toda
static const float BentoRimAmount = 0.16;  // quanto a borda clareia
static const float BentoOutlineDark = 0.32;  // cor do contorno = cor do objeto vezes isto
static const float BentoOutlineSat = 1.35;   // e um pouco mais saturada, para não virar cinza

// Sol em três faixas (sombra, meia luz, cheia) com borda macia.
inline float BentoToonSun(float sun)
{
    return 0.5 * (smoothstep(BentoBandLow - BentoBandSoft, BentoBandLow + BentoBandSoft, sun)
                + smoothstep(BentoBandHigh - BentoBandSoft, BentoBandHigh + BentoBandSoft, sun));
}

// Igual a BentoShade, mas com o sol em faixas.
inline float3 BentoToonShade(float3 n, float shadow, float3 world)
{
    float sun = BentoToonSun(saturate(dot(n, BentoSunDir)) * shadow);
    float3 hemi = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb, n.y * 0.5 + 0.5);
    float3 day = (BentoAmbient + BentoSun * sun) * lerp(float3(1, 1, 1), hemi, 0.35);
    return day * lerp(float3(1, 1, 1), lerp(BentoNight, BentoWarm, BentoGlow(world)), _VrDark);
}

// Brilho de borda: quanto somar à cor onde a superfície vira de lado para a câmera. À noite fica azulado.
inline float3 BentoRim(float3 n, float3 toCamera)
{
    float edge = 1.0 - abs(dot(n, toCamera));  // abs: as faces de trás (Cull Off) também contam
    float rim = smoothstep(BentoRimStart, BentoRimEnd, edge) * BentoRimAmount;
    return rim * lerp(float3(1, 1, 1), BentoNight, _VrDark);
}

// Cor do contorno: a cor do objeto escurecida e mais saturada (nunca preto puro).
inline float3 BentoOutlineColor(float3 color)
{
    float gray = dot(color, float3(0.3, 0.59, 0.11));
    return saturate(lerp(gray.xxx, color, BentoOutlineSat)) * BentoOutlineDark;
}
#endif
