using System;
using UnityEngine;

namespace VrBento
{
    public enum Tool { Lanterna, Sino, Bussola, Rede }

    /// <summary>
    /// As mãos da criança, sempre no canto da visão. A direita segura a ferramenta atual; Y troca de
    /// ferramenta e X usa (só o sininho precisa ser usado: lanterna e bússola funcionam enquanto seguradas).
    /// </summary>
    public sealed class Hands : MonoBehaviour
    {
        private static readonly Color Skin = new Color(0.95f, 0.72f, 0.55f);
        private const float BellCooldown = 3f;
        private const float NetCooldown = 0.9f;

        private readonly GameObject[] _models = new GameObject[4];
        private float _netReady;
        private Tool[] _tools = new Tool[0];
        private int _index;
        private Phase _phase;
        private Transform _head;
        private Transform _left, _right, _needle, _bell;
        private AudioSource _audio;
        private AudioClip _ring;
        private float _bellReady, _swing, _bob;

        /// <summary>Ferramenta na mão direita, se houver.</summary>
        public Tool? Current => _tools.Length > 0 ? _tools[_index] : (Tool?)null;

        /// <summary>O sininho foi tocado.</summary>
        public event Action Rang;

        public static Hands Create(Transform head)
        {
            var hands = new GameObject("Hands").AddComponent<Hands>();
            hands.transform.SetParent(head, false);
            hands._head = head;
            hands.Build();
            return hands;
        }

