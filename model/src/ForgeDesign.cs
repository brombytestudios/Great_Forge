// Modelle der Great Forge fuer den kopierten Mesh-Baukasten (model\kit: Geometry, DesignKit, Surfaces, MeshBuild).
// Ohne Unity/Drawing: das Plugin und die Vorschau kompilieren dieselbe Datei.
// Masse in Metern, Boden y = 0, Vorderseite +z. Grundflaeche hoechstens 3,0 x 2,0 m (x -1,5..1,5, z -1..1), Hoehe <= 2,8 m.
// Teile (Model.Part): 0 = immer sichtbar, 2..7 = Beschlaege, die ab dieser Stufe erscheinen (Bronze, Eisen, Silber und
// Kristall, Schwarzmetall und Leinen, Marmor und Eitr, Flammetall). Das Plugin blendet sie je Stufe ein (ForgeModel.ShowTier).
// Entwuerfe: A "Smithy alcove" (Pultdach), B "Open hearth" (offene Esse, hoher Kamin), C "Runic forge" (runde Esse mit Runen).
using System;
using System.Collections.Generic;

namespace GreatForgeModel
{
    public sealed class ForgeAnchors
    {
        public V3 Fire, Smoke, Anvil, Runes;
    }

    static partial class Designs
    {
        public const float HalfX = 1.5f, HalfZ = 1.0f, MaxY = 2.8f;

        static V3 DirDeg(double deg) { double r = deg * Math.PI / 180; return new V3((float)Math.Cos(r), 0, (float)Math.Sin(r)); }

        // Flacher Strich von a nach b auf einer Flaeche mit Normale n (Runen, Adern).
        static void Stroke(Model m, V3 a, V3 b, V3 n, float width, float thick, int mat)
        {
            V3 d = b - a; float len = d.Len;
            V3 al = d.N, ac = V3.Cross(n.N, al).N;
            m.Box(Xf.FromAxes((a + b) * 0.5f, al, n.N, ac), new V3(len + width * 0.6f, thick, width), mat, 0f);
        }

        public static Model Forge(char draft, int tier, out ForgeAnchors a)
        {
            switch (draft)
            {
                case 'B': return ForgeB(tier, out a);
                case 'C': return ForgeC(tier, out a);
                default: return ForgeA(tier, out a);
            }
        }

        // Teile 2..tier werden gebaut (tier = 7: alle, fuer das Plugin).
        static bool T(Model m, int tier, int need)
        {
            if (need > tier) return false;
            m.Part = need;
            return true;
        }

        // ================= Entwurf A: Schmiede-Nische mit Pultdach =================
        public static Model ForgeA(int tier, out ForgeAnchors a)
        {
            Model m = new Model { Name = "A_Schmiede-Nische", Title = "A  Smithy alcove" };
            a = new ForgeAnchors();
            Floor(m, 101);
            BackWall(m, -1.42f, 1.42f, -0.90f, 1.98f, 102);
            Lean(m, 103);
            // Esse links hinten, Kamin darueber durch das Dach
            V3 hc = P(-0.95f, 0f, -0.33f);
            Hearth(m, hc, 0.98f, 0.88f, 0.80f, 104, a);
            Hood(m, P(hc.X, 1.12f, hc.Z - 0.05f), 0.98f, 0.86f, 0.50f, 0.46f, 0.60f);
            float ctop = MaxY - 0.12f;
            Chimney(m, P(hc.X, 1.72f, hc.Z - 0.07f), 0.50f, ctop, 105);
            a.Smoke = P(hc.X, ctop, hc.Z - 0.07f);
            Bellows(m, P(-1.05f, 0f, 0.42f), 270f, 106);
            // Amboss in der Mitte vorn
            Anvil(m, P(0.05f, 0f, 0.36f), -8f, 107, a);
            // Werkbank rechts an der Rueckwand, Werkzeugwand darueber
            Bench(m, P(0.93f, 0f, -0.50f), 0f, 1.0f, 0.52f, 108);
            ToolWall(m, P(0.93f, 0f, -0.86f), 0.98f, 109);
            // Waffenfass und Runenstein in der Mitte hinten
            WeaponBarrel(m, P(-0.17f, 0f, -0.58f), 110);
            RuneStone(m, P(-0.17f, 1.38f, -0.80f), 0.40f, 0.52f, 111, a);
            // Ruestungsstaender vorn rechts
            ArmorStand(m, P(1.08f, 0f, 0.42f), -25f, 112);

            // --- Stufen ---
            if (T(m, tier, 2)) { HearthBronze(m, hc, 0.98f, 0.88f, 0.80f); ChimneyBands(m, P(hc.X, 0f, hc.Z - 0.07f), 0.50f, new[] { 2.05f, 2.45f }, M.Bronze); BenchRivets(m, P(0.93f, 0f, -0.50f), 1.0f, 0.52f); }
            if (T(m, tier, 3)) { HoodBands(m, P(hc.X, 1.12f, hc.Z - 0.05f), 0.98f, 0.86f, 0.50f, 0.46f, 0.60f, M.Iron); HangingChain(m, P(0.05f, 2.08f, 0.30f), 0.55f); PostBrackets(m, 1.40f, 0.86f, 1.98f); }
            if (T(m, tier, 4)) { RuneFrame(m, P(-0.17f, 1.38f, -0.80f), 0.40f, 0.52f, M.Silver); CrystalCluster(m, P(-0.17f, 1.66f, -0.80f), 401); Pelt(m, P(0.93f, 0.88f, -0.50f), 1.0f, 0.52f); }
            if (T(m, tier, 5)) { Banner(m, P(0.24f, 1.92f, -0.80f), 0.32f, 0.56f); HoodBands(m, P(hc.X, 1.12f, hc.Z - 0.05f), 0.98f, 0.86f, 0.50f, 0.46f, 0.60f, M.BlackMetal, 0.30f); }
            if (T(m, tier, 6)) { HearthMarble(m, hc, 0.98f, 0.88f, 0.80f); RuneGlow(m, P(-0.17f, 1.38f, -0.80f), 0.52f); EitrVials(m, P(0.62f, 0.88f, -0.62f)); }
            if (T(m, tier, 7)) { AnvilFlametal(m, P(0.05f, 0f, 0.36f), -8f); ChimneyCrown(m, P(hc.X, ctop, hc.Z - 0.07f), 0.50f); HearthVeins(m, hc, 0.98f, 0.88f, 0.80f); }
            m.Part = 0;
            Lights(m, tier, a);
            return m;
        }

