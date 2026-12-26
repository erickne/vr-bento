using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Base dos filmes de capítulo: o herói e o Bipe lado a lado perto da nave, olhando o caminho, e as câmeras de
    /// sempre (os dois, close de quem fala, por cima do ombro). Cada capítulo só diz o que muda.
    /// </summary>
    public abstract class ChapterFilm : FilmScript
    {
        /// <summary>Close do Bipe: a câmera fica a isto do rosto (m).</summary>
        protected const float CloseBipeM = 1.9f;
        /// <summary>Close do herói (m).</summary>
        protected const float CloseHeroM = 1.75f;
        /// <summary>Do pivô do Bipe ao rosto (m).</summary>
        protected const float BipeFaceUpM = 0.3f;
        /// <summary>Quanto a câmera dos dois prefere ficar do lado do caminho (o resto é o fundo aberto atrás deles).</summary>
        protected const float FacingWeight = 30f;

        /// <summary>Onde o herói fica (no chão).</summary>
        protected Vector3 HeroAt;
        /// <summary>Onde o Bipe voa parado.</summary>
        protected Vector3 BipeAt;
        /// <summary>Para onde os dois olham (o caminho da fase, no chão).</summary>
        protected Vector3 Ahead;
        /// <summary>A direita de quem olha para Ahead.</summary>
        protected Vector3 Right;
        /// <summary>De que lado a câmera dos dois fica (direção do par para a lente).</summary>
        protected Vector3 CamDir;
        /// <summary>A engrenagem mais perto (o caminho).</summary>
        protected Vector3 GearAt;

        /// <summary>O meio do par, na altura do peito.</summary>
        protected Vector3 Pair => Vector3.Lerp(HeroAt, BipeAt - Vector3.up * 0.75f, 0.5f) + Vector3.up * 0.7f;
        /// <summary>O rosto do Bipe agora.</summary>
        protected Vector3 BipeFace => (Film.Bipe != null ? Film.Bipe.transform.position : BipeAt) + Vector3.up * BipeFaceUpM;
        /// <summary>A cabeça do herói agora.</summary>
        protected Vector3 HeroHead
        {
            get
            {
                var avatar = Film.Avatar();
                return avatar != null && avatar.HeadAnchor != null ? avatar.HeadAnchor.position : Film.Game.Player.Body.position + Vector3.up * 0.95f;
            }
        }

        /// <summary>Põe o par onde a criança estava, olhando para a engrenagem mais perto (ou para longe da nave).</summary>
        protected void StagePair(Vector3? heroAt = null, Vector3? ahead = null)
        {
            HeroAt = Film.Ground(heroAt ?? Film.Spawn);
            var away = FilmKit.Flat(HeroAt - Film.ShipCenter, Quaternion.Euler(0f, Film.SpawnYaw, 0f) * Vector3.forward);
            GearAt = Film.NearestGear(HeroAt, HeroAt + away * 12f);
            Ahead = ahead ?? FilmKit.Flat(GearAt - HeroAt, away);
            Right = Vector3.Cross(Vector3.up, Ahead);
            BipeAt = Film.Ground(HeroAt + Right * 0.95f + Ahead * 0.25f) + Vector3.up * 0.8f;
            CamDir = Film.SkyDir(Pair, Right, 4f, Ahead, true, FacingWeight);   // pouco peso: o fundo aberto (céu) manda mais que o caminho
            PlacePair(Ahead);
        }

        /// <summary>Os dois no lugar, olhando para a direção dada.</summary>
        protected void PlacePair(Vector3 look)
        {
            Film.PlaceHero(HeroAt, HeroAt + look);
            Film.StageBipe(BipeAt, BipeAt + look * 3f);
        }

        /// <summary>Os dois de frente para a câmera, do longe (u=0) ao perto (u=1).</summary>
        protected void TwoShot(float k, float far = 4.2f, float near = 3.4f, float up = 0.35f)
        {
            var mid = Pair;
            var want = mid + CamDir * Mathf.Lerp(far, near, FilmKit.Ease(k)) + Vector3.up * up;
            Film.Aim(mid, want, mid + Vector3.up * 0.05f);
        }

        /// <summary>Close do Bipe, do lado da câmera dos dois (side: para que lado da tela o rosto fica).</summary>
        protected void CloseBipe(float k, float side = 0.35f)
        {
            var face = BipeFace;
            var across = Vector3.Cross(Vector3.up, CamDir);
            var want = face + CamDir * Mathf.Lerp(CloseBipeM + 0.2f, CloseBipeM, FilmKit.Ease(k)) + across * side + Vector3.up * 0.08f;
            Film.Aim(face, want, face - Vector3.up * 0.05f);
        }

        /// <summary>Close do herói, do lado da câmera dos dois.</summary>
        protected void CloseHero(float k, float side = -0.35f)
        {
            var head = HeroHead;
            var across = Vector3.Cross(Vector3.up, CamDir);
            var want = head + CamDir * Mathf.Lerp(CloseHeroM + 0.2f, CloseHeroM, FilmKit.Ease(k)) + across * side + Vector3.up * 0.05f;
            Film.Aim(head, want, head - Vector3.up * 0.12f);
        }

        /// <summary>Por trás dos dois, olhando para target (o que eles veem).</summary>
        protected void Over(Vector3 target, float k, float back = 2.6f, float up = 1.3f, float rise = 0f)
        {
            var mid = Pair;
            var dir = FilmKit.Flat(target - mid, Ahead);
            var side = Vector3.Cross(Vector3.up, dir);
            var want = mid - dir * (back + rise * FilmKit.Ease(k)) + side * 0.9f + Vector3.up * (up + rise * 0.8f * FilmKit.Ease(k));
            var look = Vector3.Lerp(mid + dir * 3f, target, 0.6f);
            Film.Aim(mid + Vector3.up * 0.3f, want, look);
        }

        /// <summary>Conversa: close de quem fala (o Bipe ou o herói), senão os dois.</summary>
        protected void Converse(float u, float len)
        {
            var who = Film.Voice.Speaker;
            if (who == Narration.Bipe) CloseBipe(u / Mathf.Max(0.1f, len));
            else if (who == Narration.Hero) CloseHero(u / Mathf.Max(0.1f, len));
            else TwoShot(u / Mathf.Max(0.1f, len));
        }

        /// <summary>Os dois olham para point (o herói vira a cabeça, o Bipe vira o corpo).</summary>
        protected void LookAt(Vector3 point)
        {
            var avatar = Film.Avatar();
            if (avatar != null) avatar.Glance(point, 0.6f);
            if (Film.Bipe != null) Film.Bipe.Stage(Film.Bipe.transform.position, point);
        }

        /// <summary>O herói vira o corpo para point (sem sair do lugar).</summary>
        protected void HeroFace(Vector3 point) => Film.PlaceHero(Film.Game.Player.Body.position, point);

        /// <summary>A fração da fala (index) da tomada que já foi dita, de 0 a 1 (sem a fala: pela tomada).</summary>
        protected float Said(int shot, float u, int index = 0)
        {
            var a = Film.LineAt(shot, index);
            var b = Film.LineEnd(shot, index);
            if (a < 0f || b <= a) return Mathf.Clamp01(u / Mathf.Max(0.1f, Film.ShotLength(shot)));
            return Mathf.Clamp01((u - a) / (b - a));
        }

        /// <summary>Uma árvore do pacote, grande, no chão de at.</summary>
        protected Transform Tree(string model, Vector3 at, float scale, float yaw)
        {
            var holder = FilmKit.Child("Tree", Film.Root, Film.Ground(at), true);
            Art.Model(model, holder, Vector3.zero, scale, yaw);
            return holder;
        }

        /// <summary>Uma direção do herói com chão livre por pelo menos needM, a mais perto de want.</summary>
        protected Vector3 OpenDir(Vector3 from, Vector3 want, float needM)
        {
            var best = want;
            var bestScore = float.MinValue;
            for (var i = 0; i < 16; i++)
            {
                var d = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                var room = Film.Reach(from + Vector3.up * 1.2f, d, needM + 2f, true);
                var score = (room >= needM ? 50f : room * 3f) + Vector3.Dot(d, want) * 20f;
                if (score > bestScore) { bestScore = score; best = d; }
            }
            return best;
        }
    }
}
