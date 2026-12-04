// Ausbau der Great Forge mit Material aus Truhen im Umkreis, so wie Path of Valheiman beim Craften und Bauen
// (Spieltest 04.12.2026: das Ausbau-Fenster zaehlte nur das Inventar). Nur Reflection; per IL geprueft an PoV 6.0.16 und
// 7.0.2 (dort gleich):
// - Freigabe wie beim Bauen: CraftAttributes.ChestsFor(Piece) fuer das Bauteil der Schmiede (Talent 219 "Craft from
//   chests" oder 637 "Chests for building"). Der Ausbau entspricht dem Bau einer Stations-Erweiterung.
// - Truhen: Conveniences.Chests(Player) sucht um die aktuelle Station mit PoVs Radius (eigener Wert der Station, Config
//   oder Baureichweite 10..24 m); Conveniences.None(Liste) = keine Truhen und keine Schubladen.
// - Zaehlen: Conveniences.CountEverywhere(Player, Name, Truhen) = Inventar + Truhen (+ Schubladen).
// - Nehmen: erst das Inventar, dann je Truhe Conveniences.TakeFrom(Truhe, Name, Rest, -1) (PoV klaert den Besitz, bei
//   fremden Truhen per RPC an den Besitzer), dann KgDrawersCompat.Take(drawers, ...), wie PoVs ConsumeResources.
// Das Craften an der Schmiede braucht nichts davon: PoVs Pruefung und Abzug haengen nicht von der Art der Station ab.
// Ohne PoV oder bei geaenderter Signatur: nur das Inventar (wie 1.0.0), eine Warnung im Log.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.GreatForge
{
    static class PovChests
    {
        static bool tried, ok;
        static Func<Player, List<Container>> fChests;
        static Func<List<Container>, bool> fNone;
        static Func<Player, string, List<Container>, int> fCount;
        static Func<Container, string, int, int, int> fTake;
        static Func<Piece, bool> fFor;
        static FieldInfo fDrawers;
        static MethodInfo mDrawerTake;

        public static bool Ready { get { Ensure(); return ok; } }

        static void Ensure()
        {
            if (tried) return;
            tried = true;
            Type conv = AccessTools.TypeByName("PassiveTree.Conveniences");
            Type attrs = AccessTools.TypeByName("PassiveTree.CraftAttributes");
            if (conv == null || attrs == null) return;   // ohne PoV: still, nur Inventar
            string missing = "";
            fChests = Bind<Func<Player, List<Container>>>(conv, "Chests", new[] { typeof(Player) }, ref missing);
            fNone = Bind<Func<List<Container>, bool>>(conv, "None", new[] { typeof(List<Container>) }, ref missing);
            fCount = Bind<Func<Player, string, List<Container>, int>>(conv, "CountEverywhere",
                new[] { typeof(Player), typeof(string), typeof(List<Container>) }, ref missing);
            fTake = Bind<Func<Container, string, int, int, int>>(conv, "TakeFrom",
                new[] { typeof(Container), typeof(string), typeof(int), typeof(int) }, ref missing);
            fFor = Bind<Func<Piece, bool>>(attrs, "ChestsFor", new[] { typeof(Piece) }, ref missing);
            // Schubladen (kg ItemDrawers) nur, wenn PoV sie kennt; fehlen sie, bleibt es bei Truhen.
            fDrawers = AccessTools.Field(conv, "drawers");
            Type kg = AccessTools.TypeByName("PassiveTree.KgDrawersCompat");
            if (fDrawers != null && kg != null)
                mDrawerTake = AccessTools.Method(kg, "Take", new[] { fDrawers.FieldType, typeof(string), typeof(int), typeof(int) });
            if (mDrawerTake != null && mDrawerTake.ReturnType != typeof(int)) mDrawerTake = null;
            ok = missing.Length == 0;
            if (ok) GreatForgePlugin.Log.LogInfo("Ausbau der Great Forge: Truhen im Umkreis ueber Path of Valheiman (wie beim Bauen)" +
                (mDrawerTake != null ? ", Schubladen auch." : "."));
            else GreatForgePlugin.Log.LogWarning("Ausbau der Great Forge: PoV-Truhen nicht gefunden (" + missing.Trim() +
                "), nur Inventar.");
        }

        static T Bind<T>(Type t, string name, Type[] args, ref string missing) where T : class
        {
            MethodInfo m = AccessTools.Method(t, name, args);
            Type ret = typeof(T).GetMethod("Invoke").ReturnType;
            if (m == null || !m.IsStatic || m.ReturnType != ret) { missing += " " + t.Name + "." + name; return null; }
            try { return Delegate.CreateDelegate(typeof(T), m) as T; }
            catch (Exception) { missing += " " + t.Name + "." + name; return null; }
        }

        static void Fail(Exception e)
        {
            ok = false;
            GreatForgePlugin.WarnOnce("povchests", "Truhen fuer den Ausbau abgeschaltet (" + e.Message + "), nur Inventar.");
        }

        // Truhen fuer den Ausbau an der aktuellen Station (der Schmiede); null, wenn PoV sie nicht freigibt oder keine da sind.
        public static List<Container> For(Player p, Piece forgePiece)
        {
            Ensure();
            if (!ok || p == null || forgePiece == null) return null;
            try
            {
                if (!fFor(forgePiece)) return null;
                List<Container> c = fChests(p);
                return c == null || fNone(c) ? null : c;
            }
            catch (Exception e) { Fail(e); return null; }
        }

        // Inventar plus (wenn chests nicht null) Truhen.
        public static int Count(Player p, string name, List<Container> chests)
        {
            int inv = p.GetInventory().CountItems(name);
            if (chests == null || !ok) return inv;
            try { return Math.Max(inv, fCount(p, name, chests)); }
            catch (Exception e) { Fail(e); return inv; }
        }

        // Nimmt amount: erst Inventar, dann Truhen und Schubladen. Rueckgabe: genommen; fromChests = Anteil ausserhalb
        // des Inventars (fuer eine Rueckgabe ins Inventar, falls etwas fehlt).
        public static int Take(Player p, string name, int amount, List<Container> chests, out int fromChests)
        {
            fromChests = 0;
            Inventory inv = p.GetInventory();
            int own = Math.Min(amount, inv.CountItems(name));
            if (own > 0) inv.RemoveItem(name, own);
            int left = amount - own;
            if (left <= 0 || chests == null || !ok) return own;
            try
            {
                foreach (Container c in chests.ToArray())   // PoV kann die Liste beim Nehmen neu fuellen
                {
                    if (left <= 0) break;
                    if (c == null) continue;
                    int n = fTake(c, name, left, -1);
                    if (n > 0) { left -= n; fromChests += n; }
                }
                if (left > 0 && mDrawerTake != null)
                {
                    object drawers = fDrawers.GetValue(null);
                    if (drawers is ICollection && ((ICollection)drawers).Count > 0)
                    {
                        int n = (int)mDrawerTake.Invoke(null, new object[] { drawers, name, left, -1 });
                        if (n > 0) { left -= n; fromChests += n; }
                    }
                }
            }
            catch (Exception e) { Fail(e); }
            return amount - left;
        }
    }
}
