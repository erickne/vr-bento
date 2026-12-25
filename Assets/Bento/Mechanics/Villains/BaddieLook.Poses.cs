using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    // Cartão 81: cabeça que olha a criança, passo de costas, e as poses que faltavam (preparo do bote, cansado na
    // janela de fraqueza, fugindo com o roubo, preso indo para a mochila), por cima do que o Rig já mistura.
    public sealed partial class BaddieLook
    {
        // Cabeça
        private const float HeadMaxHeight = 0.5f;      // a peça que segura os olhos só vira cabeça até meia altura do vilão
        private const float HeadMinBottom = 0.3f;      // e se começa acima de 30% da altura (senão é o corpo inteiro)
        private const float FlatFace = 0.6f;           // máscara mais rasa que isto (fundo/largura) gira em volta do corpo
        private const float FaceSpan = 3f;             // sem pescoço: só peças até 3 olhos de tamanho andam com os olhos
        private const float FaceBelow = 1.5f;          // e até 1,5 olho abaixo do olho mais baixo
        private const float NecklessYawDegrees = 20f;  // olhos no corpo: a "cabeça" vira pouco (não sai do corpo)
        private const float NecklessPitchDegrees = 10f;
        // Poses
        private const float PoseRate = 6f;             // por segundo: entrada e saída suave das poses
        private const float WindupSquash = 0.12f;      // preparo: amassa 12%
        private const float WindupDropFraction = 0.04f;// e desce 4% da altura
        private const float WindupLeanDegrees = -10f;  // corpo para trás (encolhido para o bote)
        private const float WindupShakeDegrees = 2.5f; // e treme
        private const float WindupShakeHz = 11f;
        private const float TiredSlumpDegrees = 20f;   // cansado: corpo caído para a frente
        private const float TiredHeadDegrees = 18f;    // cabeça pendurada
        private const float TiredPantHz = 2.2f;        // ofegando
        private const float TiredPant = 0.05f;
        private const float TiredSag = 0.06f;
        private const float FleeLeanDegrees = 18f;     // fugindo: inclinado para a frente
        private const float CaughtCurlDegrees = 35f;   // preso: encolhido como bola
        private const float CaughtSpinDegPerS = 120f;  // e girando devagar dentro da bolha
        private const float CaughtSquash = 0.15f;
        private const float TallLegShare = 0.4f;       // perna mais alta que 40% do vilão (perna-de-pau): o corpo não inclina
                                                       // no pé (o tronco gira no chão e soltaria das pernas)
        private static readonly Color LootSack = new Color(0.95f, 0.8f, 0.25f);
        // Vida parada (cartão 101): some andando, tonto, preso ou no preparo do bote, para não brigar com as poses.
        private const float BreatheFraction = 0.035f;  // o corpo enche 3,5% para os lados
        private const float BreatheHz = 0.33f;
        private const float IdleSwayDegrees = 1.6f;    // corpo balança de leve
        private const float IdleSwayHz = 0.21f;
        private const float IdleHeadDegrees = 3f;      // cabeça pende para um lado e para o outro
        private const float IdleHeadHz = 0.17f;
        private const float WobbleDegrees = 7f;        // chifre, orelha, espinho e antena tremem
        private const float WobbleHz = 0.9f;
        private const float WobbleMoving = 1.8f;       // andando tremem mais (e mais depressa)
        private const int MaxWobblers = 8;
        private const float AntennaDegrees = 9f;       // balanço da antena do robô
        private const float AntennaHz = 0.8f;
        private Transform _antenna;                    // só a máquina tem: marca quem não respira
        private const float WobbleMaxM = 0.4f;         // cone mais grosso que isto é corpo ou chapéu, não ponta

        private struct Part { public Transform T; public Vector3 Min, Max; public bool Eye; }

        private readonly List<Part> _parts = new List<Part>();
        private Transform _head;
        private bool _neckless;
        private bool _backward, _windup, _winded, _fleeing, _carrying, _captured;
        private float _wWindup, _wTired, _wFlee, _wCaught, _lastTime = -1f;
        private Transform _arm, _sack;
        private Quaternion _armRest;
        private Transform _body;
        private Vector3 _bodyRest;
        private float _bodyVolume;
        private bool _alive;
        private readonly Transform[] _wobble = new Transform[MaxWobblers];
        private readonly Quaternion[] _wobbleRest = new Quaternion[MaxWobblers];
        private int _wobblers;

        // A maior peça redonda solta no tronco é o corpo: é ela que respira.
        private void Body(Transform t, Vector3 scale)
        {
            if (!Vida.On || t.parent != _torso) return;
            var volume = scale.x * scale.y * scale.z;
            if (volume <= _bodyVolume) return;
            _bodyVolume = volume;
            _body = t;
        }

        // Ponta solta no tronco (chifre, orelha, crista, espinho): treme sozinha. Pivô de tipo fica de fora.
        private void Wobbler(Transform t)
        {
            if (!Vida.On || t.parent != _torso || _wobblers >= MaxWobblers) return;
            _wobble[_wobblers++] = t;
        }

        // Depois da cabeça montada (as peças já estão no pai final): guarda o repouso do que vai se mexer.
        private void Enliven()
        {
            _alive = Vida.On;
            if (!_alive) return;
            if (_body != null) _bodyRest = _body.localScale;
            for (var i = 0; i < _wobblers; i++) _wobbleRest[i] = _wobble[i].localRotation;
        }

        // Respiro, balanço e pontas tremendo. calm vai a zero em qualquer pose forte ou andando.
        private void Idle(in RigFrame f, RigPose p, float lean)
        {
            var calm = (1f - f.Move) * (1f - Mathf.Max(Mathf.Max(_wWindup, _wTired), Mathf.Max(_wFlee, _wCaught)));
            if (_closed) calm = 0f;
            var t = f.Time + f.Seed * 5f;
            var tau = Mathf.PI * 2f;
            // Máquina não respira nem entorta a cabeça (a tela é chapada na caixa e afundaria): só a antena balança.
            if (_antenna != null)
                _antenna.localRotation = Quaternion.Euler(0f, 0f, AntennaDegrees * Mathf.Sin(t * AntennaHz * tau) * (0.4f + 0.6f * calm));
            if (_body != null && _antenna == null)
            {
                var b = Mathf.Sin(t * BreatheHz * tau) * BreatheFraction * calm;
                _body.localScale = new Vector3(_bodyRest.x * (1f + b), _bodyRest.y * (1f - 0.6f * b), _bodyRest.z * (1f + b));
            }
            p.Rot[(int)RigJoint.Torso].z += IdleSwayDegrees * Mathf.Sin(t * IdleSwayHz * tau) * calm * lean;
            if (_antenna == null) p.Rot[(int)RigJoint.Head].z += IdleHeadDegrees * Mathf.Sin(t * IdleHeadHz * tau + 1.3f) * calm;
            var amount = WobbleDegrees * (_closed ? 0.3f : Mathf.Lerp(1f, WobbleMoving, f.Move));
            var beat = t * WobbleHz * tau * Mathf.Lerp(1f, WobbleMoving, f.Move);
            for (var i = 0; i < _wobblers; i++)
            {
                var w = _wobble[i];
                if (w == null) continue;
                var a = beat + i * 1.7f;
                w.localRotation = _wobbleRest[i] * Quaternion.Euler(amount * Mathf.Sin(a), 0f, amount * 0.6f * Mathf.Sin(a * 0.73f + 0.9f));
            }
        }

        /// <summary>A junta da cabeça (null em quem tem os olhos num pivô do tipo, como o balão).</summary>
        public Transform Head => _head;
        /// <summary>Sem pescoço: os olhos estão no próprio corpo e a cabeça vira pouco.</summary>
        public bool Neckless => _neckless;

        // Guarda a caixa de cada peça solta do tronco, para depois achar a cabeça (centro, meia caixa e giro locais).
        private void Remember(Transform t, Vector3 center, Vector3 half, Quaternion rot, bool eye = false)
        {
            if (t.parent != _torso) return;
            var r = Matrix4x4.Rotate(rot);
            var h = new Vector3(
                Mathf.Abs(r.m00) * half.x + Mathf.Abs(r.m01) * half.y + Mathf.Abs(r.m02) * half.z,
                Mathf.Abs(r.m10) * half.x + Mathf.Abs(r.m11) * half.y + Mathf.Abs(r.m12) * half.z,
                Mathf.Abs(r.m20) * half.x + Mathf.Abs(r.m21) * half.y + Mathf.Abs(r.m22) * half.z);
            _parts.Add(new Part { T = t, Min = center - h, Max = center + h, Eye = eye });
        }

        // Depois de montar: a peça maior que segura um olho (e não é o corpo todo) vira a cabeça, com tudo que fica
        // acima da base dela. Sem peça assim, os olhos estão no corpo: só a cara anda, e pouco.
        private void MakeHead()
        {
            float eyeLow = float.MaxValue, eyeSize = 0f;
            var eyes = 0;
            foreach (var e in _parts)
            {
                if (!e.Eye) continue;
                eyes++;
                eyeLow = Mathf.Min(eyeLow, (e.Min.y + e.Max.y) * 0.5f);
                eyeSize = Mathf.Max(eyeSize, e.Max.y - e.Min.y);
            }
            if (eyes == 0) return;

            var holder = -1;
            var best = 0f;
            for (var i = 0; i < _parts.Count; i++)
            {
                var p = _parts[i];
                if (p.Eye) continue;
                var size = p.Max - p.Min;
                if (size.y > HeightM * HeadMaxHeight || p.Min.y < HeightM * HeadMinBottom) continue;
                if (!HoldsEye(p, eyeSize * 0.5f)) continue;
                var volume = size.x * size.y * size.z;
                if (volume > best) { best = volume; holder = i; }
            }

            Vector3 pivot;
            float minY, minZ = float.MinValue;
            if (holder >= 0)
            {
                var h = _parts[holder];
                var c = (h.Min + h.Max) * 0.5f;
                var size = h.Max - h.Min;
                var flat = size.z < size.x * FlatFace;
                pivot = new Vector3(0f, h.Min.y, flat ? 0f : c.z);
                minY = h.Min.y - 0.02f;
                if (c.z > 0.15f) minZ = h.Min.z - 0.02f;   // cabeça na frente (javali, falcão): o lombo fica
            }
            else
            {
                _neckless = true;
                pivot = new Vector3(0f, eyeLow, 0f);
                minY = eyeLow - eyeSize * FaceBelow;
            }

            _head = _rig.AddJoint(RigJoint.Head, _torso, pivot);
            foreach (var p in _parts)
            {
                var c = (p.Min + p.Max) * 0.5f;
                var size = p.Max - p.Min;
                bool moves;
                if (_neckless) moves = p.Eye || (c.y >= minY && Mathf.Max(size.x, Mathf.Max(size.y, size.z)) <= eyeSize * FaceSpan);
                else moves = p.Eye || (p.Min.y >= minY && c.z >= minZ);
                if (moves) p.T.SetParent(_head, true);
            }
            // Pivô do tipo que mora dentro da cabeça (o braço do perna-de-pau) vai junto; o tipo só gira, não muda de lugar.
            if (holder >= 0)
            {
                var h = _parts[holder];
                var grow = Vector3.one * (0.1f * HeightM);
                var keys = new List<string>(_named.Keys);
                foreach (var key in keys)
                {
                    var t = _named[key];
                    if (t == null || t.parent != _torso) continue;
                    var at = t.localPosition;
                    if (at.x >= h.Min.x - grow.x && at.x <= h.Max.x + grow.x && at.y >= h.Min.y && at.y <= h.Max.y + grow.y
                        && at.z >= h.Min.z - grow.z && at.z <= h.Max.z + grow.z)
                        t.SetParent(_head, true);
                }
            }
            if (_neckless)
            {
                _rig.LookYawLimit = NecklessYawDegrees;
                _rig.LookPitchLimit = NecklessPitchDegrees;
            }
        }

        private bool HoldsEye(Part p, float slack)
        {
            foreach (var e in _parts)
            {
                if (!e.Eye) continue;
                var c = (e.Min + e.Max) * 0.5f;
                if (c.x >= p.Min.x - slack && c.x <= p.Max.x + slack && c.y >= p.Min.y && c.y <= p.Max.y
                    && c.z >= p.Min.z - slack && c.z <= p.Max.z + slack)
                    return true;
            }
            return false;
        }

        // ---------- Comandos novos ----------

        /// <summary>Velocidade no chão (m/s, na escala do visual) e se anda de costas: de costas, o passo vai para trás.</summary>
        public void Drive(float mps, bool backward)
        {
            _backward = backward;
            Drive(mps);
        }

        /// <summary>Preparando o bote ou o pulo (o "!" aceso): encolhido, amassado e tremendo.</summary>
        public void SetWindup(bool on) => _windup = on;

        /// <summary>Janela de fraqueza de quem cansa (a seta amarela acesa): corpo caído, cabeça pendurada, ofegando.</summary>
        public void SetWinded(bool on) => _winded = on;

        /// <summary>Fugindo (o batedor de carteira): corre inclinado, olhando para trás.</summary>
        public void SetFleeing(bool on)
        {
            if (_fleeing == on) return;
            _fleeing = on;
            _base = on ? RigMode.Flee : RigMode.Normal;
            Refresh();
        }

        /// <summary>Levando o roubo: aperta um saquinho dourado contra o peito (com o braço "Arm", se tiver).</summary>
        public void SetCarrying(bool on)
        {
            _carrying = on;
            if (on && _sack == null && Get("Arm") != null)
            {
                _arm = Get("Arm");
                _armRest = _arm.localRotation;
                _sack = P(PrimitiveType.Sphere, _arm, new Vector3(0f, 0.62f, 0f), new Vector3(0.36f, 0.32f, 0.36f), LootSack);
            }
            if (_sack != null) _sack.gameObject.SetActive(on);
            if (!on && _arm != null) _arm.localRotation = _armRest;
        }

        /// <summary>Pego, voando para a mochila: encolhido como uma bola, girando dentro da bolha.</summary>
        public void SetCaptured(bool on) => _captured = on;

        /// <summary>Coroa de chefão na cabeça (vira junto quando ela olha), larga width.</summary>
        public void AddCrown(float width)
        {
            var onHead = _head != null && !_neckless;
            var at = onHead ? _head.localPosition : Vector3.zero;
            var crown = BuildCrown(onHead ? _head : _torso, HeightM + 0.02f - at.y, width);
            crown.localPosition = new Vector3(0f, HeightM + 0.02f - at.y, -at.z);
        }

        // ---------- Camada de poses (o Rig chama a cada quadro animado) ----------

        private void Layer(in RigFrame f, RigPose p)
        {
            var dt = _lastTime < 0f ? 0f : Mathf.Max(0f, f.Time - _lastTime);
            _lastTime = f.Time;
            var k = Mathf.Clamp01(dt * PoseRate);
            _wWindup = Mathf.MoveTowards(_wWindup, _windup && !_closed ? 1f : 0f, k);
            _wTired = Mathf.MoveTowards(_wTired, (_winded || _weak) && !_closed ? 1f : 0f, k);
            _wFlee = Mathf.MoveTowards(_wFlee, _fleeing && !_closed ? 1f : 0f, k);
            _wCaught = Mathf.MoveTowards(_wCaught, _captured ? 1f : 0f, k);
            var h = HeightM;
            var t = f.Time;
            var lean = _leg < h * TallLegShare ? 1f : 0f;

            // De costas: a perna que vai para a frente vira a que vai para trás (o pé de apoio não escorrega).
            if (_backward && f.Move > 0.01f)
            {
                Flip(p, RigJoint.LegL); Flip(p, RigJoint.LegR); Flip(p, RigJoint.FrontL); Flip(p, RigJoint.FrontR);
            }

            if (_wWindup > 0f)
            {
                var w = _wWindup;
                p.Stretch -= WindupSquash * w;
                p.Pos[(int)RigJoint.Hips].y -= WindupDropFraction * h * w;
                p.Rot[(int)RigJoint.Torso].x += WindupLeanDegrees * w * lean;
                p.Rot[(int)RigJoint.Torso].z += WindupShakeDegrees * Mathf.Sin(t * WindupShakeHz * Mathf.PI * 2f) * w * lean;
                p.Rot[(int)RigJoint.Head].x += 8f * w;
                p.Rot[(int)RigJoint.KneeL].x += 40f * w;
                p.Rot[(int)RigJoint.KneeR].x += 40f * w;
                p.Rot[(int)RigJoint.LegL].x -= 20f * w;
                p.Rot[(int)RigJoint.LegR].x -= 20f * w;
            }

            if (_wTired > 0f)
            {
                var w = _wTired;
                var pant = Mathf.Sin(t * TiredPantHz * Mathf.PI * 2f);
                p.Stretch += (TiredPant * pant - TiredSag) * w;
                p.Pos[(int)RigJoint.Hips].y -= 0.03f * h * w;
                p.Rot[(int)RigJoint.Torso].x += (TiredSlumpDegrees + 3f * pant) * w * lean;
                p.Rot[(int)RigJoint.Head].x += TiredHeadDegrees * w;
                p.Rot[(int)RigJoint.Head].z += 8f * Mathf.Sin(t * 0.7f * Mathf.PI * 2f) * w;
                p.Rot[(int)RigJoint.KneeL].x += 25f * w;
                p.Rot[(int)RigJoint.KneeR].x += 25f * w;
                p.Rot[(int)RigJoint.LegL].x -= 12f * w;
                p.Rot[(int)RigJoint.LegR].x -= 12f * w;
            }

            if (_wFlee > 0f)
            {
                var w = _wFlee;
                p.Rot[(int)RigJoint.Torso].x += FleeLeanDegrees * w * lean;
                p.Rot[(int)RigJoint.Head].x -= 14f * w;   // queixo para cima, olhando para trás
                p.Stretch -= 0.04f * w;
            }

            if (_wCaught > 0f)
            {
                var w = _wCaught;
                p.Stretch -= CaughtSquash * w;
                p.Rot[(int)RigJoint.Hips].y += t * CaughtSpinDegPerS * w;
                p.Rot[(int)RigJoint.Torso].x += CaughtCurlDegrees * w;
                p.Rot[(int)RigJoint.Head].x += 22f * w;
                p.Rot[(int)RigJoint.LegL].x -= 60f * w;
                p.Rot[(int)RigJoint.LegR].x -= 60f * w;
                p.Rot[(int)RigJoint.KneeL].x += 90f * w;
                p.Rot[(int)RigJoint.KneeR].x += 90f * w;
                p.Rot[(int)RigJoint.FrontL].x -= 50f * w;
                p.Rot[(int)RigJoint.FrontR].x -= 50f * w;
            }

            if (_alive) Idle(f, p, lean);

            // Perna-de-pau: o tronco gira no chão e soltaria das pernas (até no bote do Rig). Passa o giro para a
            // cabeça, que no perna-de-pau é o corpo todo, presa no alto das pernas.
            if (lean == 0f && _head != null)
            {
                var torso = (int)RigJoint.Torso;
                p.Rot[(int)RigJoint.Head].x += p.Rot[torso].x;
                p.Rot[(int)RigJoint.Head].z += p.Rot[torso].z;
                p.Rot[torso].x = 0f;
                p.Rot[torso].z = 0f;
            }

            // Braço apertando o saquinho contra o peito (só de quem foge com o roubo).
            if (_carrying && _arm != null)
                _arm.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(-0.55f, 0.15f, 0.8f).normalized);
        }

        private static void Flip(RigPose p, RigJoint j) => p.Rot[(int)j].x = -p.Rot[(int)j].x;
    }
}