        // ================= Entwurf B: offene Esse mit hohem Kamin =================
        public static Model ForgeB(int tier, out ForgeAnchors a)
        {
            Model m = new Model { Name = "B_Offene-Esse", Title = "B  Open hearth" };
            a = new ForgeAnchors();
            Floor(m, 201);
            // Esse mittig hinten, breit, Kamin mit Strebepfeilern
            V3 hc = P(-0.10f, 0f, -0.42f);
            Hearth(m, hc, 1.20f, 0.95f, 0.78f, 204, a);
            Hood(m, P(hc.X, 1.10f, hc.Z - 0.02f), 1.18f, 0.92f, 0.56f, 0.50f, 0.66f);
            float ctop = MaxY - 0.06f;
            Chimney(m, P(hc.X, 1.76f, hc.Z - 0.04f), 0.56f, ctop, 205);
            Buttress(m, P(hc.X - 0.70f, 0f, hc.Z - 0.18f), 1.55f, 206);
            Buttress(m, P(hc.X + 0.70f, 0f, hc.Z - 0.18f), 1.55f, 207);
            a.Smoke = P(hc.X, ctop, hc.Z - 0.04f);
            Bellows(m, P(-1.00f, 0f, -0.05f), 180f, 208);
            Anvil(m, P(-0.55f, 0f, 0.46f), 12f, 209, a);
            Bench(m, P(1.12f, 0f, 0.05f), 90f, 1.15f, 0.50f, 210);
            ToolRackFree(m, P(1.12f, 0f, -0.68f), 0.62f, 211);
            WeaponBarrel(m, P(0.48f, 0f, 0.62f), 212);
            ArmorStand(m, P(-1.20f, 0f, 0.55f), 30f, 213);
            RuneStone(m, P(hc.X, 1.95f, hc.Z + 0.25f), 0.36f, 0.42f, 214, a);

            if (T(m, tier, 2)) { HearthBronze(m, hc, 1.20f, 0.95f, 0.78f); ChimneyBands(m, P(hc.X, 0f, hc.Z - 0.04f), 0.56f, new[] { 2.25f, 2.60f }, M.Bronze); BenchRivets90(m, P(1.12f, 0f, 0.05f), 1.15f, 0.50f); }
            if (T(m, tier, 3)) { HoodBands(m, P(hc.X, 1.10f, hc.Z - 0.02f), 1.18f, 0.92f, 0.56f, 0.50f, 0.66f, M.Iron); ButtressStraps(m, hc); }
            if (T(m, tier, 4)) { RuneFrame(m, P(hc.X, 1.95f, hc.Z + 0.25f), 0.36f, 0.42f, M.Silver); CrystalCluster(m, P(hc.X - 0.70f, 1.62f, hc.Z - 0.18f), 402); CrystalCluster(m, P(hc.X + 0.70f, 1.62f, hc.Z - 0.18f), 403); Pelt90(m, P(1.12f, 0.88f, 0.05f), 1.15f, 0.50f); }
            if (T(m, tier, 5)) { BannerPole(m, P(-1.36f, 0f, -0.88f), 2.25f, 0.36f, 0.62f); HoodBands(m, P(hc.X, 1.10f, hc.Z - 0.02f), 1.18f, 0.92f, 0.56f, 0.50f, 0.66f, M.BlackMetal, 0.30f); }
            if (T(m, tier, 6)) { HearthMarble(m, hc, 1.20f, 0.95f, 0.78f); RuneGlow(m, P(hc.X, 1.95f, hc.Z + 0.25f), 0.42f); EitrVials(m, P(0.92f, 0.88f, 0.40f)); }
            if (T(m, tier, 7)) { AnvilFlametal(m, P(-0.55f, 0f, 0.46f), 12f); ChimneyCrown(m, P(hc.X, ctop, hc.Z - 0.04f), 0.56f); HearthVeins(m, hc, 1.20f, 0.95f, 0.78f); }
            m.Part = 0;
            Lights(m, tier, a);
            return m;
        }

        // ================= Entwurf C: Runen-Schmiede (runde Esse, Marmorsaeulen) =================
        public static Model ForgeC(int tier, out ForgeAnchors a)
        {
            Model m = new Model { Name = "C_Runen-Schmiede", Title = "C  Runic forge" };
            a = new ForgeAnchors();
            Floor(m, 301);
            V3 hc = P(0f, 0f, -0.37f);
            RoundHearth(m, hc, 0.58f, 0.74f, 304, a);
            Hood(m, P(hc.X, 1.12f, hc.Z), 1.05f, 0.92f, 0.52f, 0.50f, 0.62f);
            float ctop = MaxY - 0.06f;
            Chimney(m, P(hc.X, 1.74f, hc.Z - 0.02f), 0.52f, ctop, 305);
            a.Smoke = P(hc.X, ctop, hc.Z - 0.02f);
            // zwei Runensaeulen rechts und links der Esse, mit Querbalken
            Pillar(m, P(-0.95f, 0f, -0.70f), 2.15f, 306);
            Pillar(m, P(0.95f, 0f, -0.70f), 2.15f, 307);
            B(m, 0f, 2.20f, -0.70f, 2.20f, 0.16f, 0.22f, M.Beam, 0.02f);
            RuneStone(m, P(-0.95f, 1.45f, -0.57f), 0.26f, 0.36f, 308, a);
            RuneStone(m, P(0.95f, 1.45f, -0.57f), 0.26f, 0.36f, 309, null);
            Anvil(m, P(0f, 0f, 0.52f), 0f, 310, a);
            Bench(m, P(1.08f, 0f, 0.15f), 90f, 0.95f, 0.46f, 311);
            Bellows(m, P(-0.62f, 0f, 0.05f), 214f, 312);
            ArmorStand(m, P(-1.18f, 0f, 0.62f), 25f, 313);
            WeaponRackSmall(m, P(-1.20f, 0f, -0.20f), 314);

            if (T(m, tier, 2)) { RoundBronze(m, hc, 0.58f, 0.74f); ChimneyBands(m, P(hc.X, 0f, hc.Z - 0.02f), 0.52f, new[] { 2.28f, 2.56f }, M.Bronze); PillarBands(m, -0.95f, -0.70f, M.Bronze, 0.55f); PillarBands(m, 0.95f, -0.70f, M.Bronze, 0.55f); }
            if (T(m, tier, 3)) { HoodBands(m, P(hc.X, 1.12f, hc.Z), 1.05f, 0.92f, 0.52f, 0.50f, 0.62f, M.Iron); HangingChain(m, P(0.55f, 2.12f, -0.70f), 0.70f); }
            if (T(m, tier, 4)) { RuneFrame(m, P(-0.95f, 1.45f, -0.57f), 0.26f, 0.36f, M.Silver); RuneFrame(m, P(0.95f, 1.45f, -0.57f), 0.26f, 0.36f, M.Silver); CrystalCluster(m, P(-0.95f, 2.30f, -0.70f), 404); CrystalCluster(m, P(0.95f, 2.30f, -0.70f), 405); }
            if (T(m, tier, 5)) { BannerBetween(m, P(0f, 2.12f, -0.62f), 0.55f, 0.70f); PillarBands(m, -0.95f, -0.70f, M.BlackMetal, 1.75f); PillarBands(m, 0.95f, -0.70f, M.BlackMetal, 1.75f); }
            if (T(m, tier, 6)) { RoundMarble(m, hc, 0.58f, 0.74f); RuneGlow(m, P(-0.95f, 1.45f, -0.57f), 0.36f); RuneGlow(m, P(0.95f, 1.45f, -0.57f), 0.36f); }
            if (T(m, tier, 7)) { AnvilFlametal(m, P(0f, 0f, 0.52f), 0f); ChimneyCrown(m, P(hc.X, ctop, hc.Z - 0.02f), 0.52f); }
            m.Part = 0;
            Lights(m, tier, a);
            return m;
        }

        // ================= Bauteile =================

        static void Lights(Model m, int tier, ForgeAnchors a)
        {
            m.Glow(a.Fire + P(0, 0.25f, 0.25f), EmberCol, 2.6f);
            if (tier >= 6 && a.Runes.Y > 0) m.Glow(a.Runes + P(0, 0, 0.25f), AzureCol, 1.4f);
            if (tier >= 7) m.Glow(a.Anvil + P(0, 0.25f, 0.1f), new V3(1.0f, 0.5f, 0.15f), 1.3f);
        }

        // Steinboden aus Platten (3,0 x 2,0 m).
        static void Floor(Model m, int seed)
        {
            int nx = 4, nz = 3;
            float w = 2 * HalfX / nx, d = 2 * HalfZ / nz;
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    float x = -HalfX + w * (i + 0.5f) + J(seed, i * 7 + k, 0.01f), z = -HalfZ + d * (k + 0.5f) + J(seed + 1, i * 7 + k, 0.01f);
                    int s = m.Tris.Count;
                    B(m, x, 0.052f + J(seed + 2, i * 7 + k, 0.004f), z, w - 0.03f, 0.09f, d - 0.03f, M.Stone, 0.025f, 0, J(seed + 3, i * 7 + k, 1.2f), 0);
                    m.Displace(s, 0.008f, 4f, seed + i * 7 + k);
                }
        }

