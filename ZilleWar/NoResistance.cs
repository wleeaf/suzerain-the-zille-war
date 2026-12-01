using HarmonyLib;
using Il2Cpp;

namespace ZilleWar;

/// <summary>
/// Vanilla's Pales war has partisans: during an operation the game rolls a chance (a vanilla variable) at every city the player
/// has taken, and on a hit spawns "resistance" units of the enemy around it, on the player's own ground. That is Palesian
/// towns rising against an occupier; in Zille it put Wehzek units behind our lines, on tiles we hold, which reads as Wehlen
/// reinforcing out of thin air. The Zille war has no such uprising (Wehlen's reinforcements come across the strait, onto its
/// own ground, between phases: <see cref="PhaseResume"/>), so on a Zille map the resistance never spawns.
/// </summary>
internal static class NoResistance
{
    internal static bool OnZilleMap => ZilleOperation.IsOurFragment(Patch_WarFlowManager_SetupWarFragment.Current);
}

[HarmonyPatch(typeof(WarFlowManager), nameof(WarFlowManager.SpawnResistance))]
internal static class Patch_WarFlowManager_SpawnResistance
{
    private static bool Prefix(WarTile cityTile)
    {
        if (!NoResistance.OnZilleMap)
        {
            return true;
        }

        Core.Log.Msg($"Resistance roll at '{cityTile?.currentWarTileData?.tileName}' ignored: no Wehzek uprising behind our lines in Zille.");
        return false;
    }
}

[HarmonyPatch(typeof(WarTokenManager), nameof(WarTokenManager.SpawnEnemyResistanceTokenAroundCity))]
internal static class Patch_WarTokenManager_SpawnEnemyResistanceTokenAroundCity
{
    private static bool Prefix(string cityName) => !NoResistance.OnZilleMap;
}

[HarmonyPatch(typeof(WarTokenManager), nameof(WarTokenManager.SpawnEnemyResistanceToken))]
internal static class Patch_WarTokenManager_SpawnEnemyResistanceToken
{
    private static bool Prefix(WarUnitTypeData warUnitType, WarTile cityTile) => !NoResistance.OnZilleMap;
}
