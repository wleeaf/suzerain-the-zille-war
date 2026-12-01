using SuzerainModdingKit;
using static ZilleWar.Talk;

namespace ZilleWar;

/// <summary>
/// Vanilla Turn 7 adjusted for the Zille war. By Turn 7 the war may still be fought, or be over (liberated,
/// lost or ceasefired), and the vanilla Pales war may be running at the same time.
/// - This file: shared Lua conditions, the House of Delegates (c384 and its sub-conversations c385-c388),
///   the Wehzek medicine decision and the Turn 7 newspapers.
/// - EarlyT7Diplomacy: Rumburg (c389), Duke Reinhart (c393), Derdia (c377, c380-c383, c378/c379).
/// - EarlyT7Home: the security councilor (c396), Rico (c398, c399), Hugo and Manus (c395), dinner (c394), Pabel (c392).
/// Variables others can read: ZilleWar.E7_ZilleAdmin ("brenas" | "imperii" | "undecided"),
/// ZilleWar.E7_RumburgPriority ("zille" | "pales" | "both"), ZilleWar.E7_RumburgWarned, ZilleWar.E7_RumburgPromise,
/// ZilleWar.E7_ZilleGold ("rumburg" | "market" | "later"), ZilleWar.E7_ReferendumFloated.
/// </summary>
internal static class EarlyT7
{
    // ------------------------------------------------------------------ shared Lua

    public const string VarZilleAdmin = "ZilleWar.E7_ZilleAdmin";
    public const string VarRumburgPriority = "ZilleWar.E7_RumburgPriority";
    public const string VarRumburgWarned = "ZilleWar.E7_RumburgWarned";
    public const string VarRumburgPromise = "ZilleWar.E7_RumburgPromise";
    public const string VarZilleGold = "ZilleWar.E7_ZilleGold";
    public const string VarReferendumFloated = "ZilleWar.E7_ReferendumFloated";
    private const string VarNewsDerdiaG = "ZilleWar.E7_News_DerdiaG";
    private const string VarNewsDerdiaV = "ZilleWar.E7_News_DerdiaV";
    private const string VarNewsWehlenNorth = "ZilleWar.E7_News_WehlenNorth";
    private const string VarNewsWarTax = "ZilleWar.E7_News_WarTax";
    private const string VarNewsLespiaBothSides = "ZilleWar.E7_News_LespiaBothSides";
    // The King's answer on who governs Zille, as bools for the House recompute rows (a divided Zille; a liberated one moves
    // vanilla's own ZilleOwnership flags, LateState).
    public const string VarAdminBrenas = "ZilleWar.E7_ZilleAdmin_Brenas";
    public const string VarAdminImperii = "ZilleWar.E7_ZilleAdmin_Imperii";
    /// <summary>The war profits tax was signed before any war in Pales: it was a Zille war tax, and the Voice's Pales-worded
    /// stories about it stay hidden or rewritten even after the Pales war starts.</summary>
    private const string VarWarTaxForZille = "ZilleWar.E7_WarTaxForZille";

    public static readonly string Declared = WarFlags.LDeclared;
    public static readonly string Peace = WarFlags.LPeace;
    public static readonly string Act = WarFlags.LActive;
    public static readonly string Lib = WarFlags.L(WarFlags.Liberated);
    public static readonly string Def = WarFlags.L(WarFlags.Defeated);
    public static readonly string Cf = $"{WarFlags.L(WarFlags.Ceasefire)} and {WarFlags.LNot(WarFlags.Liberated)} and {WarFlags.LNot(WarFlags.Defeated)}";
    public static readonly string Over = WarFlags.L(WarFlags.Over);
    public static readonly string Two = WarFlags.L(WarFlags.TwoWars);
    // After the war (always the case from Turn 7 on): liberated / divided (Zille city ours, the rest Wehzek) / lost,
    // each either by the King's own ceasefire or by the armistice when the offensive ran out.
    public static readonly string Part = LK.Part;
    /// <summary>Part, yet every Zille city Rizian: the Mave Nortus Treaty's Aure term gave back the last one (ZilleTreaty.ApplyMap).</summary>
    private static readonly string PartAll = $"{LK.Part} and {Front.LWehzekExactly(Array.Empty<string>())}";
    public static readonly string Lost = LK.Lost;
    public static readonly string KingCf = WarFlags.L(WarFlags.Ceasefire);
    public static readonly string NoKingCf = WarFlags.LNot(WarFlags.Ceasefire);
    public static readonly string NoPales = WarFlags.LNot("RiziaDLC.Pales_War");
    /// <summary>The Zille war is being fought and the Pales war is not: vanilla's generic war lines apply to Zille.</summary>
    public static readonly string ZilleOnly = $"{Act} and {NoPales}";
    public static readonly string Rpp = "Variable[\"RiziaDLC.HouseElections_RPPWinsSeats\"] == true";
    public static readonly string NotRpp = "Variable[\"RiziaDLC.HouseElections_RPPWinsSeats\"] ~= true";

    public static string Num(string v) => $"({V(v)} or 0)";
    public static string Inc(string v, int d) => $"{V(v)} = {Num(v)} + ({d}); ";
    public static string Str(string v, string value) => $"{V(v)} = \"{value}\"; ";

    /// <summary>Vanilla's "Pales_War == true" branch also plays under <paramref name="cond"/>: a logic node off the
    /// branching entry <paramref name="hub"/> that jumps to the war line <paramref name="target"/>.</summary>
    public static void Widen(Talk t, string name, int hub, int target, string cond) =>
        t.Logic(name, new[] { "#" + target }, condition: cond, hooks: From(hub));

    // ------------------------------------------------------------------ registration

    public static void Register()
    {
        foreach (string v in new[]
                 {
                     VarZilleAdmin, VarRumburgPriority, VarRumburgWarned, VarRumburgPromise, VarZilleGold, VarReferendumFloated,
                     VarNewsDerdiaG, VarNewsDerdiaV, VarNewsWehlenNorth, VarNewsWarTax, VarNewsLespiaBothSides,
                     VarRepBluds, VarRepDerdians, VarAdminBrenas, VarAdminImperii, VarWarTaxForZille,
                 })
        {
            Variables.Register(v);
        }

        // Who governs a divided Zille moves the Houses for good: vanilla recomputes House standing after every fragment, so a
        // one-off change in the debate's script would be gone by the next scene.
        Vanilla.Expose(VarAdminBrenas);
        Vanilla.Expose(VarAdminImperii);
        WarDecrees.AddRow("HouseOpinions_DialoguesTwelve", $"{VarAdminBrenas} == true && {LateState.VarDivided} == true",
            "RiziaDLC.Country_HouseSazon += 1;\nRiziaDLC.Country_HouseToras -= 1;");
        WarDecrees.AddRow("HouseOpinions_DialoguesTwelve", $"{VarAdminImperii} == true && {LateState.VarDivided} == true",
            "RiziaDLC.Country_HouseSazon -= 1;");

        // Wehzek medicine for an army fighting Wehlen: never while or after the war.
        Vanilla.Gate("Turn07_Decision_War_Both_WehlenDrugs", WarFlags.XPeace);

        RegisterHouseOfDelegates();
        RegisterPalesWarUpdate();
        RegisterZilleDebate();
        RegisterPublicOpinion();
        RegisterReligion();
        RegisterNews();

        EarlyT7Diplomacy.Register();
        EarlyT7Home.Register();
    }

