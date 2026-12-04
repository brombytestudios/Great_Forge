// Offline-Test fuer src\Tiers.cs (ohne Unity/Valheim). Bauen und starten: test\Run-Tests.ps1
// Quellen: src\Tiers.cs
// Prueft: Biom-Tabelle, Stufen je Stationsstufe mit Deckel, benoetigte Stufe eines Rezepts, unbekannte Materialien
// (Rekursion, Zyklus), bekannte Stationsstufen je Schmiedenstufe, Config-Overrides.
using System;
using System.Collections.Generic;
using Senfdeckel.GreatForge;

static class TierTest
{
    static int fails, checks;

    static void Check(bool ok, string what)
    {
        checks++;
        if (!ok) { fails++; Console.WriteLine("FEHLER: " + what); }
    }

    static StationInfo St(string prefab, string name, int baseTier, params int[] ext)
    {
        var s = new StationInfo(prefab, name, baseTier);
        foreach (int e in ext) s.AddExtension(e);
        return s;
    }

    static int Main()
    {
        // Biome
        Check(Biomes.OfMaterial("Bronze") == Biomes.BlackForest, "Bronze = Black Forest");
        Check(Biomes.OfMaterial("Iron") == Biomes.Swamp, "Iron = Swamp");
        Check(Biomes.OfMaterial("Silver") == Biomes.Mountains, "Silver = Mountains");
        Check(Biomes.OfMaterial("BlackMetal") == Biomes.Plains, "BlackMetal = Plains");
        Check(Biomes.OfMaterial("YggdrasilWood") == Biomes.Mistlands, "YggdrasilWood = Mistlands");
        Check(Biomes.OfMaterial("FlametalNew") == Biomes.Ashlands, "FlametalNew = Ashlands");
        Check(Biomes.OfMaterial("wood") == Biomes.Meadows, "Gross-/Kleinschreibung egal");
        Check(Biomes.OfMaterial("Unknown_X") == 0, "Unbekannt = 0");
        Check(Biomes.OfMaterial(null) == 0, "null = 0");
        Check(Biomes.Name(1) == "Meadows" && Biomes.Name(7) == "Ashlands", "Biom-Namen");
        Check(Biomes.Roman(3) == "III" && Biomes.Roman(7) == "VII", "Roemische Stufen");

        // Overrides fuer Materialien
        var probs = new List<string>();
        Biomes.SetOverrides("ModOre=4, Wood=2, Bad, X=9", probs);
        Check(Biomes.OfMaterial("ModOre") == 4, "Override ModOre=4");
        Check(Biomes.OfMaterial("Wood") == 2, "Override ueberschreibt Tabelle");
        Check(probs.Count == 2, "zwei kaputte Overrides gemeldet, statt " + probs.Count);
        Biomes.SetOverrides("", probs);
        Check(Biomes.OfMaterial("Wood") == 1 && Biomes.OfMaterial("ModOre") == 0, "leere Overrides setzen zurueck");

        // Stationsstufen mit Deckel (ClampAboveMax)
        StationInfo forge = St("forge", "$piece_forge", 2, 3, 2, 6, 3, 2, 2);
        Check(forge.MaxLevel == 7, "Forge MaxLevel 7");
        Check(forge.TierForLevel(1) == 2, "Forge L1 = 2");
        Check(forge.TierForLevel(3) == 2, "Forge L3 = 2");
        Check(forge.TierForLevel(4) == 2, "Forge L4 = 2 (drei Erweiterungen aus Biom 2)");
        Check(forge.TierForLevel(5) == 3, "Forge L5 = 3");
        Check(forge.TierForLevel(7) == 6, "Forge L7 = 6");
        Check(forge.TierForLevel(9) == 6, "Forge L9 gedeckelt auf L7 = 6");
        Check(forge.TierForLevel(0) == 2, "Forge L0 wie L1");
        StationInfo low = St("x", "$x", 1);
        Check(low.TierForLevel(3) == 1 && low.MaxLevel == 1, "Station ohne Erweiterungen");
        StationInfo unknownBase = St("y", "$y", 0, 0, 5);
        Check(unknownBase.BaseTier == 1 && unknownBase.TierForLevel(2) == 1 && unknownBase.TierForLevel(3) == 5,
            "unbekanntes Biom zaehlt als Meadows");

        // Benoetigte Stufe eines Rezepts
        Func<string, int> mt = Biomes.OfMaterial;
        Check(RecipeNeeds.Needed(forge, 2, new[] { "Iron", "Wood" }, mt) == 3, "Forge L2 + Iron = 3");
        Check(RecipeNeeds.Needed(forge, 2, new[] { "Bronze" }, mt) == 2, "Forge L2 + Bronze = 2");
        Check(RecipeNeeds.Needed(forge, 7, new[] { "Bronze" }, mt) == 6, "Forge L7 + Bronze = 6");
        Check(RecipeNeeds.Needed(forge, 1, new string[0], mt) == 2, "keine Zutaten = Stationsbiom");
        Check(RecipeNeeds.Needed(forge, 1, new[] { "FlametalNew" }, mt) == 7, "Flammetall = 7");
        Check(RecipeNeeds.Needed(forge, 1, new[] { "Nope" }, mt) == 2, "unbekannte Zutat zaehlt nicht");

        // Unbekannte Materialien (UnknownMaterial)
        var recipes = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        recipes["ModBar"] = new[] { "Iron", "Coal" };
        recipes["ModPlate"] = new[] { "ModBar", "Silver" };
        recipes["Loop"] = new[] { "Loop" };
        recipes["A"] = new[] { "B" };
        recipes["B"] = new[] { "A" };
        var res = new MaterialResolver(p => { string[] r; return recipes.TryGetValue(p, out r) ? r : null; });
        Check(res.TierOf("ModBar") == 3, "ModBar ueber Rezept = 3");
        Check(res.TierOf("ModPlate") == 4, "ModPlate rekursiv = 4");
        Check(res.TierOf("Loop") == 0, "Selbstbezug = 0");
        Check(res.TierOf("A") == 0 && res.TierOf("B") == 0, "Zyklus A/B = 0");
        Check(res.TierOf("Loop") == 0, "zweite Abfrage gleich");
        Check(res.TierOf("Wood") == 1, "Tabelle vor Rezept");
        int loops = 0;
        foreach (string u in res.Unknown) if (u == "Loop") loops++;
        Check(loops == 1, "Loop genau einmal in Unknown, statt " + loops);
        Check(!res.Unknown.Contains("ModBar"), "ModBar nicht unbekannt");
        var deep = new Dictionary<string, string[]>();
        for (int i = 0; i < 20; i++) deep["D" + i] = new[] { "D" + (i + 1) };
        deep["D20"] = new[] { "Silver" };
        var res2 = new MaterialResolver(p => { string[] r; return deep.TryGetValue(p, out r) ? r : null; });
        Check(res2.TierOf("D0") == 0, "Tiefe ueber dem Limit = 0");
        Check(res2.TierOf("D17") == 4, "Tiefe im Limit = 4");

        // Bekannte Stationsstufen (KnownLevels)
        StationInfo wb = St("piece_workbench", "$piece_workbench", 1, 1, 1, 2, 3);
        var list = new List<StationInfo> { wb, forge };
        Dictionary<string, int> k1 = KnownLevels.For(list, 1);
        Check(k1.ContainsKey("$piece_workbench") && k1["$piece_workbench"] == 3, "Stufe I: Werkbank bis L3");
        Check(!k1.ContainsKey("$piece_forge"), "Stufe I: keine Schmiede");
        Dictionary<string, int> k3 = KnownLevels.For(list, 3);
        Check(k3["$piece_workbench"] == 5, "Stufe III: Werkbank L5");
        Check(k3["$piece_forge"] == 6, "Stufe III: Schmiede L6");
        Dictionary<string, int> k7 = KnownLevels.For(list, 7);
        Check(k7["$piece_forge"] == 7, "Stufe VII: Schmiede L7");

        // Overrides fuer Stationen
        Dictionary<string, int[]> map;
        Check(StationOverrides.Parse("HunterTable_DO=4;4,5,5", out map, probs), "Override lesbar");
        Check(map.ContainsKey("HunterTable_DO") && map["HunterTable_DO"].Length == 4 && map["HunterTable_DO"][0] == 4 &&
              map["HunterTable_DO"][3] == 5, "Override HunterTable_DO = 4,4,5,5");
        probs.Clear();
        bool ok = StationOverrides.Parse("A=2;3 | B=x | C=3", out map, probs);
        Check(!ok && map.ContainsKey("A") && map.ContainsKey("C") && !map.ContainsKey("B") && probs.Count == 1,
            "kaputter Eintrag B gemeldet, A und C bleiben");
        StationInfo hunter = St("HunterTable_DO", "$x", 2, 2, 2, 2);
        hunter.Apply(new[] { 4, 4, 5, 5 });
        Check(hunter.BaseTier == 4 && hunter.TierForLevel(2) == 4 && hunter.TierForLevel(4) == 5 && hunter.MaxLevel == 4,
            "Override angewendet");
        Check(StationOverrides.Parse("", out map, probs) && map.Count == 0, "leerer Override");

        Console.WriteLine("TierTest: " + checks + " Pruefungen, " + fails + " Fehler");
        return fails == 0 ? 0 : 1;
    }
}
