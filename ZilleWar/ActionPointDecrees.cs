using SuzerainModdingKit;

namespace ZilleWar;

/// <summary>
/// Royal decrees of every Rizia game that add war action points, signable from Turn 1 (step 7, when vanilla's own construction
/// decrees appear) to Turn 7, so that they can be finished before any war operation, the Pales war's included.
/// Vanilla raises RiziaDLC.War_ActionPoints (initial 4; the WarConfiguration's actionPointsPerTurnVariable, read by
/// WarFlowManager.ActionPointsPerTurn when a war turn starts) in exactly two places: the OnAddStatusEffectInstruction of the
/// Romus Toras Military Academy (3-turn construction) and of the Mermi Logistics Hub (2-turn construction), each "+= 1" when the
/// finished building's status lands on its city at a turn change. These decrees do the same: their project time is counted from
/// the turn they were signed (like the Montaklar resorts), and on the first step of the turn they finish, War_ActionPoints is
/// raised by one and a saved ZilleWar.Decree_&lt;key&gt;_Done flag makes sure it happens once. They never touch vanilla's academy
/// or logistics hub, which still add their own points.
/// Everything is built inside <see cref="RegisterActionPointDecrees"/>, never in static field initializers (the class is partial).
/// </summary>
internal static partial class WarDecrees
{
    private const string ApStaffCourse = "GeneralStaffCourse";
    private const string ApSignals = "FieldSignalsNetwork";
    private const string ApRailway = "MilitaryRailwayTimetables";

    private const string ApVar = "RiziaDLC.War_ActionPoints";

    /// <summary>Each decree's key and project turns (a property: see the class remarks).</summary>
    private static (string key, int turns)[] ApProjects => new[] { (ApStaffCourse, 2), (ApSignals, 2), (ApRailway, 2) };

    private static string ApDoneVar(string key) => $"ZilleWar.Decree_{key}_Done";
    private static bool ApDone(string key) => Variables.GetBool(ApDoneVar(key));

    /// <summary>From Turn 1 step 7 (vanilla's HiddenUntil of its construction decrees) to the end of Turn 7.</summary>
    private static string ApWindow => $"({RTurn} >= 2 || {RStep} >= 7) && {RTurn} <= 7";

    internal static void RegisterActionPointDecrees()
    {
        foreach ((string key, _) in ApProjects)
        {
            Variables.Register(ApDoneVar(key));
            Vanilla.Expose(ApDoneVar(key));
        }

        AddActionPointDecreeList();
        AddActionPointCards();
    }

    internal static void ActionPointStep() => Run("action point projects", ApCompletion);

    /// <summary>Projects finish on the first step of the turn their time runs out: +1 war action point each, once.</summary>
    private static void ApCompletion()
    {
        foreach ((string key, int turns) in ApProjects)
        {
            if (!Enacted(key) || ApDone(key) || WorldSystems.Turn < EnactTurn(key) + turns)
            {
                continue;
            }

            Variables.Set(ApDoneVar(key), true);
            PwAdd(ApVar, 1);
            Core.Log.Msg($"WarDecrees: {key} finished on turn {WorldSystems.Turn}; war action points now {Variables.GetInt(ApVar)}.");
        }
    }

    private static void AddActionPointDecreeList()
    {
        var list = new List<Decree>
        {
            new(ApStaffCourse, "Order", OrderPath, "Open a Staff Course at the General Staff College",
                "-1 Authority\n-3 Budget\n~2 Turn Course\n+1 Military Action Points On Completion",
                "A short and demanding course for captains and majors opens at the General Staff College in Porte Drazon, teaching " +
                "the drafting of orders, the coordination of infantry, armor and artillery, and the conduct of operations on a map " +
                "rather than on the parade ground. Instructors are drawn from the best of the army's staff officers and from foreign " +
                "academies willing to lend them.\n\n" +
                "Our brigades are led by brave men, but too few of them can plan beyond the next hill. With trained staffs, " +
                "headquarters will be able to direct more operations at once. Once the first class graduates, the army gains one " +
                "more action point in every turn of war operations.",
                ApWindow,
                $"{Authority} -= 1;\n{Budget} -= 3;\n" + Std(MilitaryPassed),
                new[] { LowAuthority(0), LowBudget(2) },
                new[] { 1, 0, -1, 0, 0, 1, 0, 1, 0, 0, -1, -1, 1 },
                () => { }),

            new(ApSignals, "Construction", ConstructionPath, "Build a Field Telephone and Radio Network",
                "-2 Authority\n-4 Budget\n~2 Turn Construction\n+1 Military Action Points On Completion",
                "Army engineers will lay trunk telephone lines between the garrisons and the General Staff, and every brigade " +
                "headquarters will receive field radio sets and trained operators. Orders that now travel by dispatch rider and " +
                "courier will reach the front in minutes.\n\n" +
                "The equipment is costly and much of it must be bought abroad, and the Ministry of Finance will ask why the army needs " +
                "a telephone in every valley. But a command that can speak to its units can move them. Once the network is complete, " +
                "the army gains one more action point in every turn of war operations.",
                ApWindow,
                $"{Authority} -= 2;\n{Budget} -= 4;\n" + Std(MilitaryPassed),
                new[] { LowAuthority(1), LowBudget(3) },
                new[] { 1, -1, -1, 0, 1, 1, 1, 0, 0, -1, 0, 0, 1 },
                () => { }),

            new(ApRailway, "Order", OrderPath, "Draw Up Military Railway Timetables",
                "-1 Authority\n-2 Budget\n~2 Turn Preparation\n+1 Military Action Points On Completion",
                "The officers of the new staff course will work with the Royal Railways to prepare mobilization timetables for every " +
                "line in the Kingdom: which trains carry which units, in what order, through which junctions, and how fast the rolling " +
                "stock can be returned for the next load. In war the railways will run on the army's schedule.\n\n" +
                "The railwaymen will grumble at the officers in their offices, and civilian traffic will give way when the plans are " +
                "put to use. In exchange, troops and supplies will arrive where they are needed in days instead of weeks. Once the " +
                "timetables are ready, the army gains one more action point in every turn of war operations.",
                $"{ApWindow} && {On(ApStaffCourse)}",
                $"{Authority} -= 1;\n{Budget} -= 2;\n" + Std(MilitaryPassed),
                new[] { LowAuthority(0), LowBudget(1) },
                new[] { 1, 0, 0, 0, 0, 1, 0, 1, 0, 0, 0, -1, 1 },
                () => { }),
        };

        foreach (Decree d in list)
        {
            if (!Decrees.Exists(x => x.Key == d.Key))
            {
                Decrees.Add(d);
            }
        }
    }

    private static void AddActionPointCards()
    {
        AddCard(new("ZilleWar_Military_GeneralStaffCourse", "Military", "ZilleWar.DecPol_GeneralStaffCourse", "General Staff Course",
            "Captains and majors are trained at the General Staff College in the drafting of orders and the conduct of operations.",
            () => ApDone(ApStaffCourse)));
        AddCard(new("ZilleWar_Military_FieldSignalsNetwork", "Military", "ZilleWar.DecPol_FieldSignalsNetwork", "Field Telephone and Radio Network",
            "Trunk telephone lines and field radios link the brigade headquarters to the General Staff.",
            () => ApDone(ApSignals)));
        AddCard(new("ZilleWar_Military_RailwayTimetables", "Military", "ZilleWar.DecPol_RailwayTimetables", "Military Railway Timetables",
            "The Royal Railways keep mobilization timetables for every line, and run on the army's schedule in time of war.",
            () => ApDone(ApRailway)));
    }
}
