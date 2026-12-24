using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// O robô da outra criança: um PlayerAvatar sem motor e sem colisor, que desliza entre as poses que chegam.
    /// Não é o Game.Player, então nenhuma mecânica o enxerga: ele não pega, não aperta e não é pego.
    /// </summary>
    public sealed class RemotePlayer : MonoBehaviour
    {
        /// <summary>Quanto da distância até a pose nova anda por segundo (suaviza os 15 envios por segundo).</summary>
        private const float FollowRate = 12f;
        private const float TurnRate = 12f;
        /// <summary>Mais longe que isso é teleporte ou respawn: pula direto.</summary>
        private const float SnapDistanceM = 6f;

        private Vector3 _target;
        private float _targetYaw;
        private bool _hasPose;
        private bool _grounded = true;

        /// <summary>O boneco (para cor e personagem).</summary>
        public PlayerAvatar Avatar { get; private set; }
        /// <summary>Última pose recebida.</summary>
        public Vector3 Target => _target;
        /// <summary>Verdadeiro com o robô na cena.</summary>
        public bool Shown => gameObject.activeSelf;

        /// <summary>Cria o robô escondido, como filho de parent.</summary>
        public static RemotePlayer Create(Transform parent)
        {
            var go = new GameObject("Friend");
            go.transform.SetParent(parent, false);
            var friend = go.AddComponent<RemotePlayer>();
            friend.Avatar = PlayerAvatar.Create(go.transform);
            // Art.Part já tira os colisores; isto garante para qualquer peça que venha a ter um.
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) { c.enabled = false; Destroy(c); }
            go.SetActive(false);
            return friend;
        }

        /// <summary>Veste o robô com o personagem do perfil do amigo (vem no Hello).</summary>
        public void Dress(string story, int slot)
        {
            var character = CharacterRoster.ForSlot(story, slot);
            if (character.InGame) Avatar.SetCharacter(character);
            // Os robôs de sempre usam a cor do pedestal do perfil, para as duas crianças não ficarem iguais.
            else Avatar.SetBodyColors(character.Main, character.Accent);
        }

        /// <summary>Chegou uma pose nova.</summary>
        public void SetPose(Vector3 position, float yaw, bool grounded)
        {
            _target = position;
            _targetYaw = yaw;
            if (!_hasPose || (transform.position - position).sqrMagnitude > SnapDistanceM * SnapDistanceM)
            {
                transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            }
            _hasPose = true;
            if (grounded != _grounded)
            {
                if (grounded) Avatar.OnLand(); else Avatar.OnJump();
                _grounded = grounded;
            }
        }

        /// <summary>Mostra ou esconde (o amigo em outra fase ou desconectado some).</summary>
        public void Show(bool on)
        {
            if (!on) _hasPose = false;
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
        }

        private void Update()
        {
            if (!_hasPose) return;
            var k = 1f - Mathf.Exp(-FollowRate * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, _target, k);
            var turn = 1f - Mathf.Exp(-TurnRate * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _targetYaw, 0f), turn);
        }
    }
}
