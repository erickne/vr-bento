// Chão especial (cartão 92): areia movediça, lama, gelo, lava, caramelo. Uma malha por tipo e por fase (PatchField)
// com a distância até a borda em cada vértice (uv.x, metros, negativa dentro) e se há chão embaixo (uv.y).
// Miolo animado, beirada (molhada, crosta acesa ou geada) e, por fora, uma faixa semitransparente que mistura
// com o chão: nada de quadrado. Desenha logo depois do opaco, sem escrever profundidade (a sombra de bolha dos
// personagens, que vem depois, continua por cima). Luz, neblina, escuro e as 8 luzes de ponto: BentoLight.
Shader "Bento/Patch"
{
    Properties
    {
        _Core ("Core", Color) = (0.8, 0.6, 0.3, 1)
        _Deep ("Deep", Color) = (0.5, 0.3, 0.15, 1)
        _Lip ("Lip", Color) = (0.6, 0.4, 0.2, 1)
        _Band ("Band (alpha = strength)", Color) = (0.4, 0.3, 0.15, 0.4)
        _LipWidth ("Lip width (m)", Float) = 0.35
        _BandWidth ("Band width (m)", Float) = 0.55
        _Glow ("Core self glow", Range(0,1)) = 0
        _LipGlow ("Lip self glow", Range(0,1)) = 0
        _BandGlow ("Band self glow", Range(0,1)) = 0
        _Swirl ("Swirl", Range(0,1)) = 0
        _Boil ("Bubbles", Range(0,1)) = 0
        _Gloss ("Wet gloss", Range(0,1)) = 0
        _Flow ("Lava flow", Range(0,1)) = 0
        _Cracks ("Ice cracks", Range(0,1)) = 0
        _Frost ("Frost edge", Range(0,1)) = 0
        _Speed ("Animation speed", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            // O alfa da tela fica como está: o brilho de tela (GraficoPost) lê nele o que é emissivo.
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile __ BENTO_FX
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            fixed4 _Core, _Deep, _Lip, _Band;
            float _LipWidth, _BandWidth, _Glow, _LipGlow, _BandGlow, _Swirl, _Boil, _Gloss, _Flow, _Cracks, _Frost, _Speed;
            static const float EdgeNoise = 0.07;     // m de aspereza fina na borda (a zona de jogo tem folga para isto)
            static const float BubbleCell = 0.9;     // m entre bolhas
            static const float GlowBoost = 1.25;     // brilho próprio um pouco acima da cor pura

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 ctr : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 edge : TEXCOORD0;
                float4 ctr : TEXCOORD1;
                float3 world : TEXCOORD2;
                float3 normal : TEXCOORD3;
                fixed fog : TEXCOORD4;
                SHADOW_COORDS(5)
            };

            inline float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            inline float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.edge = v.uv;
                o.ctr = v.ctr;
                o.fog = BentoFog(-UnityObjectToViewPos(v.vertex).z);
                TRANSFER_SHADOW(o);
                return o;
            }

            // Bolhas que incham e estouram em pontos espalhados: devolve x = domo claro, y = anel da bolha.
            inline float2 Bubbles(float2 p, float t)
            {
                float2 id = floor(p / BubbleCell);
                float2 f = frac(p / BubbleCell);
                float on = step(0.5, Hash(id + 7.3));
                float2 at = 0.3 + 0.4 * float2(Hash(id), Hash(id + 3.1));
                float phase = frac(t * 0.33 + Hash(id + 1.7));
                float r = 0.3 * phase;
                float dist = length(f - at);
                float fade = (1.0 - phase) * on;
                float dome = (1.0 - smoothstep(r * 0.6, r, dist)) * fade;
                float ring = (1.0 - smoothstep(0.0, 0.05, abs(dist - r))) * fade;
                return float2(dome, ring);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 p = i.world.xz;
                float fine = Noise(p * 3.1) - 0.5;
                float coarse = Noise(p * 0.9 + 4.2);
                float d = i.edge.x + fine * EdgeNoise;
                float inside = 1.0 - smoothstep(-0.015, 0.015, d);

                // ---- Miolo ----
                float2 q = p - i.ctr.xy;
                float r = length(q);
                float u = saturate(r / max(i.ctr.z, 0.5));
                float funnel = saturate(1.0 - u);
                // Redemoinho: três braços em espiral que giram devagar, mais fortes e escuros perto do meio.
                float ang = atan2(q.y, q.x);
                float arms = sin(ang * 3.0 + u * 7.0 + t * 1.1) * 0.5 + 0.5;
                float blobs = Noise(p * 1.3 + t * 0.05);
                float pattern = lerp(blobs, arms, _Swirl * (0.35 + 0.65 * funnel));
                fixed3 col = lerp(_Deep.rgb, _Core.rgb, 0.45 + 0.55 * pattern);
                col = lerp(col, _Deep.rgb, funnel * funnel * _Swirl * 0.75);
                // Lava: placas escuras e veios claros que correm.
                float lava = Noise(p * 0.7 + float2(t * 0.13, t * 0.09)) * 0.65 + Noise(p * 1.9 - t * 0.17) * 0.35;
                fixed3 flow = lerp(_Deep.rgb * 0.7, _Core.rgb, smoothstep(0.3, 0.62, lava));
                flow += _Lip.rgb * (1.0 - smoothstep(0.0, 0.035, abs(lava - 0.7))) * 0.9;
                flow *= 0.9 + 0.12 * sin(t * 2.3 + coarse * 6.0);
                col = lerp(col, flow, _Flow);
                // Bolhas: domo mais claro e anel; na lava, o anel acende.
                float2 b = Bubbles(p, t) * _Boil;
                col = lerp(col, lerp(_Core.rgb, _Lip.rgb, 0.5) * 1.1, b.x * 0.5);
                col = lerp(col, _Deep.rgb, b.y * 0.6 * (1.0 - _Flow));
                col += _Lip.rgb * b.y * 0.6 * _Flow;
                // Gelo: rachaduras brancas finas em duas escalas.
                float crack = max(1.0 - smoothstep(0.0, 0.025, abs(Noise(p * 0.8 + 9.0) - 0.5)),
                                  0.6 * (1.0 - smoothstep(0.0, 0.03, abs(Noise(p * 2.1 + 3.0) - 0.5))));
                col = lerp(col, _Lip.rgb, crack * _Cracks * 0.8);

                // ---- Beirada ----
                float lip = 1.0 - smoothstep(0.0, _LipWidth, -d);
                float wetShade = lerp(1.0, 0.86, (1.0 - smoothstep(_LipWidth, _LipWidth * 2.5, -d)) * (1.0 - _Glow));
                col *= wetShade;
                col = lerp(col, _Lip.rgb, lip * (0.85 + 0.15 * coarse));

                // ---- Faixa de fora: mistura com o chão ----
                float frostCut = lerp(1.0, smoothstep(0.25, 0.65, Noise(p * 2.4 + 1.0) + (1.0 - saturate(d / _BandWidth)) * 0.6), _Frost);
                float band = pow(1.0 - saturate(d / _BandWidth), 2.0) * _Band.a * i.edge.y * frostCut;
                fixed3 bandCol = _Band.rgb * (0.9 + 0.2 * coarse);

                // ---- Luz ----
                // Normal: a da malha (beirada em calombo) mexida por um ruído fino, para o brilho molhado tremer.
                float2 g = float2(Noise(p * 2.6 + float2(t * 0.2, 0)), Noise(p * 2.6 + float2(5.0, t * 0.2))) - 0.5;
                float3 n = normalize(normalize(i.normal) + float3(g.x, 0, g.y) * 0.35 * _Gloss);
                fixed shadow = SHADOW_ATTENUATION(i);
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                fixed3 surface = lerp(bandCol, col, inside);
                #ifdef BENTO_FX
                float3 lit = surface * BentoFxShade(n, shadow, i.world);   // a mesma luz do chão em volta
                #else
                float3 lit = surface * BentoShade(n, shadow, i.world);
                #endif
                float glowMix = lerp(_BandGlow, lerp(_Glow, _LipGlow, lip), inside);
                lit = lerp(lit, surface * GlowBoost, glowMix);
                float spec = pow(saturate(dot(n, normalize(BentoSunDir + view))), 48.0) * _Gloss * 0.5 * shadow * (1.0 - _VrDark * 0.7);
                float rim = pow(1.0 - saturate(dot(n, view)), 3.0) * 0.2 * _Cracks;
                lit += (spec + rim * _VrSkyTint.rgb) * inside;
                float alpha = lerp(band, 1.0, inside);
                return fixed4(lerp(lit, _VrFogColor.rgb, i.fog * (1.0 - glowMix * 0.5)), alpha);
            }
            ENDCG
        }
    }
}
