// Offline-Test fuer src\ConfigMigration.cs gegen eine echte BepInEx-Config (BepInEx.dll wie beim Bau). Bauen und starten:
// test\Run-Tests.ps1
// Quellen: src\ConfigMigration.cs, src\Costs.cs, src\Tiers.cs
// Referenzen: BepInEx
// Prueft: vorhandene Config von 1.0.0-1.0.2 (alte Standardwerte, eine Stufe selbst geaendert, eine mit anderen
// Leerzeichen) -> alte Standards werden x2, selbst geaenderte und Stufe I bleiben, Version 1 steht in der Datei; zweiter
// Start aendert nichts; ein Admin kann danach alte Preise wieder eintragen; neue Config bekommt gleich die neuen Werte.
using System;
using System.IO;
using BepInEx.Configuration;
using Senfdeckel.GreatForge;

static class ConfigMigrationTest
{
    static int fails, checks;

    static void Check(bool ok, string what)
    {
        checks++;
        if (!ok) { fails++; Console.WriteLine("FEHLER: " + what); }
    }

    // Bindet wie Plugin.Awake (gleiche Abschnitte, Schluessel, Standardwerte) und migriert.
    static ConfigEntry<string>[] Start(string path, out System.Collections.Generic.List<string> changed)
    {
        var cfg = new ConfigFile(path, true);
        var tiers = new ConfigEntry<string>[Biomes.Max + 1];
        for (int t = 1; t <= Biomes.Max; t++)
            tiers[t] = cfg.Bind("Tiers", "Tier " + t + " (" + Biomes.Name(t) + ")", Costs.Defaults(t), "Kosten");
        changed = ConfigMigration.Run(cfg, tiers);
        return tiers;
    }

    static int VersionIn(string path)
    {
        foreach (string line in File.ReadAllLines(path))
            if (line.StartsWith("Config version = ")) return int.Parse(line.Substring("Config version = ".Length).Trim());
        return -1;
    }

    static int Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), "greatforge-tests");
        Directory.CreateDirectory(dir);

        // 1) Config, wie 1.0.2 sie hinterlaesst: alte Standards; Stufe IV selbst geaendert; Stufe V mit Leerzeichen.
        string path = Path.Combine(dir, "migration-alt.cfg");
        using (var w = new StreamWriter(path, false))
        {
            w.WriteLine("[Tiers]");
            for (int t = 1; t <= Biomes.Max; t++)
            {
                string v = Costs.OldDefaults(t);
                if (t == 4) v = "Silver:25,Obsidian:20,WolfPelt:6,Crystal:6,DragonTear:2";
                if (t == 5) v = Costs.OldDefaults(5).Replace(",", ", ");
                w.WriteLine("Tier " + t + " (" + Biomes.Name(t) + ") = " + v);
            }
        }
        System.Collections.Generic.List<string> changed;
        ConfigEntry<string>[] tiers = Start(path, out changed);
        Check(tiers[1].Value == Costs.Defaults(1), "Stufe I (Bau) unveraendert: " + tiers[1].Value);
        foreach (int t in new[] { 2, 3, 5, 6, 7 })
            Check(tiers[t].Value == Costs.Defaults(t), "Stufe " + t + " auf x2: " + tiers[t].Value);
        Check(tiers[4].Value == "Silver:25,Obsidian:20,WolfPelt:6,Crystal:6,DragonTear:2", "selbst geaendert bleibt: " + tiers[4].Value);
        Check(string.Join(",", changed.ToArray()) == "II,III,V,VI,VII", "gemeldet: " + string.Join(",", changed.ToArray()));
        Check(VersionIn(path) == ConfigMigration.Version, "Version in der Datei: " + VersionIn(path));
        string text = File.ReadAllText(path);
        Check(text.Contains("Iron:60,ElderBark:40,Chain:8") && !text.Contains("Iron:30,ElderBark:20,Chain:4"), "Datei enthaelt die neuen Werte");

        // 2) Zweiter Start: nichts mehr zu tun.
        tiers = Start(path, out changed);
        Check(changed.Count == 0 && tiers[3].Value == Costs.Defaults(3), "zweiter Start aendert nichts");

        // 3) Admin traegt danach bewusst den alten Preis ein: bleibt beim naechsten Start.
        tiers[3].Value = Costs.OldDefaults(3);
        tiers[3].ConfigFile.Save();
        tiers = Start(path, out changed);
        Check(tiers[3].Value == Costs.OldDefaults(3) && changed.Count == 0, "alter Preis bewusst wieder eingetragen bleibt");

        // 4) Neue Config (erster Start mit 1.0.3): gleich die neuen Werte, Version 1.
        string fresh = Path.Combine(dir, "migration-neu.cfg");
        if (File.Exists(fresh)) File.Delete(fresh);
        tiers = Start(fresh, out changed);
        Check(changed.Count == 0 && tiers[2].Value == Costs.Defaults(2) && VersionIn(fresh) == ConfigMigration.Version, "neue Config");

        Console.WriteLine(string.Format("ConfigMigrationTest: {0} Pruefungen, {1} Fehler", checks, fails));
        return fails == 0 ? 0 : 1;
    }
}
