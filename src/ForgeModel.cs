// Modell der Great Forge, zur Laufzeit gebaut: Entwurf A "Schmiede-Nische" (vom Nutzer gewaehlt am 04.12.2026).
// - Geometrie model\src\ForgeDesign.cs (ForgeA, Stufe VII = alle Teile), Meshdaten aus dem Baukasten model\kit (Geometry,
//   DesignKit, Surfaces, MeshBuild). Dieselben Dateien prueft die Vorschau (model\Make-Previews.ps1: Huellen, Roentgen,
//   Unity-Meshdaten, Masse).
// - Teile: "Base" (immer) und "Tier2".."Tier7" (Beschlaege je Stufe). Im Prefab sind die Stufen-Teile aus (Bauvorschau und
//   neue Schmiede zeigen Stufe I); ShowTier schaltet sie je Gebaeude nach der Stufe im ZDO ein.
// - Effekte der Vorlage (Vanilla-Schmiede "forge"): Partikel, Lichter, Klang, Rauch, Bereichsanzeige, EffectArea (Basis)
//   und die Punkte, auf die CraftingStation zeigt, bleiben erhalten; ihre Optik (Meshes, Kollider, LOD) wird entfernt.
//   Feuer-Effekte wandern in die Esse, Rauch an die Kaminoeffnung, der Verbindungspunkt an den Amboss.
//   Der Aufbau der Vorlage steht beim Start im Log ("Vorlage forge:"), damit sich das im Testlauf pruefen laesst.
// - Materialien: Kopie eines deckenden Materials der Vorlage (Auswahl nach MaterialRule) mit Valheims Shader. Die eigenen
//   Texturen (Surfaces.cs, ca. 0,8 s Rechenzeit) entstehen in einem Hintergrund-Thread und werden danach je Bild ein
//   Material eingesetzt; bis dahin tragen die Materialien die Grundfarbe. Kein Zeitverlust beim Laden.
// - Licht: Glut (immer), Runen (ab Stufe VI), Amboss (Stufe VII); nur mit Grafik.
// - Kollision: Kaesten fuer Boden, Rueckwand, Esse, Kamin, Dach (geneigt), Pfosten, Werkbank, Amboss, Fass, Staender, Balg.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading;
using GreatForgeModel;
using Jotunn.Managers;
using UnityEngine;

namespace Senfdeckel.GreatForge
{
    static class ForgeModel
    {
        public const string RootName = "GreatForgeModel", CollisionName = "GreatForgeCollision", BaseName = "Base", TierPrefix = "Tier";

        // Kollisionskaesten im Modellraum (x wird fuer Unity gespiegelt): Mitte x, y, z, Groesse x, y, z, Drehung um x (Grad).
        static readonly float[][] Boxes = {
            new[] { 0f, 0.05f, 0f, 3.00f, 0.10f, 2.00f, 0f },          // Bodenplatten
            new[] { 0f, 1.15f, -0.90f, 2.98f, 2.30f, 0.24f, 0f },      // Rueckwand mit Werkzeugwand
            new[] { -0.95f, 0.47f, -0.33f, 1.00f, 0.86f, 0.90f, 0f },  // Esse
            new[] { -0.95f, 1.42f, -0.38f, 0.98f, 0.62f, 0.86f, 0f },  // Rauchfang
            new[] { -0.95f, 2.20f, -0.40f, 0.55f, 0.98f, 0.55f, 0f },  // Kamin
            new[] { 0f, 2.30f, -0.03f, 3.10f, 0.08f, 1.98f, 8.94f },   // Pultdach
            new[] { -1.40f, 1.00f, 0.86f, 0.20f, 2.00f, 0.20f, 0f },   // Pfosten links vorn
            new[] { 1.40f, 1.00f, 0.86f, 0.20f, 2.00f, 0.20f, 0f },    // Pfosten rechts vorn
            new[] { 0.93f, 0.47f, -0.50f, 1.00f, 0.94f, 0.52f, 0f },   // Werkbank
            new[] { 0.05f, 0.45f, 0.36f, 0.50f, 0.90f, 0.46f, 0f },    // Amboss
            new[] { -0.17f, 0.42f, -0.58f, 0.42f, 0.84f, 0.42f, 0f },  // Waffenfass
            new[] { 1.08f, 0.75f, 0.42f, 0.50f, 1.50f, 0.45f, 0f },    // Ruestungsstaender
            new[] { -1.05f, 0.40f, 0.42f, 0.42f, 0.80f, 0.70f, 0f }    // Blasebalg
        };
        static readonly string[] FallbackPrefabs = { "piece_workbench", "stone_wall_1x1", "stone_wall_2x1", "stone_floor_2x2" };
        static readonly string[] DropTex = { "bump", "normal", "metal", "gloss", "spec", "occlusion", "emission", "detail", "parallax", "height" };
        static readonly string[] DropKeywords = { "_NORMALMAP", "_METALLICGLOSSMAP", "_SPECGLOSSMAP", "_DETAIL_MULX2", "_PARALLAXMAP", "_EMISSION" };
        static readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();