    // ------------------------------------------------------------------ c384 House of Delegates II

    private static void RegisterHouseOfDelegates()
    {
        var t = new Talk("Rizia/Turn 7/A_HouseOfDelegatesII", "ZilleWar.E7.HoD.");
        // Generic war lines (Hugo's "shutter the House while the war is ongoing", "this turbulent time", Sal's prayer for
        // the troops, the King's "we are at war", "God bless our troops") also play during the Zille war.
        Widen(t, "HugoGrim", 17, 16, ZilleOnly);
        Widen(t, "ManusTurbulent", 89, 88, ZilleOnly);
        Widen(t, "DariaTurbulent", 101, 100, ZilleOnly);
        Widen(t, "SalPrayer", 115, 118, ZilleOnly);
        Widen(t, "WelfareWar", 184, 183, ZilleOnly);
        Widen(t, "RemindWar", 188, 187, ZilleOnly);
        Widen(t, "BlessTroops", 203, 206, ZilleOnly);
        Widen(t, "RemindWarD", 243, 256, ZilleOnly);
        Widen(t, "WelfareWarD", 251, 248, ZilleOnly);
        Widen(t, "BlessTroopsD", 273, 268, ZilleOnly);
        // After the Zille war (no Pales war): Sal's opening prayer remembers the fallen.
        t.Variant("SalFallen", 119, new[] { 117 }, $"{Over} and {NoPales}", "Sal Ignacius",
            "\"We commend the souls of all who fell in Zille, and pray for the wisdom to guide this kingdom down roads of prosperity " +
            "and peace.\"",
            new[] { "#120" });
        t.Register();
    }

    // ------------------------------------------------------------------ c385 Pales war update and tax (both wars, or after Zille)

    private static void RegisterPalesWarUpdate()
    {
        const string conv = "Rizia/Turn 7/Pales War Update And Tax";
        var t = new Talk(conv, "ZilleWar.E7.PalesTax.");
        t.Variant("Doubt18Act", 18, new[] { 17, 19, 23 }, Act, "Manus Sazon",
            "\"You ask a great deal, Your Majesty. My party cannot easily back a second war while the first still burns in Zille.\"",
            new[] { "#11" });
        t.Variant("Doubt18Lib", 18, new[] { 17, 19, 23 }, Lib, "Manus Sazon",
            "\"Brenas owes the army its gratitude for bringing Zille home. Even so, my party struggles to stomach another war " +
            "so soon, and against the Grand Duchy no less.\"",
            new[] { "#11" });
        t.Variant("Doubt18Part", 18, new[] { 17, 19, 23 }, Part, "Manus Sazon",
            "\"Brenas thanks the army for raising our flag over Zille's harbor again. Yet part of the region still sits behind " +
            "Wehzek guns. My party can scarcely stomach a fresh war against the Grand Duchy on top of that.\"",
            new[] { "#11" });
        t.Variant("Doubt18Lost", 18, new[] { 17, 19, 23 }, Lost, "Manus Sazon",
            "\"Our campaign to take Zille by force has only just failed. My party cannot easily put its weight behind another " +
            "war, least of all against the Grand Duchy.\"",
            new[] { "#11" });
        t.Variant("Doubt53Act", 53, new[] { 51, 52 }, Act, "Manus Sazon",
            "\"The RPP can hardly back an all-out offensive against the Grand Duchy while our soldiers are still in the thick " +
            "of Zille.\"",
            new[] { "#54" });
        t.Variant("Doubt53Over", 53, new[] { 51, 52 }, Over, "Manus Sazon",
            "\"We have barely finished counting our dead from Zille. You cannot expect the RPP to rally behind an all-out assault " +
            "on the Grand Duchy.\"",
            new[] { "#54" });
        t.Variant("Tax41", 41, new[] { 33 }, Act, "Manus Sazon",
            "\"If this realm values fairness at all, the RPP proposes an excess profits tax on the industries growing rich off " +
            "the campaigns in Pales and Zille.\"",
            new[] { "#34" });
        t.Register();
    }

    // ------------------------------------------------------------------ c386 Zille Treaty Discussion -> the Zille war debate

