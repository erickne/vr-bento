// Corpo da mão de fumaça (cartão 97): ossos de malha escura e macia. A borda (fresnel) fica translúcida e acende em
// brasa, como fumaça contra a luz; o miolo é escuro e quase opaco, para a silhueta ler como mão. Primeiro escreve só a
// profundidade (as peças da mão viram uma superfície só, sem dobrar a transparência onde se encostam), depois a cor.
// _Ember > 0 faz a peça inteira ser brasa (nós dos dedos); essas escrevem alfa para o brilho de tela do cartão 96.
Shader "Bento/SmokeLimb"
{
    Properties
    {
        _Body ("Cor do miolo", Color) = (0.11, 0.08, 0.09, 1)
        _Rim ("Cor da borda", Color) = (1, 0.42, 0.12, 1)
        _RimPower ("Fineza da borda", Float) = 2.6
        _RimBoost ("Força da borda", Float) = 1.6
        _EdgeAlpha ("Alfa na borda", Range(0,1)) = 0.35
        _Fade ("Some (0 = inteira, 1 = sumiu)", Range(0,1)) = 0
        _Ember ("Peça de brasa", Range(0,1)) = 0
        [HideInInspector] _Mask ("ColorMask", Float) = 14
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Fade;
            struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata_base v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                // Desfazendo: não tapa a fumaça de trás.
                clip(0.5 - _Fade);
                return 0;
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha, One One
            ColorMask [_Mask]
            ZWrite Off
            ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            fixed4 _Body, _Rim;
            float _RimPower, _RimBoost, _EdgeAlpha, _Fade, _Ember;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 toCam : TEXCOORD1;
                float2 extra : TEXCOORD2;   // x = neblina, y = de cima (0 a 1)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.toCam = _WorldSpaceCameraPos - world;
                o.extra = float2(BentoFog(-UnityObjectToViewPos(v.vertex).z), saturate(o.normal.y * 0.5 + 0.5));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = normalize(i.toCam);
                float edge = 1.0 - saturate(dot(n, v));
                float rim = pow(edge, _RimPower);
                // Miolo escuro com um pouco de luz de cima (não fica um recorte chapado) e a borda em brasa.
                float3 body = _Body.rgb * lerp(0.7, 1.5, i.extra.y);
                float3 rgb = lerp(body + _Rim.rgb * rim * _RimBoost, _Rim.rgb * (1.3 + rim), _Ember);
                float a = lerp(1.0, _EdgeAlpha, rim) * (1.0 - _Fade);
                rgb = lerp(rgb, _VrFogColor.rgb, i.extra.x * (1.0 - _Ember * 0.5));
                return fixed4(rgb, a);
            }
            ENDCG
        }
    }
}
