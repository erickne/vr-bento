Shader "VrBento/LowPoly"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        // O HUD usa 8 (Always) para nunca ficar escondido atrás das árvores.
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        ZTest [_ZTest]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            fixed4 _Color;
            // Neblina própria: as variantes de fog do Unity são removidas do build
            // quando a cena salva está vazia.
            fixed4 _VrFogColor;
            float4 _VrFogRange; // x = início, y = fim

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; fixed light : TEXCOORD0; fixed fog : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                // Luz fixa calculada no vértice: barata e sem luzes na cena.
                float3 n = UnityObjectToWorldNormal(v.normal);
                o.light = 0.6 + 0.4 * saturate(dot(n, normalize(float3(0.4, 0.8, 0.3))));
                float depth = -UnityObjectToViewPos(v.vertex).z;
                o.fog = saturate((depth - _VrFogRange.x) / max(_VrFogRange.y - _VrFogRange.x, 0.001));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(lerp(_Color.rgb * i.light, _VrFogColor.rgb, i.fog), 1);
            }
            ENDCG
        }
    }
}
