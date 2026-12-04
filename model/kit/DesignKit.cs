// Gemeinsame Bau-Hilfen fuer die Recycler-Modelle (Plugin und Vorschau, ohne Unity/Drawing).
// Masse in Metern, Boden y = 0, Vorderseite +z.
using System;

namespace GreatForgeModel
{
    static partial class Designs
    {
        // Bewegliche Teile (Model.Part): 1 = grosses Zahnrad, 2 = kleines Zahnrad mit Kurbel; Drehung um die x-Achse.
        public const int BigGear = 1, SmallGear = 2;

        // Zufallsversatz -amp..amp (fest je seed, i).
        internal static float J(int seed, int i, float amp) { return (Tex.Hash(seed, i, 4711) - 0.5f) * 2f * amp; }

        // Weltachse (0 = x, 1 = y, 2 = z), entlang der d am staerksten zeigt.
        internal static int AxisOf(V3 d)
        {
            float ax = Math.Abs(d.X), ay = Math.Abs(d.Y), az = Math.Abs(d.Z);
            return ax >= ay && ax >= az ? 0 : (ay >= az ? 1 : 2);
        }

        internal static V3 P(float x, float y, float z) { return new V3(x, y, z); }
        internal static void B(Model m, float x, float y, float z, float sx, float sy, float sz, int mat, float bevel = 0.02f, float ax = 0, float ay = 0, float az = 0, int grain = -1)
        {
            m.Box(Xf.Make(P(x, y, z), ax, ay, az), P(sx, sy, sz), mat, bevel, grain);
        }

        internal static readonly V3 EmberCol = new V3(1.0f, 0.55f, 0.22f), AzureCol = new V3(0.45f, 0.70f, 1.0f);

        // Offene Kiste (Mitte unten bei x,z), Waende aus Brettern, Eckbeschlaege aus Eisen.
        internal static void Crate(Model m, float x, float z, float sx, float sy, float sz, float rotY = 0)
        {
            Xf o = Xf.Make(P(x, 0, z), 0, rotY, 0);
            float t = 0.04f;
            m.Box(Xf.At(0, sy / 2, sz / 2 - t / 2).Then(o), P(sx, sy, t), M.Wood, 0.01f, 0);
            m.Box(Xf.At(0, sy / 2, -sz / 2 + t / 2).Then(o), P(sx, sy, t), M.Wood, 0.01f, 0);
            m.Box(Xf.At(sx / 2 - t / 2, sy / 2, 0).Then(o), P(t, sy, sz - 2 * t), M.Wood, 0.01f, 2);
            m.Box(Xf.At(-sx / 2 + t / 2, sy / 2, 0).Then(o), P(t, sy, sz - 2 * t), M.Wood, 0.01f, 2);
            m.Box(Xf.At(0, 0.025f, 0).Then(o), P(sx - 2 * t, 0.05f, sz - 2 * t), M.Wood, 0.005f, 0);
            float[] s = { -1, 1 };
            foreach (float a in s) foreach (float b in s)
                m.Box(Xf.At(a * (sx / 2 - 0.005f), sy / 2, b * (sz / 2 - 0.005f)).Then(o), P(0.06f, sy + 0.01f, 0.06f), M.Iron, 0.005f);
            m.Box(Xf.At(0, sy * 0.72f, sz / 2 + 0.002f).Then(o), P(sx + 0.02f, 0.05f, t + 0.012f), M.Iron, 0.005f);
            m.Box(Xf.At(0, sy * 0.72f, -sz / 2 - 0.002f).Then(o), P(sx + 0.02f, 0.05f, t + 0.012f), M.Iron, 0.005f);
        }

        internal static void Rivets(Model m, V3 from, V3 to, int n, V3 normal)
        {
            for (int i = 0; i < n; i++)
            {
                V3 p = from + (to - from) * (n == 1 ? 0.5f : i / (float)(n - 1)) + normal * 0.01f;
                float ax = Math.Abs(normal.Z) > 0.5f ? 90 : 0, az = Math.Abs(normal.X) > 0.5f ? 90 : 0;
                m.Cyl(Xf.Make(p, ax, 0, az), 0.022f, 0.025f, 6, M.Iron, true, false);
            }
        }

        // Rune Algiz (Stamm + zwei Aeste nach oben) leuchtend auf einer Flaeche mit Normale +z, gedreht um rotY.
        internal static void Rune(Model m, V3 c, float size, float rotY, int mat)
        {
            Xf o = Xf.Make(c, 0, rotY, 0);
            m.Box(Xf.At(0, 0, 0).Then(o), P(size * 0.09f, size, 0.02f), mat, 0f);
            m.Box(Xf.Make(P(-size * 0.15f, size * 0.22f, 0), 0, 0, 34).Then(o), P(size * 0.085f, size * 0.50f, 0.02f), mat, 0f);
            m.Box(Xf.Make(P(size * 0.15f, size * 0.22f, 0), 0, 0, -34).Then(o), P(size * 0.085f, size * 0.50f, 0.02f), mat, 0f);
        }

        internal static void Sword(Model m, V3 c, float az, float ay)
        {
            Xf o = Xf.Make(c, 0, ay, az);
            m.Box(Xf.At(0, 0.34f, 0).Then(o), P(0.06f, 0.62f, 0.014f), M.Scrap, 0.004f);
            m.Box(Xf.At(0, 0.02f, 0).Then(o), P(0.22f, 0.04f, 0.05f), M.Iron, 0.008f);
            m.Cyl(Xf.At(0, -0.09f, 0).Then(o), 0.022f, 0.18f, 8, M.Leather);
            m.Cyl(Xf.At(0, -0.19f, 0).Then(o), 0.035f, 0.04f, 8, M.Bronze);
        }
    }
}
