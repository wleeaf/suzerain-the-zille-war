using static ZilleWar.SweepEarlyKit;

namespace ZilleWar;

/// <summary>
/// The Pales crisis of Turn 6 read through the Zille war that came just before it. Every vanilla news item about the border
/// incident, the clash at Aureus, the King's journey to Remaz and the talks that followed gets a closing paragraph in its
/// paper's own voice: the Royal Herald proud or defiant, the Voice of Rizia counting the cost, Geopolitico weighing what
/// Konstantium makes of a kingdom that has just fought one war. Each one follows the outcome in Zille (won, divided, lost) and,
/// when the war somehow still runs, says so.
/// </summary>
internal static class PalesIncidentPress
{
    private static string By(string s, string active, string won, string part, string lost) => AuditT6.ByP(s, active, won, part, lost);

    /// <summary>
    /// Whether Lespia arms Pales (vanilla War_Pales_LespianSupport, decided in the Turn 6 war-eruption briefing at entry 48).
    /// A Lespia that buys Rizia's Aureus gas wants Rizia to hold the field: it stays out (or keeps it small, if it holds a
    /// grievance). A Lespia with naval rights or a lease at Caleqabiz wants Rizia weak at sea: it keeps arming Pales, fully if it
    /// holds a grievance. In a war game only.
    /// </summary>
    private static void LespianSupport()
    {
        const string v = "Variable[\"RiziaDLC.War_Pales_LespianSupport\"]";
        string gas = $"(Variable[\"{SupplyWar.VarLespiaGasDeal}\"] == true or Variable[\"RiziaDLC.Diplomacy_Lespia_GasField_25PercentDeal\"] == true)";
        string caleq = $"(Variable[\"{SupplyWar.VarLespiaCaleqabiz}\"] == true or Variable[\"{SupplyWar.VarLespiaLease}\"] == true or " +
                       "Variable[\"RiziaDLC.Policy_Diplomacy_Caleqabiz_LespiaATO\"] == true)";
        string grudge = $"Variable[\"{SupplyWar.VarLespiaGrievance}\"] == true";
        Vanilla.AppendScript("Rizia/Turn 6/SnO_WarEruptionBriefing", 48,
            $"if {WarFlags.LDeclared} then " +
            $"if {caleq} then if {grudge} then {v} = 2 elseif ({v} or 0) < 1 then {v} = 1 end " +
            $"elseif {gas} then if {grudge} then {v} = 1 else {v} = 0 end end end");
    }

