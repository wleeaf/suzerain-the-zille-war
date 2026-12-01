using SuzerainModdingKit;

namespace ZilleWar;

/// <summary>
/// Turn-independent systems the Zille war makes false, plus the Turn 9 decisions whose premise it changes:
/// - situations: the six Zille movement/resistance cards (a peacetime movement before the war; partisans, loyalty or
///   occupation after it), Lost / Partially Restored Territorial Integrity, global image, power projection, AN sanctions,
///   Rumburg Suzerain, ATO and CSP influence, the treatment of Wehzek workers, waning combat experience, naval interdiction;
/// - policies and token badges: the Mave Nortus intelligence hub, the Labor Hands permits;
/// - royal decrees: the Mave Nortus hub, the two religious decrees that still treat Wehlen as a partner to keep happy,
///   the Labor Hands permits;
/// - Turn 9 decisions: the tourism campaign and the stock exchange feel the war (a one-time nudge of their vanilla
///   scores before the results are read), and the Alliance of Nations debate remembers Konstantium.
/// Everything goes through <see cref="SLK"/>; vanilla text comes back whenever the condition stops holding.
/// </summary>
internal static class SweepLateSystems
{
    private const string VarTourismNudged = "ZilleWar.SL_Sys_TourismNudged";
    private const string VarStockNudged = "ZilleWar.SL_Sys_StockNudged";

    private static bool War => LateState.Declared;
    private static bool Ongoing => LateState.Declared && WarFlow.AtWar;
    private static bool Lib => LateState.Liberated;
    private static bool Part => LateState.Partial;
    private static bool Lost => LateState.Lost;
    private static bool Fought => LateState.Declared && ZilleCampaign.OperationsDone >= 1;

    /// <summary>A divided Zille with exactly these cities (of Auremina, Isor and Nanta) still Wehzek.</summary>
    private static bool PartWith(List<string> wehzek) =>
        Part && Front.Wehzek.Where(c => c != "Zille").OrderBy(c => c).SequenceEqual(wehzek.OrderBy(c => c));

    /// <summary>A lost war (Zille city Wehzek) in which Rizia still holds exactly these cities (of Auremina, Isor and Nanta).</summary>
    private static bool LostHolding(List<string> held) =>
        Lost && Front.Held.Where(c => c != "Zille").OrderBy(c => c).SequenceEqual(held.OrderBy(c => c));

    private static bool BorderSigned =>
        Variables.GetBool(ZilleTreaty.VarPeace) && Variables.GetString(ZilleTreaty.VarKind) == "border";

    /// <summary>Rumburg actually helped in the Zille war (Queen Beatrice's levers or war credits).</summary>
    private static bool RumburgHelped => LateT9.RumburgHelpedNow;

    public static void Register()
    {
        Variables.Register(VarTourismNudged);
        Variables.Register(VarStockNudged);
        RegisterZilleCards();
        RegisterSituations();
        RegisterIntelHub();
        RegisterDecrees();
        RegisterDecisions();
    }

    public static void OnStep()
    {
        if (!War || LateState.Turn != 9)
        {
            return;
        }

        // Turn 9 step 7 reads the tourism campaign, step 8 the stock exchange: the war moves their scores once, beforehand.
        if (LateState.Step >= 6 && !Variables.GetBool(VarTourismNudged))
        {
            Variables.Set(VarTourismNudged, true);
            // a liberation leaves the visitors undeterred; a divided or lost war keeps them away
            int tDelta = Lib ? 0 : Part ? -1 : -2;
            if (tDelta != 0 && Variables.GetBool("RiziaDLC.Policy_RD_Economy_PorteDrazonTourismCampaign"))
            {
                LateState.Lua($"Variable[\"RiziaDLC.TourismCampaign_Value\"] = (Variable[\"RiziaDLC.TourismCampaign_Value\"] or 0) + ({tDelta})");
            }
        }

        if (LateState.Step >= 7 && !Variables.GetBool(VarStockNudged))
        {
            Variables.Set(VarStockNudged, true);
            int delta = Lib ? 2 : Part ? -1 : -2;
            if (Variables.GetBool("RiziaDLC.Policy_RD_Economy_FormPorteDrazonStockExchange"))
            {
                LateState.Lua($"Variable[\"RiziaDLC.PDSE_StockOpeningValue\"] = (Variable[\"RiziaDLC.PDSE_StockOpeningValue\"] or 0) + ({delta})");
            }
        }
    }

