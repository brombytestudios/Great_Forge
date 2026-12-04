// Zustand rund um die Great Forge, an der der lokale Spieler gerade steht: Stufe (ZDO), Stationsfilter (je Spieler im
// Charakter gespeichert) und das Eintragen der abgedeckten Stationen als "bekannt", damit Rezepte entdeckt werden, auch
// wenn der Spieler die echte Station nie gebaut hat.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.GreatForge
{
    static class Forge
    {
        // Klartext statt Token: Jotunns Uebersetzungs-API nutzt "in"-Parameter, die C# 5 nicht aufrufen kann; alle Mod-Texte
        // sind ohnehin englisch.
        public const string StationName = "Great Forge";
        public const string TierKey = "senf_gf_tier";
        public const string PaidKey = "senf_gf_paid";
        const string FilterKey = "senf_gf_filter";

        static readonly System.Reflection.FieldInfo knownStationsField = AccessTools.Field(typeof(Player), "m_knownStations");
        static System.Reflection.MethodInfo updateKnownRecipes;
        public const string RequestKey = "senf_gf_req";   // Kennung der zuletzt angenommenen Ausbau-Anfrage (ZDO)
        static int lastKnownId, lastKnownTier = -1;
        static string filter;
        static Player filterOwner;

        public static bool IsForge(CraftingStation s) { return s != null && s.m_name == StationName; }

        // Station des lokalen Spielers, wenn es eine Great Forge ist, sonst null.
        public static CraftingStation Current()
        {
            Player p = Player.m_localPlayer;
            if (p == null) return null;
            CraftingStation s = p.GetCurrentCraftingStation();
            return IsForge(s) ? s : null;
        }

        public static int TierOf(CraftingStation s)
        {
            if (s == null) return 1;
            ZNetView nv = s.GetComponent<ZNetView>();
            ZDO zdo = nv != null && nv.IsValid() ? nv.GetZDO() : null;
            int t = zdo != null ? zdo.GetInt(TierKey, 1) : 1;
            return Mathf.Clamp(t, 1, Biomes.Max);
        }

        // "" = alle Stationen, sonst der Stationsname (m_name), z. B. "$piece_forge".
        public static string Filter
        {
            get
            {
                Player p = Player.m_localPlayer;
                if (p != filterOwner)
                {
                    filterOwner = p;
                    string v = null;
                    if (p != null && p.m_customData != null) p.m_customData.TryGetValue(FilterKey, out v);
                    filter = v ?? "";
                }
                return filter ?? "";
            }
            set
            {
                filter = value ?? "";
                Player p = Player.m_localPlayer;
                filterOwner = p;
                if (p != null && p.m_customData != null)
                {
                    if (filter.Length == 0) p.m_customData.Remove(FilterKey);
                    else p.m_customData[FilterKey] = filter;
                }
            }
        }

        // Aus Plugin.Update: einmal je Schmiede und Stufe die abgedeckten Stationen bis zur abgedeckten Stufe eintragen
        // (nur anheben, ohne Meldungen), danach Valheims Rezeptliste neu entdecken lassen.
        public static void TickKnownStations()
        {
            CraftingStation cur = Current();
            if (cur == null) { lastKnownTier = -1; return; }
            int tier = TierOf(cur), id = cur.GetInstanceID();
            if (id == lastKnownId && tier == lastKnownTier) return;
            if (!Catalog.EnsureReady()) return;
            lastKnownId = id;
            lastKnownTier = tier;
            Player p = Player.m_localPlayer;
            Dictionary<string, int> known = knownStationsField != null ? knownStationsField.GetValue(p) as Dictionary<string, int> : null;
            if (known == null) return;
            int raised = 0;
            foreach (KeyValuePair<string, int> kv in Catalog.KnownFor(tier))
            {
                int old;
                if (known.TryGetValue(kv.Key, out old) && old >= kv.Value) continue;
                known[kv.Key] = kv.Value;
                raised++;
            }
            if (raised == 0) return;
            if (updateKnownRecipes == null) updateKnownRecipes = AccessTools.Method(typeof(Player), "UpdateKnownRecipesList");
            if (updateKnownRecipes != null) updateKnownRecipes.Invoke(p, null);
            GreatForgePlugin.Log.LogInfo("Great Forge Stufe " + Biomes.Roman(tier) + ": " + raised + " Stationen als bekannt eingetragen.");
        }

        // Crafting-Fenster neu aufbauen (nach Filter- oder Stufenwechsel).
        static System.Reflection.MethodInfo updatePanel;

        public static void RefreshCraftingPanel()
        {
            InventoryGui gui = InventoryGui.instance;
            if (gui == null || !InventoryGui.IsVisible()) return;
            if (updatePanel == null) updatePanel = AccessTools.Method(typeof(InventoryGui), "UpdateCraftingPanel");
            if (updatePanel == null) return;
            try { updatePanel.Invoke(gui, new object[] { false }); }
            catch (Exception e) { GreatForgePlugin.WarnOnce("refresh", "Crafting-Fenster nicht neu aufgebaut: " + e.Message); }
        }
    }
}
