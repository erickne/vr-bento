// Partículas do jogo (cartão 97): fumaça, poeira, vapor, brasa, estrela, folha, neve. Textura macia feita por código
// (FxTextures), cor do vértice e, nos efeitos "acesos", a mesma luz do cenário: céu, noite, caverna e as 8 tochas
// (BentoLight). Pré-multiplicada. Some perto do chão (altura acima do chão que o emissor manda no Custom1.x, sem
// textura de profundidade) e perto da câmera (óculos com a cara dentro da fumaça). Não escreve alfa no quadro, a não
// ser no material de brilho (_Mask = 15): o brilho de tela do cartão 96 lê o alfa e só deve acender brasa e estrela.
Shader "Bento/Fx"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "white" {}
        _Lit ("Pega a luz do jogo", Range(0,1)) = 1
        _Additive ("Soma luz (0 = cobre, 1 = soma)", Range(0,1)) = 0
        _Boost ("Força da cor (brilho)", Float) = 1
        _GroundFade ("m acima do chão até aparecer inteira", Float) = 0.35
        _NearFade ("m da câmera até aparecer inteira", Float) = 0.8
        _FogKeep ("Quanto a neblina come", Range(0,1)) = 1
        [HideInInspector] _Mask ("ColorMask", Float) = 14
        [HideInInspector] _SrcA ("Alfa: fonte", Float) = 0
        [HideInInspector] _DstA ("Alfa: destino", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha, [_SrcA] [_DstA]
            ColorMask [_Mask]
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../../VrBento/Resources/Shaders/BentoLight.cginc"

            sampler2D _MainTex;
            float _Lit, _Additive, _Boost, _GroundFade, _NearFade, _FogKeep;

            static const float CaveDim = 0.3;       // na caverna, longe da tocha, a fumaça escurece isto
            static const float NoGround = -9000.0;  // emissor sem chão conhecido: não some por altura

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 uv : TEXCOORD0;   // xy = atlas, z = altura do chão + 10000 (Custom1.x; 0 = sem chão)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float4 extra : TEXCOORD2;   // x = chão, y = neblina, z = distância da câmera
                fixed3 light : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                o.uv = v.uv.xy;
                float depth = -UnityObjectToViewPos(v.vertex).z;
                o.extra = float4(v.uv.z == 0.0 ? NoGround : v.uv.z - 10000.0, BentoFog(depth), depth, 0);
                // Luz por vértice (barato): de cima, como uma nuvem; noite azulada; caverna mais escura; e as tochas.
                float3 n = normalize(float3(0, 1, 0) + normalize(_WorldSpaceCameraPos - o.world));
                float3 hemi = lerp(_VrGroundTint.rgb, _VrSkyTint.rgb, 0.8);
                float3 day = (BentoAmbient + BentoSun * 0.7) * lerp(float3(1, 1, 1), hemi, 0.35);
                day *= lerp(float3(1, 1, 1), BentoNight, _VrDark) * (1.0 - CaveDim * _VrCave);
                float glow;
                float3 points = BentoPoints(o.world, n, glow);
                o.light = lerp(float3(1, 1, 1), day + points * BentoPointAmount(0.5), _Lit);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                float a = tex.a * i.color.a;
                // Some perto do chão (nada de corte reto) e perto da câmera.
                a *= saturate((i.world.y - i.extra.x) / max(_GroundFade, 0.01));
                a *= saturate((i.extra.z - _NearFade * 0.4) / max(_NearFade, 0.01));
                float3 rgb = tex.rgb * i.color.rgb * i.light * _Boost;
                float fog = i.extra.y * _FogKeep;
                rgb = lerp(rgb, _VrFogColor.rgb, fog);
                a *= 1.0 - fog * 0.35;
                return fixed4(rgb * a, a * (1.0 - _Additive));
            }
            ENDCG
        }
    }
}
