// Stationswahl der Great Forge, solange der Spieler an ihr steht. Entwurf B (vom Nutzer gewaehlt am 04.12.2026, Bilder
// Tools\GreatForge\design\out\): Auswahl und "Upgrade" rechts in SeneaLs Stationskarte, die Karte wird nicht hoeher.
// (1.0.0: eigener Kopf ueber dem Fenster, ragte aus dem Bild; 1.0.1/Entwurf A: Symbolzeile in der Karte, gefiel nicht.)
// - Auswahl: Symbol, Name und Rezeptzahl der gewaehlten Station ("All stations" = alle); Klick oeffnet die Auswahlliste
//   (deckend, im Crafting-Fenster): alle Stationen mit Symbol, Name, Rezeptzahl, gesperrte abgedunkelt mit ihrer Stufe.
//   Die Auswahl merkt sich der Charakter (Forge.Filter).
// - Titel und Stufe zeigt SeneaL: Name, sieben Rauten (SeneaLCard), Unterzeile von SubText ("Tier II of VII · Black
//   Forest"; beim Zeigen auf eine Zeile der Liste Station und Rezepte, auf "Upgrade" die naechste Stufe).
// - Ohne SeneaL: dieselbe Zeile mit Titel im eigenen Rahmen ueber InventoryGui.m_crafting, an den oberen Bildrand geklemmt.
// - Auswahlliste und Ausbau-Fenster: eigene Zeichenebene (Canvas mit overrideSorting und Raycaster) ueber dem
//   Crafting-Fenster, deckender Grund, in das Fenster geklemmt; Klick daneben schliesst; nur eines ist offen.
// Masse in BarLayout (offline geprueft).
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Senfdeckel.GreatForge
{
    static class ForgeBar
    {
        const float Pad = 10f, RowH = BarLayout.RowH, HeadH = 42f, CostH = 30f, FramePad = 68f, CardWait = 0.5f;
        const string UpKey = "#up";

        class Row
        {
            public GameObject Go;
            public Button Btn;
            public Image Back, Icon;
            public TextMeshProUGUI Name, Right;
            public CanvasGroup Group;
            public string Station;
            public int Unlock;
            public bool Locked;
        }

        class CostRow
        {
            public GameObject Go;
            public Image Icon;
            public TextMeshProUGUI Name, Count;
        }

        // Fenster ueber dem Crafting-Fenster: ganze Flaeche faengt Klicks daneben ab, Box = sichtbares Fenster.
        class Overlay
        {
            public GameObject Go;
            public RectTransform Rt, Box;
            public Canvas Canvas;
            public Image Back, Frame;
        }

        static GameObject root;
        static RectTransform rt;
        static Image frame, pickImg, pickIcon, upImg;
        static RectTransform chevron;
        static readonly Image[] chevLines = new Image[2];
        static TextMeshProUGUI title, pickName, pickCount, upTxt, popTitle, popSub, popUnlocks, popMsg, goTxt;
        static Button pickBtn, upBtn, goBtn;
        static Image goImg;
        static Overlay list, pop;
        static readonly List<Row> rows = new List<Row>();
        static readonly List<CostRow> costRows = new List<CostRow>();
        static string rowSig, popSig, rowFilter, titleText;   // null = neu aufbauen
        static int rowTier = -1, rowCount = -1;
        static float layoutW = -1f, layoutRight = -1f, nextPop, popW = BarLayout.PopW, cardWaitUntil = -1f;
        static bool listOpen, popOpen, styleDirty = true, themeHooked, themed, inCard, showCount = true;
        static string message = "";
        static float messageUntil;
        static CraftingStation forge;
        static int lastTier = -1;
        static Canvas canvas;
        static Sprite forgeSprite;
        static readonly Vector3[] corners = new Vector3[4], corners2 = new Vector3[4];

        // Breite fuer SeneaLs Name und Unterzeile, damit sie vor der Auswahl enden; < 0 = nicht setzen.
        public static float CardTextWidth = -1f;

        // Unterzeile (SeneaL-Karte) bzw. Titel (Ersatzrahmen): zwischengespeichert, neu nur bei Aenderung.
        static string hoverKey, subText, subHover;
        static int subTier = -1;

        static Sprite sWindow, sTab, sTabOn, sTabHover, sPrimary, sPrimaryHover, sTrack;
        static Color cText, cMuted, cAccent, cOnPrimary, cGood, cBad, cSurface;
        static TMP_FontAsset fBody, fStrong, fTitle;
        static float uiMult = 1f;

        public static void Close()
        {
            listOpen = false;
            popOpen = false;
            hoverKey = null;
            if (root != null && root.activeSelf) root.SetActive(false);
            if (list != null && list.Go.activeSelf) list.Go.SetActive(false);
            if (pop != null && pop.Go.activeSelf) pop.Go.SetActive(false);
        }

        public static void Tick()
        {
            CraftingStation cur = InventoryGui.IsVisible() ? Forge.Current() : null;
            if (cur == null || !Catalog.EnsureReady())
            {
                cardWaitUntil = -1f;
                CardTextWidth = -1f;
                layoutW = -1f;   // beim naechsten Besuch neu anordnen (setzt auch CardTextWidth)
                if (root != null && root.activeSelf) Close();
                return;
            }
            RectTransform panel = FindPanel();
            RectTransform card = SeneaLCard.Host;
            if (card != null && !card.gameObject.activeInHierarchy) card = null;
            // SeneaL traegt seine Karte erst im naechsten Tick ein: kurz warten statt einen Frame lang den Ersatzrahmen zeigen.
            if (card == null && SeneaLCard.Ready)
            {
                if (cardWaitUntil < 0f) cardWaitUntil = Time.unscaledTime + CardWait;
                if (Time.unscaledTime < cardWaitUntil) { if (root != null && root.activeSelf) Close(); return; }
            }
            bool useCard = card != null;
            RectTransform parent = useCard ? card : (panel != null ? panel.parent as RectTransform : null);
            if (parent == null) { if (root != null && root.activeSelf) Close(); return; }
            if (root == null) Build();
            if (rt.parent != parent || useCard != inCard)
            {
                rt.SetParent(parent, false);
                inCard = useCard;
                SetLayer(root.transform, parent.gameObject.layer);
                canvas = parent.GetComponentInParent<Canvas>();
                styleDirty = true;
                layoutW = -1f;
            }
            if (!inCard) CardTextWidth = -1f;
            RectTransform popParent = panel != null ? panel : parent;
            Attach(list, popParent);
            Attach(pop, popParent);
            if (!root.activeSelf) { root.SetActive(true); listOpen = false; popOpen = false; rowSig = null; titleText = null; layoutW = -1f; }
            if (styleDirty) { ApplyStyle(); rowSig = null; popSig = null; titleText = null; layoutW = -1f; }
            bool sameForge = cur == forge;
            if (!sameForge) { forge = cur; listOpen = false; popOpen = false; rowSig = null; hoverKey = null; forgeSprite = PieceIcon(cur); }

            int tier = Forge.TierOf(cur);
            if (tier != lastTier)
            {
                bool upgraded = sameForge && lastTier > 0;
                lastTier = tier; message = ""; messageUntil = 0f; popSig = null;
                // Neue Stufe (eigener Ausbau, dessen ZDO oft nach der Antwort kommt, oder ein anderer Spieler):
                // Valheim baut die Rezeptliste sonst erst beim naechsten Reiterwechsel neu.
                if (upgraded) Forge.RefreshCraftingPanel();
            }
            ValidateFilter(tier);
            int count = Catalog.Listed.Count;
            string filt = Forge.Filter;
            if (rowSig == null || tier != rowTier || count != rowCount || !string.Equals(filt, rowFilter))
            {
                rowSig = "x"; rowTier = tier; rowCount = count; rowFilter = filt;
                RebuildRows(tier);
                UpdatePick(tier);
                layoutW = -1f;
            }

            if (inCard) PlaceInCard(card);
            else if (panel != null) PlaceAbove(panel, parent);
            if (!inCard)
            {
                string t = "<b>GREAT FORGE</b>   " + SubText(cur);
                if (!string.Equals(t, titleText)) { titleText = t; title.text = t; }
            }
            string ut = tier >= Biomes.Max ? "Max tier" : (popOpen ? "Close" : "Upgrade");
            if (upTxt.text != ut) upTxt.text = ut;

            float pw = BarLayout.PopWidth(popParent.rect.width);
            if (Mathf.Abs(pw - popW) > 0.5f) { popW = pw; popSig = null; }
            Show(list, listOpen, popParent);
            Show(pop, popOpen, popParent);
            if (listOpen)
            {
                float lw = BarLayout.PopWidth(popParent.rect.width, BarLayout.ListW);
                PlaceBox(list, pickBtn.GetComponent<RectTransform>(), lw, BarLayout.ListHeight(rows.Count));
                LayoutRows(lw);
            }
            if (popOpen)
            {
                RefreshPop(cur, tier);
                PlaceBox(pop, upBtn.GetComponent<RectTransform>(), popW, pop.Box.sizeDelta.y);
            }
        }

        static RectTransform FindPanel()
        {
            RectTransform p = Bridge.CraftPanel();
            if (p != null && p.gameObject.activeInHierarchy) return p;
            InventoryGui g = InventoryGui.instance;
            return g != null && g.m_crafting != null && g.m_crafting.gameObject.activeInHierarchy ? g.m_crafting : null;
        }

        static Sprite PieceIcon(CraftingStation s)
        {
            Piece p = s != null ? s.GetComponent<Piece>() : null;
            return p != null ? p.m_icon : null;
        }

        // Filter zuruecksetzen, wenn die Station nicht (mehr) in der Liste steht oder auf dieser Stufe gesperrt ist.
        static void ValidateFilter(int tier)
        {
            string f = Forge.Filter;
            if (f.Length == 0) return;
            StationInfo s = Catalog.Station(f);
            if (s != null && Catalog.RecipeCount(s) > 0 && s.BaseTier <= tier) return;
            Forge.Filter = "";
            Forge.RefreshCraftingPanel();
        }

        static int AllCount(int tier)
        {
            int total = 0;
            foreach (StationInfo s in Catalog.Listed) if (s.BaseTier <= tier) total += Catalog.RecipeCount(s);
            return total;
        }

        // --- Unterzeile / Titel ---

        public static string SubText(CraftingStation cur)
        {
            int tier = Forge.TierOf(cur);
            if (subText != null && tier == subTier && string.Equals(hoverKey, subHover)) return subText;
            subTier = tier; subHover = hoverKey;
            subText = Compose(tier, hoverKey);
            return subText;
        }

        static string Compose(int tier, string hover)
        {
            if (hover == UpKey)
                return tier >= Biomes.Max ? "Tier VII · Ashlands · fully upgraded" : "Next: Tier " + Biomes.Roman(tier + 1) + " · " + Biomes.Name(tier + 1);
            if (hover == "") return "All stations · " + AllCount(tier) + " recipes";
            if (hover != null)
            {
                StationInfo s = Catalog.Station(hover);
                if (s != null)
                {
                    string name = Localization.instance.Localize(s.Name);
                    return s.BaseTier > tier
                        ? name + " · unlocks at Tier " + Biomes.Roman(s.BaseTier) + " · " + Biomes.Name(s.BaseTier)
                        : name + " · " + Catalog.RecipeCount(s) + " recipes";
                }
            }
            return "Tier " + Biomes.Roman(tier) + " of " + Biomes.Roman(Biomes.Max) + " · " + Biomes.Name(tier);
        }

        public static void SetHover(string key) { hoverKey = key; }

        public static void ClearHover(string key) { if (hoverKey == key) hoverKey = null; }

        // --- Aufbau ---

        static void Build()
        {
            root = new GameObject("GreatForgeBar", typeof(RectTransform));
            rt = root.GetComponent<RectTransform>();
            root.AddComponent<LayoutElement>().ignoreLayout = true;
            frame = MakeImage(rt, "Frame");
            title = MakeText(rt, "Title");

            TextMeshProUGUI dummy;
            pickBtn = MakeButton(rt, "Station", out pickImg, out dummy);
            UnityEngine.Object.Destroy(dummy.gameObject);
            pickBtn.onClick.AddListener(OnPickButton);
            pickIcon = MakeImage(pickBtn.transform, "Icon");
            pickIcon.preserveAspect = true;
            pickName = MakeText(pickBtn.transform, "Name");
            pickCount = MakeText(pickBtn.transform, "Count");
            pickCount.alignment = TextAlignmentOptions.MidlineRight;
            GameObject ch = new GameObject("Chevron", typeof(RectTransform));
            chevron = ch.GetComponent<RectTransform>();
            chevron.SetParent(pickBtn.transform, false);
            for (int i = 0; i < 2; i++)
            {
                chevLines[i] = MakeImage(chevron, "Line");
                RectTransform lr = chevLines[i].rectTransform;
                lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
                lr.sizeDelta = new Vector2(7f, 1.8f);
                lr.anchoredPosition = new Vector2(i == 0 ? -2.3f : 2.3f, 0f);
                lr.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -40f : 40f);
            }

            upBtn = MakeButton(rt, "Upgrade", out upImg, out upTxt);
            upBtn.onClick.AddListener(OnUpgradeButton);
            AddHover(upBtn.gameObject, UpKey);

            list = MakeOverlay("GreatForgeStations", delegate { listOpen = false; });
            pop = MakeOverlay("GreatForgeUpgrade", delegate { popOpen = false; popSig = null; });
            popTitle = MakeText(pop.Box, "Title");
            popSub = MakeText(pop.Box, "Sub");
            Wrap(popSub);
            popUnlocks = MakeText(pop.Box, "Unlocks");
            Wrap(popUnlocks);
            popMsg = MakeText(pop.Box, "Message");
            Wrap(popMsg);
            goBtn = MakeButton(pop.Box, "Go", out goImg, out goTxt);
            goTxt.text = "Upgrade";
            goBtn.onClick.AddListener(OnGo);
            root.SetActive(false);
        }

        static Overlay MakeOverlay(string name, UnityAction onOutside)
        {
            var o = new Overlay();
            o.Go = new GameObject(name, typeof(RectTransform));
            o.Rt = o.Go.GetComponent<RectTransform>();
            o.Go.AddComponent<LayoutElement>().ignoreLayout = true;
            o.Canvas = o.Go.AddComponent<Canvas>();
            o.Go.AddComponent<GraphicRaycaster>();
            Image outside = MakeImage(o.Rt, "Outside");
            outside.color = new Color(0f, 0f, 0f, 0f);
            outside.raycastTarget = true;
            Stretch(outside.rectTransform, 0f);
            Button ob = outside.gameObject.AddComponent<Button>();
            ob.transition = Selectable.Transition.None;
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            ob.navigation = nav;
            ob.onClick.AddListener(onOutside);
            GameObject box = new GameObject("Box", typeof(RectTransform));
            o.Box = box.GetComponent<RectTransform>();
            o.Box.SetParent(o.Rt, false);
            o.Back = MakeImage(o.Box, "Back");
            o.Back.raycastTarget = true;   // Klicks im Fenster nicht als "daneben" werten
            o.Frame = MakeImage(o.Box, "Frame");
            o.Go.SetActive(false);
            return o;
        }

        static void Attach(Overlay o, RectTransform parent)
        {
            if (o.Rt.parent == parent) return;
            o.Rt.SetParent(parent, false);
            SetLayer(o.Go.transform, parent.gameObject.layer);
            Stretch(o.Rt, 0f);
        }

        static void Show(Overlay o, bool on, RectTransform parent)
        {
            if (o.Go.activeSelf != on) o.Go.SetActive(on);
            if (!on) return;
            if (o.Go.transform.GetSiblingIndex() != parent.childCount - 1) o.Go.transform.SetAsLastSibling();
            Canvas pc = parent.GetComponentInParent<Canvas>();
            if (pc == null) return;
            o.Canvas.overrideSorting = true;
            int order = pc.sortingOrder + 30;
            if (o.Canvas.sortingOrder != order) o.Canvas.sortingOrder = order;
            if (o.Canvas.sortingLayerID != pc.sortingLayerID) o.Canvas.sortingLayerID = pc.sortingLayerID;
        }

        // Fenster rechtsbuendig unter dem Knopf, in das Crafting-Fenster geklemmt (Koordinaten des ueberspannenden Overlays).
        static void PlaceBox(Overlay o, RectTransform anchor, float w, float h)
        {
            anchor.GetWorldCorners(corners);
            Vector3 br = o.Rt.InverseTransformPoint(corners[3]);
            Rect r = o.Rt.rect;
            float x, y;
            BarLayout.PopAt(br.x, br.y, w, h, r.xMin, r.yMin, r.xMax, r.yMax, out x, out y);
            Vector2 half = new Vector2(0.5f, 0.5f);
            if (o.Box.anchorMin != half) { o.Box.anchorMin = half; o.Box.anchorMax = half; }
            o.Box.pivot = new Vector2(1f, 1f);
            o.Box.sizeDelta = new Vector2(w, h);
            o.Box.localPosition = new Vector3(x, y, 0f);
            Stretch(o.Back.rectTransform, 3f);
            Stretch(o.Frame.rectTransform, sWindow != null ? -FramePad : 0f);
        }

        // --- Auswahl und Liste ---

        static void UpdatePick(int tier)
        {
            string f = Forge.Filter;
            StationInfo s = f.Length > 0 ? Catalog.Station(f) : null;
            if (s == null)
            {
                pickIcon.sprite = forgeSprite;
                pickName.text = "All stations";
                pickCount.text = AllCount(tier).ToString();
            }
            else
            {
                pickIcon.sprite = Catalog.IconOf(s);
                pickName.text = Localization.instance.Localize(s.Name);
                pickCount.text = Catalog.RecipeCount(s).ToString();
            }
            pickIcon.enabled = pickIcon.sprite != null;
        }

        static void RebuildRows(int tier)
        {
            foreach (Row r in rows) UnityEngine.Object.Destroy(r.Go);
            rows.Clear();
            AddRow("", forgeSprite, "All stations", AllCount(tier).ToString(), 1, tier);
            foreach (StationInfo s in Catalog.Listed)
                AddRow(s.Name, Catalog.IconOf(s), Localization.instance.Localize(s.Name),
                    s.BaseTier > tier ? "Tier " + Biomes.Roman(s.BaseTier) : Catalog.RecipeCount(s).ToString(), s.BaseTier, tier);
        }

        static void AddRow(string station, Sprite icon, string name, string right, int unlock, int tier)
        {
            var r = new Row();
            r.Station = station;
            r.Unlock = unlock;
            r.Locked = unlock > tier;
            TextMeshProUGUI dummy;
            r.Btn = MakeButton(list.Box, station.Length == 0 ? "Row All" : "Row " + station, out r.Back, out dummy);
            UnityEngine.Object.Destroy(dummy.gameObject);
            r.Go = r.Btn.gameObject;
            bool on = !r.Locked && station == Forge.Filter;
            if (on && sTabOn != null) { r.Back.sprite = sTabOn; r.Back.type = Image.Type.Sliced; r.Back.pixelsPerUnitMultiplier = uiMult; r.Back.color = Color.white; }
            else { r.Back.sprite = null; r.Back.color = on ? new Color(0.36f, 0.26f, 0.13f, 1f) : new Color(0.32f, 0.25f, 0.17f, 1f); }
            // Unterlegt nur beim Zeigen (ausser der gewaehlten Zeile): Grundfarbe ueber die Button-Farben ausblenden.
            ColorBlock cb = ColorBlock.defaultColorBlock;
            cb.normalColor = new Color(1f, 1f, 1f, on ? 1f : 0f);
            cb.highlightedColor = new Color(1f, 1f, 1f, on ? 1f : 0.55f);
            cb.pressedColor = new Color(1f, 1f, 1f, 0.8f);
            cb.selectedColor = cb.normalColor;
            cb.disabledColor = cb.normalColor;
            r.Btn.transition = Selectable.Transition.ColorTint;
            r.Btn.colors = cb;
            r.Icon = MakeImage(r.Go.transform, "Icon");
            r.Icon.sprite = icon;
            r.Icon.preserveAspect = true;
            r.Icon.enabled = icon != null;
            r.Name = MakeText(r.Go.transform, "Name");
            Font(r.Name, on ? fStrong : fBody, 15f);
            r.Name.text = name;
            r.Name.color = on ? cText : Color.Lerp(cMuted, cText, 0.7f);
            r.Right = MakeText(r.Go.transform, "Right");
            Font(r.Right, fBody, 13f);
            r.Right.alignment = TextAlignmentOptions.MidlineRight;
            r.Right.text = right;
            r.Right.color = r.Locked ? cAccent : cMuted;
            // Gesperrt: Symbol und Name abgedunkelt, Stufe bleibt hell.
            GameObject fade = new GameObject("Fade", typeof(RectTransform));
            fade.transform.SetParent(r.Go.transform, false);
            r.Group = fade.AddComponent<CanvasGroup>();
            r.Icon.transform.SetParent(fade.transform, false);
            r.Name.transform.SetParent(fade.transform, false);
            Stretch(fade.GetComponent<RectTransform>(), 0f);
            r.Group.alpha = r.Locked ? 0.4f : 1f;
            string st = station;
            r.Btn.onClick.AddListener(delegate { OnRow(st); });
            AddHover(r.Go, station);
            rows.Add(r);
        }

        static void LayoutRows(float w)
        {
            float y = -BarLayout.ListPad;
            foreach (Row r in rows)
            {
                Pin(r.Go.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(6f, y), new Vector2(w - 12f, BarLayout.ListRowH - 2f));
                Pin(r.Icon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6f, 0f), new Vector2(24f, 24f));
                RectTransform nr = r.Name.rectTransform;
                nr.anchorMin = Vector2.zero; nr.anchorMax = Vector2.one; nr.offsetMin = new Vector2(38f, 0f); nr.offsetMax = new Vector2(-70f, 0f);
                RectTransform rr = r.Right.rectTransform;
                rr.anchorMin = new Vector2(1, 0); rr.anchorMax = new Vector2(1, 1); rr.pivot = new Vector2(1, 0.5f);
                rr.offsetMin = new Vector2(-70f, 0f); rr.offsetMax = new Vector2(-8f, 0f);
                y -= BarLayout.ListRowH;
            }
        }

        // --- Anordnung ---

        // Mit SeneaL: Auswahl und Knopf rechts in der Karte, vor SeneaLs eigener Gruppe; Name und Unterzeile enden davor.
        static void PlaceInCard(RectTransform card)
        {
            if (rt.anchorMin != Vector2.zero || rt.anchorMax != Vector2.one) Stretch(rt, 0f);
            float w = card.rect.width;
            float right = SeneaLCard.ClusterLeft(card) - BarLayout.ClusterGap;
            if (Mathf.Abs(w - layoutW) < 0.5f && Mathf.Abs(right - layoutRight) < 0.5f) return;
            layoutW = w; layoutRight = right;
            Span pick, up;
            float textW;
            BarLayout.Controls(right, SeneaLCard.TextLeft, out pick, out up, out textW);
            CardTextWidth = textW;
            float y = -(HeadH - RowH) / 2f;
            Pin(pickBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(pick.X, y), new Vector2(pick.W, RowH));
            Pin(upBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(up.X, y), new Vector2(up.W, RowH));
            LayoutPick(pick);
        }

        // Ohne SeneaL: eigener Rahmen ueber dem Fenster, gleiche Breite; oben an den Bildschirm (Canvas) geklemmt.
        static void PlaceAbove(RectTransform panel, RectTransform parent)
        {
            float barH = RowH + 2 * Pad;
            panel.GetWorldCorners(corners); // 0 unten links, 1 oben links, 2 oben rechts, 3 unten rechts
            Vector3 bl = parent.InverseTransformPoint(corners[0]);
            Vector3 tl = parent.InverseTransformPoint(corners[1]);
            Vector3 br = parent.InverseTransformPoint(corners[3]);
            float width = Mathf.Max(BarLayout.TextMin + BarLayout.PickMin + BarLayout.UpMin + 60f, br.x - bl.x);
            float y = tl.y + BarLayout.Gap;
            RectTransform crt = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
            if (crt != null)
            {
                crt.GetWorldCorners(corners2);
                y = BarLayout.AboveY(tl.y, barH, parent.InverseTransformPoint(corners2[1]).y);
            }
            Vector2 half = new Vector2(0.5f, 0.5f);
            if (rt.anchorMin != half) { rt.anchorMin = half; rt.anchorMax = half; }
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(width, barH);
            rt.localPosition = new Vector3((bl.x + br.x) * 0.5f, y, 0f);
            if (Mathf.Abs(width - layoutW) < 0.5f) return;
            layoutW = width;
            Span pick, up;
            float textW;
            BarLayout.Controls(width - Pad, Pad + 4f, out pick, out up, out textW);
            Pin(pickBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(pick.X, -Pad), new Vector2(pick.W, RowH));
            Pin(upBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(up.X, -Pad), new Vector2(up.W, RowH));
            Pin(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad + 4f, -Pad), new Vector2(textW, RowH));
            LayoutPick(pick);
        }

        // Innen: Symbol, Name, (Rezeptzahl), Pfeil.
        static void LayoutPick(Span pick)
        {
            showCount = BarLayout.ShowCount(pick);
            pickCount.gameObject.SetActive(showCount);
            Pin(pickIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8f, 0f), new Vector2(24f, 24f));
            RectTransform nr = pickName.rectTransform;
            nr.anchorMin = Vector2.zero; nr.anchorMax = Vector2.one;
            nr.offsetMin = new Vector2(38f, 0f); nr.offsetMax = new Vector2(showCount ? -62f : -26f, 0f);
            RectTransform cr = pickCount.rectTransform;
            cr.anchorMin = new Vector2(1, 0); cr.anchorMax = new Vector2(1, 1); cr.pivot = new Vector2(1, 0.5f);
            cr.offsetMin = new Vector2(-60f, 0f); cr.offsetMax = new Vector2(-26f, 0f);
            Pin(chevron, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-14f, 0f), new Vector2(12f, 8f));
        }

        // --- Ausbau-Fenster ---

        static void RefreshPop(CraftingStation cur, int tier)
        {
            if (Time.unscaledTime < nextPop && popSig != null) return;
            nextPop = Time.unscaledTime + 0.25f;
            Player p = Player.m_localPlayer;
            if (p == null) return;
            if (messageUntil > 0f && Time.unscaledTime > messageUntil) { message = ""; messageUntil = 0f; }
            int next = tier + 1;
            bool full = tier >= Biomes.Max;
            List<Cost> cost = full ? new List<Cost>() : GreatForge.NextCost(tier, null);
            GreatForge gf = cur.GetComponent<GreatForge>();
            bool busy = gf != null && gf.Busy;
            List<Container> chests = gf != null && !full ? gf.Chests(p) : null;
            float inner = popW - 2 * Pad - 8;

            while (costRows.Count < cost.Count) costRows.Add(MakeCostRow());
            bool afford = cost.Count > 0;
            bool free = p.NoCostCheat();
            if (full)
            {
                popTitle.text = "Fully upgraded";
                popSub.text = "Tier " + Biomes.Roman(tier) + " · " + Biomes.Name(tier) + ": every covered recipe is available.";
            }
            else
            {
                popTitle.text = "Tier " + Biomes.Roman(next) + " · " + Biomes.Name(next);
                popSub.text = "Upgrade from Tier " + Biomes.Roman(tier) + ". Materials come from your inventory" +
                    (chests != null ? " and nearby chests." : ".");
            }
            Pin(popTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad + 4, -Pad), new Vector2(inner, 28));
            float sh = Mathf.Ceil(popSub.GetPreferredValues(popSub.text, inner, 0f).y);
            Pin(popSub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad + 4, -(Pad + 30)), new Vector2(inner, sh));
            float y = -(Pad + 30 + sh + 8);

            for (int i = 0; i < costRows.Count; i++)
            {
                CostRow row = costRows[i];
                bool on = i < cost.Count;
                if (row.Go.activeSelf != on) row.Go.SetActive(on);
                if (!on) continue;
                Cost c = cost[i];
                ItemDrop d = ForgePiece.Item(c.Prefab);
                int have = GreatForge.Have(p, c.Prefab, chests);
                int inChests = d != null && chests != null ? have - p.GetInventory().CountItems(d.m_itemData.m_shared.m_name) : 0;
                bool ok = have >= c.Amount || free;
                if (!ok) afford = false;
                row.Icon.sprite = d != null ? d.m_itemData.GetIcon() : null;
                row.Icon.enabled = row.Icon.sprite != null;
                row.Name.text = (d != null ? Localization.instance.Localize(d.m_itemData.m_shared.m_name) : c.Prefab) +
                    (inChests > 0 ? "<color=" + Hex(cMuted) + "><size=80%>  " + inChests + " in chests</size></color>" : "");
                row.Count.text = "<color=" + Hex(ok ? cGood : cBad) + ">" + have + "</color><color=" + Hex(cMuted) + "> / " + c.Amount + "</color>";
                Pin(row.Go.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad + 4, y), new Vector2(inner, CostH));
                y -= CostH + 2f;
            }

            var unlocks = new List<string>();
            if (!full)
                foreach (StationInfo s in Catalog.UnlockedAt(next)) unlocks.Add(Localization.instance.Localize(s.Name));
            int more = full ? 0 : Catalog.RecipesAt(next);
            string ul = full ? "" : "Unlocks: " + (unlocks.Count > 0 ? string.Join(", ", unlocks.ToArray()) + "; " : "") +
                more + (more == 1 ? " recipe" : " recipes") + " of " + Biomes.Name(next) + " materials, and upgrades that need them.";
            popUnlocks.text = ul;
            float uh = full ? 0f : Mathf.Ceil(popUnlocks.GetPreferredValues(ul, inner, 0f).y);
            Pin(popUnlocks.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad + 4, y - 4f), new Vector2(inner, uh));
            y -= uh + 10f;

            string msg = message;
            if (msg.Length == 0 && busy) msg = "Upgrading...";
            popMsg.text = msg;
            float mh = msg.Length > 0 ? Mathf.Ceil(popMsg.GetPreferredValues(msg, inner, 0f).y) : 0f;
            Pin(popMsg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad + 4, y), new Vector2(inner, mh));
            if (mh > 0f) y -= mh + 8f;

            goBtn.gameObject.SetActive(!full);
            goBtn.interactable = afford && !busy;
            CanvasGroup g = goBtn.GetComponent<CanvasGroup>();
            if (g == null) g = goBtn.gameObject.AddComponent<CanvasGroup>();
            g.alpha = goBtn.interactable ? 1f : 0.5f;
            Pin(goBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad, y - 2f), new Vector2(popW - 2 * Pad, 40));
            if (!full) y -= 46f;

            pop.Box.sizeDelta = new Vector2(popW, -y + Pad);
            popSig = "x";
        }

        static CostRow MakeCostRow()
        {
            var r = new CostRow();
            Image back = MakeImage(pop.Box, "Cost");
            r.Go = back.gameObject;
            Skin(back, sTrack, new Color(0, 0, 0, 0.35f));
            r.Icon = MakeImage(r.Go.transform, "Icon");
            r.Icon.preserveAspect = true;
            Pin(r.Icon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(24, 24));
            r.Name = MakeText(r.Go.transform, "Name");
            RectTransform nr = r.Name.rectTransform;
            nr.anchorMin = Vector2.zero; nr.anchorMax = Vector2.one; nr.offsetMin = new Vector2(38, 0); nr.offsetMax = new Vector2(-110, 0);
            Font(r.Name, fBody, 15f);
            r.Name.color = cText;
            r.Count = MakeText(r.Go.transform, "Count");
            RectTransform cr = r.Count.rectTransform;
            cr.anchorMin = new Vector2(1, 0); cr.anchorMax = new Vector2(1, 1); cr.pivot = new Vector2(1, 0.5f);
            cr.offsetMin = new Vector2(-104, 0); cr.offsetMax = new Vector2(-8, 0);
            r.Count.alignment = TextAlignmentOptions.MidlineRight;
            Font(r.Count, fStrong, 15f);
            return r;
        }

        // --- Aktionen ---

        static void OnPickButton()
        {
            listOpen = !listOpen;
            if (listOpen) popOpen = false;
        }

        static void OnRow(string station)
        {
            foreach (Row r in rows)
                if (r.Station == station && r.Locked)
                {
                    Message("Unlocks at Tier " + Biomes.Roman(r.Unlock) + " · " + Biomes.Name(r.Unlock) + ".");
                    return;
                }
            listOpen = false;
            if (Forge.Filter == station) return;
            Forge.Filter = station;
            rowSig = null;
            Forge.RefreshCraftingPanel();
        }

        static void OnUpgradeButton()
        {
            popOpen = !popOpen;
            if (popOpen) listOpen = false;
            popSig = null;
            if (forge == null || Forge.TierOf(forge) < Biomes.Max) message = "";
        }

        static void OnGo()
        {
            Player p = Player.m_localPlayer;
            GreatForge gf = forge != null ? forge.GetComponent<GreatForge>() : null;
            if (p == null || gf == null) return;
            string msg;
            gf.TryUpgrade(p, out msg);
            message = msg ?? "";
            messageUntil = Time.unscaledTime + 6f;
            popSig = null;
        }

        static void Message(string text)
        {
            Player p = Player.m_localPlayer;
            if (p != null) p.Message(MessageHud.MessageType.Center, text);
        }

        // --- Aussehen ---

        static void ApplyStyle()
        {
            styleDirty = false;
            if (!themeHooked && Bridge.HasApi)
            {
                themeHooked = true;
                Bridge.OnThemeChanged(delegate { styleDirty = true; });
            }
            themed = Bridge.HasTheme;
            sWindow = Part("Window"); sTab = Part("Tab"); sTabOn = Part("TabOn"); sTabHover = Part("TabHover");
            sPrimary = Part("Primary"); sPrimaryHover = Part("PrimaryHover"); sTrack = Part("Track");

            // SeneaL UI 1.2.10 Palette als Ersatz: Parchment, Ash, Amber, Moss, Blood; Grund dunkles Holz.
            cText = Rgb(0xEF, 0xE6, 0xD3);
            cMuted = Rgb(0xA9, 0x9C, 0x86);
            cAccent = Rgb(0xD1, 0xAE, 0x5D);
            cOnPrimary = Rgb(0x2A, 0x1F, 0x0A);
            cGood = Rgb(0x8F, 0xBF, 0x6A);
            cBad = Rgb(0xC9, 0x4A, 0x3D);
            cSurface = Rgb(0x1C, 0x17, 0x13);
            if (themed)
            {
                Color c;
                if (Bridge.Color("Text", out c)) cText = c;
                if (Bridge.Color("Muted", out c)) cMuted = c;
                if (Bridge.Color("Accent", out c)) cAccent = c;
                if (Bridge.Color("OnPrimary", out c)) cOnPrimary = c;
                if (Bridge.Color("Good", out c)) cGood = c;
                if (Bridge.Color("Bad", out c)) cBad = c;
            }
            uiMult = 1f;
            if (themed && canvas != null && Bridge.PixelsPerUnit > 0f) uiMult = canvas.referencePixelsPerUnit / Bridge.PixelsPerUnit;

            TMP_FontAsset vanilla = VanillaFont();
            fBody = themed ? Bridge.Font("Body") : null;
            if (fBody == null) fBody = vanilla;
            fStrong = themed ? Bridge.Font("Strong") : null;
            if (fStrong == null) fStrong = fBody;
            fTitle = themed ? Bridge.Font("Title") : null;
            if (fTitle == null) fTitle = fStrong;

            // In SeneaLs Karte ohne eigenen Rahmen und Titel; ohne SeneaL mit Rahmen und Titel.
            Skin(frame, sWindow, new Color(0.10f, 0.08f, 0.07f, 0.97f));
            frame.enabled = !inCard;
            Stretch(frame.rectTransform, sWindow != null ? -FramePad : 0f);
            title.gameObject.SetActive(!inCard);
            Font(title, fTitle, 16f);
            title.characterSpacing = 1.5f;
            title.color = cText;

            // Auswahl wie SeneaLs aktive Filter-Pille, Knopf wie SeneaLs Hauptknopf.
            Skin(pickImg, sTabOn != null ? sTabOn : sTab, new Color(0.30f, 0.23f, 0.14f, 1f));
            Hover(pickBtn, sTabHover);
            Font(pickName, fStrong, 15f);
            pickName.color = cText;
            Font(pickCount, fBody, 13f);
            pickCount.color = cMuted;
            foreach (Image l in chevLines) { l.color = cText; }
            Skin(upImg, sPrimary, Rgb(0xD1, 0xAE, 0x5D));
            Hover(upBtn, sPrimaryHover);
            Font(upTxt, fStrong, 15f);
            upTxt.color = cOnPrimary;

            // Fenster: deckender Grund unter dem (teils durchscheinenden) Fenster-Sprite.
            foreach (Overlay o in new[] { list, pop })
            {
                o.Back.sprite = null;
                o.Back.color = new Color(cSurface.r, cSurface.g, cSurface.b, 1f);
                Skin(o.Frame, sWindow, new Color(0.10f, 0.08f, 0.07f, 1f));
            }
            Font(popTitle, fTitle, 20f);
            popTitle.color = cAccent;
            Font(popSub, fBody, 13f);
            popSub.color = cMuted;
            Font(popUnlocks, fBody, 14f);
            popUnlocks.color = cText;
            Font(popMsg, fBody, 14f);
            popMsg.color = cAccent;
            Skin(goImg, sPrimary, Rgb(0xD1, 0xAE, 0x5D));
            Hover(goBtn, sPrimaryHover);
            Font(goTxt, fTitle, 18f);
            goTxt.fontStyle = FontStyles.UpperCase;
            goTxt.characterSpacing = 10f;
            goTxt.color = cOnPrimary;
            foreach (CostRow r in costRows) { UnityEngine.Object.Destroy(r.Go); }
            costRows.Clear();
        }

        static Sprite Part(string name) { return themed ? Bridge.Part(name) : null; }

        // --- Bausteine (wie Spiegelbrunnen und Recycler) ---

        static void AddHover(GameObject g, string key)
        {
            ForgeBarHover h = g.AddComponent<ForgeBarHover>();
            h.Key = key;
        }

        static void Skin(Image img, Sprite s, Color fallback)
        {
            if (s != null)
            {
                img.sprite = s;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = uiMult;
                img.color = Color.white;
            }
            else
            {
                img.sprite = null;
                img.color = fallback;
            }
            img.enabled = s != null || fallback.a > 0f;
        }

        static void Hover(Button b, Sprite hover)
        {
            if (hover != null)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                SpriteState ss = new SpriteState();
                ss.highlightedSprite = hover;
                ss.pressedSprite = hover;
                b.spriteState = ss;
            }
            else
            {
                b.transition = Selectable.Transition.ColorTint;
                ColorBlock cb = ColorBlock.defaultColorBlock;
                cb.highlightedColor = new Color(1.2f, 1.15f, 1.1f, 1f);
                cb.disabledColor = Color.white;
                b.colors = cb;
            }
        }

        static void Font(TextMeshProUGUI t, TMP_FontAsset f, float size)
        {
            if (f != null) t.font = f;
            t.fontSize = size;
        }

        static void Wrap(TextMeshProUGUI t)
        {
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.richText = true;
        }

        static TMP_FontAsset VanillaFont()
        {
            InventoryGui g = InventoryGui.instance;
            if (g != null && g.m_containerName != null && g.m_containerName.font != null) return g.m_containerName.font;
            return null;
        }

        static Button MakeButton(Transform parent, string name, out Image img, out TextMeshProUGUI txt)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            img = g.AddComponent<Image>();
            Button b = g.AddComponent<Button>();
            b.targetGraphic = img;
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            txt = MakeText(g.transform, "Text");
            RectTransform tr = txt.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(4, 0); tr.offsetMax = new Vector2(-4, 0);
            txt.alignment = TextAlignmentOptions.Center;
            return b;
        }

        static Image MakeImage(Transform parent, string name)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            Image img = g.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        static TextMeshProUGUI MakeText(Transform parent, string name)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset f = VanillaFont();
            if (f != null) t.font = f;
            t.raycastTarget = false;
            t.richText = true;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.fontSize = 16f;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            return t;
        }

        static void Pin(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = pivot;
            r.anchoredPosition = pos; r.sizeDelta = size;
        }

        static void Stretch(RectTransform r, float inset)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset);
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        static Color Rgb(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }

        static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }
    }

    // Zeigen auf eine Zeile der Liste oder den Knopf: Unterzeile der Karte (bzw. Titel) nennt Station, Rezepte, Stufe.
    public class ForgeBarHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string Key;

        public void OnPointerEnter(PointerEventData e) { ForgeBar.SetHover(Key); }

        public void OnPointerExit(PointerEventData e) { ForgeBar.ClearHover(Key); }

        void OnDisable() { ForgeBar.ClearHover(Key); }
    }
}
