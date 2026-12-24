using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "pickpocket": macaquinho roxo ladrão de arma. Chega de mansinho, para, mostra por cima da cabeça o ícone do item que
    /// a criança tem na mão e dá o "!" (aviso), depois um bote curto. Se encosta, leva o item por uns 6 s (o cinto volta
    /// para a bolha e o ícone fica piscando em cima dele) e foge. Devolve quando é atingido (bolha, pisão, qualquer arma)
    /// ou quando o tempo acaba. Nunca tira a bolha: com a bolha na mão ele só dá um esbarrão. Vence: pisão ou bolha.
    /// Args: hold (segundos com o item, padrão 6), speed, sight, hp, size, color.
    /// </summary>
    public sealed class Pickpocket : Baddie
    {
        public const float HoldS = 6f;              // quanto tempo fica com o item
        public const float WarnM = 3.2f;            // a essa distância para e avisa
        public const float WarnS = 0.9f;            // aviso antes do bote (vezes o ritmo da dificuldade)
        public const float LungeMps = 6f;           // o bote
        public const float LungeS = 0.7f;
        public const float FleeSpeedFactor = 1.3f;  // foge um pouco mais rápido do que anda
        public const float RestS = 2.5f;            // depois de devolver ou errar, descansa
        public const float BumpMps = 3f;            // esbarrão quando só há a bolha
        private const float IconAboveM = 0.45f;
        private const float IconSizeM = 0.6f;
        private const float IconBlinkHz = 3f;
        private static readonly Color Purple = new Color(0.55f, 0.3f, 0.75f);

        private enum Mode { Sneak, Warn, Lunge, Flee, Rest }
        private Mode _mode;
        private float _clock, _hold;
        private float _holdS = HoldS;
        private string _stolen;
        private Transform _icon;
        private SpriteRenderer _iconSprite;
        private bool _fleeLook;

        /// <summary>O item que ele levou (nulo se não está com nenhum).</summary>
        public string Stolen => _stolen;
        /// <summary>Segundos que ainda fica com o item.</summary>
        public float HoldLeft => _stolen != null ? _hold : 0f;

        protected override string Type => "pickpocket";
        protected override string Voice => "monkey";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultSpeedMps => 2.6f;
        protected override float DefaultSightM => 9f;

        protected override BaddieLook BuildLook(Params args, Color? color) => BaddieLook.Build(Model, "monkey", color ?? Purple);

        protected override void Setup(Params args)
        {
            _holdS = Mathf.Max(1f, args.GetFloat("hold", HoldS));
            var held = Body.Get("Held");
            if (held != null) held.gameObject.SetActive(false);
            // O ícone do item fica por cima da cabeça: no aviso (o que ele quer) e enquanto leva (o que levou).
            _icon = new GameObject("StolenIcon").transform;
            _icon.SetParent(transform, false);
            _icon.localPosition = new Vector3(0f, HeightM + IconAboveM + 0.4f, 0f);
            _icon.localScale = Vector3.one * (IconSizeM / 1.28f);
            _iconSprite = _icon.gameObject.AddComponent<SpriteRenderer>();
            _icon.gameObject.SetActive(false);
            _clock = RestS * 0.5f;
        }

        // A criança tem na mão algo que não é a bolha?
        private string Target()
        {
            var active = Game.Items != null ? Game.Items.Active : ItemBelt.Bubbler;
            return string.IsNullOrEmpty(active) || active == ItemBelt.Bubbler ? null : active;
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            if (_stolen != null) { Flee(dt); return; }
            var engaged = Sees() && !Fair.PlayerSafe;
            switch (_mode)
            {
                case Mode.Rest:
                    if (_clock <= 0f) _mode = Mode.Sneak;
                    if (!engaged) GoHome(dt);
                    break;
                case Mode.Sneak:
                    if (!engaged) { GoHome(dt); ShowIcon(null); break; }
                    if (PlayerDistance > WarnM) { Walk(ToPlayer, Speed, dt); break; }
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    ShowIcon(Target());
                    Game.Audio.Play(Cue.VillainScreech, transform.position, 0.7f);
                    break;
                case Mode.Warn:
                    Face(ToPlayer, dt, 10f);
                    ShowIcon(Target());
                    if (_clock > 0f) break;
                    Alert = false; _mode = Mode.Lunge; _clock = LungeS;
                    Game.Audio.Play(Cue.VillainDash, transform.position, 0.7f);
                    break;
                case Mode.Lunge:
                    Walk(ToPlayer, LungeMps * Pace.Speed, dt);
                    if (Touching()) Snatch();
                    else if (_clock <= 0f) Rest();
                    break;
            }
        }

        // Encostou: leva o item da mão (nunca a bolha) e foge.
        private void Snatch()
        {
            var item = Target();
            if (Fair.PlayerSafe || Player.Frozen) { Rest(); return; }
            if (item == null)
            {
                Shove(Player.Body.position - transform.position, BumpMps, 1.5f);
                Rest();
                return;
            }
            _stolen = item;
            _hold = _holdS;
            Game.Items.Select(ItemBelt.Bubbler);
            ShowIcon(item);
            Game.Audio.Play(Cue.Collect, transform.position);
            _mode = Mode.Flee;
        }

        private void Flee(float dt)
        {
            var away = MoveMath.Planar(transform.position - Player.Body.position);
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            Walk(away, Speed * FleeSpeedFactor, dt);
        }

        private void Rest()
        {
            _mode = Mode.Rest;
            _clock = RestS;
            Alert = false;
            ShowIcon(_stolen);
        }

        // O item volta para a mão da criança (se ela está com a bolha, como ficou quando ele levou).
        private void GiveBack(bool fx = true)
        {
            if (_stolen == null) return;
            var item = _stolen;
            _stolen = null;
            if (Game.Items != null && Game.Items.IsActive(ItemBelt.Bubbler)) Game.Items.Select(item);
            if (!fx) return;
            Burst.Play(transform.parent, transform.position + Vector3.up * HeightM, Color.white, 10, 2.5f, 0.5f);
            Game.Audio.Play(Cue.Collect, Player != null ? Player.Center : transform.position);
            Rest();
        }

        private void ShowIcon(string item)
        {
            if (_icon == null) return;
            var show = item != null;
            if (show) _iconSprite.sprite = Icons.Get(Game.Items.IconOf(item));
            if (_icon.gameObject.activeSelf != show) _icon.gameObject.SetActive(show);
        }

        protected override void Update()
        {
            base.Update();
            // Fugindo com o roubo: corre inclinado, olhando para trás, apertando o saquinho (só o visual).
            var fleeing = _stolen != null && State == BaddieState.Active;
            if (fleeing != _fleeLook)
            {
                _fleeLook = fleeing;
                Body.SetFleeing(fleeing);
                Body.SetCarrying(fleeing);
            }
            if (State == BaddieState.Captured || _stolen == null) return;
            _hold -= Time.deltaTime;
            if (_hold <= 0f) { GiveBack(); return; }
            // Enquanto está com ele, o item não volta para a mão (o cinto passa direto para a bolha).
            if (Game.Items != null && Game.Items.IsActive(_stolen)) Game.Items.Select(ItemBelt.Bubbler);
        }

        private void LateUpdate()
        {
            if (_icon == null || !_icon.gameObject.activeSelf) return;
            // Ícone sempre de frente para a câmera; pisca enquanto ele leva o item.
            if (Game.Camera != null) _icon.rotation = Quaternion.LookRotation(Game.Camera.PlanarForward, Vector3.up);
            _iconSprite.enabled = _stolen == null || Mathf.Repeat(Time.time * IconBlinkHz, 1f) < 0.7f;
        }

        protected override void Hurt() => GiveBack();
        protected override void Beaten() { GiveBack(); Capture(); }
        protected override bool Strip() { if (_stolen == null) return false; GiveBack(); return true; }
        protected override void ToyStruck(ToyHit hit) => GiveBack();
        protected override void Cleanup() => GiveBack(false);   // sumiu (fim da fase): devolve sem festa
    }
}
