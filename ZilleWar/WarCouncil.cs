using Il2Cpp;
using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.Talk;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// The Zille War Council: one conversation in the Council Chambers each war turn, modelled on vanilla's
/// "Briefing on the Invasion of Pales" (c357) and "Operation 2 Next Steps" (c412).
/// The first council (right after Konstantium) sets the war plan once: the officers weigh the plans against the army the
/// player actually has (Army_Unit_*_Total) and the King picks the campaign's tactic (direct, feint, armored thrust, landing,
/// airborne drop, mountaineers), the Aureus squadron, the fleet's opening posture and the submarines, and a barrage.
/// Later councils are progress meetings about the same war: the result and its cost, how the plan is working, push / hold /
/// ceasefire, the intelligence, at most one disruption, one rotating matter (morale, supply, reinforcements), the next
/// objective as the campaign's next step with the plan carried onto it (in its nearest sensible form where it does not fit
/// the ground or the units are gone), the fleet's current orders (keep or change), the submarines, and the barrage.
/// The tactic is never re-picked; the navy can be. Orders are read by <see cref="ZilleOperation"/>.
/// No two progress meetings run alike: the map, the salute, the result (aim reached, missed, reached late, overrun, or a month
/// held), its cost, the plan's assessment (a second one says something new), the garrison read-out ("no change" when it has
/// not changed), the objective and its phase words, the fleet, the barrage and the closing all branch on phase and outcome,
/// and before the last phase Laurento brings Konstantium's armistice lines.
/// The war table only opens once the council has given its order and no other "ZilleWar.Pre_" fragment
/// (or supply-war call) is pending in the current step, so everything that belongs before the war comes first.
/// </summary>
internal static class WarCouncil
{
    public const string Conv = "ZilleWar/Council/War";
    public const string FragmentPrefix = "ZilleWar.Pre_Council_T";
    private static readonly string[] PrePrefixes = { "ZilleWar.Pre_" };

    // ---- the King's orders (read by ZilleOperation.BuildWarOperation)
    public const string VarApproach = "ZilleWar.Plan_Approach";            // the war plan: an Approach name, chosen once at the first council
    public const string VarBombard = "ZilleWar.Plan_Bombard";              // preparatory barrage ordered (per operation)
    public const string VarDelegated = "ZilleWar.Plan_Delegated";          // the King gave the General Staff full authority: phases are fought off the map (AutoResolve)
    public const string VarFleetRecalled = "ZilleWar.Plan_FleetRecalled";  // Aureus squadron brought north (stays true)
    public const string VarNavy = "ZilleWar.Plan_Navy";                    // standing order: "Strait" | "Coast" | "Home"
    public const string VarSubsOut = "ZilleWar.Plan_SubsOut";              // standing order: submarines on patrol
    public const string VarOpForm = "ZilleWar.Plan_OperationForm";         // the plan's form in the operation last built
    public const string VarOpAdapt = "ZilleWar.Plan_OperationAdapt";       // "" | "hills" | "inland" | "units"

    // ---- council bookkeeping
    public const string VarDoneTurn = "ZilleWar.Council_DoneTurn";         // last turn a council was completed
    public const string VarOrderTurn = "ZilleWar.Council_OrderTurn";       // last turn the council ordered an operation
    public const string VarHeldTurn = "ZilleWar.Council_HeldTurn";         // last turn the King chose to hold
    private const string VarMeetings = "ZilleWar.Council_Meetings";        // councils completed
    private const string VarToldEmbargo = "ZilleWar.Council_Told_Embargo"; // once-per-war intelligence lines
    private const string VarToldRaids = "ZilleWar.Council_Told_Raids";

    // ---- set by C# right before the council opens (Lua reads them)
    private const string VarTurn = "ZilleWar.Council_Turn";
    private const string VarKind = "ZilleWar.Council_Kind";                // 1 = first briefing, 2 = progress meeting
    private const string VarObjective = "ZilleWar.Council_Objective";      // Objective enum name
    private const string VarCoastal = "ZilleWar.Council_Coastal";
    private const string VarLastObjective = "ZilleWar.Council_LastObjective";
    private const string VarLossTier = "ZilleWar.Council_LossTier";        // 0 light, 1 heavy, 2 severe
    private const string VarSetback = "ZilleWar.Council_Setback";
    private const string VarWaited = "ZilleWar.Council_Waited";
    private const string VarExtraTaken = "ZilleWar.Council_ExtraTaken";
    private const string VarVinaAsked = "ZilleWar.Council_VinaAsked";
    private const string VarFought = "ZilleWar.Council_OperationsFought";   // operations fought so far (0: nothing to report yet)
    private const string VarForm = "ZilleWar.Council_PlanForm";             // the plan's form for the next objective
    private const string VarAdapt = "ZilleWar.Council_PlanAdapt";           // why it differs from the plan ("" when it doesn't)
    private const string VarLastAdapt = "ZilleWar.Council_LastAdapt";       // the same for the operation just fought
    private const string VarMatter = "ZilleWar.Council_Matter";             // Rest | Morale | Supply | Reinforce
    private const string VarPhase = "ZilleWar.Council_Phase";               // the phase this council sends the army into (1..3)
    private const string VarLastWon = "ZilleWar.Council_LastWon";           // the operation just fought reached its aim
    private const string VarLastPhase = "ZilleWar.Council_LastPhase";       // the phase just fought (1..3), 0 before the first
    private const string VarGarrTold = "ZilleWar.Council_GarrisonTold";     // the garrison tier read out at the last council (1..4)
    private const string VarBarrages = "ZilleWar.Council_Barrages";         // barrages ordered so far
    private const string VarLastStaff = "ZilleWar.Council_LastStaff";       // the phase just fought was fought by the General Staff
    private static string LostVar(string city) => $"ZilleWar.Council_Lost_{city.Replace(" ", string.Empty)}";
    private static readonly string[] RizianCities = { "Mave Nortus", "Dapalle", "Balle", "Jales" };

    // ---- what the phase just fought really did, city by city (ZilleCampaign's per-phase record; Prepare sets them)
    private const string VarLastResult = "ZilleWar.Council_LastResult";    // won | partial | other (aim missed, a city won elsewhere) | missed
    private const string VarLastAim = "ZilleWar.Council_LastAim";          // the aim as it stood: "Isor and Nanta", "Isor", "Zille"
    private const string VarLastPart = "ZilleWar.Council_LastPart";        // partial: the aim's city taken ("Nanta")
    private const string VarExtraList = "ZilleWar.Council_ExtraList";      // Zille cities won outside the aim: "Auremina and Nanta"
    private const string VarLostZList = "ZilleWar.Council_LostZList";      // Zille cities lost back to Wehlen: "Zille"
    private const string VarGainedAny = "ZilleWar.Council_GainedAny";      // any city won (Rizian towns retaken included)
    private const string VarLostAny = "ZilleWar.Council_LostAny";          // any city lost
    private const string VarLastGround = "ZilleWar.Council_LastGround";    // gained | lost | none (districts, net)
    private const string VarSetbackWhy = "ZilleWar.Council_SetbackWhy";    // town (a Rizian town held by Wehlen) | city (a Zille city lost) | men
    private const string VarNextAim = "ZilleWar.Council_NextAim";          // the next aim's name now: "Isor" once Nanta is ours
    private const string VarNextRetake = "ZilleWar.Council_NextRetake";    // the next aim is a city we took once and lost
    private const string VarPortsLeft = "ZilleWar.Council_PortsLeft";      // the ports Wehlen holds: "Isor and Nanta" | "Isor" | "Nanta" | ""
    private const string VarLandedAt = "ZilleWar.Council_LandedAt";        // where Wehzek reinforcements came ashore before the last phase
    // ---- the staff briefing's picture of the moment (Prepare sets them)
    private const string VarHq = "ZilleWar.Council_Hq";                    // where Wehlen's command sits now: the first Wehzek city of Zille, Auremina, Nanta, Isor
    private const string VarZilleBack = "ZilleWar.Council_ZilleBack";      // Zille city was ours once and Wehlen holds it again
    private const string VarWallBroken = "ZilleWar.Council_WallBroken";    // we hold a tile of Wehlen's old border wall
    private const string VarMoridia = "ZilleWar.Council_MoridiaOurs";      // Fort Moridia (tile only) is Rizian
    private const string VarOurDead = "ZilleWar.Council_OurDead";          // formations we lost in the phase just fought
    private const string VarTheirDead = "ZilleWar.Council_TheirDead";      // formations Wehlen lost in it
    private const string VarHeldList = "ZilleWar.Council_HeldList";        // the Zille cities we hold: "Zille and Nanta"
    private const string VarLeftList = "ZilleWar.Council_LeftList";        // the Zille cities Wehlen holds
    private const string VarOccupied = "ZilleWar.Council_Occupied";        // our own cities Wehlen holds: "Mave Nortus and Dapalle"
    private static string LostNowVar(string city) => $"ZilleWar.Council_LostNow_{city.Replace(" ", string.Empty)}";
    private static string BackVar(string city) => $"ZilleWar.Council_Retaken_{city.Replace(" ", string.Empty)}";
    private static readonly string[] ZilleCities = AfterAction.ZilleCities;
    private static readonly string[] AimNames = { "Zille", "Auremina", "Isor and Nanta", "Isor", "Nanta" };

    // ---- asked this council (reset at start)
    private const string AskedForces = "ZilleWar.Council_Asked_Forces";
    private const string AskedGarrison = "ZilleWar.Council_Asked_Garrison";
    private const string AskedFronts = "ZilleWar.Council_Asked_Fronts";
    private const string AskedSea = "ZilleWar.Council_Asked_Sea";
    private const string AskedNext = "ZilleWar.Council_Asked_Next";
    private const string AskedLast = "ZilleWar.Council_Asked_Last";
    private const string AskedWhy = "ZilleWar.Council_Asked_Why";
    private const string AskedLine = "ZilleWar.Council_Asked_Line";
    private const string HubVisited = "ZilleWar.Council_HubVisited";
    private const string AskedNavyWhy = "ZilleWar.Council_Asked_NavyWhy";  // once per war

    // ---- speakers
    private const string Lucita = "Lucita Azaro";
    private const string Carlos = "Carlos Robles Azaro";
    private const string Taddeus = "Taddeus Azaro";
    private const string Laurento = "Laurento Esquibel";
    private const string Elena = "Elena Werner";
    private const string Hugo = "Hugo Toras";
    private const string Vina = "Vina Toras";

    /// <summary>Armor: massed tanks through the wall; Airborne: paratroopers behind the line; Mountain: mountaineers over the ridges.</summary>
    public enum Approach { Direct, Feint, Landing, Armor, Airborne, Mountain }

    /// <summary>
    /// The orders for an operation. Approach: the war plan in the form it takes for this objective; Plan: the plan the King
    /// chose at the start of the campaign; Adapt: why they differ ("hills", "inland", "units", or empty). Navy: "Strait"
    /// (hunting convoys or their escorts), "Coast" (shelling the coastal batteries), "Home". Reinforcements: Wehzek units
    /// brought across the strait before the operation.
    /// </summary>
    public sealed record Orders(Approach Approach, bool Bombard, bool Delegated, bool FleetRecalled, bool FleetSplit,
        string Navy = "Home", bool SubsOut = false, int Reinforcements = 0, Approach Plan = Approach.Direct, string Adapt = "");

    /// <summary>The war plan chosen at the first council (Direct when none was chosen).</summary>
    public static Approach WarPlan => Enum.TryParse(ZilleCampaign.Str(VarApproach), out Approach x) ? x : Approach.Direct;

    /// <summary>
    /// The war plan carried onto an objective in its nearest sensible form: tanks can't lead in the Auremina hills (infantry
    /// first, armor behind: a direct push); a landing can't reach inland Auremina (the marines land on the coast behind the
    /// hills and draw the reserves: a feint); and when the units the plan needs are spent, it becomes a direct assault.
    /// </summary>
    public static Approach Form(Approach plan, Objective objective, out string adapt)
    {
        static int U(string u) => Variables.GetInt($"RiziaDLC.Army_Unit_{u}_Total");
        adapt = string.Empty;
        switch (plan)
        {
            case Approach.Armor when objective == Objective.Wall:
                adapt = "hills";
                return Approach.Direct;
            case Approach.Armor when U("Tank") < 2:
            case Approach.Airborne when U("Paratrooper") < 1:
            case Approach.Mountain when U("Mountaineer") < 1:
                adapt = "units";
                return Approach.Direct;
            case Approach.Landing when U("Marine") < 1 || U("Ship") < 1:
                adapt = "units";
                return objective == Objective.Wall ? Approach.Feint : Approach.Direct;
            case Approach.Landing when objective == Objective.Wall:
                adapt = "inland";
                return Approach.Feint;
            default:
                return plan;
        }
    }

    /// <summary>The orders for the operation being built now: the plan's form is computed and kept for the report.</summary>
    public static Orders OrdersFor(Objective objective)
    {
        LapseStandingOrders();
        Approach form = Form(WarPlan, objective, out string adapt);
        Variables.Set(VarOpForm, form.ToString());
        Variables.Set(VarOpAdapt, adapt);
        return Build(form, adapt);
    }

    /// <summary>The orders of the operation last built (or, before any, the plan's form for the next objective).</summary>
    public static Orders CurrentOrders()
    {
        if (Enum.TryParse(ZilleCampaign.Str(VarOpForm), out Approach form))
        {
            return Build(form, ZilleCampaign.Str(VarOpAdapt));
        }

        form = Form(WarPlan, ZilleCampaign.NextObjective, out string adapt);
        return Build(form, adapt);
    }

    private static Orders Build(Approach form, string adapt)
    {
        bool recalled = Variables.GetBool(VarFleetRecalled);
        bool split = !recalled && Variables.GetBool("RiziaDLC.Diplomacy_Pales_Military_BlockDrillship");
        string navy = ZilleCampaign.Str(VarNavy) is "Strait" or "Coast" ? ZilleCampaign.Str(VarNavy) : "Home";
        bool subs = Variables.GetBool(VarSubsOut);
        return new Orders(form, Variables.GetBool(VarBombard), Variables.GetBool(VarDelegated), recalled, split,
            navy, subs, SupplyWar.StraitReinforcements(navy, subs), WarPlan, adapt ?? string.Empty);
    }

    /// <summary>A loaded save starts the turn afresh: its war table may need injecting again.</summary>
    internal static void ForgetInjections() => Reinjected.Clear();

    private static readonly HashSet<string> Reinjected = new();     // "operation:turn", one re-injection per turn and session
    private static Talk t;

    public static void Register()
    {
        foreach (string v in new[]
                 {
                     VarApproach, VarBombard, VarDelegated, VarFleetRecalled, VarNavy, VarSubsOut, VarOpForm, VarOpAdapt, AskedNavyWhy,
                     VarDoneTurn, VarOrderTurn, VarHeldTurn, VarMeetings, VarToldEmbargo, VarToldRaids,
                     VarTurn, VarKind, VarObjective, VarCoastal, VarLastObjective, VarLossTier, VarSetback, VarWaited,
                     VarExtraTaken, VarVinaAsked, VarFought, VarForm, VarAdapt, VarLastAdapt, VarMatter, VarPhase, VarLastWon, VarLastPhase,
                     VarGarrTold, VarBarrages, VarLastStaff,
                     AskedForces, AskedGarrison, AskedFronts, HubVisited, AskedSea, AskedNext, AskedLast, AskedWhy, AskedLine,
                     VarHq, VarZilleBack, VarWallBroken, VarMoridia, VarOurDead, VarTheirDead, VarHeldList, VarLeftList, VarOccupied,
                     VarLastResult, VarLastAim, VarLastPart, VarExtraList, VarLostZList, VarGainedAny, VarLostAny, VarLastGround,
                     VarSetbackWhy, VarNextAim, VarNextRetake, VarPortsLeft, VarLandedAt,
                 }.Concat(RizianCities.Select(LostVar)).Concat(RizianCities.Concat(ZilleCities).SelectMany(c => new[] { LostNowVar(c), BackVar(c) })))
        {
            Variables.Register(v);
        }

        ConversationRegistry.RegisterConversation(Conv);
        BuildConversation();
    }

    // ------------------------------------------------------------------ runtime

    /// <summary>Each step while the war is on: offer the council, then open the war table when nothing else should come first.</summary>
    public static void OnStep()
    {
        if (!GameState.IsCurrentStoryPack(SuzerainStoryPackInfo.Rizia) || !WarFlow.AtWar)
        {
            return;
        }

        int turn = GameState.CurrentTurnNum ?? 0;
        if (turn <= 0 || (turn == 1 && (GameState.CurrentStepNum ?? 0) < 2))
        {
            return;
        }

        EnsureNumbers();
        Reinject(turn);
        OfferCouncil(turn);
        OpenWarTable(turn);
    }

    /// <summary>
    /// Open (or re-open) this turn's war table if the council has given its order and nothing that belongs before the war
    /// is pending. Safe to call at any time and idempotent; called before the game evaluates whether the step is complete,
    /// so the war fragment exists before "continue to the next chapter" can be offered.
    /// </summary>
    public static void TryOpenWarTable()
    {
        try
        {
            if (!GameState.IsCurrentStoryPack(SuzerainStoryPackInfo.Rizia) || !WarFlow.AtWar)
            {
                return;
            }

            int turn = GameState.CurrentTurnNum ?? 0, step = GameState.CurrentStepNum ?? 0;
            // Past the war's last step WarFlow ends it after this evaluation (ForceEnd): never open a table first.
            if (turn <= 0 || turn >= 7 || (turn == 6 && step >= 6))
            {
                return;
            }

            Reinject(turn);
            OpenWarTable(turn);
        }
        catch (Exception ex)
        {
            Core.Log.Error($"TryOpenWarTable failed: {ex}");
        }
    }

