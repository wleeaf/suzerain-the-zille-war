using System.Text.Json;
using HarmonyLib;
using Il2Cpp;
using SuzerainModdingKit;
using UnityEngine;

namespace ZilleWar;

/// <summary>
/// The national map follows the war, the way vanilla's own map follows the Pales war ("Pales divided").
/// - A divided-Zille layer: while the war has been declared and Rizia holds part of Zille without having liberated all of
///   it, the part Rizia holds is painted into Brenas (or the Crown's colours, per the Turn 7 administration choice), the
///   rest stays Wehzek, and an orange Wehzek band runs along the front. It is built at runtime from the vanilla Zille layer
///   art and a tile index map (art/build/strategic), and redrawn whenever the front moves. Full liberation is vanilla's
///   own MapChange_Zille (run by LateState).
/// - Map statuses: Rizian cities held by Wehlen get vanilla's "Under Occupation" badge; the Zille event token shows a
///   "Front Line" badge during the fighting and a "Divided Territory" badge after a ceasefire or defeat that leaves Rizia
///   part of it; Zille city's own token appears (under military administration) once it is in Rizian hands.
/// - The Kreleck isles: Rotsla and Wals, Wehzek on the vanilla map (filled with Wehlen's orange), are painted Rizian once the
///   Treaty of Kreleck returns them (both, or Wals alone), in the colours of whichever vanilla Zille layer is shown (Brenas
///   green, or the Crown's own). The art is art/build/strategic's zille_isles_*.png, in the Zille layer's texture space.
/// </summary>
internal static class StrategicMap
{
    private const string LayerObjectName = "MapLayer Zille Divided (ZilleWar)";
    private const string LayerMaterialName = "ZilleWar Divided Layer";
    private const string BadgeFront = "ZilleWar_Zille_FrontLine";
    private const string BadgeDivided = "ZilleWar_Zille_Divided";
    private const string Occupied = "Rizia_City_UnderOccupation";
    private const string VarBadges = "ZilleWar.Map_Badges";      // badges currently applied, "token:status;..."

    private static readonly (string town, string token)[] RizianCities =
    {
        ("Mave Nortus", "Rizia_City_MaveNortus"), ("Jales", "Rizia_City_Jales"),
    };

    private static Texture2D _brenas, _ownState, _index, _composed;
    private const string IslesObjectName = "MapLayer Kreleck Isles (ZilleWar)";
    private const string IslesMaterialName = "ZilleWar Isles Layer";
    private static Texture2D _isles;
    private static string _islesKey;
    private static string[] _zilleTiles;
    private static string _composedKey;

    public static void Register()
    {
        Variables.Register(VarBadges);
    }

    // ------------------------------------------------------------------ the divided layer

    /// <summary>Held Zille tiles, or null when the map should show vanilla Zille (no war, or fully liberated).</summary>
    private static HashSet<string> HeldZilleTiles()
    {
        if (!Variables.GetBool(WarFlags.Declared) || ZilleCampaign.Liberated || Variables.GetBool("RiziaDLC.ZilleReturn_Success"))
        {
            return null;
        }

        var held = ZilleCampaign.CurrentOwners().Where(kv => kv.Value && ZilleData.ByName.TryGetValue(kv.Key, out TileSpec t) && t.Region == "zille")
            .Select(kv => kv.Key).ToHashSet();
        return held.Count == 0 ? null : held;
    }

