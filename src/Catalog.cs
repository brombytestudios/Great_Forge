// Laufzeit-Katalog: welche Stationen die Great Forge abdeckt, Biom ihrer Baukosten und Erweiterungen, und welche Stufe
// ein Rezept in welcher Qualitaet braucht. Liest ZNetScene (Bauteile) und ObjectDB (Rezepte), sobald beide da sind;
// baut neu, wenn sich ObjectDB oder die Config aendert. Die Regeln selbst stehen in Tiers.cs (offline getestet).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Senfdeckel.GreatForge
{
    static class Catalog
    {
        static readonly Dictionary<string, StationInfo> byName = new Dictionary<string, StationInfo>();
        static readonly List<StationInfo> all = new List<StationInfo>();
        static readonly List<StationInfo> listed = new List<StationInfo>();
        static readonly Dictionary<string, int> recipeCount = new Dictionary<string, int>();
        static readonly Dictionary<Recipe, int[]> needCache = new Dictionary<Recipe, int[]>();
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, int[]> perTier = new Dictionary<string, int[]>();
        static readonly int[] totalPerTier = new int[Biomes.Max + 1];
        static MaterialResolver resolver;
        static ObjectDB builtFor;
        static ZNetScene builtScene;
        static int builtRecipes = -1;
        static bool dirty = true, builtWithPlayer;
        static int rawDepth;

        public static bool Ready { get { return !dirty && builtFor != null && builtFor == ObjectDB.instance; } }

        public static void Invalidate() { dirty = true; }

        // Innerhalb dieses Bereichs liefern die Anzeige-Patches die echten Werte (Stufe des Rezepts ohne Great Forge).
        public static IDisposable Raw() { rawDepth++; return new RawScope(); }

        public static bool InRaw { get { return rawDepth > 0; } }

        sealed class RawScope : IDisposable
        {
            bool done;
            public void Dispose() { if (!done) { done = true; rawDepth--; } }
        }

        public static bool EnsureReady()
        {
            ObjectDB db = ObjectDB.instance;
            ZNetScene scene = ZNetScene.instance;
            if (db == null || scene == null || db.m_recipes == null || db.m_recipes.Count == 0) return false;
            // Mit Spieler einmal neu: ohne Spieler (Laden der Welt) gilt fuer die Stationsstufen Valheims Formel, mit Spieler
            // kommen die Patches anderer Mods (ItemManager, PoV) dazu (RawLevel).
            bool withPlayer = Player.m_localPlayer != null;
            if (!dirty && builtFor == db && builtScene == scene && builtRecipes == db.m_recipes.Count && (builtWithPlayer || !withPlayer)) return true;
            builtWithPlayer = withPlayer;
            try { Build(db, scene); }
            catch (Exception e)
            {
                GreatForgePlugin.WarnOnce("catalog", "Great-Forge-Katalog nicht gebaut: " + e);
                return false;
            }
            return true;
        }

        public static bool IsCovered(string stationName) { return stationName != null && byName.ContainsKey(stationName); }

        public static StationInfo Station(string stationName)
        {
            StationInfo s;
            return stationName != null && byName.TryGetValue(stationName, out s) ? s : null;
        }

        // Station, deren Rezept es ist (Herstellen; bei reinen Aufwert-/Reparatur-Rezepten die Reparatur-Station).
        public static CraftingStation StationOf(Recipe r)
        {
            if (r == null) return null;
            return r.m_craftingStation != null ? r.m_craftingStation : r.m_repairStation;
        }

        public static bool Covers(Recipe r, out StationInfo st)
        {
            CraftingStation cs = StationOf(r);
            st = cs != null ? Station(cs.m_name) : null;
            return st != null;
        }

        // Reparieren und PoV-Zerlegen: wie Valheims CanRepair zaehlt Herstell- ODER Reparatur-Station. Rueckgabe: noetige
        // Schmiede-Stufe, 0 wenn keine der beiden abgedeckt ist.
        public static int RepairTier(Recipe r)
        {
            if (r == null) return 0;
            StationInfo st;
            if (Covers(r, out st)) return Needed(r, 1);
            st = r.m_repairStation != null ? Station(r.m_repairStation.m_name) : null;
            return st != null ? st.TierForLevel(Math.Max(1, r.m_minStationLevel)) : 0;
        }

        // Stationen fuer die Filterleiste (Reihenfolge der Config, nur mit Rezepten).
        static readonly IList<StationInfo> listedView = listed.AsReadOnly();   // eine Huelle, keine Allokation je Aufruf
        public static IList<StationInfo> Listed { get { return listedView; } }

        public static int RecipeCount(StationInfo s)
        {
            int n;
            return s != null && recipeCount.TryGetValue(s.Name, out n) ? n : 0;
        }

        public static Dictionary<string, int> KnownFor(int tier) { return KnownLevels.For(all, tier); }

        public static Sprite IconOf(StationInfo s)
        {
            Sprite sp;
            return s != null && icons.TryGetValue(s.Name, out sp) ? sp : null;
        }

        // Zahl der abgedeckten Rezepte, die genau diese Stufe zum Herstellen brauchen (alle Stationen).
        public static int RecipesAt(int tier) { return tier >= 1 && tier <= Biomes.Max ? totalPerTier[tier] : 0; }

        // Benoetigte Stufe (1..7) fuer ein abgedecktes Rezept in Qualitaet q; 0, wenn nicht abgedeckt.
        public static int Needed(Recipe r, int quality)
        {
            StationInfo st;
            if (!Covers(r, out st)) return 0;
            if (quality < 1) quality = 1;
            int[] cached;
            if (!needCache.TryGetValue(r, out cached) || cached.Length <= quality)
            {
                int[] grown = new int[Math.Max(quality + 1, 6)];
                if (cached != null) Array.Copy(cached, grown, cached.Length);
                cached = grown;
                needCache[r] = cached;
            }
            if (cached[quality] > 0) return cached[quality];
            int level = RawLevel(r, quality);
            var ins = new List<string>();
            if (r.m_resources != null)
                foreach (Piece.Requirement q in r.m_resources)
                    if (q != null && q.m_resItem != null && q.GetAmount(quality) > 0) ins.Add(q.m_resItem.gameObject.name);
            int need = RecipeNeeds.Needed(st, level, ins, resolver != null ? (Func<string, int>)resolver.TierOf : Biomes.OfMaterial);
            cached[quality] = need;
            return need;
        }

        // Stationsstufe, die das Rezept an der echten Station braucht, mit allen Patches anderer Mods (PoV, ItemManager,
        // RecipeManager), aber ohne die eigene Anzeige. ItemManager liest dabei Player.m_localPlayer; ohne Spieler (Server)
        // oder bei einem Fehler gilt Valheims Formel.
        static int RawLevel(Recipe r, int quality)
        {
            int vanilla = Math.Max(1, r.m_minStationLevel) + quality - 1;
            if (Player.m_localPlayer == null) return vanilla;
            try
            {
                using (Raw()) return r.GetRequiredStationLevel(quality);
            }
            catch (Exception e)
            {
                GreatForgePlugin.WarnOnce("rawlevel", "Stationsstufe eines Rezepts nicht lesbar (" + e.GetType().Name + "), nehme Valheims Formel.");
                return vanilla;
            }
        }

        // Stufe, ab der eine Station ueberhaupt in der Schmiede erscheint.
        public static int UnlockTier(StationInfo s) { return s != null ? s.BaseTier : Biomes.Max; }

        // Stationen, die genau mit dieser Stufe neu dazukommen (fuer "Unlocks:" im Upgrade-Fenster).
        public static List<StationInfo> UnlockedAt(int tier)
        {
            var l = new List<StationInfo>();
            foreach (StationInfo s in listed) if (s.BaseTier == tier) l.Add(s);
            return l;
        }

        static void Build(ObjectDB db, ZNetScene scene)
        {
            byName.Clear(); all.Clear(); listed.Clear(); recipeCount.Clear(); needCache.Clear(); icons.Clear(); perTier.Clear();
            Array.Clear(totalPerTier, 0, totalPerTier.Length);
            var problems = new List<string>();
            Biomes.SetOverrides(GreatForgePlugin.MaterialOverrides, problems);
            Dictionary<string, int[]> overrides;
            StationOverrides.Parse(GreatForgePlugin.StationOverridesText, out overrides, problems);

            // Zutaten je Item-Prefab (erstes aktives Rezept) fuer Mod-Materialien ohne Tabelleneintrag.
            var ingredients = new Dictionary<string, IList<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (Recipe r in db.m_recipes)
            {
                if (r == null || !r.m_enabled || r.m_item == null || r.m_resources == null) continue;
                string item = r.m_item.gameObject.name;
                if (ingredients.ContainsKey(item)) continue;
                var l = new List<string>();
                foreach (Piece.Requirement q in r.m_resources) if (q != null && q.m_resItem != null && q.m_amount > 0) l.Add(q.m_resItem.gameObject.name);
                ingredients[item] = l;
            }
            resolver = new MaterialResolver(p => { IList<string> l; return ingredients.TryGetValue(p, out l) ? l : null; });

            // Stationen und Erweiterungen aus den Bauteilen.
            List<string> included = GreatForgePlugin.IncludedStations;
            var stationPrefab = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
            var extsOf = new Dictionary<string, List<Piece>>();
            foreach (GameObject go in scene.m_prefabs)
            {
                if (go == null) continue;
                CraftingStation cs = go.GetComponent<CraftingStation>();
                if (cs != null && !stationPrefab.ContainsKey(go.name)) stationPrefab[go.name] = go;
                StationExtension ext = go.GetComponent<StationExtension>();
                Piece ep = go.GetComponent<Piece>();
                if (ext != null && ext.m_craftingStation != null && ep != null)
                {
                    List<Piece> l;
                    if (!extsOf.TryGetValue(ext.m_craftingStation.m_name, out l)) extsOf[ext.m_craftingStation.m_name] = l = new List<Piece>();
                    l.Add(ep);
                }
            }
            var missing = new List<string>();
            foreach (string prefab in included)
            {
                GameObject go;
                if (!stationPrefab.TryGetValue(prefab, out go)) { missing.Add(prefab); continue; }
                CraftingStation cs = go.GetComponent<CraftingStation>();
                if (cs == null || string.IsNullOrEmpty(cs.m_name) || Forge.IsForge(cs) || byName.ContainsKey(cs.m_name)) continue;
                var info = new StationInfo(go.name, cs.m_name, CostTier(go.GetComponent<Piece>()));
                List<Piece> exts;
                if (extsOf.TryGetValue(cs.m_name, out exts))
                {
                    var seen = new HashSet<string>();
                    foreach (Piece ep in exts)
                        if (seen.Add(ep.gameObject.name)) info.AddExtension(CostTier(ep));
                }
                int[] fixedTiers;
                if (overrides.TryGetValue(go.name, out fixedTiers)) info.Apply(fixedTiers);
                byName[cs.m_name] = info;
                all.Add(info);
                Piece sp = go.GetComponent<Piece>();
                Sprite icon = cs.m_icon != null ? cs.m_icon : (sp != null ? sp.m_icon : null);
                if (icon != null) icons[cs.m_name] = icon;
            }

            // Rezepte zaehlen (nur aktive, nur abgedeckte Stationen).
            foreach (Recipe r in db.m_recipes)
            {
                if (r == null || !r.m_enabled || r.m_item == null) continue;
                StationInfo st;
                if (!Covers(r, out st)) continue;
                int n;
                recipeCount.TryGetValue(st.Name, out n);
                recipeCount[st.Name] = n + 1;
            }
            foreach (StationInfo s in all) if (RecipeCount(s) > 0) listed.Add(s);

            // Rezepte je benoetigter Stufe (Herstellen, Qualitaet 1), damit man sieht, was welche Stufe freischaltet.
            foreach (Recipe r in db.m_recipes)
            {
                if (r == null || !r.m_enabled || r.m_item == null) continue;
                StationInfo st;
                if (!Covers(r, out st)) continue;
                int[] a;
                if (!perTier.TryGetValue(st.Name, out a)) perTier[st.Name] = a = new int[Biomes.Max + 1];
                int need = Needed(r, 1);
                a[need]++;
                totalPerTier[need]++;
            }

            builtFor = db;
            builtScene = scene;
            builtRecipes = db.m_recipes.Count;
            dirty = false;
            Report(problems, missing);
        }

        static string lastReport;

        static void Report(List<string> problems, List<string> missing)
        {
            var lines = new List<string>();
            foreach (StationInfo s in all)
            {
                string dist = "";
                int[] a;
                if (perTier.TryGetValue(s.Name, out a))
                    for (int t = 1; t <= Biomes.Max; t++) if (a[t] > 0) dist += " " + Biomes.Roman(t) + ":" + a[t];
                lines.Add("  " + s.Describe() + "; " + RecipeCount(s) + " Rezepte" + (dist.Length > 0 ? ", je Stufe" + dist : ""));
            }
            if (missing.Count > 0) lines.Add("  nicht im Spiel: " + string.Join(", ", missing.ToArray()));
            IList<string> unknown = resolver.Unknown;
            if (unknown.Count > 0)
            {
                var shown = new List<string>();
                for (int i = 0; i < unknown.Count && i < 40; i++) shown.Add(unknown[i]);
                lines.Add("  Materialien ohne Biom (" + unknown.Count + ", zaehlen nicht): " + string.Join(", ", shown.ToArray()) + (unknown.Count > 40 ? ", ..." : ""));
            }
            foreach (string p in problems) lines.Add("  Config: " + p);
            string text = string.Join("\n", lines.ToArray());
            if (text == lastReport) return;
            lastReport = text;
            GreatForgePlugin.Log.LogInfo("Great-Forge-Katalog: " + all.Count + " Stationen, " + listed.Count + " mit Rezepten\n" + text);
        }

        // Biom der Baukosten eines Bauteils (hoechstes Material), unbekannt = Meadows.
        static int CostTier(Piece p)
        {
            int t = 0;
            if (p != null && p.m_resources != null)
                foreach (Piece.Requirement q in p.m_resources)
                {
                    if (q == null || q.m_resItem == null || q.m_amount <= 0) continue;
                    int m = resolver.TierOf(q.m_resItem.gameObject.name);
                    if (m > t) t = m;
                }
            return t < 1 ? Biomes.Meadows : t;
        }

        // Fuer den Bericht im Log (einmal je Build).
        public static IList<string> UnknownMaterials { get { return resolver != null ? resolver.Unknown : new List<string>(); } }
    }
}