    // ------------------------------------------------------------------ the Zille movement and resistance cards

    private static void Card(string name, Func<bool> when, string title, string text) => SLK.Situation(name, when, title, text);

    private static void RegisterZilleCards()
    {
        const string small = "Diplomacy_Zille_SmallRiziaMovement", growing = "Diplomacy_Zille_GrowingRiziaMovement",
            massive = "Diplomacy_Zille_MassiveRiziaMovement", weak = "Diplomacy_Zille_WeakArmedResistance",
            growingArmed = "Diplomacy_Zille_GrowingArmedResistance", strong = "Diplomacy_Zille_StrongArmedResistance";

        // the war is being fought
        Card(small, () => Ongoing, "Few Zilleans Rally to Rizia",
            "Few Zilleans behind Wehzek lines have risked siding openly with the Royal Army's push. Most keep their shutters bolted " +
            "and wait to see whose boots still own the street once the guns go quiet.\n\nAnyone caught hanging Rizian colors becomes " +
            "a public warning from the Wehzek military police.");
        Card(growing, () => Ongoing, "Zilleans Warm to the Rizian Cause",
            "With every mile the Royal Army gains, Zille grows louder for Rizia. Overnight, Rizian flags show up in front windows " +
            "ahead of our columns, and the braver households wait by the roadside with jugs of water.\n\nThe Wehzek garrison calls " +
            "every small kindness treason, and wonders why the crowds keep growing.");
        Card(massive, () => Ongoing, "Zille Rises for Rizia",
            "All over Zille, crowds turn out to meet Rizian soldiers as liberators. Strikes have frozen the Wehzek administration, " +
            "and local officials simply toss aside orders from Wraclawitz.\n\nNothing holds the streets for the Wehzek garrison " +
            "now but raw force, and the garrison knows it.");
        Card(weak, () => Ongoing, "Scattered Partisans in Zille",
            "A thin scattering of pro-Rizian partisans works behind Wehzek lines, snipping telephone wires and walking our scouts " +
            "down hill tracks. Short on men and shorter on rifles, they can manage little else.\n\nWhatever road the Royal Army " +
            "needs, it will have to open itself.");
        Card(growingArmed, () => Ongoing, "Partisans Behind Wehzek Lines",
            "Armed pro-Rizian bands are hitting Wehzek supply columns and depots across Zille, pinning down garrison troops that " +
            "would otherwise face our army.\n\nEvery reprisal against a village that shelters them ends the same way: with fresh " +
            "recruits taking up rifles.");
        Card(strong, () => Ongoing, "Zillean Partisans Fight Beside the Army",
            "Zille's pro-Rizian partisans have hardened into a genuine fighting force, jumping Wehzek convoys and holding villages " +
            "until our columns roll in. Knowing every ridge in those hills makes them worth a regiment.\n\nWehlen brands them " +
            "terrorists. Zille calls them its own sons.");

        // Zille liberated: the same scores now measure the province's loyalty to the Crown
        Card(small, () => Lib, "Cold Welcome in Zille",
            "Arms brought Zille back to Rizia, yet the streets stay noticeably quiet. A whole generation came of age under Wehzek " +
            "rule, and plenty of families still have kin on the far side of the new border.\n\nWherever the Crown's administrators " +
            "knock, doors stay shut and questions go unanswered.");
        Card(growing, () => Lib, "Zille Warms to the Crown",
            "Month by month, more Rizian flags appear along Zille's window ledges. Families who spent years hoping for reunification " +
            "now say so out loud, while the skeptics keep their opinions to themselves.\n\nThe province is not wholly won over, " +
            "not yet, but it has stopped looking over its shoulder for Wehlen's return.");
        Card(massive, () => Lib, "Zille Celebrates Its Return",
            "Zille has taken its return to Rizia to heart. On feast days, old men who remember the years before the lease march " +
            "beside schoolchildren, and towns that cursed Porte Drazon a generation ago now open their doors to the Crown's officials.\n\nNothing " +
            "keeps the province Rizian better than a people who mean to stay that way.");
        Card(weak, () => Lib, "Few Zillean Volunteers",
            "Since the liberation, almost no Zilleans have stepped forward to carry a rifle for the Crown. Every patrol on the " +
            "streets and every post on the Wehzek border falls on the Royal Army alone.\n\nStretched as thin as the garrison is, " +
            "Wehzek agents slip through the province with little trouble.");
        Card(growingArmed, () => Lib, "Zillean Volunteers Join the Garrison",
            "Local volunteers who fought alongside our troops in the war now walk the hills and harbor with the garrison. They " +
            "know every footpath to the border, and exactly which attics still keep a Wehzek flag folded away.\n\nThey have made " +
            "the garrison's burden lighter, and the province far more careful about what it says.");
        Card(strong, () => Lib, "Zillean Militias Stand With the Crown",
            "Zille's wartime partisans have turned into a staunch local militia, holding the border and flushing Wehzek holdouts " +
            "from Isor and Nanta.\n\nIn Porte Drazon, however, a few quiet voices ask what happens when armed men take orders " +
            "from their own captains first and the King second.");

        // war over, Zille city ours, the rest behind an armistice line (or the border a treaty made of it)
        Card(small, () => Part && !BorderSigned, "Divided Zille, Divided Loyalties",
            "Rizian colors fly over Zille city again, yet past the armistice line almost nobody dares tip their hand. In the occupied " +
            "towns, Wehzek officials watch closely for any glance turned south.\n\nEven in Zille city itself, cautious households " +
            "are waiting to see if the line holds before picking a flag.");
        Card(small, () => Part && BorderSigned, "Divided Zille, Divided Loyalties",
            "Rizian colors fly over Zille city again, yet past the new border almost nobody dares tip their hand. In the towns " +
            "the treaty left to Wehlen, Wehzek officials watch closely for any glance turned south.\n\nEven in Zille city itself, " +
            "cautious households are waiting to see if the border holds before picking a flag.");
        Card(growing, () => Part && !BorderSigned, "Zilleans Look Across the Line",
            "Across the armistice line, the appetite for reunification is quietly spreading. Families slip south after dark to " +
            "see kin in Zille city, tucking Rizian newspapers under their coats for the trip back.\n\nWehlen's garrison has doubled " +
            "its checkpoints, and Alliance observers have begun filling their notebooks.");
        Card(growing, () => Part && BorderSigned, "Zilleans Look Across the Border",
            "Across the new border, the appetite for reunification is quietly spreading. Families slip south after dark to see " +
            "kin in Zille city, tucking Rizian newspapers under their coats for the trip back.\n\nWehlen's garrison has doubled " +
            "its checkpoints, and Alliance observers have begun filling their notebooks.");
        Card(massive, () => Part && !BorderSigned, "Zille Demands Reunification",
            "Across both sides of the armistice line, Zilleans want one flag over the whole province again. In the Wehzek-held " +
            "towns, strikes and street protests have become an everyday fixture.\n\nWehlen accuses Porte Drazon of breaking the " +
            "spirit of the armistice. Porte Drazon barely bothers to look innocent.");
        Card(massive, () => Part && BorderSigned, "Zille Demands Reunification",
            "Across both sides of the new border, Zilleans want one flag over the whole province again. In the Wehzek-held towns, " +
            "strikes and street protests have become an everyday fixture.\n\nWehlen accuses Porte Drazon of breaking the spirit " +
            "of the treaty. Porte Drazon barely bothers to look innocent.");
        Card(weak, () => Part && !BorderSigned, "Quiet Beyond the Armistice Line",
            "Scarcely a partisan still stirs in the Wehzek-held part of Zille. Those who fought alongside our army have either " +
            "slipped south of the line or put away their rifles.\n\nThe armistice holds, mostly because nobody left on the other " +
            "side has the strength to break it.");
        Card(weak, () => Part && BorderSigned, "Quiet Beyond the Border",
            "Scarcely a partisan still stirs in the Wehzek-held part of Zille. Those who fought alongside our army have either " +
            "slipped south of the border or put away their rifles.\n\nThe treaty holds, mostly because nobody left on the other " +
            "side has the strength to break it.");
        Card(growingArmed, () => Part && !BorderSigned, "Partisans Beyond the Armistice Line",
            "Armed pro-Rizian bands keep hitting Wehzek patrols in the occupied part of Zille. Every raid puts the armistice at " +
            "risk, and Wehlen lays each one at Porte Drazon's door.\n\nAlliance observers have politely suggested that the Crown " +
            "pull on the leash.");
        Card(growingArmed, () => Part && BorderSigned, "Partisans Beyond the Border",
            "Armed pro-Rizian bands keep hitting Wehzek patrols in the part of Zille the treaty left to Wehlen. Every raid puts " +
            "the treaty at risk, and Wehlen lays each one at Porte Drazon's door.\n\nAlliance observers have politely suggested " +
            "that the Crown pull on the leash.");
        // the garrisons named are the ones Wehlen still has (any of Auremina, Isor and Nanta)
        foreach (List<string> wehzek in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            List<string> w = wehzek;
            Card(strong, () => PartWith(w) && !BorderSigned, "Partisan War Beyond the Line",
                $"Zille's partisans never signed the armistice, and they have no intention of keeping it. Well armed and impossible " +
                $"to pin down, they hold the Wehzek {(w.Count > 1 ? "garrisons" : "garrison")} in {Front.Join(w)} under near-constant " +
                $"siege.\n\nWehlen threatens to restart the war if the raids go on. The partisans sound like they are counting " +
                $"on it.");
            Card(strong, () => PartWith(w) && BorderSigned, "Partisan War Beyond the Border",
                $"Zille's partisans never signed off on the new border, and they have no intention of respecting it. Well armed " +
                $"and impossible to pin down, they hold the Wehzek {(w.Count > 1 ? "garrisons" : "garrison")} in {Front.Join(w)} " +
                $"under near-constant siege.\n\nWehlen threatens to rip up the treaty if the raids go on. The partisans sound like " +
                $"they are counting on it.");
        }

        // Zille city lost
        Card(small, () => Lost, "Zille Falls Silent",
            "After the failed war, Zille's pro-Rizian movement has gone cold. Anyone who cheered our troops is either behind bars, " +
            "across the southern border, or busy pretending it never happened.\n\nWehlen has not gripped the region this tightly " +
            "in a generation.");
        Card(growing, () => Lost, "Zilleans Keep the Faith",
            "Defeat drove Zille's hope for reunification indoors, not out of existence. People still sing Rizian songs behind " +
            "shut doors, and families who fled south still send letters home.\n\nThe Wehzek police know all of it, and are only " +
            "waiting for a pretext.");
        Card(massive, () => Lost, "Zille Refuses Defeat",
            "Losing the war did nothing to quiet Zille. Even with Wehzek rifles trained on the squares, huge crowds still demand " +
            "union with Rizia, and entire districts no longer answer to Wehlen's officials.\n\nWehlen blames Porte Drazon for " +
            "lighting the match. For once, Porte Drazon barely had to lift a finger.");
        Card(weak, () => Lost, "Partisans Crushed in Zille",
            "Ever since the defeat, Wehlen has hunted down the partisans who rose alongside our army. The survivors sit in Wehzek " +
            "cells or lie low across the border.\n\nIt will be a long time before anyone in Zille picks up a gun for Rizia again.");
        Card(growingArmed, () => Lost, "Partisans Fight On in Zille",
            "Not every partisan who fought beside our army accepted the defeat. Holdouts still ambush Wehzek patrols in the hills, " +
            "drawing curfews and roundups from the garrison in return.\n\nFor every shot fired, Wehlen sends the bill straight " +
            "to Porte Drazon.");
        foreach (List<string> held in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            List<string> h = held;
            Card(strong, () => LostHolding(h), "Zille's Partisan War",
                $"The Royal Army holds only {Front.Join(h)} now, yet Zille's partisans refuse to write off the rest. Well armed " +
                $"and buried in hiding, they keep Zille city's Wehzek garrison sleeping in its boots, and never stop asking when " +
                $"our troops are coming back.\n\nWehlen charges every ambush to Porte Drazon's account.");
        }
        Card(strong, () => Lost && Front.Held.Count == 0, "Zille's Partisan War",
            "The Royal Army marched home, yet Zille's partisans stayed put. Well armed and tucked deep in the hills, they keep " +
            "the Wehzek garrison sleeping in its boots, and never stop asking when our troops are coming back.\n\nWehlen charges " +
            "every ambush to Porte Drazon's account.");
    }

