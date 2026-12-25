using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Kit de efeitos (cartão 97): materiais macios, emissores prontos (fumaça, fogo, poeira, respingo, névoa) e as
    /// chaves globais de qualidade e pausa. Os emissores entram no FxField da raiz do nível (teto e distância).
    /// </summary>
    public static class Fx
    {
        /// <summary>Qualidade dos efeitos: 0 quase nada (só sinais de perigo), 3 tudo. O visual do cartão 96 pode mandar aqui.</summary>
        public static int Quality = Application.isMobilePlatform ? 2 : 3;
        /// <summary>Com true, todos os efeitos congelam (pausa de história ou menu); false, seguem de onde pararam.</summary>
        public static bool Paused;

        /// <summary>Figura da partícula no atlas.</summary>
        public enum Look { Puff, Dot, Star, Leaf, Ring, Paper, Flame, Drop, Flake, Streak }

        private static readonly float[] Rates = { 0.2f, 0.5f, 0.8f, 1f };
        private static readonly int[] Budgets = { 120, 260, 450, 650 };
        private static readonly int[] Nears = { 6, 12, 20, 28 };

        /// <summary>Quanto da emissão normal sai na qualidade atual (0,2 a 1).</summary>
        public static float RateScale => Rates[Mathf.Clamp(Quality, 0, 3)];
        /// <summary>Teto de partículas vivas por raiz (nível ou efeitos do diretor).</summary>
        public static int Budget => Budgets[Mathf.Clamp(Quality, 0, 3)];
        /// <summary>Quantos emissores contínuos perto da câmera soltam tudo; os outros param.</summary>
        public static int NearEmitters => Nears[Mathf.Clamp(Quality, 0, 3)];
        /// <summary>Sinais de perigo nunca saem com menos que isto da emissão normal.</summary>
        public const float SignalFloor = 0.6f;
        /// <summary>Longe disto da câmera um emissor contínuo para e some (m).</summary>
        public const float CullM = 60f;

        /// <summary>Altura do chão de quem não sabe onde está o chão: não some por altura.</summary>
        public const float NoGround = float.NaN;

        private static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();
        private static Shader _shader;

        /// <summary>
        /// Material do kit (em cache). lit = pega a luz do jogo (fumaça, poeira, neve); glow = brilha e escreve alfa
        /// para o brilho de tela (brasa, vaga-lume, estrela); additive 0 cobre, 1 soma luz.
        /// </summary>
        public static Material Material(bool lit, bool glow, float additive = 0f, float boost = 1f)
        {
            var key = (lit ? 1 : 0) | (glow ? 2 : 0) | (Mathf.RoundToInt(additive * 10f) << 2) | (Mathf.RoundToInt(boost * 10f) << 8);
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/Fx");
            m = _shader != null ? new Material(_shader) : new Material(Ambient.ParticleMaterial());
            m.name = $"Fx_{(lit ? "lit" : "unlit")}{(glow ? "_glow" : "")}_{additive:0.0}";
            m.mainTexture = FxTextures.Atlas;
            m.SetFloat("_Lit", lit ? 1f : 0f);
            m.SetFloat("_Additive", additive);
            m.SetFloat("_Boost", boost);
            m.SetFloat("_FogKeep", glow ? 0.5f : 1f);
            m.SetFloat("_Mask", glow ? 15f : 14f);
            m.SetFloat("_SrcA", glow ? (float)BlendMode.One : (float)BlendMode.Zero);
            m.SetFloat("_DstA", (float)BlendMode.One);
            m.renderQueue = 3000;
            Materials[key] = m;
            return m;
        }

        /// <summary>
        /// Arruma o desenho de um ParticleSystem para o kit: material, quadro do atlas (look), sem sombra, e a altura
        /// do chão (ground, em y do mundo; NaN = não some por altura). Nuvem sorteia um dos quatro quadros.
        /// </summary>
        public static void Style(ParticleSystem ps, Look look, bool lit, bool glow, float ground = NoGround, float additive = 0f, float boost = 1f)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Material(lit, glow, additive, boost);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            // Partícula grande na cara (óculos) é o pior custo: limita o tamanho na tela.
            renderer.maxParticleSize = look == Look.Puff ? 0.6f : 0.35f;
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = FxTextures.Tiles;
            sheet.numTilesY = FxTextures.Tiles;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.cycleCount = 1;
            var total = (float)(FxTextures.Tiles * FxTextures.Tiles);
            var frame = Frame(look);
            sheet.startFrame = look == Look.Puff
                ? new ParticleSystem.MinMaxCurve(0f, (FxTextures.PuffCount - 0.01f) / total)
                : new ParticleSystem.MinMaxCurve(frame / total + 0.001f);
            Ground(ps, ground);
        }

        /// <summary>Muda a altura do chão de um emissor do kit (quem anda com o emissor chama de novo).</summary>
        public static void Ground(ParticleSystem ps, float ground)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            var custom = ps.customData;
            if (float.IsNaN(ground))
            {
                custom.enabled = false;
                renderer.SetActiveVertexStreams(DefaultStreams);
                return;
            }
            custom.enabled = true;
            custom.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Vector);
            custom.SetVectorComponentCount(ParticleSystemCustomData.Custom1, 1);
            custom.SetVector(ParticleSystemCustomData.Custom1, 0, new ParticleSystem.MinMaxCurve(ground + 10000f));
            renderer.SetActiveVertexStreams(GroundStreams);
        }

        private static readonly List<ParticleSystemVertexStream> DefaultStreams = new List<ParticleSystemVertexStream>
            { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV };
        private static readonly List<ParticleSystemVertexStream> GroundStreams = new List<ParticleSystemVertexStream>
            { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.Custom1X };

        private static int Frame(Look look)
        {
            switch (look)
            {
                case Look.Dot: return FxTextures.Dot;
                case Look.Star: return FxTextures.Star;
                case Look.Leaf: return FxTextures.Leaf;
                case Look.Ring: return FxTextures.Ring;
                case Look.Paper: return FxTextures.Paper;
                case Look.Flame: return FxTextures.Flame;
                case Look.Drop: return FxTextures.Drop;
                case Look.Flake: return FxTextures.Flake;
                case Look.Streak: return FxTextures.Streak;
                default: return FxTextures.Puff;
            }
        }

        /// <summary>ParticleSystem novo, parado, filho de parent em at (local), espaço do mundo, sem forma nem emissão.</summary>
        public static ParticleSystem NewSystem(string name, Transform parent, Vector3 at, int max)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local; // tamanho em metros, como os efeitos antigos
            // Sem isto o Unity congela o sistema local (chama, halo) enquanto nenhuma câmera "viu" ele: na foto, no
            // óculos e no primeiro quadro a chama macia sumia. Sistema do mundo já roda sempre; custa pouco.
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = Mathf.Max(1, max);
            main.startSpeed = 0f;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            return ps;
        }

        /// <summary>Curva de alfa: entra em fadeIn, fica, e some a partir de fadeOut (frações da vida).</summary>
        public static ParticleSystem.MinMaxGradient Fade(float peak, float fadeIn, float fadeOut, Color? start = null, Color? end = null)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(start ?? Color.white, 0f), new GradientColorKey(end ?? Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, fadeIn), new GradientAlphaKey(peak, fadeOut), new GradientAlphaKey(0f, 1f) });
            return new ParticleSystem.MinMaxGradient(g);
        }

        /// <summary>Altura do chão embaixo de p (raio para baixo até 6 m); NaN se não achou.</summary>
        public static float GroundBelow(Vector3 p, float reach = 6f)
        {
            return Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, reach, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : NoGround;
        }

        /// <summary>Segura um efeito solto (fora do FxField) enquanto Fx.Paused; devolve verdadeiro se está parado.</summary>
        public static bool Hold(ParticleSystem ps)
        {
            if (ps == null) return false;
            if (Paused) { if (!ps.isPaused) ps.Pause(true); return true; }
            if (ps.isPaused) ps.Play(true);
            return false;
        }

        // ---- emissores prontos ----

        /// <summary>
        /// Fumaça contínua (chaminé, buraco de vapor): nuvens fofas que sobem, crescem, giram devagar, vão com o
        /// vento do nível e somem aos poucos. scale 1 = chaminé de casinha; strength = nuvens por segundo relativas.
        /// </summary>
        public static ParticleSystem Smoke(Transform parent, Vector3 at, Color color, float scale = 1f, float strength = 1f, float alpha = 0.55f)
        {
            var ps = NewSystem("Smoke", parent, at, Mathf.RoundToInt(20 * strength) + 4);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 4.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f * scale, 0.42f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.25f));
            var emission = ps.emission;
            emission.rateOverTime = 4.5f * strength;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.06f * scale;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            // Sobe rápido no começo e vai perdendo força: a nuvem "assenta" no vento.
            velocity.y = new ParticleSystem.MinMaxCurve(1.1f * scale, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.45f));
            velocity.x = new ParticleSystem.MinMaxCurve(0f, AnimationCurve.Linear(0f, 0f, 1f, 0f));
            velocity.z = new ParticleSystem.MinMaxCurve(0f, AnimationCurve.Linear(0f, 0f, 1f, 0f));
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f * scale;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.2f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.35f, 1.4f), new Keyframe(1f, 2.6f)));
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(alpha, 0.04f, 0.45f, Color.white, new Color(0.92f, 0.92f, 0.95f)); // aparece já na boca da chaminé
            Style(ps, Look.Puff, true, false, NoGround);
            FxEmitter.Attach(ps, windy: true);
            ps.Play();
            return ps;
        }

        /// <summary>
        /// Camadas de fogo por cima de uma chama (FlameDance): halo que pisca, línguas que sobem, brasas que brilham
        /// e um fiozinho de fumaça. height = altura da chama em metros. Devolve a raiz (ligar e desligar junto).
        /// </summary>
        public static GameObject Fire(Transform parent, Vector3 at, float height)
        {
            var root = new GameObject("FireFx");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = at;
            var h = Mathf.Max(0.2f, height);

            // Halo: uma ou duas nuvens de luz grandes e quentes, que somam (brilho em volta da chama).
            var halo = NewSystem("FireHalo", root.transform, new Vector3(0f, h * 0.45f, 0f), 3);
            var hm = halo.main;
            hm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            hm.startSize = new ParticleSystem.MinMaxCurve(h * 2.1f, h * 2.6f);
            hm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.18f, 0.32f), new Color(1f, 0.72f, 0.3f, 0.26f));
            hm.simulationSpace = ParticleSystemSimulationSpace.Local;
            var he = halo.emission;
            he.rateOverTime = 3.5f;
            var hc = halo.colorOverLifetime;
            hc.enabled = true;
            hc.color = Fade(1f, 0.35f, 0.6f);
            Style(halo, Look.Dot, false, true, NoGround, 1f, 1f);
            FxEmitter.Attach(halo, minQuality: 2);
            halo.Play();

            // Línguas: gotas de fogo que sobem e esfriam (branco-amarelo, laranja, vermelho, some).
            var tongues = NewSystem("FireTongues", root.transform, new Vector3(0f, h * 0.3f, 0f), 22);
            var tm = tongues.main;
            tm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            tm.startSize = new ParticleSystem.MinMaxCurve(h * 0.8f, h * 1.15f); // maior que a chama de malha: abraça ela por fora
            tm.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            tm.simulationSpace = ParticleSystemSimulationSpace.Local;
            var te = tongues.emission;
            te.rateOverTime = 28f; // é a chama inteira: a malha embaixo virou só o miolo (FlameDance)
            var ts = tongues.shape;
            ts.enabled = true;
            ts.shapeType = ParticleSystemShapeType.Circle;
            ts.radius = h * 0.22f;
            ts.rotation = new Vector3(90f, 0f, 0f);
            var tv = tongues.velocityOverLifetime;
            tv.enabled = true;
            tv.space = ParticleSystemSimulationSpace.Local;
            tv.y = new ParticleSystem.MinMaxCurve(h * 1.5f, h * 2.2f);
            tv.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            tv.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var tsz = tongues.sizeOverLifetime;
            tsz.enabled = true;
            tsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.2f)));
            var tc = tongues.colorOverLifetime;
            tc.enabled = true;
            var tg = new Gradient();
            tg.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.62f, 0.15f), 0.35f), new GradientColorKey(new Color(0.95f, 0.25f, 0.08f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            tc.color = tg;
            Style(tongues, Look.Flame, false, true, NoGround, 0.55f, 1.2f);
            FxEmitter.Attach(tongues, minQuality: 1);
            tongues.Play();

            // Brasas: pontinhos que sobem rodopiando e apagam.
            var embers = NewSystem("Embers", root.transform, new Vector3(0f, h * 0.4f, 0f), 12);
            var em = embers.main;
            em.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            em.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            em.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.12f), new Color(1f, 0.85f, 0.35f));
            var ee = embers.emission;
            ee.rateOverTime = 4f * Mathf.Clamp(h, 0.5f, 1.5f);
            var es = embers.shape;
            es.enabled = true;
            es.shapeType = ParticleSystemShapeType.Sphere;
            es.radius = h * 0.2f;
            var ev = embers.velocityOverLifetime;
            ev.enabled = true;
            ev.space = ParticleSystemSimulationSpace.World;
            ev.y = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            ev.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            ev.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            var en = embers.noise;
            en.enabled = true;
            en.strength = 0.6f;
            en.frequency = 1.1f;
            en.quality = ParticleSystemNoiseQuality.Low;
            var ec = embers.colorOverLifetime;
            ec.enabled = true;
            ec.color = Fade(1f, 0.1f, 0.6f, Color.white, new Color(1f, 0.35f, 0.1f));
            var esz = embers.sizeOverLifetime;
            esz.enabled = true;
            esz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            Style(embers, Look.Dot, false, true, NoGround, 0.3f, 1.6f);
            FxEmitter.Attach(embers, windy: true);
            embers.Play();

            // Fumaça fina por cima (só em fogo grande; chama de lampião não fumega).
            if (h >= 0.5f)
            {
                var smoke = Smoke(root.transform, new Vector3(0f, h * 1.3f, 0f), new Color(0.3f, 0.28f, 0.28f), 0.7f * h, 0.45f, 0.28f);
                FxEmitter.Attach(smoke, windy: true).MinQuality = 2;
            }
            return root;
        }

        /// <summary>
        /// Névoa baixa e lenta numa caixa (abismo, beira d'água, pé de cachoeira): nuvens grandes, muito
        /// transparentes, que somem perto do chão. center/box em metros (local de parent). Para o cartão 95 também.
        /// </summary>
        public static ParticleSystem Mist(Transform parent, Vector3 center, Vector3 box, Color color, float density = 1f)
        {
            var area = Mathf.Max(1f, box.x * box.z);
            var ps = NewSystem("Mist", parent, center, Mathf.Clamp(Mathf.RoundToInt(area * 0.5f * density), 4, 24));
            var main = ps.main;
            var big = Mathf.Clamp(Mathf.Sqrt(area) * 0.5f, 1.2f, 3.2f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(big * 0.8f, big * 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = main.maxParticles / 5f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(1f, 0.3f, 0.65f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.8f, 1f, 1.25f));
            Style(ps, Look.Puff, true, false, NoGround);
            ps.Simulate(3f, true, true, true);
            ps.Play();
            FxEmitter.Attach(ps, minQuality: 1);
            return ps;
        }

        /// <summary>
        /// Respingo d'água num ponto (mundo): gotas que sobem e caem, anel de espuma deitado e um pouco de vapor.
        /// size 1 = criança caindo; 0,4 = pedrinha. any = qualquer peça do nível (acha a raiz e o pool dela).
        /// </summary>
        public static void Splash(Transform any, Vector3 at, float size = 1f, Color? water = null)
        {
            var field = FxField.For(any);
            if (field == null) return;
            var c = water ?? new Color(0.85f, 0.95f, 1f, 0.95f);
            var drops = Mathf.RoundToInt(Mathf.Lerp(8f, 22f, Mathf.Clamp01(size)) * Mathf.Max(0.4f, RateScale));
            for (var i = 0; i < drops; i++)
            {
                var a = Random.value * Mathf.PI * 2f;
                var r = Random.Range(0.4f, 1f);
                var v = new Vector3(Mathf.Cos(a) * r * 2.2f, Random.Range(3f, 6f), Mathf.Sin(a) * r * 2.2f) * Mathf.Sqrt(Mathf.Max(0.2f, size));
                field.Emit(FxField.Shot.Drops, at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.25f * size, v, Random.Range(0.08f, 0.16f) * Mathf.Sqrt(size), Random.Range(0.6f, 0.9f), c);
            }
            field.Emit(FxField.Shot.Ring, at + Vector3.up * 0.03f, Vector3.zero, 1.6f * size, 0.7f, new Color(1f, 1f, 1f, 0.8f));
            field.Emit(FxField.Shot.Ring, at + Vector3.up * 0.03f, Vector3.zero, 2.6f * size, 1f, new Color(1f, 1f, 1f, 0.45f));
            for (var i = 0; i < 3; i++)
                field.Emit(FxField.Shot.Dust, at + Random.insideUnitSphere * 0.3f * size + Vector3.up * 0.3f, new Vector3(0f, 0.6f, 0f) + Random.insideUnitSphere * 0.5f,
                    Random.Range(0.6f, 0.9f) * size, Random.Range(0.8f, 1.2f), new Color(0.95f, 0.98f, 1f, 0.5f));
        }

        /// <summary>Sopro de fumaça num ponto (canhão, jato, poof): nuvens que estufam e somem. count = nuvens.</summary>
        public static void Puff(Transform any, Vector3 at, Color color, int count = 6, float size = 0.6f, float speed = 1.2f)
        {
            var field = FxField.For(any);
            if (field == null) return;
            for (var i = 0; i < count; i++)
                field.Emit(FxField.Shot.Dust, at + Random.insideUnitSphere * size * 0.3f, Random.insideUnitSphere * speed + Vector3.up * speed * 0.4f,
                    size * Random.Range(0.7f, 1.2f), Random.Range(0.7f, 1.1f), color);
        }

        /// <summary>Confete de festa: papeizinhos coloridos que sobem, giram e caem devagar em volta de at.</summary>
        public static void Confetti(Transform any, Vector3 at, int count = 30)
        {
            var field = FxField.For(any);
            if (field == null) return;
            count = Mathf.RoundToInt(count * Mathf.Max(0.3f, RateScale));
            for (var i = 0; i < count; i++)
            {
                var a = Random.value * Mathf.PI * 2f;
                var v = new Vector3(Mathf.Cos(a) * Random.Range(1f, 2.6f), Random.Range(4f, 7f), Mathf.Sin(a) * Random.Range(1f, 2.6f));
                field.Emit(FxField.Shot.Confetti, at, v, Random.Range(0.12f, 0.2f), Random.Range(1.6f, 2.4f), ConfettiColors[i % ConfettiColors.Length]);
            }
        }

        private static readonly Color[] ConfettiColors =
        {
            new Color(1f, 0.35f, 0.4f), new Color(1f, 0.8f, 0.2f), new Color(0.35f, 0.85f, 0.45f), new Color(0.35f, 0.65f, 1f),
            new Color(0.85f, 0.45f, 1f), new Color(1f, 0.6f, 0.2f),
        };

        /// <summary>Onda de choque deitada (chefão bate no chão, aviso): anel macio que cresce até radius e some.</summary>
        public static void Shock(Transform any, Vector3 at, Color color, float radius, float seconds = 0.6f)
        {
            var field = FxField.For(any);
            if (field == null) return;
            field.Emit(FxField.Shot.Ring, at + Vector3.up * 0.05f, Vector3.zero, radius * 2.2f, seconds, color);
        }
    }
}