        static Vector3 ToV(V3 v) { return new Vector3(v.X, v.Y, v.Z); }
        static Vector3 U(V3 v) { return ToV(MeshBuild.ToUnity(v)); }

        static Dictionary<int, string> PartNames()
        {
            var d = new Dictionary<int, string> { { 0, BaseName } };
            for (int t = 2; t <= Biomes.Max; t++) d[t] = TierPrefix + t;
            return d;
        }

        // Baut das Modell an "go" (Prefab, Klon der Vorlage) und entfernt die Optik der Vorlage. Rueckgabe: Bericht fuers Log.
        // Wirft bei einem Fehler, bevor etwas an der Vorlage entfernt wurde.
        public static string Apply(GameObject go)
        {
            CraftingStation cs = go.GetComponent<CraftingStation>();
            GreatForgePlugin.Log.LogInfo("Vorlage " + go.name + ": " + Hierarchy(go));

            // 1. Vorlagenmaterial, Ebenen, alte Kinder merken.
            StringBuilder cand = new StringBuilder();
            int visLayer = go.layer;
            Material template = PickTemplate(go, cand, ref visLayer);
            if (template == null)
                foreach (string name in FallbackPrefabs)
                {
                    GameObject fb = PrefabManager.Instance.GetPrefab(name);
                    if (fb == null) continue;
                    cand.Append(" | Rueckfall ").Append(name).Append(':');
                    int dummy = visLayer;
                    template = PickTemplate(fb, cand, ref dummy);
                    if (template != null) break;
                }
            if (template == null) throw new InvalidOperationException("kein deckendes Vorlagenmaterial gefunden; Kandidaten:" + cand);
            int colLayer = -1;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                if (!c.isTrigger) { colLayer = c.gameObject.layer; break; }
            if (colLayer < 0) colLayer = LayerMask.NameToLayer("piece");
            if (colLayer < 0) colLayer = go.layer;
            var oldChildren = new List<Transform>();
            foreach (Transform t in go.transform) oldChildren.Add(t);

            // 2. Modell bauen (noch nichts entfernt).
            ForgeAnchors a;
            Model model = Designs.ForgeA(Biomes.Max, out a);
            List<PartMesh> parts = MeshBuild.Build(model, PartNames(), new Dictionary<int, V3>());
            bool gfx = !GUIManager.IsHeadless();
            GameObject root = new GameObject(RootName);
            root.layer = visLayer;
            root.transform.SetParent(go.transform, false);
            int verts = 0;
            var bakeList = new List<int>();
            try
            {
                foreach (PartMesh pm in parts)
                {
                    GameObject g = new GameObject(pm.Name);
                    g.layer = visLayer;
                    g.transform.SetParent(root.transform, false);
                    g.transform.localPosition = ToV(pm.Pivot);
                    Mesh mesh = ToMesh("senf_greatforge_" + pm.Name, pm);
                    verts += mesh.vertexCount;
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    Material[] arr = new Material[pm.Mats.Count];
                    for (int i = 0; i < pm.Mats.Count; i++)
                    {
                        bool isNew = !materials.ContainsKey(pm.Mats[i]);
                        arr[i] = MaterialFor(pm.Mats[i], template);
                        if (isNew) bakeList.Add(pm.Mats[i]);
                    }
                    g.AddComponent<MeshRenderer>().sharedMaterials = arr;
                }
                if (gfx)
                {
                    AddLight(root.transform, "EmberGlow", a.Fire + new V3(0, 0.25f, 0.25f), Designs.EmberCol, 3.0f, 0.9f);
                    AddLight(TierObject(root.transform, 6, visLayer), "RuneGlow", a.Runes + new V3(0, 0, 0.25f), Designs.AzureCol, 2.4f, 0.8f);
                    AddLight(TierObject(root.transform, 7, visLayer), "AnvilGlow", a.Anvil + new V3(0, 0.25f, 0.1f), new V3(1.0f, 0.5f, 0.15f), 2.2f, 0.8f);
                }
                for (int t = 2; t <= Biomes.Max; t++)
                {
                    Transform p = root.transform.Find(TierPrefix + t);
                    if (p != null) p.gameObject.SetActive(false);
                }
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root);
                throw;
            }