    private static void RegisterZilleDebate()
    {
        const string conv = "Rizia/Turn 7/Zille Treaty Discussion";
        const string manus = "Manus Sazon";
        const string daria = "Daria de Rava";
        const string hugo = "Hugo Toras";
        var t = new Talk(conv, "ZilleWar.E7.Zille.");
        // Part with a line still through Zille (not PartAll)
        string partSome = $"({Part}) and not ({PartAll})";

        // The treaty, the probation period and the "peaceful transfer" no longer exist: the House debates the war.
        // From Turn 7 the war is over: liberated, divided (Zille city ours, the rest behind an armistice or ceasefire line)
        // or lost. "Act" is kept for safety only.
        t.Logic("Start", new[] { "Act", "Lib", "Part", "Def", "Cf", "#3" }, condition: Declared, hooks: From(1));

        // --- the war goes on (cannot happen from Turn 7 on)
        t.Logic("Act", new[] { "ActM", "ActD" }, condition: Act);
        t.Line("ActM", manus,
            "\"My constituents in Brenas have sons in Zille, Your Majesty. Many of them are fighting over fields their grandfathers farmed " +
            "before 1927. They ask this House two questions. When will this war end, and who will govern Zille once it does?\"",
            new[] { "ActM2" }, condition: Rpp);
        t.Line("ActM2", daria,
            "\"Madame Speaker, the Rizian National Coalition backs every soldier fighting in Zille without hesitation. We ask " +
            "only that the Crown never yield at a negotiating table what our troops win in the field.\"", new[] { "ActSO" });
        t.Line("ActD", daria,
            "\"Your Majesty, the Rizian National Coalition backs every soldier in Zille without reservation. All we ask of the " +
            "Crown is that no negotiating table undo what our troops win in the field.\"", new[] { "ActD2" }, condition: NotRpp);
        t.Line("ActD2", manus,
            "\"No one in this chamber is itching to give anything away, Madame Speaker. Yet it is Brenas whose sons are marching " +
            "in Zille. Their families deserve two answers: when this war ends, and who will govern Zille after.\"", new[] { "ActSO" });
        t.Logic("ActSO", new[] { "ActSO1", "ActAnswer" });
        t.Line("ActSO1", manus,
            "\"Word has also reached us of Su Omina irregulars fighting beside the Royal Army. If they start settling old grudges " +
            "on Wehzek civilians, it is the Crown's name those graves will bear.\"", new[] { "ActSO2" },
            condition: $"{Num("RiziaDLC.Zille_ViolentResistancePower")} > 0");
        t.Line("ActSO2", daria,
            "\"No general knows Zille's alleys the way Su Omina's men do, Mr. Sazon. For my part, I would far rather have them " +
            "fighting with us than against us.\"",
            new[] { "ActAnswer" });
        t.Logic("ActAnswer", new[] { "A1", "A2", "A3" });
        t.Choice("A1", "\"The army will finish what it set out to do. That is all the timetable this House will get.\"", new[] { "A1r" });
        t.Line("A1r", Narrator, "Daria gave a curt nod. Manus kept quiet, his pen scratching across his notes.", new[] { "Tax" });
        t.Choice("A2", "\"The day Zille is ours, every last soldier comes home. You have my word on it.\"", new[] { "A2r" });
        t.Line("A2r", Narrator, "A low rumble of approval rolled across the benches. Along the RPP side, a few Delegates traded " +
                                "skeptical glances.",
            new[] { "Tax" });
        t.Choice("A3", "\"The Crown and the General Staff run this war. It is not a matter for the floor of this House.\"", new[] { "A3r" });
        t.Line("A3r", Narrator, "Silence dropped over the hall. Manus met my eyes a beat too long, then lowered his gaze to his " +
                                "binder.", new[] { "Tax" });

        // The RPP's war profits tax, the Zille version of vanilla's Pales proposal (c385 covers it when Pales is at war).
        string taxOpen = $"{NoPales} and Variable[\"RiziaDLC.Policy_RD_Economy_WarProfitsTax\"] ~= true and " +
                         "Variable[\"RiziaDLC.Enable_Policy_RD_Economy_WarProfitsTax\"] ~= true";
        t.Logic("Tax", new[] { "Tax1", "Admin" });
        t.Line("Tax1", manus,
            "\"One final matter, Your Majesty. War bleeds the many while lining the pockets of a fortunate few. The RPP proposes " +
            "an excess profits tax on the industries reaping the richest windfalls from the Zille campaign.\"", new[] { "Tax2" }, condition: taxOpen);
        t.Line("Tax2", daria,
            "\"Those same factories put weapons in our soldiers' hands, Mr. Sazon. We owe them gratitude, not a penalty.\"", new[] { "Tax3" });
        t.Line("Tax3", hugo,
            "\"A levy like that hits House Azaro squarely in the purse, Your Majesty, and the de Ravas right beside them. Watch " +
            "your step.\"",
            new[] { "TaxYes", "TaxDesk", "TaxNo" });
        t.Choice("TaxYes", "\"Enact the war profits tax. No one grows fat on war.\"", new[] { "TaxYesR" },
            condition: $"{Num("RiziaDLC.Resources_Authority")} >= 3", cost: "-3 Authority, +3 Budget, +2 Budget Per Turn",
            script: "EnactDecree(\"Economy_Taxes_WarProfitsTax\");");
        t.Line("TaxYesR", Narrator, "Manus gave a slow bow of his head. Across the aisle, Daria's pen froze mid-stroke.", new[] { "Admin" });
        t.Choice("TaxDesk", "\"Put the bill on my desk. I will weigh it in my own time.\"", new[] { "TaxDeskR" },
            script: Set("RiziaDLC.Enable_Policy_RD_Economy_WarProfitsTax", "true"));
        t.Line("TaxDeskR", manus, "\"As you wish, Your Majesty. It will be waiting for you by morning.\"", new[] { "Admin" });
        t.Choice("TaxNo", "\"No. Our soldiers need what those factories turn out.\"", new[] { "TaxNoR" });
        t.Line("TaxNoR", daria, "\"Wisely judged, Your Majesty. The House will record it.\"", new[] { "Admin" });

        // --- who governs Zille (the whole region, or the part that is ours): vanilla's Brenas or Rizia Imperii argument
        t.Logic("Admin", new[] { "Adm1Lib", "Adm1Part", "Adm1Act", "AdmLost" });
        t.Logic("AdmLost", new[] { "#191" }, condition: Lost);
        t.Line("Adm1Act", daria,
            "\"Which brings us to the morning after. Once Zille is liberated, Porte Drazon should govern it directly, just like " +
            "the Pales Administrative District. Stability must come first.\"", new[] { "Adm2" }, condition: Act);
        t.Line("Adm1Lib", daria,
            "\"Now for the question of governance. Zille has just come through a war. Porte Drazon should administer it, just " +
            "as it does the Pales Administrative District, until order holds.\"", new[] { "Adm2" }, condition: $"{Lib} or ({PartAll})");
        t.Line("Adm1Part", daria,
            "\"Now to the stretch of Zille we hold. A city sitting on an armistice line belongs under Porte Drazon's hand, just " +
            "like the Pales Administrative District, until that line is settled for good.\"", new[] { "Adm2Part" }, condition: partSome);
        t.Line("Adm2", manus,
            "\"Objection! Zille belongs to the province of Brenas by history and by blood. It was our sons who marched there; " +
            "let Brenas govern the land they won back.\"", new[] { "Adm3" });
        // Divided: the question is only about the city of Zille and the strip we hold (it feeds E7_ZilleAdmin for our own
        // lines and the divided map layer; LateState sets vanilla ZilleOwnership_* only for a liberated Zille).
        t.Line("Adm2Part", manus,
            "\"Objection! Draw whatever line you please, the city of Zille has always belonged to the province of Brenas. Our " +
            "sons bled for it; let Brenas govern what they won back.\"", new[] { "Adm3" });
        t.Line("Adm3", Narrator, "Voices rose across the floor as Delegates began shouting over one another. I leaned toward Hugo.", new[] { "Adm4" },
            script: "PlaySoundEffect(\"AssemblyShouting\");");
        t.Line("Adm4", hugo,
            "\"You have indulged the Sazons quite enough without gifting them a city, Your Majesty. Whatever you mean to do, decide " +
            "before the generals decide for you.\"", new[] { "AdmB", "AdmBPart", "AdmI", "AdmIPart", "AdmW", "AdmWLib", "AdmWPart" });
        string notPart = $"not ({Part}) or ({PartAll})";
        t.Choice("AdmBPart", "\"The city of Zille and every acre we hold go back to Brenas, where they stood before 1927.\"", new[] { "AdmBR" },
            condition: partSome,
            script: Str(VarZilleAdmin, "brenas") + Set(VarAdminBrenas, "true") + Set(VarAdminImperii, "false"));
        t.Choice("AdmIPart", "\"Until that line is settled, what we hold of Zille answers to Porte Drazon.\"", new[] { "AdmIR" },
            condition: partSome, script: Str(VarZilleAdmin, "imperii") + Set(VarAdminImperii, "true") + Set(VarAdminBrenas, "false"));
        t.Choice("AdmB", "\"Zille returns to Brenas, just as it stood before 1927.\"", new[] { "AdmBR" }, condition: notPart,
            script: Str(VarZilleAdmin, "brenas") + Set(VarAdminBrenas, "true") + Set(VarAdminImperii, "false"));
        t.Line("AdmBR", Narrator, "Applause erupted along the RPP benches. At my elbow, Hugo shut his eyes and exhaled.", new[] { "#191" },
            script: "PlaySoundEffect(\"AssemblyApplause\");");
        t.Choice("AdmI", "\"Until Zille is secure, it answers directly to Porte Drazon.\"", new[] { "AdmIR" }, condition: notPart,
            script: Str(VarZilleAdmin, "imperii") + Set(VarAdminImperii, "true") + Set(VarAdminBrenas, "false"));
        t.Line("AdmIR", Narrator, "A thin smile touched Daria's lips. Manus's fingers clamped onto his lectern, knuckles bleaching " +
                                  "white.", new[] { "#191" });
        t.Choice("AdmW", "\"Let us finish the war first. Governance can wait.\"", new[] { "AdmWR" }, condition: Act,
            script: Str(VarZilleAdmin, "undecided"));
        t.Choice("AdmWLib", "\"Put Zille back on its feet first. Then we decide.\"", new[] { "AdmWR" }, condition: $"{Lib} or ({PartAll})",
            script: Str(VarZilleAdmin, "undecided"));
        t.Choice("AdmWPart", "\"We wait until we know where that line actually holds.\"", new[] { "AdmWR" }, condition: partSome,
            script: Str(VarZilleAdmin, "undecided"));
        t.Line("AdmWR", hugo, "\"For your sake, let us hope that is soon.\"", new[] { "#191" });

        // --- liberated
        t.Logic("Lib", new[] { "LibM", "LibD" }, condition: Lib);
        t.Line("LibM", manus,
            "\"For once, our first order of business is a joyful one. On behalf of Brenas, this House salutes His Majesty and " +
            "the Royal Army. After a quarter of a century, Zille belongs to Rizia again.\"", new[] { "LibM2" }, condition: Rpp);
        t.Line("LibM2", daria, "\"Not for a single hour did the RNC doubt it, Madame Speaker.\"", new[] { "LibQPick" });
        t.Line("LibD", daria,
            "\"We open today's session on a proud note. This House salutes His Majesty and the Royal Army for liberating Zille. " +
            "Not for a moment did the RNC doubt this outcome.\"", new[] { "LibD2" }, condition: NotRpp);
        t.Line("LibD2", manus, "\"Nor did Brenas, Madame Speaker. It was Brenas that paid the price.\"", new[] { "LibQPick" });
        // the Wehzeks of Zille: a question still open, unless a post-war decree (WarDecreesPostWar) has already answered it
        const string schools = "Variable[\"ZilleWar.Decree_WehzekSchools\"] == true";
        const string oath = "Variable[\"ZilleWar.Decree_LoyaltyOath\"] == true";
        t.Logic("LibQPick", new[] { "LibQSchools", "LibQOath", "LibQ" });
        t.Line("LibQSchools", manus,
            "\"Victory is only the first step, though. His Majesty earned my party's gratitude by safeguarding Wehzek schools " +
            "and courts in Zille. Now we ask that the army and police on those streets honor his word.\"", new[] { "LibQSchools2" }, condition: schools);
        t.Line("LibQSchools2", daria,
            "\"His Majesty was more than generous, Mr. Sazon. Smolak's police showed our people no such mercy.\"", new[] { "LibA1", "LibA2" });
        t.Line("LibQOath", manus,
            "\"Yet victory brings harder questions. His Majesty has ordered every Wehzek official in Zille to take an oath or " +
            "give up his post. For those who refuse, my party seeks a clear guarantee: treat them as subjects of the Crown, not " +
            "as prisoners.\"",
            new[] { "LibQ2" }, condition: $"{oath} and not ({schools})");
        t.Line("LibQ", manus,
            "\"Yet victory brings harder questions. Thousands of Wehzeks make their homes in Zille and Nanta, and they wanted " +
            "Smolak's war no more than our own soldiers did. My party seeks assurances that they will live as subjects of the " +
            "Crown, not prisoners.\"",
            new[] { "LibQ2" }, condition: $"not ({schools}) and not ({oath})");
        t.Line("LibQ2", daria,
            "\"We can speak of assurances once the collaborators are called to account, Mr. Sazon. Smolak's police never asked " +
            "our people what they thought.\"", new[] { "LibA1", "LibA2" });
        t.Choice("LibA1", "\"Any Wehzek in Zille who sets down his arms is a subject of this Crown, with all that entails. You " +
                          "have my word.\"", new[] { "LibA1r" },
            script: Inc("RiziaDLC.LeaningValue_Democratic", 1));
        t.Line("LibA1r", Narrator, "Manus dipped his head. Daria's smile went thin and cold.", new[] { "Tax" });
        t.Choice("LibA2", "\"Smolak's lackeys will pay their due. Anyone with clean hands has nothing to fear.\"", new[] { "LibA2r" });
        t.Line("LibA2r", Narrator, "Applause rolled from the RNC benches. Manus bent low and jotted a note.", new[] { "Tax" },
            script: "PlaySoundEffect(\"AssemblyApplause2\");");

        // --- divided: Zille city is ours; the cities Wehlen still holds are named (any of Auremina, Isor and Nanta)
        var parts = new List<string>();
        SweepEarlyKit.ForDivided((id, cond, ours, theirs, be) =>
        {
            parts.Add("Part" + id);
            t.Logic("Part" + id, new[] { "PartCfM" + id, "PartCfDT" + id, "PartCfD" + id, "PartArmMT" + id, "PartArmDT" + id, "PartArmM" + id, "PartArmD" + id },
                condition: cond);
            // A ceasefire on Turns 4-5 brings the treaty before this debate: the King may already have signed the line as a border.
            t.Line("PartCfM" + id, manus,
                $"\"Your Majesty, Brenas thanks the army for raising our flag over Zille's harbor again. Yet the ceasefire has " +
                $"cut a scar across the region. {theirs} {be} still under Wehzek rule, and our constituents have cousins on the " +
                $"far side of that line.\"",
                new[] { "PartCfM2T" + id, "PartCfM2" + id }, condition: $"{Rpp} and {KingCf}");
            t.Line("PartCfM2T" + id, daria,
                "\"Out of deference to His Majesty, the RNC bit its tongue over that ceasefire, Madame Speaker. Signing that line " +
                "into a border is another matter, and we will remember it.\"", new[] { "PartRef" + id }, condition: LK.BorderTreaty);
            t.Line("PartCfM2" + id, daria,
                "\"The RNC bowed to the ceasefire out of respect for His Majesty, Madame Speaker. We will never recognize that " +
                "line as a border, nor one sketched in Konstantium by outsiders who have never set foot in Zille.\"", new[] { "PartRef" + id });
            t.Line("PartCfDT" + id, daria,
                "\"Your Majesty, our flag flies over Zille's harbor once more, and out of loyalty to you, the RNC held its tongue " +
                "on the ceasefire. Making that line a border is something we will not soon forget.\"",
                new[] { "PartCfD2T" + id }, condition: $"{NotRpp} and {KingCf} and {LK.BorderTreaty}");
            t.Line("PartCfD2T" + id, manus,
                $"\"Bitter words will not rewrite a treaty, Madame Speaker. {theirs} {be} Wehzek by treaty now, and our voters " +
                $"have kin living on the far side.\"", new[] { "PartRef" + id });
            t.Line("PartCfD" + id, daria,
                "\"Your Majesty, our flag flies over Zille's harbor once more, and the RNC bowed to the ceasefire on your word. " +
                "Yet we will never accept that line as a border, nor one drawn in Konstantium by outsiders who have never set " +
                "foot in Zille.\"",
                new[] { "PartCfD2" + id }, condition: $"{NotRpp} and {KingCf}");
            t.Line("PartCfD2" + id, manus,
                $"\"A pause in the gunfire is not peace, Madame Speaker. {theirs} {be} still under Wehlen, and our constituents " +
                $"have cousins across that line.\"", new[] { "PartRef" + id });
            t.Line("PartArmM" + id, manus,
                $"\"Your Majesty, Brenas thanks the army for raising our flag over Zille's harbor again. Yet the push stalled short " +
                $"of {theirs}, and the armistice has frozen the line where our exhausted soldiers ran out of breath.\"",
                new[] { "PartArmM2" + id }, condition: $"{Rpp} and {NoKingCf} and not ({LK.BorderTreaty})");
            t.Line("PartArmM2" + id, daria,
                "\"The RNC will never recognize that line as a border, Madame Speaker. Our army took Zille's harbor once; give " +
                "it time, and it will finish the job.\"",
                new[] { "PartRef" + id });
            t.Line("PartArmD" + id, daria,
                "\"Your Majesty, our banner flies above Zille's harbor again, and the RNC honors the soldiers who put it there. " +
                "Yet an armistice line is no border to us. Give the army time to finish what it began.\"", new[] { "PartArmD2" + id },
                condition: $"{NotRpp} and {NoKingCf} and not ({LK.BorderTreaty})");
            // no ceasefire, and the treaty (signed before this debate when the war ended on Turn 4 or 5) made the line a border
            t.Line("PartArmMT" + id, manus,
                $"\"Your Majesty, Brenas thanks the army for raising our flag over Zille's harbor again. Yet our advance stalled " +
                $"short of {theirs}, and the treaty has since turned that line into a border.\"",
                new[] { "PartArmMT2" + id }, condition: $"{Rpp} and {NoKingCf} and {LK.BorderTreaty}");
            t.Line("PartArmMT2" + id, daria,
                "\"The RNC never asked for that line to become a border, Madame Speaker, and we will not forget whose hand signed " +
                "it.\"", new[] { "PartRef" + id });
            t.Line("PartArmDT" + id, daria,
                "\"Your Majesty, Zille's harbor flies our flag once more, and the RNC salutes the army for it. Yet we never wanted " +
                "an armistice line turned into a border, and our party will not forget who put his name to it.\"", new[] { "PartArmDT2" + id },
                condition: $"{NotRpp} and {NoKingCf} and {LK.BorderTreaty}");
            t.Line("PartArmDT2" + id, manus,
                $"\"Denial will not shift a border, Madame Speaker. {theirs} {be} Wehzek by treaty now, and our constituents still " +
                $"have kin living beyond it.\"", new[] { "PartRef" + id });
            t.Line("PartArmD2" + id, manus,
                $"\"Whose sons will finish it, Madame Speaker? Our push died short of {theirs}, and Brenas has already dug enough " +
                $"graves.\"", new[] { "PartRef" + id });
            t.Line("PartRef" + id, manus,
                $"\"Then let the people beyond that line speak for themselves. Hold a referendum in {theirs}, overseen by international " +
                $"observers.\"", new[] { "PartH" });
        });
        // Zille city held, and the Mave Nortus Treaty's Aure term has since given Auremina back: every Zille city is Rizian without a
        // liberation. No line is left to vote across. A last fallback keeps the debate going should another state slip through.
        parts.Add("PartAll");
        t.Logic("PartAll", new[] { "PartAllM", "PartAllD" }, condition: PartAll);
        t.Line("PartAllM", manus,
            "\"Your Majesty, every city in Zille flies our banner again, and Brenas thanks the army for taking the harbor. Then " +
            "the Mave Nortus Treaty brought us Auremina. Now Brenas would like to know what was traded for it.\"",
            new[] { "PartAllM2" }, condition: Rpp);
        t.Line("PartAllM2", daria,
            "\"Whatever the price, Madame Speaker, Zille is whole again. The RNC is not about to quibble over victory.\"", new[] { "Tax" });
        t.Line("PartAllD", daria,
            "\"Your Majesty, Zille stands whole under our banner once more. First our soldiers seized the harbor, then the Mave " +
            "Nortus Treaty delivered Auremina. The RNC applauds them both.\"", new[] { "PartAllD2" }, condition: NotRpp);
        t.Line("PartAllD2", manus,
            "\"Brenas is duly grateful, Madame Speaker. All the same, it wants to know what was bartered away at Mave Nortus for " +
            "those gold hills.\"",
            new[] { "Tax" });
        parts.Add("Tax");
        t.Logic("Part", parts.ToArray(), condition: Part);

        t.Line("PartH", hugo,
            "\"Stay off that road, Your Majesty. Put a ballot box across that line and you hold the door open for Wehlen, and " +
            "Smolak will stroll right through.\"",
            new[] { "CfA1", "CfA2" });
        t.Choice("CfA1", "\"Zille's fate belongs to Rizia, not to some ballot box.\"", new[] { "CfA1r" });
        t.Line("CfA1r", daria, "\"Hear, hear.\"", new[] { "Tax" });
        t.Choice("CfA2", "\"If a ballot ends this without digging more graves, so be it.\"", new[] { "CfA2r" },
            script: Set(VarReferendumFloated, "true"));
        t.Line("CfA2r", Narrator, "Manus blinked, caught off guard. Beside me, Hugo stared straight ahead.", new[] { "Tax" });

        // --- lost, after the offensive ran out (armistice)
        t.Logic("Def", new[] { "DefM", "DefD" }, condition: $"{Lost} and {NoKingCf}");
        t.Line("DefM", manus,
            "\"Your Majesty, let us not pretend this session is anything but bitter. We were promised a short war and a homecoming. " +
            "Brenas got neither. Only telegrams.\"", new[] { "DefM2" }, condition: Rpp);
        t.Line("DefM2", daria,
            "\"The RNC will never surrender our claim to Zille, Madame Speaker. Yet the realm deserves to know who failed it: " +
            "the army, or the orders it was given.\"", new[] { "DefA1", "DefA2", "DefA3" });
        t.Line("DefD", daria,
            "\"Your Majesty, the RNC will never give up our claim to Zille. Even so, the public is asking who failed them: the " +
            "army, or the orders sent down to it.\"", new[] { "DefD2" }, condition: NotRpp);
        t.Line("DefD2", manus,
            "\"Brenas was promised a short war and a homecoming, Madame Speaker. All that came home were telegrams.\"",
            new[] { "DefA1", "DefA2", "DefA3" });
        t.Choice("DefA1", "\"Leave the army out of it. The failure is mine.\"", new[] { "DefA1r" },
            script: Inc("RiziaDLC.LeaningValue_Democratic", 1));
        t.Line("DefA1r", Narrator, "A hush fell across the hall. Even Daria dropped her gaze.", new[] { "DefH" });
        t.Choice("DefA2", "\"A failed campaign changes nothing. Our claim to Zille still stands.\"", new[] { "DefA2r" });
        t.Line("DefA2r", daria, "\"Be assured, Your Majesty: the RNC will hold you to it.\"", new[] { "DefH" });
        t.Choice("DefA3", "\"Mind your place. This House does not try the Crown.\"", new[] { "DefA3r" },
            script: Inc("RiziaDLC.LeaningValue_Democratic", -1));
        t.Line("DefA3r", Narrator, "Manus opened his mouth, then closed it again. Beside me, Hugo gave a small nod of approval.", new[] { "DefH" });
        t.Line("DefH", hugo, "\"Let them mourn all they want, Romus. Just never let them name a culprit.\"", new[] { "Tax" });

        // --- lost, after the King's own ceasefire (Zille city never taken)
        // A ceasefire on Turns 4-5 brings the treaty before this debate: the King may already have recognized Wehzek Zille.
        string recognized = $"{V(ZilleTreaty.VarKind)} == \"recognized\"";
        t.Logic("Cf", new[] { "CfM", "CfDR", "CfD" }, condition: $"{Lost} and {KingCf}");
        t.Line("CfM", manus,
            "\"Your Majesty, my party is thankful the guns are quiet at last. Yet Brenas put its sons in the ground for a city " +
            "that still flies Smolak's flag. Our constituents deserve to know what all of it was for.\"", new[] { "CfM2R", "CfM2" }, condition: Rpp);
        t.Line("CfM2R", daria,
            "\"The RNC endured the ceasefire out of loyalty to His Majesty, Madame Speaker. We never consented to the paper he " +
            "put his name to in Wraclawitz.\"", new[] { "DefA1", "CfSigned", "DefA3" }, condition: recognized);
        t.Line("CfM2", daria,
            "\"The RNC accepted the ceasefire because His Majesty agreed to it, Madame Speaker. We did not accept it as the end of the claim.\"",
            new[] { "DefA1", "CfTime", "DefA3" });
        t.Line("CfDR", daria,
            "\"Your Majesty, the RNC swallowed the ceasefire on your word alone. It never consented to that piece of paper you " +
            "signed in Wraclawitz.\"",
            new[] { "CfD2R" }, condition: $"{NotRpp} and {recognized}");
        t.Line("CfD2R", manus,
            "\"And Brenas put its sons in the earth for a city the Crown just signed away, Madame Speaker. Our constituents are " +
            "asking what their graves bought.\"", new[] { "DefA1", "CfSigned", "DefA3" });
        t.Line("CfD", daria,
            "\"Your Majesty, the RNC accepted the ceasefire because you agreed to it. We did not accept it as the end of the claim to Zille.\"",
            new[] { "CfD2" }, condition: NotRpp);
        t.Line("CfD2", manus,
            "\"And Brenas put its sons in the earth for a city where Smolak's banner still flies, Madame Speaker. Our constituents " +
            "want to know what it all bought.\"", new[] { "DefA1", "CfTime", "DefA3" });
        t.Choice("CfTime", "\"A ceasefire buys us breath. Smolak cannot keep his grip on Zille forever.\"", new[] { "CfTimeR" });
        t.Line("CfTimeR", Narrator, "Daria gave a slow nod. Manus stared back, plainly unmoved.", new[] { "DefH" });
        t.Choice("CfSigned", "\"I signed for peace, and I would sign it again to end the funerals.\"", new[] { "CfSignedR" });
        t.Line("CfSignedR", Narrator, "Daria turned her face away. Along the RPP benches, a few heads dipped slowly.", new[] { "DefH" });

        t.Register();
    }