    // ------------------------------------------------------------------ other situations and policies

    private static void RegisterSituations()
    {
        const string lost = "Diplomacy_TerritorialIntegrity_Lost";
        SLK.Situation(lost, () => Ongoing, null,
            "The country faces a significant setback with the loss of its ancestral lands of Pales and the vital territory of Zille. " +
            "The Royal Army is now fighting to take Zille back, and the nation's pride rides on the outcome.\n\nUntil the war is " +
            "decided, the loss continues to weigh on strategic positioning and the allocation of resources.");
        // a divided Zille: name what Rizia holds and what lies beyond the line (or the border, once a treaty has drawn one)
        foreach (List<string> wehzek in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            List<string> w = wehzek;
            var held = new[] { "Zille city" }.Concat(new[] { "Auremina", "Isor", "Nanta" }.Where(c => !w.Contains(c))).ToList();
            string share = held.Count == 1 ? "much of the territory" : held.Count == 2 ? "half the territory" : "part of the territory";
            string verb = w.Count > 1 ? "lie" : "lies";
            foreach (bool signed in new[] { true, false })
            {
                bool b = signed;
                SLK.Situation(lost, () => PartWith(w) && BorderSigned == b, null,
                    $"The country faces a significant setback with the loss of its ancestral lands of Pales and {share} of " +
                    $"Zille. {Front.Join(held)} {(held.Count > 1 ? "fly" : "flies")} the Rizian flag again, but {Front.Join(w)} {verb} " +
                    (b ? "beyond the new border, in Wehzek hands by treaty." : "beyond an armistice line, in Wehzek hands.") +
                    (b ? "\n\nNobody celebrates a treaty line drawn over a half-won war, and the land left behind still stings " +
                         "Rizia's pride."
                       : "\n\nNobody trusts a line drawn by gunfire, and this unfinished war keeps draining both national pride " +
                         "and the treasury."));
            }
        }
        foreach (List<string> held in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            List<string> h = held;
            SLK.Situation(lost, () => LostHolding(h), null,
                "The country faces a significant setback with the loss of its ancestral lands of Pales and the vital territory of Zille. " +
                $"The attempt to retake Zille by force has failed: Wehlen kept Zille city, and Rizian troops hold only {Front.Join(h)} " +
                "behind an armistice line.\n\nThe defeat has deepened the wound to national pride and left the kingdom's strategic " +
                "position weaker than it was before the war.");
        }
        SLK.Situation(lost, () => Lost && Front.Held.Count == 0, null,
            "The country faces a significant setback with the loss of its ancestral lands of Pales and the vital territory of Zille. " +
            "The attempt to retake Zille by force has failed, and Wehlen now holds the region more firmly than before.\n\nThe defeat " +
            "has deepened the wound to national pride and left the kingdom's strategic position weaker than it was before the war.");
        SLK.Situation("Diplomacy_TerritorialIntegrity_PartiallyRestored",
            () => Lib && !Variables.GetBool("RiziaDLC.War_BorderOutcome_Peace_Annexation") && !Variables.GetBool("RiziaDLC.War_BorderOutcome_Peace_PalesDivided"),
            null,
            "The nation has taken back Zille by force of arms, after decades under the Wehzek flag. Its return has lifted national " +
            "sentiment and put the gold of Auremina back within reach of the treasury.\n\nPales, however, remains beyond the border, " +
            "and a province won by conquest rather than handed back will need years of careful governance to stay Rizian.");

        SLK.Append("situation", "Diplomacy_GlobalImage_Good", () => War,
            "Against the odds, this standing has weathered the uproar over Zille, even if Rizia's critics in Konstantium refuse " +
            "to let the war drop.");
        SLK.Append("situation", "Diplomacy_GlobalImage_Bad", () => War && !AnDeclaration.FromBalcony,
            "Mention Rizia in a foreign newsroom and the first thing up is Zille, a war declared from the Alliance of Nations " +
            "floor.");
        // the second route: the war was declared from the balcony of Palas Rezna, the day after the King spoke at the Alliance
        SLK.Append("situation", "Diplomacy_GlobalImage_Bad", () => War && AnDeclaration.FromBalcony,
            "In foreign newsrooms, no story on Rizia gets past Zille: the King addressing the Alliance of Nations one day, then " +
            "declaring war for it from a palace balcony the very next morning.");
        SLK.Append("situation", "Diplomacy_PowerProjection_Weak", () => Lost,
            "The defeat in Zille laid that weakness bare for every neighbor to measure.");
        SLK.Append("situation", "Diplomacy_PowerProjection_Weak", () => Ongoing,
            "The fighting in Zille has put the Royal Army under every eye in the region, and more than a few observers are unimpressed.");
        SLK.Append("situation", "Diplomacy_PowerProjection_Strong", () => Lib,
            "Wehlen, Lespia, and Valgsland all took sharp note of how quickly Rizia swept through Zille.");
        SLK.Append("situation", "Diplomacy_PowerProjection_Overwhelming", () => Lib,
            "Zille showed the region what the Royal Army can do when unleashed, and no neighbor has forgotten the lesson.");
        SLK.Append("situation", "Diplomacy_ANSanctions_Weak", () => War,
            "In the Alliance's chambers, the war in Zille still hangs heavy over Rizia.");
        SLK.Append("situation", "Diplomacy_ANSanctions_Heavy", () => War,
            "Across the Alliance, the war in Zille still darkens every verdict on Rizia.");
        SLK.Append("situation", "Diplomacy_Rumburg_Suzerain", () => War && RumburgHelped,
            "Queen Beatrice never gives anything away for free, and Datefort has started calling in the Zille war debt.");
        SLK.Append("situation", "Diplomacy_GlobalInfluence_ATO", () => War && WorldSystems.LespiaHelps,
            "Sent into the Strait of Kreleck to back Rizia's fight for Zille, Lespian warships have handed the Arcasian alliance " +
            "a foothold it never held before.");
        SLK.Append("situation", "Diplomacy_GlobalInfluence_CSP",
            () => War && (Variables.GetString(SupplyWar.VarValgslandCable) is "guarantee" or "mitz" || Variables.GetString(SupplyWar.VarValgslandCall) == "yielded"),
            "Chancellor Hegel turned his threats over Zille into hard concessions from the Crown, and the Pact keeps good records.");
        SLK.Append("situation", "Military_NavalInterdictionCapacity_Lacking", () => Ongoing,
            "Wehzek raiders prowling the Strait of Kreleck have exposed that gap to the bone.");
        SLK.Situation("Military_CombatExperience_Waning", () => Fought, null,
            "The Zille campaign gave a few regiments a taste of real fighting, but most of the army has still never heard a shot " +
            "fired in anger. The veterans of Zille are too few to carry the rest.\n\nNewer recruits remain dependent on simulated " +
            "drills, a poor substitute for the real crucible of war.");

        // Wehzek workers in a kingdom at war with Wehlen
        SLK.Append("situation", "Law_TreatmentOfForeigners_Equal", () => War,
            "Through all the fighting with Wehlen, the Crown has kept Wehzek workers' rights intact, catching people on both sides " +
            "of the border off guard.");
        SLK.Append("situation", "Law_TreatmentOfForeigners_Unequal", () => War,
            "Since the war with Wehlen broke out, Wehzek hands have drawn the coldest stares on the factory floor.");
        SLK.Append("situation", "Law_TreatmentOfForeigners_Unfair", () => War,
            "Since the war with Wehlen started, police have kept eyes on Wehzek workers and neighbors have turned away; many quietly " +
            "packed up and went home.");
        SLK.Append("policy", "Law_LaborHands_Freed", () => War,
            "The war with Wehlen has not voided their permits, though Wehzek miners in Brenas say nobody looks at them the same " +
            "way anymore.");
        SLK.Append("policy", "Law_LaborHands_Restricted", () => War,
            "Since the war with Wehlen began, Wehzek guest workers have met sharp suspicion on top of the restrictions, and many " +
            "have packed for home.");
    }

