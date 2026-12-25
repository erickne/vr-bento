// Água de lago, rio, mar, pântano e gruta (cartão 95). Opaca e barata: sem textura de profundidade e sem passada
// de transparência. O que ela faz, tudo em conta de pixel:
//  - margem orgânica: a borda entre água e terra ondula por ruído do mundo (WaterMesher põe a malha também numa
//    faixa da terra vizinha; ali o pixel some onde a água não chega). Nada de margem quadrada;
//  - fundo claro na beira e escuro no meio (distância até a terra em cada vértice); longe da terra o lago fica
//    sem fundo (quase preto do tema);
//  - reflexo: céu em degradê (horizonte = neblina, alto = céu) e as margens escuras perto da terra; com o espelho
//    ligado (WaterMirror) o reflexo de verdade da fase, em baixa resolução;
//  - ondinhas, brilho do sol e das tochas que andam com a onda, e espuma que vai e volta na margem.
// Luz, neblina, escuro e as 8 luzes de ponto vêm do BentoLight, como no resto do jogo; com o gráfico novo
// (BENTO_FX) a luz é a dele, com o mesmo contraste e a sombra de contato do chão.
// Vértice: uv = posição dentro da célula em metros (0..cell); cor.r = vizinhas do outro tipo (8 bits: O L S N SO SE NO NE),
// cor.g = 1 na água e 0 na faixa de terra; uv2.x = distância do vértice até a terra, em metros.
Shader "Bento/Lake"
{
    Properties
    {
        _Shallow ("Shallow (clear edge)", Color) = (0.35, 0.72, 0.9, 1)
        _Deep ("Deep", Color) = (0.08, 0.32, 0.55, 1)
        _Abyss ("Bottomless", Color) = (0.02, 0.08, 0.16, 1)
        _Bottom ("Bottom seen at the edge", Color) = (0.78, 0.72, 0.52, 1)
        _Sand ("Wet shore", Color) = (0.55, 0.47, 0.32, 1)
        _FoamColor ("Foam", Color) = (0.95, 0.98, 1, 1)
        _Cell ("Cell size (m)", Float) = 2
        _ClearM ("Clear edge (m)", Float) = 0.7
        _DeepM ("Full deep colour at (m)", Float) = 4
        _AbyssM ("Bottomless from (m)", Float) = 7
        _ShoreIn ("Water over land (m)", Float) = 0.35
        _ShoreOut ("Land over water (m)", Float) = 0.12
        _FoamWidth ("Foam width (m)", Float) = 0.32
        _Foam ("Foam strength", Range(0,1)) = 0.85
        _WaveSpeed ("Wave speed", Float) = 1
        _WaveHeight ("Wave height (m)", Float) = 0.035
        _Reflect ("Reflection strength", Range(0,1)) = 0.7
        _BankM ("Dark bank reflection reach (m)", Float) = 3
        _Glint ("Sun glint", Range(0,1)) = 0.5
        _Caustics ("Caustics", Range(0,1)) = 0.16
        _BankOut ("Beach at the foot of a high bank (m)", Float) = 0.45
        _BankMin ("Least beach at a rounded high bank (m)", Float) = 0.3
        _BankMax ("Widest beach at a rounded high bank (m)", Float) = 0.75
        _BankRound ("Inner corner radius at a rounded high bank (m)", Float) = 1.6
        _MirrorFrom ("Mirror starts this far from land (m)", Float) = 0.8
        _MirrorFull ("Mirror full this far from land (m)", Float) = 2.6
        _MirrorWarp ("Mirror ripple", Float) = 0.05
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile __ BENTO_FX
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            fixed4 _Shallow, _Deep, _Abyss, _Bottom, _Sand, _FoamColor;
            float _Cell, _ClearM, _DeepM, _AbyssM, _ShoreIn, _ShoreOut, _FoamWidth, _Foam, _WaveSpeed, _WaveHeight;
            float _Reflect, _BankM, _Glint, _Caustics, _MirrorWarp, _BankOut, _MirrorFrom, _MirrorFull;
            float _BankMin, _BankMax, _BankRound;
            static const float RoundCell = 0.8;    // o arco do canto ocupa no máximo esta fração da célula
            // Espelho (WaterMirror): imagem da fase refletida, do tamanho da tela; _BentoMirrorOn = 0 sem ele.
            sampler2D _BentoMirror;
            float4 _BentoMirror_TexelSize;
            float _BentoMirrorOn;

            static const float CornerSoft = 0.7;   // m: cantos de dentro arredondados (união macia das bordas)
            static const float ReflectMin = 0.2;   // reflexo olhando de cima (desenho: a água nunca some)
            static const float ReflectMax = 0.72;  // reflexo rasante: nunca vira vidro, a cor da água sempre aparece
            static const float ShallowKeep = 0.45; // na beira clara o reflexo cai até esta fração: vê-se o fundo
            static const float MirrorMax = 0.8;    // o espelho nunca é cheio: mistura com o céu desenhado, sem recorte duro
            static const float MirrorBlur = 1.6;   // texels do espelho de raio do borrão (4 amostras)
            static const float SkyKeep = 0.88;     // o céu refletido é um pouco mais escuro que o céu
            static const float ShadowKeep = 0.5;   // a sombra na água pega pela metade (a luz entra e espalha): sem recorte duro
            static const float FoamPatchMin = 0.45; // espuma mais fraca entre as manchas, em fração
            static const float SunKeep = 0.8;      // o sol clareia o corpo da água menos que o chão (beira não estoura)
            static const float GlintPower = 140.0;
            static const float TorchPower = 48.0;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float2 depth : TEXCOORD1;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 cell : TEXCOORD0;
                float3 world : TEXCOORD1;
                float4 info : TEXCOORD2;   // x = vizinhas (0..255), y = água?, z = distância até a terra (m), w = barranco alto?
                float4 screen : TEXCOORD3;
                fixed fog : TEXCOORD4;
                SHADOW_COORDS(5)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Três ondas cruzadas: altura (x) e inclinação em x e z (yz). Só senos.
            inline float3 Waves(float2 p, float t)
            {
                float a = p.x * 0.90 + p.y * 0.35 + t * 1.30;
                float b = p.x * -0.40 + p.y * 1.10 + t * 1.05;
                float c = p.x * 1.70 - p.y * 1.30 + t * 2.10;
                float h = sin(a) * 0.5 + sin(b) * 0.35 + sin(c) * 0.15;
                float dx = cos(a) * 0.45 - cos(b) * 0.14 + cos(c) * 0.255;
                float dz = cos(a) * 0.175 + cos(b) * 0.385 - cos(c) * 0.195;
                return float3(h, dx, dz);
            }

            // Ruído parado do mundo, de 0 a 1: desenha a margem (a mesma sempre, em todo quadro).
            inline float Wobble(float2 p)
            {
                float a = sin(p.x * 0.83 + sin(p.y * 0.61) * 1.7);
                float b = sin(p.y * 1.27 + sin(p.x * 0.47) * 1.3);
                float c = sin((p.x + p.y) * 2.3 + sin(p.x * 1.9) * 0.8);
                return saturate(0.5 + 0.27 * (a + b) + 0.14 * c);
            }

            inline float Bit(float mask, float value) { return fmod(floor(mask / value), 2.0); }

            // Canto de dentro arredondado: distância até um arco de raio r encostado nas duas bordas (a e b são as
            // distâncias até cada uma). Longe do canto vale a distância até a borda mais perto, limitada a r.
            inline float RoundIn(float a, float b, float r)
            {
                return r - length(max(float2(r - a, r - b), 0.0));
            }

            inline float3 Shade(float3 n, fixed shadow, float3 world)
            {
            #ifdef BENTO_FX
                return BentoFxShade(n, shadow, world);
            #else
                return BentoShade(n, shadow, world);
            #endif
            }

            // Espelho borrado: quatro amostras em X em volta do ponto (a beirada do reflexo fica macia, sem degrau).
            inline float3 Mirror(float2 uv)
            {
                float2 o = _BentoMirror_TexelSize.xy * MirrorBlur;
                return (tex2D(_BentoMirror, uv + float2(o.x, o.y)).rgb + tex2D(_BentoMirror, uv + float2(-o.x, o.y)).rgb
                      + tex2D(_BentoMirror, uv + float2(o.x, -o.y)).rgb + tex2D(_BentoMirror, uv - o).rgb) * 0.25;
            }

            inline float SoftMin(float a, float b)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / CornerSoft);
                return lerp(b, a, h) - CornerSoft * h * (1.0 - h);
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                // Só a água sobe e desce; a faixa de terra fica parada, colada no chão.
                world.y += Waves(world.xz, _Time.y * _WaveSpeed).x * _WaveHeight * v.color.g;
                o.pos = mul(UNITY_MATRIX_VP, world);
                o.world = world.xyz;
                o.cell = v.uv;
                // w: 0 margem baixa, 1 pé de barranco alto, 2 pé de barranco alto do terreno novo (margem redonda).
                o.info = float4(floor(v.color.r * 255.0 + 0.5), v.color.g, v.depth.x, v.color.b + v.depth.y);
                o.screen = ComputeScreenPos(o.pos);
                o.fog = BentoFog(-mul(UNITY_MATRIX_V, world).z);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = i.world.xz;
                float2 c = i.cell;
                float mask = i.info.x;
                float isWater = step(0.5, i.info.y);

                // Distância (m) até a célula vizinha do outro tipo: bordas com união macia, cantos redondos.
                float d = 9.0;
                if (Bit(mask, 1.0) > 0.5) d = SoftMin(d, c.x);
                if (Bit(mask, 2.0) > 0.5) d = SoftMin(d, _Cell - c.x);
                if (Bit(mask, 4.0) > 0.5) d = SoftMin(d, c.y);
                if (Bit(mask, 8.0) > 0.5) d = SoftMin(d, _Cell - c.y);
                if (Bit(mask, 16.0) > 0.5) d = min(d, length(c));
                if (Bit(mask, 32.0) > 0.5) d = min(d, length(float2(_Cell - c.x, c.y)));
                if (Bit(mask, 64.0) > 0.5) d = min(d, length(float2(c.x, _Cell - c.y)));
                if (Bit(mask, 128.0) > 0.5) d = min(d, length(float2(_Cell - c.x, _Cell - c.y)));
                // Terreno novo, pé de barranco (cartão 102): a parede é reta e o lago ficava retangular. Nos cantos de
                // dentro a margem faz um arco de raio _BankRound; no resto uma prainha de _BankMin a _BankMax acompanha
                // a parede (nos cantos de fora ela já dá a volta em arco, pela distância ao canto).
                float roundBank = step(1.5, i.info.w);
                if (roundBank > 0.5)
                {
                    float r = min(_BankRound, _Cell * RoundCell);
                    float w = Bit(mask, 1.0), e = Bit(mask, 2.0), so = Bit(mask, 4.0), no = Bit(mask, 8.0);
                    if (w * so > 0.5) d = min(d, RoundIn(c.x, c.y, r));
                    if (e * so > 0.5) d = min(d, RoundIn(_Cell - c.x, c.y, r));
                    if (w * no > 0.5) d = min(d, RoundIn(c.x, _Cell - c.y, r));
                    if (e * no > 0.5) d = min(d, RoundIn(_Cell - c.x, _Cell - c.y, r));
                }
                d = max(d, 0.0);
                // Com sinal (positiva na água) e empurrada pelo ruído: a margem de verdade, em metros.
                // Ao pé de barranco alto a água não sobe; a margem ondula para dentro dela, como uma prainha.
                float landIn = lerp(lerp(_ShoreOut, _BankOut, step(0.5, i.info.w)), _BankMax, roundBank);
                float waterIn = lerp(_ShoreIn * (1.0 - step(0.5, i.info.w)), -_BankMin, roundBank);
                float shore = lerp(d, -d, 1.0 - isWater) + lerp(-landIn, waterIn, Wobble(p));
                clip(shore + isWater * 10.0);   // na faixa de terra, some onde a água não chega

                float3 w = Waves(p, t);
                float3 fine = Waves(p.yx * 2.7 + 11.0, t * 1.6);
                float3 n = normalize(float3(-(w.y * 0.10 + fine.z * 0.05), 1.0, -(w.z * 0.10 + fine.y * 0.05)));
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                fixed shadow = lerp(ShadowKeep, 1.0, SHADOW_ATTENUATION(i));

                // Profundidade: exata perto da margem, a do vértice no miolo.
                float depth = max(min(max(shore, 0.0), 2.0), i.info.z);
                float clear = 1.0 - saturate(depth / _ClearM);
                float3 water = lerp(_Shallow.rgb, _Deep.rgb, smoothstep(0.0, _DeepM, depth));
                water = lerp(water, _Abyss.rgb, smoothstep(_AbyssM * 0.55, _AbyssM, depth));
                // Fundo de areia aparece na beira, com a rede de luz (caustica) andando por cima.
                float caustic = abs(sin(p.x * 3.1 + w.x * 1.5 + t * 0.9) + sin(p.y * 2.7 - w.x * 1.3 + t * 0.7));
                caustic = pow(saturate(1.0 - caustic * 0.75), 3.0) * _Caustics;
                water = lerp(water, _Bottom.rgb, clear * 0.55) + caustic * (clear * 0.8 + 0.2 * (1.0 - smoothstep(0.0, _DeepM, depth)));
                float3 lit = water * lerp(Shade(n, 0.0, i.world), Shade(n, shadow, i.world), SunKeep);

                // Reflexo: céu em degradê, margens escuras perto da terra e, com espelho, a fase de verdade.
                float3 r = reflect(-view, n);
                float3 sky = lerp(_VrFogColor.rgb, _VrSkyTint.rgb * 1.1 + 0.06, saturate(r.y * 1.6));
                sky *= SkyKeep * (1.0 - 0.55 * _VrDark) * (1.0 - 0.5 * _VrCave);
                float bank = saturate(1.0 - depth / _BankM);
                sky = lerp(sky, _VrGroundTint.rgb * 0.5 * (1.0 - 0.5 * _VrDark), bank * 0.55);
                float2 suv = i.screen.xy / i.screen.w + n.xz * _MirrorWarp;
                float3 mirror = Mirror(suv) * SkyKeep;
                // Perto da terra o espelho mostraria o barranco em degraus da grade: ali fica o reflexo desenhado.
                float3 refl = lerp(sky, mirror, saturate(_BentoMirrorOn) * MirrorMax * smoothstep(_MirrorFrom, _MirrorFull, depth));
                float fresnel = ReflectMin + (ReflectMax - ReflectMin) * pow(1.0 - saturate(dot(n, view)), 4.0);
                // Na beira clara a água mostra mais o fundo que o céu (não fica um vidro claro).
                fresnel *= lerp(1.0, ShallowKeep, clear);
                lit = lerp(lit, refl, fresnel * _Reflect);

                // Brilho do sol e das tochas na onda (some na sombra e no escuro).
                float3 h = normalize(BentoSunDir + view);
                lit += pow(saturate(dot(n, h)), GlintPower) * _Glint * shadow * (1.0 - _VrDark) * (1.0 - 0.7 * _VrCave);
                for (int k = 0; k < 4; k++)
                {
                    if (k >= (int)_VrGlowCount) break;
                    float3 toL = _VrGlow[k].xyz - i.world;
                    float dist = length(toL);
                    float reach = saturate(1.0 - dist / max(_VrGlow[k].w * 1.6, 0.001));
                    float3 hk = normalize(toL / max(dist, 0.001) + view);
                    lit += _VrGlowColor[k].rgb * pow(saturate(dot(n, hk)), TorchPower) * reach * 0.9;
                }

                // Espuma: faixa na margem que vai e volta, e um anel fraco mais longe que se abre devagar.
                float breath = 0.75 + 0.25 * sin(t * 1.3 + p.x * 0.7 + p.y * 0.5);
                float edge = _FoamWidth * breath * (0.75 + 0.5 * Wobble(p * 3.1 + 7.0));
                float foam = 1.0 - smoothstep(edge * 0.55, edge, shore);
                float ringAt = _FoamWidth * 1.6 + 0.35 * frac(t * 0.22 + Wobble(p * 0.5) * 0.6);
                float ring = (1.0 - smoothstep(0.0, 0.07, abs(shore - ringAt))) * (1.0 - frac(t * 0.22 + Wobble(p * 0.5) * 0.6)) * 0.45;
                // A faixa quebra em manchas que andam devagar: nunca uma fita branca lisa.
                float patches = lerp(FoamPatchMin, 1.0, Wobble(p * 4.3 + float2(t * 0.13, -t * 0.09)));
                foam = saturate(max(foam * patches, ring)) * _Foam * step(0.0, shore);
                float3 foamLit = _FoamColor.rgb * Shade(float3(0, 1, 0), shadow, i.world);
                lit = lerp(lit, foamLit, foam);

                // Areia molhada onde a terra entra na água (só na água: na faixa de terra o pixel já sumiu).
                float sand = (1.0 - step(0.0, shore)) * isWater;
                lit = lerp(lit, _Sand.rgb * Shade(float3(0, 1, 0), shadow, i.world), sand);

                return fixed4(lerp(lit, _VrFogColor.rgb, i.fog), 1);
            }
            ENDCG
        }
    }
}
