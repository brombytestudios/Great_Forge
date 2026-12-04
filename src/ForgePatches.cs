// Harmony-Patches der Great Forge. Alle greifen nur, wenn die aktuelle Station des Spielers eine Great Forge ist.
// - Spielregel: Prefix auf Player.RequiredCraftingStation (Liste, Herstellen, Aufwerten). Vanilla und SeneaL UI fragen
//   beide dort; die Stufe eines Rezepts kommt aus Catalog.Needed.
// - Filter: Postfix auf Player.GetAvailableRecipes (gilt auch fuer den Upgrade-Reiter).
// - Anzeige: Postfixe auf Recipe.GetRequiredStation/GetRequiredStationLevel (zuletzt, nach ItemManager/PoV) und
//   CraftingStation.GetLevel, damit Vanilla und SeneaL "Great Forge, Stufe N" zeigen. Diese Methoden sind sehr klein und
//   koennen vom JIT eingebettet werden; die Spielregel haengt deshalb nicht an ihnen.
// - Reparieren: Postfix auf InventoryGui.CanRepair zuerst, damit PoVs Regeln (Unikate nur am Amboss, Auferstehungsrune)
//   danach weiter gelten. PoV-Zerlegen: PovBridge.
using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Senfdeckel.GreatForge
{
    static class ForgePatches
    {
        public static void Apply(Harmony h, List<string> failed)
        {
            Patch(h, typeof(Player), "RequiredCraftingStation", new[] { typeof(Recipe), typeof(int), typeof(bool) }, "RequiredPrefix", null, Priority.Normal, failed);
            Patch(h, typeof(Player), "GetAvailableRecipes", null, null, "AvailablePostfix", Priority.Normal, failed);
            Patch(h, typeof(Recipe), "GetRequiredStation", new[] { typeof(int) }, null, "StationPostfix", Priority.Last, failed);
            Patch(h, typeof(Recipe), "GetRequiredStationLevel", new[] { typeof(int) }, null, "LevelPostfix", Priority.Last, failed);
            Patch(h, typeof(CraftingStation), "GetLevel", new[] { typeof(bool) }, null, "GetLevelPostfix", Priority.Normal, failed);
            Patch(h, typeof(InventoryGui), "CanRepair", new[] { typeof(ItemDrop.ItemData) }, null, "CanRepairPostfix", Priority.First, failed);
        }

        static void Patch(Harmony h, Type t, string name, Type[] args, string prefix, string postfix, int priority, List<string> failed)
        {
            var m = args != null ? AccessTools.Method(t, name, args) : AccessTools.Method(t, name);
            if (m == null) { failed.Add(t.Name + "." + name); return; }
            try
            {
                HarmonyMethod pre = prefix != null ? new HarmonyMethod(typeof(ForgePatches), prefix) { priority = priority } : null;
                HarmonyMethod post = postfix != null ? new HarmonyMethod(typeof(ForgePatches), postfix) { priority = priority } : null;
                h.Patch(m, pre, post);
            }
            catch (Exception e) { failed.Add(t.Name + "." + name + " (" + e.Message + ")"); }
        }

        static bool RequiredPrefix(Player __instance, Recipe recipe, int qualityLevel, bool checkLevel, ref bool __result)
        {
            try
            {
                CraftingStation cur = __instance != null ? __instance.GetCurrentCraftingStation() : null;
                if (!Forge.IsForge(cur) || recipe == null) return true;
                if (!Catalog.EnsureReady()) return true;
                // Wie Recipe.GetRequiredStation: Reparatur-Station nur fuer Aufwerten (Qualitaet > 1).
                CraftingStation req = recipe.m_craftingStation != null ? recipe.m_craftingStation : (qualityLevel > 1 ? recipe.m_repairStation : null);
                if (req == null)
                {
                    __result = cur.m_showBasicRecipies;
                    return false;
                }
                StationInfo st = Catalog.Station(req.m_name);
                if (st == null) { __result = false; return false; }
                int tier = Forge.TierOf(cur);
                __result = checkLevel ? Catalog.Needed(recipe, qualityLevel) <= tier : st.BaseTier <= tier;
                return false;
            }
            catch (Exception e)
            {
                GreatForgePlugin.WarnOnce("required", "Stationspruefung der Great Forge fehlgeschlagen, Valheim entscheidet: " + e);
                return true;
            }
        }

        static void AvailablePostfix(Player __instance, ref List<Recipe> available)
        {
            if (available == null || __instance != Player.m_localPlayer) return;
            CraftingStation cur = __instance.GetCurrentCraftingStation();
            if (!Forge.IsForge(cur)) return;
            string f = Forge.Filter;
            if (f.Length == 0) return;
            available.RemoveAll(r => { CraftingStation s = Catalog.StationOf(r); return s == null || s.m_name != f; });
        }

        // Nur fuer die Anzeige im offenen Fenster: abgedeckte Rezepte "brauchen" die Great Forge.
        static CraftingStation DisplayForge()
        {
            if (Catalog.InRaw || !InventoryGui.IsVisible()) return null;
            CraftingStation cur = Forge.Current();
            return cur != null && Catalog.Ready ? cur : null;
        }

        static void StationPostfix(Recipe __instance, ref CraftingStation __result)
        {
            if (__result == null) return;
            CraftingStation cur = DisplayForge();
            if (cur != null && Catalog.IsCovered(__result.m_name)) __result = cur;
        }

        static void LevelPostfix(Recipe __instance, int quality, ref int __result)
        {
            CraftingStation cur = DisplayForge();
            if (cur == null) return;
            try
            {
                int need = Catalog.Needed(__instance, quality);
                if (need > 0) __result = need;
            }
            catch (Exception e) { GreatForgePlugin.WarnOnce("levelpost", "Anzeige der Stufe fehlgeschlagen: " + e.Message); }
        }

        static void GetLevelPostfix(CraftingStation __instance, ref int __result)
        {
            if (Forge.IsForge(__instance)) __result = Forge.TierOf(__instance);
        }

        static void CanRepairPostfix(ItemDrop.ItemData item, ref bool __result)
        {
            if (__result || item == null || item.m_shared == null || !item.m_shared.m_canBeReparied) return;
            try
            {
                CraftingStation cur = Forge.Current();
                if (cur == null || ObjectDB.instance == null || !Catalog.EnsureReady()) return;
                Recipe r = ObjectDB.instance.GetRecipe(item);
                int need = Catalog.RepairTier(r);
                if (need > 0 && need <= Forge.TierOf(cur)) __result = true;
            }
            catch (Exception e) { GreatForgePlugin.WarnOnce("repair", "Reparatur-Pruefung der Great Forge fehlgeschlagen: " + e.Message); }
        }

        // Fuer PovBridge: darf an dieser Station ein Gegenstand mit diesem Rezept zerlegt werden?
        public static bool AllowsAtForge(Player p, Recipe r)
        {
            CraftingStation cur = p != null ? p.GetCurrentCraftingStation() : null;
            if (!Forge.IsForge(cur) || r == null || !Catalog.EnsureReady()) return false;
            int need = Catalog.RepairTier(r);
            return need > 0 && need <= Forge.TierOf(cur);
        }
    }
}
