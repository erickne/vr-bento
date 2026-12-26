// Enfeite da casinha sumindo junto com o telhado (cartão 102). É o Bento/Toy em versão curta e transparente:
// a mesma luz em faixas, sombra colorida, degradê do pé (alfa do vértice = altura, como nas malhas macias),
// escuro, tochas e névoa, mas a opacidade vem só de _Fade. O alfa do vértice NÃO é opacidade (é a altura da peça:
// com Sprites/Default o pé do enfeite sumia antes do topo). Só fica em uso durante o quarto de segundo do sumiço;
// inteiro, o enfeite volta para o Bento/Toy.
// Três passadas: profundidade (a peça não se enxerga por dentro dela mesma), contorno e cor.
Shader "Bento/ToyFade"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Fade ("Opacidade", Range(0,1)) = 1
        _Outline ("Outline", Float) = 0
        _OutlineWidth ("Outline Width", Float) = 2.4
        _Gloss ("Gloss", Range(0,1)) = 0.3
        _Emit ("Emit", Range(0,1)) = 0
        _Grad ("Gradient", Range(0,1)) = 0.12
        _Kind ("Kind", Float) = 0
        _Neutral ("Neutral light", Range(0,1)) = 0
        _NoFog ("No Fog", Float) = 0
    }
    SubShader
    {
        // Depois do telhado transparente (fila 3000): ele aparece por trás do enfeite que some.
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" }

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"
        float _VrFxObjetos;
        #include "Vida.cginc"
        fixed4 _Color;
        float _Fade;
        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 mark : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
        // A peça marcada pelo Vida (bandeira, placa) mexe igual ao Toy, senão pula de lugar na troca.
        inline void Move(inout appdata v)
        {
            #ifdef BENTO_FX
            VidaMove(v.vertex, v.normal, v.mark, v.color.a, _VrFxObjetos);
            #endif
        }
        ENDCG

        Pass
        {
            Tags { "LightMode"="Always" }
            Cull Off
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile __ BENTO_FX
            struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                Move(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target { return 0; }
            ENDCG
        }
        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode"="Always" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            Offset 2, 2
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile __ BENTO_FX
            float _Outline, _OutlineWidth;
            float _VrOutlinePx;   // global: contorno fixo em pixels (fotos de robô e item); 0 = pela altura da tela
            static const float ThinFrom = 12.0;   // m: daqui o contorno afina (igual ao Toy)
            static const float ThinTo = 40.0;
            static const float ThinWidth = 0.5;
            struct v2f { float4 pos : SV_POSITION; fixed3 color : TEXCOORD0; fixed fog : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                Move(v);
                float4 clip = UnityObjectToClipPos(v.vertex);
                float2 halfScreen = _ScreenParams.xy * 0.5;
                float2 nrm = mul((float3x3)UNITY_MATRIX_VP, UnityObjectToWorldNormal(v.normal)).xy;
                nrm *= rsqrt(max(dot(nrm, nrm), 1e-8));
                float px = (_VrOutlinePx > 0.0 ? _VrOutlinePx : _OutlineWidth * _ScreenParams.y / 1000.0) * lerp(1.0, ThinWidth, saturate((clip.w - ThinFrom) / (ThinTo - ThinFrom)));
                clip.xy += nrm / halfScreen * px * clip.w;
                o.pos = _Outline > 0.5 ? clip : float4(2, 2, 2, 1);
                o.color = BentoOutlineColor(v.color.rgb * _Color.rgb) * 0.75 * lerp(float3(1, 1, 1), BentoNight, _VrDark);
                o.fog = BentoFog(-UnityObjectToViewPos(v.vertex).z);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target { return fixed4(lerp(i.color, _VrFogColor.rgb, i.fog), _Fade); }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            // O alfa do quadro é do brilho de tela (GraficoPost): fica como estava.
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile __ BENTO_FX
            float _Gloss, _Emit, _Grad, _Kind, _Neutral, _NoFog;
            fixed4 _LightColor0;
            fixed4 _VrShadowTint;
            fixed4 _VrFillTint;

            static const float SunSoft = 0.16;    // os mesmos números do Toy
            static const float SunMid = 0.08;
            static const float RimPower = 3.0;
            static const float RimAmount = 0.18;
            static const float SceneryGrad = 1.3;

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : TEXCOORD0;   // a = altura no degradê (0 pé, 1 topo), nunca opacidade
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                fixed2 extra : TEXCOORD3;   // x = névoa, y = peça de cenário
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                Move(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = fixed4(v.color.rgb * _Color.rgb, v.color.a);
                o.extra = fixed2(BentoFog(-UnityObjectToViewPos(v.vertex).z) * (1.0 - _NoFog), 0);
                #ifdef BENTO_FX
                o.extra.y = step(0.5, v.mark.x) * step(0.5, _VrFxObjetos);
                #endif
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = normalize(_WorldSpaceCameraPos - i.world);
                n = dot(n, v) < 0 ? -n : n;
                float hasSun = step(0.0001, dot(_LightColor0.rgb, float3(1, 1, 1)));
                float3 l = hasSun > 0.5 ? normalize(_WorldSpaceLightPos0.xyz) : BentoSunDir;
                // Sem sombra recebida (fila transparente): por um quarto de segundo não se nota.
                float sun = smoothstep(SunMid - SunSoft, SunMid + SunSoft, dot(n, l));
                float3 hemi = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb, n.y * 0.5 + 0.5);
                float3 dark = _VrShadowTint.rgb * (0.6 + 0.4 * hemi);
                float3 lightCol = hasSun > 0.5 ? _LightColor0.rgb : float3(1, 1, 1);
                float lum = dot(lightCol, float3(0.3, 0.59, 0.11));
                lightCol = lerp(float3(lum, lum, lum), lightCol, 0.5);
                float3 light = lerp(dark, lightCol + hemi * 0.15, sun);
                float fill = saturate(dot(n, normalize(float3(-l.x, 0.3, -l.z))));
                light += _VrFillTint.rgb * fill * (1.0 - sun);
                light = lerp(light, dot(light, float3(0.3, 0.59, 0.11)).xxx, _Neutral);
                float3 albedo = i.color.rgb;
                float grad = lerp(1.0 - _Grad, 1.0 + _Grad * 0.2, i.color.a);
                grad = lerp(grad, lerp(1.0 - _Grad * (1.0 + SceneryGrad), 1.0 + _Grad * 0.3, i.color.a), i.extra.y);
                float3 col = albedo * light * grad;
                float ndv = saturate(dot(n, v));
                col += lerp(albedo, float3(1, 1, 1), 0.5) * (pow(1.0 - ndv, RimPower) * RimAmount * lerp(0.55, 1.0, sun));
                col *= lerp(float3(1, 1, 1), BentoNight, saturate(_VrDark));
                float glow;
                float3 points = BentoPoints(i.world, n, glow);
                col += albedo * grad * points * BentoPointAmount(sun);
                col = lerp(col, albedo * 1.2, _Emit);
                col = lerp(col, i.color.rgb, _NoFog);
                return fixed4(lerp(col, _VrFogColor.rgb, i.extra.x), _Fade);
            }
            ENDCG
        }
    }
}