        // Rueckwand: Steinsockel, Fachwerk mit Brettern, Rahm oben.
        static void BackWall(Model m, float x0, float x1, float z, float top, int seed)
        {
            float t = 0.18f;
            // Steinsockel in zwei Lagen
            for (int row = 0; row < 2; row++)
            {
                float y = 0.09f + 0.11f + row * 0.22f, x = x0 - 0.06f;
                int i = 0;
                while (x < x1 + 0.06f - 0.05f)
                {
                    float len = Math.Min(0.34f + J(seed, row * 40 + i, 0.10f) + (row == 1 && i == 0 ? 0.15f : 0f), x1 + 0.06f - x);
                    int s = m.Tris.Count;
                    B(m, x + len / 2, y, z, len - 0.02f, 0.21f, t + 0.04f + J(seed + 1, i, 0.02f), M.Stone, 0.025f);
                    m.Displace(s, 0.007f, 5f, seed * 31 + row * 40 + i);
                    x += len;
                    i++;
                }
            }
            float yb = 0.53f;
            // Pfosten
            foreach (float x in new[] { x0, -0.42f, x1 })
                B(m, x, (yb + top) / 2, z, 0.15f, top - yb, 0.16f, M.Beam, 0.02f, 0, 0, 0, 1);
            // Schwelle und Rahm
            B(m, (x0 + x1) / 2, yb + 0.05f, z, x1 - x0 + 0.15f, 0.10f, 0.17f, M.Beam, 0.02f, 0, 0, 0, 0);
            B(m, (x0 + x1) / 2, top - 0.06f, z, x1 - x0 + 0.20f, 0.12f, 0.18f, M.Beam, 0.02f, 0, 0, 0, 0);
            // Bretter zwischen den Pfosten (senkrecht)
            float[][] spans = { new[] { -0.42f, x1 } };
            foreach (float[] sp in spans)
            {
                float a0 = sp[0] + 0.075f, a1 = sp[1] - 0.075f, n = (float)Math.Round((a1 - a0) / 0.17f);
                float bw = (a1 - a0) / n;
                for (int i = 0; i < n; i++)
                    B(m, a0 + bw * (i + 0.5f), (yb + 0.10f + top - 0.12f) / 2, z - 0.02f, bw - 0.012f, top - 0.12f - yb - 0.10f, 0.05f, M.Wood, 0.008f, 0, 0, J(seed + 2, i, 0.6f), 1);
            }
            // Strebe im rechten Feld
            Diagonal(m, P(-0.42f + 0.08f, yb + 0.12f, z + 0.03f), P(x1 - 0.08f, top - 0.14f, z + 0.03f), 0.10f, 0.08f, M.Beam);
        }

        // Balken von a nach b (Querschnitt w x d).
        static void Diagonal(Model m, V3 a, V3 b, float w, float d, int mat)
        {
            V3 dir = (b - a).N;
            V3 side = Math.Abs(dir.Z) < 0.9f ? V3.Cross(dir, new V3(0, 0, 1)).N : V3.Cross(dir, new V3(1, 0, 0)).N;
            V3 up = V3.Cross(side, dir).N;
            m.Box(Xf.FromAxes((a + b) * 0.5f, side, dir, up), P(w, (b - a).Len, d), mat, 0.015f, 1);
        }

        // Pultdach (hinten 2,30 m, vorn 2,02 m) auf zwei Vorderpfosten mit Kopfbaendern, Schindeln in Reihen.
        static void Lean(Model m, int seed)
        {
            float zf = 0.86f, zb = -0.92f, yf = 2.02f, yb = 2.30f;
            foreach (float x in new[] { -1.40f, 1.40f })
            {
                B(m, x, 1.0f, zf, 0.16f, 1.82f, 0.16f, M.Beam, 0.02f, 0, 0, 0, 1);
                B(m, x, 0.13f, zf, 0.24f, 0.10f, 0.24f, M.Stone, 0.02f);
                float sx = x > 0 ? -1 : 1;
                Diagonal(m, P(x + sx * 0.06f, 1.55f, zf), P(x + sx * 0.42f, yf - 0.10f, zf), 0.09f, 0.09f, M.Beam);
            }
            B(m, 0f, yf - 0.03f, zf, 3.02f, 0.14f, 0.16f, M.Beam, 0.02f, 0, 0, 0, 0);
            // Sparren
            float slope = (float)(Math.Atan2(yb - yf, zf - zb) * 180 / Math.PI);
            foreach (float x in new[] { -1.40f, -0.47f, 0.47f, 1.40f })
                B(m, x, (yf + yb) / 2 + 0.08f, (zf + zb) / 2, 0.09f, 0.11f, (zf - zb) + 0.18f, M.Beam, 0.015f, slope, 0, 0, 2);
            // Schindeln
            int rows = 6;
            for (int r = 0; r < rows; r++)
            {
                float t = (r + 0.5f) / rows;
                float z = zb - 0.05f + (zf - zb + 0.18f) * t, y = yb + 0.16f - (yb - yf) * t + 0.01f * r;
                float x = -1.55f;
                int i = 0;
                while (x < 1.55f - 0.04f)
                {
                    float w = Math.Min(0.34f + J(seed, r * 20 + i, 0.06f), 1.55f - x);
                    B(m, x + w / 2, y, z, w - 0.015f, 0.035f, (zf - zb + 0.18f) / rows + 0.06f, M.Wood, 0.008f, slope + 3f, 0, J(seed + 1, r * 20 + i, 1.5f), 2);
                    x += w;
                    i++;
                }
            }
        }

        // Esse: Steinsockel mit Rand, Kohlebett, Glut, Aschenloch vorn.
        static void Hearth(Model m, V3 c, float w, float d, float h, int seed, ForgeAnchors a)
        {
            // Kern
            B(m, c.X, 0.09f + (h - 0.12f) / 2, c.Z, w - 0.10f, h - 0.12f, d - 0.10f, M.Rock, 0.03f);
            // Mantel aus Steinen (zwei Lagen je Seite)
            int k = 0;
            for (int row = 0; row < 3; row++)
            {
                float y = 0.09f + 0.12f + row * 0.22f;
                float off = row % 2 == 0 ? 0f : 0.12f;
                // vorn und hinten
                foreach (float sz in new[] { 1f, -1f })
                {
                    float x = c.X - w / 2 - off;
                    while (x < c.X + w / 2 - 0.04f)
                    {
                        float len = Math.Min(0.30f + J(seed, k, 0.07f), c.X + w / 2 - x);
                        float x0 = Math.Max(x, c.X - w / 2);
                        if (len - (x0 - x) > 0.06f)
                        {
                            int s = m.Tris.Count;
                            B(m, (x0 + x + len) / 2, y, c.Z + sz * (d / 2 - 0.06f), x + len - x0 - 0.015f, 0.21f, 0.14f, M.Stone, 0.025f);
                            m.Displace(s, 0.006f, 5f, seed * 13 + k);
                        }
                        x += len;
                        k++;
                    }
                }
                foreach (float sx in new[] { 1f, -1f })
                {
                    float z = c.Z - d / 2 + 0.13f + off * 0.5f;
                    while (z < c.Z + d / 2 - 0.13f - 0.04f)
                    {
                        float len = Math.Min(0.28f + J(seed + 1, k, 0.06f), c.Z + d / 2 - 0.13f - z);
                        int s = m.Tris.Count;
                        B(m, c.X + sx * (w / 2 - 0.06f), y, z + len / 2, 0.14f, 0.21f, len - 0.015f, M.Stone, 0.025f);
                        m.Displace(s, 0.006f, 5f, seed * 17 + k);
                        z += len;
                        k++;
                    }
                }
            }
            // Deckplatten-Rand
            float top = 0.09f + h - 0.06f;
            B(m, c.X, top, c.Z + d / 2 - 0.08f, w + 0.04f, 0.08f, 0.18f, M.Stone, 0.025f);
            B(m, c.X, top, c.Z - d / 2 + 0.08f, w + 0.04f, 0.08f, 0.18f, M.Stone, 0.025f);
            B(m, c.X - w / 2 + 0.08f, top, c.Z, 0.18f, 0.08f, d - 0.30f, M.Stone, 0.025f);
            B(m, c.X + w / 2 - 0.08f, top, c.Z, 0.18f, 0.08f, d - 0.30f, M.Stone, 0.025f);
            // Kohlebett und Glut
            B(m, c.X, top - 0.03f, c.Z, w - 0.30f, 0.04f, d - 0.30f, M.Coal, 0.01f);
            for (int i = 0; i < 9; i++)
            {
                float ex = c.X + J(seed + 3, i, (w - 0.40f) / 2), ez = c.Z + J(seed + 4, i, (d - 0.40f) / 2);
                m.Dome(Xf.Make(P(ex, top - 0.012f, ez), 0, J(seed + 5, i, 180f), 0), 0.07f + J(seed + 6, i, 0.02f), 0.05f + J(seed + 7, i, 0.015f), 7, i % 3 == 0 ? M.Coal : M.Ember, 0.25f, seed + i, true);
            }
            // Aschenloch vorn
            B(m, c.X, 0.30f, c.Z + d / 2 - 0.02f, 0.38f, 0.26f, 0.05f, M.Coal, 0.01f);
            B(m, c.X, 0.45f, c.Z + d / 2 + 0.01f, 0.48f, 0.07f, 0.08f, M.Stone, 0.02f);
            a.Fire = P(c.X, top + 0.02f, c.Z);
        }

