using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os mostruários girando da lojinha: cada item visível gira devagar num pedestal fora do nível e é fotografado por UMA câmera
    /// e UMA textura com serrilhado (<see cref="PreviewShot"/>); a foto de cada quadrinho é uma textura simples, sem serrilhado
    /// (a memória não cresce com o serrilhado vezes os quadrinhos). Só os quadrinhos da página mostrada existem.
    /// </summary>
    internal sealed class ShopPreviews
    {
        private const float PhotoY = -540f;               // longe do nível
        private const float SpacingM = 9f;                // um pedestal a cada tanto, para uma foto não ver o vizinho
        private const float DistanceM = 3f;
        private const float PitchDeg = 12f;               // a câmera olha um pouco de cima: dá volume
        private const float SpinDegPerSec = 36f;          // uma volta em 10 s: devagar
        private const float Fill = 0.78f;                 // o item ocupa isto da altura do quadrinho (com o preço embaixo)
        private const float MinOrtho = 0.12f;
        private const float RadiusWeight = 0.7f;          // quanto da largura girando conta no enquadramento (a ponta passa rápido)
        private const float BodyOrtho = 0.4f, BodyFocusY = 0.464f;    // do peito para cima: a cor do corpo aparece grande
        private const float LiftFraction = 0.1f;          // o item sobe um tico: embaixo fica o preço
        private const int RendersPerFrame = 3;            // fotos por quadro, em rodízio: gira a ~15 quadros/s sem pesar

        private sealed class Entry
        {
            public GameObject Root;
            public Transform Pivot;
            public RenderTexture Texture;
            public float Ortho, FocusY, Phase;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly Camera _camera;
        private readonly RenderTexture _shared;
        private readonly int _texels;
        private int _next, _serial;                        // _serial: cada pedestal tem um lugar novo (não repete depois que um sai)

        public ShopPreviews(int texels)
        {
            _texels = texels;
            var go = new GameObject("ShopPreviewCamera");
            _camera = go.AddComponent<Camera>();
            _camera.enabled = false;                       // só Render()
            PreviewShot.Setup(_camera, 1f, 0.1f, DistanceM + 3f);
            _shared = PreviewShot.Create("ShopShared", texels, texels);
        }

        /// <summary>Quantos pedestais existem agora.</summary>
        public int Count => _entries.Count;
        /// <summary>Texels de lado de cada foto.</summary>
        public int Texels => _texels;
        /// <summary>Bytes aproximados em placa de vídeo: a foto com serrilhado, mais uma foto simples por quadrinho.</summary>
        public long ApproxBytes => (long)_texels * _texels * 4 * (_shared.antiAliasing * 2 + 1) + (long)_entries.Count * _texels * _texels * 4;

        /// <summary>Monta o pedestal do item, enquadra para ele encher o quadrinho e devolve a foto (já com o primeiro quadro).</summary>
        public RenderTexture Add(Cosmetic item)
        {
            var index = _serial++;
            var root = new GameObject("ShopStand_" + item.Id);
            root.transform.position = new Vector3(40f + index * SpacingM, PhotoY, 0f);
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);
            var model = new GameObject("Model").transform;
            model.SetParent(pivot, false);
            if (item.Slot == CosmeticSlot.Body)
            {
                var avatar = PlayerAvatar.Create(model);
                avatar.SetBodyColors(item.Main, item.Accent);
            }
            else item.Build?.Invoke(model);

            // Centro do item e o quanto ele se afasta do eixo: ele gira em volta do próprio meio, sem sair do quadro.
            var renderers = model.GetComponentsInChildren<Renderer>();
            var any = false; var bounds = new Bounds();
            foreach (var r in renderers) { if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds); }
            if (!any) bounds = new Bounds(root.transform.position, Vector3.one * 0.3f);
            var c = bounds.center;
            model.localPosition = new Vector3(root.transform.position.x - c.x, 0f, root.transform.position.z - c.z);
            var radius = 0f;
            foreach (var r in renderers)
            {
                var b = r.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    radius = Mathf.Max(radius, new Vector2(corner.x - c.x, corner.z - c.z).magnitude);
                }
            }
            var ortho = Mathf.Max(MinOrtho, Mathf.Max(bounds.extents.y, radius * RadiusWeight) / Fill);
            var entry = new Entry
            {
                Root = root, Pivot = pivot, Ortho = ortho,
                FocusY = c.y - root.transform.position.y - ortho * LiftFraction,
                Phase = index * 37f,
            };
            if (item.Slot == CosmeticSlot.Body)
            {
                entry.Ortho = BodyOrtho;
                entry.FocusY = BodyFocusY - BodyOrtho * LiftFraction;
                model.localPosition = new Vector3(0f, 0f, 0f);
            }
            pivot.localRotation = Quaternion.Euler(0f, entry.Phase, 0f);
            entry.Texture = new RenderTexture(_texels, _texels, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "ShopTile_" + item.Id, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false,
            };
            entry.Texture.Create();
            _entries.Add(entry);
            Shoot(entry);
            return entry.Texture;
        }

        /// <summary>Tira um pedestal (a peça saiu da tela): solta a foto e o item. Aceita a foto que o Add devolveu.</summary>
        public void Remove(RenderTexture texture)
        {
            if (texture == null) return;
            var at = _entries.FindIndex(e => e.Texture == texture);
            if (at < 0) return;
            var e = _entries[at];
            e.Root.SetActive(false);
            Object.Destroy(e.Root);
            PreviewShot.Release(e.Texture);
            _entries.RemoveAt(at);
            if (_next >= _entries.Count) _next = 0;
        }

        /// <summary>Gira todos os pedestais e refaz algumas fotos (em rodízio).</summary>
        public void Tick(float dt)
        {
            if (_entries.Count == 0) return;
            foreach (var e in _entries) e.Pivot.Rotate(0f, SpinDegPerSec * dt, 0f, Space.Self);
            for (var i = 0; i < Mathf.Min(RendersPerFrame, _entries.Count); i++)
            {
                _next = (_next + 1) % _entries.Count;
                Shoot(_entries[_next]);
            }
        }

        private void Shoot(Entry e)
        {
            var focus = e.Root.transform.position + new Vector3(0f, e.FocusY, 0f);
            _camera.orthographicSize = e.Ortho;
            _camera.transform.position = focus + Quaternion.Euler(-PitchDeg, 0f, 0f) * new Vector3(0f, 0f, DistanceM);
            _camera.transform.rotation = Quaternion.LookRotation(focus - _camera.transform.position, Vector3.up);
            PreviewShot.Render(_camera, _shared, PreviewShot.OutlinePx(_texels));
            Graphics.Blit(_shared, e.Texture);
        }

        /// <summary>Desmonta os pedestais e solta as texturas (a página mudou ou a lojinha fechou).</summary>
        public void Clear()
        {
            foreach (var e in _entries)
            {
                e.Root.SetActive(false);
                Object.Destroy(e.Root);
                PreviewShot.Release(e.Texture);
            }
            _entries.Clear();
            _next = 0;
        }

        /// <summary>Solta tudo, inclusive a câmera.</summary>
        public void Dispose()
        {
            Clear();
            PreviewShot.Release(_shared);
            if (_camera != null) Object.Destroy(_camera.gameObject);
        }
    }
}