    // ------------------------------------------------------------------ c387 Public Opinion

    private static void RegisterPublicOpinion()
    {
        var t = new Talk("Rizia/Turn 7/Public Opinion", "ZilleWar.E7.Opinion.");
        t.Line("Focus97", "Daria de Rava",
            "\"Objection. While our soldiers are still fighting to win in Zille, this kingdom has no business chasing costly policies " +
            "that please no one.\"",
            new[] { "#126" }, condition: ZilleOnly, hooks: From(122));
        t.Line("Focus143", "Daria de Rava",
            "\"Mr. Sazon, we have a war to win in Zille. Put this kingdom's strength there, not into costly policies that will " +
            "satisfy no one.\"",
            new[] { "#162" }, condition: ZilleOnly, hooks: From(177));
        Widen(t, "DespiteWar", 263, 266, ZilleOnly);
        Widen(t, "SupportWar", 303, 306, ZilleOnly);
        t.Register();
    }

    // ------------------------------------------------------------------ c388 Religion

    private static void RegisterReligion()
    {
        var t = new Talk("Rizia/Turn 7/Religion", "ZilleWar.E7.Religion.");
        const string act = "\"While our soldiers fight Wehlen in Zille, our Wehzek citizens fear waking up branded as the enemy " +
                           "in their own country. This decree tells them they are not.\"";
        const string over = "\"Even with the war against Wehlen behind us, our Wehzek citizens still fear being looked on as the " +
                            "enemy. This decree says plainly that they are not.\"";
        t.Variant("Wehzek105Act", 105, new[] { 107 }, Act, "Manus Sazon", act, new[] { "#110", "#116", "#111" });
        t.Variant("Wehzek105Over", 105, new[] { 107 }, Over, "Manus Sazon", over, new[] { "#110", "#116", "#111" });
        t.Variant("Wehzek340Act", 340, new[] { 342 }, Act, "Manus Sazon", act, new[] { "#345", "#348", "#346" });
        t.Variant("Wehzek340Over", 340, new[] { 342 }, Over, "Manus Sazon", over, new[] { "#345", "#348", "#346" });
        t.Register();
    }

