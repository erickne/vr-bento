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

// Escuro do tema (0 = dia, 1 = breu).
float _VrDark;
// Clima de caverna (cartão 77): 1 no subsolo, 0 fora.
float _VrCave;
static const float3 BentoNight = float3(0.30, 0.36, 0.58);  // luz da lua
static const float3 BentoWarm = float3(1.18, 1.02, 0.80);   // luz de fogo (visual antigo)

// Pontos de luz (cartão 79): até 8, escolhidos pelo GlowField entre as muitas luzes do nível (as mais perto da criança).
// _VrGlow: xyz = lugar, w = raio. _VrGlowColor: rgb = cor x força (já com tremor), a = 1 se personagens fazem sombra.
float4 _VrGlow[8];
float4 _VrGlowColor[8];
float _VrGlowCount;
// Bolas de sombra (a criança e os bichos mais perto): xyz = centro, w = raio.
float4 _VrBlock[4];
float _VrBlockCount;
static const float BentoPointWrap = 0.4;      // luz que dá a volta na peça (o lado de trás não fica preto)
static const float BentoBlockDark = 0.85;     // quanto a sombra do personagem tira da luz
static const float BentoBlockSoft = 0.12;     // m de borda da sombra por metro entre o personagem e o chão
static const int BentoBlockLights = 2;        // só as duas luzes mais perto fazem sombra de personagem
static const float BentoDayPoints = 0.55;     // de dia a luz de ponto vale isto (o sol manda)
static const float BentoSunPoints = 0.8;      // e no sol direto perde mais isto
static const float BentoLanternYield = 1.6;   // quanto a lanterna da criança cede para a luz das tochas

// Quanto da luz chega: a bola do personagem entre o ponto e a luz faz sombra macia (mais larga quanto mais longe).
inline float BentoBlocked(float3 p, float3 toLight, float dist)
{
    float lit = 1.0;
    for (int j = 0; j < 4; j++)
    {
        if (j >= (int)_VrBlockCount) break;
        float4 s = _VrBlock[j];
        float3 oc = s.xyz - p;
        float t = dot(oc, toLight);
        float r = s.w;
        // Atrás do ponto, depois da luz ou o próprio personagem: não faz sombra.
        if (t <= 0.0 || t >= dist - r * 0.5 || dot(oc, oc) < r * r * 1.21) continue;
        float perp = length(oc - toLight * t);
        float soft = r * 0.25 + t * BentoBlockSoft;
        lit = min(lit, 1.0 - BentoBlockDark * (1.0 - smoothstep(r - soft, r + soft, perp)));
    }
    return lit;
}

// Soma das luzes de ponto em world com normal n (cor a multiplicar pelo albedo). glow = a poça mais forte (0 a 1).
// A lanterna da criança (a = 0) só preenche onde nenhuma tocha chega: perto do fogo ela some, e a sombra da
// criança na luz da tocha não fica lavada pela própria lanterna.
inline float3 BentoPoints(float3 world, float3 n, out float glow)
{
    float3 sum = 0;
    float3 lantern = 0;
    float reach = 0;
    glow = 0;
    for (int i = 0; i < 8; i++)
    {
        if (i >= (int)_VrGlowCount) break;
        float3 d = _VrGlow[i].xyz - world;
        float dist = length(d);
        float k = saturate(1.0 - dist / max(_VrGlow[i].w, 0.001));
        if (k <= 0.0) continue;
        float att = k * k * (3.0 - 2.0 * k);
        float lum = dot(_VrGlowColor[i].rgb, float3(0.3, 0.59, 0.11));
        if (_VrGlowColor[i].a < 0.5)
        {
            // Nasce dentro da criança: luz de volta toda, sem olhar a normal.
            lantern += _VrGlowColor[i].rgb * att;
            glow = max(glow, att * lum);
            continue;
        }
        float3 l = d / max(dist, 0.0001);
        float ndl = saturate(dot(n, l) * (1.0 - BentoPointWrap) + BentoPointWrap);
        float lit = i < BentoBlockLights + 1 ? BentoBlocked(world, l, dist) : 1.0;
        sum += _VrGlowColor[i].rgb * (att * ndl * lit);
        reach += att * lum;
        glow = max(glow, att * lit * lum);
    }
    return sum + lantern * saturate(1.0 - reach * BentoLanternYield);
}

// Só o tamanho da poça mais forte (sem normal nem sombra): borda clara e contorno.
inline float BentoGlow(float3 world)
{
    float glow = 0;
    for (int i = 0; i < 8; i++)
    {
        if (i >= (int)_VrGlowCount) break;
        float reach = 1.0 - saturate(distance(world, _VrGlow[i].xyz) / max(_VrGlow[i].w, 0.001));
        glow = max(glow, reach * reach * (3.0 - 2.0 * reach) * saturate(dot(_VrGlowColor[i].rgb, float3(0.3, 0.59, 0.11)) * 1.4));
    }
    return glow;
}

