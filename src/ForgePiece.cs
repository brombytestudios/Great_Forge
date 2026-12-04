// Bauteil "Great Forge" (Prefab senf_greatforge) ueber Jotunn:
// - Klon der Vanilla-Schmiede "forge" (Ersatz piece_workbench): CraftingStation mit Effekten, Feuer und Bereichsanzeige
//   bleibt, Name und Regeln werden ersetzt, die Optik baut ForgeModel (eigenes Modell, Stufen-Beschlaege).
// - Hammer, Kategorie Crafting, Werkbank in Reichweite, Baukosten = Stufe I aus der Config.
// - GreatForge (Komponente): Stufe und Ausbau-Buch im ZDO, Ausbau per RPC an den Besitzer, Rueckgabe beim Abriss.
using System;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace Senfdeckel.GreatForge
{
    static class ForgePiece
    {
        public const string PrefabName = "senf_greatforge";
        static readonly string[] Bases = { "forge", "piece_workbench" };
        public static string Description = "A compact smithy that unites every workbench, forge and armory. Choose the station above the " +
            "recipe list. Upgrade it with materials of each biome to unlock their recipes.";

        public static void Register()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Register;
            try
            {
                string baseName = null;
                foreach (string b in Bases) if (PrefabManager.Instance.GetPrefab(b) != null) { baseName = b; break; }
                if (baseName == null) { GreatForgePlugin.Log.LogError("Keine Station als Vorlage gefunden (" + string.Join(", ", Bases) + "). Great Forge fehlt."); return; }

                PieceConfig cfg = new PieceConfig();
                cfg.Name = Forge.StationName;
                cfg.Description = Description;
                cfg.PieceTable = "Hammer";
                cfg.Category = "Crafting";
                string station = GreatForgePlugin.BuildStation;
                if (!string.IsNullOrEmpty(station)) cfg.CraftingStation = station;
                var problems = new List<string>();
                List<Cost> cost = Costs.Parse(GreatForgePlugin.TierCost(1), p => PrefabManager.Instance.GetPrefab(p) != null, problems);
                if (cost.Count == 0) cost = Costs.Parse(Costs.Defaults(1), p => PrefabManager.Instance.GetPrefab(p) != null, problems);
                var reqs = new List<RequirementConfig>();
                foreach (Cost c in cost) reqs.Add(new RequirementConfig(c.Prefab, c.Amount, 0, true));
                cfg.Requirements = reqs.ToArray();
                foreach (string p in problems) GreatForgePlugin.Log.LogWarning("Baukosten: " + p);

                CustomPiece cp = new CustomPiece(PrefabName, baseName, cfg);
                GameObject go = cp.PiecePrefab;
                if (go == null) { GreatForgePlugin.Log.LogError("Jotunn hat die Great Forge nicht angelegt."); return; }
                CraftingStation cs = go.GetComponent<CraftingStation>();
                if (cs == null) { GreatForgePlugin.Log.LogError("Vorlage " + baseName + " hat keine CraftingStation. Great Forge fehlt."); return; }
                cs.m_name = Forge.StationName;
                cs.m_showBasicRecipies = true;
                cs.m_craftRequireRoof = GreatForgePlugin.RequireRoof;
                cs.m_craftRequireFire = false;
                cs.m_upgrader = false;
                cs.m_hasCraftTab = true;
                cs.m_canRepair = true;

                string model;
                try { model = ForgeModel.Apply(go); }
                catch (Exception e)
                {
                    model = "eigenes Modell FEHLT, Optik der Vorlage bleibt: " + e.Message;
                    GreatForgePlugin.Log.LogError("Modell der Great Forge nicht gebaut: " + e);
                }
                go.AddComponent<GreatForge>();

                Sprite icon = ForgeModel.Icon();
                if (icon == null && !GUIManager.IsHeadless())
                {
                    try { icon = RenderManager.Instance.Render(go, RenderManager.IsometricRotation); }
                    catch (Exception e) { GreatForgePlugin.Log.LogWarning("Icon nicht gerendert (" + e.Message + ")."); }
                }
                Piece piece = go.GetComponent<Piece>();
                if (icon != null)
                {
                    cfg.Icon = icon;
                    if (piece != null) piece.m_icon = icon;
                    cs.m_icon = icon;
                }

                PieceManager.Instance.AddPiece(cp);
                GreatForgePlugin.Log.LogInfo("Great Forge registriert: " + PrefabName + " aus " + baseName + ", Hammer/Crafting, " +
                    (string.IsNullOrEmpty(station) ? "ohne Station" : station) + ", Baukosten " + Describe(cost) + "; " + model);
            }
            catch (Exception e)
            {
                GreatForgePlugin.Log.LogError("Great Forge nicht registriert: " + e);
            }
        }

        public static string Describe(List<Cost> cost)
        {
            var parts = new List<string>();
            foreach (Cost c in cost) parts.Add(c.Prefab + " " + c.Amount);
            return parts.Count > 0 ? string.Join(", ", parts.ToArray()) : "-";
        }

        public static void Patch(Harmony h, List<string> failed)
        {
            var drop = AccessTools.Method(typeof(Piece), "DropResources");
            if (drop == null) failed.Add("Piece.DropResources");
            else h.Patch(drop, null, new HarmonyMethod(typeof(ForgePiece), "DropPostfix"));
            var hover = AccessTools.Method(typeof(CraftingStation), "GetHoverText");
            if (hover == null) failed.Add("CraftingStation.GetHoverText");
            else h.Patch(hover, null, new HarmonyMethod(typeof(ForgePiece), "HoverPostfix"));
        }

        // Beim Abriss: die bezahlten Ausbau-Materialien fallen mit heraus (die Baukosten gibt Valheim selbst zurueck).
        static void DropPostfix(Piece __instance)
        {
            if (__instance == null) return;
            GreatForge gf = __instance.GetComponent<GreatForge>();
            if (gf == null) return;
            try { gf.DropPaid(); }
            catch (Exception e) { GreatForgePlugin.Log.LogWarning("Ausbau-Materialien der Great Forge nicht zurueckgegeben: " + e); }
        }

        static void HoverPostfix(CraftingStation __instance, ref string __result)
        {
            if (!Forge.IsForge(__instance) || __result == null) return;
            int t = Forge.TierOf(__instance);
            __result += "\n<color=#D1AE5D>Tier " + Biomes.Roman(t) + " · " + Biomes.Name(t) + "</color>";
        }

        // Prefab -> Item-Shared-Name (fuer Inventory.CountItems/RemoveItem), null wenn unbekannt.
        public static ItemDrop Item(string prefab)
        {
            GameObject go = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(prefab) : null;
            return go != null ? go.GetComponent<ItemDrop>() : null;
        }

        public static bool ItemExists(string prefab) { return Item(prefab) != null; }

        // Gibt Materialien ins Inventar, Ueberzaehliges faellt vor die Fuesse.
        public static void Give(Player p, IEnumerable<Cost> items)
        {
            Inventory inv = p.GetInventory();
            foreach (Cost c in items)
            {
                ItemDrop d = Item(c.Prefab);
                if (d == null) continue;
                int left = c.Amount;
                int stackMax = Math.Max(1, d.m_itemData.m_shared.m_maxStackSize);
                while (left > 0)
                {
                    int n = Math.Min(left, stackMax);
                    left -= n;
                    if (inv.CanAddItem(d.gameObject, n) && inv.AddItem(d.gameObject, n)) continue;
                    Spawn(d, n, p.transform.position + Vector3.up);
                }
            }
        }

        public static void Spawn(ItemDrop d, int amount, Vector3 at)
        {
            int stackMax = Math.Max(1, d.m_itemData.m_shared.m_maxStackSize);
            while (amount > 0)
            {
                int n = Math.Min(amount, stackMax);
                amount -= n;
                Vector3 pos = at + UnityEngine.Random.insideUnitSphere * 0.4f;
                GameObject go = UnityEngine.Object.Instantiate(d.gameObject, pos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
                ItemDrop id = go.GetComponent<ItemDrop>();
                if (id != null)
                {
                    id.SetStack(n);
                    ItemDrop.OnCreateNew(id, false);
                }
            }
        }
    }

    // Am Prefab der Great Forge: Stufe und Ausbau-Buch (ZDO), Ausbau, Rueckgabe, Stufen-Optik.
    // Ausbau-Ablauf (Spieler A zahlt, Besitzer B des ZDO entscheidet):
    // 1. A zieht das Material ab und schickt (Stufe vorher, bezahlt, Kennung, Frist) an den aktuellen Besitzer.
    // 2. B: nicht (mehr) Besitzer -> "nicht Besitzer" zurueck (A schickt erneut an den neuen Besitzer); Frist vorbei oder
    //    Stufe passt nicht -> abgelehnt (A bekommt das Material zurueck); sonst Stufe +1, Buch, Kennung ins ZDO, angenommen.
    //    Dieselbe Kennung noch einmal (Wiederholung) -> wieder "angenommen", ohne zweiten Ausbau.
    // 3. A wartet; bleibt die Antwort aus, schickt A bis zur Frist alle 5 s erneut. Steht die eigene Kennung im ZDO, gilt
    //    der Ausbau als angenommen (Antwort verloren). Nach der Frist (+5 s Puffer) gibt A das Material zurueck; B lehnt
    //    nach der Frist ab, ein spaeter Ausbau ohne Bezahlung ist damit ausgeschlossen.
    public class GreatForge : MonoBehaviour
    {
        const string RpcUpgrade = "senf_gf_upgrade", RpcResult = "senf_gf_result";
        const int Rejected = 0, Accepted = 1, NotOwner = 2;
        const float ResendSeconds = 5f, DeadlineSeconds = 25f, GiveUpSeconds = 30f;
        ZNetView nview;
        CraftingStation station;
        int shownTier = -1;
        List<Cost> pending;
        int pendingFrom;
        bool pendingPaid;
        long pendingId, pendingDeadline;
        float pendingSince, lastSend, resendAt = float.MaxValue;

        void Awake()
        {
            nview = GetComponent<ZNetView>();
            station = GetComponent<CraftingStation>();
            if (nview == null || nview.GetZDO() == null) { enabled = false; return; }
            nview.Register<int, bool, long, long>(RpcUpgrade, RPC_Upgrade);
            nview.Register<int, int, long>(RpcResult, RPC_Result);
            if (GUIManager.IsHeadless()) enabled = false;
        }

        static long NowTicks() { return ZNet.instance != null ? ZNet.instance.GetTime().Ticks : DateTime.UtcNow.Ticks; }

        static long NewId()
        {
            long id = ((long)UnityEngine.Random.Range(1, int.MaxValue) << 31) ^ DateTime.UtcNow.Ticks;
            return id != 0 ? id : 1;
        }

        void Send()
        {
            lastSend = Time.time;
            resendAt = float.MaxValue;
            nview.InvokeRPC(RpcUpgrade, pendingFrom, pendingPaid, pendingId, pendingDeadline);
        }

        void PendingTick()
        {
            if (pending == null || nview == null || !nview.IsValid()) return;
            if (nview.GetZDO().GetLong(Forge.RequestKey, 0L) == pendingId) { Finish(true, Tier); return; }
            float now = Time.time;
            if (now - pendingSince > GiveUpSeconds) { Finish(false, Tier, true); return; }
            if (now - pendingSince < DeadlineSeconds - 1f && (now >= resendAt || now - lastSend > ResendSeconds)) Send();
        }

        public int Tier { get { return Forge.TierOf(station); } }

        public string Paid
        {
            get { ZDO z = nview != null && nview.IsValid() ? nview.GetZDO() : null; return z != null ? z.GetString(Forge.PaidKey, "") : ""; }
        }

        public bool Busy { get { return pending != null; } }

        void Update()
        {
            PendingTick();
            int t = Tier;
            if (t == shownTier) return;
            shownTier = t;
            try { ForgeModel.ShowTier(gameObject, t); }
            catch (Exception e) { GreatForgePlugin.WarnOnce("showtier", "Stufen-Optik nicht gesetzt: " + e.Message); }
        }

        // Kosten der naechsten Stufe mit Pruefung der Prefabs; leer bei Stufe VII oder kaputter Config.
        public static List<Cost> NextCost(int tier, List<string> problems)
        {
            if (tier >= Biomes.Max) return new List<Cost>();
            return Costs.Parse(GreatForgePlugin.TierCost(tier + 1), ForgePiece.ItemExists, problems);
        }

        // Truhen fuer den Ausbau dieser Schmiede (PoV, wie beim Bauen); null = nur Inventar.
        public List<Container> Chests(Player p) { return PovChests.For(p, GetComponent<Piece>()); }

        // Inventar plus Truhen (chests aus Chests(p), null = nur Inventar).
        public static int Have(Player p, string prefab, List<Container> chests)
        {
            ItemDrop d = ForgePiece.Item(prefab);
            return d != null ? PovChests.Count(p, d.m_itemData.m_shared.m_name, chests) : 0;
        }

        // Vom Fenster: Material abziehen und die Stufe beim Besitzer des Gebaeudes anfragen.
        public bool TryUpgrade(Player p, out string message)
        {
            message = "";
            if (p == null || nview == null || !nview.IsValid()) return false;
            int from = Tier;
            if (from >= Biomes.Max) { message = "The Great Forge is fully upgraded."; return false; }
            if (pending != null) { message = "Upgrade in progress..."; return false; }
            List<Cost> cost = NextCost(from, null);
            if (cost.Count == 0) { message = "No upgrade cost is configured for Tier " + Biomes.Roman(from + 1) + "."; return false; }
            bool free = p.NoCostCheat();
            if (!free)
            {
                List<Container> chests = Chests(p);
                foreach (Cost c in cost)
                {
                    int have = Have(p, c.Prefab, chests);
                    if (have < c.Amount)
                    {
                        ItemDrop d = ForgePiece.Item(c.Prefab);
                        message = "Missing: " + (c.Amount - have) + " " + Localization.instance.Localize(d.m_itemData.m_shared.m_name);
                        return false;
                    }
                }
                // Erst Inventar, dann Truhen. Fehlt beim Nehmen doch etwas (ein anderer Spieler war schneller), geht alles
                // Genommene ins Inventar zurueck und der Ausbau unterbleibt.
                var taken = new List<Cost>();
                foreach (Cost c in cost)
                {
                    int fromChests;
                    int got = PovChests.Take(p, ForgePiece.Item(c.Prefab).m_itemData.m_shared.m_name, c.Amount, chests, out fromChests);
                    if (got > 0) taken.Add(new Cost(c.Prefab, got));
                    if (got < c.Amount)
                    {
                        ForgePiece.Give(p, taken);
                        message = "Could not take every material from the chests; nothing was used.";
                        return false;
                    }
                }
            }
            pending = free ? new List<Cost>() : cost;
            pendingFrom = from;
            pendingPaid = !free;
            pendingId = NewId();
            pendingSince = Time.time;
            pendingDeadline = NowTicks() + TimeSpan.FromSeconds(DeadlineSeconds).Ticks;
            message = "Upgrading to Tier " + Biomes.Roman(from + 1) + "...";
            Send();   // ist der Spieler selbst Besitzer, kommt die Antwort sofort
            return true;
        }

        // Beim Besitzer: nur die Stufe, die der Spieler gesehen hat, wird angehoben; das Buch nimmt die Kosten der Config.
        void RPC_Upgrade(long sender, int from, bool paid, long id, long deadline)
        {
            int cur = Tier;
            if (!nview.IsOwner()) { nview.InvokeRPC(sender, RpcResult, NotOwner, cur, id); return; }
            ZDO z = nview.GetZDO();
            if (id != 0 && z.GetLong(Forge.RequestKey, 0L) == id) { nview.InvokeRPC(sender, RpcResult, Accepted, cur, id); return; }
            bool ok = NowTicks() <= deadline && UpgradeRule.Accept(cur, from, Biomes.Max);
            if (ok)
            {
                z.Set(Forge.TierKey, cur + 1);
                if (paid) z.Set(Forge.PaidKey, Ledger.Add(z.GetString(Forge.PaidKey, ""), NextCost(cur, null)));
                z.Set(Forge.RequestKey, id);
            }
            nview.InvokeRPC(sender, RpcResult, ok ? Accepted : Rejected, ok ? cur + 1 : cur, id);
        }

        // Beim Spieler, der angefragt hat. Antworten zu alten oder fremden Anfragen zaehlen nicht.
        void RPC_Result(long sender, int status, int tier, long id)
        {
            if (pending == null || id != pendingId) return;
            if (status == NotOwner) { if (resendAt == float.MaxValue) resendAt = Time.time + 1f; return; }
            Finish(status == Accepted, tier);
        }

        void Finish(bool ok, int tier, bool timedOut = false)
        {
            List<Cost> back = pending;
            pending = null;
            pendingId = 0;
            Player p = Player.m_localPlayer;
            if (p == null) return;
            if (ok)
            {
                if (station != null && station.m_craftItemDoneEffects != null) station.m_craftItemDoneEffects.Create(transform.position, Quaternion.identity);
                p.Message(MessageHud.MessageType.Center, "Great Forge: Tier " + Biomes.Roman(tier) + " · " + Biomes.Name(tier));
                Forge.RefreshCraftingPanel();
                return;
            }
            if (back != null && back.Count > 0) ForgePiece.Give(p, back);
            p.Message(MessageHud.MessageType.Center, timedOut
                ? "The Great Forge did not answer. Materials returned, please try again."
                : "The forge was already upgraded to Tier " + Biomes.Roman(tier) + ". Materials returned.");
        }

        public void DropPaid()
        {
            if (nview == null || !nview.IsValid()) return;
            ZDO z = nview.GetZDO();
            List<Cost> paid = Ledger.Read(z.GetString(Forge.PaidKey, ""));
            if (paid.Count == 0) return;
            z.Set(Forge.PaidKey, "");
            foreach (Cost c in paid)
            {
                ItemDrop d = ForgePiece.Item(c.Prefab);
                if (d != null) ForgePiece.Spawn(d, c.Amount, transform.position + Vector3.up * 0.6f);
            }
        }
    }
}
