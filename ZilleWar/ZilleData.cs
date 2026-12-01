using System.Text.Json;
using System.Text.Json.Serialization;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

namespace ZilleWar;

/// <summary>Tile spec exported by tools/mapgen/export_tiles.py.</summary>
internal sealed class TileSpec
{
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("type")] public string Type { get; set; }          // Land | Sea
    [JsonPropertyName("region")] public string Region { get; set; }      // zille | rizia | sea
    [JsonPropertyName("neighbors")] public List<string> Neighbors { get; set; } = new();
    [JsonPropertyName("shore")] public bool Shore { get; set; }
    [JsonPropertyName("border")] public bool Border { get; set; }
    [JsonPropertyName("mountain")] public bool Mountain { get; set; }
    [JsonPropertyName("fort")] public bool Fort { get; set; }
    [JsonPropertyName("town")] public string Town { get; set; }
    [JsonPropertyName("defence")] public string Defence { get; set; }
    [JsonPropertyName("quad_center_uv")] public float[] QuadCenterUv { get; set; }
    [JsonPropertyName("quad_size_uv")] public float[] QuadSizeUv { get; set; }
    [JsonPropertyName("centroid_uv")] public float[] CentroidUv { get; set; }
}

internal sealed class TownSpec
{
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("side")] public string Side { get; set; }          // zille | rizia
    [JsonPropertyName("role")] public string Role { get; set; }          // city | town | fort
    [JsonPropertyName("capital")] public bool Capital { get; set; }
    [JsonPropertyName("tile")] public string Tile { get; set; }
}

internal sealed class TileFile
{
    [JsonPropertyName("version")] public int Version { get; set; }
    [JsonPropertyName("towns")] public List<TownSpec> Towns { get; set; } = new();
    [JsonPropertyName("tiles")] public List<TileSpec> Tiles { get; set; } = new();
}

/// <summary>Loads the Zille map textures and tile data from UserData/ZilleWar/map.</summary>
internal static class ZilleData
{
    public static string Dir => Path.Combine(MelonEnvironment.UserDataDirectory, "ZilleWar", "map");

    public static List<TileSpec> Tiles { get; private set; }
    public static List<TownSpec> Towns { get; private set; }
    public static Dictionary<string, TileSpec> ByName { get; private set; }

    private static Texture2D[] _panels;
    private static readonly Dictionary<string, Texture2D> _tileTextures = new();

    public static bool LoadSpec()
    {
        string path = Path.Combine(Dir, "zille_tiles.json");
        if (!File.Exists(path))
        {
            Core.Log.Error($"Missing {path}");
            return false;
        }

        TileFile f = JsonSerializer.Deserialize<TileFile>(File.ReadAllText(path));
        Tiles = f.Tiles;
        Towns = f.Towns;
        ByName = Tiles.ToDictionary(t => t.Name);
        Core.Log.Msg($"Loaded {Tiles.Count} Zille tiles ({Tiles.Count(t => t.Mountain)} mountain), {Towns.Count} towns.");
        return true;
    }

    // ---- tile-set migration: a save names the tiles of the map it was made on. Set 1: the first release (107 large tiles, the
    // variable unset). Set 2: an unreleased build of 2026-11-28 (253 small tiles). Set 3: the Pales-count map (99 land, 35 sea).
    public const int TileSet = 3;
    public const string VarTileSet = "ZilleWar.State_TileSet";
    /// <summary>The phase snapshot in the save was taken on the old tiles: the next phase must be set up fresh from the saved front.</summary>
    public const string VarSnapshotStale = "ZilleWar.State_SnapshotStale";

    public static void RegisterVariables()
    {
        SuzerainModdingKit.Variables.Register(VarTileSet);
        SuzerainModdingKit.Variables.Register(VarSnapshotStale);
    }

    public static bool SnapshotStale => SuzerainModdingKit.Variables.GetBool(VarSnapshotStale);

    /// <summary>
    /// Once per game: a save made on an older map stores its front ("P:...|E:...") in that map's tile names. Each new tile
    /// takes the side its old tile (the one under most of it) was on, and the saved map snapshot is set aside.
    /// </summary>
    public static void MigrateTileSet()
    {
        int from = SuzerainModdingKit.Variables.GetInt(VarTileSet);
        if (from == TileSet || Tiles == null)
        {
            return;
        }

        SuzerainModdingKit.Variables.Set(VarTileSet, TileSet);
        if (!SuzerainModdingKit.Variables.GetBool(AnDeclaration.VarDeclared))
        {
            return;
        }

        string path = Path.Combine(Dir, from == 2 ? "tiles_v2_map.json" : "tiles_v1_map.json");
        if (!File.Exists(path))
        {
            Core.Log.Warning($"Old-map save but no {path}: the saved front is cleared.");
            return;
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
            var newToOld = doc.RootElement.GetProperty("new_to_old").EnumerateObject()
                .Where(p => p.Value.ValueKind == JsonValueKind.String).ToDictionary(p => p.Name, p => p.Value.GetString());
            foreach (string v in new[] { ZilleCampaign.VarOwners, ZilleCampaign.VarOwnersAtStart })
            {
                string before = ZilleCampaign.Str(v);
                string after = MigrateOwners(before, newToOld);
                SuzerainModdingKit.Variables.Set(v, after);
                Core.Log.Msg($"Tile-set migration {v}: '{before}' -> '{after}'");
            }

            SuzerainModdingKit.Variables.Set(VarSnapshotStale, true);
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Tile-set migration failed: {ex}");
        }
    }

