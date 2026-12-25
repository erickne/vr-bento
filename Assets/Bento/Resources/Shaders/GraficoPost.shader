// Acabamento de tela do gráfico novo (cartão 90): brilho em volta do que é claro (sol na água, fogo, cristal,
// moeda), curva de contraste, saturação, tom frio na sombra e quente na luz, e cantos escurecidos.
// Passadas: 0 recorte do que brilha (meia tela), 1 reduzir, 2 ampliar e somar, 3 final com brilho, 4 final sem brilho.
// Sem textura de profundidade: o Built-in pagaria a cena inteira de novo para tê-la.
Shader "Bento/GraficoPost"
{
    Properties { _MainTex ("Source", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _BloomTex, _HighTex;
    float4 _MainTex_TexelSize;
    float4 _FxBloom;      // x = limiar, y = joelho, z = força, w = ganho do que é emissivo (alfa)
    float4 _FxGrade;      // x = exposição, y = contraste, z = saturação, w = cantos
    fixed4 _FxShadowTint, _FxLightTint;
    static const float Knee = 0.8;       // claro a partir do qual a soma do brilho é comprimida
    static const float Shoulder = 1.6;

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

    inline fixed4 Box(sampler2D tex, float2 uv, float2 texel, float spread)
    {
        float4 d = texel.xyxy * float4(-spread, -spread, spread, spread);
        return (tex2D(tex, uv + d.xy) + tex2D(tex, uv + d.zy) + tex2D(tex, uv + d.xw) + tex2D(tex, uv + d.zw)) * 0.25;
    }

    fixed4 fragPrefilter(v2f i) : SV_Target
    {
        fixed4 c = Box(_MainTex, i.uv, _MainTex_TexelSize.xy, 1.0);
        float bright = max(c.r, max(c.g, c.b));
        // Só o que passa do limiar brilha (um chão claro inteiro não vira clarão); o emissivo brilha pelo alfa.
        float w = saturate((bright - _FxBloom.x + _FxBloom.y) / max(bright, 0.001)) * step(_FxBloom.x - _FxBloom.y, bright);
        w = max(w, saturate((1.0 - c.a) * _FxBloom.w));
        return fixed4(c.rgb * w, 1);
    }

    fixed4 fragDown(v2f i) : SV_Target { return Box(_MainTex, i.uv, _MainTex_TexelSize.xy, 1.0); }

    fixed4 fragUp(v2f i) : SV_Target
    {
        // Média, não soma: a força do brilho não depende de quantos degraus a tela permite.
        return fixed4(lerp(tex2D(_HighTex, i.uv).rgb, Box(_MainTex, i.uv, _MainTex_TexelSize.xy, 0.75).rgb, 0.6), 1);
    }

    inline float3 Grade(float3 c, float2 uv)
    {
        c *= _FxGrade.x;
        // Ombro: o que passa do claro comprime em vez de cortar; abaixo dele a cor fica como estava.
        float3 over = max(c - Knee, 0.0);
        c = saturate(c - over + over / (1.0 + over * Shoulder));
        c = lerp(c, c * c * (3.0 - 2.0 * c), _FxGrade.y);
        float lum = dot(c, float3(0.3, 0.59, 0.11));
        c = lerp(lum.xxx, c, _FxGrade.z);
        c *= lerp(_FxShadowTint.rgb, _FxLightTint.rgb, smoothstep(0.1, 0.8, lum)) * 2.0;
        float2 q = uv - 0.5;
        c *= 1.0 - _FxGrade.w * smoothstep(0.30, 0.85, dot(q, q) * 2.0);
        return saturate(c);
    }

    fixed4 fragFinalBloom(v2f i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_BloomTex, i.uv).rgb * _FxBloom.z;
        return fixed4(Grade(c, i.uv), 1);
    }

    fixed4 fragFinal(v2f i) : SV_Target { return fixed4(Grade(tex2D(_MainTex, i.uv).rgb, i.uv), 1); }
    ENDCG
    SubShader
    {
        ZTest Always ZWrite Off Cull Off
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragPrefilter
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDown
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragUp
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFinalBloom
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFinal
            ENDCG }
    }
}
