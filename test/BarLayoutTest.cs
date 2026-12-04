// Offline-Test fuer src\BarLayout.cs (ohne Unity/Valheim). Bauen und starten: test\Run-Tests.ps1
// Quellen: src\BarLayout.cs
// Prueft Entwurf B (Auswahl und "Upgrade" rechts in SeneaLs Stationskarte): Auswahl, Knopf und Text ueberlappen bei keiner
// Breite, Knopf endet vor SeneaLs rechter Gruppe, volle Groessen wenn Platz ist, Text bekommt den Rest; die Ersatzleiste
// bleibt im Bild; Auswahlliste und Ausbau-Fenster bleiben im Crafting-Fenster.
// Zeichnet ausserdem eine Skizze (SeneaL-Karte mit verschiedenen rechten Gruppen, offene Liste, Ersatzdarstellung) nach
// %TEMP%\greatforge-tests\layout-skizze.png oder in den als Argument genannten Pfad. Masse aus BarLayout und SeneaLs
// Kartenaufbau (IL von SeneaL UI 1.2.10); die Breiten von Rauten, Reparieren und Kisten-Radius sind geschaetzt.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using Senfdeckel.GreatForge;

static class BarLayoutTest
{
    static int fails, checks;
    const float Eps = 0.001f;

    static void Check(bool ok, string what)
    {
        checks++;
        if (!ok && fails < 25) Console.WriteLine("FEHLER: " + what);
        if (!ok) fails++;
    }

