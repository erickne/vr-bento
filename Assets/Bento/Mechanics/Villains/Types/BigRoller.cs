using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "bigroller": tatu gigante (mais de 2 vezes o robô). Enrola tremendo, rola longe rebatendo nas paredes e faz o
    /// chão retumbar; enrolado nada o pega. Desenrola cansado: aí a bolha pega (o pisão só de um lugar alto).
    /// </summary>
    public sealed class BigRoller : Roller
    {
        protected override string Type => "boulder";
        protected override float DefaultScale => 2.3f;
        protected override BaddieSize Size => BaddieSize.Big;
        protected override float RollDistanceM => 16f;
        protected override BaddieLook BuildLook(Params args, Color? color) =>
            BaddieLook.Build(Model, "roller", color ?? new Color(0.7f, 0.55f, 0.4f));
    }
}