            // 3. Kollision.
            GameObject col = new GameObject(CollisionName);
            col.layer = colLayer;
            col.transform.SetParent(go.transform, false);
            foreach (float[] b in Boxes)
            {
                Transform host = col.transform;
                if (b[6] != 0f)
                {
                    GameObject tilted = new GameObject("Tilted");
                    tilted.layer = colLayer;
                    tilted.transform.SetParent(col.transform, false);
                    tilted.transform.localPosition = new Vector3(-b[0], b[1], b[2]);
                    tilted.transform.localRotation = Quaternion.Euler(b[6], 0f, 0f);
                    BoxCollider tc = tilted.AddComponent<BoxCollider>();
                    tc.size = new Vector3(b[3], b[4], b[5]);
                    continue;
                }
                BoxCollider bc = host.gameObject.AddComponent<BoxCollider>();
                bc.center = new Vector3(-b[0], b[1], b[2]);
                bc.size = new Vector3(b[3], b[4], b[5]);
            }

            // 4. Effekte der Vorlage retten, dann ihre Optik entfernen.
            string fx = KeepEffects(go, cs, oldChildren, a);
            WearNTear wnt = go.GetComponent<WearNTear>();
            if (wnt != null)
            {
                wnt.m_new = null; wnt.m_worn = null; wnt.m_broken = null; wnt.m_wet = null;
                wnt.m_snow = null; wnt.m_snowWorn = null; wnt.m_snowBroken = null;
                wnt.m_fragmentRoots = null;
                wnt.m_nonSolidRenderers = new List<Renderer>();
            }
            Piece piece = go.GetComponent<Piece>();
            if (piece != null && piece.m_comfortObject != null && piece.m_comfortObject.transform.IsChildOf(go.transform) &&
                !piece.m_comfortObject.transform.IsChildOf(root.transform)) piece.m_comfortObject = null;
            foreach (LODGroup c2 in go.GetComponents<LODGroup>()) UnityEngine.Object.DestroyImmediate(c2);
            foreach (MeshRenderer c2 in go.GetComponents<MeshRenderer>()) UnityEngine.Object.DestroyImmediate(c2);
            foreach (MeshFilter c2 in go.GetComponents<MeshFilter>()) UnityEngine.Object.DestroyImmediate(c2);
            foreach (Collider c2 in go.GetComponents<Collider>()) if (!c2.isTrigger) UnityEngine.Object.DestroyImmediate(c2);

            if (cs != null) cs.m_useDistance = Math.Max(cs.m_useDistance, 3.0f); // gemessen ab der Bodenmitte, das Gebaeude ist 3 x 2 m
            if (gfx && bakeList.Count > 0) StartBake(bakeList);

            var sb = new StringBuilder();
            sb.Append("eigenes Modell (Entwurf A): ").Append(model.Tris.Count).Append(" Dreiecke, ").Append(verts).Append(" Ecken, ")
              .Append(parts.Count).Append(" Teile, ").Append(Boxes.Length).Append(" Kollisionskaesten (Ebene ").Append(LayerMask.LayerToName(colLayer))
              .Append("); ").Append(fx).Append("; Vorlage ").Append(template.name)
              .Append(" (Shader ").Append(template.shader != null ? template.shader.name : "?").Append(", Queue ").Append(template.renderQueue).Append(')');
            if (gfx) sb.Append("; ").Append(materials.Count).Append(" Materialien, Texturen im Hintergrund (Normalmaps ").Append(GreatForgePlugin.NormalMaps ? "an" : "aus").Append(')');
            sb.Append("; Kandidaten:").Append(cand);
            return sb.ToString();
        }

