// Modell -> Unity-Meshdaten, ohne Unity (ab Plugin 1.2.0). Das Plugin (RecyclerMesh.cs) kopiert diese Listen nur noch in
// UnityEngine.Mesh; die Vorschau prueft genau dieselben Daten (Checks.UnityMesh). Regeln:
// - Unity ist linkshaendig, das Modell rechtshaendig: x wird gespiegelt (Positionen, Normalen, Drehpunkte).
// - Unity zeichnet nur Vorderseiten (im Uhrzeigersinn; Cross(b-a, c-a) zeigt zum Betrachter): jedes Dreieck wird so
//   gedreht, dass Cross(b-a, c-a) in Unity-Koordinaten zur Ecken-Normalen zeigt.
// - Ein Teil (Model.Part) = ein Mesh, Ecken relativ zum Drehpunkt; ein Untermesh je Material (aufsteigend).
// - UVs aus Surfaces.UV (Modellraum, Versatz je Grundkoerper).
// Dazu die Auswahlregel fuer das Vorlagenmaterial (MaterialRule), damit auch sie offline geprueft werden kann.
using System;
using System.Collections.Generic;

namespace GreatForgeModel
{
    public sealed class PartMesh
    {
        public int Part;
        public string Name;
        public V3 Pivot; // Unity-Raum
        public readonly List<V3> Pos = new List<V3>(), Nrm = new List<V3>();
        public readonly List<float> U = new List<float>(), V = new List<float>();
        public readonly List<int> Mats = new List<int>();
        public readonly List<List<int>> Subs = new List<List<int>>();
        public readonly List<List<int>> SubPrims = new List<List<int>>(); // je Dreieck die Nummer des Grundkoerpers
    }

    public static class MeshBuild
    {
        public const string BodyName = "Body", BigGearName = "GearBig", SmallGearName = "GearSmall";

        public static V3 ToUnity(V3 v) { return new V3(-v.X, v.Y, v.Z); }

        // Recycler: Teil 0 = Body, Zahnraeder mit ihren Drehpunkten.
        public static List<PartMesh> Build(Model m, V3 bigPivot, V3 smallPivot)
        {
            Dictionary<int, string> names = new Dictionary<int, string> { { 0, BodyName }, { Designs.BigGear, BigGearName }, { Designs.SmallGear, SmallGearName } };
            Dictionary<int, V3> pivots = new Dictionary<int, V3> { { Designs.BigGear, bigPivot }, { Designs.SmallGear, smallPivot } };
            return Build(m, names, pivots);
        }

        // Allgemein: names/pivots je Model.Part (fehlt ein Drehpunkt: Ursprung; fehlt ein Name: "Part<n>").
        public static List<PartMesh> Build(Model m, Dictionary<int, string> names, Dictionary<int, V3> pivots)
        {
            SortedDictionary<int, SortedDictionary<int, List<Tri>>> parts = new SortedDictionary<int, SortedDictionary<int, List<Tri>>>();
            foreach (Tri t in m.Tris)
            {
                SortedDictionary<int, List<Tri>> byMat;
                if (!parts.TryGetValue(t.Part, out byMat)) { byMat = new SortedDictionary<int, List<Tri>>(); parts[t.Part] = byMat; }
                List<Tri> l;
                if (!byMat.TryGetValue(t.Mat, out l)) { l = new List<Tri>(); byMat[t.Mat] = l; }
                l.Add(t);
            }
            List<PartMesh> result = new List<PartMesh>();
            foreach (KeyValuePair<int, SortedDictionary<int, List<Tri>>> pk in parts)
            {
                V3 pivot;
                if (!pivots.TryGetValue(pk.Key, out pivot)) pivot = new V3(0, 0, 0);
                string name;
                if (!names.TryGetValue(pk.Key, out name)) name = "Part" + pk.Key;
                PartMesh pm = new PartMesh { Part = pk.Key, Name = name, Pivot = ToUnity(pivot) };
                foreach (KeyValuePair<int, List<Tri>> mk in pk.Value)
                {
                    List<int> idx = new List<int>(mk.Value.Count * 3), prims = new List<int>(mk.Value.Count);
                    foreach (Tri t in mk.Value)
                    {
                        V3 avg = t.NA + t.NB + t.NC;
                        if (avg.Len < 1e-6f) avg = V3.Cross(t.B - t.A, t.C - t.A);
                        V3 a = ToUnity(t.A - pivot), b = ToUnity(t.B - pivot), c = ToUnity(t.C - pivot);
                        V3 na = ToUnity(t.NA), nb = ToUnity(t.NB), nc = ToUnity(t.NC);
                        float ua, va, ub, vb, uc, vc;
                        Surfaces.UV(t.A, avg, t.Grain, t.Mat, t.Prim, out ua, out va);
                        Surfaces.UV(t.B, avg, t.Grain, t.Mat, t.Prim, out ub, out vb);
                        Surfaces.UV(t.C, avg, t.Grain, t.Mat, t.Prim, out uc, out vc);
                        bool flip = V3.Dot(V3.Cross(b - a, c - a), na + nb + nc) < 0f;
                        int i0 = pm.Pos.Count;
                        Add(pm, a, na, ua, va);
                        if (flip) { Add(pm, c, nc, uc, vc); Add(pm, b, nb, ub, vb); }
                        else { Add(pm, b, nb, ub, vb); Add(pm, c, nc, uc, vc); }
                        idx.Add(i0); idx.Add(i0 + 1); idx.Add(i0 + 2);
                        prims.Add(t.Prim);
                    }
                    pm.Mats.Add(mk.Key);
                    pm.Subs.Add(idx);
                    pm.SubPrims.Add(prims);
                }
                result.Add(pm);
            }
            return result;
        }

        static void Add(PartMesh pm, V3 p, V3 n, float u, float v)
        {
            pm.Pos.Add(p); pm.Nrm.Add(n); pm.U.Add(u); pm.V.Add(v);
        }
    }

    // Welches Material der Vanilla-Truhe als Vorlage taugt (Ursache von "durchsichtig" in 1.1.0: die Schnee-Auflage).
    public static class MaterialRule
    {
        // 0 = unbrauchbar (Schnee-Renderer, Schnee-/transparente/Partikel-Shader, Queue ab 3000), 1 = Alpha-Test
        // (Queue 2450..2999, deckend genug), 2 = deckend (Queue unter 2450). Genommen wird das erste mit der hoechsten Wertung.
        public static int Score(string shaderName, int renderQueue, bool snowRenderer)
        {
            if (snowRenderer || string.IsNullOrEmpty(shaderName)) return 0;
            string s = shaderName.ToLowerInvariant();
            if (s.Contains("snow") || s.Contains("transparent") || s.Contains("particle") || s.Contains("hidden/")) return 0;
            if (renderQueue >= 3000) return 0;
            return renderQueue >= 2450 ? 1 : 2;
        }
    }
}
