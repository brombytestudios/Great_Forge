// Kosten der Stufen, Ausbau-Buch (was am Gebaeude bezahlt wurde, faellt beim Abriss wieder heraus) und Upgrade-Regel.
// Ohne Unity; getestet offline mit test\CostTest.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Senfdeckel.GreatForge
{
    public struct Cost
    {
        public readonly string Prefab;
        public readonly int Amount;

        public Cost(string prefab, int amount)
        {
            Prefab = prefab;
            Amount = amount;
        }
    }

    public static class Costs
    {
        // Stufe I = Baukosten (Entwurf vom 04.12.2026, Docs\GrosseSchmiede.md). Ausbau II..VII ab 1.0.3 doppelt so teuer
        // (Wunsch des Nutzers 04.12.2026: "Mach die upgrades der Great forge teurer, x2"). "A|B" = erste vorhandene Alternative.
        static readonly string[] defaults =
        {
            "",
            "Stone:30,Wood:20,Flint:10,LeatherScraps:10,DeerHide:4",
            "Bronze:40,Copper:20,FineWood:40,SurtlingCore:8,TrollHide:8",
            "Iron:60,ElderBark:40,Chain:8",
            "Silver:40,Obsidian:40,WolfPelt:12,Crystal:12,DragonTear:4",
            "BlackMetal:60,LinenThread:40,LoxPelt:8,Tar:20",
            "YggdrasilWood:40,BlackMarble:40,Eitr:20,BlackCore:6",
            "FlametalNew|Flametal:40,Blackwood:40,Grausten:40,MoltenCore:4",
        };

        // Standard von 1.0.0 bis 1.0.2; nur fuer die Config-Migration (ConfigVersion 1).
        static readonly string[] defaultsV1 =
        {
            "",
            "Stone:30,Wood:20,Flint:10,LeatherScraps:10,DeerHide:4",
            "Bronze:20,Copper:10,FineWood:20,SurtlingCore:4,TrollHide:4",
            "Iron:30,ElderBark:20,Chain:4",
            "Silver:20,Obsidian:20,WolfPelt:6,Crystal:6,DragonTear:2",
            "BlackMetal:30,LinenThread:20,LoxPelt:4,Tar:10",
            "YggdrasilWood:20,BlackMarble:20,Eitr:10,BlackCore:3",
            "FlametalNew|Flametal:20,Blackwood:20,Grausten:20,MoltenCore:2",
        };

        public static string Defaults(int tier) { return tier >= 1 && tier < defaults.Length ? defaults[tier] : ""; }

        public static string OldDefaults(int tier) { return tier >= 1 && tier < defaultsV1.Length ? defaultsV1[tier] : ""; }

        // Config-Migration auf 1.0.3: Steht fuer eine Ausbau-Stufe (II..VII) noch genau der alte Standard in der Config,
        // liefert das den neuen; sonst null (selbst geaenderte Werte bleiben). Leerzeichen und Gross/Klein zaehlen nicht.
        public static string Migrated(int tier, string current)
        {
            if (tier < 2 || tier >= defaults.Length || current == null) return null;
            return Same(current, defaultsV1[tier]) && !Same(current, defaults[tier]) ? defaults[tier] : null;
        }

        static bool Same(string a, string b)
        {
            return string.Equals(a.Replace(" ", "").Trim(), b.Replace(" ", "").Trim(), StringComparison.OrdinalIgnoreCase);
        }

        // "Stone:30, FlametalNew|Flametal:20". exists = null prueft nichts. Doppelte Prefabs werden zusammengezaehlt.
        public static List<Cost> Parse(string text, Func<string, bool> exists, List<string> problems)
        {
            var list = new List<Cost>();
            foreach (string part in (text ?? "").Split(','))
            {
                string s = part.Trim();
                if (s.Length == 0) continue;
                int colon = s.LastIndexOf(':');
                int n;
                if (colon <= 0 || !int.TryParse(s.Substring(colon + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1)
                {
                    if (problems != null) problems.Add("Kosten-Eintrag nicht lesbar: \"" + s + "\" (Prefab:Menge)");
                    continue;
                }
                string chosen = null;
                foreach (string alt in s.Substring(0, colon).Split('|'))
                {
                    string p = alt.Trim();
                    if (p.Length == 0) continue;
                    if (exists == null || exists(p)) { chosen = p; break; }
                }
                if (chosen == null)
                {
                    if (problems != null) problems.Add("Kosten: \"" + s.Substring(0, colon).Trim() + "\" gibt es nicht, ausgelassen.");
                    continue;
                }
                AddTo(list, chosen, n);
            }
            return list;
        }

        static void AddTo(List<Cost> list, string prefab, int n)
        {
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i].Prefab, prefab, StringComparison.OrdinalIgnoreCase))
                {
                    list[i] = new Cost(list[i].Prefab, list[i].Amount + n);
                    return;
                }
            list.Add(new Cost(prefab, n));
        }

        internal static void Merge(List<Cost> list, string prefab, int n) { AddTo(list, prefab, n); }
    }

    // Im ZDO als "Prefab:n;Prefab:n".
    public static class Ledger
    {
        public static string Add(string ledger, IEnumerable<Cost> paid)
        {
            List<Cost> all = Read(ledger);
            if (paid != null) foreach (Cost c in paid) if (!string.IsNullOrEmpty(c.Prefab) && c.Amount > 0) Costs.Merge(all, c.Prefab, c.Amount);
            var sb = new StringBuilder();
            foreach (Cost c in all)
            {
                if (sb.Length > 0) sb.Append(';');
                sb.Append(c.Prefab).Append(':').Append(c.Amount.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static List<Cost> Read(string ledger)
        {
            var list = new List<Cost>();
            foreach (string part in (ledger ?? "").Split(';'))
            {
                int colon = part.LastIndexOf(':');
                int n;
                if (colon <= 0 || !int.TryParse(part.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1) continue;
                Costs.Merge(list, part.Substring(0, colon).Trim(), n);
            }
            return list;
        }
    }

    public static class UpgradeRule
    {
        // Nur der Besitzer des Gebaeudes entscheidet. Eine Anfrage gilt nur fuer die Stufe, die der Spieler gesehen hat;
        // die zweite von zwei gleichzeitigen Anfragen verliert und bekommt ihr Material zurueck.
        public static bool Accept(int currentTier, int requestedFrom, int maxTier)
        {
            return requestedFrom >= 1 && requestedFrom == currentTier && currentTier < maxTier;
        }
    }
}
