using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Balão de ícone (sem texto) sobre um ator da cena: o rostinho da emoção (coração, estrela, olho, engrenagem...).
    /// Surge com um pulinho, balança e some. Fica de frente para a câmera.
    /// </summary>
    public sealed class CutsceneEmote
    {
        private const float SizeM = 0.85f;            // largura do balão no mundo
        private const float PopSeconds = 0.25f;
        private const float OutSeconds = 0.25f;
        private const float BobM = 0.06f;
        private const float BobHz = 1.6f;
        private const float OvershootScale = 1.18f;
        private const float AboveM = 0.45f;           // acima do topo do ator
        private const float ScreenFraction = 0.12f;       // altura do balão na tela, de qualquer distância (teto de 18%)
        private const float MinScale = 0.3f;

        private readonly Transform _root;
        private readonly Transform _follow;
        private readonly float _height;
        private readonly float _life;
        private float _age;

        private CutsceneEmote(Transform parent, Transform follow, string icon, float seconds)
        {
            _follow = follow;
            _life = Mathf.Max(0.6f, seconds);
            _height = TopOf(follow) + AboveM;
            _root = new GameObject("Emote-" + icon).transform;
            _root.SetParent(parent, false);
            Layer("Bubble", Icons.Get("bubble"), 0, Color.white);
            Layer("Icon", Icons.Get(icon), 1, Color.white, 0.62f);
            Step(0f, null);
        }

        /// <summary>O balão acabou (já pode apagar).</summary>
        public bool Finished => _age >= _life;
        /// <summary>Onde o balão está agora (mundo).</summary>
        public Vector3 Position => _root != null ? _root.position : Vector3.zero;

        /// <summary>Cria o balão com o ícone (nome de Icons) sobre follow; null se o ícone não existe ou o ator falta.</summary>
        public static CutsceneEmote Create(Transform parent, Transform follow, string icon, float seconds)
        {
            if (follow == null || !Icons.Has(icon)) return null;
            return new CutsceneEmote(parent, follow, icon, seconds);
        }

        /// <summary>Anda o relógio e vira o balão para a câmera (cam pode ser null).</summary>
        public void Step(float dt, Camera cam)
        {
            _age += dt;
            if (_root == null) return;
            if (_follow != null) _root.position = new Vector3(_follow.position.x, _follow.position.y + _height, _follow.position.z)
                + Vector3.up * (Mathf.Sin(_age * Mathf.PI * 2f * BobHz) * BobM);
            if (cam != null) _root.rotation = cam.transform.rotation;
            var pop = _age < PopSeconds ? Mathf.Lerp(0f, OvershootScale, _age / PopSeconds)
                : _age < PopSeconds * 1.6f ? Mathf.Lerp(OvershootScale, 1f, (_age - PopSeconds) / (PopSeconds * 0.6f)) : 1f;
            var left = _life - _age;
            if (left < OutSeconds) pop *= Mathf.Clamp01(left / OutSeconds);
            var fit = 1f;
            if (cam != null && cam.fieldOfView > 1f)
                fit = Mathf.Max(MinScale, ScreenFraction * 2f * (_root.position - cam.transform.position).magnitude * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / SizeM);
            _root.localScale = Vector3.one * (pop * fit);
        }

        /// <summary>Apaga o balão.</summary>
        public void Destroy()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
        }

        private static float TopOf(Transform t)
        {
            var top = 0.9f;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                top = Mathf.Max(top, r.bounds.max.y - t.position.y);
            }
            return Mathf.Min(top, 4f);
        }

        private void Layer(string name, Sprite sprite, int order, Color color, float fraction = 1f)
        {
            if (sprite == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            go.transform.localScale = Vector3.one * (SizeM * fraction / Mathf.Max(0.01f, sprite.bounds.size.x));
        }
    }
}
