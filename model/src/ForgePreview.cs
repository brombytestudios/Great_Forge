// Vorschau und Pruefung der Great-Forge-Entwuerfe (nur Vorschau; Einstieg /main:GreatForgeModel.ForgePreview).
// Aufruf: ForgePreview.exe <Ausgabeordner> [Entwuerfe, z. B. "ABC" oder "A"]
// Ergebnis in <Ausgabeordner>:
//  _entwuerfe.png          Zeilen A/B/C, Spalten Stufe I / IV / VII (vorn links) und VII von vorn rechts
//  _huellenpruefung.txt    je Entwurf (Stufe VII, alle Teile): Huellen, Unity-Meshdaten, Shader-Regel, Masse, Roentgen
//  <E>_roentgen.png        sechs Richtungen ohne Boden, Rueckseiten magenta
//  <E>_T<n>_*.png          grosse Ansichten
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace GreatForgeModel
{
    static class ForgePreview
    {
        static readonly string[] ViewNames = { "vorne", "rechts", "hinten", "links", "schräg von oben", "schräg von unten" };
        static readonly V3[] ViewEyes = {
            new V3(0.4f, 1.9f, 6.2f), new V3(6.2f, 1.9f, 0.4f), new V3(-0.4f, 1.9f, -6.2f),
            new V3(-6.2f, 1.9f, -0.4f), new V3(-3.4f, 5.6f, 4.0f), new V3(3.6f, -1.8f, 4.4f) };
        static readonly V3 Target = new V3(0f, 1.2f, 0f);
        static readonly int[] SheetTiers = { 1, 4, 7 };
        const float Tol = 0.06f; // Ueberstand (Dachkante, Schindeln) ueber die Grundflaeche hinaus

        public static Dictionary<int, string> PartNames()
        {
            Dictionary<int, string> d = new Dictionary<int, string> { { 0, "Base" } };
            for (int t = 2; t <= 7; t++) d[t] = "Tier" + t;
            return d;
        }

        static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : "preview";
            string drafts = args.Length > 1 ? args[1].ToUpperInvariant() : "ABC";
            Directory.CreateDirectory(outDir);
            DateTime t0 = DateTime.Now;
            StringBuilder rep = new StringBuilder();
            rep.AppendLine("Huellenpruefung Great Forge, " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            rep.AppendLine("Regel wie im Plugin: Wicklung je Dreieck nach der Ecken-Normalen; Unity zeichnet nur Vorderseiten.");
            rep.AppendLine("Grundflaeche x +-" + Designs.HalfX + ", z +-" + Designs.HalfZ + ", Hoehe <= " + Designs.MaxY + " m (Toleranz " + Tol + " m).");
            rep.AppendLine();
            int failed = 0;
            int ruleErrors;
            string ruleText = Checks.MaterialRuleTests(out ruleErrors);
            failed += ruleErrors;

            List<Bitmap> sheet = new List<Bitmap>();
            List<string> rowTitles = new List<string>();
            foreach (char d in drafts)
            {
                ForgeAnchors a;
                Model full = Designs.Forge(d, 7, out a);
                rowTitles.Add(full.Title);
                Checks.Result r = Checks.Hull(full);
                rep.Append(Checks.Report(full.Title + " (Stufe VII, alle Teile)", r));
                int meshErrors;
                rep.Append(Checks.UnityMesh(full, MeshBuild.Build(full, PartNames(), new Dictionary<int, V3>()), out meshErrors));
                int boundErrors;
                rep.AppendLine(Bounds(full, out boundErrors));
                rep.AppendLine(PartStats(full));
                rep.AppendLine(string.Format("  Anker: Feuer {0}, Rauch {1}, Amboss {2}, Runen {3}", S(a.Fire), S(a.Smoke), S(a.Anvil), S(a.Runes)));
                failed += r.Failed + meshErrors + boundErrors;

                StringBuilder line = new StringBuilder("  Roentgen (sichtbare Rueckseiten-Pixel): ");
                List<Bitmap> xr = new List<Bitmap>();
                int back = 0;
                for (int v = 0; v < ViewEyes.Length; v++)
                {
                    Renderer rr = new Renderer { XRay = true, Textured = true, W = 480, H = 365, Eye = ViewEyes[v], Target = Target };
                    xr.Add(rr.Render(full));
                    line.Append(ViewNames[v]).Append(' ').Append(rr.LastBackPixels).Append(v + 1 < ViewEyes.Length ? ", " : "");
                    back += rr.LastBackPixels;
                }
                rep.AppendLine(line.ToString());
                rep.AppendLine();
                failed += back > 0 ? 1 : 0;
                Sheet(Path.Combine(outDir, d + "_roentgen.png"), xr, 3, 480, 365, new[] { "", "" }, new string[0]);
                foreach (Bitmap b in xr) b.Dispose();

                foreach (int tier in SheetTiers)
                {
                    ForgeAnchors ta;
                    Model m = Designs.Forge(d, tier, out ta);
                    m.Ground(9f);
                    Renderer rr = new Renderer { Textured = true, W = 520, H = 420, Eye = new V3(-3.9f, 2.9f, 5.0f), Target = new V3(0, 1.15f, 0) };
                    sheet.Add(rr.Render(m));
                }
                Model back7 = Designs.Forge(d, 7, out a);
                back7.Ground(9f);
                Renderer rb = new Renderer { Textured = true, W = 520, H = 420, Eye = new V3(4.6f, 2.0f, 4.0f), Target = new V3(0, 1.1f, 0) };
                sheet.Add(rb.Render(back7));

                Model g7 = Designs.Forge(d, 7, out a);
                g7.Ground(9f);
                Big(g7, d + "_T7_vorne-links.png", new V3(-3.6f, 2.4f, 4.6f), new V3(0, 1.15f, 0), outDir);
                Big(g7, d + "_T7_nah.png", new V3(-1.2f, 1.7f, 2.6f), new V3(-0.2f, 0.95f, 0f), outDir);
                Model g1 = Designs.Forge(d, 1, out a);
                g1.Ground(9f);
                Big(g1, d + "_T1_vorne-rechts.png", new V3(3.6f, 2.2f, 4.6f), new V3(0, 1.15f, 0), outDir);
            }
            rep.Append(ruleText).AppendLine();
            Sheet(Path.Combine(outDir, "_entwuerfe.png"), sheet, 4, 520, 420, rowTitles.ToArray(),
                new[] { "Stufe I", "Stufe IV", "Stufe VII", "Stufe VII, vorn rechts" });
            foreach (Bitmap b in sheet) b.Dispose();

            rep.AppendLine("Ergebnis: " + (failed == 0 ? "bestanden (Huellen geschlossen und nach aussen, keine Rueckseite sichtbar, Masse eingehalten)" : "NICHT bestanden (" + failed + " Fehler)"));
            File.WriteAllText(Path.Combine(outDir, "_huellenpruefung.txt"), rep.ToString(), new UTF8Encoding(false));
            Console.Write(rep.ToString());
            Console.WriteLine("Dauer " + (DateTime.Now - t0).TotalSeconds.ToString("F0") + " s");
            return failed == 0 ? 0 : 3;
        }

        static string S(V3 v) { return string.Format("({0:F2} {1:F2} {2:F2})", v.X, v.Y, v.Z); }

        static string Bounds(Model m, out int errors)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
            foreach (Tri t in m.Tris)
                foreach (V3 p in new[] { t.A, t.B, t.C })
                {
                    x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X); y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y); z0 = Math.Min(z0, p.Z); z1 = Math.Max(z1, p.Z);
                }
            errors = 0;
            if (x0 < -Designs.HalfX - Tol || x1 > Designs.HalfX + Tol) errors++;
            if (z0 < -Designs.HalfZ - Tol || z1 > Designs.HalfZ + Tol) errors++;
            if (y0 < -0.02f || y1 > Designs.MaxY + 0.01f) errors++; // Bodenplatten duerfen 2 cm einsinken
            return string.Format("  Masse: x {0:F2}..{1:F2}, y {2:F2}..{3:F2}, z {4:F2}..{5:F2} m{6}", x0, x1, y0, y1, z0, z1, errors > 0 ? "  FEHLER: ausserhalb" : "");
        }

        static string PartStats(Model m)
        {
            SortedDictionary<int, int> c = new SortedDictionary<int, int>();
            foreach (Tri t in m.Tris) { int n; c.TryGetValue(t.Part, out n); c[t.Part] = n + 1; }
            StringBuilder sb = new StringBuilder("  Dreiecke: " + m.Tris.Count + " (");
            bool first = true;
            foreach (KeyValuePair<int, int> kv in c)
            {
                sb.Append(first ? "" : ", ").Append(kv.Key == 0 ? "Grund" : "Stufe " + kv.Key).Append(' ').Append(kv.Value);
                first = false;
            }
            return sb.Append(")").ToString();
        }

        static void Big(Model m, string file, V3 eye, V3 target, string outDir)
        {
            Renderer r = new Renderer { Textured = true, Eye = eye, Target = target };
            using (Bitmap b = r.Render(m)) b.Save(Path.Combine(outDir, file), ImageFormat.Png);
        }

        static void Sheet(string file, List<Bitmap> imgs, int cols, int w, int h, string[] rowTitles, string[] colTitles)
        {
            int rows = (imgs.Count + cols - 1) / cols, lw = rowTitles.Length > 0 && rowTitles[0].Length > 0 ? 170 : 0, th = colTitles.Length > 0 ? 30 : 0, pad = 8;
            using (Bitmap sheet = new Bitmap(lw + cols * (w + pad) + pad, th + rows * (h + pad) + pad))
            using (Graphics g = Graphics.FromImage(sheet))
            using (Font f = new Font("Segoe UI", 12, FontStyle.Bold))
            using (Brush txt = new SolidBrush(Color.FromArgb(235, 225, 205)))
            {
                g.Clear(Color.FromArgb(24, 24, 28));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                for (int c = 0; c < cols && c < colTitles.Length; c++) g.DrawString(colTitles[c], f, txt, lw + pad + c * (w + pad), 5);
                if (lw > 0)
                    for (int r = 0; r < rows && r < rowTitles.Length; r++)
                        g.DrawString(rowTitles[r], f, txt, new RectangleF(6, th + pad + r * (h + pad) + h / 2 - 20, lw - 10, 60));
                for (int i = 0; i < imgs.Count; i++)
                {
                    int r = i / cols, c = i % cols;
                    g.DrawImage(imgs[i], new Rectangle(lw + pad + c * (w + pad), th + pad + r * (h + pad), w, h));
                }
                sheet.Save(file, ImageFormat.Png);
            }
        }
    }
}