        // Stufen-Teile je Gebaeude: Tier2..Tier7 an, wenn tier >= n.
        public static void ShowTier(GameObject instance, int tier)
        {
            Transform root = instance.transform.Find(RootName);
            if (root == null) return;
            for (int t = 2; t <= Biomes.Max; t++)
            {
                Transform p = root.Find(TierPrefix + t);
                if (p != null && p.gameObject.activeSelf != (t <= tier)) p.gameObject.SetActive(t <= tier);
            }
        }

        static Transform TierObject(Transform root, int tier, int layer)
        {
            Transform p = root.Find(TierPrefix + tier);
            if (p != null) return p;
            GameObject g = new GameObject(TierPrefix + tier);
            g.layer = layer;
            g.transform.SetParent(root, false);
            return g.transform;
        }

        static void AddLight(Transform parent, string name, V3 pos, V3 col, float range, float intensity)
        {
            GameObject lg = new GameObject(name);
            lg.transform.SetParent(parent, false);
            lg.transform.localPosition = U(pos);
            UnityEngine.Light l = lg.AddComponent<UnityEngine.Light>();
            l.type = LightType.Point;
            l.color = new Color(col.X, col.Y, col.Z);
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        // ---------- Effekte der Vorlage ----------

        static bool IsEffect(GameObject g)
        {
            return g.GetComponent<ParticleSystem>() != null || g.GetComponent<UnityEngine.Light>() != null || g.GetComponent<AudioSource>() != null ||
                   g.GetComponent<SmokeSpawner>() != null || g.GetComponent<CircleProjector>() != null || g.GetComponent<EffectArea>() != null;
        }

        static bool Has<T>(Transform t) where T : Component { return t.GetComponentInChildren<T>(true) != null; }

        // Rettet Effekt-Objekte (und die Punkte der CraftingStation) als direkte Kinder von go, entfernt alle uebrigen alten
        // Kinder und in den geretteten die Optik. Feuer in die Esse, Rauch an den Kamin, Punkte an ihre Stellen.
        static string KeepEffects(GameObject go, CraftingStation cs, List<Transform> oldChildren, ForgeAnchors a)
        {
            var refs = new HashSet<Transform>();
            if (cs != null)
            {
                if (cs.m_areaMarker != null) refs.Add(cs.m_areaMarker.transform);
                if (cs.m_inUseObject != null) refs.Add(cs.m_inUseObject.transform);
                if (cs.m_haveFireObject != null) refs.Add(cs.m_haveFireObject.transform);
                if (cs.m_roofCheckPoint != null) refs.Add(cs.m_roofCheckPoint);
                if (cs.m_connectionPoint != null) refs.Add(cs.m_connectionPoint);
            }
            var nodes = new HashSet<Transform>(refs);
            foreach (Transform old in oldChildren)
                foreach (Transform t in old.GetComponentsInChildren<Transform>(true))
                    if (IsEffect(t.gameObject)) nodes.Add(t);
            // nur die obersten (kein Vorfahr unterhalb von go ist selbst ein Knoten)
            var top = new List<Transform>();
            foreach (Transform n in nodes)
            {
                bool covered = false;
                for (Transform p = n.parent; p != null && p != go.transform; p = p.parent)
                    if (nodes.Contains(p)) { covered = true; break; }
                if (!covered) top.Add(n);
            }
            foreach (Transform t in top) if (t.parent != go.transform) t.SetParent(go.transform, true);
            int removed = 0;
            foreach (Transform t in oldChildren)
                if (t != null && !top.Contains(t)) { UnityEngine.Object.DestroyImmediate(t.gameObject); removed++; }
            int stripped = 0;
            foreach (Transform t in top)
            {
                foreach (LODGroup c in t.GetComponentsInChildren<LODGroup>(true)) { UnityEngine.Object.DestroyImmediate(c); stripped++; }
                foreach (MeshRenderer c in t.GetComponentsInChildren<MeshRenderer>(true)) { UnityEngine.Object.DestroyImmediate(c); stripped++; }
                foreach (SkinnedMeshRenderer c in t.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { UnityEngine.Object.DestroyImmediate(c); stripped++; }
                foreach (MeshFilter c in t.GetComponentsInChildren<MeshFilter>(true)) { UnityEngine.Object.DestroyImmediate(c); stripped++; }
                foreach (Collider c in t.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) { UnityEngine.Object.DestroyImmediate(c); stripped++; }
            }

            // Feuer: alles mit Partikeln, Licht oder Klang (ausser Bereichsanzeige und Stationspunkten) um denselben Versatz
            // verschieben, sodass die Mitte der Vorlage (erstes Licht, sonst Partikel ohne Rauch) in der Esse liegt. Reine
            // EffectArea-Objekte (Basis) bleiben in der Mitte.
            Transform roof = cs != null ? cs.m_roofCheckPoint : null, conn = cs != null ? cs.m_connectionPoint : null;
            var fire = new List<Transform>();
            foreach (Transform t in top)
            {
                if (t == roof || t == conn || Has<CircleProjector>(t)) continue;
                if (Has<ParticleSystem>(t) || Has<UnityEngine.Light>(t) || Has<AudioSource>(t)) fire.Add(t);
            }
            Vector3 center = Vector3.zero;
            bool haveCenter = false;
            foreach (Transform t in fire)
            {
                UnityEngine.Light l = t.GetComponentInChildren<UnityEngine.Light>(true);
                if (l != null) { center = go.transform.InverseTransformPoint(l.transform.position); haveCenter = true; break; }
            }
            if (!haveCenter)
            {
                int n = 0;
                foreach (Transform t in fire)
                    foreach (ParticleSystem ps in t.GetComponentsInChildren<ParticleSystem>(true))
                        if (ps.GetComponentInParent<SmokeSpawner>() == null) { center += go.transform.InverseTransformPoint(ps.transform.position); n++; }
                if (n > 0) { center /= n; haveCenter = true; }
            }
            Vector3 fireAt = U(a.Fire);
            if (haveCenter)
            {
                Vector3 d = fireAt - center;
                foreach (Transform t in fire) t.localPosition += d;
            }
            int smoke = 0;
            // Rauch: SmokeSpawner.TestBlocked prueft eine Kugel (m_testRadius) gegen Kollider; der Kamin-Kasten reicht bis
            // 1 cm unter die Oeffnung. Deshalb 25 cm ueber der Oeffnung und hoechstens 15 cm Pruefradius.
            foreach (SmokeSpawner s in go.GetComponentsInChildren<SmokeSpawner>(true))
            {
                s.transform.position = go.transform.TransformPoint(U(a.Smoke + new V3(0f, 0.25f, 0f)));
                s.m_testRadius = Math.Min(s.m_testRadius, 0.15f);
                smoke++;
            }
            if (roof != null) roof.position = go.transform.TransformPoint(new Vector3(0f, 1.0f, 0f));
            if (conn != null) conn.position = go.transform.TransformPoint(U(a.Anvil));

            var names = new List<string>();
            foreach (Transform t in top) names.Add(t.name);
            return "Effekte behalten: " + (names.Count > 0 ? string.Join(", ", names.ToArray()) : "keine") + " (" + fire.Count + " ins Feuer" +
                   (haveCenter ? "" : ", ohne Mitte") + ", " + smoke + " Rauch), " + removed + " Vorlagen-Objekte entfernt, " + stripped + " Optik-Teile in Effekten entfernt";
        }

        // Aufbau der Vorlage fuers Log: Name[Komponenten] bis Tiefe 3.
        static string Hierarchy(GameObject go)
        {
            var sb = new StringBuilder();
            Walk(go.transform, 0, sb);
            return sb.ToString();
        }

        static void Walk(Transform t, int depth, StringBuilder sb)
        {
            if (depth > 0) sb.Append(" | ").Append(new string('>', depth - 1)).Append(t.name);
            var comps = new List<string>();
            foreach (Component c in t.GetComponents<Component>())
                if (c != null && !(c is Transform)) comps.Add(c.GetType().Name);
            if (depth > 0 && comps.Count > 0) sb.Append('[').Append(string.Join(",", comps.ToArray())).Append(']');
            if (depth >= 3) { if (t.childCount > 0) sb.Append(" (+").Append(t.childCount).Append(')'); return; }
            foreach (Transform c in t) Walk(c, depth + 1, sb);
        }

        // ---------- Material ----------

        // Erstes Material mit der besten Wertung (MaterialRule): zuerst die Renderer von WearNTear.m_new, dann alle uebrigen;
        // Schnee-Renderer (m_snow*) nie. Jeder Kandidat kommt in "log".
        static Material PickTemplate(GameObject go, StringBuilder log, ref int visLayer)
        {
            WearNTear wnt = go.GetComponent<WearNTear>();
            var snow = new HashSet<Renderer>();
            var order = new List<MeshRenderer>();
            if (wnt != null)
            {
                if (wnt.m_snow != null) snow.Add(wnt.m_snow);
                if (wnt.m_snowWorn != null) snow.Add(wnt.m_snowWorn);
                if (wnt.m_snowBroken != null) snow.Add(wnt.m_snowBroken);
                if (wnt.m_new != null) order.AddRange(wnt.m_new.GetComponentsInChildren<MeshRenderer>(true));
            }
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true)) if (!order.Contains(r)) order.Add(r);
            Material best = null;
            int bestScore = 0;
            foreach (MeshRenderer r in order)
                foreach (Material mt in r.sharedMaterials)
                {
                    if (mt == null) continue;
                    string sh = mt.shader != null ? mt.shader.name : "";
                    int score = MaterialRule.Score(sh, mt.renderQueue, snow.Contains(r));
                    bool take = score > bestScore;
                    log.Append(' ').Append(r.name).Append('=').Append(sh).Append('/').Append(mt.renderQueue)
                       .Append(snow.Contains(r) ? "/Schnee" : "").Append(take ? "*" : "");
                    if (take) { best = mt; bestScore = score; visLayer = r.gameObject.layer; }
                }
            return best;
        }