    internal static void ApplyLayer(MapLayerManager mgr)
    {
        if (mgr?.mapLayers == null || !SuzerainModdingKit.GameState.IsCurrentStoryPack(SuzerainModdingKit.VanillaData.SuzerainStoryPackInfo.Rizia))
        {
            return;
        }

        try
        {
            ApplyIsles(mgr);
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Kreleck isles layer failed: {ex.Message}");
        }

        MapLayer template = null;
        MapLayer ours = null;
        foreach (MapLayer l in mgr.mapLayers)
        {
            if (l != null && l.mapLayerNameInDatabase == "MapLayer_Zille_Brenas")
            {
                template = l;
            }
        }

        Transform parent = template != null ? template.transform.parent : null;
        Transform existing = parent != null ? parent.Find(LayerObjectName) : null;
        if (existing != null)
        {
            ours = existing.GetComponent<MapLayer>();
        }

        HashSet<string> held = HeldZilleTiles();
        if (held == null)
        {
            ours?.SetMapLayerState(false);
            return;
        }

        if (template == null || !LoadArt())
        {
            return;
        }

        if (ours == null)
        {
            GameObject clone = UnityEngine.Object.Instantiate(template.gameObject, parent);
            clone.name = LayerObjectName;
            ours = clone.GetComponent<MapLayer>();
            ours.mapLayerNameInDatabase = "MapLayer_Zille_Divided";
            // a hair above the vanilla layers so it is drawn over the base map like them
            clone.transform.localPosition += new Vector3(0, 0, -0.00002f);
        }

        bool crown = Variables.GetString(EarlyT7.VarZilleAdmin) == "imperii";
        string key = (crown ? "C:" : "B:") + string.Join(",", held.OrderBy(x => x, StringComparer.Ordinal));
        Texture2D replaced = null;
        if (_composed == null || _composedKey != key)
        {
            replaced = _composed;
            _composed = Compose(crown ? _ownState : _brenas, held);
            _composedKey = key;
            Core.Log.Msg($"Divided Zille map layer drawn: {held.Count} of {_zilleTiles.Length} Zille districts in Rizian hands.");
        }

        // Called on every story step: give each renderer our own material once and reuse it, instead of a new copy each time.
        foreach (Renderer r in ours.modelContainer.GetComponentsInChildren<Renderer>(true))
        {
            Material cur = r.sharedMaterial;
            if (cur == null)
            {
                continue;
            }

            if (cur.name == LayerMaterialName)
            {
                cur.SetTexture("_Diffuse", _composed);
                continue;
            }

            var mat = new Material(cur) { name = LayerMaterialName };
            mat.SetTexture("_Diffuse", _composed);
            r.sharedMaterial = mat;
        }

        if (replaced != null)
        {
            UnityEngine.Object.Destroy(replaced);     // the old front's texture, no longer drawn anywhere
        }

        ours.SetMapLayerState(true);
    }

    /// <summary>Which isles the Treaty of Kreleck returned: 0 none, 1 Wals, 2 Rotsla and Wals.</summary>
    private static int IslesReturned() =>
        !Variables.GetBool(ZilleTreaty.VarSigned) ? 0
        : Variables.GetBool(ZilleTreaty.Term("Isles")) ? 2
        : Variables.GetBool(ZilleTreaty.Term("IslesWals")) ? 1 : 0;

    private static void ApplyIsles(MapLayerManager mgr)
    {
        int returned = IslesReturned();
        // the colours of the Zille layer vanilla shows (MapChange_Zille: Brenas, or the Crown's own administration)
        bool crown = Variables.GetBool("RiziaDLC.MapLayer_Zille_OwnState") ||
                     (!Variables.GetBool("RiziaDLC.MapLayer_Zille_Brenas") && Variables.GetString(EarlyT7.VarZilleAdmin) == "imperii");
        // the national map: drawn in the Zille layer's own texture space
        IslesLayer(mgr, "MapLayer_Zille_Brenas", IslesObjectName, returned, crown ? "zille_isles_ownstate.png" : "zille_isles_brenas.png",
            "zille_isles_index.png", (crown ? "C" : "B") + returned, ref _isles, ref _islesKey, 0);
        // the world map: vanilla's world Zille layer is a small texture and the isles lie just west of it, so they have their
        // own texture with the content shifted WorldShift px right, and the clone moves back by as much
        IslesLayer(mgr, "MapLayer_World_Zille_Rizia", WorldIslesObjectName, returned, "world_isles.png", "world_isles_index.png",
            "W" + returned, ref _worldIsles, ref _worldIslesKey, WorldShift);
    }

    private const string WorldIslesObjectName = "MapLayer World Kreleck Isles (ZilleWar)";
    private const int WorldShift = 64;     // tools/mapgen/world_isles.py SHIFT
    private static Texture2D _worldIsles;
    private static string _worldIslesKey;