    /// <summary>True while one of our pre-war fragments (council, calls, other modules' "ZilleWar.Pre_*") is still to be played.</summary>
    public static bool PrePending()
    {
        if (Scheduler.HasQueued(PrePrefixes))
        {
            return true;    // still waiting its turn in this step
        }

        var names = Managers.Instance?.GameFlowManager?.enabledNotDoneStoryFragmentsNames;
        if (names == null)
        {
            return false;
        }

        foreach (string n in names)
        {
            // a scene just marked done is still in the game's list until it re-evaluates the step (Scheduler.JustDone)
            if (n != null && !Scheduler.JustDone.Contains(n) && PrePrefixes.Any(p => n.StartsWith(p, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private static void OfferCouncil(int turn)
    {
        string name = FragmentPrefix + turn;
        if (Variables.GetBool(WarFlow.VarOperationReady) || Variables.GetInt(WarFlow.VarLastOperationTurn) >= turn ||
            Variables.GetInt(VarDoneTurn) >= turn || GameState.StoryFragmentExistsInCurrentStep(name) || ZilleCampaign.Available().Count == 0)
        {
            return;
        }

        bool first = !Variables.GetBool(WarFlow.VarCouncilHeld) && ZilleCampaign.OperationsDone == 0;
        ObjectiveInfo next = ZilleCampaign.Info(ZilleCampaign.NextObjective);
        Prepare(turn, first, next);
        if (Scheduler.HasQueued(name))
        {
            return;     // already offered, waiting for the calls it follows
        }

        try
        {
            GameState.AddCustomConversation(Conv);
            GameState.AddCustomStoryFragment(new CustomConversationFragment(name, SuzerainStoryPackInfo.Rizia, SuzerainTokenName.RiziaCityPorteDrazon,
                first ? "Briefing on the Liberation of Zille" : $"{ZilleCampaign.PhaseTitle(ZilleCampaign.PhaseForTurn(turn))} Briefing",
                "Council Chambers, Palas Rezna", ConversationData.ConversationType.SecurityAndOrder, Conv));
            Core.Log.Msg($"War Council offered: {name} ({(first ? "briefing" : "next steps")}, phase {ZilleCampaign.PhaseForTurn(turn)}, aim {ZilleCampaign.AimName(next)}).");
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Adding the War Council failed: {ex}");
        }
    }

    /// <summary>
    /// The council is opening (ConversationPanel.Setup): read the campaign state again, so the calls played after it was
    /// offered (Hegel's word on the submarines, ships lost, a held month) are what the council talks about.
    /// </summary>
    internal static void OnOpened(string fragmentName)
    {
        try
        {
            int turn = GameState.CurrentTurnNum ?? 0;
            if (fragmentName == null || !fragmentName.StartsWith(FragmentPrefix, StringComparison.Ordinal) || turn <= 0 ||
                !WarFlow.AtWar || Variables.GetInt(VarDoneTurn) >= turn || ZilleCampaign.Available().Count == 0)
            {
                return;
            }

            bool first = !Variables.GetBool(WarFlow.VarCouncilHeld) && ZilleCampaign.OperationsDone == 0;
            Prepare(turn, first, ZilleCampaign.Info(ZilleCampaign.NextObjective));
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Preparing the War Council failed: {ex.Message}");
        }
    }

    /// <summary>Standing naval orders lapse when the ships for them are gone, or Hegel has the submarines' word.</summary>
    private static void LapseStandingOrders()
    {
        int ships = Variables.GetInt(SupplyWar.Ships), subs = Variables.GetInt(SupplyWar.Subs);
        string navy = ZilleCampaign.Str(VarNavy);
        if ((navy == "Strait" && ships < 1) || (navy == "Coast" && ships < 2))
        {
            Variables.Set(VarNavy, "Home");
        }

        if (Variables.GetBool(VarSubsOut) && (subs < 1 || Variables.GetBool(SupplyWar.VarSubsGrounded)))
        {
            Variables.Set(VarSubsOut, false);
        }
    }

    /// <summary>Everything the council's lines branch on, computed from the campaign state.</summary>
    private static void Prepare(int turn, bool first, ObjectiveInfo next)
    {
        Variables.Set(VarTurn, turn);
        Variables.Set(VarPhase, ZilleCampaign.PhaseForTurn(turn));
        Variables.Set(VarKind, first ? 1 : 2);
        Variables.Set(VarObjective, next.Id.ToString());
        Variables.Set(VarCoastal, next.Id != Objective.Wall);
        Variables.Set(VarWaited, Variables.GetInt(VarHeldTurn) > 0 && Variables.GetInt(VarHeldTurn) == turn - 1);

        Dictionary<string, bool> owners = ZilleCampaign.CurrentOwners();
        foreach (string city in RizianCities)
        {
            Variables.Set(LostVar(city), ZilleCampaign.IsEnemy(owners, ZilleCampaign.TownTile(city)));
        }

        int k = ZilleCampaign.OperationsDone;
        Variables.Set(VarFought, k);
        Variables.Set(VarNextAim, ZilleCampaign.AimName(next, owners));
        Variables.Set(VarPortsLeft, string.Join(" and ", ZilleCampaign.TownsLeft(ZilleCampaign.Info(Objective.Ports), owners)));
        string[] hist = ZilleCampaign.Str(ZilleCampaign.VarHistory).Split(';', StringSplitOptions.RemoveEmptyEntries);
        string lastObjective = hist.Length > 0 ? hist[^1].Split(':')[0] : string.Empty;
        Variables.Set(VarLastObjective, lastObjective);
        Variables.Set(VarLastWon, k > 0 && (Variables.GetBool(ZilleCampaign.ResultVar(k)) || (hist.Length > 0 && hist[^1].EndsWith(":won"))));
        int lastPhase = k > 0 ? Variables.GetInt(ZilleCampaign.PhaseOfVar(k)) : 0;
        Variables.Set(VarLastPhase, lastPhase > 0 ? lastPhase : Math.Min(k, ZilleCampaign.LastPhase));
        Variables.Set(VarLastStaff, k > 0 && Variables.GetBool(ZilleCampaign.StaffVar(k)));
        int playerDead = k > 0 ? Variables.GetInt(ZilleCampaign.PlayerDeadVar(k)) : 0;
        int enemyDead = k > 0 ? Variables.GetInt(ZilleCampaign.EnemyDeadVar(k)) : 0;
        int tier = playerDead >= 6 || (playerDead >= 3 && playerDead > enemyDead) ? 2 : playerDead >= 3 || playerDead > enemyDead ? 1 : 0;
        Variables.Set(VarLossTier, tier);

        // What the phase just fought really did: the aim taken whole, in part, missed with a city won elsewhere, or missed;
        // the cities won and lost; the ground.
        ObjectiveInfo lastInfo = Enum.TryParse(lastObjective, out Objective lo) ? ZilleCampaign.Info(lo) : null;
        bool lastWon = Variables.GetBool(VarLastWon);
        (List<string> gained, List<string> lost, string lastAim, int tilesGained, int tilesLost) = LastPhaseFacts(k, lastInfo, lastWon);
        string[] aimTowns = lastAim.Split(" and ", StringSplitOptions.RemoveEmptyEntries);
        List<string> aimPart = gained.Where(aimTowns.Contains).ToList();
        List<string> extras = ZilleCities.Where(c => gained.Contains(c) && !aimTowns.Contains(c)).ToList();
        Variables.Set(VarLastAim, lastAim);
        Variables.Set(VarLastResult, k <= 0 ? string.Empty : lastWon ? "won" : aimPart.Count > 0 ? "partial" : gained.Count > 0 ? "other" : "missed");
        Variables.Set(VarLastPart, ZilleCampaign.JoinNames(aimPart));
        Variables.Set(VarExtraList, ZilleCampaign.JoinNames(extras));
        Variables.Set(VarLostZList, ZilleCampaign.JoinNames(ZilleCities.Where(lost.Contains).ToList()));
        Variables.Set(VarGainedAny, gained.Count > 0);
        Variables.Set(VarLostAny, lost.Count > 0);
        Variables.Set(VarLastGround, tilesLost > tilesGained ? "lost" : tilesGained == 0 && tilesLost == 0 ? "none" : "gained");
        foreach (string c in RizianCities.Concat(ZilleCities))
        {
            Variables.Set(LostNowVar(c), lost.Contains(c));
            Variables.Set(BackVar(c), gained.Contains(c) && RizianCities.Contains(c));
        }

        // A city we took once and lost again is a retaking, not a first attempt.
        var lostEver = new HashSet<string>(lost);
        for (int j = 1; j < k; j++)
        {
            lostEver.UnionWith(ZilleCampaign.Lost(j));
        }

        Variables.Set(VarNextRetake, k > 0 && ZilleCampaign.TownsLeft(next, owners).Any(lostEver.Contains));
        string landedAt = ZilleCampaign.Str(PhaseResume.VarLandedAt);
        Variables.Set(VarLandedAt, landedAt);

        // The staff briefing's picture: the line as it stands, Wehlen's command, the old wall, the last phase's dead.
        bool ours(string c) => Variables.GetBool(ZilleOperation.CapturedVar(c));
        Variables.Set(VarHeldList, ZilleCampaign.JoinNames(ZilleCities.Where(ours).ToList()));
        Variables.Set(VarLeftList, ZilleCampaign.JoinNames(ZilleCities.Where(c => !ours(c)).ToList()));
        Variables.Set(VarOccupied, ZilleCampaign.JoinNames(RizianCities.Where(c => Variables.GetBool(LostVar(c))).ToList()));
        Variables.Set(VarHq, new[] { "Zille", "Auremina", "Nanta", "Isor" }.FirstOrDefault(c => !ours(c)) ?? string.Empty);
        Variables.Set(VarZilleBack, k > 0 && lostEver.Contains("Zille") && !ours("Zille"));
        Variables.Set(VarWallBroken, ZilleData.Tiles.Any(x => x.Region == "zille" && x.Type == "Land" &&
            x.Neighbors.Any(nb => ZilleData.ByName.TryGetValue(nb, out TileSpec r) && r.Region == "rizia" && r.Type == "Land") &&
            owners.TryGetValue(x.Name, out bool w) && w));
        string moridia = ZilleCampaign.TownTile("Fort Moridia");
        Variables.Set(VarMoridia, moridia == null || !ZilleCampaign.IsEnemy(owners, moridia));
        Variables.Set(VarOurDead, playerDead);
        Variables.Set(VarTheirDead, enemyDead);

        bool lostOurOwn = RizianCities.Any(c => Variables.GetBool(LostVar(c)));
        bool lostCity = lost.Any(ZilleCities.Contains);
        Variables.Set(VarSetback, !first && (lostOurOwn || lostCity || tier == 2));
        Variables.Set(VarSetbackWhy, lostOurOwn ? "town" : lostCity ? "city" : "men");
        Variables.Set(VarExtraTaken, (lastWon || aimPart.Count > 0) && extras.Count > 0);

        // The war plan, carried onto the next objective (and how it was carried onto the last one).
        Approach form = Form(WarPlan, next.Id, out string adapt);
        Variables.Set(VarForm, form.ToString());
        Variables.Set(VarAdapt, adapt);
        Variables.Set(VarLastAdapt, k > 0 ? ZilleCampaign.Str(VarOpAdapt) : string.Empty);

        // One matter per progress meeting, in rotation, so no two meetings run the same way.
        int n = Math.Max(Variables.GetInt(VarMeetings), k);
        Variables.Set(VarMatter, Variables.GetBool(VarWaited) ? "Rest" : (n % 3) switch { 1 => "Morale", 2 => "Supply", _ => "Reinforce" });

        LapseStandingOrders();
    }

    /// <summary>
    /// The k-th phase's cities won and lost, its aim as it stood, and the districts won and lost. The cities and the aim come from
    /// ZilleCampaign's per-phase record through <see cref="Front.Of"/>, which also reads older saves; the districts come from the
    /// map the phase started from, while it is kept (until the next phase is set up).
    /// </summary>
    private static (List<string> gained, List<string> lost, string aim, int tilesGained, int tilesLost) LastPhaseFacts(int k, ObjectiveInfo info, bool won)
    {
        if (k <= 0)
        {
            return (new List<string>(), new List<string>(), string.Empty, 0, 0);
        }

        // The start map is the last phase's while no later phase has been set up.
        bool mapFits = ZilleCampaign.CurrentOperation().k == k;
        Dictionary<string, bool> before = ZilleCampaign.OwnersAtStart(), now = ZilleCampaign.CurrentOwners();
        int tg = 0, tl = 0;
        if (mapFits)
        {
            foreach ((string tile, bool ours) in now)
            {
                bool was = before.TryGetValue(tile, out bool w) && w;
                tg += ours && !was ? 1 : 0;
                tl += !ours && was ? 1 : 0;
            }
        }

        // The cities and the aim as every other reader sees them (Front reads an older save's phases the same way for all).
        Front.Phase ph = Front.Of(k);
        return ph != null
            ? (ph.Gained, ph.Lost, ph.Aim, tg, tl)
            : (new List<string>(), new List<string>(), info?.Target ?? string.Empty, tg, tl);
    }

    /// <summary>
    /// The council has given its order and nothing that belongs before the war is left: open the war table, or, when the King
    /// has given the General Staff full authority, have the Staff fight the phase off the map (<see cref="AutoResolve"/>). The
    /// Staff's phase marks the turn's operation as done (LastOperationTurn) and never sets OperationReady, so nothing waits
    /// for a war table that will not open.
    /// </summary>
    private static void OpenWarTable(int turn)
    {
        if (Variables.GetInt(VarOrderTurn) != turn || Variables.GetInt(WarFlow.VarLastOperationTurn) >= turn ||
            Variables.GetBool(WarFlow.VarOperationReady) || PrePending() || ZilleCampaign.Available().Count == 0)
        {
            return;
        }

        if (Variables.GetBool(VarDelegated))
        {
            AutoResolve.Run(turn);
            return;
        }

        if (ZilleOperation.BuildNext(out WarFragmentData frag))
        {
            Variables.Set(WarFlow.VarLastOperationTurn, turn);
            Variables.Set(WarFlow.VarOperationReady, true);
            Reinjected.Add($"{ZilleCampaign.OperationsDone + 1}:{turn}");
            WarProbe.InjectWarFragment(frag);
        }
    }

    /// <summary>
    /// An operation was ordered but its fragment is gone: the game was reloaded, or the turn ended before the war table
    /// was played (the operation is still "ready" on a later turn). Put it back, once per turn, once nothing that belongs
    /// before the war is pending. Without this the campaign would wait forever (the council is not offered while an
    /// operation is ready).
    /// </summary>
    private static void Reinject(int turn)
    {
        int k = ZilleCampaign.OperationsDone + 1;
        string key = $"{k}:{turn}";
        if (!Variables.GetBool(WarFlow.VarOperationReady) || Reinjected.Contains(key) ||
            GameState.StoryFragmentExistsInCurrentStep(ZilleOperation.FragmentName(ZilleCampaign.PhaseForTurn(turn))) || PrePending())
        {
            return;
        }

        Reinjected.Add(key);
        if (ZilleCampaign.Available().Count == 0)
        {
            Variables.Set(WarFlow.VarOperationReady, false);
            return;
        }

        if (ZilleOperation.BuildNext(out WarFragmentData frag))
        {
            Core.Log.Msg($"Re-opening the war table for operation {k} (turn {turn}).");
            Variables.Set(WarFlow.VarLastOperationTurn, turn);
            WarProbe.InjectWarFragment(frag);
        }
    }

    private static void EnsureNumbers()
    {
        foreach (string v in new[]
                 {
                     "RiziaDLC.Army_Unit_Infantry_Total", "RiziaDLC.Army_Unit_Support_Total", "RiziaDLC.Army_Unit_Tank_Total",
                     "RiziaDLC.Army_Unit_Marine_Total", "RiziaDLC.Army_Unit_Ship_Total", "RiziaDLC.Army_Unit_Submarine_Total",
                     "RiziaDLC.Resources_Military_Equipment", VarDoneTurn, VarOrderTurn, VarHeldTurn, WarFlow.VarLastOperationTurn,
                     ZilleCampaign.VarStrength, VarGarrTold, VarBarrages, VarLastPhase, PhaseResume.VarLanded,
                 })
        {
            Il2CppPixelCrushers.DialogueSystem.Lua.Run($"if Variable[\"{v}\"] == nil then Variable[\"{v}\"] = 0 end");
        }

        if (Variables.GetInt(ZilleCampaign.VarStrength) <= 0)
        {
            ZilleCampaign.Strength = ZilleCampaign.DefaultStrength;
        }
    }

    // ------------------------------------------------------------------ Lua conditions

    private static string Num(string v) => $"({V(v)} or 0)";
    private static string Is(string v) => $"{V(v)} == true";
    private static string IsNot(string v) => $"{V(v)} ~= true";
    private static string And(params string[] c) => string.Join(" and ", c.Where(x => !string.IsNullOrEmpty(x)).Select(x => $"({x})"));
    private static string Not(string c) => $"not ({c})";

    private const string LucitaHere = "Variable[\"RiziaDLC.Lucita_Arrested\"] ~= true and Variable[\"RiziaDLC.Lucita_Executed\"] ~= true " +
                                      "and Variable[\"RiziaDLC.Council_Security_Lucita\"] ~= false and Variable[\"" + EarlyT6.VarLucitaArrestedMidWar + "\"] ~= true";
    private const string HugoHere = "Variable[\"RiziaDLC.Hugo_Resigned\"] ~= true and Variable[\"RiziaDLC.Hugo_Arrested\"] ~= true " +
                                    "and Variable[\"RiziaDLC.Hugo_Executed\"] ~= true";
    private const string LaurentoHere = "Variable[\"RiziaDLC.Council_Foreign_Vina\"] ~= true and Variable[\"RiziaDLC.Council_Foreign_Empty\"] ~= true";
    private const string ElenaHere = "Variable[\"RiziaDLC.Council_Treasury_Rusty\"] ~= true and Variable[\"RiziaDLC.Council_Treasury_Daria\"] ~= true " +
                                     "and Variable[\"RiziaDLC.Council_Treasury_Empty\"] ~= true";
    private const string VinaHere = "Variable[\"RiziaDLC.Vina_OnCouncil\"] == true";

    // Taddeus only sits in once vanilla has brought him back (the Pales briefing) or made him war councilor.
    private const string TaddeusHere = "(Variable[\"RiziaDLC.War_Happened\"] == true or Variable[\"RiziaDLC.Council_Security_Taddeus\"] == true) " +
                                       "and Variable[\"RiziaDLC.Taddeus_Arrested\"] ~= true and Variable[\"RiziaDLC.Taddeus_Executed\"] ~= true";

    private static string First => $"{V(VarKind)} == 1";
    private static string Later => $"{V(VarKind)} ~= 1";
    private static string Fought => $"{Num(VarFought)} > 0";
    private static string Eq(string v, string value) => $"{V(v)} == \"{value}\"";
    private static string PlanIs(Approach a) => Eq(VarApproach, a.ToString());
    private static string FormIs(Approach a) => Eq(VarForm, a.ToString());

    /// <summary>The King picks the war plan: at the first council, or (old saves) whenever none was ever chosen.</summary>
    private static string ChoosePlan => $"({First}) or {V(VarApproach)} == nil or {V(VarApproach)} == \"\"";
    private static string Obj(Objective o) => $"{V(VarObjective)} == \"{o}\"";
    private static string Equip(int n) => $"{Num("RiziaDLC.Resources_Military_Equipment")} >= {n}";
    private static string Lever(SupplyWar.Lever l) => $"{Num(SupplyWar.Count(l))} > 0";

    private const string Embargo =
        "Variable[\"RiziaDLC.Situation_Diplomacy_Rumburg_HighEnergyExport\"] == true or " +
        "Variable[\"RiziaDLC.Situation_Diplomacy_Rumburg_AverageEnergyExport\"] == true or (Variable[\"ZilleWar.Lever_Embargo\"] or 0) > 0";

    private static string Strength => Num(ZilleCampaign.VarStrength);

    /// <summary>Holding skips this turn's phase; there is nothing to wait for before the last one.</summary>
    private static string CanHold => $"{Num(VarPhase)} < {ZilleCampaign.LastPhase}";

    // Turn 5, when EarlyT5 has not already held its own, fuller council scene: the Royal Council sits in.
    private const string T5Council = "Variable[\"ZilleWar.Council_Turn\"] == 5 and Variable[\"ZilleWar.E5_CouncilOffered\"] ~= true";
    private static string FleetSplit => And(Is("RiziaDLC.Diplomacy_Pales_Military_BlockDrillship"), IsNot(VarFleetRecalled));
    private const int BarrageCost = 500;

    // ------------------------------------------------------------------ helpers

    /// <summary>A line that only plays when <paramref name="cond"/> holds; otherwise the conversation moves straight on.</summary>
    private static void Opt(string name, string speaker, string text, string cond, string next, string script = null)
    {
        t.Logic(name, new[] { name + "_Say", next });
        t.Line(name + "_Say", speaker, text, new[] { next }, condition: cond, script: script);
    }

    /// <summary>Lucita's line, spoken by General Robles Azaro when she is not on the council (arrested, replaced).</summary>
    private static void Intel(string name, string text, string[] next, string cond = null, string carlosText = null)
    {
        t.Logic(name, new[] { name + "_L", name + "_C" }, condition: cond);
        t.Line(name + "_L", Lucita, text, next, condition: LucitaHere);
        t.Line(name + "_C", Carlos, carlosText ?? text, next, condition: Not(LucitaHere));
    }

    /// <summary>Optional Lucita/Carlos line: plays when cond holds, otherwise skipped.</summary>
    private static void IntelOpt(string name, string text, string cond, string next, string carlosText = null, string script = null)
    {
        t.Logic(name, new[] { name + "_L", name + "_C", next });
        t.Line(name + "_L", Lucita, text, new[] { next }, condition: And(cond, LucitaHere), script: script);
        t.Line(name + "_C", Carlos, carlosText ?? text, new[] { next }, condition: And(cond, Not(LucitaHere)), script: script);
    }

    /// <summary>The first variant whose condition holds (the last one should have none).</summary>
    private static void Pick(string name, string speaker, string next, params (string cond, string text)[] variants)
    {
        t.Logic(name, variants.Select((_, i) => $"{name}_{i}").ToArray());
        for (int i = 0; i < variants.Length; i++)
        {
            t.Line($"{name}_{i}", speaker, variants[i].text, new[] { next }, condition: variants[i].cond);
        }
    }

    /// <summary>Every non-empty subset of the items, each in the items' order.</summary>
    private static IEnumerable<List<string>> Subsets(IList<string> items)
    {
        for (int mask = 1; mask < 1 << items.Count; mask++)
        {
            yield return items.Where((_, i) => (mask & (1 << i)) != 0).ToList();
        }
    }

    /// <summary>A node-name-safe key for a city list ("Auremina and Nanta" becomes "AureminaNanta").</summary>
    private static string Key(string names) => new string(names.Replace(" and ", string.Empty).Where(char.IsLetter).ToArray());

    private static string Plural(string names) => names.Contains(" and ") ? "are" : "is";

    private static string Result(string r) => Eq(VarLastResult, r);
    private static string AimWas(string aim) => Eq(VarLastAim, aim);
    private static string AimIs(string aim) => Eq(VarNextAim, aim);

    // ------------------------------------------------------------------ the conversation

    private static void BuildConversation()
    {
        t = new Talk(Conv, "ZilleWar.Council.");
        string reset = Set(AskedForces, "false") + Set(AskedGarrison, "false") + Set(AskedFronts, "false") + Set(HubVisited, "false") +
                       Set(AskedSea, "false") + Set(AskedNext, "false") + Set(AskedLast, "false") + Set(AskedWhy, "false") + Set(AskedLine, "false") +
                       Set(VarBombard, "false") +
                       // The war plan and the fleet's opening posture are set at the first council only, then carried on. The plan
                       // is cleared, not defaulted: it is written only when the King chooses it, so a council that never reached
                       // the choice offers it again (ChoosePlan), and the operation reads an empty plan as Direct (WarPlan).
                       // Who commands is asked at every council and kept until the King changes it (Command); a new war starts with the King.
                       $"if {First} then " + Set(VarApproach, "\"\"") + Set(VarNavy, "\"\"") + Set(VarSubsOut, "false") + Set(VarDelegated, "false") + "end; ";
        string conversants =
            $"AddConversant(\"{Carlos}\"); " +
            $"if {LucitaHere} then AddConversant(\"{Lucita}\") end; " +
            $"if {TaddeusHere} then AddConversant(\"{Taddeus}\") end; " +
            $"if ({First} or ({T5Council})) then " +
            $"if {HugoHere} then AddConversant(\"{Hugo}\") end; if {ElenaHere} then AddConversant(\"{Elena}\") end; " +
            $"if {VinaHere} then AddConversant(\"{Vina}\") end; end; " +
            $"if {LaurentoHere} then AddConversant(\"{Laurento}\") end; ";
        t.Logic("Start", new[] { "Truce", "Open1", "Open1Balcony", "Open2Quiet", "Open2Held" }.Concat(OpenMap()).ToArray(), hooks: AtStart(Conv), script: reset + conversants);

        // The war ended earlier this turn (a ceasefire was accepted on the telephone): the briefing becomes a short stand-down.
        t.Line("Truce", Narrator,
            "Word had reached the generals before I did. The maps still covered the table, untouched, not a hand near the pointers.",
            new[] { "Truce2" }, condition: $"Variable[\"{WarState.VarActive}\"] ~= true or Variable[\"{WarFlow.VarCeasefire}\"] == true");
        t.Line("Truce2", Carlos,
            "\"Stand-down orders went out an hour ago, Your Majesty. Every unit holds in place, no firing unless fired upon. Provided " +
            "the Wehzeks keep their word, the guns will stay silent tonight.\"",
            new[] { "Truce3" });
        t.Choice("Truce3", "\"Make sure they do. And keep a tight leash on ours.\"", new[] { "End" });

        Arrival();
        PoliticsFirst();
        ResultsAndPolitics();
        Assessment();
        PushOrHold();
        IntelReadout();
        Matters();
        Briefing();
        Objectives();
        ChooseWarPlan();
        CarryOn();
        FleetAndBarrage();
        Closing();

        t.End();
        t.Register();
    }

    /// <summary>
    /// The map at a progress meeting, as the last phase really left it: cities lost back, our own towns overrun, part of the aim
    /// taken, a city won off the plan, the aim missed (with ground gained, lost or neither), the hills taken, or a plain advance.
    /// Returns the lines' names in the order they are tried.
    /// </summary>
    private static IEnumerable<string> OpenMap()
    {
        var names = new List<string>();
        const string music = "PlaySceneMusic(Security);";
        string fought = And(Later, Fought, IsNot(VarWaited));
        void L(string name, string cond, string text)
        {
            names.Add(name);
            t.Line(name, Narrator, text, new[] { "Open2b" }, condition: cond == null ? fought : And(fought, cond), sequence: music);
        }

        foreach (string lost in Subsets(ZilleCities).Select(ZilleCampaign.JoinNames))
        {
            L($"Open2LostG{Key(lost)}", And(Eq(VarLostZList, lost), Is(VarGainedAny)),
                $"Someone had reworked the map in the Council Chambers, and the news ran both ways. Golden tokens had pushed ahead " +
                $"in some sectors, yet silver ones were planted back in {lost}.");
            L($"Open2Lost{Key(lost)}", Eq(VarLostZList, lost),
                $"The Council Chambers map had turned against us. Silver tokens sat over {lost} once more, and every officer in " +
                $"the room found somewhere else on the table to look.");
        }

        string ourTownLost = string.Join(" or ", RizianCities.Select(c => $"({Is(LostNowVar(c))})"));
        L("Open2SetbackG", And(ourTownLost, Is(VarGainedAny)),
            "The map in the Council Chambers barely resembled the one I had left. Several golden tokens had pushed forward, others " +
            "had been swept clean off the board, and silver ones now sat on our side of the line.");
        L("Open2Setback", ourTownLost,
            "One glance at the Council Chambers map was enough to sour the room. The lines had shifted against us, leaving silver " +
            "tokens sitting squarely on our side of the border.");
        L("Open2PartNanta", And(Result("partial"), AimWas("Isor and Nanta"), Eq(VarLastPart, "Nanta")),
            "A golden flag finally stood over Nanta on the Council Chambers map. Out on the west coast, though, silver tokens " +
            "still hemmed in Isor.");
        L("Open2PartIsor", And(Result("partial"), AimWas("Isor and Nanta"), Eq(VarLastPart, "Isor")),
            "At last a golden flag marked Isor on the Council Chambers map. Up on the north coast, though, Nanta stayed hemmed " +
            "in by silver.");
        foreach (string extra in Subsets(ZilleCities).Select(ZilleCampaign.JoinNames))
        {
            L($"Open2Other{Key(extra)}", And(Result("other"), Eq(VarExtraList, extra)),
                $"The Council Chambers map showed gains the Staff had never drawn up. Golden flags now flew over {extra}, while " +
                $"our actual objective sat stubbornly ringed in silver.");
        }

        L("Open2OtherOwn", Result("other"),
            "The map in the Council Chambers showed fresh movement, if not the kind we had hoped for. Golden tokens had clawed " +
            "back ground on our side of the border, yet silver still ringed the objective.");
        L("Open2Extra", Is(VarExtraTaken),
            "The Staff had redrawn the Council Chambers map twice since my last visit: first for the objective we ordered, and " +
            "a second time for all the ground our columns swept up beyond it.");
        L("Open2Pushed", And(Result("missed"), Eq(VarLastGround, "lost")),
            "The Council Chambers map offered no comfort. Our golden tokens sat farther back than where I had left them, and not " +
            "a single town had changed hands.");
        L("Open2Still", And(Result("missed"), Eq(VarLastGround, "none")),
            "A month of fighting had barely left a mark on the Council Chambers map. The front traced the same stubborn line as " +
            "before, and not one town had traded flags.");
        L("Open2MissedZ", And(Result("missed"), Eq(VarLastObjective, "Harbor")),
            "Little had moved on the Council Chambers map. Our golden tokens had reached the river below Zille and stopped dead, " +
            "facing the silver ring still tight around the city.");
        L("Open2MissedA", And(Result("missed"), Eq(VarLastObjective, "Wall")),
            "On the Council Chambers map, our golden tokens had clawed their way into the foothills only to stall short of Auremina. " +
            "The new front was sketched in faint pencil, as if no one trusted it to hold.");
        foreach (string aim in new[] { "Isor and Nanta", "Isor", "Nanta" })
        {
            L($"Open2MissedP{Key(aim)}", And(Result("missed"), AimWas(aim)),
                $"On the Council Chambers map, our golden tokens had pushed up the coast road only to grind to a halt outside {aim}. " +
                $"Silver markers still crowded {(aim.Contains(" and ") ? "both ports" : "the port")}.");
        }

        string wallWon = And(Result("won"), Eq(VarLastObjective, "Wall"));
        L("Open2Aure", And(wallWon, Eq(VarPortsLeft, "Isor and Nanta")),
            "On the Council Chambers map, our golden tokens had finally climbed into the hills. What remained of the silver clung " +
            "to the northern coast, bunched around Isor and Nanta.");
        L("Open2AureIsor", And(wallWon, Eq(VarPortsLeft, "Isor")),
            "Our golden tokens had climbed into the hills on the Council Chambers map. All that remained of the silver huddled " +
            "out on the west coast, around Isor.");
        L("Open2AureNanta", And(wallWon, Eq(VarPortsLeft, "Nanta")),
            "Golden tokens now held the hills on the Council Chambers map. The last cluster of silver clung to the north coast, " +
            "holding around Nanta.");
        names.Add("Open2");
        t.Line("Open2", Narrator,
            "The Council Chambers map wore a new face since my last visit. Golden tokens had surged across the border, driving " +
            "the silver ones back toward the northern coast.",
            new[] { "Open2b" }, sequence: music);
        return names;
    }

    private static void Arrival()
    {
        // The first council: straight back from Konstantium.
        t.Line("Open1", Narrator,
            "Hardly a word passed on the flight back from Kyrute, and the night at Qalus felt longer still. Nobody wanted to be " +
            "the first to say aloud what we had done.",
            new[] { "Open1b" }, condition: And(First, AnDeclaration.LuaAtTheAn), sequence: "PlaySceneMusic(Security);");
        // The second route: the King declared war from the balcony of Palas Rezna the morning after Konstantium (DeclarationSpeech).
        t.Line("Open1Balcony", Narrator,
            "The balcony had left my throat raw, and a long night at Qalus had not helped. Hardly anyone spoke in the car on the " +
            "ride back. The word was out now, spoken before the whole city, and past all taking back.",
            new[] { "Open1b" }, condition: And(First, AnDeclaration.LuaFromBalcony), sequence: "PlaySceneMusic(Security);");
        t.Line("Open1b", Narrator,
            "By the time I reached Palas Rezna, the Council Chambers had become a war room. My councilors lined one wall like " +
            "spectators while the generals owned the floor, hunched over a map of Zille thick with golden and silver tokens.",
            new[] { "Salute" });

        // Later councils: the map has changed (or, if no offensive has been fought yet, it has not).
        t.Line("Open2Quiet", Narrator,
            "Nothing had changed on the Council Chambers map since I last saw it. Our golden tokens still waited on our side of " +
            "the border, and the silver line opposite had not budged an inch.",
            new[] { "Open2b" }, condition: And(Later, Not(Fought)), sequence: "PlaySceneMusic(Security);");
        // Each progress meeting finds the map changed in its own way: held, overrun, short of the aim, or past it.
        t.Line("Open2Held", Narrator,
            "A full month had passed without a single piece shifting on the Council Chambers map. Someone had dusted the board, " +
            "leaving our golden tokens right where the last phase ended.",
            new[] { "Open2b" }, condition: And(Later, Fought, Is(VarWaited)), sequence: "PlaySceneMusic(Security);");
        // the King refused Smolak's ceasefire on the telephone earlier in this step (ReactionsHome)
        t.Logic("Open2b", new[] { "RefusedSmolak", "RefusedSmolakN", "Open2c" });
        t.Line("RefusedSmolak", Carlos, ReactionsHome.CouncilRefusalTook, new[] { "Open2c" },
            condition: And(ReactionsHome.LRefusedToday, ReactionsHome.LTookCity));
        t.Line("RefusedSmolakN", Carlos, ReactionsHome.CouncilRefusalNone, new[] { "Open2c" },
            condition: And(ReactionsHome.LRefusedToday, Not(ReactionsHome.LTookCity)));
        t.Logic("Open2c", new[] { "Open2Laurento3", "Open2Laurento", "Salute" });
        t.Line("Open2Laurento3", Narrator,
            "Laurento Esquibel sat at the far end of the table. His folder of cables from Konstantium had grown a good deal thicker since last month.",
            new[] { "Salute" }, condition: And(LaurentoHere, $"{Num(VarPhase)} >= 3"));
        t.Line("Open2Laurento", Narrator,
            "Laurento Esquibel sat at the far end of the table with a folder of cables from Konstantium, looking as if he would rather be anywhere else.",
            new[] { "Salute" }, condition: LaurentoHere);

        t.Logic("Salute", new[] { "SaluteFirst", "SaluteLast", "SaluteLater" });
        t.Line("SaluteLast", Narrator,
            "Every face in the room knew this was the campaign's last briefing. Boots snapped together as I walked in, and Carlos " +
            "did not bother waiting for anyone to sit.", new[] { "Taddeus" }, condition: $"{Num(VarPhase)} >= 3");
        t.Line("SaluteFirst", Narrator, "The low murmur died the instant I crossed the threshold, and every officer snapped to " +
                                        "attention.",
            new[] { "SaluteA", "SaluteB", "SaluteC" }, condition: First);
        t.Line("SaluteLater", Narrator, "The officers snapped to attention as I walked in. Carlos was already posted by the map, " +
                                        "the month's reports tucked under one arm.",
            new[] { "Taddeus" });
        t.Choice("SaluteA", "I saluted.", new[] { "SaluteA2" }, menu: "Salute.");
        t.Line("SaluteA2", Narrator, "Every hand in the room snapped up in sharp answer.", new[] { "Taddeus" });
        t.Choice("SaluteB", "\"At ease.\"", new[] { "SaluteB2" });
        t.Line("SaluteB2", Narrator, "Stiff shoulders eased a fraction. Nobody sat.", new[] { "Taddeus" });
        t.Choice("SaluteC", "\"Enough ceremony. Let's begin.\"", new[] { "SaluteC2" });
        t.Line("SaluteC2", Carlos, "\"Your Majesty.\"", new[] { "Taddeus" });

        t.Logic("Taddeus", new[] { "TaddeusFirst", "TaddeusLast", "TaddeusLater", "Carlos" });
        t.Line("TaddeusLast", Narrator,
            "Taddeus Azaro had asked to be wheeled right up beside the map. He had not spoken a word since arriving, his eyes " +
            "fixed on the line where our last phase had stopped.", new[] { "Carlos" }, condition: And(TaddeusHere, $"{Num(VarPhase)} >= 3"));
        t.Line("TaddeusFirst", Narrator,
            "Someone had wheeled General Taddeus Azaro to the head of the table. He lifted a shaking hand in salute, his eyes " +
            "never once leaving the map.",
            new[] { "Carlos" }, condition: And(First, TaddeusHere));
        t.Line("TaddeusLater", Narrator, "Taddeus Azaro held his usual place at the head of the table, never having missed a briefing " +
                                         "since the war began.",
            new[] { "Carlos" }, condition: TaddeusHere);

        t.Logic("Carlos", new[] { "Carlos1", "Carlos1Balcony", "Pol2" });
        t.Line("Carlos1", Narrator,
            "General Carlos Robles Azaro, Commander of the Armed Forces, stepped up to the map. From the moment the first cable " +
            "hit from Konstantium, he had run the mobilization out of this room.",
            new[] { "Carlos2" }, condition: And(First, AnDeclaration.LuaAtTheAn));
        t.Line("Carlos1Balcony", Narrator,
            "General Carlos Robles Azaro, Commander of the Armed Forces, stepped up to the map. The instant I came back inside " +
            "from the balcony, he had taken over this room to drive the mobilization.",
            new[] { "Carlos2" }, condition: And(First, AnDeclaration.LuaFromBalcony));
        t.Line("Carlos2", Carlos,
            "\"Your Majesty. The northern army group stands mobilized. Our divisions are staged at Dapalle and Mave Nortus, and " +
            "the fleet is clearing harbor at Sallabes. Give the word, and we cross the border within forty-eight hours.\"",
            new[] { "Pol1" });
    }

    /// <summary>The first council, the morning after Konstantium: the Royal Council has its say before the generals.</summary>
    private static void PoliticsFirst()
    {
        string anyone = $"({HugoHere}) or ({LaurentoHere}) or ({ElenaHere}) or ({VinaHere})";
        t.Logic("Pol1", new[] { "Pol1Hugo", "Pol1HugoBalcony", "Pol1HugoNone", "Intel" });
        t.Line("Pol1Hugo", Hugo,
            "\"A moment before the generals begin, Your Majesty. Word beat you back to Porte Drazon. By nightfall crowds had gathered " +
            "at the palace gates, singing the anthem with a fervor I have not heard since your father's reign.\"",
            new[] { "Pol1Laur" }, condition: And(HugoHere, AnDeclaration.LuaAtTheAn));
        t.Line("Pol1HugoBalcony", Hugo,
            "\"A moment before the generals begin, Your Majesty. That crowd from the gardens never truly went home. When we drove " +
            "back from Qalus, they were still at the gates, singing the anthem with a fervor I have not heard since your father's " +
            "reign.\"",
            new[] { "Pol1Laur" }, condition: And(HugoHere, AnDeclaration.LuaFromBalcony));
        t.Line("Pol1HugoNone", Narrator, "My councilors had stayed up for my return. They barely let the generals finish saluting " +
                                         "before cutting in.",
            new[] { "Pol1Laur" }, condition: And(Not(HugoHere), anyone));

        // From the podium, Smolak walked out of the session; from the balcony, the delegations had heard the King's answer in the hall
        // the day before (patience, or a warning) and then read of the war in the morning papers.
        t.Logic("Pol1Laur", new[] { "Pol1Laur_Say", "Pol1Laur_Patience", "Pol1Laur_Warned", "Pol1Elena" });
        t.Line("Pol1Laur_Say", Laurento,
            "\"There was rather less singing in Konstantium, Your Majesty. President Smolak walked out of the session, and the " +
            "Security Committee sat until midnight without agreeing on a censure. That much is good news. The less comforting " +
            "part is that they meet again next week, and the week after, for as long as this war lasts.\"",
            new[] { "Pol1Elena" }, condition: And(LaurentoHere, AnDeclaration.LuaAtTheAn));
        t.Line("Pol1Laur_Patience", Laurento,
            "\"There was rather less singing in Konstantium, Your Majesty. Half the delegations heard you preach patience one " +
            "day and opened their papers to a war the next, and they have made sure everyone knows it. The Security Committee " +
            "sat until midnight without agreeing on a censure. That much is good news. The catch is that they will meet again " +
            "next week, and every week after, for as long as this war lasts.\"",
            new[] { "Pol1Elena" }, condition: And(LaurentoHere, AnDeclaration.LuaFromBalcony, DeclarationSpeech.LuaOfferedPatience));
        t.Line("Pol1Laur_Warned", Laurento,
            "\"There was rather less singing in Konstantium, Your Majesty. Every delegation in the hall heard your warning, yet " +
            "not one of them believed you would make good on it the very next morning. The Security Committee sat until midnight " +
            "without agreeing on a censure. That much is good news. The catch is that they meet again next week, and every week " +
            "after, for as long as this war lasts.\"",
            new[] { "Pol1Elena" }, condition: And(LaurentoHere, AnDeclaration.LuaFromBalcony, Not(DeclarationSpeech.LuaOfferedPatience)));
        Opt("Pol1Elena", Elena,
            "\"And for as long as it lasts, it will cost us. The mobilization alone has eaten what I had set aside for the winter. I'll find the " +
            "money, Your Majesty. I would only ask the generals to remember that every shell has a price.\"",
            ElenaHere, "Pol1Vina");
        Opt("Pol1Vina", Vina,
            "\"Has anyone asked the people of Zille what they want? The Rizians there, and the Wehzeks too. They're the ones who will be under the shells.\"",
            VinaHere, "Pol1HugoVina", script: Set(VarVinaAsked, "true"));
        Opt("Pol1HugoVina", Hugo,
            "\"They have been asking since the lease expired, Your Highness. His Majesty has finally answered them.\"",
            And(VinaHere, HugoHere), "Pol1ReplyGate");
        // A node offers either lines or choices, never both: Dialogue System plays a valid line before any choice.
        t.Logic("Pol1ReplyGate", new[] { "Pol1Reply", "Intel" });
        t.Logic("Pol1Reply", new[] { "Pol1R1", "Pol1R2", "Pol1R3" }, condition: anyone);
        t.Choice("Pol1R1", "\"Wehlen chose this war the day it refused to return what belongs to us.\"", new[] { "Pol1R1b" });
        t.Line("Pol1R1b", Narrator, "No one spoke against it. Around the table, a few slow nods followed.", new[] { "Intel" });
        t.Choice("Pol1R2", "\"I hear every word of it. And the only real cure for all of those worries is a short war.\"", new[] { "Pol1R2b" });
        t.Line("Pol1R2b", Carlos, "\"Then we shall keep it brief, Your Majesty.\"", new[] { "Intel" });
        t.Choice("Pol1R3", "\"That debate is over. General, proceed.\"", new[] { "Pol1R3b" });
        t.Line("Pol1R3b", Narrator, "Silence fell along the councilors' chairs. Carlos cleared his throat and turned back to the " +
                                    "map.", new[] { "Intel" });
    }

    /// <summary>Later councils: the last operation's result, and (Turn 5) the Royal Council's view of the war.</summary>
    private static void ResultsAndPolitics()
    {
        // Turn 5: the council sits in. This is what the player sees where vanilla had the Wehlen trade talks.
        string t5 = T5Council;
        t.Logic("Pol2", new[] { "Pol2Open", "Res" });
        t.Line("Pol2Open", Narrator,
            "The Royal Council had requested seats at the briefing. They filed into the chairs along the wall while the generals " +
            "made a show of not minding.",
            new[] { "Pol2Laur" }, condition: And(t5, $"({HugoHere}) or ({LaurentoHere}) or ({ElenaHere}) or ({VinaHere})"));
        Opt("Pol2Laur", Laurento,
            "\"The Security Committee met again on Tuesday, Your Majesty. Valgsland tabled a censure of our declaration, and it failed, just as " +
            "Smolak's protocol failed before it. Konstantium has now failed to agree on Zille twice in one month. I am not yet sure whether to " +
            "call that a victory.\"",
            LaurentoHere, "Pol2Elena");
        Opt("Pol2Elena", Elena,
            "\"Before all this, Smolak was going to offer us his oil for our gold. Now we buy our oil from someone else at twice the price, and " +
            "the army burns it faster than the rest of the country put together.\"",
            ElenaHere, "Pol2Elena2");
        Opt("Pol2Elena2", Elena,
            "\"And we are still sending our own energy north to Thornbourgh under the Rumburg contract. I'd like that remembered the next time " +
            "the Queen calls to ask for a favor.\"",
            And(ElenaHere, "Variable[\"RiziaDLC.Situation_Diplomacy_Rumburg_HighEnergyExport\"] == true or " +
                           "Variable[\"RiziaDLC.Situation_Diplomacy_Rumburg_AverageEnergyExport\"] == true"), "Pol2Hugo");
        Opt("Pol2Hugo", Hugo,
            "\"The House of Delegates met yesterday. Baroness de Rava and her party are delighted. The Brenas members are not. Half of them " +
            "have family on the other side of the Zille line.\"",
            HugoHere, "Pol2Vina");
        t.Logic("Pol2Vina", new[] { "Pol2Vina1", "Pol2Vina2", "Pol2Reply" });
        t.Line("Pol2Vina1", Vina,
            "\"I asked whether anyone cared what the people of Zille wanted. They're answering us now, Father. From their cellars.\"",
            new[] { "Pol2Reply" }, condition: And(VinaHere, Is(VarVinaAsked)));
        t.Line("Pol2Vina2", Vina,
            "\"The people of Zille are huddled in their cellars, Father. Rizians and Wehzeks alike. Does a single soul in this " +
            "room plan to ask what they want?\"",
            new[] { "Pol2Reply" }, condition: And(VinaHere, IsNot(VarVinaAsked)));
        t.Logic("Pol2Reply", new[] { "Pol2R1", "Pol2R2" });
        t.Choice("Pol2R1", "\"Every day we argue in this room is another day in those cellars. Let's end it quickly.\"", new[] { "Pol2R1b" });
        t.Logic("Pol2R1b", new[] { "Pol2R1HV", "Pol2R1N" });
        t.Line("Pol2R1HV", Narrator, "Hugo murmured his assent. Vina turned her eyes away.", new[] { "Res" }, condition: And(HugoHere, VinaHere));
        t.Line("Pol2R1N", Narrator, "Several heads nodded along the wall, and no one pressed the point.", new[] { "Res" });
        t.Choice("Pol2R2", "\"Noted, all of you. Now let the generals brief us.\"", new[] { "Res" });

        // The result of the last operation (nothing to report while no offensive has been fought yet).
        t.Logic("Res", new[] { "ResHeld", "ResSay", "ResWaited" });
        // After a month's hold there is no new result to report, only the quiet.
        t.Logic("ResHeld", new[] { "ResHeldL", "ResHeldC" }, condition: And(Fought, Is(VarWaited)));
        t.Logic("ResHeldL", new[] { "ResWaited" }, condition: LucitaHere);
        t.Line("ResHeldC", Carlos,
            "\"All quiet along the front since the halt, Your Majesty. Patrols, a handful of night raids, and nothing else but " +
            "the weather. Our men got their rest, though I'm afraid the Wehzeks got theirs too.\"", new[] { "ResTwoWars" });
        t.Logic("ResSay", new[] { "ResSayPick" }, condition: Fought);
        Pick("ResSayPick", Carlos, "ResWhat",
            ($"{Num(VarLastPhase)} >= 2", "\"Your Majesty. The second phase has closed. Here is where the line stands.\""),
            (null, "\"Your Majesty. The dispatches from our first phase have arrived.\""));
        string lastObj(string o) => $"{V(VarLastObjective)} == \"{o}\"";
        string won = Result("won"), missedAim = And(Not(Result("won")), Not(Result("partial")));
        string again = $"{Num(VarFought)} >= 2";
        var what = new List<string>();
        void R(string name, string cond, string text)
        {
            what.Add(name);
            t.Line(name, Carlos, text, new[] { "ResExtra" }, condition: cond);
        }

        // The whole aim taken.
        R("ResHarborLate", And(won, lastObj("Harbor"), again),
            "\"Zille is finally ours. It took two phases instead of one, but the harbor, the station and their headquarters are " +
            "firmly in our hands.\"");
        R("ResHarbor", And(won, lastObj("Harbor")),
            "\"Zille has fallen. We hold the harbor, the railway station and the Wehzek headquarters. Their entire southern front " +
            "is cut off from its port.\"");
        string wallWon = And(won, lastObj("Wall"));
        R("ResWall", And(wallWon, Eq(VarPortsLeft, "Isor and Nanta")),
            "\"We have taken Auremina, along with the gold hills. The roads north toward Isor and Nanta lie wide open.\"");
        R("ResWallIsor", And(wallWon, Eq(VarPortsLeft, "Isor")),
            "\"We have taken Auremina and the gold hills with it. The road west to Isor stands clear, and Isor is the last port " +
            "left to them.\"");
        R("ResWallNanta", And(wallWon, Eq(VarPortsLeft, "Nanta")),
            "\"We have taken Auremina and the gold hills with it. The road north to Nanta lies open, and Nanta is the very last " +
            "port they hold.\"");
        R("ResWallAll", wallWon, "\"Auremina is taken, gold hills and all. The mines are back in Rizian hands.\"");
        foreach (string aim in new[] { "Isor and Nanta", "Isor", "Nanta" })
        {
            R($"ResPorts{Key(aim)}", And(won, AimWas(aim)),
                $"\"{aim} {Plural(aim)} in our hands, Your Majesty. Wehlen has not a single port left along that coast for its " +
                $"convoys.\"");
        }

        // Part of the aim.
        R("ResPartNanta", And(Result("partial"), AimWas("Isor and Nanta"), Eq(VarLastPart, "Nanta")),
            "\"We took Nanta, Your Majesty, sealing off the harbor their convoys used. Isor proved harder; its garrison refused " +
            "to crack and stays dug in on the west coast.\"");
        R("ResPartIsor", And(Result("partial"), AimWas("Isor and Nanta"), Eq(VarLastPart, "Isor")),
            "\"Isor fell to us, Your Majesty. Nanta held fast, its coastal batteries still firing, so Wehzek convoys retain one " +
            "harbor to land at.\"");
        // The last port taken while the other one, ours already, was lost: the loss is told next.
        foreach (string port in new[] { "Isor", "Nanta" })
        {
            R($"ResPartOnly{port}", And(Result("partial"), Eq(VarLastPart, port)),
                $"\"{port} has fallen, Your Majesty. The garrison surrendered the port the moment our columns hit the quays.\"");
        }

        // The aim missed, but a city won off the plan.
        foreach (string aim in AimNames)
        {
            string[] aimTowns = aim.Split(" and ");
            foreach (string extra in Subsets(ZilleCities.Where(c => !aimTowns.Contains(c)).ToList()).Select(ZilleCampaign.JoinNames))
            {
                R($"ResOther{Key(aim)}_{Key(extra)}", And(Result("other"), AimWas(aim), Eq(VarExtraList, extra)),
                    $"\"{aim} held against us, Your Majesty. Yet our columns took {extra} instead, and {(Plural(extra) == "are" ? "they are" : "it is")} " +
                    $"ours now.\"");
            }
        }

        // The aim missed: the line pushed back, or not moved at all. A missed aim is a setback in a war that goes on.
        foreach (string aim in AimNames)
        {
            R($"ResBack{Key(aim)}", And(missedAim, AimWas(aim), Eq(VarLastGround, "lost")),
                $"\"We failed to take {aim}, Your Majesty. Their counterattacks shoved us back, leaving our line behind where it " +
                $"stood a month ago.\"");
            R($"ResStill{Key(aim)}", And(Result("missed"), AimWas(aim), Eq(VarLastGround, "none")),
                $"\"We failed to take {aim}, Your Majesty. The front barely budged, and not a single town changed hands.\"");
        }

        R("ResMissZ2", And(missedAim, lastObj("Harbor"), again),
            "\"Zille has denied us a second time, Your Majesty. Our forward lines sit closer than before, yet the harbor and the " +
            "station stay in Wehzek hands.\"");
        R("ResMissZ", And(missedAim, lastObj("Harbor")),
            "\"Zille did not fall. Our columns fought their way to the river crossings and the city's edge, yet the harbor and " +
            "the station remain in Wehzek hands. The next phase launches from ground we now hold.\"");
        R("ResMissA", And(missedAim, lastObj("Wall")),
            "\"Auremina held out. Our troops fought into the foothills and the first mine heads, yet the Wehzeks still hold the " +
            "town and the ridges above it.\"");
        R("ResMissPIsor", And(missedAim, AimWas("Isor")),
            "\"Isor remains in enemy hands, Your Majesty. Our columns reached the coast road, yet the Wehzeks refused to give " +
            "up the port.\"");
        R("ResMissPNanta", And(missedAim, AimWas("Nanta")),
            "\"Nanta remains out of reach, Your Majesty. Our columns sit on the coast road, facing a port and coastal guns still " +
            "firmly in Wehzek hands.\"");
        R("ResMissP", missedAim,
            "\"Both ports refused to crack, Your Majesty. Our columns sit on the coast road, while Isor and Nanta stay locked " +
            "in Wehzek hands.\"");
        R("ResOther", null, "\"Our last push delivered every objective we set for it.\"");
        t.Logic("ResWhat", what.ToArray());

        // Beyond the aim: the cities taken past it, the Zille cities lost back, and our own towns lost, taken back or still occupied.
        var extraNames = new List<string>();
        foreach (string extra in Subsets(ZilleCities).Select(ZilleCampaign.JoinNames))
        {
            string name = $"ResExtra{Key(extra)}";
            extraNames.Add(name);
            bool many = Plural(extra) == "are";
            t.Line(name, Carlos,
                $"\"Better still, our men outran the Staff's own plan. The garrison{(many ? "s" : "")} at {extra} folded the moment " +
                $"{(many ? "they" : "it")} spotted our banners.\"", new[] { "ResLostZZille" }, condition: And(Is(VarExtraTaken), Eq(VarExtraList, extra)));
        }

        t.Logic("ResExtra", extraNames.Append("ResLostZZille").ToArray());
        var lostTexts = new Dictionary<string, string>
        {
            ["Zille"] = "we have lost Zille, Your Majesty. They counterattacked into the city, and the harbor is theirs again.",
            ["Auremina"] = "we have lost Auremina. They came back over the ridges, and the mines are theirs again.",
            ["Isor"] = "we have lost Isor. They came back along the coast road, and the port is theirs again.",
            ["Nanta"] = "we have lost Nanta. Fresh troops came off their ships, and the port is theirs again.",
        };
        for (int i = 0; i < ZilleCities.Length; i++)
        {
            string c = ZilleCities[i], name = $"ResLostZ{Key(c)}";
            string next = i + 1 < ZilleCities.Length ? $"ResLostZ{Key(ZilleCities[i + 1])}" : "ResOwnMaveNortus";
            t.Logic(name, new[] { name + "G", name + "N", next });
            t.Line(name + "G", Carlos, $"\"But {lostTexts[c]}\"", new[] { next }, condition: And(Is(LostNowVar(c)), Is(VarGainedAny)));
            t.Line(name + "N", Carlos, $"\"And {lostTexts[c]}\"", new[] { next }, condition: Is(LostNowVar(c)));
        }

        var ownLost = new Dictionary<string, string>
        {
            ["Mave Nortus"] = "\"While our columns pressed west, the enemy drove into Mave Nortus. A Wehzek flag now flies over " +
                              "our own border town.\"",
            ["Dapalle"] = "\"They punched into Dapalle as well. Our headquarters had to pull all the way back to Balle.\"",
            ["Balle"] = "\"Balle has fallen to the Wehzeks. They have never stood this close to the heart of Brenas.\"",
            ["Jales"] = "\"Worst of all, Jales is gone. They drove clean across Brenas to take it, and not one unit we threw in " +
                        "their path could hold.\"",
        };
        for (int i = 0; i < RizianCities.Length; i++)
        {
            string c = RizianCities[i], name = $"ResOwn{Key(c)}";
            string next = i + 1 < RizianCities.Length ? $"ResOwn{Key(RizianCities[i + 1])}" : "ResLosses";
            t.Logic(name, new[] { name + "Lost", name + "Back", name + "Still", next });
            if (c == "Dapalle")
            {
                t.Logic(name + "Lost", new[] { name + "LostB", name + "LostDeep" }, condition: Is(LostNowVar(c)));
                t.Line(name + "LostB", Carlos, ownLost[c], new[] { next }, condition: IsNot(LostVar("Balle")));
                t.Line(name + "LostDeep", Carlos, "\"They broke into Dapalle as well. Our headquarters was forced to pull back " +
                                                  "deeper into Brenas.\"", new[] { next });
            }
            else
            {
                t.Line(name + "Lost", Carlos, ownLost[c], new[] { next }, condition: Is(LostNowVar(c)));
            }
            t.Line(name + "Back", Carlos, $"\"We also reclaimed {c}. Our banner hangs over the town hall once more.\"", new[] { next }, condition: Is(BackVar(c)));
            t.Line(name + "Still", Carlos, $"\"{c} remains under Wehzek occupation, Your Majesty.\"", new[] { next }, condition: Is(LostVar(c)));
        }

        string second = $"{Num(VarLastPhase)} >= 2";
        Pick("ResLosses", Carlos, "ResWaited",
            (And($"{V(VarLossTier)} == 2", second),
                "\"We paid heavier for it than in any month of this war. The casualty rolls outgrew the corridor board, so the " +
                "clerks have started a second one.\""),
            ($"{V(VarLossTier)} == 2", "\"The price was steep. This army has not printed casualty rolls this long since the Reclamation " +
                                       "War.\""),
            (And($"{V(VarLossTier)} == 1", second, IsNot(LostVar("Balle"))),
                "\"We did not buy it cheap. Hospital trains have been running south round the clock, and the field hospitals at " +
                "Balle are taking the overflow.\""),
            (And($"{V(VarLossTier)} == 1", second),
                "\"The hospital trains haven't stopped running south day or night, and the field wards behind the line are taking " +
                "the spill. We bled for this.\""),
            (And($"{V(VarLossTier)} == 1", IsNot(LostVar("Dapalle"))),
                "\"Dapalle's hospitals are out of beds, and every southbound train is packed with wounded. It wasn't cheap.\""),
            (And($"{V(VarLossTier)} == 1", IsNot(LostVar("Balle"))),
                "\"Balle's hospitals are out of beds, and every southbound train is packed with wounded. It wasn't cheap.\""),
            ($"{V(VarLossTier)} == 1", "\"Every ward behind the line is out of beds, and the southbound trains are packed with " +
                                       "wounded. It wasn't cheap.\""),
            (second, "\"Light casualties again. Half the line thinks it's charmed now, and frankly that worries me more than the " +
                     "Wehzeks.\""),
            (null, "\"Light losses, thank God. The men are dead on their feet, yet still grinning.\""));
        Opt("ResWaited", Lucita,
            "\"The front has been quiet since we halted. Our men have rested. I'm afraid so have theirs.\"",
            And(Is(VarWaited), LucitaHere), "ResTwoWars");
        Opt("ResTwoWars", Taddeus,
            "\"Two wars at once, Lieutenant. I have seen what that does to an army. We will not fight them both at full stretch. We sequence them. " +
            "Zille holds, Pales breaks, then we turn north again.\"",
            And(TaddeusHere, "Variable[\"RiziaDLC.Pales_War\"] == true"), "Pol3");

        // Before the last phase, Laurento brings word from Konstantium: the armistice lines are being drawn.
        string phase3 = $"{Num(VarPhase)} >= 3";
        t.Logic("Pol3", new[] { "Pol3Held", "Pol3Not", "Assess" });
        t.Line("Pol3Held", Laurento,
            "\"A quick word from Konstantium before the generals begin, Your Majesty. The Secretary-General's clerks have their " +
            "pencils out, drafting armistice lines. They ink them wherever the boots sit when the paper dries, and I would much " +
            "prefer our boots a little farther north.\"", new[] { "Assess" }, condition: And(phase3, LaurentoHere, Is(WarFlags.ZilleCityHeld)));
        t.Line("Pol3Not", Laurento,
            "\"Forgive the interruption, Your Majesty. Konstantium has already set clerks to drafting armistice lines. Tonight, " +
            "their pencil runs south of Zille.\"", new[] { "Assess" }, condition: And(phase3, LaurentoHere));
    }

    /// <summary>Push on, hold for a turn, or seek a ceasefire. On a setback the generals push back, as in c412.</summary>
    private static void PushOrHold()
    {
        t.Logic("Push", new[] { "PushSetback", "PushSetbackCity", "PushSetbackWon", "PushSetbackMen", "PushGood" });
        string missed = And(Fought, IsNot(VarLastWon), IsNot(VarWaited));
        string last = $"{Num(VarPhase)} >= {ZilleCampaign.LastPhase}";
        t.Logic("PushGood", new[] { "PushGoodHeld", "PushGoodMissed", "PushGoodLast", "PushGood0" }, condition: $"(({IsNot(VarSetback)}) or ({Is(VarWaited)}))");
        t.Line("PushGoodHeld", Carlos, "\"The men have caught their breath and the batteries are registered, Your Majesty. Say " +
                                       "the word and the Staff moves.\"",
            new[] { "PushTad" }, condition: Is(VarWaited));
        t.Line("PushGoodMissed", Carlos,
            "\"Our divisions are still camped on the objective's doorstep, Your Majesty, itching for another crack at it. Say " +
            "when.\"",
            new[] { "PushTad" }, condition: missed);
        t.Line("PushGoodLast", Carlos,
            "\"This is the final throw, Your Majesty, and the Staff is ready. Once this month closes, holding anything back buys " +
            "us nothing.\"",
            new[] { "PushTad" }, condition: last);
        t.Line("PushGood0", Carlos, "\"The divisions are primed and waiting on your word, Your Majesty. Point the Staff at the " +
                                    "next objective and we move.\"",
            new[] { "PushTad" });
        t.Logic("PushTad", new[] { "PushTadMissed", "PushTadLast", "PushTad0", "PushMenu" });
        t.Line("PushTadMissed", Taddeus, "\"We nearly had them, Lieutenant. Don't trust the papers.\"", new[] { "PushMenu" },
            condition: And(TaddeusHere, missed, $"{V(VarLastGround)} ~= \"lost\""));
        t.Line("PushTadLast", Taddeus, "\"One last shove, Lieutenant. Put them away, and put them away clean.\"", new[] { "PushMenu" },
            condition: And(TaddeusHere, last));
        t.Line("PushTad0", Taddeus, "\"A clean sweep is right in front of us, Lieutenant.\"", new[] { "PushMenu" }, condition: TaddeusHere);
        t.Logic("PushMenu", new[] { "PushGo", "PushGoMissed", "PushGoLast", "PushWait", "Cease1", "Cease2", "Cease1N", "Cease2N", "Cease1R", "Cease2R", "Cease1NR", "Cease2NR" });
        t.Choice("PushGo", "\"Keep pressing. I won't hand Smolak a month to catch his breath.\"", new[] { "Intel" },
            condition: And(Not(last), Not(missed)));
        t.Choice("PushGoMissed", "\"Send them back in. Same objective, only this time we finish it.\"", new[] { "Intel" },
            condition: And(Not(last), missed));
        t.Choice("PushGoLast", "\"Then end it. Take everything the army can reach.\"", new[] { "Intel" }, condition: last);
        t.Choice("PushWait", "\"Hold the line. The men need a month to recover.\"", new[] { "PushWait2" }, condition: CanHold);
        Intel("PushWait2", "\"Smolak won't waste the quiet either, Your Majesty. Every idle month means another run of convoys " +
                           "across the strait.\"",
            new[] { "PushWaitYes", "PushWaitNo" });
        t.Choice("PushWaitYes", "\"So be it. We hold.\"", new[] { "Hold" });
        t.Choice("PushWaitNo", "\"Fair point. We keep pushing.\"", new[] { "Intel" });

        t.Line("PushSetback", Carlos,
            "\"I won't dress this up, Your Majesty. Last month's divisions are spent, and Wehzek troops are sitting on Rizian " +
            "ground.\"",
            new[] { "SetbackMenu" }, condition: And(Is(VarSetback), IsNot(VarWaited), Eq(VarSetbackWhy, "town")));
        t.Line("PushSetbackCity", Carlos,
            "\"I won't dress this up, Your Majesty. The divisions from the last push are wrung dry, and they just lost back ground " +
            "we'd already won.\"", new[] { "SetbackMenu" }, condition: And(Is(VarSetback), IsNot(VarWaited), Eq(VarSetbackWhy, "city")));
        t.Line("PushSetbackWon", Carlos,
            "\"The divisions from that last offensive are hollowed out, Your Majesty. We hold the ground, yes, at a cost in men " +
            "we can't replace inside a month.\"", new[] { "SetbackMenu" }, condition: And(Is(VarSetback), IsNot(VarWaited), Is(VarGainedAny)));
        t.Line("PushSetbackMen", Carlos,
            "\"It's an ugly ledger, Your Majesty. The divisions that went in last time are hollowed out, with next to nothing " +
            "to show for the dead.\"", new[] { "SetbackMenu" }, condition: And(Is(VarSetback), IsNot(VarWaited)));
        t.Logic("SetbackMenu", new[] { "SbPush", "SbHold", "SbLast", "Cease1", "Cease2", "Cease1N", "Cease2N", "Cease1R", "Cease2R", "Cease1NR", "Cease2NR" });
        t.Choice("SbPush", "\"Sitting behind sandbags won't win Zille. We attack, whatever the price.\"", new[] { "SbObj1" });
        t.Line("SbObj1", Carlos, "\"With respect, Your Majesty, my hands are tied. Those regiments cannot go back in.\"", new[] { "SbObj2" });
        Intel("SbObj2", "\"Throw them forward now and break them, Your Majesty, and we won't have the bayonets to hold what's " +
                        "ours.\"",
            new[] { "SbObj3" }, carlosText: "\"If we press now and stall, we'll burn through the very battalions we need to hold " +
                                            "our gains, Your Majesty.\"");
        Opt("SbObj3", Taddeus, "\"Please listen to them, Lieutenant. We can't overextend.\"", TaddeusHere, "SbMenu2");
        t.Logic("SbMenu2", new[] { "SbCoward", "SbRespect", "SbYield" });
        t.Choice("SbCoward", "\"Spineless, the lot of you! You will attack, or I'll hand your stars to men who will.\"", new[] { "SbCoward2" });
        t.Line("SbCoward2", Narrator, "Every jaw tightened around the table. Nobody met my eye; nobody argued.", new[] { "SbAsYouWish" });
        t.Choice("SbRespect", "\"I hear your warning, General, and I overrule it. Prepare the attack.\"", new[] { "SbAsYouWish" });
        t.Line("SbAsYouWish", Carlos, "\"By your command, Your Majesty.\"", new[] { "Intel" });
        t.Choice("SbYield", "\"You're right. Fine, then. We hold the line for now.\"", new[] { "SbYield2" }, condition: CanHold);
        t.Line("SbYield2", Carlos, "\"A wise call. We wait for a cleaner opening.\"", new[] { "Hold" });
        t.Choice("SbHold", "\"Then stand as Brenas's shield. Dig in along that line and let not a single Wehzek through.\"", new[] { "Hold" }, condition: CanHold);
        // Before the last phase there is no waiting for better weather: it is one more push, or talks.
        t.Choice("SbLast", "\"Then we spend what's left, General. Scrape together everything we have, and we go in one final time.\"", new[] { "SbLast2" },
            condition: Not(CanHold));
        t.Line("SbLast2", Carlos,
            "\"One final time, then. I'll put the freshest divisions in front and keep the tired ones on the line we hold. If it fails, Your " +
            "Majesty, the line we hold is where this war will end.\"", new[] { "Intel" });

        t.Line("Hold", Carlos, "\"We dig in and hold fast, then. I'll make sure the regiments get real rest.\"", new[] { "Hold2" });
        t.Line("Hold2", Narrator, "The generals saluted and stepped back from the board. For one month, the war table would stay " +
                                  "cold while the next phase waited.", new[] { "HoldEnd" });
        t.Logic("HoldEnd", new[] { "End" },
            script: Set(VarDoneTurn, V(VarTurn)) + Set(VarHeldTurn, V(VarTurn)) + Set(WarFlow.VarCouncilHeld, "true") + Met +
                    $"if {Strength} < 10 then {V(ZilleCampaign.VarStrength)} = {Strength} + 1 end; ");

        // The ceasefire, spoken. Laurento takes it to Konstantium when he's here. "What we have taken" only when a Zille city is ours.
        string tookCity = string.Join(" or ", ZilleCities.Select(c => $"({Is(ZilleOperation.CapturedVar(c))})"));
        t.Choice("Cease1", "\"This war ends here. Mr. Esquibel, send word to Konstantium that we'll talk, and we keep our gains.\"", new[] { "CeaseLaur" },
            condition: And(LaurentoHere, tookCity, Not(ReactionsHome.LRefusedToday)));
        t.Choice("Cease2", "\"This war ends here. Send word to Konstantium that we'll talk, and we keep our gains.\"", new[] { "CeaseCarlos" },
            condition: And(Not(LaurentoHere), tookCity, Not(ReactionsHome.LRefusedToday)));
        t.Choice("Cease1N", "\"This war ends here. Mr. Esquibel, tell Konstantium we'll talk.\"", new[] { "CeaseLaur" },
            condition: And(LaurentoHere, Not(tookCity), Not(ReactionsHome.LRefusedToday)));
        t.Choice("Cease2N", "\"This war ends here. Tell Konstantium we'll talk.\"", new[] { "CeaseCarlos" },
            condition: And(Not(LaurentoHere), Not(tookCity), Not(ReactionsHome.LRefusedToday)));
        // the same day the King refused Smolak on the telephone (+1 Authority there): asking for talks now takes it back
        string refused = ReactionsHome.LRefusedToday;
        string pay = $"{V("RiziaDLC.Resources_Authority")} = {Num("RiziaDLC.Resources_Authority")} - 1; ";
        t.Choice("Cease1R", "\"Call a halt. Mr. Esquibel, tell Konstantium we'll talk after all. We keep what we took.\"", new[] { "CeaseLaurR" },
            condition: And(LaurentoHere, tookCity, refused), cost: "-1 Authority", script: pay);
        t.Choice("Cease2R", "\"Call a halt. Tell Konstantium we'll talk after all. We keep what we took.\"", new[] { "CeaseCarlos" },
            condition: And(Not(LaurentoHere), tookCity, refused), cost: "-1 Authority", script: pay);
        t.Choice("Cease1NR", "\"Call a halt. Mr. Esquibel, tell Konstantium we'll talk after all.\"", new[] { "CeaseLaurR" },
            condition: And(LaurentoHere, Not(tookCity), refused), cost: "-1 Authority", script: pay);
        t.Choice("Cease2NR", "\"Call a halt. Tell Konstantium we'll talk after all.\"", new[] { "CeaseCarlos" },
            condition: And(Not(LaurentoHere), Not(tookCity), refused), cost: "-1 Authority", script: pay);
        t.Line("CeaseLaurR", Laurento, ReactionsHome.LaurentoAfterRefusal, new[] { "CeaseCarlos" });
        t.Line("CeaseLaur", Laurento,
            "\"I'll reach the Secretary-General tonight, Your Majesty. Smolak will spurn the first offer out of sheer pride, then " +
            "take the second when his treasury forces his hand.\"",
            new[] { "CeaseCarlos" });
        Pick("CeaseCarlos", Carlos, "CeaseTad",
            (tookCity, "\"Very well, Your Majesty. I'll order the line to dig in, hold what we've won, and hold fire unless shot " +
                       "at.\""),
            (null, "\"Very well, Your Majesty. I'll order the line to stand fast where it sits and hold fire unless shot at.\""));
        Opt("CeaseTad", Taddeus, "\"We had them, Lieutenant. We had them.\"", TaddeusHere, "Cease3");
        t.Line("Cease3", Narrator, "Salutes went up around me, noticeably slower than when I walked in. Not a single token moved " +
                                   "on the map.", new[] { "CeaseEnd" });
        t.Logic("CeaseEnd", new[] { "End" },
            script: Set(VarDoneTurn, V(VarTurn)) + Set(WarFlow.VarCeasefire, "true") + Set(WarFlow.VarCouncilHeld, "true") + Met);
    }

    /// <summary>What we know: the garrison's strength and the supply war so far.</summary>
    private static void IntelReadout()
    {
        t.Logic("Intel", new[] { "IntelOpenL", "IntelOpenC" }, script: SupplyWar.CouncilMeetingScript);
        t.Logic("IntelOpenL", new[] { "IntelOpenL3", "IntelOpenL2", "IntelOpenL1" }, condition: LucitaHere);
        t.Logic("IntelOpenC", new[] { "IntelOpenCGone", "IntelOpenC3", "IntelOpenC2", "IntelOpenC1" }, condition: Not(LucitaHere));
        t.Line("IntelOpenCGone", Narrator, "My eyes caught Lucita Azaro's empty chair before anything else. Carlos had claimed " +
                                           "her folders and read them himself.",
            new[] { "Garr" }, condition: And(Later, "Variable[\"RiziaDLC.Lucita_Arrested\"] == true or Variable[\"" + EarlyT6.VarLucitaArrestedMidWar + "\"] == true"));
        string ph3 = $"{Num(VarPhase)} >= 3", ph2 = And(Later, $"{Num(VarPhase)} == 2");
        t.Line("IntelOpenL3", Narrator, "Lucita ignored the pointer altogether. Instead she dropped a slim file in front of me, " +
                                        "already opened to the back.",
            new[] { "Garr" }, condition: ph3);
        t.Line("IntelOpenL2", Narrator, "Fresh reconnaissance photographs went up beside the map under Lucita's thumb, and the " +
                                        "chatter died fast.",
            new[] { "Garr" }, condition: ph2);
        t.Line("IntelOpenL1", Narrator, "Lucita stepped to the board and rapped her pointer sharply over the Strait of Kreleck.", new[] { "Garr" });
        t.Line("IntelOpenC3", Narrator, "Carlos set a thin folder down in front of me and turned straight to the last page.", new[] { "Garr" }, condition: ph3);
        t.Line("IntelOpenC2", Narrator, "Beside the map, Carlos pinned up a fresh spread of the month's reconnaissance photos.", new[] { "Garr" }, condition: ph2);
        t.Line("IntelOpenC1", Narrator, "Carlos reached for a pointer, resting its tip over the Strait of Kreleck.", new[] { "Garr" });
        // The same reading as at the last council is told as "no change", not word for word again.
        string told(int n) => And(Later, IsNot(VarWaited), $"{Num(VarGarrTold)} == {n}");
        t.Logic("Garr", new[] { "GarrSame1", "GarrSame2", "GarrSame3", "GarrSame4", "Garr1", "Garr2", "Garr3", "Garr4" });
        Intel("GarrSame1", "\"Still as strong as last month, Your Majesty. Every transport we sink and man we kill, Wehlen makes " +
                           "good.\"",
            new[] { "SupEmbargo" }, And($"{Strength} >= 8", told(1)));
        Intel("GarrSame2", "\"Headcount hasn't budged since our last briefing. Convoys still trickle across, slower now, and the " +
                           "front burns through whatever hits the quays.\"", new[] { "SupEmbargo" }, And($"{Strength} >= 6 and {Strength} < 8", told(2)));
        Intel("GarrSame3", "\"Still scraping the bottom of the barrel, Your Majesty. Nothing that slipped the strait this month " +
                           "changed their rations.\"",
            new[] { "SupEmbargo" }, And($"{Strength} >= 4 and {Strength} < 6", told(3)));
        Intel("GarrSame4", "\"Hungrier than last month, Your Majesty. Deserters are walking across with their officers' maps tucked " +
                           "in their coats.\"",
            new[] { "SupEmbargo" }, And($"{Strength} < 4", told(4)));
        Intel("Garr1", "\"The Wehzek garrison in Zille is thick on the ground and still swelling. Convoys run the strait nightly, " +
                       "and they've spent months digging deep.\"", new[] { "SupGarr1" }, $"{Strength} >= 8");
        t.Logic("SupGarr1", new[] { "SupEmbargo" }, script: Set(VarGarrTold, "1"));
        Intel("Garr2", "\"Wehlen's numbers haven't cracked yet. Supply boats still make the run across the strait, though far " +
                       "fewer fresh troops ride them.\"",
            new[] { "SupGarr2" }, $"{Strength} >= 6 and {Strength} < 8");
        t.Logic("SupGarr2", new[] { "SupEmbargo" }, script: Set(VarGarrTold, "2"));
        Intel("Garr3", "\"The vise is closing on them. Convoys are turning up late or missing altogether, and prisoners complain " +
                       "of rationed shells and armor sitting dry for lack of fuel.\"", new[] { "SupGarr3" }, $"{Strength} >= 4 and {Strength} < 6");
        t.Logic("SupGarr3", new[] { "SupEmbargo" }, script: Set(VarGarrTold, "3"));
        Intel("Garr4", "\"They're starving over there, Your Majesty. No fuel, no shells, no bread. Deserters drift across every " +
                       "night now, most without even a rifle.\"",
            new[] { "SupGarr4" }, $"{Strength} < 4");
        t.Logic("SupGarr4", new[] { "SupEmbargo" }, script: Set(VarGarrTold, "4"));

        IntelOpt("SupEmbargo", "\"Rumburg has stopped buying Wehzek oil altogether. Smolak's coffers feel the bite, and so do " +
                               "his Zille fuel depots.\"",
            And(SupplyWar.LuaOilCut, IsNot(VarToldEmbargo)), "SupEmbargoHalf", script: Set(VarToldEmbargo, "true"));
        IntelOpt("SupEmbargoHalf", "\"Rumburg has cut its Wehzek oil purchases in half. It stings Smolak's treasury, though his " +
                                   "Zille fuel depots remain full for now.\"",
            And(SupplyWar.LuaOilHalved, IsNot(VarToldEmbargo)), "SupRaids", script: Set(VarToldEmbargo, "true"));
        IntelOpt("SupRaids",
            "\"Up in northern Wehlen, the Bludish Freedom Front is giving Smolak fits. Every battalion tied down guarding his " +
            "own docks is one we never face in Zille.\"", And(Lever(SupplyWar.Lever.BffRaids), IsNot(VarToldRaids)), "SupLanded", script: Set(VarToldRaids, "true"));
        // What the strait let through just before the last phase (PhaseResume landed it on the map).
        // At the port they really used: the first of Nanta, Isor and Zille that was still theirs.
        string landed = And(Later, Fought, IsNot(VarWaited), $"{Num(PhaseResume.VarLanded)} >= 1");
        t.Logic("SupLanded", new[] { "SupLandedNanta", "SupLandedIsor", "SupLandedZille", "SupLandedAny", "SupLandedNone" });
        foreach (string port in new[] { "Nanta", "Isor", "Zille" })
        {
            Intel($"SupLanded{port}", $"\"They also unloaded fresh battalions at {port} right before our last assault. Our line " +
                                      $"ran straight into them within the day.\"",
                new[] { "Surprise" }, And(landed, Eq(VarLandedAt, port)));
        }

        Intel("SupLandedAny", "\"They also got fresh battalions ashore right before our last assault. Our troops ran straight " +
                              "into them within the day.\"",
            new[] { "Surprise" }, landed);
        t.Logic("SupLandedNone", new[] { "Surprise" });

        // At most one disruption (the Bludish companies, the Lespian cameras, a defector); the strait itself comes with the orders.
        SupplyWar.CouncilSurprise(t, "Surprise", "Brief", LucitaHere);
        t.Logic("Brief", new[] { "BriefFirst", "Matter" });
    }

    /// <summary>
    /// "Would you like to hear it?" and the staff briefing, in the manner of vanilla's Pales briefing (c357): the King asks, the
    /// staff answer from the state of the war. Each meeting has its own questions. The first lays out the campaign (the army, the
    /// garrison and why it is as strong as it is, the way into Zille, the sea, what Smolak will do). The second is a month's
    /// reckoning (the first phase by name and its dead, how Wehlen has answered, what keeps their garrison going or has worn it down,
    /// our army, the ground to the next aim from what we hold, the sea, Smolak's next move). The last is the end of the campaign
    /// (what the last phase cost, what is left of their garrison, whether the army has one more push in it, where we go in, where the
    /// line would run if the guns stopped tonight, what Smolak does when we go in).
    /// </summary>
    private static void Briefing()
    {
        t.Line("BriefFirst", Carlos,
            "\"Command of this war rests with you alone, Your Majesty. The Staff has prepared a full briefing, if you wish to " +
            "hear it first.\"",
            new[] { "BriefYes", "BriefNo" }, condition: First);
        t.Choice("BriefYes", "\"Please, General.\"", new[] { "Hub" });
        t.Choice("BriefNo", "\"Spare me the recap, General. Name the objective.\"", new[] { "BriefNo2" });
        t.Line("BriefNo2", Carlos, "\"Right away, Your Majesty.\"", new[] { "Obj" });

        string p1 = First;
        string p2 = And(Later, $"{Num(VarPhase)} < 3");
        string p3 = And(Later, $"{Num(VarPhase)} >= 3");
        string s = Strength;
        string held(string c) => Is(ZilleOperation.CapturedVar(c));
        string occ(string c) => Is(LostVar(c));
        string free(string c) => IsNot(LostVar(c));

        t.Logic("Hub", new[] { "HubQ1", "HubQ2" });
        t.Logic("HubQ1", new[] { "HubQ1Last", "HubQ1First" }, condition: IsNot(HubVisited), script: Set(HubVisited, "true"));
        t.Line("HubQ1Last", Carlos, "\"Ask whatever you need to know, Your Majesty. This is the last briefing we'll hold.\"", new[] { "HubMenu" }, condition: p3);
        t.Line("HubQ1First", Carlos, "\"Where would you like to begin, Your Majesty?\"", new[] { "HubMenu" });
        t.Line("HubQ2", Carlos, "\"What else shall we cover, Your Majesty?\"", new[] { "HubMenu" });

        // ---- the King's questions, a different set at each meeting
        var menu = new List<string>();
        void Q(string name, string cond, string text, string asked, string next)
        {
            menu.Add(name);
            t.Choice(name, text, new[] { next }, condition: And(cond, IsNot(asked)), script: Set(asked, "true"));
        }

        Q("Q1Army", p1, "\"Give me the state of our army.\"", AskedForces, "BArmy");
        Q("Q1Enemy", p1, "\"What awaits us across the Zille line?\"", AskedGarrison, "BEnemy");
        Q("Q1Ground", And(p1, Obj(Objective.Harbor)), "\"Which roads lead into Zille?\"", AskedFronts, "BGround");
        Q("Q1GroundX", And(p1, Not(Obj(Objective.Harbor))), "\"Walk me over the ground.\"", AskedFronts, "BGround");
        Q("Q1Sea", p1, "\"And the sea?\"", AskedSea, "BSea");
        Q("Q1Next", p1, "\"Once we cross, what's Smolak's play?\"", AskedNext, "BNext");

        Q("Q2Last1", And(p2, Fought, $"{Num(VarLastPhase)} < 2"), "\"Break down the first phase for me.\"", AskedLast, "BLast");
        Q("Q2Last2", And(p2, Fought, $"{Num(VarLastPhase)} >= 2"), "\"Break down the last phase for me.\"", AskedLast, "BLast");
        Q("Q2Enemy", p2, "\"What's Wehlen's countermove?\"", AskedGarrison, "BEnemy");
        Q("Q2WhyS", And(p2, $"{s} >= 8"), "\"Why haven't they thinned out yet?\"", AskedWhy, "BWhy");
        Q("Q2WhyD", And(p2, $"{s} >= 6 and {s} < 8"), "\"What's keeping their garrison upright?\"", AskedWhy, "BWhy");
        Q("Q2WhyW", And(p2, $"{s} < 6"), "\"What finally bled them down?\"", AskedWhy, "BWhy");
        Q("Q2Army", p2, "\"How do our men look?\"", AskedForces, "BArmy");
        foreach (string aim in AimNames)
        {
            Q($"Q2Ground{Key(aim)}", And(p2, AimIs(aim)), $"\"What's our road to {aim}?\"", AskedFronts, "BGround");
        }

        Q("Q2Sea", p2, "\"And the sea?\"", AskedSea, "BSea");
        Q("Q2Next", p2, "\"What's Smolak's next move?\"", AskedNext, "BNext");

        Q("Q3Last", And(p3, Fought), "\"What was the bill for that last phase?\"", AskedLast, "BLast");
        Q("Q3Enemy", p3, "\"How much of their garrison is left?\"", AskedGarrison, "BEnemy");
        Q("Q3Army", p3, "\"Does the army have one last push left?\"", AskedForces, "BArmy");
        Q("Q3Ground", p3, "\"Where do we strike?\"", AskedFronts, "BGround");
        Q("Q3Line", p3, "\"Say the fighting stops tonight. Where do they draw the line?\"", AskedLine, "BLine");
        Q("Q3Next", p3, "\"What's Smolak's play once we move?\"", AskedNext, "BNext");

        // Always offered, so the briefing can end in every state.
        t.Choice("QDone", "\"I have what I need. Let's move on.\"", new[] { "HubDone" }, condition: Not(p3));
        t.Choice("QDone3", "\"Enough talk. Time to issue the orders.\"", new[] { "HubDone" }, condition: p3);
        t.Logic("HubMenu", menu.Concat(new[] { "QDone", "QDone3" }).ToArray());
        t.Logic("HubDone", new[] { "HubDoneFirst", "Fleet" });
        t.Logic("HubDoneFirst", new[] { "Obj" }, condition: ChoosePlan);

        BriefArmy(p1, p3);
        BriefEnemy(p1, p3, s, held);
        BriefWhy(s);
        BriefGround(held, occ, free);
        BriefSea();
        BriefNext(s, held, free);
        BriefLast(p2);
        BriefLine();
    }

    /// <summary>The first variant whose condition holds, spoken by Lucita (or Carlos without her); then <paramref name="next"/>.</summary>
    private static void IntelPick(string name, string next, params (string cond, string text)[] variants)
    {
        t.Logic(name, variants.Select((_, i) => $"{name}_{i}").Append(next).ToArray());
        for (int i = 0; i < variants.Length; i++)
        {
            Intel($"{name}_{i}", variants[i].text, new[] { next }, variants[i].cond ?? "true");
        }
    }

    /// <summary>The first variant whose condition holds, spoken by Laurento (or Carlos without him); then <paramref name="next"/>.</summary>
    private static void DipPick(string name, string next, params (string cond, string text)[] variants)
    {
        t.Logic(name, variants.Select((_, i) => $"{name}_{i}").Append(next).ToArray());
        for (int i = 0; i < variants.Length; i++)
        {
            string n = $"{name}_{i}";
            t.Logic(n, new[] { n + "_D", n + "_C" }, condition: variants[i].cond ?? "true");
            t.Line(n + "_D", Laurento, variants[i].text, new[] { next }, condition: LaurentoHere);
            t.Line(n + "_C", Carlos, variants[i].text, new[] { next }, condition: Not(LaurentoHere));
        }
    }

    /// <summary>The same estimate of men the after-action dispatch prints for a number of destroyed formations (AfterAction.Men).</summary>
    private static string Men(int units, int salt) =>
        units <= 0 ? "a few dozen" : (units * 850 + (units * 137 + salt * 31) % 300).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

    private const int CountedUnits = 30;   // dead formations told by number; more are told as "more than ..."

    /// <summary>"A and B", "A, B and C", or the first three, then "We also have ..." for the rest.</summary>
    private static string Gains(IList<string> items, string lead)
    {
        if (items.Count <= 3)
        {
            return $"{lead} {ZilleCampaign.JoinNames(items)}.";
        }

        return $"{lead} {ZilleCampaign.JoinNames(items.Take(3).ToList())}. We also have {ZilleCampaign.JoinNames(items.Skip(3).ToList())}.";
    }

    /// <summary>Every subset of the conditional items, with the condition that exactly those hold.</summary>
    private static IEnumerable<(string cond, List<string> texts)> Combos(IList<(string cond, string text)> items)
    {
        for (int mask = 1; mask < 1 << items.Count; mask++)
        {
            var conds = new List<string>();
            var texts = new List<string>();
            for (int i = 0; i < items.Count; i++)
            {
                bool inSet = (mask & (1 << i)) != 0;
                conds.Add(inSet ? items[i].cond : Not(items[i].cond));
                if (inSet)
                {
                    texts.Add(items[i].text);
                }
            }

            yield return (And(conds.ToArray()), texts);
        }
    }

    /// <summary>Our army: the divisions, the armor and the special units we really have, and what has joined it since the declaration.</summary>
    private static void BriefArmy(string p1, string p3)
    {
        string inf = Num("RiziaDLC.Army_Unit_Infantry_Total"), sup = Num("RiziaDLC.Army_Unit_Support_Total"), tank = Num("RiziaDLC.Army_Unit_Tank_Total");
        t.Logic("BArmy", new[] { "BArmyLand" });

        (string cond, string text)[] infT =
        {
            ($"{inf} >= 10", "ten infantry divisions or more"), ($"{inf} >= 8", "eight or nine infantry divisions"),
            ($"{inf} >= 6", "six or seven infantry divisions"), ($"{inf} >= 4", "four or five infantry divisions"),
            (null, "fewer than four infantry divisions"),
        };
        (string cond, string text)[] supT =
        {
            ($"{sup} >= 7", "a strong body of mechanized support"), ($"{sup} >= 4", "a fair number of mechanized support divisions"),
            ($"{sup} >= 1", "only a little mechanized support"), (null, "no mechanized support to speak of"),
        };
        var land = new List<(string, string)>();
        string spent = And(Later, Fought);
        foreach ((string ic, string it) in infT)
        {
            foreach ((string sc, string st) in supT)
            {
                land.Add((And(p3, spent, ic, sc), $"\"One more push, Your Majesty, never two. We can still muster {it}, with {st} " +
                                                  $"at their back.\""));
                land.Add((And(spent, ic, sc), $"\"Even after the toll we've taken, we can still put {it} in the field, with {st} " +
                                              $"at their back.\""));
                land.Add((And(ic, sc), $"\"We have {it} ready for the line, Your Majesty, with {st} behind them.\""));
            }
        }

        Pick("BArmyLand", Carlos, "BArmyArmor", land.Select(x => (x.Item1 == string.Empty ? null : x.Item1, x.Item2)).ToArray());

        // The armor, and the special units the plan can use.
        (string cond, string text)[] tankT =
        {
            ($"{tank} >= 6", "\"At least six tank divisions. On open ground, they can punch through anywhere."),
            ($"{tank} >= 3", "\"Armor enough for a single heavy thrust at a time, no more."),
            ($"{tank} >= 1", "\"One or two tank divisions at best. Hardly what I'd call an armored force."),
            (null, "\"Not a tank worth counting."),
        };
        var special = new List<(string cond, string text)>
        {
            ($"{Num("RiziaDLC.Army_Unit_Marine_Total")} >= 1", "the marines at Sallabes"),
            ($"{Num(Para)} >= 1", "the paratroopers at their airfield"),
            ($"{Num(Mount)} >= 1", "the mountaineers"),
        };
        var armor = new List<(string, string)>();
        foreach ((string tc, string tt) in tankT)
        {
            foreach ((string sc, List<string> sp) in Combos(special))
            {
                armor.Add((And(tc, sc), $"{tt} We also have {ZilleCampaign.JoinNames(sp)}.\""));
            }

            armor.Add((tc, $"{tt}\""));
        }

        Pick("BArmyArmor", Carlos, "BArmyNew", armor.Select(x => (x.Item1 == string.Empty ? null : x.Item1, x.Item2)).ToArray());

        // What has joined the army since the declaration: volunteers, aircraft, decrees.
        var gained = new List<(string cond, string text)>
        {
            (And(Lever(SupplyWar.Lever.BffFighters), $"{V(SupplyWar.VarBludsIncident)} ~= \"trial\"", $"{V(SupplyWar.VarBludsIncident)} ~= \"home\""),
                "the Bludish companies from Rumburg"),
            (Is("ZilleWar.Decree_ZilleanLegion"), "the Zillean Legion"),
            (Is("ZilleWar.Decree_MerchantFleet"), "another marine battalion, in requisitioned ships"),
            (Is(SupplyWar.VarMorellaAircraft), "the Morellan aircraft"),
            (And(Is("ZilleWar.Decree_BrenasReserves"), IsNot("ZilleWar.Decree_StandDownReserves")), "the Brenas reserves"),
            (Is("ZilleWar.Decree_WarFooting"), "the shells from the Iza works"),
        };
        var news = new List<string>();
        foreach ((string gc, List<string> gt) in Combos(gained))
        {
            string n1 = $"BArmyNewL{news.Count}";
            news.Add(n1);
            Intel(n1, $"\"{Gains(gt, "Since the declaration we have gained")}\"", new[] { "Hub" }, And(Later, gc));
            string n2 = $"BArmyNewL{news.Count}";
            news.Add(n2);
            Intel(n2, $"\"{Gains(gt, "We already have")}\"", new[] { "Hub" }, gc);
        }

        t.Logic("BArmyNew", news.Append("Hub").ToArray());
    }

    /// <summary>
    /// The enemy. First meeting: the garrison as it will meet us, and why. Later: what changed on their side (where their command
    /// sits, the air defence lost or regained with Zille, how they stand on the ground); at the last meeting, why as well.
    /// </summary>
    private static void BriefEnemy(string p1, string p3, string s, Func<string, string> held)
    {
        t.Logic("BEnemy", new[] { "BEnemyFirst", "BEnemyHq" });
        // The garrison by tier (what Garrison.Build puts on the first phase's map).
        t.Logic("BEnemyFirst", new[] { "BEnemyTier" }, condition: p1);
        Pick("BEnemyTier", Carlos, "BWhy",
            ($"{s} >= 8", "\"Nearly a full corps of regulars entrenched right along the border, backed by roughly six tank battalions " +
                          "and a second defensive belt behind them. Barely a scrap of militia. They've had months to dig in.\""),
            ($"{s} >= 6", "\"Along the border it's regular infantry in trenches, with roughly five tank battalions staged just " +
                          "behind them and another defensive belt further back. Militia make up about a third, plugging the gaps.\""),
            ($"{s} >= 4", "\"They still hold their border trenches with around four tank battalions in reserve, yet half those " +
                          "uniforms belong to militia now. It's the regulars they can no longer keep supplied.\""),
            (null, "\"Roughly three tank battalions sitting behind the border, assuming they scrape up the fuel. Ahead of them " +
                   "is a threadbare line of militia and policemen handed rifles.\""));

        // Where their command sits now, and what went with Zille.
        var hq = new List<(string, string)>();
        foreach (string c in new[] { "Auremina", "Nanta", "Isor" })
        {
            hq.Add((And(held("Zille"), Eq(VarHq, c)),
                $"\"With Zille fallen, their command retreated to {c}. Better yet, the territory's only anti-aircraft guns fell " +
                $"with the city, leaving the skies wide open to our planes.\""));
        }

        hq.Add((Is(VarZilleBack),
            "\"The day they retook Zille, their headquarters moved right back in, anti-aircraft guns and all. Our pilots have " +
            "felt the difference.\""));
        hq.Add((null, "\"Their command still sits inside Zille, sheltered beneath the harbor's guns. Until that city drops, our " +
                      "aircraft stay clear of it.\""));
        IntelPick("BEnemyHq", "BEnemyGround", hq.ToArray());

        // How they stand on the ground now.
        var ground = new List<(string, string)>();
        foreach (string aim in AimNames)
        {
            ground.Add((And(Is(VarWaited), AimIs(aim)),
                $"\"That quiet month wasn't wasted on their side. Every road into {aim} sits under mines now, and their trenches " +
                $"are roofed over.\""));
        }

        ground.Add(($"{s} < 6",
            "\"Down on the front, their regulars are wearing thin. They're plugging every gap with militia and police, and the " +
            "militia know they're cannon fodder.\""));
        ground.Add((And(Fought, Not(Result("won")), Not(Result("partial")), $"{V(VarLastGround)} ~= \"gained\""),
            "\"On the ground, they've entrenched right where they halted our push, with manpower enough to stay put.\""));
        foreach (string aim in AimNames)
        {
            ground.Add((AimIs(aim), $"\"On the ground, they've drawn their regulars into a tight ring around {aim}. Every yard " +
                                    $"we claim next gets pried out of regular troops.\""));
        }

        ground.Add((null, "\"Their regulars have pulled back and dug deep. Every inch we take from here on out gets pried from " +
                          "regular battalions.\""));
        Pick("BEnemyGround", Carlos, "BEnemyAfter", ground.ToArray());
        // At the last meeting there is no separate question for the reasons: they follow here.
        t.Logic("BEnemyAfter", new[] { "BEnemyWhy", "Hub" });
        t.Logic("BEnemyWhy", new[] { "BWhy" }, condition: p3);
    }

    /// <summary>Why the garrison is as strong as it is: the strait, the money and fuel, the friends and enemies Wehlen made, and whether it can replace its losses.</summary>
    private static void BriefWhy(string s)
    {
        string closed = Is(SupplyWar.VarLespiaStrait);
        IntelPick("BWhy", "BWhyMoney",
            (And(closed, Is("ZilleWar.Lespia_StraitThin")),
                "\"Start with the strait. Lespian cruisers still run our patrols, only half-heartedly since Perla soured on us, " +
                "so more cargo slips past each week.\""),
            (closed, "\"First, the strait. Under our deal with Perla, Lespian warships board most of what crosses, leaving only " +
                     "the night runners to sneak past.\""),
            // the withdrawal can come hours before this meeting, in the same step: no tense that dates it
            (And(Is(SupplyWar.VarLespiaWithdrawn), $"({Lever(SupplyWar.Lever.RoyalNavy)} or {Lever(SupplyWar.Lever.Submarines)})"),
                "\"First, the strait. With Lespia's warships gone, the hunting falls solely on our navy, and far more Wehzek convoys " +
                "are slipping through.\""),
            (Is(SupplyWar.VarLespiaWithdrawn),
                "\"Start with the strait: Lespia's fleet is gone. Nothing stands in the water between Wehlen's convoys and Zille " +
                "anymore.\""),
            (And(Lever(SupplyWar.Lever.RoyalNavy), Lever(SupplyWar.Lever.Submarines)),
                "\"Start with the strait. Between our destroyers and submarines, Wehlen has lost enough hulls to run convoys strictly " +
                "after dark, and plenty still go down.\""),
            (Lever(SupplyWar.Lever.RoyalNavy), "\"Start with the strait. Our destroyers have put enough Wehzek transports on the " +
                                               "seabed that convoys only risk the dark now.\""),
            (Lever(SupplyWar.Lever.Submarines), "\"Start with the strait. With our submarines prowling below, every crossing is " +
                                                "a roll of the dice, and Wehzek skippers know it.\""),
            (null, "\"First, the strait, Your Majesty: nobody is shutting it. Everything Wraclawitz puts to sea reaches shore.\""));

        string fuel = Is(SupplyWar.VarLespiaFuel);
        IntelPick("BWhyMoney", "BWhyOther",
            (And(fuel, SupplyWar.LuaOilCut),
                "\"Rumburg has stopped buying Wehzek oil, yet Perla is now fueling their tankers. Smolak's treasury bleeds out " +
                "while his Zille depots stay topped off.\""),
            (fuel, "\"Perla is also selling fuel straight to Wehzek tankers. Whatever else Zille runs short of, diesel isn't on " +
                   "the list.\""),
            (SupplyWar.LuaOilCut, "\"Meanwhile, Rumburg isn't buying a barrel of Wehzek oil anymore. Smolak is financing this " +
                                  "war out of a treasury stripped of its best buyer.\""),
            (SupplyWar.LuaOilHalved, "\"Meanwhile, Rumburg has halved its Wehzek oil orders. Smolak's treasury is already wincing, " +
                                     "even if his garrison hasn't felt it yet.\""));

        IntelPick("BWhyOther", "BWhyReplace",
            (Is(VarWaited), "\"We also handed them a month, and they put every day to work.\""),
            (Eq(SupplyWar.VarValgslandCable, "defied"),
                "\"And after the reply you sent Hegel, Contanan freighters clear Valgslandian ports like clockwork, their holds " +
                "full of rifles for Wehlen.\""),
            (And(Is(SupplyWar.VarSmolakRefused), $"{s} >= 6"),
                "\"Ever since you turned down his ceasefire, Smolak has been shipping across the home reservists he used to hold " +
                "back.\""),
            (Lever(SupplyWar.Lever.BffRaids),
                "\"The Bludish raids are doing us a service. Every battalion Smolak ties down guarding his home ports is one missing " +
                "from Zille.\""),
            (Is("ZilleWar.Decree_DeserterSafeConduct"),
                "\"Your safe-conduct leaflets are paying off, too. Men slip across every night, and word gets right back to their " +
                "comrades about how well we feed prisoners.\""),
            (Is("ZilleWar.WarRoom_Defector"), "\"One of their transport captains even brought his cargo of shells straight to " +
                                              "us, and word has reached the rest.\""),
            (Eq(SupplyWar.VarValgslandCable, "mitz"), "\"And Contanan freighters are suddenly finding Valgsland's harbors awfully " +
                                                      "congested. Hegel has a vote to keep in mind.\""),
            (Eq(SupplyWar.VarValgslandCable, "guarantee"),
                "\"Your guarantees to Hegel are earning their keep. Valgslandian ports have held up a few Contanan freighters, " +
                "and Smolak has noticed.\""));

        // Whether they can replace what they lose (PhaseResume: replacements only above the Strained tier).
        Pick("BWhyReplace", Carlos, "Hub",
            ($"{s} >= 6", "\"And until those convoys stop arriving, Your Majesty, Wehlen can still replace every man we kill.\""),
            (null, "\"More to the point, Wehlen cannot replace its losses anymore. Anything meant for Zille has to sneak past " +
                   "the strait.\""));
    }

    /// <summary>The ground to the next aim, approached from what we actually hold (see MAPS 3.4).</summary>
    private static void BriefGround(Func<string, string> held, Func<string, string> occ, Func<string, string> free)
    {
        string moridia = Is(VarMoridia), broken = Is(VarWallBroken);
        t.Logic("BGround", new[] { "BGroundZ", "BGroundA", "BGroundP", "BGroundI", "BGroundN", "BGroundHome" });

        // Zille: from Dapalle down the river valley, from Fort Moridia up the coast road, or down the valley from Auremina.
        t.Logic("BGroundZ", new[] { "BGroundZ1" }, condition: Obj(Objective.Harbor));
        Pick("BGroundZ1", Carlos, "BGroundZ2",
            (First, "\"Zille hugs its bay just one ridge behind their wall. Two routes take us in: the main road and railway down " +
                    "the Dapalle river valley, or the coast road up from Fort Moridia.\""),
            (And(held("Auremina"), free("Dapalle")),
                "\"We can hit them from two angles this time: down from our ground in Auremina, and along the river road out of " +
                "Dapalle. Zille sits right under both.\""),
            (And(held("Auremina"), moridia),
                "\"Two ways in: down the valley from our hold on Auremina, and up the coast road from Fort Moridia. As long as " +
                "Dapalle stays theirs, the river road is shut.\""),
            (held("Auremina"), "\"Only down the valley from Auremina, which we hold. While Wehlen sits on Dapalle and Fort Moridia, " +
                               "every other road is closed.\""),
            (And(occ("Dapalle"), moridia),
                "\"Dapalle is theirs, so cross off the river road. We push up the coast road from Fort Moridia, right under the " +
                "bay guns counting every yard.\""),
            (occ("Dapalle"), "\"Wehlen holds Dapalle and Fort Moridia, putting the head of both roads to Zille behind their lines. " +
                             "We pry one back first, or we go nowhere.\""),
            (And(broken, moridia), "\"Same two roads, Your Majesty, except this time we step off inside their wall: the Dapalle " +
                                   "river road, and the Fort Moridia coast road beside it.\""),
            (broken, "\"Down the river road from Dapalle, with one mercy: we start inside their wall now. Fort Moridia is theirs, " +
                     "so forget the coast road.\""),
            (moridia, "\"No new doors have opened: the river valley down from Dapalle and the coast road from Fort Moridia, with " +
                      "their wall still blocking both.\""),
            (null, "\"Strictly the river valley down from Dapalle. Their wall still bars the way, and with Fort Moridia in Wehzek " +
                   "hands, the coast road is shut.\""));
        Pick("BGroundZ2", Carlos, "BGroundZ3",
            (Is(VarZilleBack), "\"Worse, they know what those blocks are worth now. They bled to retake Zille once, and you can " +
                               "bet they have mined every cellar we used.\""),
            (First, "\"From Mave Nortus to the gulf, they built a wall of concrete, wire, and bunkers covering every crossing. " +
                    "Zille itself bristles with coastal guns and the only anti-aircraft batteries they own.\""),
            (null, "\"Zille's coastal guns are still live, along with the territory's only anti-aircraft guns. Until we knock " +
                   "them out, our ships and pilots steer clear.\""));
        t.Logic("BGroundZ3", new[] { "BGroundZ3Say", "BGroundHome" });
        Intel("BGroundZ3Say", "\"Seaward, the bay looks wide open. That is the catch: those guns will be waiting for any hull " +
                              "that sails in.\"", new[] { "BGroundHome" }, First);

        // Auremina (Zille is ours): up the valley from Zille, over the ridge from Dapalle, down from the ports we hold.
        t.Logic("BGroundA", new[] { "BGroundA1" }, condition: Obj(Objective.Wall));
        var aure = new List<(string, string)>();
        foreach ((string dc, string dt) in new[] { (free("Dapalle"), " Out of Dapalle, a second column can scale the ridge."), (occ("Dapalle"), " With Dapalle in their " +
                                                                                                                                             "hands, that valley is " +
                                                                                                                                             "our only climb from the " +
                                                                                                                                             "south.") })
        {
            aure.Add((And(dc, held("Nanta"), held("Isor")), $"\"Auremina perches in the hills just north of Zille, up the valley " +
                                                            $"road.{dt} Better yet, our troops in Nanta and Isor can drop down " +
                                                            $"on it from the north and west.\""));
            aure.Add((And(dc, held("Nanta")), $"\"Auremina perches in the hills just north of Zille, up the valley road.{dt} From " +
                                              $"Nanta, our troops can also press down on it from the north.\""));
            aure.Add((And(dc, held("Isor")), $"\"Auremina perches in the hills just north of Zille, up the valley road.{dt} From " +
                                             $"Isor, our troops can also strike across the hill road from the west.\""));
            aure.Add((dc, $"\"Auremina perches in the hills just north of Zille, straight up the valley road.{dt}\""));
        }

        Pick("BGroundA1", Carlos, "BGroundA2", aure.ToArray());
        t.Line("BGroundA2", Carlos,
            "\"Old mining country: tight roads, high ridges, and tunnels deep enough to swallow a battalion. Tanks are dead weight " +
            "up there. It is infantry work.\"",
            new[] { "BGroundHome" });

        // The ports (Zille and Auremina are ours).
        t.Logic("BGroundP", new[] { "BGroundP1" }, condition: And(Obj(Objective.Ports), AimIs("Isor and Nanta")));
        Pick("BGroundP1", Carlos, "BGroundP2",
            (free("Mave Nortus"), "\"We squeeze Nanta from two sides: along the coast road from Mave Nortus and down out of the " +
                                  "Auremina hills. For Isor, we push west over the hill road from Auremina.\""),
            (null, "\"Mave Nortus is still in Wehzek hands, shutting the coast road to Nanta. Every column has to grind over the " +
                   "Auremina hills: north for Nanta, west for Isor.\""));
        t.Line("BGroundP2", Carlos,
            "\"Nanta mounts coastal batteries of its own and catches their convoys first. Isor has no guns on the water, yet it " +
            "remains their second port.\"",
            new[] { "BGroundHome" });
        t.Logic("BGroundI", new[] { "BGroundI1" }, condition: And(Obj(Objective.Ports), AimIs("Isor")));
        t.Line("BGroundI1", Carlos,
            "\"We close on it from two sides: west along the north coast from Nanta, and over the hill road out of Auremina. Isor " +
            "has no coastal guns, and it is the last port Wehlen has left.\"",
            new[] { "BGroundHome" });
        t.Logic("BGroundN", new[] { "BGroundN1" }, condition: And(Obj(Objective.Ports), AimIs("Nanta")));
        Pick("BGroundN1", Carlos, "BGroundN2",
            (free("Mave Nortus"), "\"We hit Nanta from three angles: east along the north coast from Isor, down over the Auremina " +
                                  "hills, and along the coast road from Mave Nortus.\""),
            (null, "\"We come in from two sides: east along the north coast from Isor, and over the hills from Auremina. While " +
                   "Mave Nortus stays theirs, the coast road is off limits.\""));
        t.Line("BGroundN2", Carlos, "\"Nanta's coastal guns are still manned, and with Isor ours, every convoy that crosses has " +
                                    "to unload there.\"", new[] { "BGroundHome" });

        // Our own towns behind the line, by name.
        var home = new List<string>();
        foreach (List<string> towns in Subsets(RizianCities))
        {
            string list = ZilleCampaign.JoinNames(towns), name = $"BGroundHome{Key(list)}";
            home.Add(name);
            bool many = towns.Count > 1;
            Intel(name, $"\"And {list} {(many ? "are" : "is")} still in Wehzek hands. Whichever road we pick, Brenas will ask when " +
                        $"we mean to take {(many ? "them" : "it")} back.\"",
                new[] { "Hub" }, Eq(VarOccupied, list));
        }

        t.Logic("BGroundHome", home.Append("Hub").ToArray());
    }

    /// <summary>The sea: where our fleet is (Aureus or the north), Lespia in the strait, Valgsland's ports.</summary>
    private static void BriefSea()
    {
        string ships = Num("RiziaDLC.Army_Unit_Ship_Total"), subs = Num("RiziaDLC.Army_Unit_Submarine_Total");
        IntelPick("BSea", "BSeaLespia",
            ($"{ships} + {subs} <= 0", "\"Nothing left at sea can still put up a fight, Your Majesty.\""),
            ($"{ships} <= 0", "\"The surface fleet is gone. Everything we have left fights beneath the waves.\""),
            (FleetSplit, "\"Half our destroyers are still babysitting that Palesian drillship off Aureus. Only the remainder are " +
                         "up here in the north.\""),
            (Is(VarFleetRecalled), "\"The Aureus squadron came north at your word. For once, the entire fleet is actually in our " +
                                   "waters.\""),
            ($"{ships} >= 5", "\"The whole fleet is massed in the north, with enough destroyers to own the Gulf of Moridia outright.\""),
            (null, "\"Every ship is in the north, though the line is stretched thin. They can contest the gulf; I wouldn't ask " +
                   "miracles beyond that.\""));
        string closed = Is(SupplyWar.VarLespiaStrait);
        IntelPick("BSeaLespia", "BSeaValgsland",
            (And(closed, Is("ZilleWar.Lespia_StraitThin")), "\"Lespia still keeps a patrol in the strait for us, just with fewer " +
                                                            "ships since Perla's pride was bruised.\""),
            (closed, "\"Lespian warships patrol the strait on our tab. Alvarez got his price, and he never lets us forget it.\""),
            (Is(SupplyWar.VarLespiaWithdrawn), "\"Lespia pulled its ships home. Alvarez meant to send a message, and we heard " +
                                               "it.\""),
            (Is(SupplyWar.VarLespiaFuel), "\"Lespia keeps its warships clear of the strait while Perla gladly sells fuel to Wehzek " +
                                          "tankers.\""),
            (Is(SupplyWar.VarLespiaGrievance), "\"Lespia keeps its ships out of the strait, and Alvarez never closes a ledger. " +
                                               "Right now we are written in the red.\""),
            (null, "\"Lespia holds its ships clear of the strait. Alvarez is sitting back, pricing how badly we want this war.\""));
        IntelPick("BSeaValgsland", "Hub",
            (Is(SupplyWar.VarValgslandPorts), "\"Meanwhile, Valgsland has shut its ports to our cargo, and its destroyers have " +
                                              "not left the Markian Sea.\""),
            (Is(SupplyWar.VarSubsGrounded), "\"And Valgsland still holds your word on our submarines. Their destroyers linger " +
                                            "in the Markian Sea to keep us honest.\""),
            (SupplyWar.EmbargoOn, "\"Valgsland's embargo on our cargo hasn't budged since the declaration. Hegel boasts of it in " +
                                  "every speech, and he has stopped pretending it is about anything but keeping Smolak in Zille.\""));
    }

    /// <summary>What Wehlen will do next: hold what it took of ours, counterattack, sit and wait, or dig in and hope.</summary>
    private static void BriefNext(string s, Func<string, string> held, Func<string, string> free)
    {
        var next = new List<(string, string)>();
        foreach (List<string> towns in Subsets(RizianCities))
        {
            string list = ZilleCampaign.JoinNames(towns);
            next.Add((And(Eq(VarOccupied, list), $"{s} >= 6"),
                $"\"Sit tight on what he stole. He will dig in at {list} and dare us to put shells into our own streets.\""));
        }

        string anyHeld = string.Join(" or ", ZilleCities.Select(c => $"({held(c)})"));
        next.Add((And($"{s} >= 8", held("Zille")),
            "\"Hit back. He has the numbers to lunge for Zille again, and he will, the instant our columns pull away from the " +
            "city.\""));
        next.Add((And($"{s} >= 8", free("Dapalle"), free("Mave Nortus")),
            "\"Strike back. He has the troops to spare, and the moment our advance stalls, he will drive straight at Dapalle and " +
            "Mave Nortus on the border.\""));
        next.Add(($"{s} >= 8", "\"Hit back. He has the strength for it, and he will slam into whatever line we leave thin behind " +
                               "our columns.\""));
        next.Add((And($"{s} >= 6", anyHeld),
            "\"Dig in and pray for his convoys. He lacks the men to attack, cannot afford another city falling, and bets our nerve " +
            "breaks before his.\""));
        next.Add(($"{s} >= 6", "\"Sit tight and wait on his convoys. He lacks the numbers to attack, cannot afford to lose Zille, " +
                               "and is betting our patience runs out first.\""));
        next.Add((null, "\"Hunker down and pray. What he has left might cling to a city, never retake one. His officers in Zille " +
                        "are already burning their papers.\""));
        IntelPick("BNext", "Hub", next.ToArray());
    }

    /// <summary>The last phase by name: our dead and theirs (the dispatch's own figures), and, at the second meeting, the line as it runs tonight.</summary>
    private static void BriefLast(string p2)
    {
        var ours = new List<(string, string)>();
        foreach ((string pc, string word) in new[] { ($"{Num(VarLastPhase)} >= 2", "The second phase"), ((string)null, "The first phase") })
        {
            for (int n = 0; n <= CountedUnits; n++)
            {
                ours.Add((And(pc, $"{Num(VarOurDead)} == {n}"), $"\"{word} of Northern Crown took a toll of {Men(n, 7)} men, Your " +
                                                                $"Majesty: killed, wounded or missing.\""));
            }

            ours.Add((pc, $"\"{word} of Northern Crown bled us for more than {Men(CountedUnits, 7)} men, Your Majesty: killed, " +
                          $"wounded or missing.\""));
        }

        Pick("BLast", Carlos, "BLastTheirs", ours.Select(x => (x.Item1 == string.Empty ? null : x.Item1, x.Item2)).ToArray());
        var theirs = new List<(string, string)> { ($"{Num(VarTheirDead)} <= 0", "\"On their side, we count only a few dozen men " +
                                                                                "lost. Wehlen has endured far worse months.\"") };
        for (int n = 1; n <= CountedUnits; n++)
        {
            theirs.Add(($"{Num(VarTheirDead)} == {n}", $"\"We put their losses at roughly {Men(n, 13)} men. Their papers, of course, " +
                                                       $"print a third of that.\""));
        }

        theirs.Add((null, $"\"By our tally, they bled more than {Men(CountedUnits, 13)} men. Naturally, their press admits to a " +
                          $"third of that.\""));
        IntelPick("BLastTheirs", "BLastLine", theirs.ToArray());

        // The second meeting: where the line runs tonight (the last meeting asks it as its own question).
        t.Logic("BLastLine", new[] { "BLastLineGo", "Hub" });
        var line = new List<(string, string)>
        {
            (And(Eq(VarHeldList, ""), Is(VarWallBroken)), "\"Where the front rests tonight, Wehlen still holds all four cities " +
                                                          "of Zille. We broke their wall, and got barely a step beyond it.\""),
            (Eq(VarHeldList, ""), "\"As things sit tonight, all four cities of Zille remain in Wehzek hands, and their wall hasn't " +
                                  "budged.\""),
        };
        foreach (List<string> h in Subsets(ZilleCities))
        {
            if (h.Count == ZilleCities.Length)
            {
                continue;
            }

            string hl = ZilleCampaign.JoinNames(h), ll = ZilleCampaign.JoinNames(ZilleCities.Where(c => !h.Contains(c)).ToList());
            line.Add((Eq(VarHeldList, hl), $"\"Tonight the front puts our flags over {hl}, while {ll} {Plural(ll)} still in Wehzek " +
                                           $"hands.\""));
        }

        t.Logic("BLastLineGo", new[] { "BLastLinePick" }, condition: p2);
        IntelPick("BLastLinePick", "BLastOcc", line.ToArray());
        var occ = new List<string>();
        foreach (List<string> towns in Subsets(RizianCities))
        {
            string list = ZilleCampaign.JoinNames(towns), name = $"BLastOcc{Key(list)}";
            occ.Add(name);
            t.Line(name, Carlos, $"\"And back across our own border, Wehzek troops still sit in {list}.\"", new[] { "Hub" }, condition: Eq(VarOccupied, list));
        }

        t.Logic("BLastOcc", occ.Append("Hub").ToArray());
    }

    /// <summary>The last meeting: where the observers would draw the line if the guns stopped tonight, and what the world would call it.</summary>
    private static void BriefLine()
    {
        var line = new List<(string, string)>
        {
            (Eq(VarHeldList, ""), "\"Back where it lay before a shot was fired, Your Majesty, save a few hills. Every city in " +
                                  "Zille would stay Wehzek.\""),
        };
        foreach (List<string> h in Subsets(ZilleCities))
        {
            if (h.Count == ZilleCities.Length)
            {
                continue;
            }

            string hl = ZilleCampaign.JoinNames(h), ll = ZilleCampaign.JoinNames(ZilleCities.Where(c => !h.Contains(c)).ToList());
            line.Add((Eq(VarHeldList, hl), $"\"Right through the heart of Zille, Your Majesty: {hl} under our flag, {ll} under " +
                                           $"theirs.\""));
        }

        DipPick("BLine", "BLineMeans", line.ToArray());
        DipPick("BLineMeans", "BLineOcc",
            (Is(ZilleOperation.CapturedVar("Zille")),
                "\"With Zille city in our hands, Konstantium would term it a divided territory. Hardly a defeat, yet shy of the " +
                "prize we marched for.\""),
            (null, "\"Without Zille city, the world will call this a lost war, no matter what else we hold. Smolak would see to " +
                   "it personally.\""));
        var occ = new List<(string, string)>();
        foreach (List<string> towns in Subsets(RizianCities))
        {
            string list = ZilleCampaign.JoinNames(towns);
            occ.Add((Eq(VarOccupied, list), $"\"And Wehlen would keep hold of {list} until a signed treaty forces them out.\""));
        }

        DipPick("BLineOcc", "Hub", occ.ToArray());
    }

    /// <summary>The objective is announced in the fixed order: the first council lays out the campaign, later ones its next step.</summary>
    private static void Objectives()
    {
        string phase3 = $"{Num(VarPhase)} >= 3";
        string lastMissed(string o) => And(Fought, IsNot(VarLastWon), $"{V(VarLastObjective)} == \"{o}\"");
        string retake = And(Later, Is(VarNextRetake));
        var objs = new List<string>();
        void O(string name, string cond, string text, string next = "PlanOrCarry")
        {
            objs.Add(name);
            t.Line(name, Carlos, text, new[] { next }, condition: cond);
        }

        O("ObjHarbor", And(First, Obj(Objective.Harbor)),
            "\"First on the board is Zille itself: the harbor, the railway station, and the Wehzek headquarters. Once Zille falls, " +
            "every Wehzek soldier south of the hills loses his lifeline to the sea.\"", "ObjHarbor2");
        t.Line("ObjHarbor2", Carlos,
            "\"Next, we climb into the hills for Auremina and its gold mines, then sweep the northern ports of Isor and Nanta " +
            "to win the war. The Staff calls it Operation Northern Crown: three phases, a month apiece, each launching from the " +
            "ground the last one took. Zille opens it.\"", new[] { "PlanOrCarry" });

        // A city we took and lost again comes first: the order of the campaign does not change, only what is left of it.
        O("ObjHarborBackLast", And(retake, Obj(Objective.Harbor), phase3),
            "\"We go back for Zille, Your Majesty. We won it once and let it slip, and Northern Crown has only this final phase " +
            "left. If the city isn't ours when the guns fall silent, the diplomats will freeze the line where we stand.\"");
        O("ObjHarborBack", And(retake, Obj(Objective.Harbor)),
            "\"Zille comes first, Your Majesty. We won it once and lost it, and nothing else we hold is safe until that harbor " +
            "is back in our hands.\"");
        O("ObjWallBackLast", And(retake, Obj(Objective.Wall), phase3),
            "\"Back up to Auremina, Your Majesty. Wehlen pried it from us, and their batteries on those ridges reach half the " +
            "ground we hold. This is the final phase: where our boots stand when the shooting stops is where the observers draw " +
            "the border.\"");
        O("ObjWallBack", And(retake, Obj(Objective.Wall)),
            "\"We go back for Auremina, Your Majesty. They wrested it from us, and from those ridges their guns reach half of " +
            "everything we hold.\"");
        foreach (string aim in new[] { "Isor and Nanta", "Isor", "Nanta" })
        {
            bool many = aim.Contains(" and ");
            O($"ObjPortsBack{Key(aim)}", And(retake, Obj(Objective.Ports), AimIs(aim), phase3),
                $"\"Back to {aim}, Your Majesty. We captured {(many ? "them" : "it")} once and lost {(many ? "them" : "it")} again. " +
                $"This is the final phase: whatever stretch of that coast is ours when it ends, we keep.\"");
        }

        O("ObjHarborLast", And(Later, Obj(Objective.Harbor), phase3),
            "\"Still Zille, Your Majesty. Northern Crown ends with this phase. If our flags aren't over the city when time runs " +
            "out, the diplomats will draw the border along whatever ground we hold.\"");
        O("ObjHarborL", And(Later, Obj(Objective.Harbor)),
            "\"Our target hasn't shifted, Your Majesty: Zille, the harbor, and the railway station. This next phase steps off " +
            "from our current lines the moment you give the word.\"");

        // The ports, named as they stand: "Isor" once Nanta is ours.
        string ports = And(Later, Obj(Objective.Ports));
        O("ObjPortsEarly", And(ports, Not(phase3), AimIs("Isor and Nanta")),
            "\"We are beating our own schedule, Your Majesty. With Auremina already in our pocket, the Staff drives straight for " +
            "Isor and Nanta. Seize both this phase, and we finish the war a month early.\"");
        foreach ((string port, string other) in new[] { ("Isor", "Nanta"), ("Nanta", "Isor") })
        {
            O($"ObjPortsEarly{port}", And(ports, Not(phase3), AimIs(port)),
                $"\"We are ahead of schedule, Your Majesty. With Auremina and {other} already secured, the Staff pushes straight " +
                $"on {port}. Take it this phase, and we end the war a month early.\"");
        }

        O("ObjPortsAgain", And(ports, lastMissed("Ports"), AimIs("Isor and Nanta")),
            "\"Still Isor and Nanta. There is no phase after this one, Your Majesty: every mile of that coast we hold stays ours, " +
            "and what we don't, Wehlen keeps.\"");
        foreach ((string port, string other) in new[] { ("Isor", "Nanta"), ("Nanta", "Isor") })
        {
            O($"ObjPortsAgain{port}", And(ports, lastMissed("Ports"), AimIs(port)),
                $"\"{port}, Your Majesty. With {other} already ours, {port} is the last port Wehlen has left. This is the final " +
                $"phase: whatever we hold on that coast when it ends, we keep.\"");
        }

        O("ObjPortsL", And(ports, AimIs("Isor and Nanta")),
            "\"Now for the last rung of the campaign: Isor and Nanta. Every Wehzek convoy unloads at one port or the other. Seize " +
            "both, and their garrison has nowhere left to go but home. The final phase of Northern Crown.\"");
        foreach ((string port, string other) in new[] { ("Isor", "Nanta"), ("Nanta", "Isor") })
        {
            O($"ObjPortsL{port}", And(ports, AimIs(port)),
                $"\"Now for the last rung of the campaign: {port}. Since {other} is ours, every Wehzek convoy unloads there. Seize " +
                $"it, and their garrison has nowhere left to go but home. The final phase of Northern Crown.\"");
        }

        O("ObjWallAgain", And(Later, Obj(Objective.Wall), lastMissed("Wall")),
            "\"Back into Auremina, Your Majesty. Those hills bled us last time, though at least we know where their guns sit now. " +
            "And this is the last phase: wherever our line stops is where the observers draw the border.\"");
        // The last phase goes for Auremina: the ports still Wehzek wait for the diplomats.
        string wallLast = And(Later, Obj(Objective.Wall), phase3);
        foreach (string left in new[] { "Isor and Nanta", "Isor", "Nanta", "" })
        {
            string wait = left == string.Empty ? "We already hold the ports." : $"The diplomats will have to settle {left}.";
            O($"ObjWallLastHeld{Key(left)}", And(wallLast, Is(VarWaited), Eq(VarPortsLeft, left)),
                $"\"That month we held cost us the clock, so our final phase goes to Auremina and its mines. {wait}\"");
            O($"ObjWallLast{Key(left)}", And(wallLast, Eq(VarPortsLeft, left)),
                $"\"Zille ate more of the calendar than the plan allowed, so this final phase goes to Auremina and its mines. {wait}\"");
        }

        O("ObjWallL", And(Later, Obj(Objective.Wall)),
            "\"Zille is ours, so the campaign rolls on to schedule: up the valley for Auremina and its mines. Take those hills, " +
            "and their northern garrison is cut clean off from everything south of it. That is the next phase of Northern Crown.\"");
        O("ObjWall", Obj(Objective.Wall),
            "\"Our mark is Auremina. Seize the hills and the mines, and their northern garrison is cut clean off from everything " +
            "south of it. That is the next phase of Northern Crown.\"");
        foreach ((string port, string other) in new[] { ("Isor", "Nanta"), ("Nanta", "Isor") })
        {
            O($"ObjPorts{port}", AimIs(port),
                $"\"Our mark is {port}. With {other} already ours, every Wehzek convoy has to unload there. Seize it, and their " +
                $"garrison has nowhere left to go but home. The final phase of Northern Crown.\"");
        }

        O("ObjPorts", null,
            "\"Our target is the northern coast, Isor and Nanta. Every Wehzek convoy unloads at one port or the other. Seize both, " +
            "and their garrison has nowhere left to go but home. The final phase of Northern Crown.\"");
        t.Logic("Obj", objs.ToArray());
        // The war plan (first council, or until one is chosen) or how it carries onto this objective. Not "Command": that is the
        // later question of who commands the operation, and sharing the name sent the first council round the plan forever.
        t.Logic("PlanOrCarry", new[] { "CommandPlan", "Carry" });
    }

    private const string Para = "RiziaDLC.Army_Unit_Paratrooper_Total";
    private const string Mount = "RiziaDLC.Army_Unit_Mountaineer_Total";
    private const int FeintLand = 12;      // land divisions needed to spare two for a feint

    /// <summary>All land divisions the King can put on the Zille front (marines go by sea).</summary>
    private static string LandUnits => "(" + string.Join(" + ", new[]
    {
        "Infantry", "Support", "Tank", "Mountaineer", "Paratrooper", "Mercenary", "Azaro", "GoldenGuard", "Sazon", "Toras",
    }.Select(u => Num($"RiziaDLC.Army_Unit_{u}_Total"))) + ")";

    /// <summary>
    /// The war plan, chosen once, as in c357: the officers weigh each plan against the army we actually have and against the
    /// whole campaign (the river to Zille, the Auremina hills, the northern coast), then the King gives the order.
    /// </summary>
    private static void ChooseWarPlan()
    {
        string tank = Num("RiziaDLC.Army_Unit_Tank_Total"), marine = Num("RiziaDLC.Army_Unit_Marine_Total");
        string ships = Num("RiziaDLC.Army_Unit_Ship_Total"), para = Num(Para), mount = Num(Mount), land = LandUnits;
        string canFeint = $"{land} >= {FeintLand}";
        string canArmor = $"{tank} >= 3";
        string canLanding = And($"{marine} >= 1", $"{ships} >= 2");
        string canDrop = $"{para} >= 1";
        string canMount = $"{mount} >= 1";

        t.Line("CommandPlan", Carlos,
            "\"Now for the campaign plan. Whatever doctrine you choose today, the Staff will drive it through every phase of Northern " +
            "Crown, until the last objective falls or the war ends. Mind you, plenty of plans look grand on paper that this army " +
            "cannot actually pull off.\"",
            new[] { "RFeint" }, condition: ChoosePlan);

        // The officers' reasoning, from the numbers.
        Pick("RFeint", Carlos, "RArmor",
            ($"{land} >= 16", "\"We have well over a dozen divisions on the roster. We can easily peel off two for a feint each " +
                              "time and still strike hard where it matters.\""),
            (canFeint, "\"We have roughly a dozen divisions on hand. Just enough to peel off two for a feint, and not many more.\""),
            (null, "\"A feint is a luxury we can't buy. With fewer than a dozen divisions to our name, every single one belongs " +
                   "on the real line.\""));
        Pick("RArmor", Carlos, "RSea",
            ($"{tank} >= 6", "\"Armor is our hammer: six tank divisions or more. Mass them on the river road and they'll crack " +
                             "the wall before Wehlen's reserves even get their boots on. Around Auremina's hills they'll have " +
                             "to trail the infantry, but everywhere else they can take the point.\""),
            (canArmor, "\"We've got steel enough for one proper armored punch at a time. Good for leading down the river road " +
                       "and along the coast, dead weight in the hills.\""),
            (null, "\"An armored breakthrough is off the table. Lining up two tank divisions in a column is just buying Wehzek " +
                   "gunners target practice.\""));
        t.Logic("RSea", new[] { "RSeaYes", "RSeaNoMarines", "RSeaNoShips", "RDrop" });
        Intel("RSeaYes", "\"Both Zille and Nanta lie open to the water. The marines are ready at Sallabes, with warships enough " +
                         "to put them ashore and cover their backs.\"",
            new[] { "RDrop" }, canLanding);
        Intel("RSeaNoMarines", "\"We have the hulls for a landing, just no marines to fill them. Rowing line infantry onto a defended " +
                               "beach isn't strategy, it's a slaughter.\"",
            new[] { "RDrop" }, And($"{ships} >= 2", $"{marine} < 1"));
        Intel("RSeaNoShips", "\"Our marines are ready to sail, but the fleet is too thin to ferry them in and shield the beach " +
                             "at once.\"",
            new[] { "RDrop" }, And($"{marine} >= 1", $"{ships} < 2"));
        t.Logic("RDrop", new[] { "RDropHarbor", "RDrop2", "RMount" });
        Intel("RDropHarbor", "\"The paratroopers can drop the night before, behind the city, never on it. Zille's anti-aircraft " +
                             "guns would shred them in their chutes.\"",
            new[] { "RMount" }, And(canDrop, Obj(Objective.Harbor)));
        Intel("RDrop2", "\"Send the paratroopers in under darkness before each assault. They'll seal the roads behind the Wehzeks " +
                        "and hold until our columns break through.\"",
            new[] { "RMount" }, canDrop);
        t.Logic("RMount", new[] { "RMountTad", "RMountCarlos", "Tactic" });
        t.Line("RMountTad", Taddeus,
            "\"And don't forget the mountaineers, Lieutenant. Those boys were bred for hills like Auremina: turn them loose on " +
            "the ridges while Wehlen stares down the roads.\"",
            new[] { "Tactic" }, condition: And(canMount, TaddeusHere));
        t.Line("RMountCarlos", Carlos,
            "\"Then there are the mountaineers. Hills like Auremina are what we trained them for: let them work the ridges while " +
            "Wehlen watches the roads.\"",
            new[] { "Tactic" }, condition: canMount);

        // The King's order, for the whole campaign.
        t.Line("Tactic", Carlos, "\"The map is yours, Your Majesty. How do we fight this?\"",
            new[] { "TDirect", "TFeint", "TArmor", "TLanding", "TDrop", "TMount" });
        t.Choice("TDirect", "\"No tricks. We hit them head-on every time, full weight down the main road, as fast as the engines " +
                            "will turn.\"", new[] { "TDirect2" },
            script: Set(VarApproach, "\"Direct\""));
        t.Line("TDirect2", Carlos,
            "\"Direct assaults, then. They'll see us coming, but if we're quick, their armor won't be up in time to meet us.\"", new[] { "PlanSet" });

        t.Choice("TFeint", "\"Keep their generals chasing shadows. Every blow opens with a feint somewhere else.\"", new[] { "TFeint2" }, condition: canFeint,
            script: Set(VarApproach, "\"Feint\""));
        t.Logic("TFeint2", new[] { "FeintHarbor", "FeintOther" });
        t.Line("FeintHarbor", Carlos,
            "\"For Zille, we make a racket toward Auremina and the hills. If they bite, their armor chases north and leaves Zille " +
            "holding the line with its garrison. Mind you, every feint costs us a day or two, and Wehlen will spend those hours " +
            "ferrying more men across the strait.\"",
            new[] { "PlanSet" }, condition: Obj(Objective.Harbor));
        t.Line("FeintOther", Carlos,
            "\"Every phase starts with a racket somewhere else to see how badly they strip the real target. It costs us a day " +
            "or two each time, and Wehlen will use every hour to ferry more men across the strait.\"", new[] { "PlanSet" });

        t.Choice("TArmor", "\"Put the tanks in front. Punch a hole and never let up.\"", new[] { "TArmor2" }, condition: canArmor,
            script: Set(VarApproach, "\"Armor\""));
        t.Line("TArmor2", Carlos,
            "\"The tanks lead, then. Their wall will hold us for a morning. After that, it's a race to the objective.\"", new[] { "PlanSet" });

        t.Choice("TLanding", "\"Hit them from the water. Put the marines ashore right at their backs.\"", new[] { "TLanding2" }, condition: canLanding,
            script: Set(VarApproach, "\"Landing\""));
        Intel("TLanding2", "\"The landing ships go in as the army pushes down the road, Zille first, then Nanta. Be clear on the " +
                           "price: if their coastal guns are still firing when the boats reach the surf, we will lose ships.\"", new[] { "PlanSet" });

        t.Choice("TDrop", "\"Drop the paratroopers behind their lines the night before every push. Let them wake up surrounded.\"", new[] { "TDrop2" }, condition: canDrop,
            script: Set(VarApproach, "\"Airborne\""));
        Intel("TDrop2", "\"By dawn they'll be clinging to a patch of earth behind Wehzek lines. Every time, it becomes a race: " +
                        "our army reaches them first, or Wehlen does.\"",
            new[] { "PlanSet" });

        t.Choice("TMount", "\"The mountaineers take point. Wherever there's a ridge, put them over it.\"", new[] { "TMount2" }, condition: canMount,
            script: Set(VarApproach, "\"Mountain\""));
        t.Line("TMount2", Carlos,
            "\"They'll own the high ground before a Wehzek sentry notices our trenches are lighter. Up in the hills they're in " +
            "their element, and down on the coast they'll cling to the flanking heights.\"", new[] { "PlanSet" });

        t.Line("PlanSet", Carlos,
            "\"Then that is our campaign doctrine, Your Majesty, first salvo to last. The Staff will cut every phase to fit it.\"",
            new[] { "Fleet" });
    }

    /// <summary>Later councils: the war plan carried onto the next objective, in its nearest sensible form, and the Staff says so.</summary>
    private static void CarryOn()
    {
        var names = new List<string>();
        void C(string name, string speaker, string cond, string text)
        {
            names.Add(name);
            if (speaker == null)
            {
                Intel(name, text, new[] { "CarryAsk" }, cond);
            }
            else
            {
                t.Line(name, speaker, text, new[] { "CarryAsk" }, condition: cond);
            }
        }

        string adapt(string a) => Eq(VarAdapt, a);
        string units = adapt("units");
        C("CHills", Carlos, adapt("hills"),
            "\"You ordered the tanks out front, Your Majesty, and these hills simply won't take them. We'll honor your plan as " +
            "far as the stone allows: infantry clears the valley road first, with the armor rumbling right on their heels to crush " +
            "whatever holds.\"");
        C("CInland", null, adapt("inland"),
            "\"Auremina lies too far inland for a direct landing. The marines will come ashore along the coast behind the hills " +
            "instead, raising enough alarm to pull Wehlen's reserves down to meet them.\"");
        C("CUnitsArmor", Carlos, And(units, PlanIs(Approach.Armor)),
            "\"Our tank ranks are too thin for another armored thrust, Your Majesty. We'll carry your plan as a straight push " +
            "down the road, with our remaining armor out front.\"");
        C("CUnitsLanding", null, And(units, PlanIs(Approach.Landing)),
            "\"We no longer have the ships and marines together for a sea landing, Your Majesty. The army goes in overland, and " +
            "the Staff will work with what we have.\"");
        C("CUnitsDrop", null, And(units, PlanIs(Approach.Airborne)),
            "\"Our paratroopers are spent, Your Majesty. With no one left to put in the sky, the Staff carries your plan forward " +
            "as a direct assault.\"");
        C("CUnitsMount", Carlos, And(units, PlanIs(Approach.Mountain)),
            "\"The mountaineers have nothing left to give, Your Majesty. Regular infantry will have to bleed for those ridges, " +
            "turning this phase into a direct assault.\"");
        string held(string city) => Is(ZilleOperation.CapturedVar(city));
        string both = AimIs("Isor and Nanta");
        C("CFeintWallCoast", Carlos, And(FormIs(Approach.Feint), Obj(Objective.Wall), held("Isor")),
            "\"We stick to your opening playbook and feint first. Put up a loud show along the coast, and their commanders will " +
            "have to strip the hills to answer it.\"");
        C("CFeintWall", Carlos, And(FormIs(Approach.Feint), Obj(Objective.Wall)),
            "\"Your doctrine holds: we feint before we strike. This time we rattle the coast road toward Isor, forcing them to " +
            "yank battalions down from the hills to guard it.\"");
        C("CFeintPorts", Carlos, And(FormIs(Approach.Feint), Obj(Objective.Ports), both),
            "\"A feint to open, just as before. We put on a loud show outside Nanta and see how thinly they leave Isor guarded.\"");
        C("CFeintIsor", Carlos, And(FormIs(Approach.Feint), Obj(Objective.Ports), AimIs("Isor")),
            "\"We open with a feint, as ordered. Make plenty of noise along the coast north of Isor and watch how many men they " +
            "pull out of the town.\"");
        C("CFeintNanta", Carlos, And(FormIs(Approach.Feint), Obj(Objective.Ports), AimIs("Nanta")),
            "\"A feint first, true to your plan. We stir up the hills south of Nanta and see what they strip from the port to " +
            "answer it.\"");
        C("CFeintHarborHills", Carlos, And(FormIs(Approach.Feint), Obj(Objective.Harbor), held("Auremina")),
            "\"We run your feint again. A loud push up the coast road toward Isor, and if their staff takes the hook, Zille faces " +
            "us with only its garrison.\"");
        C("CFeint", Carlos, FormIs(Approach.Feint),
            "\"Your feint opens the phase. We rattle the hills toward Auremina, and if they swallow the bait, Zille stands alone " +
            "on its garrison.\"");
        foreach (string aim in new[] { "Isor and Nanta", "Isor", "Nanta" })
        {
            C($"CArmorPorts{Key(aim)}", Carlos, And(FormIs(Approach.Armor), Obj(Objective.Ports), AimIs(aim)),
                $"\"Clear of the hills, your armor takes the lead once more. The coast road to {aim} was practically built for " +
                $"tank treads.\"");
        }

        C("CArmorPorts", Carlos, And(FormIs(Approach.Armor), Obj(Objective.Ports)),
            "\"With the hills behind us, your armor takes the point again. Flat, open coast road: proper tank country.\"");
        C("CArmor", Carlos, FormIs(Approach.Armor),
            "\"Armor takes the point, per your orders. Packed onto the river road, aimed straight at the harbor.\"");
        foreach (string port in new[] { "Isor", "Nanta" })
        {
            C($"CLanding{port}", null, And(FormIs(Approach.Landing), Obj(Objective.Ports), AimIs(port)),
                $"\"The landing holds to your plan, Your Majesty. Our marines come ashore beside {port} and sever the coast road " +
                $"behind it.\"");
        }

        C("CLandingPorts", null, And(FormIs(Approach.Landing), Obj(Objective.Ports)),
            "\"The landing holds to your plan, Your Majesty. Our marines come ashore between Isor and Nanta and slice the coast " +
            "road in two.\"");
        C("CLanding", null, FormIs(Approach.Landing),
            "\"Your sea plan stands. The marines push into the bay at the exact hour the army drives down the river.\"");
        C("CDropWall", null, And(FormIs(Approach.Airborne), Obj(Objective.Wall)),
            "\"The paratroopers drop the night before, as planned. This time onto the ridges behind Auremina, locking the road " +
            "until the army reaches them.\"");
        foreach (string port in new[] { "Isor", "Nanta" })
        {
            C($"CDrop{port}", null, And(FormIs(Approach.Airborne), Obj(Objective.Ports), AimIs(port)),
                $"\"The paratroopers drop the night before, per your plan. They land across the road behind {port} and hold it " +
                $"shut until our columns arrive.\"");
        }

        C("CDropPorts", null, And(FormIs(Approach.Airborne), Obj(Objective.Ports)),
            "\"The paratroopers drop after dark, as planned. They come down between Isor and Nanta and sever the coast road.\"");
        C("CDrop", null, FormIs(Approach.Airborne),
            "\"The paratroopers drop the night before, as planned. Behind Zille, never over it: those anti-aircraft batteries " +
            "would carve them out of the sky.\"");
        C("CMountWallT", Taddeus, And(FormIs(Approach.Mountain), Obj(Objective.Wall), TaddeusHere),
            "\"Now that's their kind of country, Lieutenant. Send them scrambling over the ridges while Wehlen stares down the " +
            "roads.\"");
        C("CMountWall", Carlos, And(FormIs(Approach.Mountain), Obj(Objective.Wall)),
            "\"These hills are what the mountaineers drilled for, Your Majesty. They'll slip across the ridges while Wehlen keeps " +
            "its eyes glued to the roads.\"");
        C("CMount", Carlos, FormIs(Approach.Mountain),
            "\"The mountaineers carry your doctrine wherever the slopes allow: seizing the flanking heights while the main columns " +
            "press along the road below.\"");
        C("CDirectAgain", Carlos, And(Obj(Objective.Harbor), Fought),
            "\"Same playbook, Your Majesty, same bitter road. Straight into Zille's teeth, hitting harder and faster than before.\"");
        C("CDirectWall", Carlos, Obj(Objective.Wall),
            "\"We hold to the plan you gave us, Your Majesty. Straight up the valley road, pushing as hard as these hills will " +
            "let us.\"");
        foreach (string port in new[] { "Isor", "Nanta" })
        {
            C($"CDirect{port}", Carlos, And(Obj(Objective.Ports), AimIs(port)),
                $"\"Head-on again, just as you set at the start. Drive down the coast road to {port} and punch straight into the " +
                $"port.\"");
        }

        C("CDirectPorts", Carlos, Obj(Objective.Ports),
            "\"Straight at them, true to your opening order. Barrel down the coast road through Isor and keep rolling into Nanta.\"");
        C("CDirect", Carlos, null,
            "\"Your opening plan stands, Your Majesty. Straight at their throat and fast enough to beat their armor to the punch.\"");
        t.Logic("Carry", names.ToArray());

        t.Logic("CarryAsk", new[] { "CarryAsk3", "CarryAsk2" });
        t.Line("CarryAsk3", Carlos, "\"Last briefing of the campaign, Your Majesty. Shall we walk the whole board before the final " +
                                    "orders leave this room?\"",
            new[] { "CarryAskYes3", "CarryAskNo" }, condition: $"{Num(VarPhase)} >= 3");
        t.Line("CarryAsk2", Carlos, "\"The Staff has this month's full accounting ready, Your Majesty, if you want it before the " +
                                    "orders go out.\"",
            new[] { "CarryAskYes", "CarryAskNo" });
        t.Choice("CarryAskYes", "\"Give me the month's full tally.\"", new[] { "Hub" });
        t.Choice("CarryAskYes3", "\"Lay it all out for me, one last time.\"", new[] { "Hub" });
        t.Choice("CarryAskNo", "\"No. Go on.\"", new[] { "Fleet" });
    }

    /// <summary>The Aureus squadron, the fleet and the submarines (SupplyWarRoom.cs), then the barrage.</summary>
    private static void FleetAndBarrage()
    {
        string ships = Num("RiziaDLC.Army_Unit_Ship_Total");
        t.Logic("Fleet", new[] { "FleetAsk", "Navy" });
        Intel("FleetAsk",
            "\"Now for the fleet. Half our destroyers are still sitting off the Aureus field, playing nursemaid to a Palesian " +
            "drillship.\"",
            new[] { "FleetAsk2" }, And(FleetSplit, $"{ships} >= 1"));
        Intel("FleetAsk2", "\"Call them north and the Wehzek navy loses the gulf. Leave them south and the Duke's drillship stays " +
                           "dead in the water.\"",
            new[] { "FleetNorth", "FleetStay" });
        t.Choice("FleetNorth", "\"Bring them north. Zille is the war we're fighting.\"", new[] { "FleetNorth2" }, cost: "-1 Authority",
            script: Set(VarFleetRecalled, "true") + Set("RiziaDLC.Diplomacy_Pales_Military_BlockDrillship", "false") +
                    Set("RiziaDLCSupport.Journal_Turn04_Pales_NavalWithdrawal", "true") + Set(SupplyWar.VarAureusRecalled, "true") +
                    $"{V("RiziaDLC.Resources_Authority")} = {Num("RiziaDLC.Resources_Authority")} - 1; " +
                    $"{V(SupplyWar.NpPales)} = {Num(SupplyWar.NpPales)} + 1; {V(SupplyWar.NpLespia)} = {Num(SupplyWar.NpLespia)} + 1; ");
        Intel("FleetNorth2", "\"I'll send the signal tonight. Reinhart will have his drillship working by the end of the week, and he'll thank no one for it.\"",
            new[] { "Navy" });
        t.Choice("FleetStay", "\"Keep the blockade tight. We'll fight Wehlen with the hulls we have.\"", new[] { "FleetStay2" });
        Intel("FleetStay2", "\"As you wish, Your Majesty. Wehlen's captains will enjoy the extra room in the gulf.\"", new[] { "Navy" });

        // The fleet's opening posture at the first council; its current orders, to keep or change, at the later ones.
        string landing = $"(({First}) and {PlanIs(Approach.Landing)}) or (({Later}) and {FormIs(Approach.Landing)})";
        SupplyWar.CouncilNavy(t, "Navy", "Barrage", LucitaHere, Is(VarCoastal), Obj(Objective.Harbor), Obj(Objective.Ports),
            landing, AskedNavyWhy, Later,
            $"({IsNot(ZilleOperation.CapturedVar("Zille"))}) or ({IsNot(ZilleOperation.CapturedVar("Nanta"))})");

        // The barrage: the King's own call, every operation (it costs shells each time).
        t.Logic("Barrage", new[] { "BarrageAsk", "Command" });
        t.Logic("BarrageAsk", new[] { "BarrageAskFirst", "BarrageAskLater" }, condition: Equip(BarrageCost));
        t.Line("BarrageAskFirst", Carlos,
            "\"One last question: the big guns. We can hammer their forward trenches all night before the infantry steps off. " +
            "It will chew through shells we may miss later, and the villages along that line will pay for it too.\"",
            new[] { "BarrageYes", "BarrageNo" }, condition: First);
        t.Logic("BarrageAskLater", new[] { "BarrageAskLast", "BarrageAskAgain", "BarrageAskSaved" });
        t.Line("BarrageAskLast", Carlos,
            "\"Finally, the artillery. No point hoarding shells for a phase that isn't coming. Give the word and we'll burn their " +
            "front line all night before the infantry moves.\"", new[] { "BarrageYes", "BarrageNo" }, condition: $"{Num(VarPhase)} >= 3");
        t.Line("BarrageAskAgain", Carlos,
            "\"The guns again, Your Majesty. Wehlen's men live in their deepest bunkers now, though anything they leave above " +
            "ground still gets smashed to scrap. Do we give them another night of it?\"", new[] { "BarrageYes", "BarrageNo" }, condition: $"{Num(VarBarrages)} >= 1");
        t.Line("BarrageAskSaved", Carlos,
            "\"Then there are the guns. Because you held them back last time, the batteries have shells enough for a full night's " +
            "barrage, should you want it.\"",
            new[] { "BarrageYes", "BarrageNo" });
        t.Choice("BarrageYes", "\"Level their line the night before. Hold nothing back.\"", new[] { "BarrageYes2" }, cost: $"-{BarrageCost} Military Equipment",
            script: Set(VarBombard, "true") + $"{V(VarBarrages)} = {Num(VarBarrages)} + 1; " +
                    $"{V("RiziaDLC.Resources_Military_Equipment")} = {Num("RiziaDLC.Resources_Military_Equipment")} - {BarrageCost}; ");
        t.Line("BarrageYes2", Carlos, "\"Consider it done. The batteries will be ranged by dusk.\"", new[] { "Command" });
        t.Choice("BarrageNo", "\"Hold the guns. Save the shells for worse days: the people huddled in those villages are still " +
                              "ours.\"", new[] { "BarrageNo2" });
        t.Line("BarrageNo2", Carlos, "\"Very well. Then the infantry earns every yard the hard way.\"", new[] { "Command" });

        Command();
    }

    /// <summary>
    /// Who commands, as vanilla's Pales briefing asks it: the King directs the phase on the war map, or grants the General Staff
    /// full authority and the Staff fights it off the map (<see cref="AutoResolve"/>). Asked at every council; the answer stands
    /// until the King changes it.
    /// </summary>
    private static void Command()
    {
        string staff = Is(VarDelegated);
        t.Logic("Command", new[] { "CmdFirst", "CmdStaffAgain", "CmdStaff", "CmdKing" });
        t.Line("CmdFirst", Carlos,
            "\"One last matter, Your Majesty, and better settled here than while the shells are falling. Will you command the " +
            "operation yourself from the war room, or hand the reins to the General Staff?\"",
            new[] { "CmdKingYes", "CmdStaffYes" }, condition: First);
        t.Line("CmdStaffAgain", Carlos,
            "\"The General Staff ran the last phase under your seal, Your Majesty. Do we keep the reins for this one, or are you " +
            "stepping into the war room yourself?\"",
            new[] { "CmdStaffKeep", "CmdKingTake" }, condition: And(staff, Is(VarLastStaff)));
        t.Line("CmdStaff", Carlos,
            "\"Your delegation to the Staff still stands for this phase, Your Majesty, unless you'd rather take the war room yourself.\"",
            new[] { "CmdStaffKeep", "CmdKingTake" }, condition: staff);
        t.Line("CmdKing", Carlos, "\"What of the war room, Your Majesty? Are you moving the pieces yourself again, or handing " +
                                  "this phase to the Staff?\"",
            new[] { "CmdKingKeep", "CmdStaffYes" });

        string toKing = Set(VarDelegated, "false");
        string toStaff = Set(VarDelegated, "true");
        t.Choice("CmdKingYes", "\"I take command myself. Not a division moves on that map without my word.\"", new[] { "CmdKingOk" }, script: toKing);
        t.Choice("CmdKingKeep", "\"My table, my orders. Just like before.\"", new[] { "CmdKingOk" }, script: toKing);
        t.Choice("CmdKingTake", "\"Clear the table. I'll run this phase myself.\"", new[] { "CmdKingOk" }, script: toKing);
        t.Choice("CmdStaffYes", "\"The General Staff has my full authority. Fight this phase as you see fit, and bring me the " +
                                "ledger when it's over.\"",
            new[] { "CmdStaffOk" }, script: toStaff);
        t.Choice("CmdStaffKeep", "\"Steady as you go, General. The Staff still holds my seal.\"", new[] { "CmdStaffOk" }, script: toStaff);

        t.Line("CmdKingOk", Carlos, "\"The table is yours, Your Majesty. We'll have the pins set before the ink dries on your " +
                                    "orders.\"", new[] { "Close" });
        t.Line("CmdStaffOk", Carlos,
            "\"Then the Staff takes it from here, Your Majesty. When the phase closes, you'll have our honest report, good news " +
            "or bad.\"",
            new[] { "CmdStaffOk2" });
        Opt("CmdStaffOk2", Taddeus, "\"They know their business, Lieutenant. Let them do it.\"", TaddeusHere, "Close");
    }

    private static string Met => $"{V(VarMeetings)} = {Num(VarMeetings)} + 1; ";

    private static void Closing()
    {
        t.Logic("Close", new[] { "CloseFirst", "CloseLater" });
        t.Line("CloseFirst", Carlos, "\"Your orders go straight to the wires, Your Majesty.\"", new[] { "Close2" }, condition: First);
        t.Line("Close2", Narrator, "Around the table, the generals snapped to attention and saluted me as one. \"Yes, Your Majesty.\"",
            new[] { "CloseA", "CloseB", "CloseC" });
        t.Choice("CloseA", "\"Luck to every one of us.\"", new[] { "CloseA2" });
        Intel("CloseA2", "\"We'll need every bit of it, Your Majesty.\"", new[] { "Close3" });
        t.Choice("CloseB", "\"For the Crown and Rizia.\"", new[] { "CloseB2" });
        t.Line("CloseB2", Carlos, "\"For the Crown and Rizia.\"", new[] { "Close3" });
        t.Choice("CloseC", "\"You will not fail me, General.\"", new[] { "CloseC2" });
        t.Line("CloseC2", Carlos, "\"My word on it, Your Majesty.\"", new[] { "Close3" });
        Intel("Close3", "\"The moment the first wire comes in from the front, I'll bring it to you.\"", new[] { "Close4" });
        t.Line("Close4", Narrator, "I stared at the silent map. The war for Zille was about to begin.", new[] { "Order" });

        string lastPhase = $"{Num(VarPhase)} >= {ZilleCampaign.LastPhase}";
        Pick("CloseLater", Carlos, "CloseLater2",
            (lastPhase, "\"The wires go out tonight. One final phase left in Northern Crown, Your Majesty. Win or bleed, the next " +
                        "time we stand around this table, we'll be talking terms for the peace.\""),
            (And(Obj(Objective.Ports), AimIs("Isor")), "\"The orders leave tonight, Your Majesty. If Isor falls, the next time " +
                                                       "we gather in this room, we roll up the maps and talk peace.\""),
            (And(Obj(Objective.Ports), AimIs("Nanta")), "\"Orders hit the wire tonight, Your Majesty. If Nanta falls, our next " +
                                                        "meeting in this chamber will be to settle the peace.\""),
            (Obj(Objective.Ports), "\"The orders move tonight, Your Majesty. If the ports fall, the next time we stand around " +
                                   "this table, it will be to write the peace.\""),
            (And(Obj(Objective.Harbor), Fought), "\"Orders go out tonight, Your Majesty. Back into Zille, and this time our boys " +
                                                 "know every corner waiting for them.\""),
            (Obj(Objective.Wall), "\"The orders leave tonight. Before first light, our columns will be grinding up the valley " +
                                  "road.\""),
            (null, "\"The orders move tonight, Your Majesty. The moment the front speaks, I'll be at your door.\""));
        Pick("CloseLater2", Narrator, "Order",
            (lastPhase, "Blacked-out trains rattled north all night, and I knew I wasn't the only one in Palas Rezna lying awake."),
            (And(Obj(Objective.Harbor), Fought),
                "On my way out, I saw that someone had drawn a small circle around Zille on the map in pencil, and then gone over it again in ink."),
            (Obj(Objective.Wall), "At the door, I glanced back to see a young captain stoop over the map, nudging a golden token " +
                                  "an inch closer to Auremina."),
            (Obj(Objective.Ports), "That night, the northbound trains rolled out without a single lamp."),
            (null, "Somewhere past Dapalle in the dark, crews were already rolling the guns forward."));
        t.Logic("Order", new[] { "End" },
            script: Set(VarOrderTurn, V(VarTurn)) + Set(VarDoneTurn, V(VarTurn)) + Set(WarFlow.VarCouncilHeld, "true") + Met);
    }

    /// <summary>Later councils: how the war plan worked in the operation just fought, tied to the result.</summary>
    private static void Assessment()
    {
        string good = And($"{Num(VarLossTier)} == 0", IsNot(VarSetback), Is(VarLastWon));
        string again = $"{Num(VarFought)} >= 2";   // the second assessment of the same plan says something new
        var names = new List<string>();
        void A(string name, string speaker, string cond, string text)
        {
            names.Add(name);
            if (speaker == null)
            {
                Intel(name, text, new[] { "Push" }, cond);
            }
            else
            {
                t.Line(name, speaker, text, new[] { "Push" }, condition: cond);
            }
        }

        string last(string a) => Eq(VarLastAdapt, a);
        A("AsHills", Carlos, last("hills"),
            "\"No surprises in those hills: the tanks stayed behind the infantry where they had to. Once we hit the coast road, " +
            "they take the lead again.\"");
        A("AsInland", null, last("inland"),
            "\"The coastal landing did its work: our marines drew Wehlen's reserves straight down from the hills. Now they have " +
            "eyes on every beach.\"");
        A("AsUnits2", Carlos, And(last("units"), again),
            "\"The blunt road again, Your Majesty, boots forward and no finesse. Until we rebuild the formations your plan calls " +
            "for, it's all we can do.\"");
        A("AsUnits", Carlos, last("units"),
            "\"We had to fight last phase the plain way, straight down the road. Without the units for your plan, there was no " +
            "other hand left to play.\"");
        A("AsFeint2G", Carlos, And(PlanIs(Approach.Feint), good, again),
            "\"New generals on their side after the first feint, Your Majesty, and the exact same bad habits. They bit again.\"");
        A("AsFeint2", Carlos, And(PlanIs(Approach.Feint), again),
            "\"Nobody bought the feint this time. They sit tight and count our columns before budging an inch. Next round, the " +
            "Staff starts earlier and makes it louder.\"");
        A("AsFeintG", Carlos, And(PlanIs(Approach.Feint), good),
            "\"They took the hook, Your Majesty. Two full days their reserves marched to save a town we never meant to touch. " +
            "Smolak's generals won't fall for that twice, so the Staff keeps the plan and swaps the bait.\"");
        A("AsFeint", Carlos, PlanIs(Approach.Feint),
            "\"The feint barely paid its way. Their reserves stalled, though never for long enough. Even so, their armor is still " +
            "guessing, and the plan stands.\"");
        A("AsArmor2G", Carlos, And(PlanIs(Approach.Armor), good, again),
            "\"Armor carried it again. The moment our tanks roll out front, Wehzek infantry drop their spades and find somewhere " +
            "else to be.\"");
        A("AsArmor2", Carlos, And(PlanIs(Approach.Armor), again),
            "\"We are running those tanks down to bare tracks, Your Majesty. Fitters are under them all night, and we still field " +
            "fewer hulls up front than last month.\"");
        A("AsArmorG", Carlos, And(PlanIs(Approach.Armor), good),
            "\"Your tanks earned their keep, Your Majesty. Once they punched through the wall, nothing Wehlen threw in their path " +
            "held for long.\"");
        A("AsArmor", Carlos, PlanIs(Approach.Armor),
            "\"The armor got through, yes, and left too many hulks smoking along the road. Worse, the Wehzeks have caught on: " +
            "they wait for the infantry trailing behind.\"");
        A("AsLanding2G", null, And(PlanIs(Approach.Landing), good, again),
            "\"Our marines hit the sand again and found the beaches emptier than last time. Wehlen simply doesn't have the men " +
            "left to guard every cove.\"");
        A("AsLanding2", null, And(PlanIs(Approach.Landing), again),
            "\"Wehlen learned from the first landing. They hauled guns onto every headland we touched before, and this shore cost " +
            "us far more.\"");
        A("AsLandingG", null, And(PlanIs(Approach.Landing), good),
            "\"We caught them facing the wrong way when the boats came in. Even now they are stripping battalions off the front " +
            "just to watch the surf.\"");
        A("AsLanding", null, PlanIs(Approach.Landing),
            "\"The landing succeeded, though we bled for that sand. Every Wehzek gun crew along that coast knows the silhouette " +
            "of our boats now.\"");
        A("AsDrop2G", null, And(PlanIs(Approach.Airborne), good, again),
            "\"Our paratroopers held again until the columns broke through to them. Every Wehzek battalion pinned in the rear " +
            "watching the sky is one missing at the front, and it shows.\"");
        A("AsDrop2", null, And(PlanIs(Approach.Airborne), again),
            "\"We left the paratroopers cut off too long a second time. Nobody who walked back out is cracking jokes about the " +
            "drop anymore.\"");
        A("AsDropG", null, And(PlanIs(Approach.Airborne), good),
            "\"Right to plan: the paratroopers hung on until our columns rolled up. Now Wehlen keeps a battalion parked behind " +
            "every line, staring at the clouds.\"");
        A("AsDrop", null, PlanIs(Approach.Airborne),
            "\"The paratroopers held their ground, though we left them out on a limb far too long. Good men died listening for " +
            "our columns to arrive.\"");
        A("AsMount2G", Carlos, And(PlanIs(Approach.Mountain), good, again),
            "\"Over the crests again before the Wehzeks even thought to look up. They know our mountaineers' badge by heart now, " +
            "Your Majesty, and they still have no answer for them.\"");
        A("AsMount2", Carlos, And(PlanIs(Approach.Mountain), again),
            "\"Our mountaineers climbed for those heights again and bled for them again. Every time the Staff tallies their roster, " +
            "the page comes back shorter.\"");
        A("AsMountGT", Taddeus, And(PlanIs(Approach.Mountain), good, TaddeusHere),
            "\"Straight over the crests, Lieutenant, and not one of them looked up. Didn't I tell you they wouldn't?\"");
        A("AsMountG", Carlos, And(PlanIs(Approach.Mountain), good),
            "\"Our mountaineers owned the crests before Wehlen realized they had slipped our lines. You read this country right, " +
            "Your Majesty.\"");
        A("AsMount", Carlos, PlanIs(Approach.Mountain),
            "\"Our mountaineers won the ridges, though the Wehzek positions below made them bleed for every single crest.\"");
        A("AsDirect2G", Carlos, And(good, again),
            "\"Head-on again, and the push held. Wehzek armor still rolls up a day late. I doubt their crews even expect to arrive " +
            "in time anymore.\"");
        A("AsDirect2", Carlos, again,
            "\"Straight down the main road again, and the point men paid the butcher's bill again. Wehlen mines every obvious " +
            "approach now, Your Majesty, and we only take the obvious ones.\"");
        A("AsDirectG", Carlos, good,
            "\"Hard and straight, just as you ordered. Their armor keeps showing up a day behind us, and our boys don't even bother " +
            "checking the horizon anymore.\"");
        A("AsDirect", Carlos, null,
            "\"Hitting them head-on works, Your Majesty, though the lead companies pay the bill. Wehlen doesn't have to guess " +
            "which road we're coming down anymore.\"");

        t.Logic("Assess", new[] { "AssessGo", "Push" });
        t.Logic("AssessGo", names.ToArray(), condition: And(Later, Fought, IsNot(VarWaited)));
    }

    /// <summary>One matter per progress meeting, in rotation: the men's rest, their morale, the supply roads, the reserves.</summary>
    private static void Matters()
    {
        string m(string x) => Eq(VarMatter, x);
        t.Logic("Matter", new[] { "MRest", "MMorale", "MSupply", "MSupplyWall", "MReinforcePales", "MReinforce", "MReinforceSouth", "Obj" });
        t.Line("MRest", Carlos,
            "\"That month off the line put life back in the men, Your Majesty. Letters from home finally caught up, and the cooks " +
            "remembered food exists besides beans.\"",
            new[] { "Obj" }, condition: m("Rest"));

        t.Line("MMorale", Carlos,
            "\"Before we turn to the map, Your Majesty, a word on the men. Our first-wave divisions haven't left the line since " +
            "the declaration, and the chaplains tell me the letters going home read a lot darker now.\"", new[] { "MMoraleA", "MMoraleB" }, condition: m("Morale"));
        t.Choice("MMoraleA", "\"Pull them off the line. Fresh divisions take the point.\"", new[] { "MMoraleA2" });
        t.Line("MMoraleA2", Carlos, "\"Costs us a day on the roads, but the men will know somebody up here is keeping count. I'll " +
                                    "see to it.\"", new[] { "Obj" });
        t.Choice("MMoraleB", "\"No rotation yet. Tell them this war ends sooner if we keep pushing.\"", new[] { "MMoraleB2" });
        t.Line("MMoraleB2", Carlos, "\"As you say, Your Majesty. They'd rather hear that from their King, though I suppose they'll " +
                                    "take it from me.\"", new[] { "Obj" });

        t.Line("MSupply", Carlos,
            "\"My quartermasters are grumbling again, Your Majesty, and for once I can't shout them down. Wehlen dropped every " +
            "bridge on the way out, so every mile we gain stretches the fuel trucks thinner.\"", new[] { "MSupplyA", "MSupplyB", "MSupplyC" }, condition: And(m("Supply"), Is(VarWallBroken)));
        t.Line("MSupplyWall", Carlos,
            "\"The quartermasters are right to complain. We are cramming an entire army down two roads toward that wall, and Wehzek " +
            "artillery has both of them zeroed to the yard.\"", new[] { "MSupplyD", "MSupplyC" }, condition: m("Supply"));
        t.Choice("MSupplyD", "\"Put the engineers to work. Cut a third road.\"", new[] { "MSupplyD2" });
        t.Line("MSupplyD2", Carlos, "\"It'll be rough going through the hills, Your Majesty. Still, their spotters don't know " +
                                    "it yet, and our trucks will be past before their guns catch on.\"", new[] { "Obj" });
        t.Choice("MSupplyA", "\"Engineers first, on the bridges. An army only travels as far as its roads.\"", new[] { "MSupplyA2" });
        t.Line("MSupplyA2", Carlos, "\"Right behind the first wave, then. Those bridges will be standing before the trucks ever " +
                                    "need them.\"", new[] { "Obj" });
        t.Choice("MSupplyB", "\"Let Wehlen fuel us. Use the depots we took.\"", new[] { "MSupplyB2" }, condition: Is(ZilleOperation.CapturedVar("Zille")));
        t.Choice("MSupplyC", "\"Hold the convoys till nightfall.\"", new[] { "MSupplyC2" });
        t.Line("MSupplyC2", Carlos, "\"Without lights, then. Slower, and the drivers will hate it, but more of the trucks will arrive.\"", new[] { "Obj" });
        t.Line("MSupplyB2", Carlos, "\"Their railway yards are sitting on plenty of fuel, Your Majesty, and our tanks won't care " +
                                    "whose flag was on the drums. I'll get a tally tonight.\"",
            new[] { "Obj" });

        t.Line("MReinforcePales", Carlos,
            "\"Balle just turned out the reserve classes, Your Majesty, and half are already on trains south to the Palesian border. " +
            "Zille makes do with what's left.\"", new[] { "MReinA", "MReinB" },
            condition: And(m("Reinforce"), "Variable[\"RiziaDLC.Pales_War\"] == true", IsNot(LostVar("Balle"))));
        t.Line("MReinforce", Carlos,
            "\"The reserves we called up at the declaration just finished drill at Balle. Eleven thousand men, Your Majesty, and " +
            "most haven't heard a shot fired in anger.\"", new[] { "MReinA", "MReinB" }, condition: And(m("Reinforce"), IsNot(LostVar("Balle"))));
        t.Line("MReinforceSouth", Carlos,
            "\"The reserves we called up at the declaration just finished drill at Montaklar. Eleven thousand men, Your Majesty, " +
            "and most haven't heard a shot fired in anger.\"", new[] { "MReinA", "MReinB" }, condition: m("Reinforce"));
        t.Choice("MReinA", "\"Send them to the quiet sectors first. Let them learn their trade before they bleed.\"", new[] { "MReinA2" });
        t.Line("MReinA2", Carlos, "\"The old hands will thank you for the breather. I'll see to it.\"", new[] { "Obj" });
        t.Choice("MReinB", "\"Throw them where they're needed. Nothing teaches faster.\"", new[] { "MReinB2" });
        t.Line("MReinB2", Carlos, "\"True enough, Your Majesty. Some only get the one lesson.\"", new[] { "Obj" });
    }
}