    static int Main(string[] args)
    {
        // 1) Auswahl und Knopf vor rightLimit, Text ab textLeft.
        float full = BarLayout.TextMin + BarLayout.TextGap + BarLayout.PickMax + BarLayout.CtlGap + BarLayout.UpW;
        float tight = BarLayout.TextMin + BarLayout.TextGap + BarLayout.PickMin + BarLayout.CtlGap + BarLayout.UpMin;
        foreach (float textLeft in new[] { 14f, 54f })
        {
            float lastPick = 0f;
            for (float right = textLeft; right <= 1200f; right += 0.5f)
            {
                Span pick, up;
                float textW;
                BarLayout.Controls(right, textLeft, out pick, out up, out textW);
                string at = string.Format(" (links {0}, rechts {1})", textLeft, right);
                Check(Math.Abs(up.Right - right) < Eps, "Knopf endet vor der Gruppe" + at);
                Check(Math.Abs(pick.Right + BarLayout.CtlGap - up.X) < Eps, "Abstand Auswahl-Knopf" + at);
                Check(pick.W >= BarLayout.PickMin - Eps && pick.W <= BarLayout.PickMax + Eps, "Breite Auswahl " + pick.W + at);
                Check(up.W >= BarLayout.UpMin - Eps && up.W <= BarLayout.UpW + Eps, "Breite Knopf " + up.W + at);
                Check(textW >= 0f && Math.Abs(textW - Math.Max(0f, pick.X - BarLayout.TextGap - textLeft)) < Eps, "Text endet vor der Auswahl" + at);
                Check(pick.W >= lastPick - Eps, "Auswahl waechst mit dem Platz" + at);
                lastPick = pick.W;
                if (right - textLeft >= full)
                    Check(Math.Abs(pick.W - BarLayout.PickMax) < Eps && Math.Abs(up.W - BarLayout.UpW) < Eps && textW >= BarLayout.TextMin - Eps
                        && BarLayout.ShowCount(pick), "volle Groessen bei Platz" + at);
                if (right - textLeft >= tight) Check(textW >= BarLayout.TextMin - Eps, "Text mindestens TextMin" + at);
            }
        }
        // SeneaL (CraftView._w 700/760 -> Karte 656/716), nur Rauten (~84 breit): Knopf voll, Auswahl mit Rezeptzahl
        // (bei 656: 226 statt 232), Text mindestens TextMin.
        foreach (float card in new[] { 656f, 716f })
        {
            Span pick, up;
            float textW;
            BarLayout.Controls(card - 84f - BarLayout.ClusterGap, 54f, out pick, out up, out textW);
            Check(pick.W >= 220f && BarLayout.ShowCount(pick) && Math.Abs(up.W - BarLayout.UpW) < Eps && textW >= BarLayout.TextMin - Eps,
                "Karte " + card + " nur Rauten: Auswahl " + pick.W + ", Knopf " + up.W + ", Text " + textW);
        }

        // 2) Ersatzleiste ueber dem Fenster: Oberkante bleibt im Bild, sonst direkt ueber dem Fenster.
        for (float screenTop = 200f; screenTop <= 800f; screenTop += 50f)
            for (float panelTop = -400f; panelTop <= screenTop; panelTop += 7f)
                foreach (float barH in new[] { 32f, 52f, 120f })
                {
                    float y = BarLayout.AboveY(panelTop, barH, screenTop);
                    Check(y + barH <= screenTop - BarLayout.ScreenMargin + Eps, string.Format("Leiste im Bild: top={0} panel={1} h={2}", screenTop, panelTop, barH));
                    if (panelTop + BarLayout.Gap + barH <= screenTop - BarLayout.ScreenMargin)
                        Check(Math.Abs(y - (panelTop + BarLayout.Gap)) < Eps, "direkt ueber dem Fenster");
                }

        // 3) Auswahlliste (13 Zeilen) und Ausbau-Fenster im Crafting-Fenster, Knopf irgendwo darin.
        Check(Math.Abs(BarLayout.ListHeight(13) - (2 * BarLayout.ListPad + 13 * BarLayout.ListRowH)) < Eps, "Hoehe der Liste");
        foreach (float pw in new[] { 300f, 400f, 520f, 640f, 760f, 900f })
            foreach (float ph in new[] { 320f, 500f, 760f, 1000f })
            {
                float xMin = -pw / 2, xMax = pw / 2, yMin = -ph / 2, yMax = ph / 2;
                foreach (float want in new[] { BarLayout.ListW, BarLayout.PopW })
                {
                    float w = BarLayout.PopWidth(pw, want);
                    Check(w <= want + Eps && w >= BarLayout.PopMinW - Eps, "Breite Fenster " + pw);
                    if (pw >= BarLayout.PopMinW + 2 * BarLayout.Margin) Check(w <= pw - 2 * BarLayout.Margin + Eps, "passt in die Breite " + pw);
                    foreach (float h in new[] { 180f, 298f, BarLayout.ListHeight(13) })
                    {
                        if (h > ph - 2 * BarLayout.Margin || w > pw - 2 * BarLayout.Margin) continue;
                        for (float bx = xMin; bx <= xMax; bx += 23f)
                            for (float by = yMin; by <= yMax; by += 19f)
                            {
                                float x, y;
                                BarLayout.PopAt(bx, by, w, h, xMin, yMin, xMax, yMax, out x, out y);
                                bool inside = x <= xMax - BarLayout.Margin + Eps && x - w >= xMin + BarLayout.Margin - Eps &&
                                    y <= yMax - BarLayout.Margin + Eps && y - h >= yMin + BarLayout.Margin - Eps;
                                Check(inside, string.Format("Fenster im Crafting-Fenster: {0}x{1}, Knopf {2},{3}, Fenster {4}x{5}", w, h, bx, by, pw, ph));
                            }
                    }
                }
            }
        // Ueblicher Fall: Auswahl oben rechts in der Karte -> Liste buendig darunter.
        {
            float x, y;
            float pw = 760f, ph = 760f, btnRight = -pw / 2 + 22f + 500f, btnBottom = ph / 2 - (18f + 5f + 32f);
            BarLayout.PopAt(btnRight, btnBottom, BarLayout.ListW, BarLayout.ListHeight(13), -pw / 2, -ph / 2, pw / 2, ph / 2, out x, out y);
            Check(Math.Abs(x - btnRight) < Eps && Math.Abs(y - (btnBottom - BarLayout.Gap)) < Eps, "Liste buendig unter der Auswahl");
        }

        string path = args.Length > 0 ? args[0] : Path.Combine(Path.Combine(Path.GetTempPath(), "greatforge-tests"), "layout-skizze.png");
        try { Sketch.Draw(path); Console.WriteLine("Skizze: " + path); }
        catch (Exception e) { Check(false, "Skizze nicht gezeichnet: " + e.Message); }

        Console.WriteLine(string.Format("BarLayoutTest: {0} Pruefungen, {1} Fehler", checks, fails));
        return fails == 0 ? 0 : 1;
    }
}

// Schema-Skizze in SeneaLs Farben (Parchment, Ash, Amber auf dunklem Holz).
static class Sketch
{
    static readonly Color Bg = Color.FromArgb(0x12, 0x0F, 0x0C), Panel = Color.FromArgb(0x24, 0x1C, 0x16), Card = Color.FromArgb(0x2E, 0x24, 0x1B),
        Line = Color.FromArgb(0x5A, 0x48, 0x34), Text = Color.FromArgb(0xEF, 0xE6, 0xD3), Muted = Color.FromArgb(0xA9, 0x9C, 0x86),
        Accent = Color.FromArgb(0xD1, 0xAE, 0x5D), OnPrimary = Color.FromArgb(0x2A, 0x1F, 0x0A), Surface = Color.FromArgb(0x1C, 0x17, 0x13),
        Chip = Color.FromArgb(0x3A, 0x2E, 0x22), ChipOn = Color.FromArgb(0x5C, 0x42, 0x21), Game = Color.FromArgb(0x30, 0x3A, 0x2C);