    // ------------------------------------------------------------------ the Mave Nortus intelligence hub

    private static void RegisterIntelHub()
    {
        const string decree = "Order_SecurityIntel_BuildMaveNortusIntelligenceHub";
        SLK.Decree(decree, () => Ongoing, "Build Military Intelligence Hub in Mave Nortus",
            "With the Royal Army fighting in Zille, we hereby sanction the establishment of the Mave Nortus Foreign Intelligence " +
            "Hub. Its officers will run agents behind the Wehzek lines, question the refugees crossing the border, and pass what " +
            "they learn to the war room within hours.\n\nIt will also keep in touch with the pro-Rizian partisans of Zille, and help " +
            "them strike where the Wehzek garrison is weakest.");
        SLK.Decree(decree, () => Lib, null,
            "Zille is Rizian again, but Wehlen has not given up on it. We hereby sanction the establishment of the Mave Nortus " +
            "Foreign Intelligence Hub, to watch the new border and root out the Wehzek agents left behind in the liberated province." +
            "\n\nIt will also help win over the Zilleans who still doubt the Crown, before someone in Wraclawitz wins them back.");
        SLK.Decree(decree, () => Part && BorderSigned, null,
            "The new border still cuts Zille in two. We hereby sanction the establishment of the Mave Nortus Foreign " +
            "Intelligence Hub, to watch the border, run agents into the Wehzek-held towns and warn the army of any buildup on the " +
            "other side.\n\nIt will also keep the hope of reunification alive among the Zilleans who were left beyond the border.");
        SLK.Decree(decree, () => Part && !BorderSigned, null,
            "The armistice line still cuts Zille in two. We hereby sanction the establishment of the Mave Nortus Foreign " +
            "Intelligence Hub, to watch the line, run agents into the Wehzek-held towns and warn the army of any buildup on the " +
            "other side.\n\nIt will also keep the hope of reunification alive among the Zilleans who were left beyond the line.");
        SLK.Decree(decree, () => Lost, null,
            "Zille remains under Wehzek occupation after the failed war. We hereby sanction the establishment of the Mave Nortus " +
            "Foreign Intelligence Hub, to watch the Wehzek garrison and shelter the partisans who escaped south.\n\nIt will keep in " +
            "touch with those in Zille who still hope for reunification, and prepare the ground for the day Rizia tries again.");

        const string policy = "Order_MaveNortusIntelligenceHub";
        SLK.Policy(policy, () => Ongoing, null,
            "The Mave Nortus Intelligence Hub runs agents behind the Wehzek lines in Zille, questions refugees crossing the border " +
            "and keeps the war room supplied with fresh intelligence. It also stays in touch with the pro-Rizian partisans of Zille.");
        SLK.Policy(policy, () => Lib, null,
            "The Mave Nortus Intelligence Hub watches the new border with Wehlen and hunts the Wehzek agents left behind in liberated " +
            "Zille, while shaping public sentiment in a province that is still getting used to Rizian rule.");
        SLK.Policy(policy, () => Part && BorderSigned, null,
            "The Mave Nortus Intelligence Hub watches the new border in Zille, runs agents into the Wehzek-held towns and keeps " +
            "in touch with the Zilleans who were left on the other side.");
        SLK.Policy(policy, () => Part && !BorderSigned, null,
            "The Mave Nortus Intelligence Hub watches the armistice line in Zille, runs agents into the Wehzek-held towns and keeps " +
            "in touch with the Zilleans who were left on the other side.");
        SLK.Policy(policy, () => Lost, null,
            "The Mave Nortus Intelligence Hub watches the Wehzek garrison in occupied Zille, shelters the partisans who escaped " +
            "south after the war and keeps alive the networks Rizia will need if it ever tries again.");

        const string badge = "Rizia_City_IntelHub";
        SLK.Status(badge, () => Ongoing, null,
            "The hub runs agents behind the Wehzek lines in Zille and feeds the war room with intelligence on the garrison, its " +
            "supply routes and the partisans who fight it.");
        SLK.Status(badge, () => Lib, null,
            "The hub watches the new border with Wehlen and roots out Wehzek agents in liberated Zille, while shaping public " +
            "sentiment in the province.");
        SLK.Status(badge, () => Part && BorderSigned, null,
            "The hub watches the new border in Zille and runs agents into the Wehzek-held towns on the other side.");
        SLK.Status(badge, () => Part && !BorderSigned, null,
            "The hub watches the armistice line in Zille and runs agents into the Wehzek-held towns on the other side.");
        SLK.Status(badge, () => Lost, null,
            "The hub watches the Wehzek garrison in occupied Zille and shelters the partisans who escaped south after the war.");
    }