    private static void IslesLayer(MapLayerManager mgr, string templateName, string objectName, int returned, string artFile,
        string indexFile, string key, ref Texture2D tex, ref string texKey, int shiftPx)
    {
        MapLayer template = null;
        foreach (MapLayer l in mgr.mapLayers)
        {
            if (l != null && l.mapLayerNameInDatabase == templateName)
            {
                template = l;
            }
        }

        Transform parent = template != null ? template.transform.parent : null;
        Transform existing = parent != null ? parent.Find(objectName) : null;
        MapLayer ours = existing != null ? existing.GetComponent<MapLayer>() : null;
        if (returned == 0 || template == null)
        {
            ours?.SetMapLayerState(false);
            return;
        }

        if (tex == null || texKey != key)
        {
            string dir = Path.Combine(ZilleData.Dir, "strategic");
            Texture2D Load(string file)
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                ImageConversion.LoadImage(t, File.ReadAllBytes(Path.Combine(dir, file)), false);
                return t;
            }

            Texture2D art = Load(artFile);
            Texture2D index = Load(indexFile);
            if (returned == 1)
            {
                // Wals alone: Rotsla's pixels (index 1) go
                Color32[] px = art.GetPixels32(), ix = index.GetPixels32();
                for (int p = 0; p < px.Length; p++)
                {
                    if (ix[p].r == 1)
                    {
                        px[p] = new Color32(0, 0, 0, 0);
                    }
                }

                art.SetPixels32(px);
                art.Apply();
            }

            UnityEngine.Object.Destroy(index);
            if (tex != null)
            {
                UnityEngine.Object.Destroy(tex);
            }

            tex = art;
            texKey = key;
            Core.Log.Msg($"Kreleck isles drawn on '{templateName}': {(returned == 2 ? "Rotsla and Wals" : "Wals")} Rizian.");
        }

        if (ours == null)
        {
            GameObject clone = UnityEngine.Object.Instantiate(template.gameObject, parent);
            clone.name = objectName;
            ours = clone.GetComponent<MapLayer>();
            ours.mapLayerNameInDatabase = templateName + "_KreleckIsles";
            // above the vanilla layers (and the divided one)
            clone.transform.localPosition += new Vector3(0, 0, -0.00004f);
            if (shiftPx != 0)
            {
                ShiftAlongU(clone, template.gameObject, -shiftPx / 256f);
            }
        }

        foreach (Renderer r in ours.modelContainer.GetComponentsInChildren<Renderer>(true))
        {
            Material cur = r.sharedMaterial;
            if (cur == null)
            {
                continue;
            }

            string matName = IslesMaterialName + " " + templateName;
            if (cur.name == matName)
            {
                cur.SetTexture("_Diffuse", tex);
                continue;
            }

            var mat = new Material(cur) { name = matName };
            mat.SetTexture("_Diffuse", tex);
            r.sharedMaterial = mat;
        }