    static readonly string[] Names = { "Workbench", "Forge", "Black Forge", "Galdr Table", "Artisan Table", "Fletcher Table",
        "Hunter Table", "Munitions Bench", "Warrior Forge", "Magic Weaver", "Artisan Workshop", "Naval Workbench" };
    static readonly int[] Unlock = { 1, 2, 6, 6, 4, 2, 2, 2, 2, 2, 2, 3 };
    static readonly int[] Count = { 140, 261, 167, 36, 8, 38, 91, 15, 82, 73, 35, 22 };
    const int Tier = 2;

    public static void Draw(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var bmp = new Bitmap(1520, 1010, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Bg);
            using (var f = new Font("Segoe UI", 11f, FontStyle.Bold))
            {
                Label(g, "SeneaL-Fenster 760: nur Rauten rechts (Auswahlliste offen)", 20, 10, f, Accent);
                Label(g, "Fenster 760 mit Kisten-Radius und Reparieren rechts", 820, 10, f, Accent);
                Label(g, "Fenster 700 mit Kisten-Radius und Reparieren (eng)", 820, 200, f, Accent);
                Label(g, "Ohne SeneaL: 1280x720 (halbe Groesse), Fenster oben am Rand", 820, 400, f, Accent);
            }
            float[] none = { }, both = { 110f, 34f };
            SeneaL(g, 20, 40, 760, 720, none, true);
            SeneaL(g, 820, 40, 760 * 0.85f, 140, both, false, 760);
            SeneaL(g, 820, 230, 700 * 0.85f, 140, both, false, 700);
            Vanilla(g, 820, 430);
            using (var f = new Font("Segoe UI", 9f))
                Label(g, "Skizze aus BarLayout (Masse) und SeneaLs Kartenaufbau (IL SeneaL UI 1.2.10); Breiten von Rauten/Reparieren/Radius geschaetzt. Kein Spielbild.", 20, 985, f, Muted);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    // Crafting-Fenster mit SeneaLs Stationskarte (bei (22,18), Breite W-44, Hoehe 42); rechts SeneaLs Gruppe
    // (extras von links nach rechts, dann Rauten), davor Auswahl und Knopf aus BarLayout.Controls.
    static void SeneaL(Graphics g, float ox, float oy, float drawW, float h, float[] extras, bool listOpen, float realW = 760)
    {
        float s = drawW / realW;   // Massstab der Skizze
        Fill(g, Panel, ox, oy, drawW, h, Line);
        float cw = realW - 44, ch = 42;
        Func<float, float> X = v => ox + (22 + v) * s;
        float cy = oy + 18 * s;
        Fill(g, Card, X(0), cy, cw * s, ch * s, Line);
        // Rechte Gruppe: Rauten buendig rechts, davor Reparieren (16 Abstand), davor Radius (8 Abstand).
        float pipsW = 84f, left = cw - pipsW;
        for (int i = 0; i < 7; i++) Diamond(g, X(left + 6 + i * 12), cy + 15 * s, 4f * s, i < Tier ? Accent : Line);
        float gap = 16f;
        for (int i = extras.Length - 1; i >= 0; i--)
        {
            left -= gap + extras[i];
            Fill(g, Chip, X(left), cy + 3 * s, extras[i] * s, 36 * s, Line);
            using (var f = new Font("Segoe UI", 7f * s + 1f)) Center(g, extras[i] > 60 ? "Chest radius" : "Rep", X(left), cy + 3 * s, extras[i] * s, 36 * s, f, Muted);
            gap = 8f;
        }
        Span pick, up;
        float textW;
        BarLayout.Controls(left - BarLayout.ClusterGap, 54f, out pick, out up, out textW);
        // Symbol, Name, Unterzeile (bis textW).
        Fill(g, Chip, X(6), cy + 4 * s, 34 * s, 34 * s, Line);
        using (var f = new Font("Segoe UI", 7f * s + 1f, FontStyle.Bold)) Center(g, "GF", X(6), cy + 4 * s, 34 * s, 34 * s, f, Accent);
        var textBox = new RectangleF(X(54), cy + 2 * s, textW * s, 38 * s);
        using (var p = new Pen(Color.FromArgb(70, Accent)) { DashStyle = DashStyle.Dot }) g.DrawRectangle(p, textBox.X, textBox.Y, textBox.Width, textBox.Height);
        using (var f = new Font("Segoe UI", 10.5f * s, FontStyle.Bold)) Clip(g, "Great Forge", f, Text, textBox.X, cy + 3 * s, textBox.Width);
        using (var f = new Font("Segoe UI", 8.5f * s)) Clip(g, "Tier II of VII · Black Forest", f, Muted, textBox.X, cy + 22 * s, textBox.Width);
        // Auswahl und Knopf.
        float by = cy + 5 * s;
        Fill(g, ChipOn, X(pick.X), by, pick.W * s, 32 * s, Accent);
        Fill(g, Chip, X(pick.X) + 8 * s, by + 4 * s, 24 * s, 24 * s, Line);
        using (var f = new Font("Segoe UI", 9.5f * s, FontStyle.Bold)) Clip(g, "Forge", f, Text, X(pick.X) + 38 * s, by + 7 * s, (pick.W - (BarLayout.ShowCount(pick) ? 62 : 26) - 38) * s);
        if (BarLayout.ShowCount(pick)) using (var f = new Font("Segoe UI", 8.5f * s)) Label(g, "261", X(pick.Right) - 56 * s, by + 8 * s, f, Muted);
        using (var f = new Font("Segoe UI", 9f * s)) Label(g, "v", X(pick.Right) - 18 * s, by + 7 * s, f, Text);
        Fill(g, Accent, X(up.X), by, up.W * s, 32 * s, Accent);
        using (var f = new Font("Segoe UI", 9.5f * s, FontStyle.Bold)) Center(g, "Upgrade", X(up.X), by, up.W * s, 32 * s, f, OnPrimary);
        using (var f = new Font("Segoe UI", 8f))
            Label(g, string.Format("Auswahl {0:0}, Knopf {1:0}, Text {2:0}{3}", pick.W, up.W, textW, textW < BarLayout.TextMin ? " (Unterzeile gekuerzt)" : ""), ox, oy + h + 4, f, Muted);
        // Reiter und Liste von SeneaL darunter (y = 18 + 42 + 12).
        float ty = oy + 72 * s;
        string[] tabs = { "CRAFT", "UPGRADE", "SALVAGE", "INDEX" };
        using (var f = new Font("Segoe UI", 9f * s))
            for (int i = 0; i < tabs.Length; i++) Label(g, tabs[i], X(10 + i * 110), ty, f, i == 0 ? Accent : Muted);
        if (h < 300) return;
        float ly = ty + 40 * s;
        Fill(g, Card, X(0), ly, 232 * s, oy + h - 18 - ly, Line);
        Fill(g, Card, X(242), ly, (cw - 242) * s, oy + h - 18 - ly, Line);
        using (var f = new Font("Segoe UI", 9f))
            for (int i = 0; i < 12 && ly + 10 + i * 34 + 28 < oy + h - 20; i++) Label(g, "Recipe " + (i + 1), X(10), ly + 10 + i * 34, f, Muted);
        if (!listOpen) return;
        // Auswahlliste: Unity-Koordinaten mit der Fenstermitte als Ursprung.
        float lw = BarLayout.PopWidth(realW, BarLayout.ListW), lh = BarLayout.ListHeight(Names.Length + 1), x, y;
        BarLayout.PopAt(-realW / 2 + 22 + pick.Right, (h / s) / 2 - (18 + 5 + 32), lw, lh, -realW / 2, -(h / s) / 2, realW / 2, (h / s) / 2, out x, out y);
        float px = ox + (realW / 2 + x - lw) * s, py = oy + ((h / s) / 2 - y) * s;
        using (var sh = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillRectangle(sh, px + 5, py + 6, lw * s, lh * s);
        Fill(g, Surface, px, py, lw * s, lh * s, Accent);
        float ry = py + BarLayout.ListPad * s;
        using (var fn = new Font("Segoe UI", 9.5f * s))
        using (var fb = new Font("Segoe UI", 9.5f * s, FontStyle.Bold))
            for (int i = -1; i < Names.Length; i++)
            {
                bool locked = i >= 0 && Unlock[i] > Tier, on = i == 1;
                if (on) Fill(g, ChipOn, px + 6 * s, ry, (lw - 12) * s, (BarLayout.ListRowH - 2) * s, Accent);
                int a = locked ? 110 : 255;
                Fill(g, Color.FromArgb(a, Chip), px + 12 * s, ry + 3 * s, 22 * s, 22 * s, Color.FromArgb(a, Line));
                Label(g, i < 0 ? "All stations" : Names[i], px + 44 * s, ry + 5 * s, on ? fb : fn, Color.FromArgb(a, Text));
                string r = i < 0 ? "139" : (locked ? "Tier " + Roman(Unlock[i]) : Count[i].ToString());
                SizeF sz = g.MeasureString(r, fn);
                Label(g, r, px + (lw - 14) * s - sz.Width, ry + 5 * s, fn, locked ? Accent : Muted);
                ry += BarLayout.ListRowH * s;
            }
    }

    // Ohne SeneaL: eigener Rahmen mit Titel, Auswahl und Knopf ueber m_crafting, an den oberen Bildrand geklemmt (Massstab 0,5).
    static void Vanilla(Graphics g, float ox, float oy)
    {
        const float s = 0.5f, sw = 1280, shh = 720, pad = 10;
        Fill(g, Game, ox, oy, sw * s, shh * s, Line);
        float panelW = 560, panelH = 600, panelLeft = -560, panelTop = shh / 2 - 40;
        float barH = BarLayout.RowH + 2 * pad;
        float y = BarLayout.AboveY(panelTop, barH, shh / 2);
        Func<float, float> X = ux => ox + (ux + sw / 2) * s;
        Func<float, float> Y = uy => oy + (shh / 2 - uy) * s;
        Fill(g, Panel, X(panelLeft), Y(panelTop), panelW * s, panelH * s, Line);
        using (var f = new Font("Segoe UI", 8f)) Label(g, "Crafting (Vanilla)", X(panelLeft) + 8, Y(panelTop) + 30, f, Muted);
        Fill(g, Surface, X(panelLeft), Y(y + barH), panelW * s, barH * s, Accent);
        Span pick, up;
        float textW;
        BarLayout.Controls(panelW - pad, pad + 4, out pick, out up, out textW);
        using (var f = new Font("Segoe UI", 6.5f, FontStyle.Bold)) Clip(g, "GREAT FORGE  Tier II of VII · Black Forest", f, Text, X(panelLeft + pad + 4), Y(y + barH) + 8, textW * s);
        Fill(g, ChipOn, X(panelLeft + pick.X), Y(y + barH - pad), pick.W * s, BarLayout.RowH * s, Accent);
        using (var f = new Font("Segoe UI", 6.5f, FontStyle.Bold)) Label(g, "All stations   139  v", X(panelLeft + pick.X) + 4, Y(y + barH - pad) + 4, f, Text);
        Fill(g, Accent, X(panelLeft + up.X), Y(y + barH - pad), up.W * s, BarLayout.RowH * s, Accent);
        using (var f = new Font("Segoe UI", 6.5f, FontStyle.Bold)) Center(g, "Upgrade", X(panelLeft + up.X), Y(y + barH - pad), up.W * s, BarLayout.RowH * s, f, OnPrimary);
        using (var f = new Font("Segoe UI", 8f))
            Label(g, string.Format("Leiste {0:0} hoch, Oberkante {1:0} unter dem Bildrand", barH, shh / 2 - (y + barH)), ox, oy + shh * s + 6, f, Muted);
    }

    static void Fill(Graphics g, Color c, float x, float y, float w, float h, Color border)
    {
        using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h);
        using (var p = new Pen(border, 1f)) g.DrawRectangle(p, x, y, w, h);
    }

    static void Label(Graphics g, string s, float x, float y, Font f, Color c)
    {
        using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y);
    }

    static void Clip(Graphics g, string s, Font f, Color c, float x, float y, float w)
    {
        using (var b = new SolidBrush(c))
        using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            g.DrawString(s, f, b, new RectangleF(x, y, Math.Max(1f, w), f.Height + 2), sf);
    }

    static void Center(Graphics g, string s, float x, float y, float w, float h, Font f, Color c)
    {
        using (var b = new SolidBrush(c))
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            g.DrawString(s, f, b, new RectangleF(x, y, w, h), sf);
    }

    static void Diamond(Graphics g, float x, float y, float r, Color c)
    {
        using (var b = new SolidBrush(c))
            g.FillPolygon(b, new[] { new PointF(x, y - r), new PointF(x + r, y), new PointF(x, y + r), new PointF(x - r, y) });
    }

    static string Roman(int t)
    {
        string[] r = { "", "I", "II", "III", "IV", "V", "VI", "VII" };
        return t >= 0 && t < r.Length ? r[t] : t.ToString();
    }
}
