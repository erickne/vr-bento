Shader "VrBento/Terrain"
{
    // Chão do nível: textura projetada pelo mundo (grama por cima, pedra dos lados),
    // tingida pela cor do tema que vem nos vértices.
    Properties
    {
        _TopTex ("Top", 2D) = "gray" {}
        _SideTex ("Side", 2D) = "gray" {}
        _TopScale ("Top tiles per metre", Float) = 0.35
        _SideScale ("Side tiles per metre", Float) = 0.22
        _Detail ("Texture strength", Range(0,1)) = 0.8
        // 1 = cores da textura; 0 = só o claro e escuro dela (neve, pedra e areia não pegam o verde da grama).
        _TexHue ("Texture hue kept", Range(0,1)) = 1
        // Desfoque da textura do topo, em níveis de mipmap: tira o chiado de perto.
        _Soft ("Top blur (mip bias)", Range(0,4)) = 0
        // Manchas grandes de tom (grama mais seca e mais funda) que quebram o tapete repetido.
        _Patches ("Large patches", Range(0,1)) = 0
        // 1 = neve: azulado leve onde o sol não bate.
        _Snow ("Snow", Range(0,1)) = 0
        // Tons das manchas (multiplicam a cor): o padrão é grama funda e grama seca; areia e lama trocam.
        _PatchDark ("Patch dark tint", Color) = (0.80, 0.96, 0.88, 1)
        _PatchLight ("Patch light tint", Color) = (1.16, 1.10, 0.74, 1)
        // Gelo: reflexo do sol e brilho de borda, de 0 a 1.
        _Gloss ("Ice gloss", Range(0,1)) = 0
        // Vulcão: veios finos que brilham sozinhos (não escurecem na sombra).
        _Veins ("Glowing veins", Range(0,1)) = 0
        _VeinColor ("Vein colour", Color) = (1, 0.45, 0.1, 1)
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

            sampler2D _TopTex;
            sampler2D _SideTex;
            float _TopScale, _SideScale, _Detail, _TexHue, _Soft, _Patches, _Snow, _Gloss, _Veins;
            fixed4 _PatchDark, _PatchLight, _VeinColor;
            static const fixed3 LumaWeights = fixed3(0.30, 0.59, 0.11);
            static const float VeinScale = 2.3;      // veios mais finos que as manchas
            static const float VeinWidth = 0.016;    // meia largura do veio, em unidades do ruído (fino: não parece rio de lava)
            static const float GlossPower = 40.0;    // reflexo do sol no gelo: largo e macio
            static const float GlossSun = 0.38;      // força do reflexo
            static const float GlossRim = 0.22;      // brilho do céu na borda
            static const fixed3 SnowShadow = fixed3(0.84, 0.90, 1.02); // neve onde o sol não bate
            static const float SnowMax = 0.86;                         // teto da neve: não estoura de branco
            // Cartão 96 (só com o terreno novo ligado): o claro do chão comprime em vez de estourar, mantendo o matiz
            // (neve azulada, areia dourada), e a neve na sombra fica mais azul.
            float _VrFxTerreno;
            static const float SoftKnee = 0.78;      // acima disto o claro comprime
            static const float SoftShoulder = 2.4;   // quanto comprime
            static const fixed3 SnowShadowFx = fixed3(0.74, 0.86, 1.06);

            // Ruído suave de senos aninhados (sem textura nem laço): manchas de ~15 m.
            inline float Blobs(float2 p)
            {
                float a = sin(p.x * 0.19 + sin(p.y * 0.11) * 2.0);
                float b = sin(p.y * 0.16 + sin(p.x * 0.09 + 1.3) * 2.0);
                float c = sin((p.x + p.y) * 0.07 + 2.1);
                return saturate((a * b * 0.6 + c * 0.4) * 0.5 + 0.5);
            }

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed3 color : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                fixed fog : TEXCOORD3;
                SHADOW_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color.rgb;
                o.fog = BentoFog(-UnityObjectToViewPos(v.vertex).z);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 w = abs(n);
                // Topo e fundo usam a textura de cima; as duas direções de lado usam a de pedra.
                // De perto, a textura; de longe, manchas largas da mesma textura quebram a repetição.
                fixed3 top = tex2Dbias(_TopTex, float4(i.world.xz * _TopScale, 0, _Soft)).rgb
                           * lerp(fixed3(1, 1, 1), tex2D(_TopTex, i.world.zx * _TopScale * 0.13).rgb * 2.0, 0.4);
                fixed3 sideX = tex2D(_SideTex, i.world.zy * _SideScale).rgb;
                fixed3 sideZ = tex2D(_SideTex, i.world.xy * _SideScale).rgb;
                fixed3 tex = (top * w.y + sideX * w.x + sideZ * w.z) / (w.x + w.y + w.z);
                tex = lerp(dot(tex, LumaWeights).xxx, tex, _TexHue);
                // As texturas têm média cinza (0.5): vezes 2 mantém a cor do tema.
                fixed3 albedo = i.color * lerp(fixed3(1, 1, 1), tex * 2.0, _Detail);
                // Manchas só no que olha para cima.
                float blob = Blobs(i.world.xz);
                albedo *= lerp(fixed3(1, 1, 1), lerp(_PatchDark.rgb, _PatchLight.rgb, blob), _Patches * saturate(n.y));
                fixed shadow = SHADOW_ATTENUATION(i);
                float sun = saturate(dot(n, BentoSunDir)) * shadow;
                #ifdef BENTO_FX
                albedo = lerp(albedo, min(albedo, SnowMax) * lerp(lerp(SnowShadow, SnowShadowFx, _VrFxTerreno), fixed3(1, 1, 1), sun), _Snow);
                float3 lit = albedo * BentoFxShade(n, shadow, i.world);
                float peak = max(lit.r, max(lit.g, lit.b));
                float over = max(peak - SoftKnee, 0.0);
                lit *= lerp(1.0, (peak - over + over / (1.0 + over * SoftShoulder)) / max(peak, 0.001), _VrFxTerreno);
                #else
                albedo = lerp(albedo, min(albedo, SnowMax) * lerp(SnowShadow, fixed3(1, 1, 1), sun), _Snow);
                float3 lit = albedo * BentoShade(n, shadow, i.world);
                #endif
                // Gelo: reflexo do sol e o céu na borda. Desligado (_Gloss = 0) não custa nada visível.
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float spec = pow(saturate(dot(n, normalize(BentoSunDir + view))), GlossPower) * GlossSun * shadow;
                float rim = pow(1.0 - saturate(dot(n, view)), 3.0) * GlossRim;
                lit += (spec + rim * _VrSkyTint.rgb) * _Gloss;
                // Vulcão: veios quentes nas linhas onde o ruído passa pelo meio.
                float vein = 1.0 - smoothstep(VeinWidth * 0.4, VeinWidth, abs(Blobs(i.world.xz * VeinScale + 7.0) - 0.5));
                lit = lerp(lit, _VeinColor.rgb, vein * _Veins * 0.85);
                #ifdef BENTO_FX
                return fixed4(lerp(lit, _VrFogColor.rgb, i.fog), 1.0 - vein * _Veins * 0.6 * (1.0 - i.fog));
                #endif
                return fixed4(lerp(lit, _VrFogColor.rgb, i.fog), 1);
            }
            ENDCG
        }
        // Sombra de verdade (cartão 79, desligada por padrão): a luz de ponto do Unity do GlowField.
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd_fullshadows
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "BentoLight.cginc"

            fixed4 _LightColor0;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed3 color : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                fixed fog : TEXCOORD3;
                UNITY_SHADOW_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color.rgb;
                o.fog = BentoFog(-UnityObjectToViewPos(v.vertex).z);
                UNITY_TRANSFER_SHADOW(o, float2(0, 0));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz - i.world);
                #if defined(POINT) || defined(POINT_COOKIE)
                float k = saturate(1.0 - length(mul(unity_WorldToLight, float4(i.world, 1)).xyz));
                #else
                float k = 0;
                #endif
                float att = k * k * (3.0 - 2.0 * k);
                float ndl = saturate(dot(n, l) * (1.0 - BentoPointWrap) + BentoPointWrap);
                float shadow = UNITY_SHADOW_ATTENUATION(i, i.world);
                float3 col = i.color * _LightColor0.rgb * (att * ndl * shadow * BentoPointAmount(0.5));
                return fixed4(col * (1.0 - i.fog), 1);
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
