using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Luz da luta do chefão (cartão 82): uma roda de braseiros de pedra na beira do anel, que acendem um a um quando a
    /// luta começa, uma luz clara em cima do chefão (para ele ficar fácil de ver no escuro) e, na vitória, o fogo
    /// pulando em cores de festa. Os braseiros são pontos de luz (GlowSource): só entram no campo de luzes acesos.
    /// </summary>
    public sealed class ArenaStage
    {
        /// <summary>Quantos braseiros: um a cada 45 graus, menos no portão.</summary>
        public const int Fires = 7;
        /// <summary>m do meio do muro para dentro, onde fica o braseiro (encostado, fora do caminho).</summary>
        public const float InsetM = 1.05f;
        /// <summary>m de altura do pé de pedra; o fogo fica logo acima, na altura do olho da criança.</summary>
        public const float StandM = 1.05f;
        /// <summary>Alcance da luz de cada braseiro, em metros (cobre a beira do anel até o meio do caminho).</summary>
        public const float FireGlowM = 7.5f;
        /// <summary>Força da luz do braseiro.</summary>
        public const float FireStrength = 1.1f;
        /// <summary>s entre um braseiro e o próximo acendendo.</summary>
        public const float KindleStepS = 0.1f;
        /// <summary>Luz em cima do chefão: m acima da cabeça, m de alcance além da altura dele e força.</summary>
        public const float BossLightUpM = 1f, BossLightExtraM = 3.5f, BossLightStrength = 0.9f;
        /// <summary>s da festa de cores do fogo depois da vitória.</summary>
        public const float PartyS = 3f;
        /// <summary>Quanto o fogo cresce na festa.</summary>
        public const float PartyFlare = 1.4f;

        private static readonly Color BossTint = new Color(1.05f, 1.02f, 0.95f);
        private static readonly Color[] PartyTints =
        {
            new Color(1.3f, 0.45f, 0.45f), new Color(1.25f, 1.05f, 0.35f), new Color(0.45f, 0.95f, 1.3f),
            new Color(0.55f, 1.2f, 0.45f), new Color(1.15f, 0.5f, 1.2f)
        };

        private readonly Transform _root;
        private readonly List<FlameDance> _flames = new List<FlameDance>();
        private readonly List<GlowSource> _glows = new List<GlowSource>();
        private readonly GlowSource _bossLight;
        private GameObject _boss;
        private float _bossHeight;
        private float _kindle = -1f;     // s desde que mandou acender (-1 = parado)
        private float _party;

        /// <summary>As luzes dos braseiros, na ordem em que acendem.</summary>
        public IReadOnlyList<GlowSource> Lights => _glows;
        /// <summary>A luz em cima do chefão.</summary>
        public GlowSource BossLight => _bossLight;
        /// <summary>Braseiros acesos (ou acendendo).</summary>
        public bool Lit { get; private set; }
        /// <summary>A festa de cores está rodando.</summary>
        public bool Partying => _party > 0f;

        /// <summary>Monta a roda (apagada) dentro do anel root de raio radius. fires=false: sem braseiros, só a luz do chefão.</summary>
        public ArenaStage(Transform root, float radius, Color stone, bool fires = true)
        {
            _root = root;
            // Acendem do portão para o fundo, um de cada lado: o fogo corre em volta até o chefão.
            for (var k = 0; fires && k < Fires; k++)
            {
                var step = k / 2 + 1;
                var deg = (k % 2 == 0 ? 1 : -1) * step * 45f;
                if (k == Fires - 1) deg = 180f;
                var a = deg * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (radius - InsetM);
                BuildFire(at, stone);
            }
            _bossLight = new GameObject("BossLight").AddComponent<GlowSource>();
            _bossLight.transform.SetParent(root, false);
            _bossLight.As(BossTint, 0f, BossLightStrength);
            _bossLight.enabled = false;
        }

        private void BuildFire(Vector3 at, Color stone)
        {
            var t = new GameObject("ArenaFire").transform;
            t.SetParent(_root, false);
            t.localPosition = at;
            // Pé de pedra da cor do muro, bacia de ferro e brasas: um braseiro de castelo.
            Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, StandM * 0.5f, 0f), new Vector3(0.5f, StandM * 0.5f, 0.5f), Color.Lerp(stone, Color.black, 0.15f));
            Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.08f, 0f), new Vector3(0.8f, 0.08f, 0.8f), Color.Lerp(stone, Color.black, 0.25f));
            BiomeArt.Lathe("GeyserRim", BiomeArt.RimProfile, t, new Vector3(0f, StandM + 0.05f, 0f), new Vector3(0.9f, 0.9f, 0.9f), ElementArt.Iron);
            Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, StandM + 0.1f, 0f), new Vector3(0.55f, 0.15f, 0.55f), new Color(0.9f, 0.35f, 0.1f));
            var flame = FlameDance.Create(t, new Vector3(0f, StandM + 0.12f, 0f), 0.95f, 4);
            flame.gameObject.SetActive(false);
            _flames.Add(flame);
            var glow = new GameObject("Glow").AddComponent<GlowSource>();
            glow.transform.SetParent(t, false);
            glow.transform.localPosition = new Vector3(0f, StandM + 0.55f, 0f);
            glow.Radius = FireGlowM;
            glow.As(GlowSource.FireTint, 1f, FireStrength);
            glow.enabled = false;
            _glows.Add(glow);
        }

        /// <summary>Acende a roda, um braseiro de cada vez (a luta começou).</summary>
        public void Kindle()
        {
            if (Lit) return;
            Lit = true;
            _kindle = 0f;
            _party = 0f;
        }

        /// <summary>Apaga tudo (a luta voltou ao começo).</summary>
        public void Douse()
        {
            Lit = false;
            _kindle = -1f;
            _party = 0f;
            for (var i = 0; i < _flames.Count; i++)
            {
                _flames[i].Target = 0f;
                _glows[i].enabled = false;
                _glows[i].As(GlowSource.FireTint, 1f, FireStrength);
            }
            _bossLight.enabled = false;
        }

        /// <summary>Festa da vitória: o fogo cresce e troca de cor um tempo; depois fica aceso, calmo.</summary>
        public void Party()
        {
            if (!Lit) Kindle();
            _kindle = Mathf.Max(_kindle, Fires * KindleStepS);
            _party = PartyS;
            for (var i = 0; i < _flames.Count; i++)
                Burst.Play(_root, _flames[i].transform.position + Vector3.up * 0.4f, PartyTints[i % PartyTints.Length], 8, 3f, 0.8f, 0.1f, 4f);
        }

        /// <summary>Quadro a quadro: acende em sequência, segue o chefão com a luz e anima a festa.</summary>
        public void Tick(float dt, GameObject boss, IAudio audio)
        {
            if (_kindle >= 0f)
            {
                _kindle += dt;
                var lit = Mathf.Min(_flames.Count, Mathf.FloorToInt(_kindle / KindleStepS) + 1);
                for (var i = 0; i < lit; i++)
                {
                    if (_glows[i].enabled) continue;
                    _flames[i].gameObject.SetActive(true);
                    _flames[i].Target = 1f;
                    _glows[i].enabled = true;
                    audio?.Play(Cue.Whoosh, _flames[i].transform.position, 0.3f);
                }
                if (lit >= _flames.Count && _party <= 0f) _kindle = -1f;
            }
            UpdateParty(dt);
            FollowBoss(boss);
        }

        private void UpdateParty(float dt)
        {
            if (_party <= 0f) return;
            _party = Mathf.Max(0f, _party - dt);
            var k = _party / PartyS;   // 1 no começo, 0 no fim
            for (var i = 0; i < _glows.Count; i++)
            {
                var c = PartyTints[(i + Mathf.FloorToInt((PartyS - _party) * 4f)) % PartyTints.Length];
                var tint = _party > 0f ? Color.Lerp(GlowSource.FireTint, c, Mathf.Clamp01(k * 2f)) : GlowSource.FireTint;
                _glows[i].As(tint, 1f, FireStrength * Mathf.Lerp(1f, PartyFlare, k));
                _flames[i].Target = Mathf.Lerp(1f, PartyFlare, k);
            }
        }

        private void FollowBoss(GameObject boss)
        {
            var on = Lit && boss != null;
            if (_bossLight.enabled != on) _bossLight.enabled = on;
            if (!on) { _boss = null; return; }
            if (boss != _boss)
            {
                _boss = boss;
                var b = boss.GetComponent<Baddie>();
                _bossHeight = b != null ? b.HeightM : 2.5f;
                _bossLight.Radius = _bossHeight + BossLightExtraM;
            }
            _bossLight.transform.position = boss.transform.position + Vector3.up * (_bossHeight + BossLightUpM);
        }
    }
}