// Quanto a luz de ponto vale aqui: cheia no escuro e na caverna, menor de dia, menor ainda no sol direto.
inline float BentoPointAmount(float sun)
{
    return lerp(BentoDayPoints * (1.0 - BentoSunPoints * sun), 1.0, saturate(_VrDark + _VrCave));
}

inline float3 BentoShade(float3 n, float shadow, float3 world)
{
    float sun = saturate(dot(n, BentoSunDir)) * shadow;
    float3 hemi = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb, n.y * 0.5 + 0.5);
    float3 day = (BentoAmbient + BentoSun * sun) * lerp(float3(1, 1, 1), hemi, 0.35);
    float glow;
    float3 points = BentoPoints(world, n, glow);
    return day * lerp(float3(1, 1, 1), BentoNight, _VrDark) + points * BentoPointAmount(sun);
}

inline float BentoFog(float viewDepth)
{
    return saturate((viewDepth - _VrFogRange.x) / max(_VrFogRange.y - _VrFogRange.x, 0.001));
}
// ---- Gráfico novo (cartão 90): só existe na variante BENTO_FX; sem a palavra-chave nada disto compila. ----
#ifdef BENTO_FX
// Mapa visto de cima (GraficoLevel): r = altura do que é sólido e parado, já borrada, em metros.
sampler2D _VrFxMap;
float4 _VrFxRect;      // xy = canto (x, z) do mapa no mundo, zw = 1 / tamanho
float4 _VrFxAo;        // x = força da oclusão (0 = sem mapa ainda), y = altura que dá oclusão cheia (m), z = balanço das folhas (m)
fixed4 _VrFxHorizon;   // céu no horizonte e no alto, para a água refletir
fixed4 _VrFxZenith;
float4 _VrFxSunDir;    // sol do tema (aponta para o céu)
static const float BentoFxReach = 0.45;                         // m para fora da face onde a altura é lida
static const float3 BentoFxAoTint = float3(1.0, 0.96, 0.86);    // a oclusão tira mais vermelho que azul: sombra fria
static const float BentoFxAmbient = 0.70;                       // chão e água: sombra mais funda e sol mais forte
static const float BentoFxSun = 0.52;
static const float3 BentoFxShadeCool = float3(0.90, 0.94, 1.05);
static const float3 BentoFxShadeWarm = float3(1.05, 1.01, 0.93);

inline float BentoFxHeight(float2 xz)
{
    return tex2D(_VrFxMap, (xz - _VrFxRect.xy) * _VrFxRect.zw).r;
}

// Oclusão de 0 a 1: quanto há de coisa alta ao lado deste ponto (pé de parede, canto, debaixo de ponte).
inline float BentoFxOcc(float3 world, float3 n)
{
    // Parede lê mais longe de si e pega menos: senão a própria altura dela, borrada, a escurece inteira.
    float up = saturate(n.y);
    float h = BentoFxHeight(world.xz + n.xz * lerp(BentoFxReach * 2.0, BentoFxReach, up)) - world.y - 0.04;
    return saturate(h / max(_VrFxAo.y, 0.01)) * _VrFxAo.x * lerp(0.4, 1.0, up);
}

// O que a oclusão tira da luz: menos onde o sol bate (o sol manda), tom frio.
inline float3 BentoFxAoLight(float occ, float sun)
{
    return 1.0 - occ * lerp(1.0, 0.5, sun) * BentoFxAoTint;
}

// BentoShade com mais contraste: sombra fria, sol quente.
inline float3 BentoFxShade(float3 n, float shadow, float3 world)
{
    float sun = saturate(dot(n, BentoSunDir)) * shadow;
    float3 hemi = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb, n.y * 0.5 + 0.5);
    float3 day = (BentoFxAmbient + BentoFxSun * sun) * lerp(float3(1, 1, 1), hemi, 0.45) * lerp(BentoFxShadeCool, BentoFxShadeWarm, sun);
    day = lerp(day, (BentoAmbient + BentoSun * sun) * lerp(float3(1, 1, 1), hemi, 0.35), _VrCave);
    day *= BentoFxAoLight(BentoFxOcc(world, n), sun);
    float glow;
    float3 points = BentoPoints(world, n, glow);
    return day * lerp(float3(1, 1, 1), BentoNight, _VrDark) + points * BentoPointAmount(sun);
}
#endif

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
    float glow;
    float3 points = BentoPoints(world, n, glow);
    return day * lerp(float3(1, 1, 1), BentoNight, _VrDark) + points * BentoPointAmount(sun);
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