    // ------------------------------------------------------------------ newspapers

    private static bool IsDeclared => Variables.GetBool(WarFlags.Declared);
    private static bool PalesWar => Variables.GetBool("RiziaDLC.Pales_War");

    private static void RegisterNews()
    {
        // "This violation of his treaty": there is no treaty with Smolak any more.
        Vanilla.HideNews("Turn07_G_DerdiansReallowed", () => IsDeclared);
        Vanilla.HideNews("Turn07_V_DerdianBanLifted", () => IsDeclared);
        // Smolak's northern campaign, written for a Wehlen at peace with Rizia.
        Vanilla.HideNews("G_WehlenDeploysForces", () => IsDeclared);
        // Voice of Rizia's war profits tax story is about Pales. A tax signed for the Zille war stays a Zille story even after the
        // Pales war starts (the hide is latched: lifting it would print the Pales story weeks after the decree).
        Vanilla.HideNews("RD_V_WarProfitsTax", () => IsDeclared && (!PalesWar || Variables.GetBool(VarWarTaxForZille)));
        // "Wehlen slowly appears to lose grip over the security situation" in a Zille (city) that is Rizian again.
        Vanilla.HideNews("Turn07_G_BFFZilleActivitySpike",
            () => Variables.GetBool(WarFlags.Liberated) || Variables.GetBool(WarFlags.ZilleCityHeld));
        // Reports written for the peacetime Zille agreement: "despite previous agreements with Wehlen", Wehzek border guards
        // on the far side of the Mave Nortus crossing. Replaced in OnStep by war-aware versions.
        Vanilla.HideReport("Turn07_MaveNortus_BludsLetIn", () => IsDeclared);
        Vanilla.HideReport("Turn07_Sallabes_DerdiansLetIn", () => IsDeclared);
    }

