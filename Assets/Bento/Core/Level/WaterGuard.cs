using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Água é perigo (cartão 95): se os pés da criança afundam numa célula de água ('~'), ela espirra, afunda um
    /// pouquinho e volta ao último ponto seguro (Player.Respawn, que tira um coração). Folhas, jangadas e pontes ficam
    /// acima da superfície, então quem está em cima delas não conta. Líquido que brilha (lava do tema) fica de fora.
    /// </summary>
    public sealed class WaterGuard : MonoBehaviour
    {
        /// <summary>Quanto os pés precisam passar abaixo da superfície para contar como "caiu na água", em metros.</summary>
        public const float SinkTrigger = 0.15f;
        /// <summary>Tempo do afundar antes do respawn, em segundos.</summary>
        public const float SinkSeconds = 0.55f;
        /// <summary>Quanto o robô afunda nesse tempo, em metros.</summary>
        public const float SinkMeters = 1.1f;
        /// <summary>Pedaços de água do espirro.</summary>
        private const int SplashPieces = 18;
        /// <summary>Velocidade do espirro, em m/s.</summary>
        private const float SplashSpeed = 3.6f;
        /// <summary>Volume do "tchibum".</summary>
        private const float SplashVolume = 1f;

        private static readonly Color SplashColor = new Color(0.82f, 0.93f, 1f);

        private GameContext _game;
        private LevelDef _def;
        private Vector3 _fallback;
        private float _sinkLeft = -1f;
        private bool _wasFrozen, _wasHeld;

        /// <summary>Quantas vezes a água já mandou a criança de volta (os testes contam).</summary>
        public int Splashes { get; private set; }
        /// <summary>Verdadeiro durante o afundar.</summary>
        public bool Sinking => _sinkLeft >= 0f;

        /// <summary>fallback é o começo da fase: vale se o ponto seguro guardado cair dentro da água.</summary>
        public void Init(GameContext game, LevelDef def, Vector3 fallback)
        {
            _game = game;
            _def = def;
            _fallback = fallback;
        }

        /// <summary>Este nível tem água que derruba (tem '~' e o líquido do tema não é lava)?</summary>
        public static bool Deadly(LevelDef def)
        {
            if (def == null || LevelTheme.For(def.theme).WaterGlow > 0.5f) return false;
            foreach (var row in def.height) if (row.IndexOf('~') >= 0) return true;
            return false;
        }

        /// <summary>O ponto (mundo, relativo à raiz do nível na origem) está sobre uma célula de água?</summary>
        public static bool OverWater(LevelDef def, Vector3 at)
        {
            var column = Mathf.RoundToInt(at.x / def.cell + (def.Columns - 1) * 0.5f);
            var row = Mathf.RoundToInt((def.Rows - 1) * 0.5f - at.z / def.cell);
            return def.IsWater(row, column);
        }

        /// <summary>Os pés estão dentro da água (sobre célula '~' e abaixo da superfície)?</summary>
        public static bool FeetInWater(LevelDef def, Vector3 feet) =>
            feet.y < TerrainMesher.WaterSurfaceY - SinkTrigger && OverWater(def, feet);

        private void Update()
        {
            var player = _game?.Player;
            if (player == null || player.Body == null || _def == null) return;
            var feet = transform.InverseTransformPoint(player.Body.position);
            if (Sinking) { Sink(player); return; }
            if (player.Held || !FeetInWater(_def, feet)) return;
            Splash(player);
        }

        private void Splash(IPlayer player)
        {
            Splashes++;
            var at = player.Body.position;
            var surface = transform.TransformPoint(new Vector3(0f, TerrainMesher.WaterSurfaceY, 0f)).y;
            var top = new Vector3(at.x, surface + 0.05f, at.z);
            _game.Audio.Play(Cue.Splash, top, SplashVolume);
            Burst.Play(transform, top, SplashColor, SplashPieces, SplashSpeed, 0.7f, 0.16f, 9f);
            Burst.Play(transform, top, SplashColor, 10, SplashSpeed * 0.6f, 0.9f, 0.22f, 0f, true); // anel na superfície
            _wasFrozen = player.Frozen;
            _wasHeld = player.Held;
            player.Frozen = true;
            player.Held = true; // sem gravidade nem andar: o guarda desce o corpo
            _sinkLeft = SinkSeconds;
        }

        private void Sink(IPlayer player)
        {
            var dt = Time.deltaTime;
            _sinkLeft -= dt;
            player.Body.position += Vector3.down * (SinkMeters / SinkSeconds) * dt;
            if (_sinkLeft >= 0f) return;
            Release(player);
            // Ponto seguro dentro da água (save antigo, fase mudada): o começo da fase.
            if (OverWater(_def, transform.InverseTransformPoint(player.RespawnPoint))) player.RespawnPoint = _fallback;
            player.Respawn();
        }

        private void Release(IPlayer player)
        {
            _sinkLeft = -1f;
            player.Frozen = _wasFrozen;
            player.Held = _wasHeld;
        }

        private void OnDestroy()
        {
            if (Sinking && _game?.Player != null) Release(_game.Player);
        }
    }
}
