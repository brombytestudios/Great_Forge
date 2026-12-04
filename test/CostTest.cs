// Offline-Test fuer src\Costs.cs (ohne Unity/Valheim). Bauen und starten: test\Run-Tests.ps1
// Quellen: src\Costs.cs, src\Tiers.cs
// Prueft: Kosten lesen (Alternativen, Fehler), Standardkosten laut Entwurf, Ausbau-Buch (Rueckgabe beim Abriss),
// Upgrade-Regel bei gleichzeitigen Anfragen.
using System;
using System.Collections.Generic;
using Senfdeckel.GreatForge;

static class CostTest
{
    static int fails, checks;

    static void Check(bool ok, string what)
    {
        checks++;
        if (!ok) { fails++; Console.WriteLine("FEHLER: " + what); }
    }

    static string Show(List<Cost> l)
    {
        var p = new List<string>();
        foreach (Cost c in l) p.Add(c.Prefab + " " + c.Amount);
        return string.Join(", ", p.ToArray());
    }

    static int Main()
    {
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Stone", "Wood", "Flametal", "Iron", "Chain" };
        Func<string, bool> exists = known.Contains;
        var probs = new List<string>();

        List<Cost> a = Costs.Parse("Stone:30, Wood:20", exists, probs);
        Check(Show(a) == "Stone 30, Wood 20" && probs.Count == 0, "einfach: " + Show(a));
        a = Costs.Parse("FlametalNew|Flametal:20", exists, probs);
        Check(Show(a) == "Flametal 20", "Alternative: " + Show(a));
        a = Costs.Parse("Flametal|FlametalNew:20", exists, probs);
        Check(Show(a) == "Flametal 20", "erste vorhandene Alternative: " + Show(a));
        probs.Clear();
        a = Costs.Parse("Bad, X:0, Nope:5, Stone:2, Stone:3, :4", exists, probs);
        Check(Show(a) == "Stone 5", "Fehler uebersprungen, doppelte zusammengezaehlt: " + Show(a));
        Check(probs.Count == 4, "vier Probleme gemeldet, statt " + probs.Count + ": " + string.Join(" / ", probs.ToArray()));
        a = Costs.Parse(null, exists, probs);
        Check(a.Count == 0, "null = leer");
        a = Costs.Parse("Stone:30", null, probs);
        Check(Show(a) == "Stone 30", "ohne Pruefung");

        // Standardkosten: Stufe I (Bau) wie im Entwurf, Ausbau II..VII ab 1.0.3 doppelt so viel wie in 1.0.0-1.0.2.
        Check(Costs.Defaults(1) == "Stone:30,Wood:20,Flint:10,LeatherScraps:10,DeerHide:4", "Stufe I");
        Check(Costs.Defaults(1) == Costs.OldDefaults(1), "Baukosten unveraendert");
        Check(Costs.Defaults(2) == "Bronze:40,Copper:20,FineWood:40,SurtlingCore:8,TrollHide:8", "Stufe II");
        Check(Costs.Defaults(3) == "Iron:60,ElderBark:40,Chain:8", "Stufe III");
        Check(Costs.Defaults(4) == "Silver:40,Obsidian:40,WolfPelt:12,Crystal:12,DragonTear:4", "Stufe IV");
        Check(Costs.Defaults(5) == "BlackMetal:60,LinenThread:40,LoxPelt:8,Tar:20", "Stufe V");
        Check(Costs.Defaults(6) == "YggdrasilWood:40,BlackMarble:40,Eitr:20,BlackCore:6", "Stufe VI");
        Check(Costs.Defaults(7) == "FlametalNew|Flametal:40,Blackwood:40,Grausten:40,MoltenCore:4", "Stufe VII");
        Check(Costs.Defaults(0) == "" && Costs.Defaults(8) == "", "ausserhalb = leer");
        Check(Costs.OldDefaults(2) == "Bronze:20,Copper:10,FineWood:20,SurtlingCore:4,TrollHide:4", "alter Standard Stufe II");
        Check(Costs.OldDefaults(7) == "FlametalNew|Flametal:20,Blackwood:20,Grausten:20,MoltenCore:2", "alter Standard Stufe VII");
        for (int t = 2; t <= 7; t++)
        {
            // Jede Zutat genau doppelt, gleiche Zutaten und Reihenfolge, Alternativen gleich.
            string[] o = Costs.OldDefaults(t).Split(','), n = Costs.Defaults(t).Split(',');
            bool same = o.Length == n.Length;
            for (int i = 0; same && i < o.Length; i++)
            {
                string[] po = o[i].Split(':'), pn = n[i].Split(':');
                same = po[0] == pn[0] && int.Parse(pn[1]) == 2 * int.Parse(po[1]);
            }
            Check(same, "Stufe " + t + " genau x2: " + Costs.OldDefaults(t) + " -> " + Costs.Defaults(t));
        }

        // Config-Migration: alter Standard -> neuer, sonst nichts (selbst geaenderte Werte bleiben).
        for (int t = 2; t <= 7; t++)
        {
            Check(Costs.Migrated(t, Costs.OldDefaults(t)) == Costs.Defaults(t), "Migration Stufe " + t);
            Check(Costs.Migrated(t, " " + Costs.OldDefaults(t).Replace(",", ", ").ToLowerInvariant() + " ") == Costs.Defaults(t),
                "Migration Stufe " + t + " trotz Leerzeichen/Gross-Klein");
            Check(Costs.Migrated(t, Costs.Defaults(t)) == null, "neuer Standard bleibt Stufe " + t);
        }
        Check(Costs.Migrated(1, Costs.OldDefaults(1)) == null, "Baukosten werden nie migriert");
        Check(Costs.Migrated(3, "Iron:30,ElderBark:20") == null, "selbst geaendert bleibt");
        Check(Costs.Migrated(3, "Iron:31,ElderBark:20,Chain:4") == null, "selbst geaenderte Menge bleibt");
        Check(Costs.Migrated(3, "") == null && Costs.Migrated(3, null) == null, "leer bleibt");
        Check(Costs.Migrated(0, "x") == null && Costs.Migrated(8, Costs.OldDefaults(7)) == null, "ausserhalb");
        for (int t = 1; t <= 7; t++)
        {
            List<Cost> d = Costs.Parse(Costs.Defaults(t), null, null);
            bool biomeOk = true;
            foreach (Cost c in d) if (Biomes.OfMaterial(c.Prefab) > t) biomeOk = false;
            Check(biomeOk, "Stufe " + t + " nutzt kein spaeteres Biom");
            bool hasOwn = false;
            foreach (string alt in Costs.Defaults(t).Split(',')) foreach (string p in alt.Split(':')[0].Split('|')) if (Biomes.OfMaterial(p) == t) hasOwn = true;
            Check(hasOwn, "Stufe " + t + " braucht Material ihres Bioms");
        }

        // Ausbau-Buch (PaidLedger)
        string led = Ledger.Add("", new[] { new Cost("Iron", 30) });
        led = Ledger.Add(led, new[] { new Cost("Iron", 4), new Cost("Chain", 4) });
        List<Cost> r = Ledger.Read(led);
        Check(Show(r) == "Iron 34, Chain 4", "Buch zusammengezaehlt: " + Show(r) + " aus \"" + led + "\"");
        Check(Ledger.Read("").Count == 0 && Ledger.Read(null).Count == 0, "leeres Buch");
        Check(Show(Ledger.Read("Iron:3;kaputt;Chain:x;Wood:2")) == "Iron 3, Wood 2", "kaputte Eintraege ignoriert");
        Check(Ledger.Add(null, null) == "", "nichts hinzufuegen");

        // Upgrade-Regel (UpgradeRace)
        Check(UpgradeRule.Accept(3, 3, 7), "3 -> 4 angenommen");
        Check(!UpgradeRule.Accept(4, 3, 7), "zweite Anfrage von 3 verliert");
        Check(!UpgradeRule.Accept(7, 7, 7), "Stufe VII ist voll");
        Check(!UpgradeRule.Accept(1, 0, 7), "Stufe 0 gibt es nicht");

        Console.WriteLine("CostTest: " + checks + " Pruefungen, " + fails + " Fehler");
        return fails == 0 ? 0 : 1;
    }
}