    /// <summary>"P:old zille tiles we hold|E:old rizian tiles Wehlen holds" in old names -> the same in new names.</summary>
    internal static string MigrateOwners(string s, Dictionary<string, string> newToOld)
    {
        if (string.IsNullOrEmpty(s))
        {
            return string.Empty;
        }

        var oldP = new HashSet<string>();
        var oldE = new HashSet<string>();
        foreach (string part in s.Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] kv = part.Split(':');
            if (kv.Length == 2)
            {
                (kv[0] == "P" ? oldP : oldE).UnionWith(kv[1].Split(',', StringSplitOptions.RemoveEmptyEntries));
            }
        }

        var p = Tiles.Where(t => t.Type == "Land" && t.Region == "zille" && newToOld.TryGetValue(t.Name, out string o) && oldP.Contains(o)).Select(t => t.Name);
        var e = Tiles.Where(t => t.Type == "Land" && t.Region == "rizia" && newToOld.TryGetValue(t.Name, out string o) && oldE.Contains(o)).Select(t => t.Name);
        return $"P:{string.Join(",", p)}|E:{string.Join(",", e)}";
    }

    /// <summary>Six 4096² panels, top-left to bottom-right (same order as Pales Map_01..06).</summary>
    public static Texture2D[] Panels
    {
        get
        {
            // Kept only once all six loaded (a failed load must not leave holes for the next war map), reloaded if one is gone.
            if (_panels == null || _panels.Any(p => p == null))
            {
                var panels = new Texture2D[6];
                for (int i = 0; i < 6; i++)
                {
                    // Uncompressed RGBA32 with mipmaps is ~85 MB a panel. Compressed to DXT5 (alpha kept) on the CPU copy, then
                    // uploaded and the CPU copy dropped: ~21 MB a panel, as the vanilla map's own compressed panels.
                    Texture2D t = LoadTexture(Path.Combine(Dir, $"map_0{i + 1}.png"), mipmaps: true, readable: true);
                    try
                    {
                        t.Compress(false);
                    }
                    catch (Exception ex)
                    {
                        Core.Log.Warning($"Map panel {i + 1} stays uncompressed: {ex.Message}");
                    }

                    t.Apply(false, true);
                    t.name = $"T_Map_Zille_0{i + 1}";
                    panels[i] = t;
                }

                _panels = panels;
                Core.Log.Msg($"Zille map panels loaded ({panels[0].format}).");
            }

            return _panels;
        }
    }

    /// <summary>
    /// Once the war is over the Zille war map never opens again: free the panels (they are kept loaded across scenes until then).
    /// A save loaded from before the end reloads them through Panels on the next war map.
    /// </summary>
    public static void ReleasePanelsIfDone()
    {
        if (_panels == null || !SuzerainModdingKit.Variables.GetBool(WarFlags.Over) || SuzerainModdingKit.Variables.GetBool(WarFlags.Active))
        {
            return;
        }

        foreach (Texture2D t in _panels)
        {
            if (t != null)
            {
                UnityEngine.Object.Destroy(t);
            }
        }

        _panels = null;
        Core.Log.Msg("Zille war is over: map panels released.");
    }

    public static Texture2D TileTexture(string name)
    {
        if (!_tileTextures.TryGetValue(name, out Texture2D tex) || tex == null)
        {
            // Tile masks must stay CPU-readable: hover/picking samples their alpha.
            tex = LoadTexture(Path.Combine(Dir, "tiles", $"{name}.png"), mipmaps: false, readable: true);
            tex.name = $"ZilleTile_{name}";
            _tileTextures[name] = tex;
        }

        return tex;
    }

    private static Texture2D LoadTexture(string path, bool mipmaps, bool readable)
    {
        byte[] bytes = File.ReadAllBytes(path);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        if (!ImageConversion.LoadImage(tex, bytes, !readable))
        {
            Core.Log.Error($"Failed to decode {path}");
        }

        tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return tex;
    }
}
