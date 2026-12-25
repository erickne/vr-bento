using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Terreno novo de uma fase (cartão 96), na raiz dela: troca a malha de desenho do chão, das laterais e do paredão
    /// da borda pelas arredondadas e de rocha, conforme o nível do gráfico. No nível Off devolve tudo ao que era.
    /// A água (cartão 95) acompanha: a faixa da margem segue a beirada nova e a parede do abismo vira rocha.
    /// Colisores não mudam nunca: continuam nas malhas de antes.
    /// </summary>
    public sealed class Terreno : MonoBehaviour
    {
        /// <summary>Variável de ambiente: 0 deixa o terreno de antes mesmo com o gráfico novo (fotos de comparação).</summary>
        public const string EnvName = "BENTO_TERRENO";
        /// <summary>Nível mínimo do gráfico para as miudezas (tufos, pedrinhas, montinhos): são as primeiras a sair.</summary>
        public const Grafico.Level DetailFrom = Grafico.Level.Medio;

        private static readonly int FlagId = Shader.PropertyToID("_VrFxTerreno");

        // Configuração do aparelho (como Grafico.Tier), não estado de partida.
        private static bool _off;
        // Qual fase manda no global do shader agora (a anterior só é destruída no fim do quadro).
        private static Terreno _current;
        /// <summary>Verdadeiro deixa o terreno de antes em qualquer nível do gráfico.</summary>
        public static bool Off { get => _off; set => _off = value; }

        private GameContext _game;
        private LevelDef _def;
        private MeshFilter _tops, _sides, _border, _water;
        private MeshRenderer _sidesRenderer, _borderRenderer, _wallRocks, _detail, _abyssWalls;
        private Mesh _oldTops, _oldSides, _oldBorder, _newTops, _newSides, _newBorder, _detailMesh, _oldWater, _newWater;
        private Material _oldSidesMaterial, _oldBorderMaterial, _oldAbyssMaterial;
        private bool _built, _on, _detailOn, _started;

        /// <summary>O terreno novo está desenhado agora.</summary>
        public bool On => _on;
        /// <summary>As miudezas estão desenhadas agora.</summary>
        public bool DetailOn => _detailOn;
        /// <summary>Triângulos de desenho do terreno de antes (tampos, laterais, borda e pedras de parede).</summary>
        public int OldTriangles { get; private set; }
        /// <summary>Triângulos de desenho do terreno novo, com as miudezas (0 antes de montar).</summary>
        public int NewTriangles { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            _off = System.Environment.GetEnvironmentVariable(EnvName) == "0";
            Shader.SetGlobalFloat(FlagId, 0f);
        }

        /// <summary>Liga o terreno novo na fase recém-montada. O componente mora na raiz da fase e some com ela.</summary>
        public static Terreno Apply(GameContext game, LevelDef def, Transform root)
        {
            if (root == null || def == null) return null;
            var terreno = root.gameObject.AddComponent<Terreno>();
            terreno._game = game;
            terreno._def = def;
            terreno.Grab(root);
            _current = terreno;
            terreno.Tick();
            return terreno;
        }

        // Guarda as peças de antes (filhos diretos da raiz e as pedras de parede do cenário).
        private void Grab(Transform root)
        {
            foreach (Transform child in root)
            {
                if (child.name == "Tops") _tops = child.GetComponent<MeshFilter>();
                else if (child.name == "Sides") { _sides = child.GetComponent<MeshFilter>(); _sidesRenderer = child.GetComponent<MeshRenderer>(); }
                else if (child.name == "Border") { _border = child.GetComponent<MeshFilter>(); _borderRenderer = child.GetComponent<MeshRenderer>(); }
                // Água de verdade (a da lava fica com a malha antiga, que não tem faixa na terra).
                else if (child.name == "Water" && child.GetComponent<WaterMirror>() != null) _water = child.GetComponent<MeshFilter>();
                else if (child.name == "AbyssWalls") _abyssWalls = child.GetComponent<MeshRenderer>();
            }
            if (_water != null) _oldWater = _water.sharedMesh;
            if (_abyssWalls != null) _oldAbyssMaterial = _abyssWalls.sharedMaterial;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh != null && filter.sharedMesh.name == "WallRocks") _wallRocks = filter.GetComponent<MeshRenderer>();
            if (_tops != null) _oldTops = _tops.sharedMesh;
            if (_sides != null) { _oldSides = _sides.sharedMesh; _oldSidesMaterial = _sidesRenderer.sharedMaterial; }
            if (_border != null) { _oldBorder = _border.sharedMesh; _oldBorderMaterial = _borderRenderer.sharedMaterial; }
            OldTriangles = Count(_oldTops) + Count(_oldSides) + Count(_oldBorder) + (_wallRocks != null ? Count(_wallRocks.GetComponent<MeshFilter>().sharedMesh) : 0);
        }

        private static int Count(Mesh mesh) => mesh == null ? 0 : (int)(mesh.GetIndexCount(0) / 3);

        private void Update() => Tick();

        /// <summary>Põe em uso o que o nível do gráfico pede agora. Sem mudança, não faz nada (nem aloca).</summary>
        public void Tick()
        {
            if (_tops == null || _current != this) return;
            var level = Grafico.Effective(_game);
            var on = !_off && level > Grafico.Level.Off;
            var detail = on && level >= DetailFrom;
            if (_started && on == _on && detail == _detailOn) return;
            _started = true;
            if (on && !_built) BuildNew();
            _on = on;
            _detailOn = detail;
            _tops.sharedMesh = on ? _newTops : _oldTops;
            if (_sides != null)
            {
                _sides.sharedMesh = on ? _newSides : _oldSides;
                _sidesRenderer.sharedMaterial = on ? TerrenoRock.Material(_def.theme) : _oldSidesMaterial;
            }
            if (_border != null)
            {
                _border.sharedMesh = on ? _newBorder : _oldBorder;
                _borderRenderer.sharedMaterial = on ? TerrenoRock.Material(_def.theme) : _oldBorderMaterial;
            }
            if (_water != null) _water.sharedMesh = on ? _newWater : _oldWater;
            if (_abyssWalls != null) _abyssWalls.sharedMaterial = on ? TerrenoRock.Material(_def.theme) : _oldAbyssMaterial;
            // As pedras coladas na parede saem: a parede nova já é de rocha.
            if (_wallRocks != null) _wallRocks.enabled = !on;
            if (_detail != null) _detail.enabled = detail;
            Shader.SetGlobalFloat(FlagId, on ? 1f : 0f);
        }

        private void BuildNew()
        {
            _built = true;
            var meshes = TerrenoMesher.Build(_def);
            _newTops = meshes[0];
            _newSides = meshes[1];
            if (_border != null) _newBorder = TerrenoBorder.Build(_def, _def.theme);
            if (_water != null) _newWater = WaterMesher.Build(_def, true);
            _detailMesh = TerrenoDetail.Build(_def);
            if (_detailMesh != null)
            {
                var go = new GameObject("TerrenoDetail", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = _detailMesh;
                _detail = go.GetComponent<MeshRenderer>();
                _detail.sharedMaterial = Art.Ground(_def.theme);
                _detail.shadowCastingMode = ShadowCastingMode.Off;
                _detail.enabled = false;
            }
            NewTriangles = Count(_newTops) + Count(_newSides) + Count(_newBorder) + Count(_detailMesh);
        }

        private void OnDestroy()
        {
            if (_newTops != null) Destroy(_newTops);
            if (_newSides != null) Destroy(_newSides);
            if (_newBorder != null) Destroy(_newBorder);
            if (_detailMesh != null) Destroy(_detailMesh);
            if (_newWater != null) Destroy(_newWater);
            if (_current != this) return;
            _current = null;
            Shader.SetGlobalFloat(FlagId, 0f);
        }
    }
}
