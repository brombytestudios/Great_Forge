// Weiche Verbindung zu Path of Valheiman (nur Reflection, keine Referenz). PoV zerlegt Ausruestung nur an der Station,
// die sie herstellt oder repariert (PassiveTree.CraftSalvage.AtStation(Player, Recipe), in 6.0.16 und 7.0.2 gleich).
// Der Postfix erlaubt das Zerlegen auch an einer Great Forge, die das Rezept abdeckt. Fehlt PoV, passiert nichts.
using System;
using HarmonyLib;

namespace Senfdeckel.GreatForge
{
    static class PovBridge
    {
        public const string PovGuid = "treextr.pathofvalheiman";

        public static string Apply(Harmony h)
        {
            Type t = AccessTools.TypeByName("PassiveTree.CraftSalvage");
            if (t == null) return "PoV-Zerlegen: nicht gefunden (ohne PoV oder andere Version), Zerlegen nur an den echten Stationen";
            var m = AccessTools.Method(t, "AtStation", new[] { typeof(Player), typeof(Recipe) });
            if (m == null || m.ReturnType != typeof(bool)) return "PoV-Zerlegen: CraftSalvage.AtStation(Player, Recipe) fehlt, Zerlegen nur an den echten Stationen";
            try
            {
                h.Patch(m, null, new HarmonyMethod(typeof(PovBridge), "AtStationPostfix"));
                return "PoV-Zerlegen an der Schmiede: aktiv";
            }
            catch (Exception e) { return "PoV-Zerlegen: Patch fehlgeschlagen (" + e.Message + ")"; }
        }

        static void AtStationPostfix(Player __0, Recipe __1, ref bool __result)
        {
            if (__result) return;
            try { if (ForgePatches.AllowsAtForge(__0, __1)) __result = true; }
            catch (Exception e) { GreatForgePlugin.WarnOnce("salvage", "PoV-Zerlegen an der Great Forge fehlgeschlagen: " + e.Message); }
        }
    }
}
