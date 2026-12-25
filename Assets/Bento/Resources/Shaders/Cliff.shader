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
                float3 nl = normalize(n - bump * (_Relief * strength));

                // Camadas: cada uma com o seu tom e uma junta escura fina entre elas.
                float s = i.world.y * 0.62 + (big - 0.5) * 1.5 + sin(dot(i.world.xz, float2(0.13, 0.09))) * 0.35;
                float layer = floor(s);
                float f = s - layer;
                float tone = frac(sin(layer * 12.9898) * 43758.5453);
                float seam = 1.0 - smoothstep(0.0, 0.07, min(f, 1.0 - f) + (rock.r - 0.5) * 0.06);
                float k = _Strata * strength * saturate(1.0 - w.y * 1.6);

                float3 albedo = i.color.rgb * lerp(1.0, rock.r * 2.0, 0.8 * strength);
                albedo *= 1.0 + (tone - 0.5) * 0.36 * k;
                albedo *= 1.0 - seam * 0.30 * k;
                // A textura guarda a rachadura larga e macia; o corte fino é feito aqui (fica nítido de perto, sem serrilha).
                float crack = smoothstep(0.50, 0.62, rock.a);
                albedo *= 1.0 - crack * 0.42 * _Cracks * strength;
                albedo *= lerp(0.88, 1.10, big) * lerp(1.0, RockGain, strength);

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
                float wave = tex2D(_RockTex, float2(along * 0.045, 0.37)).r - 0.5;
                float edge = _Lip * max(0.16, LipBase + LipWave * wave + 0.08 * sin(along * 2.9) + (rock.r - 0.5) * 0.25);
                float lip = (1.0 - smoothstep(edge - 0.03, edge + 0.03, depth)) * step(0.001, _Lip) * isWall;
                float under = smoothstep(edge + LipShade, edge, depth) * (1.0 - lip) * isWall;
                albedo *= 1.0 - 0.38 * under;
                albedo = lerp(albedo, lipColor, lip);
                nl = normalize(lerp(nl, n, lip));

                fixed shadow = SHADOW_ATTENUATION(i);
                float3 lit = albedo * BentoFxShade(nl, shadow, i.world);
                // Bruma: a fileira de trás some um pouco na cor do horizonte e a montanha fica longe.
                lit = lerp(lit, _VrFxHorizon.rgb * lerp(float3(1, 1, 1), BentoNight, _VrDark), i.color.a * HazeAmount);
                // Vulcão: algumas rachaduras acesas de lava (entram no brilho pelo alfa, como os veios do chão).
                float glow = _Glow * smoothstep(0.42, 0.60, rock.a) * smoothstep(0.50, 0.66, big) * strength * (1.0 - lip);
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