    private const string VarRepBluds = "ZilleWar.E7_Report_BludsLetIn";
    private const string VarRepDerdians = "ZilleWar.E7_Report_DerdiansLetIn";

    private static void PublishReports()
    {
        if (Variables.GetBool("RiziaDLCSupport.Reports_Turn07_MaveNortus_BludsLetIn") && !Variables.GetBool(VarRepBluds))
        {
            Variables.Set(VarRepBluds, true);
            bool lib = Variables.GetBool(WarFlags.Liberated);
            bool held = Variables.GetBool(WarFlags.ZilleCityHeld);
            // Mave Nortus can still be in Wehzek hands after the war: the families then cross the armistice line elsewhere, and the
            // report is filed in Porte Drazon
            bool maveLost = Variables.GetBool(WarFlags.Occupied("Mave Nortus"));
            string camps = maveLost ? "Relief camps have been established well away from Mave Nortus, which remains under Wehzek " +
                                      "control."
                : "Relief camps have opened along the road to Mave Nortus.";
            NewsWire.Report("E7_BludsLetIn", maveLost ? SuzerainModdingKit.VanillaData.SuzerainTokenName.RiziaCityPorteDrazon : "Rizia_City_MaveNortus", "Rizia Opens Its Border to Bluds", lib
                ? NewsWire.P(
                    "Thousands of Bludish families fleeing the Wehzek civil war have begun crossing into Zille, where Rizian soldiers " +
                    "have replaced Wehzek police at the border posts. " + camps,
                    "Wraclawitz has accused Porte Drazon of opening a route for terrorists into the region it lost.")
                : held
                    ? NewsWire.P(
                        "Thousands of Bludish families fleeing the Wehzek civil war have begun crossing the armistice line into Rizian-held " +
                        "Zille. Wehzek patrols on the far side tried to turn them back, then gave up. " + camps,
                        "Wraclawitz has called it a breach of the armistice. Our officers on the line call it a flood.")
                    : maveLost
                    ? NewsWire.P(
                        "Rizia has opened its side of the armistice line to Bludish families fleeing the Wehzek civil war. With " +
                        "Mave Nortus still held by Wehlen, they are crossing on foot through the hills, and Wehzek patrols have " +
                        "stopped trying to turn them back.",
                        camps + " Wraclawitz has called the move one more provocation from a kingdom that has already gone to " +
                                "war over the region.")
                    : NewsWire.P(
                        "Rizia has opened the Mave Nortus crossing to Bluds fleeing the Wehzek civil war. Wehzek border police on the Zille side " +
                        "of the river tried to stop the thousands who wanted to cross, then had to let them pass.",
                        "Wraclawitz has called the open crossing one more provocation from a kingdom that has already gone to " +
                        "war over the region."));
        }

        if (Variables.GetBool("RiziaDLCSupport.Reports_Turn07_Sallabes_DerdiansLetIn") && !Variables.GetBool(VarRepDerdians))
        {
            Variables.Set(VarRepDerdians, true);
            NewsWire.Report("E7_DerdiansLetIn", "Rizia_City_Sallabes", "Hundreds of Derdians Arrive in Sallabes", NewsWire.P(
                "Ships full of Derdian Golcondists have begun arriving in the port of Sallabes, and the harbor master has opened " +
                "a second quay to accommodate them.",
                "In Wraclawitz, President Wiktor Smolak has cited the arrivals as proof that Rizia intends to arm every enemy " +
                "Wehlen has."));
        }
    }

