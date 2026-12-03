using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using SuzerainModdingKit.StoryFragments;

namespace ZilleWar;

/// <summary>
/// Orders the story fragments the mod adds within a step, so a scene never appears next to the scene it depends on.
/// Every fragment added through SMK passes through here. A fragment with a tier waits (queued, invisible) while a
/// fragment of a lower tier, or a vanilla fragment of the same step, is still pending, and is added the moment they
/// are done. The queue is flushed right before the game evaluates the step, so a waiting scene keeps the step open.
/// Order within a step: the post-Konstantium council and the consulate files (tier 0, added as soon as they are
/// offered); then, after the step's vanilla scenes, Beatrice, Alvarez and
/// Saltana; the war room and Hegel (they react to the calls); Smolak last of the calls, since accepting his ceasefire ends
/// the war and no war-time call may follow it; the War Council (it briefs on all of it);
/// then the war table (WarCouncil waits for every queued or pending "ZilleWar.Pre_" fragment).
/// </summary>
internal static class Scheduler
{
    private static readonly (string prefix, int tier)[] Tiers =
    {
        ("ZilleWar.Pre_EarlyCouncil_", 0), ("ZilleWar.Pre_Call_Consulate_", 0),
        ("ZilleWar.Pre_Call_Beatrice_", 1), ("ZilleWar.Pre_Call_Alvarez_", 1), ("ZilleWar.Pre_Call_Saltana_", 1),
        ("ZilleWar.Pre_Call_WarRoom_", 2), ("ZilleWar.Pre_Call_Hegel_", 2), ("ZilleWar.Pre_Call_Smolak_", 3),
        ("ZilleWar.Pre_Council_", 4),
        ("ZilleWar.Late_", 1),
    };

    private sealed record Item(CustomStoryFragmentData Data, AddStoryFragmentOptions Options, string Name, int Tier, int Turn);

    private static readonly List<Item> Queue = new();
    private static bool _bypass;

    private static int? TierOf(string name)
    {
        if (name == null)
        {
            return null;
        }

        foreach ((string p, int t) in Tiers)
        {
            if (name.StartsWith(p, StringComparison.Ordinal))
            {
                return t;
            }
        }

        return null;
    }

    private static IEnumerable<string> Pending()
    {
        var names = Managers.Instance?.GameFlowManager?.enabledNotDoneStoryFragmentsNames;
        if (names == null)
        {
            yield break;
        }

        foreach (string n in names)
        {
            if (n != null && !JustDone.Contains(n))
            {
                yield return n;
            }
        }
    }

    /// <summary>
    /// Fragments marked done (GameFlowManager.SetStoryFragmentAsDone) that the game's own pending list may still name: the
    /// game rebuilds that list inside EvaluateCurrentStep, so in its prefix the scene that has just ended still looks pending.
    /// Without this, what waits for the last scene of a step (the calls, the war table after the War Council) is added only
    /// after the step has ended, and lands in the next step beside its vanilla scenes.
    /// </summary>
    internal static readonly HashSet<string> JustDone = new(StringComparer.Ordinal);

    internal static void MarkDone(StoryFragmentData fragment)
    {
        if (fragment == null)
        {
            return;
        }

        string name = fragment.TryCast<ConversationData>()?.NameInDatabase ?? fragment.TryCast<DecisionData>()?.NameInDatabase ??
                      fragment.TryCast<BillData>()?.NameInDatabase ?? fragment.TryCast<NarrationData>()?.NameInDatabase ??
                      fragment.TryCast<WarFragmentData>()?.NameInDatabase;
        if (name != null)
        {
            JustDone.Add(name);
        }
    }

    internal static bool IsOurs(string n) => n.StartsWith("ZilleWar", StringComparison.Ordinal) || n.StartsWith("ZW_", StringComparison.Ordinal);

    /// <summary>
    /// True while something this item follows is still pending. With <paramref name="lastMayBeActive"/>, a single remaining
    /// blocker does not count when a story fragment is being played: it is that fragment, so the item can be added now
    /// and the step never looks finished between the two (which would offer "continue to the next chapter" too early).
    /// </summary>
    private static bool Blocked(Item item, bool lastMayBeActive = false)
    {
        if (Queue.Any(q => q != item && q.Tier < item.Tier))
        {
            return true;
        }

        int blockers = 0;
        foreach (string p in Pending())
        {
            if (p == item.Name)
            {
                continue;
            }

            int? t = TierOf(p);
            if (t.HasValue && t.Value < item.Tier)
            {
                blockers++;
            }
            // Our scenes react to what the player just did: let the vanilla scenes of this step go first (war tables aside).
            else if (item.Tier >= 1 && !IsOurs(p) && !p.StartsWith("WarFragment", StringComparison.Ordinal))
            {
                blockers++;
            }
        }

        if (blockers == 0)
        {
            return false;
        }

        bool active = Managers.Instance?.GameFlowManager?.isStoryFragmentActive ?? false;
        return !(lastMayBeActive && active && blockers == 1);
    }

    /// <summary>True while a queued fragment's name starts with one of the prefixes (it will appear later in this step).</summary>
    public static bool HasQueued(params string[] prefixes)
    {
        Prune();
        return Queue.Any(q => prefixes.Any(p => q.Name.StartsWith(p, StringComparison.Ordinal)));
    }

