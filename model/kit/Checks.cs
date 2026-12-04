// Huellenpruefung fuer die Recycler-Modelle (nur Vorschau). Prueft je Grundkoerper (Model.Prims), der eine geschlossene
// Huelle sein soll, mit derselben Wicklungsregel wie das Plugin (RecyclerMesh: Dreieck so gedreht, dass seine
// geometrische Normale zur Ecken-Normalen zeigt):
//  1. geschlossen und gleichsinnig: jede gerichtete Kante a->b kommt genau so oft vor wie b->a (keine offenen Raender,
//     keine verdrehten Flaechen);
//  2. nach aussen: das eingeschlossene Volumen (Summe der Tetraeder zum Schwerpunkt) ist positiv.
// Ergebnis als Text. Ergaenzend zeigt die Roentgen-Ansicht (Renderer.XRay) jede von aussen sichtbare Rueckseite magenta.
using System;
using System.Collections.Generic;
using System.Text;

namespace GreatForgeModel
{
    static class Checks
    {
        public sealed class Result
        {
            public int Prims, Closed, Ok, Open, Failed, Tris;
            public readonly List<string> Problems = new List<string>();
            public readonly List<string> OpenKinds = new List<string>();
        }

        public static Result Hull(Model m)
        {
            Result r = new Result();
            r.Tris = m.Tris.Count;
            for (int pi = 0; pi < m.Prims.Count; pi++)
            {
                Prim p = m.Prims[pi];
                if (p.Count == 0) continue;
                r.Prims++;
                if (!p.Closed) { r.Open++; r.OpenKinds.Add(p.Kind); continue; }
                r.Closed++;
                Dictionary<long, int> vid = new Dictionary<long, int>();
                Dictionary<long, int> edges = new Dictionary<long, int>();
                V3 c = new V3(0, 0, 0);
                for (int i = p.Start; i < p.Start + p.Count; i++) { Tri t = m.Tris[i]; c = c + (t.A + t.B + t.C) * (1f / 3); }
                c = c * (1f / p.Count);
                double vol = 0;
                int degenerate = 0;
                for (int i = p.Start; i < p.Start + p.Count; i++)
                {
                    Tri t = m.Tris[i];
                    V3 a = t.A, b = t.B, cc = t.C;
                    V3 g = V3.Cross(b - a, cc - a);
                    if (g.Len < 1e-9f) { degenerate++; continue; }
                    if (V3.Dot(g, t.NA + t.NB + t.NC) < 0) { V3 s = b; b = cc; cc = s; }
                    int ia = Id(vid, a), ib = Id(vid, b), ic = Id(vid, cc);
                    Edge(edges, ia, ib); Edge(edges, ib, ic); Edge(edges, ic, ia);
                    vol += V3.Dot(a - c, V3.Cross(b - c, cc - c)) / 6.0;
                }
                int unpaired = 0;
                foreach (KeyValuePair<long, int> e in edges)
                {
                    int from = (int)(e.Key >> 32), to = (int)(e.Key & 0xffffffffL);
                    int back;
                    edges.TryGetValue(((long)to << 32) | (uint)from, out back);
                    if (back != e.Value) unpaired += Math.Abs(e.Value - back);
                }
                bool ok = unpaired == 0 && vol > 0;
                if (ok) r.Ok++;
                else
                {
                    r.Failed++;
                    Tri t0 = m.Tris[p.Start];
                    r.Problems.Add(string.Format("#{0} {1} bei ({2:F2}; {3:F2}; {4:F2}): {5} Kanten ohne Gegenstueck, Volumen {6:E2}{7}",
                        pi, p.Kind, t0.A.X, t0.A.Y, t0.A.Z, unpaired, vol, degenerate > 0 ? ", " + degenerate + " entartete Dreiecke" : ""));
                }
            }
            return r;
        }

        static int Id(Dictionary<long, int> vid, V3 p)
        {
            long kx = (long)Math.Round(p.X * 10000) + 1048576, ky = (long)Math.Round(p.Y * 10000) + 1048576, kz = (long)Math.Round(p.Z * 10000) + 1048576;
            long key = (kx << 42) | (ky << 21) | kz;
            int id;
            if (!vid.TryGetValue(key, out id)) { id = vid.Count; vid[key] = id; }
            return id;
        }

        static void Edge(Dictionary<long, int> edges, int a, int b)
        {
            long k = ((long)a << 32) | (uint)b;
            int n;
            edges.TryGetValue(k, out n);
            edges[k] = n + 1;
        }

