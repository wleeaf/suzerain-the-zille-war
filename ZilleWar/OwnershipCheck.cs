using HarmonyLib;
using Il2Cpp;

namespace ZilleWar;

/// <summary>
/// Makes each operation open on the front where the last one ended. After the war table has built its
/// tiles, every land tile is compared with the campaign's saved ownership; any tile the engine set up
/// differently (for example back to its pre-war owner) is handed to its rightful side before the units
/// are placed.
/// </summary>
[HarmonyPatch(typeof(WarTileManager), nameof(WarTileManager.SetupReinforcementTiles))]
internal static class OwnershipCheck
{
    private static IntPtr _checkedFragment = IntPtr.Zero;
    private static IntPtr _reportedSkip = IntPtr.Zero;

    /// <summary>Called when a war fragment is set up, so the next map build is checked again.</summary>
    public static void Reset() => _checkedFragment = IntPtr.Zero;

    private static void Postfix(WarTileManager __instance)
    {
        try
        {
            WarFlowManager flow = Managers.Instance?.WarFlowManager;
            WarFragmentData onTable = Patch_WarFlowManager_SetupWarFragment.OnTable(flow);
            if (flow == null || !ZilleOperation.IsOurFragment(onTable) || __instance?.allTiles == null)
            {
                if (onTable != null && ZilleOperation.IsOurFragment(onTable) && onTable.Pointer != _reportedSkip)
                {
                    _reportedSkip = onTable.Pointer;
                    Core.Log.Warning($"Ownership check skipped: flow={(flow != null)} tiles={(__instance?.allTiles != null)}.");
                }

                return;
            }

            // The game also calls SetupReinforcementTiles whenever a tile changes hands during play. Only the first call of
            // each operation (the map being built) may be checked; later ones are real captures and must stand.
            IntPtr fragment = onTable.Pointer;
            if (flow.isInOperationPhase || fragment == _checkedFragment)
            {
                if (fragment != _checkedFragment && fragment != _reportedSkip)
                {
                    _reportedSkip = fragment;     // never seen it run in a log: say once why it is skipped
                    Core.Log.Warning("Ownership check skipped: the operation phase had already begun at the first map build.");
                }

                return;
            }

            _checkedFragment = fragment;

            Dictionary<string, bool> owners = ZilleCampaign.CurrentOwners();
            int held = 0, fixedTiles = 0;
            foreach (WarTile t in __instance.allTiles)
            {
                string n = t?.currentWarTileData?.tileName;
                if (n == null || !owners.TryGetValue(n, out bool player))
                {
                    continue;
                }

                // The paratroopers' ground starts Rizian on a fresh map although the saved front still shows it Wehzek.
                player |= n == ZilleOperation.FreshDropZone;

                if (player && ZilleData.ByName[n].Region == "zille")
                {
                    held++;
                }

                WarToken.WarAllegiance want = player ? WarToken.WarAllegiance.Player : WarToken.WarAllegiance.Enemy;
                if (t.currentAllegiance != want)
                {
                    Core.Log.Msg($"  tile {n}: set up as {t.currentAllegiance}, campaign says {want}; correcting.");
                    t.SetTileAllegiance(want, false);
                    fixedTiles++;
                }
            }

            Core.Log.Msg($"Ownership check: {held} Zille tiles in Rizian hands carried over, {fixedTiles} tile(s) corrected.");

            // Mountains: the game's own rule (a unit that moves onto a mountain can't move again that turn, mountaineers excepted)
            // reads the tile's ground type. Make sure every mountain tile of the map carries it, also on a map rebuilt from a save.
            int mountains = 0, mountainsFixed = 0;
            foreach (WarTile t in __instance.allTiles)
            {
                WarTileData d = t?.currentWarTileData;
                if (d?.tileName == null || !ZilleData.ByName.TryGetValue(d.tileName, out TileSpec spec) || !spec.Mountain)
                {
                    continue;
                }

                if (d.groundType != WarTile.GroundType.Mountain)
                {
                    d.groundType = WarTile.GroundType.Mountain;
                    mountainsFixed++;
                }

                mountains += t.IsMountainTile() ? 1 : 0;
            }

            Core.Log.Msg($"Mountain check: {mountains} mountain tiles on the map ({mountainsFixed} set to mountain ground here).");
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Ownership check failed: {ex.Message}");
        }
    }
}