    // ------------------------------------------------------------------ decrees that treat Wehlen as a partner

    private static void RegisterDecrees()
    {
        SLK.Decree("Religion_NonWruhecistReligiousTax", () => War, null,
            "Enacting the Non-Wruhecist Tribute Decree, Rizia imposes a 20% VAT explicitly on non-Wruhecist communities, channeling " +
            "additional fiscal resources into the kingdom's treasury each turn. Dastnurists, Zaranists, and other religious " +
            "adherents within the realm may interpret this measure as a selective, adverse fiscal imposition on their spiritual " +
            "observances, potentially inciting internal opposition. \n\nFurthermore, it will strain relations with Rumburg, whose " +
            "substantial Dastnurist population will take it as an affront, and hand Wehlen, our enemy over Zille, another grievance " +
            "to air in Konstantium.");
        // first match wins: Jales and its Archsanctuary behind Wehzek lines
        SLK.Decree("Religion_RemoveGolcondistBlasphemyLaw", () => War && Variables.GetBool(WarFlags.Occupied("Jales")), null,
            "Embarking on a path toward spiritual inclusivity, the kingdom is granting Golcondists unrestricted access to pivotal " +
            "religious sites such as the Archsanctuaries of Plavo and Benievon. The Archsanctuary of Jales lies behind Wehzek lines, " +
            "and the decree will reach it only when Jales does. \n\nWhile this shift is likely to be " +
            "welcomed by Derdians and other Golcondists dwelling in Rizia, it may also raise concerns within the Dastnurist and " +
            "mainstream Wruhecist communities.\n\nWehlen will no doubt add it to the list of grievances it airs in Konstantium, " +
            "though relations with Wraclawitz can hardly get any worse after Zille.");
        SLK.Decree("Religion_RemoveGolcondistBlasphemyLaw", () => War, null,
            "Embarking on a path toward spiritual inclusivity, the kingdom is granting Golcondists unrestricted access to pivotal " +
            "religious sites such as the Archsanctuaries of Plavo, Benievon, and Jales. \n\nWhile this shift is likely to be " +
            "welcomed by Derdians and other Golcondists dwelling in Rizia, it may also raise concerns within the Dastnurist and " +
            "mainstream Wruhecist communities.\n\nWehlen will no doubt add it to the list of grievances it airs in Konstantium, " +
            "though relations with Wraclawitz can hardly get any worse after Zille.");
        SLK.Decree("Welfare_RightsFreedoms_LaborHandsLegalized", () => War, null,
            "The Kingdom proposes extending permanent work permits to Labor Hands from Wehlen and Derdia, acknowledging their " +
            "significant contributions particularly in mining, gas, and manufacturing industries since the 1930s. Despite the war " +
            "with Wehlen, the Wehzek miners of Brenas have kept the pits running, and this decree would tell them that the Crown " +
            "has noticed. \n\nWhile it fortifies the workforce in critical industrial sectors, many subjects will ask why the King " +
            "rewards the countrymen of the enemy, and the cost of integrating these communities remains.");
    }

