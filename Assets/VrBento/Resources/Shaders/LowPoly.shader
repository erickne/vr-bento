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
                // O domo do céu (_NoFog = 1) não recebe luz: já tem a cor pintada.
                float3 shade = lerp(BentoShade(normalize(i.normal), shadow, i.world), float3(1, 1, 1), _NoFog);
                return fixed4(lerp(i.color * shade, _VrFogColor.rgb, i.fog), 1);
            }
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
