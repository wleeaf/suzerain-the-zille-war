using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace ZilleWar;

/// <summary>
/// The Rizia credits (the roll after the ending, and Credits in the main menu) open with the mod and its makers, before
/// Torpor's own credits. The game builds the roll from a CSV text asset (Credits_Rizia: "Text,Type" rows, types such as
/// primary-group-title and primary-name); the patch hands CreateCreditsText a copy with our rows after the header.
/// </summary>
[HarmonyPatch(typeof(CreditsPanel), "CreateCreditsText")]
internal static class Patch_CreditsLine
{
    private const string Rows =
        "The Zille War (Wleeaf Edition),primary-group-title\r\n" +
        "\"Wleeaf, Taceddin Sancak\",primary-name\r\n";

    private static void Prefix(ref TextAsset __0)
    {
        try
        {
            if (__0 == null || __0.name != "Credits_Rizia")
            {
                return;
            }

            string csv = __0.text;
            if (string.IsNullOrEmpty(csv) || csv.Contains("The Zille War (Wleeaf Edition)"))
            {
                return;
            }

            int header = csv.IndexOf('\n');
            if (header < 0)
            {
                return;
            }

            var copy = new TextAsset(csv.Substring(0, header + 1) + Rows + csv.Substring(header + 1)) { name = __0.name };
            __0 = copy;
            Core.Log.Msg("Credits: the mod's makers open the roll.");
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Credits line failed: {ex.Message}");
        }
    }
}
