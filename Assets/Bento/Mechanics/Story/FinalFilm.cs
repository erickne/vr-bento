using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// O final (depois do vulcao-4): a nave inteira brilhando, os amigos em volta (o cervo, o Zuca, o Ferrugem, o
    /// coelhinho do capuz e os Três-Olhos no disco). Cada amigo se despede de perto; o Bipe conta "três, dois, um"
    /// da porta, a nave acende e decola com todo mundo comemorando, e some no céu entre fogos coloridos.
    /// </summary>
    public sealed class FinalFilm : ChapterFilm
    {
        private static readonly float[] MinS = { 5.5f, 6f, 4f, 5f, 4.6f };
        private const float LiftS = 4.6f;            // tomada 4: a nave sobe até aqui
        private const float LiftM = 40f;
        private const float FireworkEveryS = 0.45f;
        private static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        private static readonly Color SmokeGrey = new Color(0.75f, 0.74f, 0.78f);
        private static readonly Color[] Party =
        {
            new Color(1f, 0.35f, 0.45f), new Color(0.35f, 0.8f, 1f), new Color(1f, 0.85f, 0.25f), new Color(0.55f, 1f, 0.45f), new Color(0.8f, 0.5f, 1f),
        };

        private Transform _ship;
        private Vector3 _shipRest, _door, _out;
        private Quaternion _shipRot;
        private readonly List<Transform> _friends = new List<Transform>();
        private Transform _zuca, _ferrugem, _bunny, _deer, _saucer;
        private Transform _focus;
        private GameObject _fire;
        private float _fxT, _smokeT;
        private Light _fwLamp;

        /// <inheritdoc/>
        public override int Shots => MinS.Length;
        /// <inheritdoc/>
        public override float MinSeconds(int shot) => MinS[shot];
        /// <inheritdoc/>
        public override float After(int shot) => shot == 2 ? 1f : shot == 3 ? 1.6f : 0f;

        /// <inheritdoc/>
        public override void Setup()
        {
            Film.ClearBackdrop = true;
            _ship = Film.Rocket.Ship;
            _shipRest = _ship.position;
            _shipRot = _ship.rotation;
            var ground = Film.Ground(_shipRest);
            _out = Film.SkyDir(ground, Vector3.zero, 6f);
            StagePair(ground + _out * 3.4f, _out);
            _door = Film.ShipCenter + FilmKit.Flat(Pair - Film.ShipCenter, _out) * 1.2f;
            var across = Vector3.Cross(Vector3.up, CamDir);
            // Os amigos em leque dos dois lados do par, um pouco para a frente, todos virados para ele.
            _deer = Friend("deer", -across * 3.6f - CamDir * 0.6f, 0.9f);
            _zuca = Friend("zuca", -across * 2.2f + CamDir * 0.9f, 1f);
            _ferrugem = Friend("ferrugem", across * 2.3f + CamDir * 0.9f, 1f);
            _bunny = Friend("bunny", -across * 0.8f + CamDir * 1.6f, 1f);   // ao lado do Ferrugem, não na frente dele (o close do Ferrugem não pode cortar o coelho)
            Friend("alien", -across * 4.4f + CamDir * 0.5f, 1f);
            _saucer = Film.Prop("saucer", Pair + across * 4.6f - CamDir * 1.2f + Vector3.up * 3.6f, 0f, 1.3f);
            Film.Cast(Narration.Zuca, _zuca, 1.5f, 0.5f);
            Film.Cast(Narration.Ferrugem, _ferrugem, 1.7f, -0.5f);
            Film.Cast(Narration.Capuz, _bunny, 1.1f, -0.5f);
            Film.Lamp("ShipShine", Film.ShipCenter + CamDir * 3f + Vector3.up * 2f, Gold, 10f, 1.6f);
        }

        private Transform Friend(string kind, Vector3 offset, float scale)
        {
            var at = Film.Ground(Pair + offset);
            var t = Film.Prop(kind, at, Quaternion.LookRotation(FilmKit.Flat(Pair - at, -CamDir)).eulerAngles.y, scale);
            if (t != null) _friends.Add(t);
            return t;
        }

        /// <inheritdoc/>
        public override void Enter(int shot)
        {
            if (shot == 0) PlacePair(CamDir);
            if (shot == 1) { PlacePair(CamDir); _focus = null; }
            if (shot == 2)
            {
                // O herói já embarcou; o Bipe conta da porta.
                Film.HideHero(true);
                Film.StageBipe(_door, _door + CamDir * 3f);
            }
            if (shot == 3)
            {
                if (Film.Bipe != null) Film.Bipe.gameObject.SetActive(false);
                foreach (var f in _friends)
                {
                    var rig = f != null ? f.GetComponentInChildren<Rig>() : null;
                    if (rig != null) { rig.SetMode(RigMode.Cheer); rig.FaceOverride = RigFace.Happy; }
                }
            }
        }

        /// <inheritdoc/>
        public override void Tick(int shot, float u, float dt)
        {
            var len = Film.ShotLength(shot);
            if (_saucer != null) _saucer.rotation = Quaternion.Euler(0f, u * 60f, Mathf.Sin(Film.Time * 1.5f) * 5f);
            switch (shot)
            {
                case 0: Gathered(u, len, dt); break;
                case 1: Goodbyes(u, len); break;
                case 2: Countdown(u, len, dt); break;
                case 3: LiftOff(u, len, dt); break;
                default: Fireworks(u, len, dt); break;
            }
        }

        // Tomada 1: todos em volta da nave brilhando; a câmera abre e gira devagar.
        private void Gathered(float u, float len, float dt)
        {
            _fxT -= dt;
            if (_fxT <= 0f) { _fxT = 0.3f; Sparkle.Play(Film.Root, Film.ShipCenter + Random.insideUnitSphere * 1.6f, 4); }
            if (Film.Once("shine")) Film.Sfx(Cue.Chime, 0.4f);
            var k = FilmKit.Ease(u / len);
            var across = Vector3.Cross(Vector3.up, CamDir);
            var dir = (CamDir + across * Mathf.Lerp(-0.35f, 0.35f, k)).normalized;
            var mid = Vector3.Lerp(Pair, Film.ShipCenter, 0.35f);
            Film.Aim(mid, mid + dir * Mathf.Lerp(9.5f, 8f, k) + Vector3.up * 2.2f, mid + Vector3.up * 0.4f);
        }

        // Tomada 2: cada amigo diz tchau de perto (quem fala manda na câmera); entre as falas, a câmera fica.
        private void Goodbyes(float u, float len)
        {
            var who = Film.ActorOf(Film.Voice.Speaker);
            if (who != null && Film.Voice.Speaker != Narration.Bipe && Film.Voice.Speaker != Narration.Hero) _focus = who;
            if (_focus == null) { TwoShot(u / len, 4.4f, 4f); return; }
            var face = _focus.position + Vector3.up * (_focus == _bunny ? 0.55f : _focus == _ferrugem ? 1.1f : 0.95f);
            var toPair = FilmKit.Flat(Pair - _focus.position, CamDir);
            var dir = FilmKit.Flat(toPair + CamDir * 0.8f, CamDir);
            var near = _focus == _bunny ? 1.8f : 2.2f;
            Film.Aim(face, face + dir * near + Vector3.up * 0.4f, face - Vector3.up * 0.05f);
        }

        // Tomada 3: o Bipe na porta conta; no fim da fala ele entra, e a nave acende.
        private void Countdown(float u, float len, float dt)
        {
            var end = Film.LineEnd(2, 0);
            if (end < 0f) end = len - 1f;
            var mid = Vector3.Lerp(_door, Film.ShipCenter, 0.3f);
            if (u < end)
            {
                var face = BipeFace;
                Film.Aim(face, face + CamDir * 2.6f + Vector3.Cross(Vector3.up, CamDir) * 0.6f + Vector3.up * 0.2f, Vector3.Lerp(face, Film.ShipCenter, 0.3f));
                return;
            }
            if (Film.Once("board"))
            {
                Sparkle.Play(Film.Root, _door, 12);
                if (Film.Bipe != null) Film.Bipe.gameObject.SetActive(false);
                _fire = Fx.Fire(_ship, new Vector3(0f, -0.2f, 0f), 1.6f);
                Film.Sfx(Cue.RocketLaunch, 0.6f);
                Film.Shake(1.2f);
            }
            Smoke(dt);
            Film.Aim(mid, mid + CamDir * 6f + Vector3.up * 0.6f, Film.ShipCenter - Vector3.up * 1.2f);
        }

        // Tomada 4: a nave sobe com fogo e fumaça; os amigos pulam de alegria, confete; câmera baixa olhando para cima.
        private void LiftOff(float u, float len, float dt)
        {
            if (_fire == null) _fire = Fx.Fire(_ship, new Vector3(0f, -0.2f, 0f), 1.6f);
            var k = Mathf.Clamp01(u / LiftS);
            _ship.SetPositionAndRotation(_shipRest + Vector3.up * (k * k * LiftM), _shipRot);
            Smoke(dt);
            if (Film.Once("confetti")) { Fx.Confetti(Film.Root, Pair + Vector3.up * 2f, 40); Film.Sfx(Cue.ConfettiPop, 0.6f); }
            if (u > 1.4f && Film.Once("confetti2")) Fx.Confetti(Film.Root, Pair + Vector3.up * 2.5f + CamDir, 40);
            var across = Vector3.Cross(Vector3.up, CamDir);
            var cam = Pair + CamDir * 6.5f - across * 1.2f + Vector3.up * 0.5f;
            Film.Aim(Pair, cam, Vector3.Lerp(Pair + Vector3.up * 1.2f, _ship.position + Vector3.up * 2f, 0.5f + 0.4f * k));
        }

        // Tomada 5: no céu, a nave vira um pontinho entre fogos coloridos; os amigos embaixo, de costas.
        private void Fireworks(float u, float len, float dt)
        {
            var k = Mathf.Clamp01(u / len);
            _ship.SetPositionAndRotation(_shipRest + Vector3.up * (LiftM + k * 60f) + CamDir * -k * 20f, _shipRot);
            _fxT -= dt;
            if (_fxT <= 0f)
            {
                _fxT = FireworkEveryS;
                var at = Pair - CamDir * 8f + Vector3.up * Random.Range(9f, 15f) + Vector3.Cross(Vector3.up, CamDir) * Random.Range(-7f, 7f);
                Burst.Play(Film.Root, at, Party[Random.Range(0, Party.Length)], 60, 6f, 1.4f, 0.5f, 1.5f);
                if (_fwLamp == null) _fwLamp = Film.Lamp("Firework", at, Gold, 25f, 0f);
                _fwLamp.transform.position = at;
                _fwLamp.color = Party[Random.Range(0, Party.Length)];
                Film.Sfx(Cue.ConfettiPop, 0.35f);
            }
            if (_fwLamp != null) _fwLamp.intensity = 2.5f * Mathf.Clamp01(1f - (FireworkEveryS - _fxT) / 0.35f);
            var cam = Pair + CamDir * 4f + Vector3.up * 1f;
            Film.Aim(Pair, cam, Pair - CamDir * 8f + Vector3.up * 11f);
        }

        private void Smoke(float dt)
        {
            _smokeT -= dt;
            if (_smokeT > 0f) return;
            _smokeT = 0.06f;
            Fx.Puff(Film.Root, _ship.position + Random.insideUnitSphere * 0.5f, SmokeGrey, 3, 1.2f, 1.5f);
        }

        /// <inheritdoc/>
        public override void Teardown()
        {
            if (_fire != null) Object.Destroy(_fire);
            _fire = null;
        }
    }
}
