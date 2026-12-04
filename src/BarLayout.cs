// Reine Rechnung der Stationswahl (ohne Unity), damit die Offline-Tests sie pruefen und skizzieren (test\BarLayoutTest.cs).
// Entwurf B (vom Nutzer gewaehlt am 04.12.2026): Auswahl (Symbol, Name, Rezeptzahl) und "Upgrade" rechts in SeneaLs
// Stationskarte, links vor SeneaLs eigener Gruppe (Kisten-Radius, Reparieren, Rauten); die Karte wird nicht hoeher.
// Dazu das Klemmen der Ersatzleiste ueber dem Fenster und der Fenster (Auswahlliste, Ausbau) im Crafting-Fenster.
// Koordinaten: x nach rechts; bei AboveY und PopAt wie in Unity-UI y nach oben.
using System;

namespace Senfdeckel.GreatForge
{
    struct Span
    {
        public float X, W;
        public Span(float x, float w) { X = x; W = w; }
        public float Right { get { return X + W; } }
    }

    static class BarLayout
    {
        public const float RowH = 32f, PickMax = 232f, PickMin = 120f, PickCountMin = 190f, UpW = 112f, UpMin = 88f,
            CtlGap = 8f, ClusterGap = 12f, TextMin = 150f, TextGap = 10f,
            ListW = 300f, ListRowH = 30f, ListPad = 8f,
            PopW = 380f, PopMinW = 260f, Margin = 8f, Gap = 6f, ScreenMargin = 4f;

        // Auswahl (pick) und Knopf (up) buendig vor rightLimit; der Text links ab textLeft bekommt den Rest (textW).
        // Bei Platznot wird erst die Auswahl schmaler (bis PickMin, ohne Rezeptzahl), dann der Knopf (bis UpMin), dann der Text.
        public static void Controls(float rightLimit, float textLeft, out Span pick, out Span up, out float textW)
        {
            float avail = rightLimit - textLeft - TextMin - TextGap;
            float upW = UpW, pickW = PickMax;
            if (upW + CtlGap + pickW > avail)
            {
                pickW = Math.Max(PickMin, avail - CtlGap - upW);
                if (upW + CtlGap + pickW > avail) upW = Math.Max(UpMin, avail - CtlGap - pickW);
            }
            up = new Span(rightLimit - upW, upW);
            pick = new Span(up.X - CtlGap - pickW, pickW);
            textW = Math.Max(0f, pick.X - TextGap - textLeft);
        }

        public static bool ShowCount(Span pick) { return pick.W >= PickCountMin - 0.5f; }

        // Hoehe der Auswahlliste mit rows Zeilen ("All stations" eingeschlossen).
        public static float ListHeight(int rows) { return 2 * ListPad + rows * ListRowH; }

        // Breite eines Fensters (Auswahlliste, Ausbau): hoechstens want, sonst so breit, wie das Crafting-Fenster mit Rand
        // erlaubt, mindestens PopMinW.
        public static float PopWidth(float panelW, float want)
        {
            return Math.Max(PopMinW, Math.Min(want, panelW - 2 * Margin));
        }

        public static float PopWidth(float panelW) { return PopWidth(panelW, PopW); }

        // Ohne SeneaL: Unterkante der Leiste knapp ueber dem Fenster; die Oberkante bleibt im Bild (ScreenMargin unter dem
        // oberen Rand). Reicht der Platz nicht, liegt die Leiste ueber dem oberen Teil des Fensters.
        public static float AboveY(float panelTop, float barH, float screenTop)
        {
            float y = panelTop + Gap;
            float max = screenTop - ScreenMargin - barH;
            return y > max ? max : y;
        }

        // Fenster mit Pivot oben rechts: rechte Kante buendig mit dem Knopf, Oberkante Gap darunter; in das Fenster
        // [xMin..xMax] x [yMin..yMax] geklemmt (Margin Rand). Ist das Fenster zu niedrig, bleibt die Oberkante sichtbar.
        public static void PopAt(float btnRight, float btnBottom, float w, float h,
            float xMin, float yMin, float xMax, float yMax, out float x, out float y)
        {
            x = btnRight;
            if (x > xMax - Margin) x = xMax - Margin;
            if (x - w < xMin + Margin) x = xMin + Margin + w;
            y = btnBottom - Gap;
            if (y - h < yMin + Margin) y = yMin + Margin + h;
            if (y > yMax - Margin) y = yMax - Margin;
        }
    }
}
