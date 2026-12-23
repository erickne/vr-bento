Shader "VrBento/LowPoly"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        // O HUD usa 8 (Always) para nunca ficar escondido atrás das árvores.
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        // 1 = ignora a neblina e a luz (o domo do céu). 0 = normal.
        _NoFog ("No Fog", Float) = 0
        // 0 = não escreve profundidade (o domo do céu).
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 1
        // Contorno de desenho: 1 = ligado, 0 = desligado. Também some sozinho no céu (_NoFog), no que fura a
        // profundidade (_ZTest Always, o HUD e a seta), em discos achatados (sombra) e em peças miúdas (faíscas).
        _Outline ("Outline", Float) = 1
        // Espessura do contorno em pixels numa tela de 1000 px de altura (fica igual de perto e de longe).
        _OutlineWidth ("Outline Width", Float) = 3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            ZTest [_ZTest]
            ZWrite [_ZWrite]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "BentoLight.cginc"

            fixed4 _Color;
            float _NoFog;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed3 color : TEXCOORD0;
                float3 normal : TEXCOORD1;
                fixed fog : TEXCOORD2;
                float3 world : TEXCOORD4;
                SHADOW_COORDS(3)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color.rgb * _Color.rgb;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.fog = BentoFog(-UnityObjectToViewPos(v.vertex).z) * (1.0 - _NoFog);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed shadow = SHADOW_ATTENUATION(i);
                float3 n = normalize(i.normal);
                // O domo do céu (_NoFog = 1) não recebe luz nem brilho de borda: já tem a cor pintada.
                float3 shade = lerp(BentoToonShade(n, shadow, i.world), float3(1, 1, 1), _NoFog);
                float3 rim = BentoRim(n, normalize(_WorldSpaceCameraPos - i.world)) * (1.0 - _NoFog);
                return fixed4(lerp(i.color * shade + rim, _VrFogColor.rgb, i.fog), 1);
            }
            ENDCG
        }
        // Contorno: casca virada do avesso, um pouco maior que o objeto na tela.
        Pass
        {
            Name "OUTLINE"
            Cull Front
            ZWrite On
            // Empurra a casca um tico para trás: em peças chatas (folhas) ela não briga com a face da frente.
            Offset 2, 2
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "BentoLight.cginc"

            fixed4 _Color;
            float _NoFog;
            float _ZTest;
            float _Outline;
            float _OutlineWidth;

            static const float PivotBlendPx = 8.0;   // px: perto do centro do objeto, a direção vem da normal
            static const float FlatRatio = 0.03;     // menor/maior escala abaixo disto = disco achatado, sem contorno
            static const float TinyFrom = 0.10;      // m de escala: abaixo disto a peça é faísca, sem contorno
            static const float TinyTo = 0.16;        // m de escala: acima disto o contorno vem inteiro
            static const float ThinFrom = 15.0;      // m: a partir daqui o contorno afina, para o fundo não virar rabisco
            static const float ThinTo = 50.0;        // m: daqui em diante fica com ThinWidth da espessura
            static const float ThinWidth = 0.45;     // fração da espessura lá longe

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed3 color : TEXCOORD0;
                fixed fog : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 scale = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21),
                                      length(unity_ObjectToWorld._m02_m12_m22));
                float big = max(scale.x, max(scale.y, scale.z));
                float small = min(scale.x, min(scale.y, scale.z));
                float on = step(0.5, _Outline) * step(_NoFog, 0.5) * step(_ZTest, 7.5)
                         * step(FlatRatio, small / max(big, 1e-5)) * smoothstep(TinyFrom, TinyTo, big);

                // A casca cresce na tela a partir do centro do objeto: a posição é contínua, então quinas duras
                // (cubo, modelos facetados) não abrem fresta. Perto do centro, a normal decide a direção.
                float4 clip = UnityObjectToClipPos(v.vertex);
                float4 pivot = UnityObjectToClipPos(float4(0, 0, 0, 1));
                float2 halfScreen = _ScreenParams.xy * 0.5;
                float2 fromPivot = pivot.w > 0.05 ? (clip.xy / clip.w - pivot.xy / pivot.w) * halfScreen : float2(0, 0);
                float2 normal = mul((float3x3)UNITY_MATRIX_VP, UnityObjectToWorldNormal(v.normal)).xy * halfScreen;
                normal *= rsqrt(max(dot(normal, normal), 1e-8));
                float2 dir = normalize(fromPivot + normal * PivotBlendPx + float2(1e-4, 0));
                float px = _OutlineWidth * _ScreenParams.y / 1000.0
                         * lerp(1.0, ThinWidth, saturate((clip.w - ThinFrom) / (ThinTo - ThinFrom)));
                clip.xy += dir / halfScreen * px * clip.w;
                // Desligado: todos os vértices no mesmo ponto fora da tela, nada é desenhado.
                o.pos = on > 0.001 ? clip : float4(2, 2, 2, 1);

                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 night = lerp(float3(1, 1, 1), lerp(BentoNight, BentoWarm, BentoGlow(world)), _VrDark);
                o.color = BentoOutlineColor(v.color.rgb * _Color.rgb) * night;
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
