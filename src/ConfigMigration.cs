// Config-Migration der Great Forge (nur BepInEx, ohne Unity; offline getestet mit test\ConfigMigrationTest.cs gegen eine
// echte BepInEx-Config). Vorbild: Mirror Well 1.1.0.
// Version 1 (ab 1.0.3): Ausbau II..VII doppelt so teuer (Wunsch des Nutzers 04.12.2026: "Mach die upgrades der Great forge
// teurer, x2"). BepInEx behaelt die alten Werte in [Tiers]; darum einmalig: steht fuer eine Stufe noch genau der alte
// Standard dort, kommt der neue hinein (Costs.Migrated), selbst geaenderte Werte und die Baukosten (Stufe I) bleiben.
// "[Internal] Config version" merkt sich das, damit ein Admin die alten Preise spaeter bewusst wieder eintragen kann.
// Die Stufen-Werte sind IsAdminOnly: Jotunn schickt die des Servers an die Spieler, es zaehlt also die Migration auf dem Server.
using System.Collections.Generic;
using BepInEx.Configuration;

namespace Senfdeckel.GreatForge
{
    static class ConfigMigration
    {
        public const int Version = 1;

        // tiers[t] = Eintrag der Stufe t (1..7, Index 0 ungenutzt). Rueckgabe: migrierte Stufen (roemisch), leer = nichts.
        public static List<string> Run(ConfigFile config, ConfigEntry<string>[] tiers)
        {
            var changed = new List<string>();
            ConfigEntry<int> version = config.Bind("Internal", "Config version", 0,
                "Nicht aendern: Stand der Config-Migration (1 = Ausbau-Kosten verdoppelt, ab 1.0.3).");
            if (version.Value >= Version) return changed;
            for (int t = 2; t < tiers.Length; t++)
            {
                if (tiers[t] == null) continue;
                string now = Costs.Migrated(t, tiers[t].Value);
                if (now == null) continue;
                tiers[t].Value = now;
                changed.Add(Biomes.Roman(t));
            }
            version.Value = Version;
            config.Save();
            return changed;
        }
    }
}