    // ------------------------------------------------------------------ Turn 9 decisions

    private static void RegisterDecisions()
    {
        SLK.Append("decision", "Turn09_Decision_TourismCampaignResults", () => War,
            "Foreign papers still lead with Zille whenever Rizia comes up, and travel agents say plenty of would-be visitors booked " +
            "somewhere quieter instead.");
        SLK.Append("decision", "Turn09_Decision_StockExchangeResults", () => Lib,
            "Brokers are betting liberated Zille's gold will send mining shares climbing, and RRG prospectors are already buzzing " +
            "about Auremina.");
        SLK.Append("decision", "Turn09_Decision_StockExchangeResults", () => Part && BorderSigned,
            "Investors stay shy of a kingdom whose new Zille border was cut by war, and the trading floor knows it.");
        SLK.Append("decision", "Turn09_Decision_StockExchangeResults", () => Part && !BorderSigned,
            "Investors stay shy of a kingdom whose Zille border is only an armistice line, and the trading floor knows it.");
        SLK.Append("decision", "Turn09_Decision_StockExchangeResults", () => Lost,
            "Defeat in Zille has rattled foreign money, and brokers worry outside capital will stay parked safely at home.");
        SLK.Append("decision", "Turn09_Decision_StockExchangeResults", () => Ongoing,
            "Foreign money hates buying into a kingdom at war, and brokers worry the fighting in Zille will scare investors clean " +
            "off.");
        SLK.Append("decision", "Turn09_Decision_LeaveAllianceOfNations", () => War && !AnDeclaration.FromBalcony,
            "Nobody at court has forgotten the Alliance's condemnation of the Zille war, declared right from its own floor in " +
            "Konstantium.");
        SLK.Append("decision", "Turn09_Decision_LeaveAllianceOfNations", () => War && AnDeclaration.FromBalcony,
            "The court still nurses the sting of the Alliance condemning the Zille war, declared the morning after the King stood " +
            "before its assembly in Konstantium.");
    }
}
