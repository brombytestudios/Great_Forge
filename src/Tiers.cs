// Stufenlogik der Great Forge ohne Unity: Biom je Material, Stufe je Stationsstufe, benoetigte Stufe eines Rezepts,
// bekannte Stationsstufen je Schmiedenstufe. Getestet offline mit test\TierTest.cs.
// Regel (Entwurf, vom Nutzer freigegeben am 04.12.2026): Auf Stufe X kann die Schmiede alles, was die echten Stationen samt
// Erweiterungen mit Material bis Biom X koennten. Stationsstufe L braucht die L-1 guenstigsten Erweiterungen (nach Biom).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Senfdeckel.GreatForge
{
    public static class Biomes
    {
        public const int Meadows = 1, BlackForest = 2, Swamp = 3, Mountains = 4, Plains = 5, Mistlands = 6, Ashlands = 7, Max = 7;

        static readonly string[] names = { "", "Meadows", "Black Forest", "Swamp", "Mountains", "Plains", "Mistlands", "Ashlands" };
        static readonly string[] roman = { "", "I", "II", "III", "IV", "V", "VI", "VII" };
        static readonly Dictionary<string, int> table = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, int> overrides = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        // Vanilla-Prefabs je Biom. Mod-Materialien laufen ueber ihr Rezept (MaterialResolver) oder die Config.
        static Biomes()
        {
            Add(Meadows, "Wood", "Stone", "Flint", "Resin", "Coal", "Feathers", "LeatherScraps", "DeerHide", "BoneFragments", "Raspberry",
                "Blueberries", "Mushroom", "Dandelion", "Honey", "RawMeat", "DeerMeat", "NeckTail", "TrophyDeer", "TrophyBoar", "HardAntler");
            Add(BlackForest, "FineWood", "RoundLog", "Copper", "CopperOre", "CopperScrap", "Tin", "TinOre", "Bronze", "BronzeNails", "SurtlingCore",
                "TrollHide", "GreydwarfEye", "AncientSeed", "Carrot", "CarrotSeeds", "Thistle", "MushroomYellow", "CryptKey", "TrophyGreydwarf",
                "TrophyFrostTroll", "TrophyTheElder");
            Add(Swamp, "Iron", "IronScrap", "IronOre", "IronNails", "Chain", "ElderBark", "Guck", "Bloodbag", "Entrails", "Ooze", "WitheredBone",
                "Root", "Turnip", "TurnipSeeds", "Chitin", "TrophyDraugr", "TrophyBlob", "TrophyLeech", "Wishbone", "TrophyBonemass");
            Add(Mountains, "Silver", "SilverOre", "WolfPelt", "WolfFang", "WolfClaw", "WolfMeat", "DragonTear", "Obsidian", "Crystal",
                "FreezeGland", "Onion", "OnionSeeds", "FenrisHair", "FenrisClaw", "JuteRed", "DragonEgg", "TrophyWolf", "TrophyFenring",
                "TrophyHatchling", "TrophySGolem", "TrophyDragonQueen");
            Add(Plains, "BlackMetal", "BlackMetalScrap", "Flax", "LinenThread", "Barley", "BarleyFlour", "Cloudberry", "LoxPelt", "LoxMeat",
                "Tar", "Needle", "GoblinTotem", "SerpentScale", "SerpentMeat", "TrophyGoblin", "TrophyLox", "TrophyDeathsquito",
                "TrophyGoblinKing");
            Add(Mistlands, "Carapace", "Eitr", "Sap", "YggdrasilWood", "BlackMarble", "BlackCore", "JuteBlue", "GiantBloodSack", "RoyalJelly",
                "Softtissue", "MechanicalSpring", "ScaleHide", "Mandible", "BugMeat", "HareMeat", "MushroomJotunPuffs", "MushroomMagecap",
                "TrophySeeker", "TrophySeekerBrute", "TrophyGjall", "TrophyTick", "TrophySeekerQueen", "DvergrNeedle", "DvergrKeyFragment");
            Add(Ashlands, "FlametalNew", "FlametalOreNew", "Flametal", "FlametalOre", "CharredBone", "MoltenCore", "Grausten", "Blackwood",
                "AskHide", "AskBladder", "FiddleheadFern", "MorgenHeart", "MorgenSinew", "BellFragment", "CharcoalResin", "CelestialFeather",
                "ProustitePowder", "SulfurStone", "CharredCogwheel", "GemstoneBlue", "GemstoneGreen", "GemstoneRed", "TrophyFader");
        }

        static void Add(int tier, params string[] prefabs)
        {
            foreach (string p in prefabs) table[p] = tier;
        }

        public static string Name(int tier) { return tier >= 1 && tier <= Max ? names[tier] : "?"; }

        public static string Roman(int tier) { return tier >= 1 && tier <= Max ? roman[tier] : tier.ToString(CultureInfo.InvariantCulture); }

        // 0 = unbekannt.
        public static int OfMaterial(string prefab)
        {
            if (string.IsNullOrEmpty(prefab)) return 0;
            int t;
            if (overrides.TryGetValue(prefab, out t)) return t;
            if (table.TryGetValue(prefab, out t)) return t;
            return 0;
        }

        // Config "[Materials] Biome overrides": "Prefab=Stufe, Prefab=Stufe". Ersetzt alle bisherigen Overrides.
        public static void SetOverrides(string cfg, List<string> problems)
        {
            overrides.Clear();
            foreach (string part in (cfg ?? "").Split(','))
            {
                string s = part.Trim();
                if (s.Length == 0) continue;
                string[] kv = s.Split('=');
                int t;
                if (kv.Length != 2 || kv[0].Trim().Length == 0 || !int.TryParse(kv[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out t) ||
                    t < 1 || t > Max)
                {
                    if (problems != null) problems.Add("Biom-Override nicht lesbar: \"" + s + "\" (Prefab=1..7)");
                    continue;
                }
                overrides[kv[0].Trim()] = t;
            }
        }
    }

    // Eine Station (Prefab mit CraftingStation) mit dem Biom ihrer Baukosten und ihrer Erweiterungen.
    public class StationInfo
    {
        public readonly string Prefab, Name;
        readonly int baseTier;
        readonly List<int> ext = new List<int>();
        int[] fixedTiers;

        public StationInfo(string prefab, string name, int baseTier)
        {
            Prefab = prefab;
            Name = name;
            this.baseTier = Clamp(baseTier);
        }

        static int Clamp(int t) { return t < 1 ? 1 : (t > Biomes.Max ? Biomes.Max : t); }

        // Unbekanntes Biom (0) zaehlt als Meadows.
        public void AddExtension(int tier)
        {
            ext.Add(Clamp(tier));
            ext.Sort();
        }

        // Config-Override: Stufe je Stationsstufe ab L1 (Laenge = hoechste Stufe).
        public void Apply(int[] tiers)
        {
            if (tiers == null || tiers.Length == 0) { fixedTiers = null; return; }
            fixedTiers = new int[tiers.Length];
            for (int i = 0; i < tiers.Length; i++) fixedTiers[i] = Clamp(tiers[i]);
        }

        public bool Overridden { get { return fixedTiers != null; } }

        public int BaseTier { get { return fixedTiers != null ? fixedTiers[0] : baseTier; } }

        public int MaxLevel { get { return fixedTiers != null ? fixedTiers.Length : 1 + ext.Count; } }

        public IList<int> ExtensionTiers { get { return ext.AsReadOnly(); } }

        // Stufen ueber der hoechsten erreichbaren Stationsstufe werden auf diese gedeckelt (ItemManager-Rezepte mit L5/L6
        // bei drei Erweiterungen bleiben so herstellbar).
        public int TierForLevel(int level)
        {
            if (level < 1) level = 1;
            if (level > MaxLevel) level = MaxLevel;
            int t = BaseTier;
            if (fixedTiers != null)
            {
                for (int i = 0; i < level; i++) if (fixedTiers[i] > t) t = fixedTiers[i];
                return t;
            }
            if (level >= 2 && ext[level - 2] > t) t = ext[level - 2];
            return t;
        }

        public string Describe()
        {
            var parts = new List<string>();
            for (int l = 1; l <= MaxLevel; l++) parts.Add("L" + l + "=" + Biomes.Roman(TierForLevel(l)));
            return Prefab + " (" + Name + ")" + (Overridden ? " [Config]" : "") + ": " + string.Join(" ", parts.ToArray());
        }
    }

    public static class RecipeNeeds
    {
        // max(Biom der Station inkl. noetiger Erweiterungen, Biom der Zutaten). Unbekannte Zutaten zaehlen nicht.
        public static int Needed(StationInfo st, int requiredLevel, IEnumerable<string> ingredientPrefabs, Func<string, int> materialTier)
        {
            int t = st != null ? st.TierForLevel(requiredLevel) : Biomes.Meadows;
            if (ingredientPrefabs != null)
                foreach (string p in ingredientPrefabs)
                {
                    int m = materialTier(p);
                    if (m > t) t = m;
                }
            return t > Biomes.Max ? Biomes.Max : t;
        }
    }

    // Biom eines Materials: Tabelle/Config, sonst rekursiv ueber das eigene Rezept (z. B. Mod-Barren), sonst 0.
    public class MaterialResolver
    {
        const int MaxDepth = 6;
        readonly Func<string, IList<string>> ingredientsOf;
        readonly Dictionary<string, int> memo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> unknownSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly List<string> unknown = new List<string>();

        public MaterialResolver(Func<string, IList<string>> recipeIngredientsOf)
        {
            ingredientsOf = recipeIngredientsOf;
        }

        // Prefabs, die auf oberster Ebene kein Biom bekamen (je einmal).
        public IList<string> Unknown { get { return unknown.AsReadOnly(); } }

        public int TierOf(string prefab)
        {
            if (string.IsNullOrEmpty(prefab)) return 0;
            bool cut;
            int t = Resolve(prefab, 0, out cut);
            if (t == 0 && unknownSet.Add(prefab)) unknown.Add(prefab);
            return t;
        }

        // cut = Ergebnis durch Tiefe oder Zyklus abgeschnitten; dann nicht merken, damit die Reihenfolge der Abfragen egal ist.
        int Resolve(string prefab, int depth, out bool cut)
        {
            cut = false;
            int t = Biomes.OfMaterial(prefab);
            if (t > 0) return t;
            if (memo.TryGetValue(prefab, out t)) return t;
            if (depth > MaxDepth || visiting.Contains(prefab)) { cut = true; return 0; }
            IList<string> ins = ingredientsOf != null ? ingredientsOf(prefab) : null;
            if (ins == null || ins.Count == 0) { memo[prefab] = 0; return 0; }
            visiting.Add(prefab);
            int best = 0;
            try
            {
                foreach (string i in ins)
                {
                    bool c;
                    int r = Resolve(i, depth + 1, out c);
                    if (c) cut = true;
                    if (r > best) best = r;
                }
            }
            finally { visiting.Remove(prefab); }
            if (!cut) memo[prefab] = best;
            return best;
        }
    }

    public static class KnownLevels
    {
        // Stationsname -> hoechste Stufe, die eine Schmiede dieser Stufe abdeckt. Stationen ueber der Stufe fehlen.
        public static Dictionary<string, int> For(IEnumerable<StationInfo> stations, int forgeTier)
        {
            var d = new Dictionary<string, int>();
            foreach (StationInfo s in stations)
            {
                if (s == null || string.IsNullOrEmpty(s.Name) || s.BaseTier > forgeTier) continue;
                int best = 1;
                for (int l = 2; l <= s.MaxLevel; l++) if (s.TierForLevel(l) <= forgeTier) best = l;
                int old;
                if (!d.TryGetValue(s.Name, out old) || best > old) d[s.Name] = best;
            }
            return d;
        }
    }

    public static class StationOverrides
    {
        // "Prefab=L1;L2,L3,... | Prefab=..." -> Stufe je Stationsstufe. false, wenn ein Eintrag kaputt war (der Rest gilt).
        public static bool Parse(string cfg, out Dictionary<string, int[]> map, List<string> problems)
        {
            map = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
            bool ok = true;
            foreach (string part in (cfg ?? "").Split('|'))
            {
                string s = part.Trim();
                if (s.Length == 0) continue;
                int eq = s.IndexOf('=');
                string name = eq > 0 ? s.Substring(0, eq).Trim() : "";
                var tiers = new List<int>();
                bool bad = name.Length == 0;
                if (!bad)
                    foreach (string v in s.Substring(eq + 1).Replace(';', ',').Split(','))
                    {
                        int t;
                        if (!int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out t) || t < 1 || t > Biomes.Max) { bad = true; break; }
                        tiers.Add(t);
                    }
                if (bad || tiers.Count == 0)
                {
                    ok = false;
                    if (problems != null) problems.Add("Stations-Override nicht lesbar: \"" + s + "\" (Prefab=Basis;L2,L3 mit 1..7)");
                    continue;
                }
                map[name] = tiers.ToArray();
            }
            return ok;
        }
    }
}