        /// <summary>Entrega as ferramentas do mundo (nenhuma = mãos vazias) e a fase em que a bússola aponta.</summary>
        public void Equip(Tool[] tools, Phase phase)
        {
            _tools = tools;
            _index = 0;
            _phase = phase;
            Refresh();
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        private void Build()
        {
            _left = Hand(-1f);
            _right = Hand(1f);
            _audio = gameObject.AddComponent<AudioSource>();
            _ring = SoundSynth.Bell();

            _models[(int)Tool.Lanterna] = Lantern(_right);
            _models[(int)Tool.Sino] = BellModel(_right);
            _models[(int)Tool.Bussola] = Compass(_right);
            _models[(int)Tool.Rede] = NetModel(_right);
            Refresh();
        }

        private Transform Hand(float side)
        {
            var hand = new GameObject(side < 0 ? "Left" : "Right").transform;
            hand.SetParent(transform, false);
            hand.localPosition = new Vector3(side * 0.2f, -0.22f, 0.5f);
            LowPoly.Part(PrimitiveType.Cube, hand, Vector3.zero, new Vector3(0.09f, 0.045f, 0.1f), Skin);
            LowPoly.Part(PrimitiveType.Sphere, hand, new Vector3(-side * 0.055f, 0f, -0.01f), new Vector3(0.04f, 0.04f, 0.06f), Skin);
            LowPoly.Part(PrimitiveType.Cube, hand, new Vector3(0f, -0.01f, -0.1f), new Vector3(0.06f, 0.05f, 0.12f), new Color(0.3f, 0.5f, 0.9f));
            return hand;
        }

        private GameObject Lantern(Transform hand)
        {
            var root = Holder(hand, "Lanterna");
            var body = LowPoly.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.03f, 0.04f), new Vector3(0.06f, 0.06f, 0.06f), new Color(0.35f, 0.35f, 0.4f));
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var head = LowPoly.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.03f, 0.13f), new Vector3(0.1f, 0.02f, 0.1f), new Color(0.2f, 0.2f, 0.25f));
            head.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            LowPoly.Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.03f, 0.15f), new Vector3(0.08f, 0.08f, 0.04f), new Color(1f, 0.95f, 0.5f));
            return root.gameObject;
        }

        private GameObject BellModel(Transform hand)
        {
            var root = Holder(hand, "Sino");
            _bell = new GameObject("Swing").transform;
            _bell.SetParent(root, false);
            _bell.localPosition = new Vector3(0f, 0.1f, 0.05f);
            LowPoly.Part(PrimitiveType.Sphere, _bell, Vector3.zero, Vector3.one * 0.02f, new Color(0.5f, 0.35f, 0.2f));
            LowPoly.Cone(_bell, new Vector3(0f, -0.08f, 0f), new Vector3(0.09f, 0.08f, 0.09f), new Color(1f, 0.82f, 0.15f));
            LowPoly.Part(PrimitiveType.Sphere, _bell, new Vector3(0f, -0.085f, 0f), Vector3.one * 0.025f, new Color(0.4f, 0.28f, 0.15f));
            return root.gameObject;
        }

        private GameObject Compass(Transform hand)
        {
            var root = Holder(hand, "Bussola");
            root.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            LowPoly.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.03f, 0.05f), new Vector3(0.17f, 0.012f, 0.17f), new Color(0.15f, 0.3f, 0.6f));
            LowPoly.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.04f, 0.05f), new Vector3(0.14f, 0.006f, 0.14f), Color.white);
            _needle = new GameObject("Needle").transform;
            _needle.SetParent(root, false);
            _needle.localPosition = new Vector3(0f, 0.05f, 0.05f);
            LowPoly.Part(PrimitiveType.Cube, _needle, new Vector3(0f, 0f, 0.03f), new Vector3(0.018f, 0.008f, 0.06f), new Color(0.95f, 0.15f, 0.15f));
            LowPoly.Part(PrimitiveType.Cube, _needle, new Vector3(0f, 0f, -0.03f), new Vector3(0.018f, 0.008f, 0.06f), new Color(0.2f, 0.2f, 0.3f));
            return root.gameObject;
        }

        private GameObject NetModel(Transform hand)
        {
            var root = Holder(hand, "Rede");
            var handle = LowPoly.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.03f, 0.1f), new Vector3(0.025f, 0.11f, 0.025f), new Color(0.55f, 0.35f, 0.2f));
            handle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var hoop = LowPoly.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.05f, 0.25f), new Vector3(0.2f, 0.008f, 0.2f), new Color(0.7f, 0.9f, 1f));
            hoop.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
            return root.gameObject;
        }

        private static Transform Holder(Transform hand, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(hand, false);
            root.localPosition = new Vector3(0f, 0.02f, 0.05f);
            return root;
        }

        private void Refresh()
        {
            for (var i = 0; i < _models.Length; i++)
                _models[i].SetActive(_tools.Length > 0 && (int)_tools[_index] == i);
        }

        private void Update()
        {
            if (PlayerInput.NextPressed && _tools.Length > 1)
            {
                _index = (_index + 1) % _tools.Length;
                Refresh();
            }
            if (PlayerInput.UsePressed && Current == Tool.Sino && Time.time >= _bellReady)
            {
                _bellReady = Time.time + BellCooldown;
                _swing = 1f;
                _audio.PlayOneShot(_ring, 0.8f);
                Rang?.Invoke();
            }

            if (PlayerInput.UsePressed && Current == Tool.Rede && Time.time >= _netReady)
            {
                _netReady = Time.time + NetCooldown;
                CaptureNet.Throw(_head.position + _head.forward * 0.6f + Vector3.down * 0.15f, _head.forward);
            }

            // As mãos balançam um pouco ao andar.
            var walking = PlayerInput.Move.sqrMagnitude > 0.04f;
            _bob += Time.deltaTime * (walking ? (PlayerInput.Run ? 11f : 7f) : 1.5f);
            var amount = walking ? 0.012f : 0.003f;
            _left.localPosition = new Vector3(-0.2f, -0.22f + Mathf.Sin(_bob) * amount, 0.5f);
            _right.localPosition = new Vector3(0.2f, -0.22f + Mathf.Sin(_bob + 1.5f) * amount, 0.5f);

            if (_swing > 0f)
            {
                _swing = Mathf.Max(0f, _swing - Time.deltaTime * 0.6f);
                _bell.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 25f) * 35f * _swing);
            }

            if (Current == Tool.Bussola && _phase != null) PointNeedle();
        }

        private void PointNeedle()
        {
            var nearest = Vector3.zero;
            var best = float.MaxValue;
            foreach (var target in _phase.Targets)
            {
                var flat = target.position - _head.position;
                flat.y = 0f;
                if (flat.sqrMagnitude >= best) continue;
                best = flat.sqrMagnitude;
                nearest = flat;
            }
            if (best == float.MaxValue) return;
            var forward = _head.forward;
            forward.y = 0f;
            _needle.localRotation = Quaternion.Euler(0f, Vector3.SignedAngle(forward, nearest, Vector3.up), 0f);
        }
    }
}
