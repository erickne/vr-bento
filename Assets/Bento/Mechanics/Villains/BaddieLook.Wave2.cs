using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    // Visual da leva 2 (cartão 66): voadores grandes e de asa aberta, bichos de bioma, os de comportamento e os chefões novos.
    public sealed partial class BaddieLook
    {
        private static readonly Color Beak = new Color(1f, 0.6f, 0.1f);
        private static readonly Color Steel = new Color(0.62f, 0.64f, 0.7f);

        // Monta os tipos da leva 2. Falso se o nome não é desta leva.
        private bool Wave2(Transform p, string type, Color? color)
        {
            switch (type)
            {
                case "diver": Diver(p, color ?? new Color(0.55f, 0.6f, 0.7f)); return true;
                case "flock": Flock(p, color ?? new Color(0.95f, 0.95f, 0.92f)); return true;
                case "owl": Owl(p, color ?? new Color(0.55f, 0.4f, 0.3f)); return true;
                case "bat": Bat(p, color ?? new Color(0.45f, 0.3f, 0.6f)); return true;
                case "bee": Bee(p, color ?? new Color(1f, 0.8f, 0.1f)); return true;
                case "dragonfly": Dragonfly(p, color ?? new Color(0.2f, 0.75f, 0.7f)); return true;
                case "gull": Gull(p, color ?? Color.white); return true;
                case "vulture": Vulture(p, color ?? new Color(0.35f, 0.28f, 0.3f)); return true;
                case "balloonist": Balloonist(p, color ?? new Color(0.9f, 0.25f, 0.3f)); return true;
                case "flyfish": Flyfish(p, color ?? new Color(0.3f, 0.6f, 0.95f)); return true;
                case "magma": Magma(p, color ?? new Color(1f, 0.4f, 0.1f)); return true;
                case "penguin": Penguin(p, color ?? new Color(0.15f, 0.2f, 0.35f)); return true;
                case "sandshark": Sandshark(p, color ?? new Color(0.85f, 0.65f, 0.35f)); return true;
                case "stormcloud": Stormcloud(p, color ?? new Color(0.5f, 0.52f, 0.62f)); return true;
                case "spider": Spider(p, color ?? new Color(0.3f, 0.25f, 0.4f)); return true;
                case "puffer": Puffer(p, color ?? new Color(1f, 0.75f, 0.3f)); return true;
                case "knight": Knight(p, color ?? new Color(0.6f, 0.2f, 0.25f)); return true;
                case "mimic": Mimic(p, color ?? new Color(1f, 0.8f, 0.2f)); return true;
                case "whistler": Whistler(p, color ?? new Color(0.3f, 0.55f, 0.9f)); return true;
                case "medic": Medic(p, color ?? new Color(0.95f, 0.95f, 0.95f)); return true;
                case "beaver": Beaver(p, color ?? new Color(0.55f, 0.35f, 0.2f)); return true;
                case "sumo": Sumo(p, color ?? new Color(1f, 0.75f, 0.65f)); return true;
                case "popper": Popper(p, color ?? new Color(0.95f, 0.4f, 0.8f)); return true;
                case "tossers": Tossers(p, color ?? new Color(0.4f, 0.8f, 0.4f)); return true;
                case "stack": Stack(p, color ?? new Color(0.95f, 0.55f, 0.2f)); return true;
                case "blower": Blower(p, color ?? new Color(0.4f, 0.75f, 0.95f)); return true;
                case "centipede": Centipede(p, color ?? new Color(0.55f, 0.8f, 0.25f)); return true;
                case "segment": Segment(p, color ?? new Color(0.55f, 0.8f, 0.25f)); return true;
                case "octopus": Octopus(p, color ?? new Color(0.8f, 0.35f, 0.7f)); return true;
                case "golem": Golem(p, color ?? new Color(0.55f, 0.5f, 0.45f)); return true;
                case "cloudwhale": Cloudwhale(p, color ?? new Color(0.85f, 0.9f, 1f)); return true;
                case "yeti": Yeti(p, color ?? new Color(0.92f, 0.95f, 1f)); return true;
                case "sandworm": Sandworm(p, color ?? new Color(0.8f, 0.55f, 0.35f)); return true;
                case "firefly": Firefly(p, color ?? new Color(0.35f, 0.3f, 0.5f)); return true;
                case "shadowking": ShadowKing(p, color ?? new Color(0.27f, 0.24f, 0.50f)); return true;
                case "duo": Duo(p, color ?? new Color(0.3f, 0.6f, 0.95f)); return true;
                case "robot": Robot(p, color ?? new Color(0.75f, 0.75f, 0.8f)); return true;
                case "slime": Slime(p, color ?? new Color(0.45f, 0.9f, 0.4f)); return true;
                default: return false;
            }
        }

        // ---------- Ajudantes da leva 2 ----------

        // Asas grandes e achatadas em pivôs WingL/WingR (abertas para fora, visíveis de longe).
        private void Wings(Transform p, float y, float z, float span, float depth, Color c, string suffix = "")
        {
            foreach (var s in new[] { -1f, 1f })
            {
                var w = Pivot((s < 0 ? "WingL" : "WingR") + suffix, p, new Vector3(s * 0.25f, y, z));
                P(PrimitiveType.Sphere, w, new Vector3(s * span * 0.5f, 0f, 0f), new Vector3(span, 0.08f, depth), c);
                P(PrimitiveType.Sphere, w, new Vector3(s * span * 0.9f, -0.02f, -depth * 0.15f), new Vector3(span * 0.35f, 0.07f, depth * 0.7f), Dark(c, 0.75f));
            }
        }

        // Bico em cone apontando para +Z.
        private void Bill(Transform p, Vector3 at, float len, float width, Color c) =>
            Cone(p, at, new Vector3(width, len, width), c, rx: 90f);

        // Corpinho de robô de pé (cabeça redonda e pés), base de vários tipos de comportamento.
        private void Kid(Transform p, Color c, float h)
        {
            P(PrimitiveType.Capsule, p, new Vector3(0f, h * 0.42f, 0f), new Vector3(0.6f, h * 0.3f, 0.5f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, h * 0.82f, 0.02f), Vector3.one * 0.55f, Light(c, 0.2f));
            Eyes(p, h * 0.85f, 0.25f, 0.12f, 0.15f, Dark(c, 0.3f));
            foreach (var s in new[] { -1f, 1f })
            {
                var leg = Leg(s < 0 ? RigJoint.LegL : RigJoint.LegR, p, new Vector3(s * 0.17f, h * 0.22f, 0.05f), out var o);
                P(PrimitiveType.Sphere, leg, new Vector3(s * 0.17f, 0.08f, 0.05f) + o, new Vector3(0.2f, 0.14f, 0.3f), Dark(c));
            }
        }

        // ---------- Voadores ----------

        // Falcão: corpo cinza afilado, peito branco, bico laranja, asas compridas.
        private void Diver(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0f), new Vector3(0.55f, 0.5f, 1.1f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.45f, 0.2f), new Vector3(0.42f, 0.38f, 0.6f), Color.white);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.72f, 0.45f), Vector3.one * 0.45f, c);
            Eyes(p, 0.8f, 0.62f, 0.1f, 0.13f, Dark(c, 0.3f));
            Bill(p, new Vector3(0f, 0.68f, 0.62f), 0.35f, 0.18f, Beak);
            Cone(p, new Vector3(0f, 0.5f, -0.5f), new Vector3(0.4f, 0.5f, 0.12f), Dark(c), rx: -90f);
            Wings(p, 0.6f, 0f, 1.4f, 0.55f, c);
            HeightM = 1f;
        }

        // Bando: quatro gansos em V (pivôs Bird0..Bird3), cada um com asas.
        private void Flock(Transform p, Color c)
        {
            var at = new[] { new Vector3(0f, 0f, 0.8f), new Vector3(-0.9f, 0f, 0f), new Vector3(0.9f, 0f, 0f), new Vector3(0f, 0f, -0.8f) };
            for (var i = 0; i < at.Length; i++)
            {
                var b = Pivot("Bird" + i, p, at[i]);
                P(PrimitiveType.Sphere, b, new Vector3(0f, 0.5f, 0f), new Vector3(0.45f, 0.4f, 0.7f), c);
                P(PrimitiveType.Capsule, b, new Vector3(0f, 0.75f, 0.32f), new Vector3(0.14f, 0.22f, 0.14f), new Color(0.15f, 0.15f, 0.15f), rx: 30f);
                P(PrimitiveType.Sphere, b, new Vector3(0f, 0.95f, 0.42f), Vector3.one * 0.22f, new Color(0.15f, 0.15f, 0.15f));
                Eyes(b, 0.98f, 0.5f, 0.06f, 0.07f, Color.black);
                Bill(b, new Vector3(0f, 0.93f, 0.52f), 0.18f, 0.1f, Beak);
                Wings(b, 0.55f, 0f, 0.7f, 0.35f, Light(c, 0.1f), i.ToString());
            }
            HeightM = 1f;
        }

        // Coruja: barril marrom de olhos enormes (acendem no escuro), tufos de orelha, asas fechadas.
        private void Owl(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.6f, 0f), new Vector3(0.8f, 1f, 0.7f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0.2f), new Vector3(0.55f, 0.65f, 0.4f), Light(c, 0.5f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.85f, 0.25f), new Vector3(0.65f, 0.38f, 0.3f), Light(c, 0.65f));
            Eyes(p, 0.88f, 0.4f, 0.16f, 0.26f, Dark(c, 0.35f));
            Bill(p, new Vector3(0f, 0.75f, 0.4f), 0.16f, 0.12f, Beak);
            foreach (var s in new[] { -1f, 1f }) Cone(p, new Vector3(s * 0.25f, 1.05f, 0f), new Vector3(0.16f, 0.3f, 0.16f), Dark(c), rz: -s * 20f);
            Wings(p, 0.65f, -0.05f, 0.9f, 0.5f, Dark(c, 0.8f));
            var glow = Pivot("Glow", p, new Vector3(0f, 0.88f, 0.48f));
            foreach (var s in new[] { -1f, 1f }) P(PrimitiveType.Sphere, glow, new Vector3(s * 0.16f, 0f, 0f), Vector3.one * 0.32f, new Color(1f, 1f, 0.5f));
            glow.gameObject.SetActive(false);
            HeightM = 1.15f;
        }

        // Morcego: bolinha roxa de orelhas pontudas e asas enormes de couro.
        private void Bat(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.6f, 0.55f), c);
            Eyes(p, 0.58f, 0.25f, 0.12f, 0.16f, Dark(c, 0.3f));
            foreach (var s in new[] { -1f, 1f })
            {
                Cone(p, new Vector3(s * 0.15f, 0.75f, 0f), new Vector3(0.18f, 0.35f, 0.12f), c, rz: -s * 15f);
                Cone(p, new Vector3(s * 0.06f, 0.36f, 0.26f), new Vector3(0.05f, 0.1f, 0.05f), Color.white, rx: 180f);
            }
            Wings(p, 0.55f, 0f, 1.2f, 0.6f, Dark(c, 0.7f));
            HeightM = 1f;
        }

        // Abelha: listras amarelas e pretas, ferrão grande, asas de vidro azul.
        private void Bee(Transform p, Color c)
        {
            var black = new Color(0.12f, 0.1f, 0.1f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.55f, 0.85f), c);
            foreach (var z in new[] { -0.15f, 0.1f }) P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.5f, z), new Vector3(0.62f, 0.05f, 0.57f), black, rx: 90f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.6f, 0.42f), Vector3.one * 0.4f, black);
            Eyes(p, 0.68f, 0.58f, 0.1f, 0.14f, c);
            Cone(p, new Vector3(0f, 0.5f, -0.4f), new Vector3(0.12f, 0.3f, 0.12f), black, rx: -90f);
            Wings(p, 0.8f, 0f, 0.6f, 0.4f, new Color(0.75f, 0.9f, 1f));
            HeightM = 1f;
        }

        // Libélula: corpo comprido verde-água, olhos grandes, dois pares de asas finas.
        private void Dragonfly(Transform p, Color c)
        {
            P(PrimitiveType.Capsule, p, new Vector3(0f, 0.5f, -0.4f), new Vector3(0.18f, 0.6f, 0.18f), c, rx: 90f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0.25f), new Vector3(0.35f, 0.32f, 0.45f), Dark(c, 0.8f));
            Eyes(p, 0.6f, 0.45f, 0.14f, 0.2f, Dark(c, 0.3f));
            Wings(p, 0.62f, 0.15f, 1.1f, 0.25f, new Color(0.8f, 0.95f, 1f));
            Wings(p, 0.62f, -0.1f, 1f, 0.22f, new Color(0.7f, 0.9f, 1f), "2");
            HeightM = 0.8f;
        }

        // Gaivota ladra: branca de asa cinza, bico amarelo com a peça roubada (pivô Loot).
        private void Gull(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0f), new Vector3(0.55f, 0.5f, 0.9f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.75f, 0.4f), Vector3.one * 0.42f, c);
            Eyes(p, 0.82f, 0.56f, 0.1f, 0.12f, new Color(0.3f, 0.3f, 0.3f));
            Bill(p, new Vector3(0f, 0.72f, 0.58f), 0.3f, 0.14f, new Color(1f, 0.85f, 0.1f));
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.95f, 0.3f), new Vector3(0.5f, 0.08f, 0.3f), new Color(0.2f, 0.25f, 0.5f));
            Wings(p, 0.6f, 0f, 1.2f, 0.5f, new Color(0.7f, 0.72f, 0.78f));
            var loot = Pivot("Loot", p, new Vector3(0f, 0.62f, 0.8f));
            P(PrimitiveType.Cylinder, loot, Vector3.zero, new Vector3(0.3f, 0.06f, 0.3f), new Color(1f, 0.82f, 0.15f), rx: 90f);
            loot.gameObject.SetActive(false);
            HeightM = 1f;
        }

        // Urubu: escuro, pescoço pelado rosa curvado, asas enormes de pontas abertas.
        private void Vulture(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.55f, 0f), new Vector3(0.7f, 0.6f, 1f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.75f, 0.35f), new Vector3(0.5f, 0.25f, 0.3f), Color.white);
            P(PrimitiveType.Capsule, p, new Vector3(0f, 0.85f, 0.5f), new Vector3(0.14f, 0.2f, 0.14f), new Color(0.95f, 0.6f, 0.6f), rx: 40f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.98f, 0.62f), Vector3.one * 0.3f, new Color(0.95f, 0.6f, 0.6f));
            Eyes(p, 1.03f, 0.72f, 0.08f, 0.1f, Dark(c, 0.3f));
            Bill(p, new Vector3(0f, 0.95f, 0.75f), 0.2f, 0.12f, new Color(0.9f, 0.85f, 0.6f));
            Wings(p, 0.65f, 0f, 1.8f, 0.7f, c);
            HeightM = 1.1f;
        }

        // Balão vilão: balão vermelho de cara brava (pivô Balloon) com cestinha e um robozinho dentro.
        private void Balloonist(Transform p, Color c)
        {
            var b = Pivot("Balloon", p, new Vector3(0f, 1.9f, 0f));
            P(PrimitiveType.Sphere, b, Vector3.zero, new Vector3(1.6f, 1.8f, 1.6f), c);
            P(PrimitiveType.Sphere, b, new Vector3(0f, 0.45f, 0.45f), new Vector3(0.5f, 0.4f, 0.5f), Light(c, 0.5f));
            Eyes(b, 0.1f, 0.75f, 0.28f, 0.3f, Dark(c, 0.3f));
            foreach (var s in new[] { -1f, 1f }) P(PrimitiveType.Cylinder, p, new Vector3(s * 0.3f, 0.75f, 0f), new Vector3(0.03f, 0.35f, 0.03f), new Color(0.4f, 0.3f, 0.2f), rz: s * 15f);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.25f, 0f), new Vector3(0.7f, 0.25f, 0.7f), new Color(0.65f, 0.45f, 0.25f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.6f, 0f), Vector3.one * 0.4f, Steel);
            HeightM = 2.8f;
        }

        // Peixe voador: azul com barbatanas largas que parecem asas, rabo em leque.
        private void Flyfish(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.5f, 1f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.38f, 0.1f), new Vector3(0.4f, 0.32f, 0.75f), Light(c, 0.6f));
            Eyes(p, 0.58f, 0.38f, 0.16f, 0.16f, Dark(c, 0.3f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.45f, -0.6f), new Vector3(0.08f, 0.55f, 0.35f), Dark(c, 0.7f));
            Wings(p, 0.5f, 0.1f, 0.9f, 0.4f, new Color(0.6f, 0.85f, 1f));
            HeightM = 0.9f;
        }

        // ---------- Bioma ----------

        // Bolha de lava: gota laranja com pintas amarelas; pivô Crust (casca cinza quando esfria).
        private void Magma(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1f, 1f), c);
            foreach (var a in new[] { new Vector3(0.3f, 0.8f, 0.3f), new Vector3(-0.35f, 0.5f, 0.3f), new Vector3(0.1f, 1f, -0.2f) })
                P(PrimitiveType.Sphere, p, a, Vector3.one * 0.2f, new Color(1f, 0.9f, 0.3f));
            Eyes(p, 0.75f, 0.45f, 0.18f, 0.2f, new Color(0.4f, 0.05f, 0f));
            var crust = Pivot("Crust", p, Vector3.zero);
            P(PrimitiveType.Sphere, crust, new Vector3(0f, 0.55f, 0f), new Vector3(1.15f, 1.05f, 1.05f), new Color(0.35f, 0.33f, 0.33f));
            P(PrimitiveType.Sphere, crust, new Vector3(0f, 0.75f, 0.52f), new Vector3(0.6f, 0.25f, 0.05f), new Color(1f, 0.5f, 0.1f));
            crust.gameObject.SetActive(false);
            HeightM = 1.1f;
        }

        // Pinguim: preto e branco, bico e pés laranja, nadadeiras (pivôs WingL/WingR) e cachecol azul.
        private void Penguin(Transform p, Color c)
        {
            P(PrimitiveType.Capsule, p, new Vector3(0f, 0.6f, 0f), new Vector3(0.7f, 0.6f, 0.6f), c);
            P(PrimitiveType.Capsule, p, new Vector3(0f, 0.55f, 0.15f), new Vector3(0.5f, 0.48f, 0.4f), Color.white);
            Eyes(p, 0.95f, 0.27f, 0.12f, 0.14f, Color.black);
            Bill(p, new Vector3(0f, 0.85f, 0.3f), 0.22f, 0.14f, Beak);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.75f, 0f), new Vector3(0.66f, 0.06f, 0.58f), new Color(0.2f, 0.5f, 0.95f));
            foreach (var s in new[] { -1f, 1f })
            {
                var w = Pivot(s < 0 ? "WingL" : "WingR", p, new Vector3(s * 0.33f, 0.7f, 0f));
                P(PrimitiveType.Capsule, w, new Vector3(s * 0.05f, -0.2f, 0f), new Vector3(0.1f, 0.25f, 0.2f), c, rz: s * 15f);
                var leg = Leg(s < 0 ? RigJoint.LegL : RigJoint.LegR, p, new Vector3(s * 0.15f, 0.2f, 0.15f), out var o);
                P(PrimitiveType.Sphere, leg, new Vector3(s * 0.15f, 0.04f, 0.15f) + o, new Vector3(0.18f, 0.06f, 0.3f), Beak);
            }
            HeightM = 1.2f;
        }

        // Tubarão da areia: barbatana grande cor de areia (pivô Fin) e o corpo inteiro com boca de dentes (pivô Body).
        private void Sandshark(Transform p, Color c)
        {
            var fin = Pivot("Fin", p, Vector3.zero);
            Cone(fin, new Vector3(0f, 0f, 0f), new Vector3(0.12f, 0.8f, 0.7f), Dark(c, 0.75f), rx: -15f);
            P(PrimitiveType.Cylinder, fin, new Vector3(0f, 0.02f, 0f), new Vector3(1f, 0.03f, 1f), Light(c, 0.3f));
            var body = Pivot("Body", p, Vector3.zero);
            P(PrimitiveType.Sphere, body, new Vector3(0f, 0.6f, 0f), new Vector3(0.9f, 0.75f, 1.6f), c);
            P(PrimitiveType.Sphere, body, new Vector3(0f, 0.45f, 0.3f), new Vector3(0.7f, 0.45f, 1f), Light(c, 0.5f));
            P(PrimitiveType.Cube, body, new Vector3(0f, 0.5f, 0.75f), new Vector3(0.5f, 0.06f, 0.08f), Color.white);
            Eyes(body, 0.82f, 0.62f, 0.25f, 0.16f, Dark(c, 0.3f));
            Cone(body, new Vector3(0f, 1f, -0.1f), new Vector3(0.1f, 0.5f, 0.5f), Dark(c, 0.75f), rx: -15f);
            body.gameObject.SetActive(false);
            HeightM = 1.2f;
        }

        // Nuvenzinha de tempestade: bolotas cinza de cara brava, raiozinho amarelo embaixo (pivô Bolt).
        private void Stormcloud(Transform p, Color c)
        {
            foreach (var a in new[] { new Vector3(0f, 0.6f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0f, 0.9f, -0.1f) })
                P(PrimitiveType.Sphere, p, a, new Vector3(0.8f, 0.65f, 0.7f), c);
            Eyes(p, 0.7f, 0.38f, 0.18f, 0.18f, Dark(c, 0.3f));
            var bolt = Pivot("Bolt", p, new Vector3(0f, 0.2f, 0f));
            P(PrimitiveType.Cube, bolt, new Vector3(0.05f, -0.15f, 0f), new Vector3(0.1f, 0.35f, 0.1f), new Color(1f, 0.95f, 0.3f), rz: 25f);
            P(PrimitiveType.Cube, bolt, new Vector3(-0.05f, -0.42f, 0f), new Vector3(0.1f, 0.3f, 0.1f), new Color(1f, 0.95f, 0.3f), rz: -25f);
            HeightM = 1.2f;
        }

        // Aranha: bola roxa peluda com oito pernas (pivôs Leg0..7) e muitos olhinhos.
        private void Spider(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.55f, -0.2f), new Vector3(0.75f, 0.65f, 0.8f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0.3f), Vector3.one * 0.45f, Dark(c, 0.8f));
            Eyes(p, 0.6f, 0.48f, 0.1f, 0.13f, Light(c, 0.3f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.45f, 0.5f), new Vector3(0.12f, 0.08f, 0.08f), new Color(0.9f, 0.3f, 0.35f));
            for (var i = 0; i < 8; i++)
            {
                var s = i < 4 ? -1f : 1f;
                var z = 0.35f - (i % 4) * 0.22f;
                var leg = Pivot("Leg" + i, p, new Vector3(s * 0.25f, 0.55f, z));
                P(PrimitiveType.Capsule, leg, new Vector3(s * 0.3f, -0.1f, 0f), new Vector3(0.07f, 0.3f, 0.07f), Dark(c, 0.6f), rz: s * 60f);
            }
            HeightM = 0.9f;
        }

        // Baiacu: bola laranja; pivô Spikes aparece quando incha.
        private void Puffer(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0f), Vector3.one * 0.85f, c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.38f, 0.12f), new Vector3(0.65f, 0.5f, 0.6f), Light(c, 0.55f));
            Eyes(p, 0.65f, 0.38f, 0.18f, 0.18f, Dark(c, 0.3f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.45f, 0.43f), new Vector3(0.18f, 0.12f, 0.08f), Dark(c, 0.4f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, -0.48f), new Vector3(0.06f, 0.35f, 0.25f), Dark(c, 0.8f));
            var spikes = Pivot("Spikes", p, new Vector3(0f, 0.5f, 0f));
            for (var i = 0; i < 10; i++)
            {
                var a = i * 36f;
                var dir = Quaternion.Euler(i % 2 == 0 ? 30f : -30f, a, 0f) * Vector3.forward;
                var t = Cone(spikes, dir * 0.38f, new Vector3(0.1f, 0.22f, 0.1f), new Color(1f, 0.95f, 0.8f));
                t.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            }
            spikes.gameObject.SetActive(false);
            HeightM = 0.95f;
        }

        // ---------- Comportamento ----------

        // Cavaleiro: robô de capacete com pluma e um escudo grande na frente (pivô Shield); costas abertas sem escudo.
        private void Knight(Transform p, Color c)
        {
            Kid(p, Steel, 1.4f);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 1.4f, 0f), new Vector3(0.58f, 0.12f, 0.58f), Steel);
            P(PrimitiveType.Capsule, p, new Vector3(0f, 1.65f, -0.05f), new Vector3(0.12f, 0.25f, 0.4f), c);
            // Escudo baixo o bastante para a cara brava aparecer por cima; bolota dourada no meio.
            var shield = Pivot("Shield", p, new Vector3(0f, 0.5f, 0.45f));
            P(PrimitiveType.Cube, shield, Vector3.zero, new Vector3(0.9f, 0.8f, 0.1f), c);
            P(PrimitiveType.Cube, shield, new Vector3(0f, 0f, 0.03f), new Vector3(0.75f, 0.65f, 0.06f), Dark(c, 0.8f));
            P(PrimitiveType.Sphere, shield, new Vector3(0f, 0f, 0.07f), new Vector3(0.3f, 0.3f, 0.12f), new Color(1f, 0.82f, 0.15f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.6f, -0.3f), new Vector3(0.35f, 0.35f, 0.15f), new Color(1f, 0.45f, 0.55f));
            HeightM = 1.75f;
        }

        // Mímico: disfarçado de porca dourada girando (pivô Disguise); acordado, vira baú de dentes com pernas (pivô Real).
        private void Mimic(Transform p, Color c)
        {
            var d = Pivot("Disguise", p, new Vector3(0f, 0.6f, 0f));
            P(PrimitiveType.Cylinder, d, Vector3.zero, new Vector3(0.7f, 0.12f, 0.7f), c, rx: 90f);
            P(PrimitiveType.Cylinder, d, Vector3.zero, new Vector3(0.3f, 0.14f, 0.3f), Dark(c, 0.6f), rx: 90f);
            var r = Pivot("Real", p, Vector3.zero);
            P(PrimitiveType.Cube, r, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 0.45f, 0.7f), new Color(0.6f, 0.38f, 0.2f));
            var lid = Pivot("Lid", r, new Vector3(0f, 0.72f, -0.35f));
            P(PrimitiveType.Cube, lid, new Vector3(0f, 0.12f, 0.35f), new Vector3(0.92f, 0.25f, 0.72f), new Color(0.6f, 0.38f, 0.2f));
            P(PrimitiveType.Cube, lid, new Vector3(0f, 0.12f, 0.35f), new Vector3(0.95f, 0.08f, 0.75f), c);
            for (var i = 0; i < 4; i++) Cone(r, new Vector3(-0.3f + i * 0.2f, 0.72f, 0.34f), new Vector3(0.1f, 0.15f, 0.06f), Color.white, rx: 180f);
            P(PrimitiveType.Cube, r, new Vector3(0f, 0.74f, 0f), new Vector3(0.85f, 0.05f, 0.62f), new Color(0.9f, 0.3f, 0.35f));
            Eyes(lid, 0.4f, 0.5f, 0.18f, 0.16f, Dark(c, 0.3f));
            foreach (var s in new[] { -1f, 1f }) P(PrimitiveType.Capsule, r, new Vector3(s * 0.3f, 0.15f, 0f), new Vector3(0.14f, 0.18f, 0.14f), new Color(0.45f, 0.3f, 0.15f));
            r.gameObject.SetActive(false);
            HeightM = 1f;
        }

        // Apitador: robozinho azul de quepe com um apito grande na boca (pivô Whistle).
        private void Whistler(Transform p, Color c)
        {
            Kid(p, c, 1.2f);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 1.22f, 0.05f), new Vector3(0.5f, 0.08f, 0.6f), Dark(c, 0.5f));
            var w = Pivot("Whistle", p, new Vector3(0f, 0.9f, 0.3f));
            P(PrimitiveType.Capsule, w, new Vector3(0f, 0f, 0.1f), new Vector3(0.14f, 0.12f, 0.14f), new Color(1f, 0.82f, 0.15f), rx: 90f);
            P(PrimitiveType.Sphere, w, new Vector3(0f, 0f, 0.22f), Vector3.one * 0.18f, new Color(1f, 0.82f, 0.15f));
            HeightM = 1.3f;
        }

        // Médico: robô branco com cruz verde e uma maleta (a cor verde é a da cura).
        private void Medic(Transform p, Color c)
        {
            var green = new Color(0.2f, 0.85f, 0.35f);
            Kid(p, c, 1.2f);
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.55f, 0.3f), new Vector3(0.3f, 0.09f, 0.05f), green);
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.55f, 0.3f), new Vector3(0.09f, 0.3f, 0.05f), green);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 1.2f, 0f), new Vector3(0.42f, 0.1f, 0.42f), c);
            P(PrimitiveType.Cube, p, new Vector3(0f, 1.2f, 0.2f), new Vector3(0.12f, 0.04f, 0.04f), green);
            P(PrimitiveType.Cube, p, new Vector3(0.42f, 0.45f, 0.1f), new Vector3(0.25f, 0.2f, 0.12f), green);
            HeightM = 1.3f;
        }

        // Castor: marrom de dentões, rabo de remo, e um tronco no ombro.
        private void Beaver(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.55f, 0f), new Vector3(0.8f, 0.9f, 0.75f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.95f, 0.15f), Vector3.one * 0.55f, c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.85f, 0.38f), new Vector3(0.35f, 0.25f, 0.2f), Light(c, 0.5f));
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.72f, 0.45f), new Vector3(0.16f, 0.14f, 0.04f), Color.white);
            Eyes(p, 1.05f, 0.38f, 0.13f, 0.13f, Dark(c, 0.3f));
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.15f, -0.6f), new Vector3(0.45f, 0.08f, 0.6f), Dark(c, 0.45f));
            P(PrimitiveType.Cylinder, p, new Vector3(0.35f, 1.15f, -0.1f), new Vector3(0.18f, 0.5f, 0.18f), new Color(0.6f, 0.42f, 0.22f), rx: 90f);
            HeightM = 1.25f;
        }

        // Lutador de sumô: barrigão rosa, faixa azul na cintura, coque no alto da cabeça.
        private void Sumo(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.75f, 0f), new Vector3(1.4f, 1.3f, 1.2f), c);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.12f, 1.15f), new Color(0.2f, 0.35f, 0.85f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.5f, 0.1f), Vector3.one * 0.6f, c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.85f, 0f), Vector3.one * 0.22f, new Color(0.15f, 0.1f, 0.1f));
            Eyes(p, 1.55f, 0.38f, 0.12f, 0.13f, new Color(0.15f, 0.1f, 0.1f));
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Capsule, p, new Vector3(s * 0.72f, 0.9f, 0.1f), new Vector3(0.3f, 0.35f, 0.3f), c, rz: s * 30f);
                var leg = Leg(s < 0 ? RigJoint.LegL : RigJoint.LegR, p, new Vector3(s * 0.35f, 0.33f, 0f), out var o);
                P(PrimitiveType.Capsule, leg, new Vector3(s * 0.35f, 0.15f, 0f) + o, new Vector3(0.35f, 0.18f, 0.35f), c);
            }
            HeightM = 2f;
        }

        // Palhaço-balão: bexiga rosa de bolinhas com nariz vermelho e chapéu de festa (incha antes de estourar).
        private void Popper(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.7f, 0f), new Vector3(1f, 1.1f, 1f), c);
            foreach (var a in new[] { new Vector3(0.35f, 0.9f, 0.3f), new Vector3(-0.4f, 0.5f, 0.25f), new Vector3(0.2f, 0.35f, -0.4f), new Vector3(-0.2f, 1.1f, -0.3f) })
                P(PrimitiveType.Sphere, p, a, Vector3.one * 0.2f, new Color(1f, 0.95f, 0.3f));
            Eyes(p, 0.85f, 0.45f, 0.17f, 0.18f, Dark(c, 0.3f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.68f, 0.52f), Vector3.one * 0.2f, new Color(0.95f, 0.15f, 0.15f));
            Cone(p, new Vector3(0f, 1.22f, 0f), new Vector3(0.4f, 0.5f, 0.4f), new Color(0.3f, 0.8f, 0.95f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.74f, 0f), Vector3.one * 0.14f, new Color(1f, 0.95f, 0.3f));
            HeightM = 1.75f;
        }

        // Dupla do arremesso: um grandão de luvas (pivô Thrower) e o pequenino de capacete (pivô Buddy) nas mãos dele.
        private void Tossers(Transform p, Color c)
        {
            var t = Pivot("Thrower", p, Vector3.zero);
            Kid(t, c, 1.5f);
            foreach (var s in new[] { -1f, 1f }) P(PrimitiveType.Sphere, t, new Vector3(s * 0.4f, 1.3f, 0.1f), Vector3.one * 0.28f, new Color(0.95f, 0.3f, 0.3f));
            var b = Pivot("Buddy", p, new Vector3(0f, 1.45f, 0.1f));
            P(PrimitiveType.Sphere, b, new Vector3(0f, 0.25f, 0f), Vector3.one * 0.5f, new Color(1f, 0.8f, 0.2f));
            P(PrimitiveType.Sphere, b, new Vector3(0f, 0.36f, -0.02f), new Vector3(0.52f, 0.3f, 0.52f), new Color(0.95f, 0.3f, 0.3f));
            Eyes(b, 0.28f, 0.22f, 0.09f, 0.11f, Color.black);
            HeightM = 1.5f;
        }

        // Torre de três: três robôs redondos empilhados (pivôs Top, Mid, Low), cada um de uma cor.
        private void Stack(Transform p, Color c)
        {
            var colors = new[] { c, new Color(0.3f, 0.75f, 0.95f), new Color(0.6f, 0.9f, 0.3f) };
            var names = new[] { "Low", "Mid", "Top" };
            for (var i = 0; i < 3; i++)
            {
                var b = Pivot(names[i], p, new Vector3(0f, i * 0.75f, 0f));
                P(PrimitiveType.Sphere, b, new Vector3(0f, 0.38f, 0f), new Vector3(0.8f, 0.75f, 0.75f), colors[i]);
                Eyes(b, 0.45f, 0.33f, 0.14f, 0.15f, Dark(colors[i], 0.3f));
                foreach (var s in new[] { -1f, 1f }) P(PrimitiveType.Sphere, b, new Vector3(s * 0.42f, 0.4f, 0f), Vector3.one * 0.2f, Dark(colors[i]));
            }
            HeightM = 2.25f;
        }

        // Ventilador: robô com um ventilador enorme no peito (pivô Fan) que gira para soprar ou chupar.
        private void Blower(Transform p, Color c)
        {
            Kid(p, c, 1.4f);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.7f, 0.32f), new Vector3(1f, 0.08f, 1f), Steel, rx: 90f);
            var fan = Pivot("Fan", p, new Vector3(0f, 0.7f, 0.4f));
            for (var i = 0; i < 4; i++)
            {
                var blade = P(PrimitiveType.Cube, fan, Vector3.zero, new Vector3(0.18f, 0.85f, 0.03f), Light(c, 0.5f));
                blade.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
            }
            P(PrimitiveType.Sphere, fan, new Vector3(0f, 0f, 0.03f), Vector3.one * 0.18f, new Color(1f, 0.82f, 0.15f));
            HeightM = 1.6f;
        }

        // ---------- Grandes ----------

        // Cabeça de centopeia: verde de antenas e queixo de pinça (os gomos são "segment").
        private void Centipede(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.6f, 0f), new Vector3(1.1f, 1f, 1f), c);
            Eyes(p, 0.8f, 0.42f, 0.22f, 0.22f, Dark(c, 0.3f));
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Capsule, p, new Vector3(s * 0.25f, 1.25f, 0.1f), new Vector3(0.06f, 0.3f, 0.06f), Dark(c, 0.5f), rz: -s * 25f);
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.38f, 1.5f, 0.1f), Vector3.one * 0.14f, new Color(1f, 0.5f, 0.2f));
                Cone(p, new Vector3(s * 0.2f, 0.35f, 0.45f), new Vector3(0.12f, 0.3f, 0.12f), Dark(c, 0.4f), rx: 90f, rz: s * 20f);
            }
            HeightM = 1.2f;
        }

        // Gomo da centopeia: bola com perninhas.
        private void Segment(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0f), new Vector3(0.95f, 0.85f, 0.85f), c);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.55f, 0f), new Vector3(0.97f, 0.05f, 0.87f), Light(c, 0.4f), rx: 90f);
            foreach (var s in new[] { -1f, 1f }) P(PrimitiveType.Capsule, p, new Vector3(s * 0.5f, 0.15f, 0f), new Vector3(0.08f, 0.2f, 0.08f), Dark(c, 0.5f), rz: s * 30f);
            HeightM = 0.95f;
        }

        // Polvo: cabeça enorme roxa com olhos e quatro braços em pivôs Arm0..Arm3 (sobem antes de bater).
        private void Octopus(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.1f, 0f), new Vector3(1.6f, 1.8f, 1.5f), c);
            foreach (var a in new[] { new Vector3(0.4f, 1.6f, 0.5f), new Vector3(-0.5f, 1.3f, 0.5f), new Vector3(0.2f, 1.9f, -0.3f) })
                P(PrimitiveType.Sphere, p, a, Vector3.one * 0.22f, Light(c, 0.4f));
            Eyes(p, 1f, 0.68f, 0.32f, 0.32f, Dark(c, 0.3f));
            for (var i = 0; i < 4; i++)
            {
                var y = i * 90f + 45f;
                var arm = Pivot("Arm" + i, p, Quaternion.Euler(0f, y, 0f) * new Vector3(0f, 0.3f, 0.7f));
                arm.localRotation = Quaternion.Euler(0f, y, 0f);
                for (var k = 0; k < 3; k++)
                    P(PrimitiveType.Sphere, arm, new Vector3(0f, 0.05f, 0.35f + k * 0.45f), new Vector3(0.45f - k * 0.08f, 0.4f - k * 0.07f, 0.55f), k == 2 ? Light(c, 0.3f) : c);
            }
            HeightM = 2f;
        }

        // Golem: blocos de pedra com rachaduras que brilham e um braço que carrega a pedra (pivô Held).
        private void Golem(Transform p, Color c)
        {
            var glow = new Color(0.4f, 0.95f, 1f);
            P(PrimitiveType.Cube, p, new Vector3(0f, 1.1f, 0f), new Vector3(1.4f, 1.1f, 0.9f), c);
            P(PrimitiveType.Cube, p, new Vector3(0f, 1.95f, 0.05f), new Vector3(0.8f, 0.6f, 0.7f), Light(c, 0.15f));
            Eyes(p, 2f, 0.42f, 0.18f, 0.2f, Dark(c, 0.4f));
            P(PrimitiveType.Cube, p, new Vector3(0.2f, 1.15f, 0.46f), new Vector3(0.08f, 0.6f, 0.02f), glow, rz: 20f);
            foreach (var s in new[] { -1f, 1f })
            {
                var leg = Leg(s < 0 ? RigJoint.LegL : RigJoint.LegR, p, new Vector3(s * 0.4f, 0.6f, 0f), out var o);
                P(PrimitiveType.Cube, leg, new Vector3(s * 0.4f, 0.3f, 0f) + o, new Vector3(0.45f, 0.6f, 0.55f), Dark(c, 0.75f));
                var arm = Pivot(s < 0 ? "ArmL" : "Arm", p, new Vector3(s * 0.9f, 1.4f, 0f));
                P(PrimitiveType.Cube, arm, new Vector3(0f, -0.4f, 0f), new Vector3(0.4f, 0.9f, 0.45f), c);
            }
            var held = Pivot("Held", Get("Arm"), new Vector3(0f, -0.95f, 0.1f));
            P(PrimitiveType.Sphere, held, Vector3.zero, Vector3.one * 0.6f, new Color(0.6f, 0.58f, 0.55f));
            held.gameObject.SetActive(false);
            HeightM = 2.3f;
        }

        // Baleia das nuvens: branco-azulada, enorme, de barriga listrada e um esguicho (pivô Spout) no alto.
        private void Cloudwhale(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1f, 0f), new Vector3(1.8f, 1.5f, 3f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.65f, 0.3f), new Vector3(1.5f, 0.8f, 2.4f), new Color(0.6f, 0.75f, 0.95f));
            Eyes(p, 1.15f, 1.25f, 0.55f, 0.25f, Dark(c, 0.35f));
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.75f, 1.4f), new Vector3(1f, 0.08f, 0.1f), Dark(c, 0.4f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.2f, -1.7f), new Vector3(1.6f, 0.15f, 0.7f), c);
            Wings(p, 0.8f, 0.3f, 1.1f, 0.5f, Light(c, 0.1f));
            var spout = Pivot("Spout", p, new Vector3(0f, 1.8f, 0.4f));
            foreach (var a in new[] { new Vector3(0f, 0.3f, 0f), new Vector3(-0.25f, 0.6f, 0f), new Vector3(0.25f, 0.6f, 0f) })
                P(PrimitiveType.Sphere, spout, a, Vector3.one * 0.35f, new Color(0.7f, 0.9f, 1f));
            spout.gameObject.SetActive(false);
            HeightM = 1.8f;
        }

        // ---------- Chefões novos ----------

        // Iéti: peludo branco de cara azul, braços compridos e chifrinhos.
        private void Yeti(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.9f, 0f), new Vector3(1.3f, 1.5f, 1.1f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.25f, 0.38f), new Vector3(0.7f, 0.55f, 0.4f), new Color(0.5f, 0.7f, 0.95f));
            Eyes(p, 1.35f, 0.58f, 0.15f, 0.17f, new Color(0.2f, 0.3f, 0.5f));
            P(PrimitiveType.Cube, p, new Vector3(0f, 1.08f, 0.58f), new Vector3(0.35f, 0.06f, 0.04f), new Color(0.2f, 0.3f, 0.5f));
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Capsule, p, new Vector3(s * 0.75f, 0.8f, 0.15f), new Vector3(0.35f, 0.6f, 0.35f), c, rz: s * 12f);
                Cone(p, new Vector3(s * 0.3f, 1.6f, 0f), new Vector3(0.14f, 0.3f, 0.14f), new Color(0.75f, 0.85f, 0.95f), rz: -s * 25f);
            }
            HeightM = 1.75f;
        }

        // Minhocão da areia: tubo listrado de boca redonda.
        private void Sandworm(Transform p, Color c)
        {
            for (var i = 0; i < 4; i++) P(PrimitiveType.Sphere, p, new Vector3(0f, 0.35f + i * 0.5f, -i * 0.05f), new Vector3(1f - i * 0.05f, 0.6f, 1f - i * 0.05f), i % 2 == 0 ? c : Light(c, 0.3f));
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 1.8f, 0.42f), new Vector3(0.55f, 0.05f, 0.55f), new Color(0.6f, 0.15f, 0.2f), rx: 70f);
            Eyes(p, 2.05f, 0.35f, 0.25f, 0.2f, Dark(c, 0.3f));
            HeightM = 2.2f;
        }

        // Rainha vaga-lume: corpo escuro, barriga que brilha (pivô Glow) e asas.
        private void Firefly(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.7f, 0.2f), new Vector3(0.8f, 0.8f, 0.9f), c);
            Eyes(p, 0.85f, 0.6f, 0.2f, 0.22f, Light(c, 0.3f));
            var glow = Pivot("Glow", p, new Vector3(0f, 0.6f, -0.5f));
            P(PrimitiveType.Sphere, glow, Vector3.zero, new Vector3(0.85f, 0.8f, 1f), new Color(1f, 1f, 0.45f));
            Wings(p, 1f, 0f, 1f, 0.45f, new Color(0.8f, 0.9f, 1f));
            foreach (var s in new[] { -1f, 1f }) P(PrimitiveType.Capsule, p, new Vector3(s * 0.15f, 1.2f, 0.45f), new Vector3(0.05f, 0.2f, 0.05f), Dark(c), rz: -s * 25f);
            HeightM = 1.2f;
        }

        // Dupla de chefões: dois irmãos de concha (pivôs Left/Right) — um azul, outro laranja; a concha fecha quem descansa.
        private void Duo(Transform p, Color c)
        {
            var colors = new[] { c, new Color(1f, 0.55f, 0.2f) };
            for (var i = 0; i < 2; i++)
            {
                var b = Pivot(i == 0 ? "Left" : "Right", p, new Vector3(i == 0 ? -1.2f : 1.2f, 0f, 0f));
                Kid(b, colors[i], 1.4f);
                var shell = Pivot("Shell" + i, b, Vector3.zero);
                P(PrimitiveType.Sphere, shell, new Vector3(0f, 0.6f, 0f), new Vector3(1.1f, 1.3f, 1.1f), Dark(colors[i], 0.6f));
                P(PrimitiveType.Cylinder, shell, new Vector3(0f, 0.6f, 0f), new Vector3(1.12f, 0.06f, 1.12f), Light(colors[i], 0.4f));
                shell.gameObject.SetActive(false);
            }
            HeightM = 1.45f;
        }

        // Robô-máquina: caixa de metal com braços-canhão (pivôs ArmL/ArmR), antena (pivô Antenna) e esteiras (pivô Tracks).
        private const float RobotFaceY = 1f;      // m: altura do meio da tela na caixa do robô
        private const float RobotFaceZ = 0.45f;   // m: a face da frente da caixa (0,9 m de fundo)

        private void Robot(Transform p, Color c)
        {
            var red = new Color(0.9f, 0.25f, 0.2f);
            var tracks = Pivot("Tracks", p, Vector3.zero);
            foreach (var s in new[] { -1f, 1f }) P(PrimitiveType.Cube, tracks, new Vector3(s * 0.45f, 0.2f, 0f), new Vector3(0.35f, 0.4f, 1.1f), new Color(0.25f, 0.25f, 0.3f));
            // Máquina: canto mole pequeno, senão a tela e os olhos ficam soltos na frente de uma almofada.
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 1f, 0.9f), c, corner: MachineCornerFraction);
            // A cara (tela e olhos) mora num pivô colado na frente da caixa. Solta no tronco, a tela virava "cabeça":
            // girava em volta do pescoço e entrava na caixa quando o robô olhava de lado, e caía no jeito fraco.
            var face = Pivot("Face", p, new Vector3(0f, RobotFaceY, RobotFaceZ));
            P(PrimitiveType.Cube, face, new Vector3(0f, 0f, 0.01f), new Vector3(0.8f, 0.45f, 0.02f), new Color(0.2f, 0.25f, 0.35f));
            Eyes(face, 0.05f, 0.03f, 0.2f, 0.18f, red);
            foreach (var s in new[] { -1f, 1f })
            {
                var arm = Pivot(s < 0 ? "ArmL" : "ArmR", p, new Vector3(s * 0.75f, 1.05f, 0f));
                P(PrimitiveType.Cylinder, arm, new Vector3(0f, 0f, 0.3f), new Vector3(0.3f, 0.4f, 0.3f), Steel, rx: 90f);
                P(PrimitiveType.Cylinder, arm, new Vector3(0f, 0f, 0.7f), new Vector3(0.2f, 0.05f, 0.2f), red, rx: 90f);
            }
            var ant = Pivot("Antenna", p, new Vector3(0f, 1.45f, 0f));
            if (Vida.On) _antenna = ant;
            P(PrimitiveType.Cylinder, ant, new Vector3(0f, 0.25f, 0f), new Vector3(0.05f, 0.25f, 0.05f), Steel);
            P(PrimitiveType.Sphere, ant, new Vector3(0f, 0.55f, 0f), Vector3.one * 0.18f, red);
            HeightM = 1.5f;
        }

        // Geleca: gota verde translúcida de olhos grandes, com um brilho em cima.
        private void Slime(Transform p, Color c)
        {
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.45f, 0f), new Vector3(1.2f, 0.9f, 1.2f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.15f, 0f), new Vector3(1.35f, 0.3f, 1.35f), Dark(c, 0.8f));
            P(PrimitiveType.Sphere, p, new Vector3(0.25f, 0.75f, 0.25f), Vector3.one * 0.2f, Light(c, 0.7f));
            Eyes(p, 0.6f, 0.5f, 0.2f, 0.22f, Dark(c, 0.3f));
            HeightM = 0.9f;
        }
    }
}
