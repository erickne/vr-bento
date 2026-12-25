using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 108: o solver da câmera das cenas (nota, tampa, primeiro plano, grupo, nunca pior que o autor).</summary>
    public class Cenas108SolverTests
    {
        private const float Fov = 60f;

        private static CutsceneShotSolver.Request Ask(Vector3 cam, float aspect = 4f / 3f)
        {
            var subject = new Bounds(new Vector3(0f, 0.8f, 0f), new Vector3(1f, 1.6f, 1f));
            var q = new CutsceneShotSolver.Request
            {
                Subject = subject,
                Authored = CutsceneCamera.Aim(cam, subject.center),
                FovDeg = Fov,
                Aspect = aspect,
                Bar = CutsceneFrame.BarFraction,
                LineFrom = new Vector3(0f, 0f, -8f),
                LineTo = subject.center,
            };
            q.Members.Add(subject);
            return q;
        }

        // A câmera do autor a uma distância boa (alvo em ~45% da altura útil).
        private static Vector3 GoodCam()
        {
            var solver = new CutsceneShotSolver();
            var q = Ask(new Vector3(0f, 1.6f, -5f));
            var d = solver.FitDistance(q, 180f, 8f, 5f);
            return CutsceneShotSolver.PoseOf(new CutsceneShotSolver.Spot { Yaw = 180f, Elevation = 8f, Distance = d }, q.Subject.center).position;
        }

        private static bool Clear(CutsceneShotSolver.Request q, Vector3 cam, Bounds wall)
        {
            var dir = cam - q.Subject.center;
            return !wall.IntersectRay(new Ray(q.Subject.center, dir.normalized), out var at) || at > dir.magnitude;
        }

        [Test]
        public void ScreenRectOfACenteredBoxIsCenteredAndShrinksWithDistance()
        {
            var box = new Bounds(Vector3.zero, Vector3.one);
            var near = CutsceneShotSolver.ScreenRect(CutsceneCamera.Aim(new Vector3(0f, 0f, -4f), Vector3.zero), box, Fov, 1f, out _, out _);
            var far = CutsceneShotSolver.ScreenRect(CutsceneCamera.Aim(new Vector3(0f, 0f, -8f), Vector3.zero), box, Fov, 1f, out _, out _);
            Assert.AreEqual(0f, near.center.x, 1e-3f);
            Assert.AreEqual(0f, near.center.y, 1e-3f);
            Assert.Greater(near.height, far.height * 1.7f);
        }

        [Test]
        public void SpotAndPoseRoundTrip()
        {
            var center = new Vector3(1f, 2f, 3f);
            var s = new CutsceneShotSolver.Spot { Yaw = 40f, Elevation = 15f, Distance = 6f };
            var back = CutsceneShotSolver.SpotOf(CutsceneShotSolver.PoseOf(s, center).position, center);
            Assert.AreEqual(40f, back.Yaw, 0.01f);
            Assert.AreEqual(15f, back.Elevation, 0.01f);
            Assert.AreEqual(6f, back.Distance, 0.01f);
        }

        [Test]
        public void KeepsTheAuthorWhenNothingIsInTheWay()
        {
            var solver = new CutsceneShotSolver();
            var r = solver.Solve(Ask(GoodCam()));
            Assert.IsTrue(r.KeptAuthored);
        }

        [Test]
        public void NeverWorseThanTheAuthor()
        {
            var solver = new CutsceneShotSolver();
            var q = Ask(new Vector3(0f, 1.5f, -20f));   // longe: alvo pequeno
            solver.Pieces.Add(new CutsceneShotSolver.Piece { Box = new Bounds(new Vector3(3f, 2f, -3f), new Vector3(1f, 4f, 1f)), Kind = CutsceneShotSolver.Kind.Decor });
            var r = solver.Solve(q);
            Assert.LessOrEqual(r.Cost, r.AuthoredCost + 1e-4f);
            Assert.IsFalse(r.KeptAuthored, "longe demais: deveria chegar perto");
        }

        [Test]
        public void WalksAroundAPillarBetweenCameraAndSubject()
        {
            var solver = new CutsceneShotSolver();
            var cam = GoodCam();
            var q = Ask(cam);
            var pillar = new Bounds(Vector3.Lerp(q.Subject.center, cam, 0.5f), new Vector3(1.2f, 6f, 1.2f));
            solver.SolidBetween = (a, b) => { var d = b - a; return pillar.IntersectRay(new Ray(a, d.normalized), out var t) && t < d.magnitude; };
            var r = solver.Solve(q);
            Assert.IsFalse(r.KeptAuthored);
            Assert.IsTrue(Clear(q, CutsceneShotSolver.PoseOf(r.Spot, q.Subject.center).position, pillar));
        }

        [Test]
        public void AvoidsABigThingRightInFrontOfTheLens()
        {
            var solver = new CutsceneShotSolver();
            var cam = GoodCam();
            var q = Ask(cam);
            // Um javali grande ao lado da linha, colado na lente: não tampa o alvo, mas enche o canto da tela.
            var boar = new Bounds(Vector3.Lerp(cam, q.Subject.center, 0.2f) + new Vector3(0.9f, 0f, 0f), new Vector3(1.2f, 1.2f, 1.2f));
            solver.Pieces.Add(new CutsceneShotSolver.Piece { Box = boar, Kind = CutsceneShotSolver.Kind.Actor });
            var authoredCover = CutsceneShotSolver.Coverage(CutsceneShotSolver.ScreenRect(q.Authored, boar, Fov, q.Aspect, out _, out _));
            Assert.Greater(authoredCover, 0.06f);
            var r = solver.Solve(q);
            Assert.IsFalse(r.KeptAuthored);
            var pose = CutsceneShotSolver.PoseOf(r.Spot, q.Subject.center);
            CutsceneShotSolver.ScreenRect(pose, q.Subject, Fov, q.Aspect, out var subjectNear, out var subjectMid);
            var rect = CutsceneShotSolver.ScreenRect(pose, boar, Fov, q.Aspect, out var near, out var mid);
            Assert.IsTrue(mid >= subjectMid || CutsceneShotSolver.Coverage(rect) <= 0.06f);
        }

        [Test]
        public void RejectsACameraInsideSomething()
        {
            var solver = new CutsceneShotSolver { BadCamera = p => p.z < -1f };   // tudo atrás do alvo é morro
            var q = Ask(GoodCam());
            var r = solver.Solve(q);
            Assert.GreaterOrEqual(CutsceneShotSolver.PoseOf(r.Spot, q.Subject.center).position.z, -1f);
        }

        [Test]
        public void GroupFillsMostOfTheWidthOnTheIpad()
        {
            var solver = new CutsceneShotSolver();
            var q = Ask(new Vector3(0f, 2f, -3f));
            q.Members.Clear();
            for (var i = -1; i <= 1; i++) q.Members.Add(new Bounds(new Vector3(i * 3f, 0.4f, 0f), new Vector3(0.6f, 0.8f, 0.6f)));
            var group = q.Members[0];
            foreach (var m in q.Members) group.Encapsulate(m);
            q.Subject = group;
            q.Authored = CutsceneCamera.Aim(new Vector3(0f, 2f, -3f), group.center);
            q.Group = true;
            var r = solver.Solve(q);
            var rect = CutsceneShotSolver.ScreenRect(CutsceneShotSolver.PoseOf(r.Spot, group.center), group, Fov, q.Aspect, out _, out _);
            var width = rect.width / (2f * 0.94f);
            Assert.That(width, Is.InRange(0.55f, 0.9f));
        }

        [Test]
        public void ChecksTheWholeMoveOfTheShotNotOnlyTheMiddle()
        {
            var solver = new CutsceneShotSolver();
            var cam = GoodCam();
            var q = Ask(cam);
            var mid = CutsceneShotSolver.SpotOf(cam, q.Subject.center);
            // A tomada gira 40 graus até o fim; um pilar tampa só lá no fim.
            q.Motion.Add(new CutsceneShotSolver.Spot { Yaw = -40f, Distance = 1f });
            q.Motion.Add(new CutsceneShotSolver.Spot { Distance = 1f });
            q.Motion.Add(new CutsceneShotSolver.Spot { Yaw = 40f, Distance = 1f });
            var end = CutsceneShotSolver.PoseOf(new CutsceneShotSolver.Spot { Yaw = mid.Yaw + 40f, Elevation = mid.Elevation, Distance = mid.Distance }, q.Subject.center).position;
            var pillar = new Bounds(Vector3.Lerp(q.Subject.center, end, 0.5f), new Vector3(1f, 6f, 1f));
            Assert.IsTrue(Clear(q, cam, pillar), "o meio está livre");
            solver.SolidBetween = (a, b) => { var d = b - a; return pillar.IntersectRay(new Ray(a, d.normalized), out var t) && t < d.magnitude; };
            var r = solver.Solve(q);
            Assert.IsFalse(r.KeptAuthored, "o fim da tomada fica tampado: deveria mudar");
            var chosen = r.Spot;
            chosen.Yaw += 40f;
            Assert.IsTrue(Clear(q, CutsceneShotSolver.PoseOf(chosen, q.Subject.center).position, pillar));
        }

        [Test]
        public void SideOfTheLine()
        {
            var q = Ask(GoodCam());
            Assert.AreEqual(-CutsceneShotSolver.Side(q, new Vector3(-3f, 0f, -4f)), CutsceneShotSolver.Side(q, new Vector3(3f, 0f, -4f)));
            Assert.AreEqual(0, CutsceneShotSolver.Side(q, new Vector3(0f, 0f, -4f)));
        }

        [Test]
        public void CamAutorUsesTheHeroShotFromBefore()
        {
            var hero = Vector3.zero;
            var now = CutsceneCamera.Hero(1f, hero, Vector3.forward, Vector3.right);
            var before = CutsceneCamera.Hero(1f, hero, Vector3.forward, Vector3.right, 0f, 0f, true);
            Assert.AreEqual(4.2f, before.position.z, 1e-3f, "a tomada de criança de antes ficava a 4,2 m");
            Assert.AreEqual(1.5f, before.position.y, 1e-3f);
            Assert.Greater(before.position.z, now.position.z);
            var shot = CutsceneCamera.Shot(Cutscene.ShotHero, 1f, hero, Vector3.forward, Vector3.right, hero, 0f, 0f, true);
            Assert.AreEqual(before.position, shot.position);
        }

        [Test]
        public void CamAutorIsReadFromTheShotAndTheScene()
        {
            var def = JsonUtility.FromJson<CutsceneDef>("{\"id\":\"x\",\"cam\":\"autor\",\"shots\":[{\"type\":\"look\",\"cam\":\"autor\"}]}");
            Assert.AreEqual(Cutscene.CamAuthor, def.cam);
            Assert.AreEqual(Cutscene.CamAuthor, def.shots[0].cam);
        }
    }
}