        static Mesh ToMesh(string name, PartMesh pm)
        {
            int n = pm.Pos.Count;
            var pos = new List<Vector3>(n);
            var nrm = new List<Vector3>(n);
            var uv = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                pos.Add(ToV(pm.Pos[i]));
                nrm.Add(ToV(pm.Nrm[i]));
                uv.Add(new Vector2(pm.U[i], pm.V[i]));
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos);
            mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = pm.Subs.Count;
            for (int i = 0; i < pm.Subs.Count; i++) mesh.SetTriangles(pm.Subs[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        static bool IsMetal(int mat) { return mat == M.Iron || mat == M.Bronze || mat == M.Silver || mat == M.BlackMetal || mat == M.Flametal || mat == M.Scrap; }

        static float GlowOf(int mat)
        {
            return mat == M.Ember ? 1.6f : mat == M.Azure ? 1.2f : mat == M.Flametal ? 1.1f : mat == M.Crystal ? 0.5f : 0f;
        }

        // Kopie der Vorlage ohne deren Texturen; bis die eigenen fertig sind, traegt sie die Grundfarbe.
        static Material MaterialFor(int mat, Material template)
        {
            Material m;
            if (materials.TryGetValue(mat, out m)) return m;
            m = new Material(template);
            m.name = "senf_greatforge_" + Surfaces.Name(mat);
            foreach (string p in m.GetTexturePropertyNames())
            {
                string l = p.ToLowerInvariant();
                if (p == "_MainTex") { m.SetTexture(p, null); continue; }
                foreach (string d in DropTex)
                    if (l.Contains(d)) { m.SetTexture(p, null); break; }
            }
            foreach (string k in DropKeywords) m.DisableKeyword(k);
            V3 b = Surfaces.Base(mat);
            if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(b.X, b.Y, b.Z));
            bool metal = IsMetal(mat);
            float gloss = metal ? 0.45f : mat == M.Crystal ? 0.7f : mat == M.Marble ? 0.35f : mat == M.Leather ? 0.2f : 0.1f;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal ? 0.6f : 0f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            if (m.HasProperty("_EmissionColor"))
            {
                float glow = GlowOf(mat);
                if (glow > 0f)
                {
                    m.SetColor("_EmissionColor", new Color(b.X, b.Y, b.Z) * glow);
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else m.SetColor("_EmissionColor", Color.black);
            }
            materials[mat] = m;
            return m;
        }

        // ---------- Texturen im Hintergrund ----------

        sealed class Baked { public int Mat, N; public Color32[] Color, Normal; }

        static readonly object bakeLock = new object();
        static readonly Queue<Baked> baked = new Queue<Baked>();
        static int bakeLeft;
        static string bakeError;
        static float bakeStart;
        static long bakeMs;

        static void StartBake(List<int> mats)
        {
            bool withNormal = GreatForgePlugin.NormalMaps;
            bakeLeft += mats.Count;
            bakeStart = Time.realtimeSinceStartup;
            var list = new List<int>(mats);
            var th = new Thread(delegate ()
            {
                var w = System.Diagnostics.Stopwatch.StartNew();
                foreach (int mat in list)
                {
                    try
                    {
                        int n = Surfaces.SizeOf(mat);
                        byte[] rgb, nrm;
                        Surfaces.Bake(mat, out rgb, out nrm);
                        var item = new Baked { Mat = mat, N = n, Color = ToPixels(rgb), Normal = withNormal ? ToPixels(nrm) : null };
                        lock (bakeLock) baked.Enqueue(item);
                    }
                    catch (Exception e)
                    {
                        lock (bakeLock) { bakeError = Surfaces.Name(mat) + ": " + e.Message; baked.Enqueue(new Baked { Mat = mat }); }
                    }
                }
                lock (bakeLock) bakeMs = w.ElapsedMilliseconds;
            });
            th.IsBackground = true;
            th.Priority = System.Threading.ThreadPriority.BelowNormal;
            th.Name = "GreatForge textures";
            th.Start();
        }

        static Color32[] ToPixels(byte[] rgb)
        {
            var px = new Color32[rgb.Length / 3];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(rgb[i * 3], rgb[i * 3 + 1], rgb[i * 3 + 2], 255);
            return px;
        }

        // Aus dem Plugin-Update (nur mit Grafik): hoechstens ein fertiges Material je Bild einsetzen.
        public static void Tick()
        {
            if (bakeLeft <= 0) return;
            Baked b = null;
            string err = null;
            lock (bakeLock)
            {
                if (baked.Count > 0) b = baked.Dequeue();
                err = bakeError;
                bakeError = null;
            }
            if (err != null) GreatForgePlugin.Log.LogWarning("Textur der Great Forge nicht gebacken (" + err + "); das Material behaelt die Grundfarbe.");
            if (b == null) return;
            bakeLeft--;
            Material m;
            if (b.Color != null && materials.TryGetValue(b.Mat, out m) && m != null)
            {
                Texture2D color = Create(b.N, b.Color, false, "senf_greatforge_" + Surfaces.Name(b.Mat));
                if (m.HasProperty("_MainTex"))
                {
                    m.SetTexture("_MainTex", color);
                    m.SetTextureScale("_MainTex", Vector2.one);
                    m.SetTextureOffset("_MainTex", Vector2.zero);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                }
                if (b.Normal != null && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", Create(b.N, b.Normal, true, "senf_greatforge_" + Surfaces.Name(b.Mat) + "_n"));
                    m.SetTextureScale("_BumpMap", Vector2.one);
                    m.SetTextureOffset("_BumpMap", Vector2.zero);
                    if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 1f);
                    m.EnableKeyword("_NORMALMAP");
                }
            }
            if (bakeLeft == 0)
            {
                long ms;
                lock (bakeLock) ms = bakeMs;
                GreatForgePlugin.Log.LogInfo("Texturen der Great Forge fertig: " + materials.Count + " Materialien, im Hintergrund gerechnet in " + ms +
                    " ms, eingesetzt nach " + (Time.realtimeSinceStartup - bakeStart).ToString("F1") + " s.");
            }
        }

        static Texture2D Create(int n, Color32[] px, bool linear, string name)
        {
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true, linear);
            t.name = name;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        // ---------- Icon ----------

        static Sprite icon;
        static bool iconTried;

        // Icon aus PoVIconForge (eingebettet als "icons.greatforge.png"); null, wenn es fehlt.
        public static Sprite Icon()
        {
            if (iconTried) return icon;
            iconTried = true;
            try
            {
                using (System.IO.Stream st = typeof(GreatForgePlugin).Assembly.GetManifestResourceStream("icons.greatforge.png"))
                {
                    if (st == null) return null;
                    var bytes = new byte[st.Length];
                    int read = 0;
                    while (read < bytes.Length) { int n = st.Read(bytes, read, bytes.Length - read); if (n <= 0) break; read += n; }
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    // byte[]-Fassung per Reflection: die Span-Ueberladung kann csc 5 nicht aufloesen
                    MethodInfo load = typeof(ImageConversion).GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
                    if (load == null || !(bool)load.Invoke(null, new object[] { tex, bytes, false }))
                    {
                        GreatForgePlugin.Log.LogWarning("Icon der Great Forge nicht lesbar.");
                        return null;
                    }
                    tex.name = "senf_greatforge_icon";
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    icon = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    icon.name = tex.name;
                }
            }
            catch (Exception e) { GreatForgePlugin.Log.LogWarning("Icon der Great Forge nicht geladen: " + e.Message); }
            return icon;
        }
    }
}
