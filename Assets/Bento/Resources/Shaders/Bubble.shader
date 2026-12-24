// Bolha de sabão (cartão 82): casca transparente com borda clara, um pouco de arco-íris na borda, dois reflexos de
// janela e um balanço mole. Uma passada só, sem escrever profundidade, na fila transparente (o Unity ordena de trás
// para a frente com as outras coisas transparentes: faíscas, poeira). O bicho preso, opaco, já foi desenhado antes,
// contorno incluído: a bolha só passa por cima, clareando a borda. Pré-multiplicada: os reflexos somam luz.
Shader "Bento/Bubble"
{
    Properties
    {
        _Color ("Tint", Color) = (0.62, 0.86, 1, 1)
        _Face ("Alpha no meio", Range(0,1)) = 0.06
        _Edge ("Alpha na borda", Range(0,1)) = 0.72
        _Wobble ("Balanço (raio do objeto)", Float) = 0.03
        _WobbleHz ("Balanços por segundo", Float) = 1.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            fixed4 _Color;
            float _Face, _Edge, _Wobble, _WobbleHz;

            static const float TwoPi = 6.2831853;
            static const float Squash = 0.05;       // quanto a bolha estica e achata no balanço
            static const float FresnelPower = 2.2;  // borda: quanto mais alto, mais fina
            static const float Rainbow = 0.4;       // quanto do arco-íris entra na borda
            static const float NightKeep = 0.8;     // no escuro a borda perde só isto (continua visível)
            static const float3 Shine1 = float3(0.38, 0.78, 0.5);    // reflexo grande (do lado do sol do jogo)
            static const float3 Shine2 = float3(-0.55, 0.3, -0.35);  // reflexo pequeno do outro lado

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
                fixed fog : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Cada bolha balança no seu tempo: a fase vem do lugar dela no mundo (sem propriedade por objeto).
                float3 c = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                float t = _Time.y * _WobbleHz * TwoPi + dot(c, float3(1.7, 0.3, 2.3));
                float3 p = v.vertex.xyz;
                float s = sin(t * 0.8);
                p.y *= 1.0 + Squash * s;
                p.xz *= 1.0 - Squash * 0.5 * s;
                p += v.normal * (_Wobble * (0.6 * sin(t + p.y * 7.0) + 0.4 * sin(t * 1.37 + p.x * 9.0)));
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.fog = BentoFog(-UnityObjectToViewPos(float4(p, 1)).z);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = normalize(_WorldSpaceCameraPos - i.world);
                float ndv = saturate(dot(n, v));
                float fres = pow(1.0 - ndv, FresnelPower);
                // Arco-íris fininho que corre devagar pela borda, como sabão de verdade.
                float3 rainbow = 0.5 + 0.5 * cos(TwoPi * (fres * 0.9 + n.y * 0.25 + _Time.y * 0.05 + float3(0.0, 0.33, 0.67)));
                float3 col = lerp(_Color.rgb, rainbow, Rainbow * fres);
                float alpha = lerp(_Face, _Edge, fres);
                // Dois reflexos de janela: o que faz a gente ler "bolha" na hora.
                float3 r = reflect(-v, n);
                float shine = smoothstep(0.93, 0.975, dot(r, normalize(Shine1))) + 0.6 * smoothstep(0.965, 0.985, dot(r, normalize(Shine2)));
                col *= lerp(1.0, NightKeep, _VrDark);
                col = lerp(col, _VrFogColor.rgb, i.fog);
                float keep = 1.0 - i.fog * 0.6;
                alpha *= keep;
                shine *= keep;
                return fixed4(col * alpha + shine, saturate(alpha + shine * 0.5));
            }
            ENDCG
        }
    }
}
