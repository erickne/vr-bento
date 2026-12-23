Shader "VrBento/LowPoly"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        // O HUD usa 8 (Always) para nunca ficar escondido atrás das árvores.
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        // 1 = ignora a neblina (o domo do céu). 0 = neblina normal.
        _NoFog ("No Fog", Float) = 0
        // 0 = não escreve profundidade (o domo do céu).
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        ZTest [_ZTest]
        ZWrite [_ZWrite]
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
            float _NoFog;
            // Luz de hemisfério: tom do céu (normal para cima) e do chão (normal para baixo).
            fixed4 _VrSkyTint;
            fixed4 _VrGroundTint;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; fixed3 color : TEXCOORD0; fixed fog : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                // Luz fixa calculada no vértice: barata e sem luzes na cena.
                float3 n = UnityObjectToWorldNormal(v.normal);
                float light = 0.72 + 0.28 * saturate(dot(n, normalize(float3(0.4, 0.8, 0.3))));
                // Céu por cima e chão por baixo, misturados pela altura da normal.
                float3 hemi = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb, n.y * 0.5 + 0.5);
                // O domo do céu (_NoFog = 1) não recebe luz: já tem a cor pintada.
                float3 shade = lerp(light * lerp(float3(1, 1, 1), hemi, 0.35), float3(1, 1, 1), _NoFog);
                o.color = v.color.rgb * _Color.rgb * shade;
                float depth = -UnityObjectToViewPos(v.vertex).z;
                o.fog = saturate((depth - _VrFogRange.x) / max(_VrFogRange.y - _VrFogRange.x, 0.001)) * (1.0 - _NoFog);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(lerp(i.color, _VrFogColor.rgb, i.fog), 1);
            }
            ENDCG
        }
    }
}