    public static void OnStep()
    {
        EarlyT7Diplomacy.OnStep();
        EarlyT7Home.OnStep();
        // the Voice's story on the end of the war tax thanks "the Pales conflict" for it: a Zille war tax gets a Zille story
        if (IsDeclared && Variables.GetBool(VarWarTaxForZille))
        {
            WorldText.News("RD_V_RemoveWarProfitsTax", null,
                "The profiteers can uncork their finest bottles: the Crown has lifted the war profits tax. The one decent thing " +
                "the war in Zille produced, surplus state revenue that could have been spent on the people, is gone, squandered " +
                "on shells and on the graves of the boys who fired them.\n\nWe at the Voice of Rizia still call for a peaceful, " +
                "multipolar world, where not a single guilder more is spent on war and destruction.");
        }
        else
        {
            WorldText.RestoreNews("RD_V_RemoveWarProfitsTax");
        }

        if (!IsDeclared)
        {
            return;
        }

        if (!PalesWar && Variables.GetBool("RiziaDLC.Policy_RD_Economy_WarProfitsTax") && !Variables.GetBool(VarWarTaxForZille))
        {
            Variables.Set(VarWarTaxForZille, true);
        }

        // the House rows read bools; saves from before them only have the admin string
        string admin = Variables.GetString(VarZilleAdmin) ?? string.Empty;
        if (Variables.GetBool(VarAdminBrenas) != (admin == "brenas"))
        {
            Variables.Set(VarAdminBrenas, admin == "brenas");
        }

        if (Variables.GetBool(VarAdminImperii) != (admin == "imperii"))
        {
            Variables.Set(VarAdminImperii, admin == "imperii");
        }

        bool active = Variables.GetBool(WarFlags.Active);
        bool liberated = Variables.GetBool(WarFlags.Liberated);
        PublishReports();

        if (Variables.GetBool("RiziaDLCSupport.News_Turn07_G_DerdiansReallowed") && !Variables.GetBool(VarNewsDerdiaG))
        {
            Variables.Set(VarNewsDerdiaG, true);
            NewsWire.Publish("E7_DerdiansReallowed", "G", "Rizia Reopens Its Border to Derdians", string.Join("\n\n",
                "The Kingdom of Rizia announced this week that Derdian citizens are once again free to enter its territory, a " +
                "policy shift timed just days after King Romus Toras returned from talks behind the walls of Supreme Wiseman Jorga " +
                "Azmal's Silver Garrison.",
                "Among regional observers, the timing raised few eyebrows. Derdia makes no secret of its contempt for President " +
                "Wiktor Smolak, having denounced his treatment of Wehlen's Golcondists as a crime against the faith, and Derdian " +
                "mercenaries carry a formidable reputation across Merkopa. What Derdia offered in return, if anything, has not " +
                "been disclosed.",
                active
                    ? "With Rizian and Wehzek soldiers still trading fire in Zille, Wehzek state radio immediately denounced the " +
                      "move as \"a holy alliance of aggressors.\" Porte Drazon has offered no reply."
                    : "Wraclawitz labeled the opening \"one more provocation from a kingdom that has already shown what it thinks " +
                      "of its neighbors.\" Porte Drazon has yet to reply."));
        }

        if (Variables.GetBool("RiziaDLCSupport.News_Turn07_V_DerdianBanLifted") && !Variables.GetBool(VarNewsDerdiaV))
        {
            Variables.Set(VarNewsDerdiaV, true);
            NewsWire.Publish("E7_DerdianBanLifted", "V", "Derdians Once More Welcome in Rizia", string.Join("\n\n",
                "King Romus has at last lifted the golcondophobic ban barring Derdian citizens at our borders. We would love to " +
                "believe the Palace grew a conscience overnight, but our money is on Zille, and on Supreme Wiseman Azmal's famous " +
                "mercenaries.",
                "Motives aside, families turned away at our borders can finally come home to their relatives, and no one should " +
                "begrudge them that. Even so, Rizia is nowhere near treating all its peoples as equals. Start with the Wehzek " +
                "Rizians who have spent this year eyed like spies on their own streets."));
        }

        if (Variables.GetBool("SharedSupport.News_G_WehlenDeploysForces") && !Variables.GetBool(VarNewsWehlenNorth))
        {
            Variables.Set(VarNewsWehlenNorth, true);
            string title = active ? "Wehlen Fights on Two Fronts as Bludish Rebels Strike in the North"
                : liberated ? "Smolak Turns His Army North After Losing Zille"
                : "Wehlen Moves Troops North From the Zille Front";
            string opening = active
                ? "WRACLAWITZ, WEHLEN - Even while his army remains locked in combat with Rizia in Zille, President Wiktor Smolak " +
                  "has clamped a curfew on the city of Vernen and seven northeastern towns, ordering specially trained units north " +
                  "against the Bludish Freedom Front."
                : liberated
                    ? "WRACLAWITZ, WEHLEN - Barely weeks after his garrison was routed from Zille, President Wiktor Smolak has " +
                      "imposed a curfew on the city of Vernen and seven northeastern towns, sending what remains of his special " +
                      "forces north against the Bludish Freedom Front."
                    : "WRACLAWITZ, WEHLEN - With the fighting in Zille stilled, President Wiktor Smolak has pivoted north, placing " +
                      "the city of Vernen and seven northeastern towns under curfew and redeploying specially trained units from " +
                      "the Rizian front against the Bludish Freedom Front.";
            NewsWire.Publish("E7_WehlenNorth", "G", title, string.Join("\n\n", opening,
                "Wehzek officials accuse foreign powers of arming the rebels and of timing their raids to the " +
                (active ? "fighting in the south. " : "war in the south. ") +
                "In Konstantium, analysts point to a blunter fact: already among the weakest armies in Eastern Merkopa, Wehlen's " +
                "forces can scarcely afford a campaign on their own soil.",
                "The fallout will be felt well across the region, above all in Lespia, Rumburg and Sordland, which holds a large " +
                "Bludish population within its own borders."));
        }

        // Two wars: Lespia closes the strait for Rizia in the north and sells Pales its warships in the south.
        // EarlyT6 files the same story ("E6_LespiaBothSides") as soon as both wars run; publish this one only if it did not.
        // destroyers only when Lespia arms Pales fully (support level 2; 0 sends nothing, 1 a token shipment of armor)
        if (Variables.GetBool(WarFlags.TwoWars) && Variables.GetInt(SupplyWar.Count(SupplyWar.Lever.Lespia)) > 0 &&
            Variables.GetInt("RiziaDLC.War_Pales_LespianSupport") >= 2 &&
            !Variables.GetBool(SupplyWar.VarLespiaWithdrawn) && !Variables.GetBool("ZilleWar.Lespia_StraitThin") &&
            !Variables.GetBool(SupplyWar.VarLespiaGrievance) && !Variables.GetBool(VarNewsLespiaBothSides) && !Variables.GetBool("ZilleWar.E6_News_LespiaBothSides"))
        {
            Variables.Set(VarNewsLespiaBothSides, true);
            NewsWire.Publish("E7_LespiaBothSides", "G", "Lespian Destroyers Sail for Pales After Lespia Guarded Kreleck for Rizia", string.Join("\n\n",
                "PERLA, LESPIA - Two Lespian-built destroyers departed for the Palesian port of Remaz this week. Only weeks earlier, " +
                "Lespia's own navy had sealed the Strait of Kreleck to Wehzek shipping at Rizia's request.",
                "Pressed to explain how Lespia can back Rizia against Wehlen with one hand while arming the Grand Duchy against " +
                "Rizia with the other, a spokesman for Prime Minister Patricio Alvarez offered a terse reply: Lespia \"honors " +
                "its contracts. All of them.\"",
                "Officials in Porte Drazon refused to be drawn into comment. Diplomats in Konstantium showed less restraint. \"Lespia " +
                "does not have allies,\" one envoy told Geopolitico. \"It has customers.\""));
        }

        if (!PalesWar && Variables.GetBool("RiziaDLC.Policy_RD_Economy_WarProfitsTax") && !Variables.GetBool(VarNewsWarTax))
        {
            Variables.Set(VarNewsWarTax, true);
            NewsWire.Publish("E7_WarTax", "RH", "Every Rizian Shares the Burden", string.Join("\n\n",
                "By royal decree, His Majesty has moved to tax the extraordinary profits drawn from war contracts, with the Zille " +
                "campaign having shown the true cost of keeping our army in the field. As the Palace puts it, the soldier gives " +
                "his blood, and it is only fitting that the factory give its share. The Treasury expects the levy to deliver a " +
                "full ten billion guilders for the army before the year is out.",
                "The Royal Herald has every faith that Rizia's great houses of industry will meet the Crown's call with the same " +
                "patriotism shown by the men of Brenas."));
            NewsWire.Publish("E7_WarTax", "V", "War Profiteers Taxed", string.Join("\n\n",
                "If a war in Zille must be fought, then at the very least our corporations should not grow fat on it. His Majesty has " +
                "decreed a heavy tax on war profits, and for once the Palace and this newspaper agree on something.",
                "The arms works of Cardesse-Montaklar have hammered on day and night since Konstantium. The families of Brenas " +
                "paid for this war in sons; it is high time those who profited from it paid in guilders. We can only hope His " +
                "Majesty keeps his guard up, because the howls of House Azaro will carry from here to the Alca."));
        }
    }
}