        ours.SetMapLayerState(true);
    }

    /// <summary>
    /// Moves a layer clone by <paramref name="fraction"/> of its texture's width along the texture's u axis, in world space: read
    /// from the mesh's UVs when the mesh can be read, else along the renderer's world x (the maps lie flat, u to the east).
    /// </summary>
    private static void ShiftAlongU(GameObject clone, GameObject template, float fraction)
    {
        MeshFilter mf = clone.GetComponentInChildren<MeshFilter>(true);
        Vector3 du = Vector3.zero;
        string how = "mesh UVs";
        try
        {
            Mesh mesh = mf != null ? mf.sharedMesh : null;
            if (mesh != null && mesh.isReadable)
            {
                Vector2[] uv = mesh.uv;
                Vector3[] v = mesh.vertices;
                for (int i = 0; i < v.Length && du == Vector3.zero; i++)
                {
                    for (int j = 0; j < v.Length; j++)
                    {
                        float dU = uv[j].x - uv[i].x;
                        if (Mathf.Abs(dU) > 0.5f && Mathf.Abs(uv[j].y - uv[i].y) < 0.001f)
                        {
                            du = mf.transform.TransformVector((v[j] - v[i]) / dU);
                            break;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Isles layer: mesh UVs unreadable ({ex.Message}); shifting along world x.");
        }

        if (du == Vector3.zero && mf != null && mf.sharedMesh != null)
        {
            // the mesh's own bounds can be read even when its vertices cannot: its local x span, in world space
            du = mf.transform.TransformVector(new Vector3(mf.sharedMesh.bounds.size.x, 0f, 0f));
            how = "mesh bounds";
        }

        if (du == Vector3.zero)
        {
            // the vanilla layer (shown when this one is needed) has live bounds; the clone may not be enabled yet
            Renderer r = template.GetComponentInChildren<Renderer>(true);
            du = new Vector3(r != null ? r.bounds.size.x : 0f, 0f, 0f);
            how = "layer bounds";
        }

        clone.transform.position += du * fraction;
        Core.Log.Msg($"Isles layer '{clone.name}' moved by {du * fraction} (texture width {du.magnitude:0.#####}, from the {how}).");
    }

    private static bool LoadArt()
    {
        if (_brenas != null && _index != null && _ownState != null && _zilleTiles != null)
        {
            return true;
        }

        try
        {
            string dir = Path.Combine(ZilleData.Dir, "strategic");
            Texture2D Load(string file)
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                ImageConversion.LoadImage(t, File.ReadAllBytes(Path.Combine(dir, file)), false);
                return t;
            }

            _brenas = Load("zille_brenas.png");
            _ownState = Load("zille_ownstate.png");
            _index = Load("zille_tile_index.png");
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "zille_tile_index.json")));
            _zilleTiles = doc.RootElement.GetProperty("tiles").EnumerateArray().Select(e => e.GetString()).ToArray();
            return true;
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Divided Zille map art could not be loaded: {ex.Message}");
            return false;
        }
    }

    /// <summary>The layer art with the Wehzek-held districts cut out and an orange Wehzek band along the new front.</summary>
    private static Texture2D Compose(Texture2D art, HashSet<string> held)
    {
        int w = art.width, h = art.height;
        Color32[] src = art.GetPixels32();
        Color32[] idx = _index.GetPixels32();
        var heldIndex = new bool[256];
        for (int i = 0; i < _zilleTiles.Length; i++)
        {
            heldIndex[i + 1] = held.Contains(_zilleTiles[i]);
        }

        var outPx = new Color32[src.Length];
        var keepZille = new bool[src.Length];     // Rizian-held Zille pixels
        var wehzek = new bool[src.Length];        // Wehzek-held Zille pixels
        for (int p = 0; p < src.Length; p++)
        {
            int k = idx[p].r;
            if (k == 0)
            {
                outPx[p] = src[p];
            }
            else if (heldIndex[k])
            {
                outPx[p] = src[p];
                keepZille[p] = true;
            }
            else
            {
                outPx[p] = new Color32(0, 0, 0, 0);
                wehzek[p] = src[p].a > 0;
            }
        }

        // Wehzek border band: Wehzek pixels within R of a Rizian-held Zille pixel (separable box dilation).
        const int R = 7;
        bool[] near = Dilate(keepZille, w, h, R);
        var band = new Color32(242, 132, 52, 255);
        for (int p = 0; p < src.Length; p++)
        {
            if (wehzek[p] && near[p])
            {
                outPx[p] = band;
            }
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(outPx);
        tex.Apply(false, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private static bool[] Dilate(bool[] m, int w, int h, int r)
    {
        var tmp = new bool[m.Length];
        for (int y = 0; y < h; y++)
        {
            int row = y * w, last = -100000;
            for (int x = 0; x < w; x++)
            {
                if (m[row + x])
                {
                    last = x;
                }

                tmp[row + x] = x - last <= r;
            }

            last = 100000;
            for (int x = w - 1; x >= 0; x--)
            {
                if (m[row + x])
                {
                    last = x;
                }

                tmp[row + x] |= last - x <= r;
            }
        }

        var outM = new bool[m.Length];
        for (int x = 0; x < w; x++)
        {
            int last = -100000;
            for (int y = 0; y < h; y++)
            {
                if (tmp[y * w + x])
                {
                    last = y;
                }

                outM[y * w + x] = y - last <= r;
            }

            last = 100000;
            for (int y = h - 1; y >= 0; y--)
            {
                if (tmp[y * w + x])
                {
                    last = y;
                }

                outM[y * w + x] |= last - y <= r;
            }
        }

        return outM;
    }

    // ------------------------------------------------------------------ map statuses

    private static void EnsureBadges()
    {
        AddBadge(BadgeFront, "Front Line", "Rizian and Wehzek troops trade fire across the region. Every offensive redraws the " +
                                           "line and puts towns under a new flag.", "RedNegative");
        AddBadge(BadgeDivided, "Divided Territory",
            "An uneasy line of contact splits the region, watched by Alliance observers. Rizia administers the districts it took, " +
            "while Wehlen keeps its grip on the rest.", "OrangeMild");
    }

    private static void AddBadge(string name, string title, string subtitle, string color)
    {
        TokenStatusEffectData template = null;
        foreach (TokenStatusEffectData d in EntityDataManager.tokenStatusEffectsData)
        {
            if (d?.NameInDatabase == name)
            {
                return;
            }

            if (d?.NameInDatabase == Occupied)
            {
                template = d;
            }
        }

        if (template == null)
        {
            return;
        }

        var data = new TokenStatusEffectData
        {
            Id = $"0x5A12{StableHash.Of(name):X8}",
            NameInDatabase = name,
            Path = "Rizia/Tokens/Token Status Effects/Military",
            AppBundleProperties = template.AppBundleProperties,
            TagsProperties = template.TagsProperties,
            TokenStatusEffectProperties = new TokenStatusEffectProperties
            {
                Title = title,
                Subtitle = subtitle,
                ImagePath = template.TokenStatusEffectProperties.ImagePath,
                ImageColorString = color,
                ProgressPercentage = -1,
                StartingTurn = -1,
                EndingTurn = -1,
                CodexEntryTitle = string.Empty,
                OnAddStatusEffectInstruction = string.Empty,
                OnRemoveStatusEffectInstruction = string.Empty,
                OnProgressCompletedInstruction = string.Empty,
            },
        };
        ZilleOperation.AddByName(EntityDataManager.tokenStatusEffectsData, data, d => d.NameInDatabase);
        ZilleOperation.AddByName(EntityDataManager.TokenStatusEffectsData, data, d => d.NameInDatabase);
    }

    private static void Lua(string code)
    {
        try
        {
            Il2CppPixelCrushers.DialogueSystem.Lua.Run(code);
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Map status '{code}' failed: {ex.Message}");
        }
    }

    /// <summary>Called every story step: bring the map's badges and tokens in line with the war.</summary>
    public static void OnStep()
    {
        if (!Variables.GetBool(WarFlags.Declared))
        {
            return;
        }

        try
        {
            ApplyLayer(Managers.Instance?.mapLayerManager);    // the front may have moved since the map was set up
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Divided Zille layer failed: {ex.Message}");
        }

        EnsureBadges();
        var want = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, bool> owners = ZilleCampaign.CurrentOwners();
        bool liberated = ZilleCampaign.Liberated || Variables.GetBool("RiziaDLC.ZilleReturn_Success");

        foreach ((string town, string token) in RizianCities)
        {
            TownSpec t = ZilleData.Towns.FirstOrDefault(x => x.Name == town);
            if (t?.Tile != null && owners.TryGetValue(t.Tile, out bool ours) && !ours)
            {
                want.Add($"{token}:{Occupied}");
            }
        }

        if (!liberated && HeldZilleTiles() != null)
        {
            want.Add($"Rizia_Event_Zille:{(WarFlow.AtWar ? BadgeFront : BadgeDivided)}");
        }
        else if (!liberated && WarFlow.AtWar)
        {
            want.Add($"Rizia_Event_Zille:{BadgeFront}");
        }

        string saved = Variables.GetString(VarBadges);
        var have = new HashSet<string>((string.IsNullOrEmpty(saved) || saved == "nil" ? string.Empty : saved)
            .Split(';', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
        foreach (string b in have.Except(want))
        {
            string[] p = b.Split(':');
            Lua($"RemoveTokenStatusImmediately(\"{p[0]}\", \"{p[1]}\")");
        }

        foreach (string b in want.Except(have))
        {
            string[] p = b.Split(':');
            Lua($"AddTokenStatusImmediately(\"{p[0]}\", \"{p[1]}\")");
        }

        Variables.Set(VarBadges, string.Join(";", want));

        // Zille city's own token, once it is Rizian and the region isn't fully returned: under military administration until the
        // post-war Civil Administration decree (WarDecreesPostWar) hands it to civil servants.
        bool cityHeld = Variables.GetBool(WarFlags.ZilleCityHeld);
        if (!liberated)
        {
            string admin = Variables.GetBool("ZilleWar.Decree_CivilAdmin") ? "Civil Administration" : "Military Administration";
            Lua(cityHeld ? $"EnableToken(\"Rizia_City_Zille\"); UpdateCitySubtitle(\"Rizia_City_Zille\", \"{admin}\")"
                         : "DisableToken(\"Rizia_City_Zille\")");
        }
    }
}

/// <summary>The map's layers are set up when the national map loads and when the story moves on: draw ours alongside.</summary>
[HarmonyPatch(typeof(MapLayerManager), nameof(MapLayerManager.Setup))]
internal static class Patch_MapLayers
{
    private static void Postfix(MapLayerManager __instance)
    {
        try
        {
            StrategicMap.ApplyLayer(__instance);
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Divided Zille layer failed: {ex.Message}");
        }
    }
}
