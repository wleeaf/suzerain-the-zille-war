using HarmonyLib;
using Il2Cpp;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// The Continue button never shows while one of the mod's scenes is waiting on the map.
/// The game decides a step is over inside GameFlowManager.EvaluateCurrentStep: when none of its own scenes is left it ends
/// the step, and on the last step of a turn it shows the Continue button (ShowEndTurnButton). The modding kit's step event,
/// where most of the mod's scenes are offered, is a postfix of that same method, so a scene offered there arrives after the
/// button is already up. Clicking it ended the turn and the scene was never played. Seen on Turn 4 after the balcony speech:
/// the winery was already over, step 9 had nothing of the game's own, the Continue button appeared, and then the War Council
/// and Rumburg's call were added beside it. Any step that runs out of vanilla scenes before the mod's arrive can do the same.
/// Here the button stays hidden while any scene of ours is enabled and not done, and once the last of them is played the
/// end-turn button the game had already offered is shown again.
/// </summary>
internal static class ContinueGuard
{
    private static (int turn, int step) _heldAt = (-1, -1);

    private static List<string> OursPending()
    {
        var result = new List<string>();
        var names = Managers.Instance?.GameFlowManager?.enabledNotDoneStoryFragmentsNames;
        if (names == null)
        {
            return result;
        }

        foreach (string n in names)
        {
            if (n != null && Scheduler.IsOurs(n) && !Scheduler.JustDone.Contains(n))
            {
                result.Add(n);
            }
        }

        return result;
    }

    private static (int, int) Here => (GameState.CurrentTurnNum ?? -1, GameState.CurrentStepNum ?? -1);

    /// <summary>ContinueButtonPanel.Show prefix: false keeps the button hidden.</summary>
    public static bool MayShow()
    {
        try
        {
            if (Managers.Instance?.GameFlowManager?.isStoryFragmentActive ?? false)
            {
                return true;   // only the map's end-of-turn button is held; whatever a playing scene shows is its own
            }

            List<string> pending = OursPending();
            if (pending.Count == 0)
            {
                return true;
            }

            Hold(pending, "kept hidden");
            return false;
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Continue guard (show) failed: {ex.Message}");
            return true;
        }
    }

    /// <summary>After every step evaluation (the mod's offers included): hide a button shown too early, bring back one held.</summary>
    public static void AfterEvaluation()
    {
        try
        {
            ContinueButtonPanel panel = Panels.Instance?.ContinueButtonPanel;
            if (panel == null || (Managers.Instance?.GameFlowManager?.isStoryFragmentActive ?? false))
            {
                return;
            }

            List<string> pending = OursPending();
            if (pending.Count > 0)
            {
                if (panel.IsShowing())
                {
                    panel.Hide();
                    Hold(pending, "hidden again");
                }

                return;
            }

            if (_heldAt == Here && !panel.IsShowing())
            {
                _heldAt = (-1, -1);
                Core.Log.Msg($"Continue guard: the mod's scenes of turn {Here.Item1} step {Here.Item2} are played; the Continue button is back.");
                Managers.Instance.GameFlowManager.ShowEndTurnButton();
            }
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Continue guard (evaluation) failed: {ex.Message}");
        }
    }

    private static void Hold(List<string> pending, string how)
    {
        if (_heldAt != Here)
        {
            Core.Log.Msg($"Continue guard: Continue {how} at turn {Here.Item1} step {Here.Item2} while the mod's scenes wait: " +
                         string.Join(", ", pending) + ".");
        }

        _heldAt = Here;
    }

    /// <summary>A save was loaded or a new game started.</summary>
    public static void Clear() => _heldAt = (-1, -1);
}

[HarmonyPatch(typeof(ContinueButtonPanel), nameof(ContinueButtonPanel.Show))]
internal static class Patch_ContinueGuardShow
{
    private static bool Prefix() => ContinueGuard.MayShow();
}

/// <summary>Runs after the modding kit's step event (a postfix of the same method), so the scenes it offered are counted.</summary>
[HarmonyPatch(typeof(GameFlowManager), nameof(GameFlowManager.EvaluateCurrentStep))]
internal static class Patch_ContinueGuardAfterEvaluation
{
    [HarmonyPriority(Priority.Last)]
    private static void Postfix() => ContinueGuard.AfterEvaluation();
}
