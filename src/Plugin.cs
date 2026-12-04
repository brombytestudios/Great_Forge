// Great Forge (Grosse Schmiede): kompaktes Gebaeude, an dem man die Rezepte von zwoelf Ausruestungs-Stationen
// (Vanilla, Therzie, Dreanegade) im gewohnten Crafting-Fenster herstellt. Oben eine Filterleiste je Station, rechts der
// Ausbau in sieben Stufen (eine je Biom). Auf Stufe X kann die Schmiede alles, was die echten Stationen samt Erweiterungen
// mit Material bis Biom X koennten. Entwurf vom Nutzer freigegeben am 04.12.2026: Docs\GrosseSchmiede.md.
// Gehoert auf den Server und zu allen Spielern (Jotunn prueft das beim Verbinden). PoV und SeneaL nur weich.
// Gebaut mit csc (.NET Framework 4, C# 5): Tools\GreatForge\Build-GreatForge.ps1
using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace Senfdeckel.GreatForge
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid, BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency(PovBridge.PovGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(Bridge.ApiGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(Bridge.UiGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public class GreatForgePlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "senfdeckel.greatforge";
        public const string PluginName = "Great Forge";
        public const string PluginVersion = "1.0.3";   // 1.0.3: Ausbau-Kosten x2 mit Config-Migration (Docs\GrosseSchmiede.md)

        internal static ManualLogSource Log;
        internal static Harmony HarmonyInstance;   // auch fuer spaete Patches (SeneaL UI, SeneaLCard)
        static readonly HashSet<string> warned = new HashSet<string>();
        static ConfigEntry<string> cfgStations, cfgStationOverrides, cfgMaterialOverrides, cfgBuildStation;
        static readonly ConfigEntry<string>[] cfgTier = new ConfigEntry<string>[Biomes.Max + 1];
        static ConfigEntry<bool> cfgRoof, cfgNormalMaps;

        const string DefaultStations = "piece_workbench, forge, blackforge, piece_magetable, piece_artisanstation, Armory_TW, FletcherTable_TW, " +
            "HunterTable_DO, MunitionsBench_DO, WarriorForge_DO, MagicWeaver_DO, ArtisanWorkshop_DO, NavalWorkbench_DO";

        public static List<string> IncludedStations
        {
            get
            {
                var l = new List<string>();
                string v = cfgStations != null ? cfgStations.Value : DefaultStations;
                foreach (string s in (v ?? "").Split(',')) { string t = s.Trim(); if (t.Length > 0 && !l.Contains(t)) l.Add(t); }
                return l;
            }
        }

        public static string StationOverridesText { get { return cfgStationOverrides != null ? cfgStationOverrides.Value : ""; } }
        public static string MaterialOverrides { get { return cfgMaterialOverrides != null ? cfgMaterialOverrides.Value : ""; } }
        public static string BuildStation { get { return cfgBuildStation != null ? cfgBuildStation.Value.Trim() : "piece_workbench"; } }
        public static bool RequireRoof { get { return cfgRoof != null && cfgRoof.Value; } }
        public static bool NormalMaps { get { return cfgNormalMaps == null || cfgNormalMaps.Value; } }

        // Kosten der Stufe (1 = Baukosten, wirkt nach Neustart; 2..7 = Ausbau, wirkt sofort).
        public static string TierCost(int tier)
        {
            if (tier < 1 || tier > Biomes.Max) return "";
            return cfgTier[tier] != null ? cfgTier[tier].Value : Costs.Defaults(tier);
        }

        void Awake()
        {
            Log = Logger;
            // Spielregeln kommen vom Server (Jotunn gleicht IsAdminOnly-Werte beim Verbinden ab).
            cfgStations = Config.Bind("Stations", "Included", DefaultStations, Admin(
                "Prefab-Namen der Stationen, deren Rezepte die Great Forge anbietet (Reihenfolge = Filterleiste). " +
                "Moeglich zusaetzlich: EssenceCauldron_DO, DoctorDesk_DO. Kochen, Brauen, Stonecutter und PoVs Rune Carver gehoeren nicht hinein."));
            cfgStationOverrides = Config.Bind("Stations", "Tier overrides", "", Admin(
                "Stufe (1-7) je Stationsstufe statt der berechneten: Prefab=L1;L2,L3,... mit | getrennt, z. B. HunterTable_DO=4;4,5,5"));
            cfgMaterialOverrides = Config.Bind("Materials", "Biome overrides", "", Admin(
                "Biom (1 Meadows ... 7 Ashlands) fuer Materialien, die die Tabelle nicht kennt: Prefab=Stufe, mit Komma getrennt."));
            for (int t = 1; t <= Biomes.Max; t++)
                cfgTier[t] = Config.Bind("Tiers", "Tier " + t + " (" + Biomes.Name(t) + ")", Costs.Defaults(t), Admin(
                    (t == 1 ? "Baukosten (wirkt nach Neustart)" : "Kosten fuer den Ausbau auf diese Stufe") +
                    ": Prefab:Menge, mit Komma getrennt; Prefab-Alternativen mit | (die erste vorhandene zaehlt)."));
            MigrateConfig();
            cfgBuildStation = Config.Bind("Piece", "Build station", "piece_workbench", Admin("Station in Reichweite zum Bauen. Wirkt nach Neustart."));
            cfgRoof = Config.Bind("Piece", "Require roof", false, Admin("Braucht die Great Forge ein Dach (wie die Werkbank)? Wirkt nach Neustart."));
            cfgNormalMaps = Config.Bind("Model", "Normal maps", true, "Eigene Normalmaps fuer Stein, Holz und Metall des Modells (nur Optik, je Spieler). Wirkt nach Neustart.");

            EventHandler dirty = delegate { Catalog.Invalidate(); };
            cfgStations.SettingChanged += dirty;
            cfgStationOverrides.SettingChanged += dirty;
            cfgMaterialOverrides.SettingChanged += dirty;

            var failed = new List<string>();
            Harmony h = new Harmony(PluginGuid);
            HarmonyInstance = h;
            ForgePatches.Apply(h, failed);
            string pov = PovBridge.Apply(h);
            try { ForgePiece.Patch(h, failed); }
            catch (Exception e) { failed.Add("Rueckgabe beim Abriss: " + e.Message); }

            PrefabManager.OnVanillaPrefabsAvailable += ForgePiece.Register;
            Logger.LogInfo(PluginName + " " + PluginVersion + " aktiv: " + IncludedStations.Count + " Stationen, " + pov +
                ", SeneaL API " + (Bridge.HasApi ? "da" : "nicht da") + (failed.Count > 0 ? "; FEHLT: " + string.Join(", ", failed.ToArray()) : ""));
        }

        float nextCatalogTry;
        bool reported;

        void Update()
        {
            // Einmal nach dem Laden der Welt den Katalog bauen und ins Log schreiben (auch auf dem Server).
            if (!reported && Time.time >= nextCatalogTry)
            {
                nextCatalogTry = Time.time + 5f;
                if (ZNet.instance != null && Catalog.EnsureReady()) reported = true;
            }
            if (ZNet.instance == null) reported = false;
            if (GUIManager.IsHeadless()) return;
            try { ForgeModel.Tick(); }
            catch (Exception e) { WarnOnce("tex", "Texturen der Great Forge nicht eingesetzt: " + e); }
            try { Forge.TickKnownStations(); }
            catch (Exception e) { WarnOnce("known", "Bekannte Stationen nicht eingetragen: " + e); }
            SeneaLCard.EnsurePatched();   // einmalig, faengt selbst ab
            try { ForgeBar.Tick(); }
            catch (Exception e)
            {
                WarnOnce("bar", "Fehler in der Filterleiste der Great Forge: " + e);
                ForgeBar.Close();
            }
        }

        // 1.0.3: Ausbau II..VII doppelt so teuer; alte Standardwerte in [Tiers] werden einmalig ersetzt (ConfigMigration.cs).
        void MigrateConfig()
        {
            List<string> changed = ConfigMigration.Run(Config, cfgTier);
            if (changed.Count > 0)
                Logger.LogInfo("Config migriert: Ausbau-Kosten der Stufen " + string.Join(", ", changed.ToArray()) + " auf den neuen Standard (x2, ab 1.0.3).");
        }

        static ConfigDescription Admin(string text)
        {
            return new ConfigDescription(text, null, new ConfigurationManagerAttributes { IsAdminOnly = true });
        }

        internal static void WarnOnce(string key, string text)
        {
            if (!warned.Add(key)) return;
            if (Log != null) Log.LogWarning(text);
        }
    }
}
