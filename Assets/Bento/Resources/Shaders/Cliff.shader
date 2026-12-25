Shader "Bento/Cliff"
{
    // Paredão de rocha (cartão 96): laterais do chão e montanhas da borda. Textura de rocha feita por código,
    // projetada pelo mundo, com camadas, rachaduras, relevo falso, beirada de grama ou neve no alto e bruma ao longe.
    // Vértice: cor = rocha (a = bruma), uv0 = (m abaixo do topo, m acima do pé), uv1 = cor da beirada (w = força da rocha).
    Properties
    {
        _RockTex ("Rock (r tom, gb relevo, a rachadura)", 2D) = "gray" {}
        _RockScale ("Rock tiles per metre", Float) = 0.17
        _Relief ("Fake relief", Range(0,3)) = 1.5
        _Lip ("Top lip (grass, snow)", Range(0,1)) = 1
        _Moss ("Moss streaks", Range(0,1)) = 0
        _Strata ("Strata contrast", Range(0,1)) = 0.6
        _Cracks ("Crack darkness", Range(0,1)) = 1
        _Glow ("Glowing cracks (lava)", Range(0,1)) = 0
        _GlowColor ("Glow colour", Color) = (1, 0.5, 0.1, 1)
        _Hang ("Ledge cover hanging over each layer (border)", Range(0,1)) = 0
        // Cartão 98: a parede de cada bioma. Só vale com os objetos novos ligados (_VrFxObjetos) e _ObBase.w = 1.
        _ObBase ("Com objetos: rachadura, camadas, relevo, ligado", Vector) = (1, 0.6, 0.8, 0)
        _ObA ("Colunas de basalto, faixas de arenito, blocos de gelo, pedra molhada", Vector) = (0, 0, 0, 0)
        _ObB ("Nuvem fofa, raizes e lama, granito, musgo nas camadas", Vector) = (0, 0, 0, 0)
        _ObTint ("Segunda cor (faixa, fundo do gelo, raiz, sombra da nuvem)", Color) = (1, 1, 1, 1)
        _ObSize ("Largura e altura do bloco, largura da coluna (m), textura que fica", Vector) = (2.6, 1.9, 0.9, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
            // Só existe com o gráfico novo: usa sempre a luz dele.
            #define BENTO_FX 1
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            sampler2D _RockTex;
            float _RockScale, _Relief, _Lip, _Moss, _Strata, _Hang, _Cracks, _Glow;
            fixed4 _GlowColor;
            float4 _ObBase, _ObA, _ObB, _ObSize;
            fixed4 _ObTint;
            float _VrFxObjetos;
            inline float Hash1(float x) { return frac(sin(x * 12.9898 + 4.1) * 43758.5453); }
            static const float LipBase = 0.50;     // m de beirada no alto da parede
            static const float LipWave = 0.55;     // m que a beirada sobe e desce
            static const float LipShade = 0.26;    // m de sombra logo abaixo da beirada
            static const float RockGain = 1.38;    // a textura e as juntas escurecem: devolve o tom do tema
            static const float FootM = 1.3;        // m do pé da parede que escurecem
            static const float HazeAmount = 0.5;   // quanto a bruma cobre a montanha mais longe

            struct appdata
            {
                float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR;
                float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                fixed fog : TEXCOORD3;
                SHADOW_COORDS(4)
                float2 wall : TEXCOORD5;
                fixed4 lip : TEXCOORD6;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                o.wall = v.uv0.xy;
                o.lip = v.uv1;
                o.fog = BentoFog(-UnityObjectToViewPos(v.vertex).z);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 w = abs(n);
                w /= (w.x + w.y + w.z);
                float strength = i.lip.a;
                fixed4 rx = tex2D(_RockTex, i.world.zy * _RockScale);
                fixed4 rz = tex2D(_RockTex, i.world.xy * _RockScale);
                fixed4 ry = tex2D(_RockTex, i.world.xz * _RockScale);
                fixed4 rock = rx * w.x + rz * w.z + ry * w.y;
                // Tom largo (uns 25 m): quebra a repetição e entorta as camadas.
                float along = i.world.x + i.world.z;
                fixed big = tex2D(_RockTex, float2(along, i.world.y * 1.7) * _RockScale * 0.19).r;

                // Relevo falso: a inclinação guardada na textura vira a normal da luz.
                float2 gx = rx.gb - 0.5, gz = rz.gb - 0.5, gy = ry.gb - 0.5;
                float3 bump = float3(0, gx.y, gx.x) * w.x + float3(gz.x, gz.y, 0) * w.z + float3(gy.x, 0, gy.y) * w.y;
                // Cartão 98: com os objetos novos, cada bioma troca a força da rachadura, das camadas e do relevo.
                float ob = step(0.5, _VrFxObjetos) * _ObBase.w;
                float cracks = lerp(_Cracks, _ObBase.x, ob), strata = lerp(_Strata, _ObBase.y, ob), relief = lerp(_Relief, _ObBase.z, ob);
                float4 sa = _ObA * ob, sb = _ObB * ob;
                // Ao longo da face: z nas faces viradas para x, x nas outras.
                float faceX = step(w.z, w.x);
                float u = lerp(i.world.x, i.world.z, faceX);
                float3 alongDir = lerp(float3(1, 0, 0), float3(0, 0, 1), faceX);
                // Montanha da borda (longe): os desenhos ficam quatro vezes maiores, para não virar chiado.
                float3 obSize = _ObSize.xyz * (1.0 + 3.0 * step(50.0, i.wall.x));
                float3 nl = normalize(n - bump * (relief * strength));

                // Camadas: cada uma com o seu tom e uma junta escura fina entre elas.
                float s = i.world.y * 0.62 + (big - 0.5) * 1.5 + sin(dot(i.world.xz, float2(0.13, 0.09))) * 0.35;
                float layer = floor(s);
                float f = s - layer;
                float tone = frac(sin(layer * 12.9898) * 43758.5453);
                float seam = 1.0 - smoothstep(0.0, 0.07, min(f, 1.0 - f) + (rock.r - 0.5) * 0.06);
                float k = strata * strength * saturate(1.0 - w.y * 1.6);

                // Nuvem não é pedra e gelo é liso: a textura some ou quase.
                float kept = lerp(1.0, _ObSize.w, ob);
                float3 albedo = i.color.rgb * lerp(1.0, rock.r * 2.0, 0.8 * strength * kept);
                albedo *= 1.0 + (tone - 0.5) * 0.36 * k;
                albedo *= 1.0 - seam * 0.30 * k;
                // A textura guarda a rachadura larga e macia; o corte fino é feito aqui (fica nítido de perto, sem serrilha).
                float crack = smoothstep(0.50, 0.62, rock.a);
                albedo *= 1.0 - crack * 0.42 * cracks * strength;
                albedo *= lerp(0.88, 1.10, big) * lerp(1.0, RockGain, strength);

                float side = saturate(1.0 - w.y * 1.6) * strength;   // só na face em pé, e na rocha
                float lava = 0.0, gloss = 0.0;
                if (sa.x > 0.01)
                {
                    // Vulcão: colunas de basalto em pé, cada uma com o seu tom e quebrada em alturas diferentes.
                    float cu = u / obSize.z + (big - 0.5) * 0.25;
                    float ci = floor(cu), cf = cu - ci;
                    float ct = Hash1(ci);
                    float cseam = 1.0 - smoothstep(0.0, 0.11, min(cf, 1.0 - cf));
                    float ch = frac(i.world.y * 0.5 + ct * 7.0);
                    float cbreak = 1.0 - smoothstep(0.0, 0.05, min(ch, 1.0 - ch));
                    float m = sa.x * side;
                    albedo *= 1.0 + (ct - 0.5) * 0.34 * m;
                    albedo *= 1.0 - max(cseam, cbreak * 0.55) * 0.55 * m;
                    nl = normalize(nl + alongDir * ((cf - 0.5) * 1.1 * m));
                    // Lava nas juntas, só perto do chão e só em algumas.
                    lava = cseam * smoothstep(1.7, 0.15, i.wall.y) * step(0.62, Hash1(ci + 31.0)) * m * step(i.wall.x, 50.0);
                }
                if (sa.y > 0.01)
                {
                    // Deserto: faixas largas de arenito, tortas, com um sulco fino de vento entre elas.
                    float bs = i.world.y * 0.9 + (big - 0.5) * 1.4 + sin(u * 0.21) * 0.3;
                    float bi = floor(bs), bf = bs - bi;
                    float m = sa.y * side;
                    float bt = Hash1(bi);
                    albedo = lerp(albedo, _ObTint.rgb * (0.80 + 0.40 * rock.r), smoothstep(0.40, 0.60, bt) * 0.85 * m);
                    albedo *= 1.0 - smoothstep(0.75, 0.95, bt) * 0.22 * m - smoothstep(0.25, 0.05, bt) * 0.14 * m;
                    albedo *= 1.0 - (1.0 - smoothstep(0.0, 0.10, min(bf, 1.0 - bf))) * 0.24 * m;
                    // A faixa de cima avança um dedo sobre a de baixo: a luz pega a quina.
                    nl = normalize(nl + float3(0, 1, 0) * (smoothstep(0.78, 1.0, bf) * 0.6 * m) - float3(0, 1, 0) * (smoothstep(0.16, 0.0, bf) * 0.5 * m));
                }
                if (sa.z + sb.z > 0.01)
                {
                    // Gelo e granito: blocos grandes em fiadas desencontradas.
                    float2 bp = float2(u / obSize.x, i.world.y / obSize.y);
                    // Granito: as juntas entortam com a pedra; no gelo ficam retas.
                    bp.y += (big - 0.5) * 0.30 * sb.z;
                    bp.x += 0.5 * step(0.5, frac(floor(bp.y) * 0.5)) + (rock.r - 0.5) * 0.10 * sb.z;
                    float2 bf2 = frac(bp), bid = floor(bp);
                    float bt = Hash1(bid.x + bid.y * 57.0);
                    float bedge = min(min(bf2.x, 1.0 - bf2.x) * obSize.x, min(bf2.y, 1.0 - bf2.y) * obSize.y);
                    float bseam = 1.0 - smoothstep(0.0, 0.08, bedge + (rock.r - 0.5) * 0.05);
                    // Gelo: liso, cada bloco com o seu azul, mais fundo no pé; junta fina e funda, e geada na quina de cima.
                    float ice = sa.z * side;
                    albedo *= 1.0 + (bt - 0.5) * 0.26 * ice;
                    albedo = lerp(albedo, _ObTint.rgb, (1.0 - bf2.y) * 0.34 * ice);
                    float groove = 1.0 - smoothstep(0.0, 0.035, bedge);
                    albedo = lerp(albedo, _ObTint.rgb * 0.7, groove * 0.7 * ice);
                    // Geada na quina de cima: fina, aos pedaços e fraca (antes era uma linha branca em todo bloco).
                    float frost = smoothstep(0.93, 0.99, bf2.y) * (1.0 - groove) * smoothstep(0.35, 0.75, rock.r + (big - 0.5) * 0.6);
                    albedo = lerp(albedo, float3(0.93, 0.97, 1.0), frost * 0.16 * ice);
                    nl = normalize(nl + float3(0, 1, 0) * (frost * 0.2 * ice) + alongDir * ((bf2.x - 0.5) * 0.18 * ice));
                    gloss = ice * (1.0 - groove);
                    // Granito: junta escura e fina, e o grão salpicado de perto.
                    float gr = sb.z * side;
                    float speck = tex2D(_RockTex, (faceX > 0.5 ? i.world.zy : i.world.xy) * _RockScale * 6.1).r;
                    albedo *= 1.0 + (speck - 0.5) * 0.42 * gr + (bt - 0.5) * 0.20 * gr;
                    albedo *= 1.0 - (1.0 - smoothstep(0.0, 0.16, bedge)) * 0.24 * gr;
                }
                if (sa.w > 0.01)
                {
                    // Caverna: pedra escura e molhada em camadas finas e claras de ver, com poucos fios de água que
                    // brilham e pontas de estalactite penduradas na beirada de cima.
                    float m = sa.w * side;
                    float cs = i.world.y * 1.9 + (big - 0.5) * 1.2 + sin(u * 0.21) * 0.5;
                    float cl = floor(cs), cfr = cs - cl;
                    float cseam2 = 1.0 - smoothstep(0.0, 0.10, min(cfr, 1.0 - cfr));
                    albedo *= 1.0 + ((Hash1(cl + 3.0) - 0.5) * 0.36 - cseam2 * 0.32 - 0.20) * m;
                    nl = normalize(nl + float3(0, 1, 0) * ((smoothstep(0.72, 1.0, cfr) - smoothstep(0.28, 0.0, cfr)) * 0.55 * m));
                    // Musgo de gruta, frio, no alto de algumas camadas.
                    albedo = lerp(albedo, albedo * float3(0.70, 1.04, 0.94), smoothstep(0.6, 0.95, cfr) * smoothstep(0.45, 0.7, big) * 0.7 * m);
                    float su = u * 2.2;
                    float sid = floor(su);
                    float sf = abs(frac(su + sin(i.world.y * 0.9 + sid * 3.0) * 0.10) - 0.5);
                    float streak = (1.0 - smoothstep(0.03, 0.09, sf)) * step(0.87, Hash1(sid + 11.0)) * smoothstep(0.25, 0.65, rock.r + (big - 0.5) * 0.4);
                    albedo = lerp(albedo, albedo * float3(1.30, 1.50, 1.75) + 0.035, streak * 0.6 * m);
                    gloss = max(gloss, m * (0.35 + 2.4 * streak));
                    float tu = u * 1.7;
                    float tid = floor(tu);
                    float tt = (frac(tu) - 0.5) * 2.0;
                    float tlen = (0.35 + 1.1 * Hash1(tid + 5.0)) * step(0.3, Hash1(tid + 9.0)) * (1.0 - tt * tt);
                    float tm = m * step(i.wall.x, 50.0);
                    float tooth = smoothstep(0.0, 0.06, tlen - i.wall.x) * tm;
                    albedo *= 1.0 - 0.20 * smoothstep(0.45, 0.0, i.wall.x - tlen) * (1.0 - tooth) * tm;
                    albedo *= 1.0 - 0.50 * tooth;
                    nl = normalize(nl + alongDir * (tt * 0.9 * tooth));
                }
                if (sb.x > 0.01)
                {
                    // Nuvens: gomos fofos de nuvem, claros no alto de cada um, com sombra rosada entre eles.
                    // Cada fileira anda um tanto diferente, cada gomo tem o seu tamanho e o seu lugar na célula, e a
                    // grade inteira entorta devagar: não dá para contar a repetição.
                    float2 pp = float2(u / obSize.x, i.world.y / obSize.y);
                    pp += float2(sin(i.world.y * 0.37 + u * 0.11), sin(u * 0.29 + i.world.y * 0.13)) * 0.22;
                    pp.x += Hash1(floor(pp.y) + 17.0) * 3.0;
                    float2 pid = floor(pp);
                    float pkey = pid.x * 7.3 + pid.y * 13.7;
                    float2 pf = frac(pp) - 0.5;
                    pf += (float2(Hash1(pkey), Hash1(pkey + 5.0)) - 0.5) * 0.30 + (big - 0.5) * 0.14;
                    pf /= 0.80 + 0.45 * Hash1(pkey + 9.0);
                    float puff = 1.0 - smoothstep(0.16, 0.56, length(pf));
                    float m = sb.x * saturate(1.0 - w.y * 1.6);
                    albedo = lerp(albedo, _ObTint.rgb, (1.0 - puff) * 0.55 * m);
                    albedo *= 1.0 + puff * (0.12 + pf.y * 0.30) * m;
                    // O gomo é redondo: a normal abre do meio para fora e volta a ser a da parede na divisa (sem quina).
                    nl = normalize(lerp(nl, n, m) + (alongDir * pf.x + float3(0, 1, 0) * pf.y) * (2.2 * puff * (1.0 - puff) * 2.0 * m));
                }
                if (sb.y > 0.01)
                {
                    // Pântano: barranco de lama escorrida, molhada no pé, com raízes grossas que descem do alto e
                    // musgo pendurado na beirada de cima.
                    float isSide = step(i.wall.x, 50.0);
                    float m = sb.y * side * isSide;
                    float slump = sin(i.world.y * 3.1 + sin(u * 0.8) * 1.6 + big * 4.0);
                    albedo *= 1.0 + slump * 0.10 * m;
                    albedo *= 1.0 - 0.30 * m * (1.0 - saturate(i.wall.y / 2.4));
                    float ru = u * 0.9;
                    float rid = floor(ru);
                    float rf = frac(ru + sin(i.world.y * 1.1 + rid * 5.0) * 0.22 + sin(i.world.y * 3.7 + rid) * 0.05) - 0.5;
                    float rw = 0.07 + 0.07 * Hash1(rid + 3.0);
                    float rlen = 3.0 + Hash1(rid) * 7.0;
                    float inside = 1.0 - smoothstep(rw * 0.7, rw, abs(rf));
                    float around = (1.0 - smoothstep(rw, rw * 1.7, abs(rf))) - inside;
                    float alive = step(0.18, Hash1(rid + 7.0)) * smoothstep(rlen, rlen - 0.6, i.wall.x) * m;
                    albedo *= 1.0 - around * 0.45 * alive;
                    albedo = lerp(albedo, _ObTint.rgb * (0.85 + 0.5 * rock.r), inside * alive * 0.95);
                    nl = normalize(nl + alongDir * (rf / rw * 0.9 * inside * alive));
                    float mu = u * 1.3;
                    float mid2 = floor(mu);
                    float mt = (frac(mu) - 0.5) * 2.0;
                    float mlen = (0.7 + 1.7 * Hash1(mid2 + 13.0)) * (0.6 + 0.4 * big) * sqrt(saturate(1.0 - mt * mt));
                    float drape = smoothstep(0.0, 0.08, mlen - i.wall.x) * m;
                    float3 mossy = i.lip.rgb * (0.95 * (0.85 + 0.15 * sin(u * 38.0)) * (1.0 - 0.35 * saturate(i.wall.x / max(mlen, 0.05))));
                    albedo = lerp(albedo, mossy, drape * 0.92);
                    albedo *= 1.0 - 0.18 * smoothstep(0.35, 0.0, i.wall.x - mlen) * (1.0 - drape) * m;
                    nl = normalize(lerp(nl, n, drape * 0.8));
                    gloss = max(gloss, m * 0.3 * (1.0 - saturate(i.wall.y / 1.6)) * (1.0 - drape));
                }

                // Só nas laterais do chão (a borda manda 99): pé mais escuro, musgo e a beirada lá do alto.
                float depth = i.wall.x;
                float isWall = step(depth, 50.0);
                albedo *= lerp(1.0, lerp(0.78, 1.0, saturate(i.wall.y / FootM)), isWall);
                float3 lipColor = i.lip.rgb * (0.80 + 0.30 * rock.r);
                // Borda: a cobertura do degrau de cima escorre pelo alto de cada camada.
                float hang = _Hang * (1.0 - isWall) * smoothstep(0.62, 0.92, f + (rock.r - 0.5) * 0.7 + (big - 0.5) * 0.5) * strength;
                albedo = lerp(albedo, lipColor, hang * 0.85);
                nl = normalize(lerp(nl, n, hang));
                float moss = _Moss * isWall * smoothstep(0.50, 0.72, big) * saturate(1.0 - depth * 0.22);
                albedo = lerp(albedo, lipColor * 0.72, moss * 0.6);
                // Floresta (cartão 98): o musgo senta no alto de cada camada, mais forte perto da grama.
                float ledge = sb.w * isWall * side * smoothstep(0.55, 0.95, f + (rock.r - 0.5) * 0.5) * smoothstep(0.30, 0.55, big + (rock.r - 0.5) * 0.3)
                            * saturate(1.0 - depth * 0.10);
                albedo = lerp(albedo, lipColor * 0.80, ledge * 0.62);
                nl = normalize(lerp(nl, n + float3(0, 0.5, 0), ledge * 0.7));
                float wave = tex2D(_RockTex, float2(along * 0.045, 0.37)).r - 0.5;
                float edge = _Lip * max(0.16, LipBase + LipWave * wave + 0.08 * sin(along * 2.9) + (rock.r - 0.5) * 0.25);
                float lip = (1.0 - smoothstep(edge - 0.03, edge + 0.03, depth)) * step(0.001, _Lip) * isWall;
                float under = smoothstep(edge + LipShade, edge, depth) * (1.0 - lip) * isWall;
                albedo *= 1.0 - 0.38 * under;
                albedo = lerp(albedo, lipColor, lip);
                nl = normalize(lerp(nl, n, lip));

                fixed shadow = SHADOW_ATTENUATION(i);
                float3 lit = albedo * BentoFxShade(nl, shadow, i.world);
                // Gelo e pedra molhada: o céu reflete na borda e o sol faz um brilho largo.
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float wet = gloss * (1.0 - lip);
                lit += _VrSkyTint.rgb * (pow(1.0 - saturate(dot(nl, view)), 3.0) * 0.30 * wet);
                lit += pow(saturate(dot(nl, normalize(BentoSunDir + view))), 22.0) * 0.22 * shadow * wet * (1.0 - _VrCave);
                // Bruma: a fileira de trás some um pouco na cor do horizonte e a montanha fica longe.
                lit = lerp(lit, _VrFxHorizon.rgb * lerp(float3(1, 1, 1), BentoNight, _VrDark), i.color.a * HazeAmount);
                // Vulcão: algumas rachaduras acesas de lava (entram no brilho pelo alfa, como os veios do chão).
                float glow = _Glow * smoothstep(0.42, 0.60, rock.a) * smoothstep(0.50, 0.66, big) * strength * (1.0 - lip) * (1.0 - sa.x * 0.7);
                glow = max(glow, lava * _Glow * (1.0 - lip));
                lit = lerp(lit, _GlowColor.rgb, glow * 0.9);
                return fixed4(lerp(lit, _VrFogColor.rgb, i.fog), 1.0 - glow * 0.6 * (1.0 - i.fog));
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2f { V2F_SHADOW_CASTER; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata_base v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
