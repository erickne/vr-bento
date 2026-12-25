Shader "VrBento/Sky"
{
    // Céu procedural pintado no domo (que segue a câmera sem girar): degradê, sol ou lua com halo,
    // nuvens de desenho que andam devagar e estrelas. Uma passada, sem textura, laços curtos.
    Properties
    {
        _Horizon ("Horizon", Color) = (0.6, 0.8, 0.9, 1)
        _Zenith ("Zenith", Color) = (0.3, 0.55, 0.9, 1)
        _SunColor ("Sun Color", Color) = (1, 0.95, 0.8, 1)
        _SunDir ("Sun Direction", Vector) = (0.4, 0.8, 0.3, 0)
        // Raio do disco medido como 1 - cosseno do ângulo (0.0015 = uns 3 graus).
        _SunSize ("Sun Size", Float) = 0.0015
        _SunAmount ("Sun Amount", Range(0, 1)) = 1
        _Halo ("Halo", Range(0, 1)) = 0.35
        _Moon ("Moon", Range(0, 1)) = 0
        _Clouds ("Cloud Cover", Range(0, 1)) = 0.4
        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _CloudShade ("Cloud Shade", Color) = (0.82, 0.86, 0.95, 1)
        _CloudSpeed ("Cloud Speed", Float) = 0.01
        _Stars ("Stars", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile __ BENTO_FX
            #include "UnityCG.cginc"

            fixed4 _Horizon, _Zenith, _SunColor, _CloudColor, _CloudShade;
            float4 _SunDir;
            float _SunSize, _SunAmount, _Halo, _Moon, _Clouds, _CloudSpeed, _Stars;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                // O domo não gira: a posição do vértice já é a direção no mundo.
                o.dir = v.vertex.xyz;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Disco de raio size (em 1 - cosseno) em volta de center, com borda macia.
            float Disc(float3 d, float3 center, float size)
            {
                float r = 1.0 - dot(d, center);
                return 1.0 - smoothstep(size * 0.8, size * 1.2, r);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 col = lerp(_Horizon.rgb, _Zenith.rgb, pow(up, 0.6));

                // Estrelas: uma por célula sorteada, piscando devagar; somem perto do horizonte.
                float2 sp = d.xz / (d.y + 1.0) * 70.0;
                float2 cell = floor(sp);
                float h = Hash(cell);
                float2 at = frac(sp) - 0.5 - (float2(Hash(cell + 3.1), Hash(cell + 7.7)) - 0.5) * 0.6;
                float star = step(0.86, h) * (1.0 - smoothstep(0.05, 0.16, length(at)));
                float twinkle = 0.65 + 0.35 * sin(_Time.y * 1.7 + h * 60.0);
                col += star * twinkle * _Stars * smoothstep(0.08, 0.35, d.y) * float3(1.0, 0.97, 0.85);

                // Sol (ou lua): halo largo e fraco, depois o disco chapado.
                float3 sun = normalize(_SunDir.xyz);
                float r = 1.0 - dot(d, sun);
                float halo = (exp(-r * 70.0) * 0.6 + exp(-r * 9.0) * 0.4) * _Halo;
                #ifdef BENTO_FX
                // Bruma clara rente ao horizonte e um clarão largo do lado do sol: o céu deixa de ser um degradê só.
                col = lerp(col, _Horizon.rgb * 1.04 + 0.03, pow(1.0 - up, 7.0) * 0.55);
                halo += exp(-r * 2.2) * 0.22 * _Halo * (1.0 - _Moon * 0.5);
                #endif
                col = lerp(col, _SunColor.rgb, saturate(halo) * _SunAmount);
                float disc = Disc(d, sun, _SunSize);
                // Lua: corta um pedaço do disco com outro disco deslocado (lua crescente).
                float3 cut = normalize(sun + float3(0.045, 0.03, -0.02));
                disc *= 1.0 - Disc(d, cut, _SunSize) * _Moon;
                col = lerp(col, _SunColor.rgb, disc * _SunAmount);

                // Nuvens: ruído de 2 oitavas projetado num teto plano; o miolo é mais claro que a borda.
                // Teto mais alto (+0.45) estica menos as nuvens perto do horizonte: ficam bolotas, não fiapos.
                float2 p = d.xz / (d.y + 0.45) * 3.2 + _Time.y * _CloudSpeed * float2(1.0, 0.35);
                float n = Noise(p) * 0.7 + Noise(p * 2.3 + 5.3) * 0.3;
                float edge = 1.0 - _Clouds;
                float cover = smoothstep(edge, edge + 0.03, n) * smoothstep(0.04, 0.25, d.y) * step(0.001, _Clouds);
                float lit = smoothstep(edge + 0.04, edge + 0.1, n);
                #ifdef BENTO_FX
                // Nuvem fofa: mais uma oitava, borda macia, lado do sol claro e barriga sombreada.
                float n3 = n * 0.82 + Noise(p * 5.1 + 9.7) * 0.18;
                float coverFx = smoothstep(edge - 0.02, edge + 0.13, n3) * smoothstep(0.03, 0.22, d.y) * step(0.001, _Clouds);
                float2 toSun = normalize(sun.xz + 1e-4) * 0.22;
                float nSun = Noise(p + toSun) * 0.7 + Noise((p + toSun) * 2.3 + 5.3) * 0.3;
                float litFx = saturate(0.55 + (n - nSun) * 3.2 + smoothstep(edge, edge + 0.3, n3) * 0.25);
                float3 cloudFx = lerp(_CloudShade.rgb, _CloudColor.rgb, litFx);
                cloudFx = lerp(cloudFx, _SunColor.rgb, exp(-r * 6.0) * 0.35 * _SunAmount * (1.0 - _Moon));
                col = lerp(col, cloudFx, coverFx * 0.94);
                return fixed4(saturate(col), 1.0 - disc * _SunAmount * 0.8 * (1.0 - _Moon * 0.6) * (1.0 - coverFx));
                #endif
                col = lerp(col, lerp(_CloudShade.rgb, _CloudColor.rgb, lit), cover);

                return fixed4(saturate(col), 1);
            }
            ENDCG
        }
    }
}