        // Rauchfang ueber der Esse (umgedrehter Trichter: Muendung unten).
        static void Hood(Model m, V3 bottomCenter, float wb, float db, float wt, float dt, float h)
        {
            m.Hopper(Xf.Make(bottomCenter + P(0, h, 0), 180, 0, 0), wt, dt, wb, db, h, 0.05f, M.Stone);
            B(m, bottomCenter.X, bottomCenter.Y + 0.02f, bottomCenter.Z, wb + 0.06f, 0.06f, db + 0.06f, M.Beam, 0.015f, 0, 0, 0, 0);
        }

        static void HoodBands(Model m, V3 bottomCenter, float wb, float db, float wt, float dt, float h, int mat, float at = 0.62f)
        {
            float w = wb + (wt - wb) * at, d = db + (dt - db) * at, y = bottomCenter.Y + h * at;
            float th = 0.035f;
            B(m, bottomCenter.X, y, bottomCenter.Z + d / 2 + th / 2, w + 2 * th, 0.05f, th, mat, 0.006f);
            B(m, bottomCenter.X, y, bottomCenter.Z - d / 2 - th / 2, w + 2 * th, 0.05f, th, mat, 0.006f);
            B(m, bottomCenter.X + w / 2 + th / 2, y, bottomCenter.Z, th, 0.05f, d, mat, 0.006f);
            B(m, bottomCenter.X - w / 2 - th / 2, y, bottomCenter.Z, th, 0.05f, d, mat, 0.006f);
            if (mat == M.Iron) Rivets(m, P(bottomCenter.X - w / 2 + 0.05f, y, bottomCenter.Z + d / 2 + th), P(bottomCenter.X + w / 2 - 0.05f, y, bottomCenter.Z + d / 2 + th), 5, P(0, 0, 1));
        }

        // Kamin aus Steinlagen mit Deckplatte.
        static void Chimney(Model m, V3 bottomCenter, float size, float topY, int seed)
        {
            float y = bottomCenter.Y, ch = 0.19f;
            int row = 0;
            while (y < topY - 0.14f)
            {
                float hh = Math.Min(ch, topY - 0.10f - y);
                bool alt = row % 2 == 1;
                // zwei Steine je Lage, versetzt
                float sx = size + 0.02f, sz = size + 0.02f;
                if (!alt)
                {
                    int s = m.Tris.Count;
                    B(m, bottomCenter.X - sx / 4, y + hh / 2, bottomCenter.Z, sx / 2 - 0.012f, hh - 0.012f, sz, M.Stone, 0.02f);
                    B(m, bottomCenter.X + sx / 4, y + hh / 2, bottomCenter.Z, sx / 2 - 0.012f, hh - 0.012f, sz, M.Stone, 0.02f);
                    m.Displace(s, 0.005f, 6f, seed * 7 + row);
                }
                else
                {
                    int s = m.Tris.Count;
                    B(m, bottomCenter.X, y + hh / 2, bottomCenter.Z - sz / 4, sx, hh - 0.012f, sz / 2 - 0.012f, M.Stone, 0.02f);
                    B(m, bottomCenter.X, y + hh / 2, bottomCenter.Z + sz / 4, sx, hh - 0.012f, sz / 2 - 0.012f, M.Stone, 0.02f);
                    m.Displace(s, 0.005f, 6f, seed * 7 + row);
                }
                y += hh;
                row++;
            }
            B(m, bottomCenter.X, topY - 0.05f, bottomCenter.Z, size + 0.16f, 0.09f, size + 0.16f, M.Stone, 0.025f);
            B(m, bottomCenter.X, topY - 0.005f, bottomCenter.Z, size - 0.12f, 0.02f, size - 0.12f, M.Coal, 0.005f);
        }

        static void ChimneyBands(Model m, V3 c, float size, float[] ys, int mat)
        {
            foreach (float y in ys)
            {
                float s = size + 0.05f, th = 0.03f;
                B(m, c.X, y, c.Z + s / 2, s + th, 0.06f, th, mat, 0.005f);
                B(m, c.X, y, c.Z - s / 2, s + th, 0.06f, th, mat, 0.005f);
                B(m, c.X + s / 2, y, c.Z, th, 0.06f, s, mat, 0.005f);
                B(m, c.X - s / 2, y, c.Z, th, 0.06f, s, mat, 0.005f);
            }
        }

        // Flammetall-Band um den Kamindeckel (c.Y = Oberkante des Kamins), Zacken an den Ecken.
        static void ChimneyCrown(Model m, V3 c, float size)
        {
            float s = size + 0.18f, y = c.Y - 0.05f;
            B(m, c.X, y, c.Z + s / 2, s, 0.05f, 0.03f, M.Flametal, 0.005f);
            B(m, c.X, y, c.Z - s / 2, s, 0.05f, 0.03f, M.Flametal, 0.005f);
            B(m, c.X + s / 2, y, c.Z, 0.03f, 0.05f, s, M.Flametal, 0.005f);
            B(m, c.X - s / 2, y, c.Z, 0.03f, 0.05f, s, M.Flametal, 0.005f);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                m.Gem(Xf.At(c.X + sx * s / 2, y + 0.035f, c.Z + sz * s / 2), 0.025f, 0.008f, 0.05f, 0.015f, 4, M.Flametal);
        }

        // Strebepfeiler (Entwurf B) neben dem Kamin.
        static void Buttress(Model m, V3 c, float h, int seed)
        {
            float y = 0.09f;
            int i = 0;
            while (y < h)
            {
                float hh = Math.Min(0.24f, h - y);
                float shrink = (y / h) * 0.10f;
                int s = m.Tris.Count;
                B(m, c.X, y + hh / 2, c.Z, 0.30f - shrink, hh - 0.012f, 0.42f - shrink * 2, M.Stone, 0.025f);
                m.Displace(s, 0.006f, 5f, seed * 11 + i);
                y += hh;
                i++;
            }
            B(m, c.X, h + 0.04f, c.Z, 0.24f, 0.08f, 0.30f, M.Stone, 0.02f);
        }

        static void ButtressStraps(Model m, V3 hc)
        {
            foreach (float sx in new[] { -0.70f, 0.70f })
                foreach (float y in new[] { 0.65f, 1.25f })
                {
                    float shrink = (y / 1.55f) * 0.10f;
                    B(m, hc.X + sx, y, hc.Z - 0.18f + (0.42f - shrink * 2) / 2 + 0.012f, 0.30f - shrink + 0.02f, 0.06f, 0.02f, M.Iron, 0.004f);
                }
        }

