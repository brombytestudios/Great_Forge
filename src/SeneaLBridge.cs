// SeneaL API (weiche Abhaengigkeit "seneaL.valheim.api"), wie beim Spiegelbrunnen: alles, was SeneaL-Typen beruehrt, steht
// in SeneaLApi und wird nur aufgerufen, wenn das Plugin geladen ist; so laedt die Great Forge auch ohne SeneaL.
// Theme: Themes.Sprite(ThemePart), Themes.Font(ThemeFont), Themes.TryColor(ThemeColor), Themes.PixelsPerUnit, Themes.Changed.
// Dazu (nur Reflection, SeneaL UI 1.2.10): das Crafting-Fenster SeneaLUI.Inv.CraftView (Panel, Shown), damit die
// Filterleiste darueber sitzt.
using System;
using System.Reflection;
using BepInEx.Bootstrap;
using SeneaL.API;
using TMPro;
using UnityEngine;

namespace Senfdeckel.GreatForge
{
    static class Bridge
    {
        public const string ApiGuid = "seneaL.valheim.api";
        public const string UiGuid = "seneaL.valheim.ui";
        static int has = -1;

        public static bool HasApi
        {
            get
            {
                if (has < 0) has = Chainloader.PluginInfos.ContainsKey(ApiGuid) ? 1 : 0;
                return has == 1;
            }
        }

        public static bool HasTheme
        {
            get
            {
                if (!HasApi) return false;
                try { return SeneaLApi.HasTheme(); }
                catch (Exception e) { GreatForgePlugin.WarnOnce("theme", "SeneaL-Theme nicht lesbar: " + e.Message); return false; }
            }
        }

        public static Sprite Part(string name)
        {
            if (!HasApi) return null;
            try { return SeneaLApi.Part(name); } catch { return null; }
        }

        public static TMP_FontAsset Font(string name)
        {
            if (!HasApi) return null;
            try { return SeneaLApi.Font(name); } catch { return null; }
        }

        public static Sprite Icon(string name)
        {
            if (!HasApi) return null;
            try { return SeneaLApi.Icon(name); } catch { return null; }
        }

        public static bool Color(string name, out Color c)
        {
            c = UnityEngine.Color.white;
            if (!HasApi) return false;
            try { return SeneaLApi.TryColor(name, out c); } catch { return false; }
        }

        public static float PixelsPerUnit
        {
            get
            {
                if (!HasApi) return 100f;
                try { return SeneaLApi.Ppu(); } catch { return 100f; }
            }
        }

        public static void OnThemeChanged(Action a)
        {
            if (!HasApi) return;
            try { SeneaLApi.OnChanged(a); } catch { }
        }

        // --- SeneaL UI: Crafting-Fenster (Reflection, 1.2.10: statisches Feld InventoryGuiPatches.Craft vom Typ CraftView) ---
        static bool craftLooked;
        static FieldInfo craftField;
        static PropertyInfo panelProp, shownProp;

        // Rahmen von SeneaLs Crafting-Fenster, wenn es gerade gezeigt wird, sonst null.
        public static RectTransform CraftPanel()
        {
            if (!craftLooked)
            {
                craftLooked = true;
                if (Chainloader.PluginInfos.ContainsKey(UiGuid))
                {
                    Type patches = HarmonyLib.AccessTools.TypeByName("SeneaLUI.Patches.InventoryGuiPatches");
                    Type view = HarmonyLib.AccessTools.TypeByName("SeneaLUI.Inv.CraftView");
                    craftField = patches != null ? patches.GetField("Craft", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                    if (view != null)
                    {
                        panelProp = view.GetProperty("Panel", BindingFlags.Public | BindingFlags.Instance);
                        shownProp = view.GetProperty("Shown", BindingFlags.Public | BindingFlags.Instance);
                    }
                    if (craftField == null || panelProp == null || shownProp == null)
                    {
                        craftField = null;
                        GreatForgePlugin.Log.LogInfo("SeneaL UI: Crafting-Fenster (InventoryGuiPatches.Craft, CraftView.Panel/Shown) nicht gefunden, " +
                            "die Filterleiste richtet sich nach dem Vanilla-Fenster.");
                    }
                }
            }
            if (craftField == null) return null;
            try
            {
                object view = craftField.GetValue(null);
                if (view == null || !(bool)shownProp.GetValue(view, null)) return null;
                return panelProp.GetValue(view, null) as RectTransform;
            }
            catch (Exception e)
            {
                GreatForgePlugin.WarnOnce("craftview", "SeneaL-Crafting-Fenster nicht lesbar: " + e.Message);
                craftField = null;
                return null;
            }
        }
    }

    static class SeneaLApi
    {
        public static bool HasTheme() { return Api.Has("theme") && Themes.HasProvider; }

        public static Sprite Part(string name) { return Themes.Sprite((ThemePart)Enum.Parse(typeof(ThemePart), name)); }

        public static TMP_FontAsset Font(string name) { return Themes.Font((ThemeFont)Enum.Parse(typeof(ThemeFont), name)); }

        public static Sprite Icon(string name) { return Themes.Icon(name); }

        public static bool TryColor(string name, out Color c) { return Themes.TryColor((ThemeColor)Enum.Parse(typeof(ThemeColor), name), out c); }

        public static float Ppu() { return Themes.PixelsPerUnit; }

        public static void OnChanged(Action a) { Themes.Changed += a; }
    }
}