    /// <summary>
    /// A scene can still be waiting when its step ends (its last blocker finished without a step evaluation in between); it
    /// then carries over. The per-turn scenes before the war ("ZilleWar.Pre_*_T&lt;turn&gt;": councils and calls) do not
    /// carry into the next turn: that turn offers its own, and the old one would play twice (two councils, two barrages). A
    /// scene queued on a later turn than the current one belongs to another game (a new game, or an earlier save).
    /// </summary>
    private static void Prune()
    {
        int turn = SuzerainModdingKit.GameState.CurrentTurnNum ?? 0;
        if (turn <= 0 || Queue.Count == 0)
        {
            return;
        }

        foreach (Item item in Queue.Where(q => q.Turn > turn || (q.Turn < turn && q.Name.StartsWith("ZilleWar.Pre_", StringComparison.Ordinal))).ToList())
        {
            Queue.Remove(item);
            Core.Log.Msg($"Scheduler: '{item.Name}' (turn {item.Turn}) dropped on turn {turn}.");
        }
    }

    /// <summary>Harmony prefix on SMK's AddCustomStoryFragment. Returns false (skip) when the fragment was queued.</summary>
    internal static bool Intercept(CustomStoryFragmentData data, AddStoryFragmentOptions options, ref bool result)
    {
        if (_bypass || data == null)
        {
            return true;
        }

        int? tier = TierOf(data.Name);
        if (!tier.HasValue)
        {
            return true;
        }

        Prune();
        if (Queue.Any(q => q.Name == data.Name))
        {
            result = true;
            return false;
        }

        var item = new Item(data, options, data.Name, tier.Value, SuzerainModdingKit.GameState.CurrentTurnNum ?? 0);
        if (!Blocked(item))
        {
            return true;
        }

        Queue.Add(item);
        Core.Log.Msg($"Scheduler: '{data.Name}' waits for the scenes it follows.");
        result = true;
        return false;
    }

    /// <summary>Add every queued fragment whose predecessors are done (or, when one is being played, whose last one is).</summary>
    public static void Flush(bool lastMayBeActive = false)
    {
        Prune();
        if (Queue.Count == 0)
        {
            return;
        }

        bool progress = true;
        while (progress)
        {
            progress = false;
            foreach (Item item in Queue.OrderBy(q => q.Tier).ToList())
            {
                if (Blocked(item, lastMayBeActive))
                {
                    continue;
                }

                Queue.Remove(item);
                try
                {
                    _bypass = true;
                    bool ok = SuzerainModdingKit.GameState.AddCustomStoryFragment(item.Data, item.Options);
                    Core.Log.Msg($"Scheduler: '{item.Name}' {(ok ? "added" : "could not be added")}.");
                }
                catch (Exception ex)
                {
                    Core.Log.Error($"Scheduler: adding '{item.Name}' failed: {ex.Message}");
                }
                finally
                {
                    _bypass = false;
                }

                progress = true;
                break;
            }
        }
    }

    /// <summary>A save was loaded or a new game started: nothing queued belongs to it.</summary>
    public static void Clear()
    {
        Queue.Clear();
        JustDone.Clear();
    }
}

[HarmonyPatch(typeof(SuzerainModdingKit.GameState), nameof(SuzerainModdingKit.GameState.AddCustomStoryFragment))]
internal static class Patch_ScheduleFragments
{
    private static bool Prefix(CustomStoryFragmentData customStoryFragmentData, AddStoryFragmentOptions options, ref bool __result) =>
        Scheduler.Intercept(customStoryFragmentData, options, ref __result);
}

/// <summary>A scene has just been marked done: remember it until the game's own pending list catches up.</summary>
[HarmonyPatch(typeof(GameFlowManager), nameof(GameFlowManager.SetStoryFragmentAsDone))]
internal static class Patch_RememberDone
{
    private static void Postfix(StoryFragmentData storyFragment)
    {
        try
        {
            Scheduler.MarkDone(storyFragment);
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Remembering a finished scene failed: {ex.Message}");
        }
    }
}

/// <summary>Before the game decides whether the step is complete, add what has become ready.</summary>
[HarmonyPatch(typeof(GameFlowManager), nameof(GameFlowManager.EvaluateCurrentStep))]
internal static class Patch_FlushBeforeStepEvaluation
{
    private static void Prefix()
    {
        try
        {
            Scheduler.Flush();
            WarCouncil.TryOpenWarTable();   // the council may just have given its order: open the table before the step can end
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Scheduler flush failed: {ex.Message}");
        }
    }
}

/// <summary>A story fragment has just started: if it is the last thing a queued scene waits for, add the scene now.</summary>
[HarmonyPatch(typeof(GameFlowManager), nameof(GameFlowManager.OnStoryFragmentStart))]
internal static class Patch_FlushOnFragmentStart
{
    private static void Postfix()
    {
        try
        {
            Scheduler.Flush(lastMayBeActive: true);
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Scheduler flush on start failed: {ex.Message}");
        }
    }
}

/// <summary>A save is loaded, a checkpoint restored or a new game started: nothing queued or re-injected belongs to it.</summary>
[HarmonyPatch]
internal static class Patch_ClearScheduleOnLoad
{
    private static IEnumerable<MethodBase> TargetMethods() => new[]
    {
        AccessTools.Method(typeof(PersistenceManager), nameof(PersistenceManager.LoadSaveFile)),
        AccessTools.Method(typeof(PersistenceManager), nameof(PersistenceManager.LoadLastCheckpoint)),
        AccessTools.Method(typeof(PersistenceManager), nameof(PersistenceManager.CreateNewCampaign)),
    }.Where(m => m != null);

    private static void Prefix()
    {
        Scheduler.Clear();
        WarCouncil.ForgetInjections();
        ContinueGuard.Clear();
    }
}