    public static void Register()
    {
        LespianSupport();

        // ---- the land incident at Fort Ales
        AppendNews("Turn06_RH_LandIncident", s => By(s,
            "Duke Reinhart waited until our regiments were busy in Zille before striking the south. A craven gamble, and one that " +
            "will soon teach him how hard Rizia hits on two fronts.",
            "If the Duke hoped the men who just freed Zille would be too spent to answer him, he ought to wire Wraclawitz. They " +
            "know what happens when someone bets on Rizian exhaustion.",
            "The Duke seems to think guarding the Zille line leaves our army with nothing to spare. The veterans who took back " +
            "Zille city would be only too pleased to correct him.",
            "The Duke mistakes a cruel season in Zille for a broken crown. Rizia has buried brave sons this year, yet every border " +
            "still has steel behind it."));
        AppendNews("Turn06_V_LandIncident", s => By(s,
            "And all of this while our army is still fighting in Zille. A country cannot keep a war at each end of its map without someone deciding it looks like a target.",
            "The Palace keeps boasting that our victory in Zille made Rizia feared. All it seems to have done is convince every " +
            "neighbor that war is our first answer, and leave them watching for the next.",
            "The guns along the Zille line have barely cooled, and Brenas is still counting its dead. Turn this clash into a second " +
            "war, and the Palace will send the bill to the exact same families twice.",
            "We just lost one war in Zille. If the Palace now hunts for a quick triumph in the south to wash off the shame, Brenas " +
            "families will pay for that vanity too."));
        AppendNews("Turn06_G_LandIncident", s => By(s,
            "With Rizia still at war with Wehlen over Zille, timing is the question drawing scrutiny in Konstantium: did Remaz " +
            "bet on catching the Rizian army looking north?",
            "Barely weeks after Rizia retook Zille from Wehlen by force of arms, few expect restraint. \"After Zille, nobody in " +
            "Konstantium buys the idea of a polite protest note,\" one diplomat remarked.",
            "Only weeks have passed since an armistice split Zille between Rizia and Wehlen. Foreign envoys point out that Rizia's " +
            "army has seldom stood so large, or lingered so near another state's frontier.",
            "The clash lands weeks after Rizia's failed war against Wehlen over Zille. \"Few neighbors are more volatile than " +
            "a bruised king,\" one Konstantium envoy remarked."));

        // ---- the clash at Aureus
        AppendNews("Turn06_RH_PalesNavalAgression", s => By(s,
            "Remaz struck at Aureus banking on a fleet stretched up to the Zille coast. They will not catch the Royal Navy divided " +
            "for long.",
            "The same warships that shut Wehzek convoys out of Zille now hold the waters off Aureus. Pales might care to recall " +
            "how poorly Wehlen's shipping fared.",
            "The fleet that kept tireless watch off Zille throughout the war now patrols Aureus too. After a year like this one, " +
            "our sailors need no warm-up.",
            "Zille may have cost Rizia dearly, yet the Royal Navy's iron nerve remains unbroken, as Pales just learned the hard " +
            "way."));
        AppendNews("Turn06_V_SailorsLeftToDie", s => By(s,
            "Still bleeding in Zille, our kingdom now leaves foreign sailors to drown off Aureus. How many wars will the Palace " +
            "juggle before nobody bothers counting the dead anymore?",
            "Winning Zille did nothing to wake the Palace's conscience. A drowning sailor is a man fighting for breath, whatever " +
            "flag he wears.",
            "The men buried in Zille this year gave their lives for a slice of a province. The Palesian sailors left in the swell " +
            "off Aureus died for nothing at all.",
            "We lost Zille this year. Must we sink our last shred of decency in the Antacean too?"));
        AppendNews("Turn06_G_NavalIncident", s => By(s,
            "With Rizian hulls already split between Zille and the Antacean, naval analysts openly doubt the fleet can sustain " +
            "both the blockade and the strait for long.",
            "Barely clear of its Zille sea campaign, the Rizian fleet has left little doubt of its appetite for force.",
            "Having spent the Zille conflict tailing Wehzek convoys, Rizian naval commanders now face the burden of policing a " +
            "second sea front.",
            "Having failed to change the verdict in Zille, the Rizian fleet looks determined not to suffer defeat on the water " +
            "as well."));

        // ---- the King goes to Remaz, and the talks that follow
        AppendNews("Turn06_RH_KingToTravelToPales", s => By(s,
            "For the span of this journey, His Majesty entrusts the Zille campaign to his generals. On both fronts, the Crown " +
            "leaves the kingdom in steady hands.",
            "Fresh from bringing Zille home, His Majesty travels to Remaz himself. He arrives as a victor, and the Duke will feel " +
            "the weight of it.",
            "Having restored Zille city to the realm, His Majesty travels to Remaz in person: clear proof that Rizia desires peace " +
            "on this border, and can enforce it.",
            "After a punishing year in the north, His Majesty travels to Remaz himself to keep the south quiet. Rizia has no need " +
            "of a second war, and our King has the wisdom to spare it one."));
        foreach (string n in new[] { "Turn06_RH_PostIncidentNoDeal", "Turn06_RH_PostIncidentTalkBreakdown" })
        {
            AppendNews(n, s => By(s,
                "Reinhart bet on Zille keeping our regiments occupied. He will soon regret that arithmetic.",
                "The Duke has spurned reason. With Zille fresh in memory, the Herald trusts he is not fool enough to read His " +
                "Majesty's patience as weakness.",
                "The Duke has shut his ears to reason. So be it: the troops who held Zille city stand ready to hold the south " +
                "too.",
                "The Duke clearly imagines Zille left Rizia feeble. He would be wise not to put that hunch to the test."));
        }

        foreach (string n in new[] { "Turn06_RH_PostIncidentDealFieldCeded", "Turn06_RH_PostIncidentDealFieldCededPartial" })
        {
            AppendNews(n, s => By(s,
                "With one war still unfinished in the north, His Majesty showed sound statesmanship by refusing to open another " +
                "in the south.",
                "A sovereign fresh off triumph needs no second trophy. In Remaz, His Majesty chose peace the only way a victor " +
                "can: freely.",
                "While Rizian boots still man the Zille line, His Majesty has had the foresight to keep our southern border calm.",
                "After Zille's heavy toll this year, His Majesty has secured what Rizia needed most: a frontier free of war."));
        }

        foreach (string n in new[] { "Turn06_G_PostIncidentNoDeal", "Turn06_G_PostIncidentTalkBreakdown", "Turn06_G_PostIncidentDealFieldCeded",
                     "Turn06_G_PostIncidentDealFieldCededPartial" })
        {
            AppendNews(n, s => By(s,
                "Foreign analysts point out that Rizia's envoys sat at the table with half their army still tied down in Zille.",
                "With its victory over Wehlen in Zille newly won, Rizia bargained from clear leverage, a fact observers say Remaz " +
                "never forgot.",
                "Analysts note that Rizia bargained with a fresh armistice line cutting through Zille at its back and large forces " +
                "still under arms.",
                "Diplomatic watchers point out that Rizia came to the table weeks after losing its Zille war to Wehlen, a weakness " +
                "Remaz knew well."));
        }

        // ---- the build-up on the border, read after the war
        AppendNews("Turn06_G_RiziaMilitaryBuildup", s => By(s, "",
            "Konstantium watches this border buildup with familiar unease: it is the very same army that seized Zille from Wehlen " +
            "earlier this year.",
            "The forces assembling along the border already fought Wehlen to an armistice in Zille this year, and few in Konstantium " +
            "suspect they have had their fill.",
            "These are the same troops who suffered defeat in Zille this year. \"Losing in the north buys the south no promise " +
            "of peace,\" one diplomat warned."),
            s => s != StActive);
    }
}
