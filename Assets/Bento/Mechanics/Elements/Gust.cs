using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Rajada de vento de lado: num corredor (comprimento z, largura x) empurra a criança para +x local em rajadas.
    /// Antes da rajada a bandeira levanta e as folhas começam a correr. off=0 vira vento constante.
    /// </summary>
    public class Gust : MechanicBehaviour
    {
        private const float WarningSeconds = 1f;     // s de aviso antes da rajada
        private const float Height = 3f;             // m de altura do vento
        private const int Tufts = 10;                // tufos de capim que se dobram
        private const float TuftReachM = 1.5f;       // m acima e abaixo da base em que o tufo procura o chão
        private const float TuftLiftM = 0.04f;       // m: a base do tufo fica um tiquinho acima, para dobrar sem afundar

        private static readonly Color Grass = new Color(0.45f, 0.66f, 0.3f);
        private static readonly Color Cloth = new Color(0.95f, 0.45f, 0.25f);

        private float _length = 8f, _width = 4f, _force = 3.5f, _on = 2f, _off = 2.5f, _clock;
        private ParticleSystem _streaks, _leaves;
        private WindFlag _flag;
        private Transform[] _tufts;
        private float _lean;
        private bool _wasWarning;

        /// <summary>Tempo parado padrão quando o nível não diz off= (0 = constante).</summary>
        protected virtual float DefaultOff => 2.5f;
        /// <summary>Verdadeiro enquanto sopra.</summary>
        public bool Blowing { get; private set; }
        /// <summary>Verdadeiro no aviso antes da rajada.</summary>
        public bool Warning { get; private set; }

        protected override void OnInit(Params args)
        {
            _length = Mathf.Max(2f, args.GetFloat("length", 8f));
            _width = Mathf.Max(1f, args.GetFloat("width", 4f));
            _force = args.GetFloat("force", 3.5f);
            _on = Mathf.Max(0.3f, args.GetFloat("on", 2f));
            _off = Mathf.Max(0f, args.GetFloat("off", DefaultOff));
            _clock = args.GetFloat("offset", 0f);
            // O vento corre para +x: o emissor gira para o seu +z apontar para +x.
            var flow = new GameObject("Flow").transform;
            flow.SetParent(transform, false);
            flow.localPosition = new Vector3(0f, 0f, _length * 0.5f);
            flow.localRotation = Quaternion.Euler(0f, 90f, 0f);
            _streaks = ElementArt.Streaks(flow, new Vector3(0f, Height * 0.45f, 0f), new Vector3(_length, Height * 0.8f, _width + 2f), 9f, 0f, new Color(1f, 1f, 1f, 0.8f));
            _leaves = ElementArt.Leaves(flow, new Vector3(0f, 1f, 0f), new Vector3(_length, 1.6f, _width + 2f), 7f, 0f, new Color(0.55f, 0.75f, 0.25f), new Color(0.9f, 0.6f, 0.2f));
            // Bandeira no começo do corredor e capim no chão.
            var flagHolder = new GameObject("FlagHolder").transform;
            flagHolder.SetParent(transform, false);
            flagHolder.localPosition = new Vector3(-_width * 0.5f - 0.6f, 0f, 0f);
            flagHolder.localRotation = Quaternion.Euler(0f, 90f, 0f);
            _flag = WindFlag.Create(flagHolder, Vector3.zero, 2.6f, Cloth);
            _tufts = new Transform[Tufts];
            for (var i = 0; i < Tufts; i++)
            {
                var t = new GameObject("Tuft").transform;
                t.SetParent(transform, false);
                t.localPosition = new Vector3((Mathf.Repeat(i * 0.61f, 1f) - 0.5f) * _width, 0f, (Mathf.Repeat(i * 0.37f + 0.1f, 1f)) * _length);
                for (var k = 0; k < 3; k++)
                {
                    var blade = Art.Cone(t, new Vector3((k - 1) * 0.07f, 0f, (k % 2) * 0.05f), new Vector3(0.08f, 0.45f + k * 0.08f, 0.08f), Grass);
                    blade.transform.localRotation = Quaternion.Euler(0f, 0f, (k - 1) * 10f);
                }
                _tufts[i] = t;
            }
        }

        // Cartão 91: cada tufo de grama nasce no chão que houver embaixo dele (o corredor nem sempre é plano);
        // em cima de um paredão ou num vão, o tufo não aparece.
        private void Start()
        {
            Physics.SyncTransforms();
            foreach (var t in _tufts)
            {
                if (!PathClearance.GroundBelow(transform, t.position, TuftReachM, TuftReachM, out var y)) { t.gameObject.SetActive(false); continue; }
                var p = t.localPosition;
                p.y = transform.InverseTransformPoint(new Vector3(t.position.x, y, t.position.z)).y + TuftLiftM;
                t.localPosition = p;
                if (Mathf.Abs(p.y) > TuftReachM - 0.1f) t.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            var cycle = _on + _off;
            var p = _off <= 0f ? 0f : Mathf.Repeat(_clock, cycle);
            Blowing = p < _on;
            Warning = !Blowing && _off > 0f && p >= cycle - Mathf.Min(WarningSeconds, _off);
            if (Warning && !_wasWarning && PlayerWithin(_length + 4f)) Game.Audio.Play(Cue.Hiss, transform.position, 0.4f);
            if (Blowing && Warning == false && _wasWarning && PlayerWithin(_length + 4f)) Game.Audio.Play(Cue.Whoosh, transform.position, 0.6f);
            _wasWarning = Warning;

            var warn = Warning ? (p - (cycle - Mathf.Min(WarningSeconds, _off))) / Mathf.Min(WarningSeconds, _off) : 0f;
            var strength = Blowing ? 1f : Warning ? 0.15f + 0.35f * warn : 0f;
            _flag.Strength = strength;
            BiomeArt.Rate(_streaks, Blowing ? 22f : Warning ? 4f : 0f);
            BiomeArt.Rate(_leaves, Blowing ? 8f : Warning ? 3f : 0f);
            _lean = Mathf.MoveTowards(_lean, strength, Time.deltaTime * 3f);
            for (var i = 0; i < _tufts.Length; i++)
                _tufts[i].localRotation = Quaternion.Euler(0f, 0f, -_lean * (28f + 8f * Mathf.Sin(Time.time * 9f + i)));

            if (!Blowing || Player == null || Player.Held) return;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (local.z < 0f || local.z > _length || Mathf.Abs(local.x) > _width * 0.5f + 1f || local.y < -0.5f || local.y > Height) return;
            ElementArt.Push(Player, transform.right * (_force * Time.deltaTime));
        }
    }
}
