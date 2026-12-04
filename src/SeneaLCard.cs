// SeneaL UI (nur Reflection und Harmony, geprueft per IL an SeneaL UI 1.2.10): Entwurf B (vom Nutzer gewaehlt am 04.12.2026).
// Die Stationswahl der Great Forge sitzt rechts in SeneaLs Stationskarte oben im Crafting-Fenster (CraftView._stationHost),
// links vor SeneaLs eigener Gruppe; die Karte bleibt so hoch wie bei SeneaL. (Spieltest 1.0.0: der eigene Kopf ueber dem
// Fenster ragte aus dem Bild und doppelte den Titel; Entwurf A mit eigener Zeile in der Karte gefiel nicht.)
// Aufbau der Karte bei SeneaL (CraftView.TickStation, Breite W = Fenster - 44, alles oben links verankert):
//   Symbol | Name (_stationName) und Unterzeile (_stationSub) ab x 54 | ... | Kisten-Radius (_radius, PoV) | Reparieren
//   (_repair) | Rauten (_stationPips) buendig rechts. SeneaL setzt Name und Unterzeile nur bei Stufenwechsel neu
//   (Stationswechsel setzt _level = -1), TickStation selbst laeuft jeden Tick.
// - TickStation(station)-Postfix an der Schmiede: Karte merken; Name und Unterzeile einzeilig mit Auslassung und so schmal,
//   dass sie vor der Auswahl enden (ForgeBar.CardTextWidth); Unterzeile = ForgeBar.SubText ("Tier II of VII · Black Forest").
//   Woanders: Einstellungen zurueck (die Breiten rechnet SeneaL beim Stationswechsel selbst neu).
// - CraftData.MaxLevel(station): fuer die Great Forge 7, SeneaL zeigt dann sieben Rauten (= Stufe).
// - ClusterLeft: linke Kante der sichtbaren rechten Gruppe (Radius, Reparieren, Rauten) in der Karte.
// Fehlt etwas davon, bleibt Ready falsch und die Leiste nimmt die Ersatzdarstellung (eigener Rahmen, im Bild geklemmt).
using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Senfdeckel.GreatForge
{
    static class SeneaLCard
    {
        public const float TextLeft = 54f;   // SeneaL: Name und Unterzeile beginnen bei x 54
        static bool tried, ok, lastForge;
        static FieldInfo fHost, fSub, fName;
        static FieldInfo[] clusterFields, clusterRoots;   // Radius, Reparieren, Rauten und je ihr Feld Root (RectTransform)
        static RectTransform host;
        static readonly RectTransform[] cluster = new RectTransform[3];
        static readonly Vector3[] corners = new Vector3[4];
        static readonly Kept keptName = new Kept(), keptSub = new Kept();

        // Einstellungen eines SeneaL-Textes, solange wir sie veraendert haben.
        class Kept
        {
            public TMP_Text Text;
            public TextWrappingModes Wrap;
            public TextOverflowModes Overflow;

            public void Take(TMP_Text t)
            {
                if (t == null || t == Text) return;
                Restore();
                Text = t; Wrap = t.textWrappingMode; Overflow = t.overflowMode;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.overflowMode = TextOverflowModes.Ellipsis;
            }

            public void Restore()
            {
                if (Text != null) { Text.textWrappingMode = Wrap; Text.overflowMode = Overflow; }
                Text = null;
            }
        }

        public static bool Ready { get { return ok; } }

        // SeneaLs Stationskarte, solange sie eine Great Forge zeigt, sonst null.
        public static RectTransform Host { get { return ok && lastForge && host != null ? host : null; } }

        // Einmal beim ersten Update (SeneaL laedt vorher, weiche Abhaengigkeit), damit schon der erste Besuch passt.
        public static void EnsurePatched()
        {
            if (tried) return;
            tried = true;
            if (!Chainloader.PluginInfos.ContainsKey(Bridge.UiGuid)) return;
            try
            {
                Type view = AccessTools.TypeByName("SeneaLUI.Inv.CraftView");
                Type data = AccessTools.TypeByName("SeneaLUI.Inv.CraftData");
                if (view == null) { Missing("CraftView"); return; }
                fHost = AccessTools.Field(view, "_stationHost");
                fSub = AccessTools.Field(view, "_stationSub");
                fName = AccessTools.Field(view, "_stationName");
                clusterFields = new[] { AccessTools.Field(view, "_radius"), AccessTools.Field(view, "_repair"), AccessTools.Field(view, "_stationPips") };
                clusterRoots = new FieldInfo[3];
                for (int i = 0; i < 3; i++)
                    if (clusterFields[i] != null) clusterRoots[i] = AccessTools.Field(clusterFields[i].FieldType, "Root");
                MethodInfo mTick = AccessTools.Method(view, "TickStation", new[] { typeof(CraftingStation) });
                MethodInfo mMax = data != null ? AccessTools.Method(data, "MaxLevel", new[] { typeof(CraftingStation) }) : null;
                if (fHost == null || !typeof(RectTransform).IsAssignableFrom(fHost.FieldType)) { Missing("CraftView._stationHost"); return; }
                if (fSub == null || !typeof(TMP_Text).IsAssignableFrom(fSub.FieldType)) { Missing("CraftView._stationSub"); return; }
                if (fName != null && !typeof(TMP_Text).IsAssignableFrom(fName.FieldType)) fName = null;
                if (mTick == null) { Missing("CraftView.TickStation(CraftingStation)"); return; }
                Harmony h = GreatForgePlugin.HarmonyInstance;
                h.Patch(mTick, null, new HarmonyMethod(typeof(SeneaLCard), "TickStationPostfix"));
                if (mMax != null) h.Patch(mMax, null, new HarmonyMethod(typeof(SeneaLCard), "MaxLevelPostfix"));
                ok = true;
                GreatForgePlugin.Log.LogInfo("SeneaL UI: Stationswahl der Great Forge in SeneaLs Stationskarte" +
                    (mMax != null ? ", Stufe als sieben Rauten." : "; CraftData.MaxLevel fehlt, SeneaL zeigt die Stufe ohne Hoechstwert."));
            }
            catch (Exception e)
            {
                ok = false;
                GreatForgePlugin.Log.LogWarning("SeneaL UI: Stationskarte nicht eingebunden (" + e.Message + "); die Leiste nimmt die Ersatzdarstellung.");
            }
        }

        static void Missing(string what)
        {
            GreatForgePlugin.Log.LogInfo("SeneaL UI: " + what + " nicht gefunden; die Stationswahl der Great Forge nimmt die Ersatzdarstellung.");
        }

        static void TickStationPostfix(object __instance, CraftingStation __0)
        {
            try
            {
                bool isForge = Forge.IsForge(__0);
                lastForge = isForge;
                if (!isForge)
                {
                    keptName.Restore();
                    keptSub.Restore();
                    host = null;
                    return;
                }
                host = fHost.GetValue(__instance) as RectTransform;   // jeden Tick: SeneaL kann sein Fenster neu bauen
                for (int i = 0; i < 3; i++) cluster[i] = RootOf(i, __instance);
                TMP_Text sub = fSub.GetValue(__instance) as TMP_Text;
                TMP_Text name = fName != null ? fName.GetValue(__instance) as TMP_Text : null;
                keptSub.Take(sub);
                keptName.Take(name);
                float w = ForgeBar.CardTextWidth;
                if (w > 0f)
                {
                    Width(sub, w);
                    Width(name, w);
                }
                if (sub != null)
                {
                    string want = ForgeBar.SubText(__0);
                    if (want != null && sub.text != want) sub.text = want;
                }
            }
            catch (Exception e) { GreatForgePlugin.WarnOnce("sl-tick", "SeneaL-Karte der Great Forge nicht gesetzt: " + e.Message); }
        }

        static void Width(TMP_Text t, float w)
        {
            if (t == null) return;
            RectTransform r = t.rectTransform;
            if (Mathf.Abs(r.sizeDelta.x - w) > 0.5f) r.sizeDelta = new Vector2(w, r.sizeDelta.y);
        }

        static RectTransform RootOf(int i, object view)
        {
            if (clusterFields[i] == null || clusterRoots[i] == null) return null;
            object c = clusterFields[i].GetValue(view);
            return c != null ? clusterRoots[i].GetValue(c) as RectTransform : null;
        }

        // Linke Kante der sichtbaren rechten Gruppe (Kisten-Radius, Reparieren, Rauten) in der Karte, von ihrem linken Rand
        // gemessen; ohne Angaben: Kartenbreite - 90 (Platz fuer sieben Rauten).
        public static float ClusterLeft(RectTransform card)
        {
            float w = card.rect.width, left = float.MaxValue;
            foreach (RectTransform r in cluster)
            {
                if (r == null || !r.gameObject.activeInHierarchy || r.parent != card) continue;
                r.GetWorldCorners(corners);
                float x = card.InverseTransformPoint(corners[0]).x - card.rect.xMin;
                if (x > w * 0.3f && x < left) left = x;   // nur rechts liegende Teile
            }
            return left == float.MaxValue ? w - 90f : left;
        }

        static void MaxLevelPostfix(CraftingStation __0, ref int __result)
        {
            if (Forge.IsForge(__0)) __result = Biomes.Max;
        }
    }
}
