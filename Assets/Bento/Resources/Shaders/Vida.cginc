// Vida nas peças (cartão 98, terceira volta): movimento só de desenho, feito no vértice a partir da marca que o
// Vida.Mark põe na malha (quarto UV: y = tipo, z = tamanho, w = velocidade). O colisor não sabe de nada disto.
// Vale com _VrFxObjetos >= 1 (gráfico ligado e BENTO_OBJETOS diferente de 0). As quatro passadas do Toy chamam
// a mesma função, para a sombra e o contorno acompanharem a peça.
#ifndef BENTO_VIDA_INCLUDED
#define BENTO_VIDA_INCLUDED

static const float VidaSwayHz = 0.8;      // idas e voltas do vento por segundo (vezes 2 pi no seno)
static const float VidaClothHz = 5.0;     // batidas do pano
static const float VidaClothFlap = 0.9;   // quanto a beira solta sobe e desce, em partes da queda do pano
static const float VidaClothWaves = 7.0;  // radianos de onda do lado preso até a ponta solta
static const float VidaBreatheHz = 2.0;
static const float VidaSpinRad = 1.5708;  // radianos por segundo do giro (um quarto de volta)
static const float VidaBobHz = 2.2;
static const float VidaWobbleHz = 6.0;

// alpha = alfa do vértice (altura da peça de 0 a 1; no pano, distância do lado preso).
void VidaMove(inout float4 vertex, inout float3 normal, float4 mark, float alpha, float state)
{
    float kind = mark.y * step(0.5, state);
    if (kind < 0.5) return;
    float amount = mark.z;
    // Cada peça no seu tempo: a fase sai do lugar dela no mundo.
    float3 origin = float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w);
    float phase = origin.x * 0.9 + origin.z * 1.3 + origin.y * 0.7;
    float t = _Time.y * mark.w + phase;
    if (kind < 1.5)
    {
        // Vento: vai e volta devagar com rajadas, mais no alto.
        float push = sin(t * VidaSwayHz) * (0.6 + 0.4 * sin(t * 0.23 + phase * 0.37));
        float3 lean = float3(push, 0.0, sin(t * VidaSwayHz * 0.8 + 1.7) * 0.6) * (amount * alpha * alpha);
        vertex.xyz += mul((float3x3)unity_WorldToObject, lean);
    }
    else if (kind < 2.5)
    {
        // Pano: a onda corre do lado preso para a ponta solta, que também cai um pouco.
        float wave = sin(t * VidaClothHz - alpha * VidaClothWaves) + 0.4 * sin(t * VidaClothHz * 0.37 - alpha * 3.1);
        vertex.xyz += normal * (wave * amount * alpha);
        // De frente a onda acima quase não aparece (vai na direção de quem olha): a beira solta também sobe e desce.
        float flap = 0.5 + 0.5 * sin(t * 1.3) - VidaClothFlap * sin(t * VidaClothHz * 0.7 - alpha * 4.0);
        vertex.xyz += mul((float3x3)unity_WorldToObject, float3(0.0, -amount * 0.5 * alpha * flap, 0.0));
    }
    else if (kind < 3.5)
    {
        // Respira: mais gordo quando mais baixo, em volta da origem da peça.
        float breath = sin(t * VidaBreatheHz) * amount;
        vertex.xz *= 1.0 + breath;
        vertex.y *= 1.0 - breath * 0.6;
    }
    else if (kind < 4.5)
    {
        // Gira em volta do eixo y da peça e sobe e desce.
        float s, c;
        sincos(t * VidaSpinRad, s, c);
        vertex.xz = float2(vertex.x * c - vertex.z * s, vertex.x * s + vertex.z * c);
        normal.xz = float2(normal.x * c - normal.z * s, normal.x * s + normal.z * c);
        vertex.xyz += mul((float3x3)unity_WorldToObject, float3(0.0, sin(t * VidaBobHz) * amount, 0.0));
    }
    else
    {
        // Gelatina: treme rápido, mais no alto.
        float3 shake = float3(sin(t * VidaWobbleHz), 0.0, cos(t * VidaWobbleHz * 0.85) * 0.7) * (amount * alpha);
        vertex.xyz += mul((float3x3)unity_WorldToObject, shake);
    }
}
#endif
