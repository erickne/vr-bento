// Névoa dos abismos (cartão 95): camadas de bruma que andam devagar dentro dos buracos, cada uma numa velocidade
// (parece fundo de verdade, com paralaxe), e pontinhos de poeira que sobem e somem. Transparente, sem escrever
// profundidade e sem textura: o ruído é feito de senos do mundo. A cor vem da neblina do tema (BentoLight).
// Vértice: cor.rgb = tom, cor.a = força; uv.x = camada (0, 1, 2...) ou -1 num pontinho; uv.y = fase do pontinho.
Shader "Bento/Mist"
{
    Properties
    {
        _Drift ("Drift speed (m/s)", Float) = 0.35
        _Rise ("Mote rise (m)", Float) = 3.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            float _Drift, _Rise;
            static const float MoteSeconds = 7.0;   // s para um pontinho subir e sumir

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 layer : TEXCOORD1;
                fixed4 color : COLOR;
                fixed fog : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                float mote = step(v.uv.x, -0.5);
                // Pontinho: sobe em laço e some no fim (a fase espalha os pontinhos no tempo).
                float life = frac(_Time.y / MoteSeconds + v.uv.y);
                world.y += mote * life * _Rise;
                o.color = v.color;
                o.color.a *= lerp(1.0, sin(life * 3.14159), mote);
                o.pos = mul(UNITY_MATRIX_VP, world);
                o.world = world.xyz;
                o.layer = v.uv;
                o.fog = BentoFog(-mul(UNITY_MATRIX_V, world).z);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float layer = i.layer.x;
                float alpha = i.color.a;
                if (layer > -0.5)
                {
                    // Cada camada anda numa direção e velocidade: as de baixo mais devagar (parecem mais longe).
                    float speed = _Drift / (1.0 + layer);
                    float2 p = i.world.xz * (0.32 + layer * 0.07) + float2(_Time.y * speed, _Time.y * speed * 0.6) + layer * 13.0;
                    float n = sin(p.x + sin(p.y * 1.3) * 1.6) * 0.5 + sin(p.y * 0.8 - p.x * 0.4 + 2.0) * 0.35 + sin((p.x + p.y) * 2.2) * 0.15;
                    alpha *= saturate(0.55 + n * 0.6);
                }
                float3 color = lerp(i.color.rgb, _VrFogColor.rgb, i.fog * 0.6);
                return fixed4(color, alpha);
            }
            ENDCG
        }
    }
}
