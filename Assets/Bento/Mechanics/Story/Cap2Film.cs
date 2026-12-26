using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Capítulo 2 (lago-2, as palafitas): o Bipe, desconfiado, conta que viu um capuz roxo atrás de uma árvore; a câmera
    /// mostra a árvore e o vulto que espia e some numa fumacinha roxa; o herói promete ficar de olho.
    /// </summary>
    public sealed class Cap2Film : ChapterFilm
    {
        private static readonly float[] MinS = { 5.5f, 3.8f, 3.2f };
        private const float TreeM = 7.5f;           // a árvore do vulto fica a isto do herói
        private const float PeekAtS = 0.7f, DuckAtS = 2.6f;
        private const float PeekM = 0.75f;          // o quanto o vulto sai de trás do tronco
        private static readonly Color Purple = new Color(0.55f, 0.3f, 0.75f);

        private Vector3 _tree, _treeDir, _hoodHide, _hoodPeek;
        private Transform _hood;

        /// <inheritdoc/>
        public override int Shots => MinS.Length;
        /// <inheritdoc/>
        public override float MinSeconds(int shot) => MinS[shot];
        /// <inheritdoc/>
        public override float After(int shot) => shot == 2 ? 0.9f : 0f;

        /// <inheritdoc/>
        public override void Setup()
        {
            StagePair();
            // A árvore fica de lado para o par e com chão livre até ela; o vulto, atrás do tronco (do lado oposto ao par).
            _treeDir = OpenDir(HeroAt, (Ahead + Right * 0.8f).normalized, TreeM + 1f);
            _tree = Film.Ground(HeroAt + _treeDir * TreeM);
            Tree("tree_oak_dark", _tree, 5.5f, 30f);
            var across = Vector3.Cross(Vector3.up, _treeDir);
            _hoodHide = Film.Ground(_tree + _treeDir * 0.9f);
            _hoodPeek = Film.Ground(_tree + _treeDir * 0.55f + across * PeekM);
            _hood = Film.Prop("hooded", _hoodHide, Quaternion.LookRotation(-_treeDir).eulerAngles.y);
            Film.Cast(Narration.Capuz, _hood, 1.4f, 0.5f);
        }

        /// <inheritdoc/>
        public override void Enter(int shot)
        {
            if (shot == 0) PlacePair(Ahead);
            if (shot == 1) PlacePair(_treeDir);
            if (shot == 2) { Film.PlaceHero(HeroAt, HeroAt + CamDir); Film.StageBipe(BipeAt, HeroHead); }
        }

        /// <inheritdoc/>
        public override void Tick(int shot, float u, float dt)
        {
            var len = Film.ShotLength(shot);
            switch (shot)
            {
                case 0:
                    // O Bipe olha para um lado e para o outro; no meio da fala vira para a árvore e a câmera fecha nele.
                    var said = Said(0, u);
                    LookAt(said < 0.4f ? HeroAt + Ahead * 4f + Right * Mathf.Sin(u * 2.4f) * 3f : _tree + Vector3.up * 1.2f);
                    if (said < 0.45f) TwoShot(u / len);
                    else CloseBipe((said - 0.45f) / 0.55f, 0.4f);
                    if (said > 0.45f && Film.Once("worry")) Film.Sfx(Cue.Creak, 0.35f);
                    break;
                case 1:
                    // A árvore por cima do ombro dos dois: o vulto espia e some.
                    LookAt(_tree + Vector3.up * 1.2f);
                    Over(_tree + Vector3.up * 1.4f, u / len, 2.4f, 1.1f, -0.6f);
                    if (_hood != null)
                    {
                        var k = u < PeekAtS ? 0f : u < DuckAtS ? FilmKit.Ease((u - PeekAtS) / 0.5f) : 1f - FilmKit.Ease((u - DuckAtS) / 0.3f);
                        _hood.position = Vector3.Lerp(_hoodHide, _hoodPeek, k);
                        _hood.rotation = Quaternion.LookRotation(FilmKit.Flat(HeroAt - _hood.position, -_treeDir));
                    }
                    if (u >= PeekAtS + 0.3f && Film.Once("peek")) { Film.Sfx(Cue.VillainNotice, 0.45f); Film.Emote(_hood, 1.5f, 0.5f, "eye", 1.6f); }
                    if (u >= DuckAtS + 0.3f && Film.Once("duck"))
                    {
                        Fx.Puff(Film.Root, _hoodPeek + Vector3.up * 0.8f, Purple, 10, 0.8f, 1.4f);
                        Film.Sfx(Cue.ScenePuff, 0.5f);
                        if (_hood != null) _hood.gameObject.SetActive(false);
                    }
                    break;
                default:
                    // O herói, decidido, para a câmera; o Bipe, ao lado, olha para ele.
                    if (Film.Bipe != null) Film.Bipe.Stage(BipeAt, HeroHead);
                    Converse(u, len);
                    break;
            }
        }
    }
}
