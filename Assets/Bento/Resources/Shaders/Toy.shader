// Material único do estilo "brinquedo de plástico e massinha" (cartão 70).
// Luz em faixas suaves com o sol do tema, preenchimento frio do lado oposto, ambiente de céu e chão,
// sombra colorida (nunca cinza), degradê de cima para baixo, borda clara, textura barata por tipo de
// material (uma amostra de uma textura de ruído de 128 px) e a névoa do projeto.
// Uma passada de cor, uma de contorno (só desenha com _Outline = 1) e a de sombra. Sem textura de profundidade.
Shader "Bento/Toy"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        _NoFog ("No Fog", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 1
        // Contorno só em personagens, inimigos e objetos de mexer: o padrão é desligado.
        _Outline ("Outline", Float) = 0
        _OutlineWidth ("Outline Width", Float) = 2.4
        // Acabamento: brilho (0 fosco, 1 plástico brilhante), metal (reflexo do céu) e emissivo (fogo, cristal).
        _Gloss ("Gloss", Range(0,1)) = 0.3
        _Metal ("Metal", Range(0,1)) = 0
        _Emit ("Emit", Range(0,1)) = 0
        // Quanto o pé da peça escurece em relação ao topo (degradê no espaço do objeto, vem da cor do vértice .a).
        _Grad ("Gradient", Range(0,1)) = 0.12
        // Textura: 0 plástico liso, 1 madeira, 2 pedra, 3 pelo/tecido, 4 folha. _TexAmount = força.
        _Kind ("Kind", Float) = 0
        // Personagens e peças de jogo: quanto a luz perde a cor do tema (0 = toda a cor, 1 = só claro e escuro),
        // para a criança reconhecer o robô, o Bipe e o amarelo de mexer em qualquer bioma.
        _Neutral ("Neutral light", Range(0,1)) = 0
        _TexAmount ("Texture Amount", Range(0,1)) = 1
        // Estêncil (só o macacão inteiro usa): a cor escreve _SRef e o contorno só desenha onde não há macacão, para as peças lerem como uma só.
        _SRef ("Stencil ref", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _SComp ("Stencil comp (contorno)", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _SPass ("Stencil pass (cor)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Stencil { Ref [_SRef] Comp Always Pass [_SPass] }
            // Sem descarte de face: morros de fundo e folhas são vistos por dentro; a normal vira para a câmera.
            Cull Off
            ZTest [_ZTest]
            ZWrite [_ZWrite]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
            #pragma multi_compile __ BENTO_FX
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            fixed4 _Color;
            float _NoFog, _Gloss, _Metal, _Emit, _Grad, _Kind, _TexAmount, _Neutral;
            fixed4 _LightColor0;
            // Do tema (LookSetup / ToyLook): cor da sombra e do preenchimento, e o ruído compartilhado.
            fixed4 _VrShadowTint;
            fixed4 _VrFillTint;
            sampler2D _VrToyNoise;
            // Cartão 98: 0 = objetos de antes, 1 = só cor (nível Leve), 2 = cor, malha e vento.
            // Peça de cenário (árvore, pedra, casa) vem marcada na malha (quarto UV, x = 1), não no material: o Objetos
            // troca a malha por uma cópia marcada e o material continua o mesmo de todo mundo.
            float _VrFxObjetos;
            static const float GustM = 0.11;        // m de balanço a mais da copa nas rajadas
            static const float FlutterM = 0.012;     // m de tremor fino das folhas
            static const float VaryLeaf = 0.13;      // quanto o tom da copa muda de uma árvore para outra
            static const float VaryOther = 0.07;     // tronco, pedra e casa mudam menos
            static const float3 VaryWarm = float3(1.10, 1.02, 0.82);
            static const float3 VaryCool = float3(0.90, 1.00, 1.08);
            static const float LeafUnder = 0.70;     // copa vista por baixo
            static const float LeafBack = 0.22;      // sol atravessando a folha, visto contra a luz
            static const float3 LeafBackTint = float3(1.15, 1.20, 0.55);
            static const float SceneryGrad = 1.3;    // quanto o degradê do pé cresce no cenário
            static const float SceneryRim = 0.7;     // borda clara a mais nas peças de quina
            #include "Vida.cginc"
            // _VrCave (caverna, cartão 77) e as luzes de ponto (cartão 79) vêm do BentoLight.cginc.

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 mark : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : TEXCOORD0;   // a = altura no degradê (0 pé, 1 topo)
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                fixed fog : TEXCOORD3;
                SHADOW_COORDS(4)
                fixed3 vary : TEXCOORD5;    // cartão 98: claro/escuro e quente/frio da peça, de -1 a 1; z = peça de cenário
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                #ifdef BENTO_FX
                // Terceira volta: a peça marcada pelo Vida mexe antes de qualquer conta (ver Vida.cginc).
                VidaMove(v.vertex, v.normal, v.mark, v.color.a, _VrFxObjetos);
                #endif
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = fixed4(v.color.rgb * _Color.rgb, v.color.a);
                o.fog = BentoFog(-UnityObjectToViewPos(v.vertex).z) * (1.0 - _NoFog);
                o.vary = 0;
                #ifdef BENTO_FX
                // Folhas balançam: mais no alto da peça (o alfa do vértice é a altura), nada no pé.
                float leaf = step(3.5, _Kind) * step(_Kind, 4.5) * v.color.a * v.color.a * _VrFxAo.z;
                float3 moved = o.world;
                moved.x += sin(_Time.y * 1.3 + o.world.x * 0.35 + o.world.z * 0.27) * leaf;
                moved.z += sin(_Time.y * 1.05 + o.world.x * 0.22 - o.world.z * 0.31 + 1.7) * leaf * 0.7;
                // Cartão 98: o tom sai do lugar da peça no mundo (ondas largas: vizinhas de uma mesma casa ficam iguais).
                float3 origin = float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w);
                float scenery = step(0.5, v.mark.x) * step(0.5, _VrFxObjetos);
                o.vary = fixed3(sin(origin.x * 0.83 + sin(origin.z * 0.61) * 1.7) * sin(origin.z * 0.77 + origin.x * 0.29 + 0.6),
                                sin(origin.x * 0.47 - origin.z * 0.71 + 2.3), 1.0) * scenery;
                // Rajadas: a copa inteira vai e volta devagar, cada árvore no seu tempo, e a folha treme fino.
                float gust = step(0.5, v.mark.x) * step(1.5, _VrFxObjetos) * step(3.5, _Kind) * step(_Kind, 4.5) * v.color.a;
                float phase = origin.x * 0.9 + origin.z * 1.3;
                float push = sin(_Time.y * 0.8 + phase) * (0.6 + 0.4 * sin(_Time.y * 0.23 + phase * 0.37));
                moved.x += (push * GustM + sin(_Time.y * 3.1 + o.world.y * 2.3 + o.world.z * 1.9) * FlutterM) * gust;
                moved.z += (push * GustM * 0.6 + sin(_Time.y * 2.7 + o.world.x * 2.1 + 0.8) * FlutterM) * gust;
                o.pos = mul(UNITY_MATRIX_VP, float4(moved, 1.0));
                #endif
                TRANSFER_SHADOW(o);
                return o;
            }

            static const float SunSoft = 0.16;    // largura da passagem sombra -> luz
            static const float SunMid = 0.08;     // n·l onde fica a meia luz
            static const float RimPower = 3.0;
            static const float RimAmount = 0.18;
            static const float TexScale = 0.55;   // repetições do ruído por metro
            // Caverna: sombra cinza-quente (não azul), breu mais fundo longe das luzes e poças de luz mais quentes.
            static const float3 CaveShadow = float3(0.50, 0.47, 0.47);
            static const float3 CaveNight = float3(0.36, 0.35, 0.42);
            static const float3 CaveWarm = float3(1.12, 0.96, 0.80);   // luz de ponto na caverna: mais quente
            static const float3 CaveSun = float3(0.92, 0.88, 0.84);  // a luz de cima (frestas) perde o azul
            static const float CaveDeeper = 0.15;   // quanto o breu do cenário da caverna passa do escuro do tema
                                                   // (peças de jogo e personagens ficam no escuro do tema: a criança precisa vê-las)
            static const float CaveFill = 0.3;     // preenchimento frio que sobra na caverna
            static const float CaveRim = 0.35;     // borda clara longe das luzes
            static const float StoneShadowGray = 0.7;   // pedra: sombra menos tingida (paredes grandes viravam azul)

            // Ruído do tipo de material, de -1 a 1 (0 = sem mudança). Uma amostra, projetada pelo eixo dominante da normal.
            float Grain(float3 w, float3 n)
            {
                float3 a = abs(n);
                float2 uv = a.y > max(a.x, a.z) ? w.xz : (a.x > a.z ? w.zy : w.xy);
                float k = _Kind;
                // Madeira: veios esticados num eixo; pedra: manchas e camadas; pelo: fino; folha: manchas grandes.
                float2 scale = k < 1.5 ? float2(0.35, 3.5) : (k < 2.5 ? float2(1.0, 1.0) : (k < 3.5 ? float2(3.0, 3.0) : float2(0.6, 0.6)));
                fixed4 t = tex2D(_VrToyNoise, uv * TexScale * scale);
                float g = 0;
                if (k < 0.5) g = (t.r - 0.5) * 0.10;                                  // plástico: quase liso, só um respiro
                else if (k < 1.5) g = (t.b - 0.5) * 0.55 + (t.r - 0.5) * 0.12;          // madeira
                else if (k < 2.5) g = (t.g - 0.5) * 0.45 + (t.r - 0.5) * 0.35 + (frac(w.y * 1.6 + t.g * 0.6) < 0.12 ? -0.12 : 0); // pedra com camadas
                else if (k < 3.5) g = (t.a - 0.5) * 0.45;                              // pelo e tecido
                else g = (t.g - 0.5) * 0.5 + (t.r - 0.5) * 0.15;                       // folha
                return g * _TexAmount;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = normalize(_WorldSpaceCameraPos - i.world);
                n = dot(n, v) < 0 ? -n : n;
                // Sem sol na cena (menus, guarda-roupa): usa o sol fixo do jogo e luz branca.
                float hasSun = step(0.0001, dot(_LightColor0.rgb, float3(1, 1, 1)));
                float3 l = hasSun > 0.5 ? normalize(_WorldSpaceLightPos0.xyz) : BentoSunDir;
                fixed shadow = SHADOW_ATTENUATION(i);
                float ndl = dot(n, l);
                float sun = smoothstep(SunMid - SunSoft, SunMid + SunSoft, ndl) * shadow;

                float3 hemi = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb, n.y * 0.5 + 0.5);
                // Só o cenário pega o clima de caverna: peças de jogo e personagens (_Neutral) ficam como no resto do jogo.
                float cave = _VrCave * (1.0 - saturate(_Neutral / 0.65));
                float3 dark = _VrShadowTint.rgb * (0.6 + 0.4 * hemi);
                float stone = step(1.5, _Kind) * step(_Kind, 2.5);
                dark = lerp(dark, dot(dark, float3(0.3, 0.59, 0.11)).xxx, stone * StoneShadowGray);
                dark = lerp(dark, CaveShadow * (0.6 + 0.4 * hemi), cave);
                float3 lightCol = hasSun > 0.5 ? _LightColor0.rgb : float3(1, 1, 1);
                // Cor do sol pela metade: o matiz do tema tinge, mas amarelo continua amarelo (coletável, objeto de mexer).
                float lum = dot(lightCol, float3(0.3, 0.59, 0.11));
                lightCol = lerp(float3(lum, lum, lum), lightCol, 0.5);
                lightCol = lerp(lightCol, lum * CaveSun, cave);
                float3 light = lerp(dark, lightCol + hemi * 0.15, sun);
                // Preenchimento: luz fria e fraca de trás do sol, para o lado escuro não virar chapado.
                float fill = saturate(dot(n, normalize(float3(-l.x, 0.3, -l.z))));
                light += _VrFillTint.rgb * fill * (1.0 - sun) * lerp(1.0, CaveFill, cave);
                light = lerp(light, dot(light, float3(0.3, 0.59, 0.11)).xxx, _Neutral);
                #ifdef BENTO_FX
                // Oclusão do mapa de cima; peças de jogo e personagens pegam menos, para continuarem fáceis de ver.
                light *= BentoFxAoLight(BentoFxOcc(i.world, n) * (1.0 - 0.6 * saturate(_Neutral / 0.65)), sun);
                #endif

                float grain = Grain(i.world, n);
                float3 albedo = i.color.rgb * (1.0 + grain);
                float grad = lerp(1.0 - _Grad, 1.0 + _Grad * 0.2, i.color.a);
                #ifdef BENTO_FX
                float scenery = step(0.5, i.vary.z);
                float leafy = scenery * step(3.5, _Kind) * step(_Kind, 4.5);
                float boxy = scenery - leafy;
                if (scenery > 0.5)
                {
                    // Tom da peça: mais claro ou escuro, e puxado para o quente ou para o frio.
                    float amount = lerp(VaryOther, VaryLeaf, leafy);
                    albedo *= 1.0 + i.vary.x * amount;
                    float3 hue = lerp(VaryCool, VaryWarm, i.vary.y * 0.5 + 0.5);
                    albedo *= lerp(float3(1, 1, 1), hue, abs(i.vary.y) * lerp(0.35, 1.0, leafy));
                    // Copa: gomos largos de tom, o lado de baixo mais fundo e o alto mais claro.
                    float3 a = abs(n);
                    float2 uv = a.y > max(a.x, a.z) ? i.world.xz : (a.x > a.z ? i.world.zy : i.world.xy);
                    float clump = tex2D(_VrToyNoise, uv * 0.07).g;
                    float under = smoothstep(-0.7, 0.3, normalize(i.normal).y);
                    albedo *= lerp(1.0, lerp(0.86, 1.10, clump) * lerp(LeafUnder, 1.0, under) * lerp(0.92, 1.08, i.color.a), leafy);
                    // Peça de quina (casa, cerca, caixote): pé mais fundo, para assentar no chão.
                    grad = lerp(grad, lerp(1.0 - _Grad * (1.0 + SceneryGrad), 1.0 + _Grad * 0.3, i.color.a), boxy);
                }
                #endif
                float3 col = albedo * light * grad;
                #ifdef BENTO_FX
                // Copa contra a luz: o sol atravessa a folha.
                col += albedo * LeafBackTint * lightCol * (leafy * LeafBack * pow(saturate(dot(v, -l)), 2.0) * (1.0 - sun) * shadow);
                #endif

                // Plástico: mancha de reflexo do sol, com borda macia; metal: reflete o céu.
                float3 h = normalize(l + v);
                float nh = saturate(dot(n, h));
                float spec = smoothstep(0.90, 0.94, pow(nh, 2.0 + _Gloss * 6.0));
                col += lightCol * spec * _Gloss * 0.35 * shadow;
                float ndv = saturate(dot(n, v));
                float3 sky = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb * 1.15, saturate(reflect(-v, n).y * 0.5 + 0.5));
                col = lerp(col, albedo * sky + spec * 0.4, _Metal * 0.6);
                // Borda clara: separa a peça do fundo.
                float glow;
                float3 points = BentoPoints(i.world, n, glow);
                float rim = pow(1.0 - ndv, RimPower) * RimAmount * lerp(0.55, 1.0, sun) * lerp(1.0, CaveRim + (1.0 - CaveRim) * glow, cave);
                #ifdef BENTO_FX
                rim *= 1.0 + boxy * SceneryRim;
                // Luz do céu por cima: tampo de caixote e telhado destacam das paredes.
                col += albedo * _VrSkyTint.rgb * (boxy * 0.08 * saturate(normalize(i.normal).y));
                #endif
                col += lerp(albedo, float3(1, 1, 1), 0.5) * rim;

                // Escuro: longe das luzes, a luz da lua (ou o breu da caverna).
                float darkAmount = saturate(_VrDark + cave * CaveDeeper);
                col *= lerp(float3(1, 1, 1), lerp(BentoNight, CaveNight, cave), darkAmount);
                // Pontos de luz (cartão 79): somam por cima, cheios no escuro e na sombra, fracos no sol.
                // Peças de jogo e personagens pegam a luz mais clara que colorida: o amarelo e o robô continuam legíveis.
                points *= lerp(float3(1, 1, 1), CaveWarm, cave);
                points = lerp(points, dot(points, float3(0.3, 0.59, 0.11)).xxx, _Neutral * 0.5);
                col += albedo * grad * points * BentoPointAmount(sun);
                col = lerp(col, albedo * 1.2, _Emit);
                col = lerp(col, i.color.rgb, _NoFog);
                #ifdef BENTO_FX
                // O alfa diz ao brilho de tela (GraficoPost) o que é fogo, cristal e lava: 1 = nada, menos = brilha.
                return fixed4(lerp(col, _VrFogColor.rgb, i.fog), 1.0 - _Emit * 0.7 * (1.0 - i.fog));
                #endif
                return fixed4(lerp(col, _VrFogColor.rgb, i.fog), 1);
            }
            ENDCG
        }
        // Sombra de verdade (cartão 79, desligada por padrão: GlowField.RealShadowsDefault): a luz de ponto do Unity
        // que o GlowField acende na luz mais perto. Mesma queda e mesma conta das luzes de ponto da passada de cor.
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdadd_fullshadows
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            fixed4 _Color;
            fixed4 _LightColor0;
            float _Neutral, _Emit, _VrFxObjetos;
            #include "Vida.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 mark : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed3 color : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                fixed fog : TEXCOORD3;
                UNITY_SHADOW_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VidaMove(v.vertex, v.normal, v.mark, v.color.a, _VrFxObjetos);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color.rgb * _Color.rgb;
                o.fog = BentoFog(-UnityObjectToViewPos(v.vertex).z);
                UNITY_TRANSFER_SHADOW(o, float2(0, 0));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = normalize(_WorldSpaceCameraPos - i.world);
                n = dot(n, v) < 0 ? -n : n;
                float3 d = _WorldSpaceLightPos0.xyz - i.world;
                float3 l = normalize(d);
                #if defined(POINT) || defined(POINT_COOKIE)
                float k = saturate(1.0 - length(mul(unity_WorldToLight, float4(i.world, 1)).xyz));
                #else
                float k = 0;
                #endif
                float att = k * k * (3.0 - 2.0 * k);
                float ndl = saturate(dot(n, l) * (1.0 - BentoPointWrap) + BentoPointWrap);
                float shadow = UNITY_SHADOW_ATTENUATION(i, i.world);
                float3 c = _LightColor0.rgb;
                c = lerp(c, dot(c, float3(0.3, 0.59, 0.11)).xxx, _Neutral * 0.5);
                float3 col = i.color * c * (att * ndl * shadow * BentoPointAmount(0.5)) * (1.0 - _Emit);
                return fixed4(col * (1.0 - i.fog), 1);
            }
            ENDCG
        }
        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode"="Always" }
            Cull Front
            ZWrite On
            Offset 2, 2
            Stencil { Ref [_SRef] Comp [_SComp] }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            fixed4 _Color;
            float _Outline, _OutlineWidth, _Neutral, _VrFxObjetos;
            float _VrOutlinePx;   // global: contorno fixo em pixels (fotos de robô e item); 0 = pela altura da tela
            #include "Vida.cginc"
            static const float ThinFrom = 12.0;   // m: daqui o contorno afina
            static const float ThinTo = 40.0;
            static const float ThinWidth = 0.5;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 mark : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; fixed3 color : TEXCOORD0; fixed fog : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VidaMove(v.vertex, v.normal, v.mark, v.color.a, _VrFxObjetos);
                // As malhas arredondadas têm normais contínuas: crescer pela normal na tela não abre fresta.
                float4 clip = UnityObjectToClipPos(v.vertex);
                float2 halfScreen = _ScreenParams.xy * 0.5;
                float2 nrm = mul((float3x3)UNITY_MATRIX_VP, UnityObjectToWorldNormal(v.normal)).xy;
                nrm *= rsqrt(max(dot(nrm, nrm), 1e-8));
                float px = (_VrOutlinePx > 0.0 ? _VrOutlinePx : _OutlineWidth * _ScreenParams.y / 1000.0) * lerp(1.0, ThinWidth, saturate((clip.w - ThinFrom) / (ThinTo - ThinFrom)));
                clip.xy += nrm / halfScreen * px * clip.w;
                o.pos = _Outline > 0.5 ? clip : float4(2, 2, 2, 1);
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                // O mesmo escuro da passada de cor (caverna incluída, só no cenário), para o contorno não brilhar no breu.
                float cave = _VrCave * (1.0 - saturate(_Neutral / 0.65));
                float darkAmount = saturate(_VrDark + cave * 0.15);
                float3 night = lerp(float3(1, 1, 1), lerp(lerp(BentoNight, float3(0.36, 0.35, 0.42), cave),
                    lerp(BentoWarm, float3(1.12, 0.96, 0.80), cave), BentoGlow(world)), darkAmount);
                o.color = BentoOutlineColor(v.color.rgb * _Color.rgb) * 0.75 * night;
                o.fog = BentoFog(-UnityObjectToViewPos(v.vertex).z);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { return fixed4(lerp(i.color, _VrFogColor.rgb, i.fog), 1); }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; UNITY_VERTEX_OUTPUT_STEREO };
            float _VrFxObjetos, _Kind;
            static const float CrownShrinkM = 0.14;   // m: a copa de bolas encolhe na sombra que lança
            #include "Vida.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 mark : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VidaMove(v.vertex, v.normal, v.mark, v.color.a, _VrFxObjetos);
                // Cartão 98: bola de poucos lados faz sombra facetada em si mesma. A copa lança a sombra de um
                // pouco mais para dentro (só no mapa de sombra da luz, não na profundidade da câmera).
                if (unity_LightShadowBias.z != 0.0)
                {
                    float crown = step(0.5, v.mark.x) * step(1.5, _VrFxObjetos) * step(3.5, _Kind) * step(_Kind, 4.5);
                    float scale = max(length(float3(unity_ObjectToWorld[0].x, unity_ObjectToWorld[1].x, unity_ObjectToWorld[2].x)), 1e-4);
                    v.vertex.xyz -= v.normal * (CrownShrinkM * crown / scale);
                }
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            fixed4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
