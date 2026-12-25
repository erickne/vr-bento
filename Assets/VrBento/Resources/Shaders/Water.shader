Shader "VrBento/Water"
{
    // Água opaca (sem ordenação de transparência): ondinhas feitas de senos no mundo, brilho do sol,
    // céu refletido de lado e espuma clara junto das margens. Sem textura e sem textura de profundidade.
    // Vértice: uv = posição dentro da célula (0..1); cor = margens com terra (r oeste, g leste, b sul, a norte).
    Properties
    {
        _Shallow ("Shallow colour", Color) = (0.3, 0.65, 0.9, 1)
        _Deep ("Deep colour", Color) = (0.12, 0.35, 0.6, 1)
        _WaveSpeed ("Wave speed", Float) = 1.0
        _WaveHeight ("Wave height (m)", Float) = 0.03
        _Glint ("Sun glint", Range(0,1)) = 0.35
        _Foam ("Foam strength", Range(0,1)) = 0.7
        _FoamWidth ("Foam width (cell fraction)", Range(0.01,0.5)) = 0.16
        _FoamColor ("Foam colour", Color) = (0.92, 0.96, 1.0, 1)
        // Lava: 1 = a cor brilha sozinha (não escurece na sombra nem some tanto na neblina).
        _Glow ("Self glow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile __ BENTO_FX
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "BentoLight.cginc"

            fixed4 _Shallow, _Deep, _FoamColor;
            float _WaveSpeed, _WaveHeight, _Glint, _Foam, _FoamWidth, _Glow;
            static const float GlowBoost = 1.25;   // lava acesa: um pouco acima da cor pura nas cristas
            static const float GlowFogKeep = 0.5;  // a neblina cobre só metade do brilho
            static const float FxFloorY = -0.5;    // chão sob a água (TerrainMesher.WaterFloorY)
            static const float FxShoreRise = 0.34; // m de altura borrada do chão que já é praia

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 cell : TEXCOORD0;
                fixed4 shore : TEXCOORD1;
                float3 world : TEXCOORD2;
                fixed fog : TEXCOORD3;
                SHADOW_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Três ondas cruzadas: devolve a altura (x) e a inclinação em x e z (yz). Só senos, sem laço.
            inline float3 Waves(float2 p, float t)
            {
                float a = p.x * 0.90 + p.y * 0.35 + t * 1.30;
                float b = p.x * -0.40 + p.y * 1.10 + t * 1.05;
                float c = p.x * 1.70 - p.y * 1.30 + t * 2.10;
                float h = sin(a) * 0.5 + sin(b) * 0.35 + sin(c) * 0.15;
                float dx = cos(a) * 0.5 * 0.90 + cos(b) * 0.35 * -0.40 + cos(c) * 0.15 * 1.70;
                float dz = cos(a) * 0.5 * 0.35 + cos(b) * 0.35 * 1.10 + cos(c) * 0.15 * -1.30;
                return float3(h, dx, dz);
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                // Mesmo cálculo para vértices vizinhos: as células sobem e descem juntas, sem fresta.
                world.y += Waves(world.xz, _Time.y * _WaveSpeed).x * _WaveHeight;
                o.pos = mul(UNITY_MATRIX_VP, world);
                o.world = world.xyz;
                o.cell = v.uv;
                o.shore = v.color;
                o.fog = BentoFog(-mul(UNITY_MATRIX_V, world).z);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float3 w = Waves(i.world.xz, t);
                // Ondinhas finas por cima das largas, só na normal (não mexem a malha).
                float3 fine = Waves(i.world.zx * 2.7 + 11.0, t * 1.6);
                float3 n = normalize(float3(-(w.y * 0.12 + fine.z * 0.06), 1.0, -(w.z * 0.12 + fine.y * 0.06)));

                // Cor: crista clara, vale escuro.
                float crest = saturate(w.x * 0.5 + 0.5);
                fixed3 albedo = lerp(_Deep.rgb, _Shallow.rgb, 0.35 + 0.65 * crest);

                // Céu refletido quando se olha de lado.
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float fresnel = pow(1.0 - saturate(dot(n, view)), 4.0);
                albedo = lerp(albedo, _VrSkyTint.rgb, fresnel * 0.25);

                // Espuma: distância até a margem com terra mais próxima, recortada por uma borda que ondula.
                float2 c = i.cell;
                float edge = 1.0;
                edge = lerp(edge, min(edge, c.x), step(0.5, i.shore.r));
                edge = lerp(edge, min(edge, 1.0 - c.x), step(0.5, i.shore.g));
                edge = lerp(edge, min(edge, c.y), step(0.5, i.shore.b));
                edge = lerp(edge, min(edge, 1.0 - c.y), step(0.5, i.shore.a));
                float wobble = (fine.x * 0.5 + 0.5) * 0.4 + 0.8;
                float foam = (1.0 - smoothstep(_FoamWidth * 0.5 * wobble, _FoamWidth * wobble, edge)) * _Foam;
                albedo = lerp(albedo, _FoamColor.rgb, foam);

                fixed shadow = SHADOW_ATTENUATION(i);
                #ifdef BENTO_FX
                // Margem pelo mapa de cima (altura borrada do chão em volta), e não pela borda da célula:
                // raso claro junto da terra, fundo escuro longe, espuma em linha que ondula e anéis que chegam à praia.
                float land = BentoFxHeight(i.world.xz + n.xz * 0.5);
                float shoreK = saturate((land - FxFloorY) / FxShoreRise) * step(0.001, _VrFxAo.x);
                float crestFx = saturate(w.x * 0.5 + 0.5);
                fixed3 deepC = _Deep.rgb * 0.82;
                fixed3 shallowC = lerp(_Shallow.rgb, _Shallow.rgb * 1.12 + fixed3(0.04, 0.10, 0.07), 1.0 - _Glow);
                albedo = lerp(deepC, shallowC, saturate(0.25 + 0.2 * crestFx + 0.75 * smoothstep(0.0, 0.8, shoreK)));
                float wobbleFx = fine.x * 0.07 + w.x * 0.04;
                float foamFx = smoothstep(0.60, 0.72, shoreK + wobbleFx);
                float ring = smoothstep(0.75, 0.95, sin((shoreK + wobbleFx) * 26.0 + t * 1.4)) * smoothstep(0.18, 0.4, shoreK) * (1.0 - foamFx) * 0.45;
                foam = saturate(foamFx + ring) * _Foam;
                albedo = lerp(albedo, _FoamColor.rgb, foam);
                float3 shadeFx = BentoFxShade(n, shadow, i.world);
                float3 lit = lerp(albedo * shadeFx, albedo * GlowBoost, _Glow);
                // Céu refletido: quase nada olhando de cima, quase tudo de lado; ao longe a água some no horizonte.
                float3 refl = reflect(-view, n);
                float3 skyFx = lerp(_VrFxHorizon.rgb, _VrFxZenith.rgb, pow(saturate(refl.y), 0.6));
                float fresFx = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, view)), 5.0);
                float lightFx = saturate(dot(shadeFx, float3(0.3, 0.59, 0.11)));
                lit = lerp(lit, skyFx * lerp(0.75, 1.0, shadow) * lerp(1.0, lightFx, _VrDark), fresFx * 0.8 * (1.0 - _Glow) * (1.0 - foam));
                float3 hFx = normalize(normalize(_VrFxSunDir.xyz) + view);
                float glintFx = pow(saturate(dot(n, hFx)), 220.0) * _Glint * 2.2 * shadow * (1.0 - _VrDark) * (1.0 - foam);
                lit += glintFx;
                return fixed4(lerp(lit, _VrFogColor.rgb, i.fog * (1.0 - _Glow * GlowFogKeep)), 1.0 - saturate(_Glow * 0.5 * crestFx + glintFx * 0.5) * (1.0 - i.fog));
                #else
                float3 lit = lerp(albedo * BentoShade(n, shadow, i.world), albedo * GlowBoost, _Glow);

                // Brilho do sol: some na sombra, no escuro e na espuma.
                float3 h = normalize(BentoSunDir + view);
                float glint = pow(saturate(dot(n, h)), 160.0) * _Glint * shadow * (1.0 - _VrDark) * (1.0 - foam);
                lit += glint;

                return fixed4(lerp(lit, _VrFogColor.rgb, i.fog * (1.0 - _Glow * GlowFogKeep)), 1);
                #endif
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