        // Prueft die Unity-Meshdaten genau so, wie das Plugin sie uebernimmt (MeshBuild): jedes Dreieck Vorderseite zur
        // Normalen (Unity: Cross(b-a, c-a) zeigt zum Betrachter), je Grundkoerper geschlossen + gleichsinnig + Volumen > 0,
        // Ecken je Teil unter 65.000 (16-Bit-Indizes), UVs endlich, Normalen Laenge 1.
        public static string UnityMesh(Model m, List<PartMesh> parts, out int errors)
        {
            StringBuilder sb = new StringBuilder();
            errors = 0;
            int tris = 0, back = 0, badUv = 0, badN = 0;
            foreach (PartMesh pm in parts)
            {
                Dictionary<int, List<int[]>> byPrim = new Dictionary<int, List<int[]>>();
                for (int s = 0; s < pm.Subs.Count; s++)
                    for (int k = 0; k < pm.Subs[s].Count; k += 3)
                    {
                        int i0 = pm.Subs[s][k], i1 = pm.Subs[s][k + 1], i2 = pm.Subs[s][k + 2];
                        tris++;
                        V3 a = pm.Pos[i0], b = pm.Pos[i1], c = pm.Pos[i2];
                        if (V3.Dot(V3.Cross(b - a, c - a), pm.Nrm[i0] + pm.Nrm[i1] + pm.Nrm[i2]) <= 0f) back++;
                        int prim = pm.SubPrims[s][k / 3];
                        List<int[]> l;
                        if (!byPrim.TryGetValue(prim, out l)) { l = new List<int[]>(); byPrim[prim] = l; }
                        l.Add(new[] { i0, i1, i2 });
                    }
                for (int i = 0; i < pm.Pos.Count; i++)
                {
                    if (float.IsNaN(pm.U[i]) || float.IsInfinity(pm.U[i]) || float.IsNaN(pm.V[i]) || float.IsInfinity(pm.V[i])) badUv++;
                    if (Math.Abs(pm.Nrm[i].Len - 1f) > 0.01f) badN++;
                }
                int closedOk = 0, closedBad = 0;
                foreach (KeyValuePair<int, List<int[]>> kv in byPrim)
                {
                    if (!m.Prims[kv.Key].Closed) continue;
                    Dictionary<long, int> vid = new Dictionary<long, int>(), edges = new Dictionary<long, int>();
                    double vol = 0;
                    foreach (int[] t in kv.Value)
                    {
                        V3 a = pm.Pos[t[0]], b = pm.Pos[t[1]], c = pm.Pos[t[2]];
                        int ia = Id(vid, a), ib = Id(vid, b), ic = Id(vid, c);
                        Edge(edges, ia, ib); Edge(edges, ib, ic); Edge(edges, ic, ia);
                        vol += V3.Dot(a, V3.Cross(b, c)) / 6.0;
                    }
                    int unpaired = 0;
                    foreach (KeyValuePair<long, int> e in edges)
                    {
                        int from = (int)(e.Key >> 32), to = (int)(e.Key & 0xffffffffL), rev;
                        edges.TryGetValue(((long)to << 32) | (uint)from, out rev);
                        if (rev != e.Value) unpaired++;
                    }
                    if (unpaired == 0 && vol > 0) closedOk++; else closedBad++;
                }
                errors += closedBad + (pm.Pos.Count >= 65000 ? 1 : 0);
                sb.AppendLine(string.Format("  {0}: {1} Ecken, {2} Untermeshes (Materialien {3}), Drehpunkt ({4:F2}; {5:F2}; {6:F2}), Huellen ok {7}, fehlerhaft {8}",
                    pm.Name, pm.Pos.Count, pm.Subs.Count, string.Join(",", pm.Mats.ConvertAll(x => Surfaces.Name(x)).ToArray()),
                    pm.Pivot.X, pm.Pivot.Y, pm.Pivot.Z, closedOk, closedBad));
            }
            errors += back + badUv + badN;
            sb.Insert(0, string.Format("Unity-Meshdaten (MeshBuild, wie im Plugin): {0} Dreiecke, Rueckseiten zur Normalen {1}, ungueltige UVs {2}, Normalen nicht Laenge 1: {3}{4}",
                tris, back, badUv, badN, Environment.NewLine));
            return sb.ToString();
        }

        // Auswahlregel fuer das Vorlagenmaterial (Ursache von "durchsichtig" in 1.1.0).
        public static string MaterialRuleTests(out int errors)
        {
            object[][] cases = {
                new object[] { "Valheim/Snow Mesh", 2000, false, 0 },      // Vorlage von 1.1.0 (Server-Log)
                new object[] { "Custom/Piece", 2000, true, 0 },            // Schnee-Renderer, gleich welcher Shader
                new object[] { "Custom/Piece", 2000, false, 2 },
                new object[] { "Custom/Piece", 2450, false, 1 },           // Alpha-Test: deckend genug
                new object[] { "Custom/Piece", 3000, false, 0 },           // transparent
                new object[] { "Legacy Shaders/Transparent/Diffuse", 2000, false, 0 },
                new object[] { "", 2000, false, 0 } };
            StringBuilder sb = new StringBuilder("Shader-Regel (MaterialRule.Score): ");
            errors = 0;
            foreach (object[] c in cases)
            {
                int got = MaterialRule.Score((string)c[0], (int)c[1], (bool)c[2]);
                bool ok = got == (int)c[3];
                if (!ok) errors++;
                sb.Append(ok ? "ok" : "FEHLER").Append(" [").Append(c[0]).Append('/').Append(c[1]).Append((bool)c[2] ? "/Schnee" : "").Append(" -> ").Append(got).Append("] ");
            }
            return sb.ToString();
        }

        public static string Report(string title, Result r)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(title + ": " + r.Tris + " Dreiecke, " + r.Prims + " Grundkoerper");
            sb.AppendLine("  geschlossen verlangt: " + r.Closed + ", davon geschlossen + gleichsinnig + nach aussen: " + r.Ok + ", fehlerhaft: " + r.Failed);
            Dictionary<string, int> open = new Dictionary<string, int>();
            foreach (string k in r.OpenKinds) { int n; open.TryGetValue(k, out n); open[k] = n + 1; }
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, int> kv in open) parts.Add(kv.Value + " x " + kv.Key);
            sb.AppendLine("  absichtlich offen: " + (parts.Count == 0 ? "keine" : string.Join(", ", parts.ToArray())));
            foreach (string s in r.Problems) sb.AppendLine("  FEHLER " + s);
            return sb.ToString();
        }
    }
}