        // Runde Esse (Entwurf C): Steinring, Kohlebett, Glut.
        static void RoundHearth(Model m, V3 c, float r, float h, int seed, ForgeAnchors a)
        {
            m.Cyl(Xf.At(c.X, 0.09f + (h - 0.10f) / 2, c.Z), r - 0.06f, h - 0.10f, 14, M.Rock, true, false);
            int n = 12;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < n; i++)
                {
                    double ang = (i + (row % 2) * 0.5) * 360.0 / n;
                    V3 d = DirDeg(ang);
                    float y = 0.09f + 0.12f + row * 0.22f;
                    int s = m.Tris.Count;
                    m.Box(Xf.FromAxes(c + d * (r - 0.04f) + P(0, y, 0), V3.Cross(d, V3.Up).N * -1f, V3.Up, d), P((float)(2 * Math.PI * r / n) - 0.02f, 0.21f, 0.14f), M.Stone, 0.025f, 0);
                    m.Displace(s, 0.006f, 5f, seed * 13 + row * n + i);
                }
            float top = 0.09f + h - 0.04f;
            m.Ring(Xf.At(c.X, top, c.Z), r + 0.03f, r - 0.16f, 0.08f, 16, M.Stone);
            m.Cyl(Xf.At(c.X, top - 0.02f, c.Z), r - 0.15f, 0.04f, 14, M.Coal, true, false);
            for (int i = 0; i < 8; i++)
            {
                float ex = c.X + J(seed + 3, i, r * 0.45f), ez = c.Z + J(seed + 4, i, r * 0.45f);
                m.Dome(Xf.Make(P(ex, top - 0.002f, ez), 0, J(seed + 5, i, 180f), 0), 0.07f + J(seed + 6, i, 0.02f), 0.05f, 7, i % 3 == 0 ? M.Coal : M.Ember, 0.25f, seed + i, true);
            }
            a.Fire = P(c.X, top + 0.03f, c.Z);
        }

        static void RoundBronze(Model m, V3 c, float r, float h)
        {
            m.Ring(Xf.At(c.X, 0.09f + h * 0.55f, c.Z), r + 0.035f, r - 0.02f, 0.06f, 18, M.Bronze);
        }

        static void RoundMarble(Model m, V3 c, float r, float h)
        {
            m.Ring(Xf.At(c.X, 0.09f + h + 0.005f, c.Z), r + 0.05f, r - 0.17f, 0.05f, 16, M.Marble);
        }

        static void Pillar(Model m, V3 c, float h, int seed)
        {
            m.Cyl(Xf.At(c.X, 0.15f, c.Z), 0.17f, 0.14f, 8, M.Stone, true, false);
            m.Cyl(Xf.Make(P(c.X, 0.22f + (h - 0.30f) / 2, c.Z), 0, 22.5f, 0), 0.12f, h - 0.30f, 8, M.Marble, true, false);
            m.Cyl(Xf.At(c.X, h - 0.04f, c.Z), 0.16f, 0.10f, 8, M.Stone, true, false);
        }

        static void PillarBands(Model m, float x, float z, int mat, float y)
        {
            m.Ring(Xf.At(x, y, z), 0.145f, 0.11f, 0.05f, 10, mat);
        }

        static void HearthBronze(Model m, V3 c, float w, float d, float h)
        {
            float top = 0.09f + h - 0.06f;
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            {
                B(m, c.X + sx * (w / 2 + 0.01f), top - 0.25f, c.Z + sz * (d / 2 + 0.01f), 0.08f, 0.55f, 0.08f, M.Bronze, 0.01f);
                B(m, c.X + sx * (w / 2 + 0.005f), top + 0.005f, c.Z + sz * (d / 2 + 0.005f), 0.12f, 0.10f, 0.12f, M.Bronze, 0.012f);
            }
        }

        static void HearthMarble(Model m, V3 c, float w, float d, float h)
        {
            float top = 0.09f + h - 0.06f + 0.045f;
            B(m, c.X, top, c.Z + d / 2 - 0.08f, w + 0.08f, 0.025f, 0.20f, M.Marble, 0.006f);
            B(m, c.X, top, c.Z - d / 2 + 0.08f, w + 0.08f, 0.025f, 0.20f, M.Marble, 0.006f);
            B(m, c.X - w / 2 + 0.08f, top, c.Z, 0.20f, 0.025f, d - 0.36f, M.Marble, 0.006f);
            B(m, c.X + w / 2 - 0.08f, top, c.Z, 0.20f, 0.025f, d - 0.36f, M.Marble, 0.006f);
        }

        static void HearthVeins(Model m, V3 c, float w, float d, float h)
        {
            float zf = c.Z + d / 2 + 0.002f;
            V3 n = P(0, 0, 1);
            Stroke(m, P(c.X - w * 0.30f, 0.20f, zf), P(c.X - w * 0.18f, 0.55f, zf), n, 0.025f, 0.012f, M.Flametal);
            Stroke(m, P(c.X - w * 0.18f, 0.55f, zf), P(c.X - w * 0.26f, 0.78f, zf), n, 0.02f, 0.012f, M.Flametal);
            Stroke(m, P(c.X + w * 0.30f, 0.16f, zf), P(c.X + w * 0.22f, 0.48f, zf), n, 0.025f, 0.012f, M.Flametal);
            Stroke(m, P(c.X + w * 0.22f, 0.48f, zf), P(c.X + w * 0.33f, 0.74f, zf), n, 0.02f, 0.012f, M.Flametal);
        }

        // Blasebalg auf einem Bock, Duese zeigt nach rotY.
        static void Bellows(Model m, V3 c, float rotY, int seed)
        {
            Xf o = Xf.Make(c, 0, rotY, 0);
            foreach (float sx in new[] { -0.20f, 0.20f })
                foreach (float sz in new[] { -0.16f, 0.16f })
                    m.Box(Xf.At(sx, 0.25f, sz).Then(o), P(0.06f, 0.42f, 0.06f), M.Beam, 0.012f, 1);
            m.Box(Xf.At(0, 0.47f, 0).Then(o), P(0.50f, 0.05f, 0.40f), M.Wood, 0.01f, 0);
            // unteres Brett, Lederbalg, oberes Brett (schraeg)
            m.Box(Xf.At(0, 0.52f, 0).Then(o), P(0.60f, 0.035f, 0.34f), M.Wood, 0.008f, 0);
            m.Box(Xf.Make(P(0.02f, 0.62f, 0), 0, 0, -9f).Then(o), P(0.50f, 0.14f, 0.30f), M.Leather, 0.04f, 0);
            m.Box(Xf.Make(P(0.02f, 0.71f, 0), 0, 0, -12f).Then(o), P(0.62f, 0.035f, 0.34f), M.Wood, 0.008f, 0);
            m.Box(Xf.Make(P(0.40f, 0.75f, 0), 0, 0, -12f).Then(o), P(0.22f, 0.03f, 0.05f), M.Beam, 0.006f, 0);
            m.Cyl(Xf.Make(P(-0.38f, 0.56f, 0), 0, 0, 90).Then(o), 0.035f, 0.20f, 8, M.Iron, true, true, 0.02f);
        }

        // Amboss auf einem Holzstumpf.
        static void Anvil(Model m, V3 c, float rotY, int seed, ForgeAnchors a)
        {
            Xf o = Xf.Make(c, 0, rotY, 0);
            m.Cyl(Xf.At(0, 0.09f + 0.25f, 0).Then(o), 0.23f, 0.50f, 12, M.Beam, true, true, 0.21f);
            m.Ring(Xf.At(0, 0.50f, 0).Then(o), 0.225f, 0.20f, 0.05f, 12, M.Iron);
            m.Box(Xf.At(0, 0.62f, 0).Then(o), P(0.34f, 0.06f, 0.24f), M.Iron, 0.015f);
            m.Box(Xf.At(0, 0.70f, 0).Then(o), P(0.18f, 0.12f, 0.14f), M.Iron, 0.015f);
            m.Box(Xf.At(-0.02f, 0.80f, 0).Then(o), P(0.46f, 0.09f, 0.18f), M.Iron, 0.012f);
            m.Cyl(Xf.Make(P(0.32f, 0.81f, 0), 0, 0, 90).Then(o), 0.065f, 0.20f, 10, M.Iron, true, true, 0.012f);
            m.Box(Xf.At(-0.29f, 0.80f, 0).Then(o), P(0.10f, 0.07f, 0.14f), M.Iron, 0.01f);
            // Hammer auf dem Amboss
            m.Box(Xf.Make(P(-0.05f, 0.875f, 0.03f), 0, 35f, 0).Then(o), P(0.06f, 0.06f, 0.14f), M.Iron, 0.01f);
            m.Cyl(Xf.Make(P(0.07f, 0.875f, -0.06f), 90, 35f, 0).Then(o), 0.016f, 0.32f, 6, M.Wood);
            a.Anvil = o.Pt(P(0, 0.86f, 0));
        }

        static void AnvilFlametal(Model m, V3 c, float rotY)
        {
            Xf o = Xf.Make(c, 0, rotY, 0);
            m.Box(Xf.At(-0.02f, 0.848f, 0.075f).Then(o), P(0.44f, 0.012f, 0.03f), M.Flametal, 0.003f);
            m.Box(Xf.At(-0.02f, 0.848f, -0.075f).Then(o), P(0.44f, 0.012f, 0.03f), M.Flametal, 0.003f);
            m.Box(Xf.At(0, 0.70f, 0.071f).Then(o), P(0.10f, 0.06f, 0.006f), M.Flametal, 0.002f);
        }

        // Werkbank (Mitte c, Laenge entlang x vor der Drehung), mit Ablage, Schraubstock, Bogenrohling, Pfeilen, Garnrolle.
        static void Bench(Model m, V3 c, float rotY, float len, float depth, int seed)
        {
            Xf o = Xf.Make(c, 0, rotY, 0);
            float top = 0.88f;
            foreach (float sx in new[] { -len / 2 + 0.06f, len / 2 - 0.06f })
                foreach (float sz in new[] { -depth / 2 + 0.06f, depth / 2 - 0.06f })
                    m.Box(Xf.At(sx, (0.09f + top - 0.04f) / 2, sz).Then(o), P(0.08f, top - 0.04f - 0.09f, 0.08f), M.Beam, 0.012f, 1);
            int n = 4;
            for (int i = 0; i < n; i++)
                m.Box(Xf.At(0, top - 0.02f, -depth / 2 + depth * (i + 0.5f) / n).Then(o), P(len, 0.05f, depth / n - 0.01f), M.Wood, 0.008f, 0);
            m.Box(Xf.At(0, 0.30f, 0).Then(o), P(len - 0.16f, 0.03f, depth - 0.12f), M.Wood, 0.006f, 0);
            m.Box(Xf.At(0, 0.70f, depth / 2 - 0.06f).Then(o), P(len - 0.16f, 0.07f, 0.04f), M.Beam, 0.01f, 0);
            // Schraubstock rechts vorn
            m.Box(Xf.At(len / 2 - 0.14f, top + 0.06f, depth / 2 - 0.06f).Then(o), P(0.14f, 0.10f, 0.08f), M.Iron, 0.01f);
            m.Box(Xf.At(len / 2 - 0.14f, top + 0.06f, depth / 2 + 0.01f).Then(o), P(0.14f, 0.09f, 0.03f), M.Iron, 0.008f);
            m.Cyl(Xf.Make(P(len / 2 - 0.14f, top + 0.06f, depth / 2 + 0.07f), 90, 0, 0).Then(o), 0.012f, 0.12f, 6, M.Iron);
            m.Cyl(Xf.Make(P(len / 2 - 0.14f, top + 0.06f, depth / 2 + 0.13f), 0, 0, 90).Then(o), 0.010f, 0.16f, 6, M.Iron);
            // Bogenrohling (leicht gebogen aus drei Stuecken)
            m.Box(Xf.Make(P(-0.08f, top + 0.015f, -0.02f), 0, 4f, 0).Then(o), P(0.42f, 0.025f, 0.035f), M.Wood, 0.006f, 0);
            m.Box(Xf.Make(P(-0.33f, top + 0.015f, -0.05f), 0, 16f, 0).Then(o), P(0.14f, 0.022f, 0.03f), M.Wood, 0.006f, 0);
            m.Box(Xf.Make(P(0.17f, top + 0.015f, -0.04f), 0, -10f, 0).Then(o), P(0.14f, 0.022f, 0.03f), M.Wood, 0.006f, 0);
            // Pfeilbuendel mit Schnur
            for (int i = 0; i < 6; i++)
                m.Cyl(Xf.Make(P(-0.05f + J(seed, i, 0.03f), top + 0.02f + (i % 2) * 0.012f, 0.12f + (i / 2) * 0.014f), 0, 0, 90).Then(o), 0.006f, 0.46f, 5, M.Wood);
            m.Cyl(Xf.Make(P(-0.05f, top + 0.026f, 0.134f), 0, 0, 90).Then(o), 0.028f, 0.035f, 8, M.Rope);
            // Garnrolle und Feilen
            m.Cyl(Xf.At(len / 2 - 0.32f, top + 0.05f, -0.12f).Then(o), 0.045f, 0.09f, 10, M.Rope);
            m.Cyl(Xf.At(len / 2 - 0.32f, top + 0.05f, -0.12f).Then(o), 0.055f, 0.012f, 10, M.Wood);
            m.Box(Xf.Make(P(0.18f, top + 0.012f, 0.15f), 0, -25f, 0).Then(o), P(0.20f, 0.015f, 0.025f), M.Iron, 0.004f);
        }

        static void BenchRivets(Model m, V3 c, float len, float depth)
        {
            Rivets(m, P(c.X - len / 2 + 0.10f, 0.70f, c.Z + depth / 2 - 0.035f), P(c.X + len / 2 - 0.10f, 0.70f, c.Z + depth / 2 - 0.035f), 6, P(0, 0, 1));
            foreach (float sx in new[] { -1f, 1f })
                B(m, c.X + sx * (len / 2 - 0.06f), 0.80f, c.Z + depth / 2 - 0.015f, 0.10f, 0.04f, 0.012f, M.Bronze, 0.004f);
        }

        static void BenchRivets90(Model m, V3 c, float len, float depth)
        {
            // Bank um 90 Grad gedreht: Vorderkante zeigt nach -x
            Rivets(m, P(c.X - depth / 2 + 0.035f, 0.70f, c.Z + len / 2 - 0.10f), P(c.X - depth / 2 + 0.035f, 0.70f, c.Z - len / 2 + 0.10f), 6, P(-1, 0, 0));
        }

        static void Pelt(Model m, V3 topCenter, float len, float depth)
        {
            float x = topCenter.X - len / 2 + 0.30f, zf = topCenter.Z + depth / 2;
            m.Box(Xf.Make(P(x, topCenter.Y + 0.012f, topCenter.Z + 0.06f), 0, 8f, 0), P(0.44f, 0.022f, 0.34f), M.Fur, 0.01f, 2);
            m.Box(Xf.Make(P(x + 0.01f, topCenter.Y - 0.10f, zf + 0.012f), -4f, 8f, 0), P(0.40f, 0.22f, 0.022f), M.Fur, 0.01f, 1);
        }

        static void Pelt90(Model m, V3 topCenter, float len, float depth)
        {
            float z = topCenter.Z + len / 2 - 0.30f, xf = topCenter.X - depth / 2;
            m.Box(Xf.Make(P(topCenter.X - 0.06f, topCenter.Y + 0.012f, z), 0, 98f, 0), P(0.44f, 0.022f, 0.34f), M.Fur, 0.01f, 2);
            m.Box(Xf.Make(P(xf - 0.012f, topCenter.Y - 0.10f, z), 0, 90f, 4f), P(0.40f, 0.22f, 0.022f), M.Fur, 0.01f, 1);
        }

        static void EitrVials(Model m, V3 c)
        {
            for (int i = 0; i < 3; i++)
            {
                V3 p = c + P(i * 0.075f, 0, J(911, i, 0.03f));
                m.Cyl(Xf.At(p.X, p.Y + 0.045f, p.Z), 0.026f, 0.09f, 8, M.Azure, true, true, 0.022f);
                m.Cyl(Xf.At(p.X, p.Y + 0.10f, p.Z), 0.012f, 0.03f, 6, M.Wood);
            }
        }

        // Werkzeugwand ueber der Werkbank: Leiste mit Zangen, Haemmern, Saege, Bogen und Koecher.
        static void ToolWall(Model m, V3 c, float len, int seed)
        {
            float z = c.Z + 0.05f;
            B(m, c.X, 1.30f, z, len, 0.07f, 0.05f, M.Beam, 0.01f, 0, 0, 0, 0);
            B(m, c.X, 1.62f, z, len, 0.07f, 0.05f, M.Beam, 0.01f, 0, 0, 0, 0);
            // Zange
            for (int k = 0; k < 2; k++)
                m.Box(Xf.Make(P(c.X - 0.36f + k * 0.03f, 1.10f, z + 0.04f), 0, 0, k == 0 ? 6f : -6f), P(0.018f, 0.42f, 0.014f), M.Iron, 0.003f, 1);
            // Haemmer
            for (int k = 0; k < 2; k++)
            {
                float hx = c.X - 0.18f + k * 0.15f;
                m.Cyl(Xf.At(hx, 1.16f, z + 0.045f), 0.014f, 0.30f, 6, M.Wood);
                m.Box(Xf.At(hx, 1.33f, z + 0.045f), P(k == 0 ? 0.12f : 0.15f, 0.05f, 0.05f), M.Iron, 0.008f);
            }
            // Saege
            m.Box(Xf.At(c.X + 0.06f, 1.45f, z + 0.035f), P(0.36f, 0.09f, 0.006f), M.Iron, 0.002f, 0);
            m.Box(Xf.At(c.X - 0.14f, 1.45f, z + 0.04f), P(0.05f, 0.10f, 0.025f), M.Wood, 0.006f, 1);
            // Bogen (Bogenstuecke) und Sehne
            float bx = c.X + 0.36f;
            for (int k = -2; k <= 2; k++)
            {
                float y = 1.46f + k * 0.13f, off = 0.05f - Math.Abs(k) * 0.025f;
                m.Box(Xf.Make(P(bx + off, y, z + 0.05f), 0, 0, k * 9f), P(0.026f, 0.14f, 0.026f), M.Wood, 0.004f, 1);
            }
            m.Cyl(Xf.At(bx - 0.02f, 1.46f, z + 0.05f), 0.0035f, 0.62f, 4, M.Rope);
            // Koecher mit Pfeilen
            m.Cyl(Xf.Make(P(c.X + 0.20f, 1.16f, z + 0.07f), 0, 0, -8f), 0.05f, 0.34f, 10, M.Leather);
            for (int i = 0; i < 4; i++)
                m.Cyl(Xf.Make(P(c.X + 0.17f + i * 0.02f, 1.40f, z + 0.07f + J(seed, i, 0.015f)), 0, 0, -8f + i * 3f), 0.005f, 0.24f, 4, M.Wood);
        }

        // Freistehendes Werkzeuggestell (Entwurf B).
        static void ToolRackFree(Model m, V3 c, float len, int seed)
        {
            foreach (float sx in new[] { -len / 2, len / 2 })
                B(m, c.X + sx, 0.85f, c.Z, 0.08f, 1.52f, 0.08f, M.Beam, 0.012f, 0, 0, 0, 1);
            B(m, c.X, 1.55f, c.Z, len + 0.10f, 0.08f, 0.08f, M.Beam, 0.012f, 0, 0, 0, 0);
            B(m, c.X, 1.10f, c.Z, len, 0.06f, 0.06f, M.Beam, 0.01f, 0, 0, 0, 0);
            for (int k = 0; k < 3; k++)
            {
                float hx = c.X - 0.18f + k * 0.18f;
                m.Cyl(Xf.At(hx, 1.30f, c.Z + 0.06f), 0.014f, 0.32f, 6, M.Wood);
                m.Box(Xf.At(hx, 1.47f, c.Z + 0.06f), P(0.13f, 0.05f, 0.05f), M.Iron, 0.008f);
            }
            m.Box(Xf.At(c.X, 0.86f, c.Z + 0.05f), P(0.30f, 0.30f, 0.02f), M.Iron, 0.004f, 0);
        }

        // Fass mit Schwertern und Speeren.
        static void WeaponBarrel(Model m, V3 c, int seed)
        {
            int staves = 12;
            for (int i = 0; i < staves; i++)
            {
                double ang = i * 360.0 / staves;
                V3 d = DirDeg(ang);
                m.Box(Xf.FromAxes(c + d * 0.19f + P(0, 0.09f + 0.30f, 0), V3.Cross(d, V3.Up).N * -1f, V3.Up, d), P(0.098f, 0.58f, 0.03f), M.Wood, 0.006f, 1);
            }
            m.Cyl(Xf.At(c.X, 0.12f, c.Z), 0.18f, 0.04f, 12, M.Wood);
            m.Ring(Xf.At(c.X, 0.22f, c.Z), 0.212f, 0.19f, 0.04f, 14, M.Iron);
            m.Ring(Xf.At(c.X, 0.58f, c.Z), 0.212f, 0.19f, 0.04f, 14, M.Iron);
            Sword(m, P(c.X - 0.06f, 0.62f, c.Z + 0.03f), -8f, 20f);
            Sword(m, P(c.X + 0.07f, 0.60f, c.Z - 0.04f), 10f, -35f);
            // Speer
            m.Cyl(Xf.Make(P(c.X + 0.02f, 0.95f, c.Z + 0.06f), 6f, 0, -4f), 0.016f, 1.20f, 6, M.Wood);
            m.Gem(Xf.Make(P(c.X + 0.06f, 1.58f, c.Z + 0.12f), 6f, 0, -4f), 0.03f, 0.01f, 0.14f, 0.03f, 4, M.Iron);
        }

        // Kleiner Waffenstaender (Entwurf C).
        static void WeaponRackSmall(Model m, V3 c, int seed)
        {
            B(m, c.X, 0.12f, c.Z, 0.20f, 0.06f, 0.60f, M.Beam, 0.012f, 0, 0, 0, 2);
            B(m, c.X, 0.70f, c.Z, 0.08f, 1.10f, 0.08f, M.Beam, 0.012f, 0, 0, 0, 1);
            B(m, c.X, 1.05f, c.Z, 0.08f, 0.06f, 0.56f, M.Beam, 0.012f, 0, 0, 0, 2);
            Sword(m, P(c.X + 0.06f, 0.55f, c.Z - 0.18f), 0f, 90f);
            Sword(m, P(c.X + 0.06f, 0.55f, c.Z + 0.18f), 0f, 90f);
        }

        // Ruestungsstaender mit Lederharnisch, Helm und angelehntem Rundschild.
        static void ArmorStand(Model m, V3 c, float rotY, int seed)
        {
            Xf o = Xf.Make(c, 0, rotY, 0);
            m.Box(Xf.At(0, 0.12f, 0).Then(o), P(0.46f, 0.06f, 0.10f), M.Beam, 0.012f, 0);
            m.Box(Xf.At(0, 0.12f, 0).Then(o), P(0.10f, 0.06f, 0.40f), M.Beam, 0.012f, 2);
            m.Box(Xf.At(0, 0.80f, 0).Then(o), P(0.07f, 1.30f, 0.07f), M.Beam, 0.012f, 1);
            m.Box(Xf.At(0, 1.30f, 0).Then(o), P(0.50f, 0.06f, 0.07f), M.Beam, 0.012f, 0);
            // Harnisch
            m.Lathe(Xf.At(0, 0.85f, 0).Then(o), new[] { 0.00f, 0.00f, 0.15f, 0.00f, 0.17f, 0.12f, 0.20f, 0.36f, 0.21f, 0.44f, 0.12f, 0.48f, 0.00f, 0.48f }, 10, 0f, M.Leather, false);
            m.Box(Xf.At(0, 0.98f, 0.12f).Then(o), P(0.30f, 0.035f, 0.10f), M.Leather, 0.01f);
            foreach (float sx in new[] { -0.22f, 0.22f })
                m.Dome(Xf.Make(P(sx, 1.27f, 0), 0, 0, sx > 0 ? -20f : 20f).Then(o), 0.10f, 0.07f, 8, M.Leather, 0f, 1, true);
            // Helm
            m.Dome(Xf.At(0, 1.42f, 0).Then(o), 0.12f, 0.14f, 10, M.Iron, 0f, 1, true);
            m.Ring(Xf.At(0, 1.43f, 0).Then(o), 0.128f, 0.105f, 0.03f, 12, M.Iron);
            m.Box(Xf.At(0, 1.42f, 0.115f).Then(o), P(0.03f, 0.10f, 0.02f), M.Iron, 0.005f);
            // Rundschild angelehnt
            Xf sh = Xf.Make(P(0.05f, 0.34f, 0.24f), -12f, 0, 0).Then(o);
            m.Cyl(Xf.Make(P(0, 0, 0), 90, 0, 0).Then(sh), 0.27f, 0.03f, 16, M.Wood, true, false);
            m.Ring(Xf.Make(P(0, 0, 0), 90, 0, 0).Then(sh), 0.285f, 0.255f, 0.04f, 18, M.Iron);
            m.Dome(Xf.Make(P(0, 0, 0.012f), 90, 0, 0).Then(sh), 0.07f, 0.05f, 10, M.Iron, 0f, 1, true);
        }

        // Runenstein: Steinplatte an einer Wand (Normale +z), eingeritzte Rune (dunkel), Mitte c.
        static void RuneStone(Model m, V3 c, float w, float h, int seed, ForgeAnchors a)
        {
            int s = m.Tris.Count;
            B(m, c.X, c.Y, c.Z + 0.03f, w, h, 0.06f, M.Rock, 0.02f);
            m.Displace(s, 0.004f, 6f, seed);
            V3 face = P(c.X, c.Y, c.Z + 0.062f);
            RuneMarks(m, face, h * 0.62f, M.Coal, 0.004f);
            if (a != null) a.Runes = face;
        }

        static void RuneMarks(Model m, V3 face, float size, int mat, float lift)
        {
            V3 n = P(0, 0, 1), r = P(1, 0, 0), u = P(0, 1, 0);
            V3 f = face + n * lift;
            // Rune "Ingwaz" ueber "Algiz" (Schmiede und Schutz)
            Stroke(m, f + u * (size * 0.5f), f + r * (size * 0.22f) + u * (size * 0.14f), n, size * 0.07f, 0.006f, mat);
            Stroke(m, f + r * (size * 0.22f) + u * (size * 0.14f), f + u * (-size * 0.22f), n, size * 0.07f, 0.006f, mat);
            Stroke(m, f + u * (-size * 0.22f), f + r * (-size * 0.22f) + u * (size * 0.14f), n, size * 0.07f, 0.006f, mat);
            Stroke(m, f + r * (-size * 0.22f) + u * (size * 0.14f), f + u * (size * 0.5f), n, size * 0.07f, 0.006f, mat);
            Stroke(m, f + u * (-size * 0.5f), f + u * (-size * 0.22f), n, size * 0.07f, 0.006f, mat);
        }

        static void RuneGlow(Model m, V3 c, float h)
        {
            RuneMarks(m, P(c.X, c.Y, c.Z + 0.062f), h * 0.62f, M.Azure, 0.008f);
        }

        static void RuneFrame(Model m, V3 c, float w, float h, int mat)
        {
            float z = c.Z + 0.065f, t = 0.025f;
            B(m, c.X, c.Y + h / 2 - t / 2, z, w + t, t, 0.012f, mat, 0.003f);
            B(m, c.X, c.Y - h / 2 + t / 2, z, w + t, t, 0.012f, mat, 0.003f);
            B(m, c.X - w / 2 + t / 2, c.Y, z, t, h - 2 * t, 0.012f, mat, 0.003f);
            B(m, c.X + w / 2 - t / 2, c.Y, z, t, h - 2 * t, 0.012f, mat, 0.003f);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sy in new[] { -1f, 1f })
                SilverRivet(m, P(c.X + sx * (w / 2 - t / 2), c.Y + sy * (h / 2 - t / 2), z + 0.006f), P(0, 0, 1), 0.016f);
        }

        static void SilverRivet(Model m, V3 p, V3 n, float r)
        {
            V3 nn = n.N;
            V3 t = Math.Abs(nn.Y) < 0.9f ? V3.Cross(nn, V3.Up).N : V3.Cross(nn, new V3(1, 0, 0)).N;
            m.Dome(Xf.FromAxes(p - nn * 0.001f, t, nn, V3.Cross(t, nn).N), r, r * 0.65f, 6, M.Silver, 0f, 1, true);
        }

        static void CrystalCluster(Model m, V3 p, int seed)
        {
            for (int i = 0; i < 3; i++)
            {
                float ang = 360f * i / 3 + 40f * Tex.Hash(seed, i, 3);
                V3 d = DirDeg(ang);
                V3 pos = p + d * 0.035f + P(0, 0.05f + 0.03f * i, 0);
                float tilt = 15f + 14f * Tex.Hash(seed, i, 4), hh = 0.08f + 0.05f * Tex.Hash(seed, i, 5);
                m.Gem(Xf.Make(pos, tilt * d.Z, ang, -tilt * d.X), 0.028f + 0.012f * Tex.Hash(seed, i, 6), 0.02f, hh, 0.05f, 5, M.Crystal);
            }
        }

        static void HangingChain(Model m, V3 top, float len)
        {
            int n = (int)(len / 0.055f);
            for (int i = 0; i < n; i++)
            {
                V3 p = top - P(0, i * 0.055f + 0.03f, 0);
                m.Ring(Xf.Make(p, 90, i % 2 == 0 ? 0 : 90, 0), 0.025f, 0.014f, 0.012f, 8, M.Iron);
            }
            V3 e = top - P(0, n * 0.055f + 0.06f, 0);
            m.Box(Xf.At(e.X, e.Y, e.Z), P(0.018f, 0.08f, 0.018f), M.Iron, 0.004f, 1);
            m.Box(Xf.Make(P(e.X + 0.03f, e.Y - 0.05f, e.Z), 0, 0, 50f), P(0.018f, 0.08f, 0.018f), M.Iron, 0.004f, 1);
        }

        static void PostBrackets(Model m, float x, float z, float yTop)
        {
            foreach (float sx in new[] { -x, x })
            {
                B(m, sx, yTop - 0.20f, z + 0.085f, 0.18f, 0.05f, 0.012f, M.Iron, 0.004f);
                B(m, sx, 0.40f, z + 0.085f, 0.18f, 0.05f, 0.012f, M.Iron, 0.004f);
                Rivets(m, P(sx - 0.06f, yTop - 0.20f, z + 0.09f), P(sx + 0.06f, yTop - 0.20f, z + 0.09f), 2, P(0, 0, 1));
            }
        }

        // Leinenbanner mit Schmiede-Wappen (Amboss) an einer Stange; Oberkante bei top.
        static void Banner(Model m, V3 top, float w, float h)
        {
            m.Cyl(Xf.Make(P(top.X, top.Y - 0.03f, top.Z), 0, 0, 90), 0.02f, w + 0.14f, 8, M.Beam);
            int folds = 5;
            for (int i = 0; i < folds; i++)
            {
                float x = top.X - w / 2 + w * (i + 0.5f) / folds;
                m.Box(Xf.Make(P(x, top.Y - 0.05f - h / 2, top.Z + (i % 2 == 0 ? 0.008f : -0.004f)), 0, i % 2 == 0 ? 4f : -4f, 0), P(w / folds + 0.004f, h, 0.012f), M.Linen, 0.002f, 1);
            }
            // Zipfel unten
            m.Box(Xf.Make(P(top.X - w / 4, top.Y - 0.05f - h - 0.05f, top.Z + 0.004f), 0, 0, 20f), P(0.13f, 0.12f, 0.012f), M.Linen, 0.002f, 1);
            m.Box(Xf.Make(P(top.X + w / 4, top.Y - 0.05f - h - 0.05f, top.Z + 0.004f), 0, 0, -20f), P(0.13f, 0.12f, 0.012f), M.Linen, 0.002f, 1);
            // Wappen: Amboss in Schwarzmetall, Rand in Bronze
            float y = top.Y - 0.05f - h * 0.48f, z = top.Z + 0.02f;
            B(m, top.X, y + 0.04f, z, 0.24f, 0.05f, 0.006f, M.BlackMetal, 0.002f);
            B(m, top.X, y - 0.01f, z, 0.08f, 0.06f, 0.006f, M.BlackMetal, 0.002f);
            B(m, top.X, y - 0.06f, z, 0.18f, 0.04f, 0.006f, M.BlackMetal, 0.002f);
            B(m, top.X, top.Y - 0.10f, z, w * 0.85f, 0.02f, 0.006f, M.Bronze, 0.002f);
            B(m, top.X, top.Y - 0.05f - h + 0.06f, z, w * 0.85f, 0.02f, 0.006f, M.Bronze, 0.002f);
        }

        // Freistehende Bannerstange (Fuss bei pole), Banner haengt rechts davon (+x), Vorderseite +z.
        static void BannerPole(Model m, V3 pole, float h, float w, float bh)
        {
            m.Cyl(Xf.At(pole.X, 0.10f, pole.Z), 0.10f, 0.08f, 10, M.Stone, true, false);
            m.Cyl(Xf.At(pole.X, 0.14f + (h - 0.14f) / 2, pole.Z), 0.032f, h - 0.14f, 8, M.Beam);
            m.Gem(Xf.At(pole.X, h + 0.02f, pole.Z), 0.04f, 0.01f, 0.09f, 0.03f, 4, M.Bronze);
            Banner(m, P(pole.X + 0.07f + w / 2, h - 0.10f, pole.Z + 0.035f), w, bh);
        }

        static void BannerBetween(Model m, V3 top, float w, float h) { Banner(m, top, w, h); }
    }
}
