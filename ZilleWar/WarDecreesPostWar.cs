using SuzerainModdingKit;

namespace ZilleWar;

/// <summary>
/// The post-war decrees of a war game (Turns 6 to 10): the administration of Zille (liberated or divided), its harbor and its
/// Wehzeks, the prisoners of war, the reckoning after a failed campaign, the debts and grievances the war left behind, and the
/// home front under the Valgish embargo. Also the changes these decrees make to WorldModifiers' war lines (through
/// <see cref="Adjust"/>) and the edits to vanilla decrees in a war game (<see cref="VanillaDecrees"/>).
/// Everything is built inside <see cref="RegisterPostWar"/>, never in static field initializers: the class is partial, and
/// C# runs the field initializers of different partial files in an unspecified order.
/// </summary>
internal static partial class WarDecrees
{
    private const string CivilAdminKey = "CivilAdmin";
    private const string RebuildHarborKey = "RebuildHarbor";
    private const string LoyaltyOathKey = "LoyaltyOath";
    private const string WehzekSchoolsKey = "WehzekSchools";
    private const string ReleasePrisonersKey = "ReleasePrisoners";
    private const string RansomSoldiersKey = "RansomSoldiers";
    private const string CourtMartialKey = "CourtMartial";
    private const string InquiryKey = "Inquiry";
    private const string SuspendReparationsKey = "SuspendReparations";
    private const string RepayRumburgKey = "RepayRumburg";
    private const string SettleLespiaKey = "SettleLespia";
    private const string SouthernTradeKey = "SouthernTrade";
    private const string ZilleanLegionKey = "ZilleanLegion";        // Part A's wartime decree

    private const string HarborDoneVar = "ZilleWar.Decree_RebuildHarbor_Done";

    // Order, Economy and Welfare paths: WarDecrees.cs
    private const string ConstructionPath = "Rizia/Royal Decrees Panel/Construction Decrees";

    private const string PerceptionRows = "Diplomacy_GlobalPerceptionWar";
    private const string ProjectionRows = "PowerProjection_War_Outcome";

    // ------------------------------------------------------------------ state the post-war decrees read

    /// <summary>The rebuilt harbor of Zille is open: two turns after the decree.</summary>
    private static bool PwHarborDone => Enacted(RebuildHarborKey) && WorldSystems.Turn >= EnactTurn(RebuildHarborKey) + 2;

    /// <summary>Rizia still holds its Wehzek prisoners of war (liberated or divided war). "ransomed" is not held: Wehlen paid
    /// for its officers at the signing (+2 Budget), and the rest went home.</summary>
    private static bool PwPrisonersHeld => Variables.GetString(LateT8.VarPrisoners) == "held";

    /// <summary>A failed phase in Zille: a lost war, or a divided one that ended after a defeat.</summary>
    private static bool PwFailedCampaign => Lost || (Part && Variables.GetBool(WarFlags.Defeated));

    /// <summary>The "Defeat in Zille" authority penalty runs (WorldModifiers' Humiliation rule: a lost war after a failed
    /// operation, for four turns): the court-martial is offered only while it has a penalty to end.</summary>
    private static bool PwDefeatPenalty => Lost && Variables.GetBool(WarFlags.Defeated) && Since is >= 0 and <= 3;

    /// <summary>The peace talks are over and Rizia still holds Wehzek prisoners (liberated or divided war), treaty or not.</summary>
    private static bool PwCampsOpen => (Lib || Part) && TalksDone && PwPrisonersHeld;

    /// <summary>The Valgish embargo applies now (WorldEmbargo's rule).</summary>
    private static bool PwEmbargo =>
        WorldSystems.Declared && (WorldSystems.Active || WorldSystems.ZilleCityHeld || WorldSystems.Liberated) &&
        !Variables.GetBool(ZilleTreaty.VarPeace) && !Variables.GetBool("RiziaDLC.Policy_Diplomacy_Caleqabiz_ValgslandCSP") &&
        !Variables.GetBool("RiziaDLC.Trait_CommieKing");

    private static string PwHolding => "(ZilleWar.War_Zille_Liberated == true || ZilleWar.ZilleCity_Held == true)";

    private static void PwAdd(string variable, int delta) => Variables.Set(variable, Variables.GetInt(variable) + delta);

    // ------------------------------------------------------------------ registration

    static partial void RegisterPostWar()
    {
        Variables.Register(HarborDoneVar);
        AddPostWarDecrees();
        AddPostWarLines();
        AddPostWarCards();
        AddPostWarAdjusters();

        // the Wehzeks of Nanta have their schools and courts: no protest against the return to Rizia
        Vanilla.HideReport("Turn10_Nanta_WehzeksProtest", () => Enacted(WehzekSchoolsKey));

        VanillaDecrees.Register();
    }

    static partial void PostWarStep()
    {
        Run("harbor of Zille", HarborCompletion);
        Run("vanilla decrees", VanillaDecrees.OnStep);
    }

    private static void AddPostWarAdjusters()
    {
        // a divided war pays for the Military Administration of Zille city, however it ended, until a civil one replaces it
        Adjusters.Add(("ZilleWar.Mod_Occupation", v => Part && WorldSystems.ZilleCityHeld ? (Enacted(CivilAdminKey) ? 0 : -1) : v));
        // the port earns from the first turn after a divided war; a rebuilt harbor earns more, and lifts the Nanta delay
        Adjusters.Add(("ZilleWar.Mod_ZillePort", v =>
        {
            int p = v;
            if (Part && Since >= 1)
            {
                p = Math.Max(p, 1);
            }

            if (Lib && Enacted(RebuildHarborKey) && Since >= 1)
            {
                p = Math.Max(p, 1);
            }

            if (PwHarborDone)
            {
                p += 1;
            }

            return p;
        }));
        Adjusters.Add(("ZilleWar.Mod_Humiliation", v => Enacted(CourtMartialKey) ? 0 : v));
        Adjusters.Add(("ZilleWar.Mod_RumburgTutelage", v => Enacted(RepayRumburgKey) ? 0 : v));
    }

    private static void AddPostWarLines()
    {
        Lines.Add(new("Rizia_Budget_Modifier_ZilleWar_PrisonerCamps", "Rizia_HUDStat_Budget", "ZilleWar.Dec_PrisonerCamps",
            "-{0} per turn from Prisoner of War Camps",
            () => PwCampsOpen && !Enacted(ReleasePrisonersKey) ? -1 : 0));
        Lines.Add(new("Rizia_Budget_Modifier_ZilleWar_WehzekSchools", "Rizia_HUDStat_Budget", "ZilleWar.Dec_WehzekSchools",
            "-{0} per turn from Wehzek Schools and Courts in Zille",
            () => Enacted(WehzekSchoolsKey) && WorldSystems.Turn - EnactTurn(WehzekSchoolsKey) is >= 0 and <= 2 ? -1 : 0));
        Lines.Add(new("Rizia_Energy_Modifier_ZilleWar_LesPowerSettlement", "Rizia_HUDStat_Energy", "ZilleWar.Dec_LesPowerSettlement",
            "-{0} per turn from the Gas Settlement with LesPower",
            () => Enacted(SettleLespiaKey) && WorldSystems.Turn - EnactTurn(SettleLespiaKey) is >= 0 and <= 2 ? -2 : 0));
        Lines.Add(new("Rizia_Budget_Modifier_ZilleWar_SouthernTrade", "Rizia_HUDStat_Budget", "ZilleWar.Dec_SouthernTrade",
            "+{0} per turn from Southern Trade Routes", () => Enacted(SouthernTradeKey) && PwEmbargo ? 1 : 0));
    }

    /// <summary>The Mave Nortus Treaty made the armistice line a border.</summary>
    private static bool BorderSigned =>
        Variables.GetBool(ZilleTreaty.VarPeace) && Variables.GetString(ZilleTreaty.VarKind) == "border";

    private static void AddPostWarCards()
    {
        Cards.Add(new("ZilleWar_Order_ZilleCivilAdministration", "Order", "ZilleWar.DecPol_CivilAdmin", "Civil Administration in Zille City",
            "Zille city is governed by Rizian civil servants under a royal commissioner. The curfew is lifted and the city council " +
            "meets again.", () => Enacted(CivilAdminKey) && Part));
        Cards.Add(new("ZilleWar_Economy_ZilleHarborWorks", "Economy", "ZilleWar.DecPol_HarborWorks", "Harbor Works in Zille",
            "The quays, cranes and warehouses of Zille wrecked in the fighting are being rebuilt at the Crown's expense, and the " +
            "harbor mouth is being cleared of wrecks.", () => Enacted(RebuildHarborKey) && !PwHarborDone));
        Cards.Add(new("ZilleWar_Law_ZilleLoyaltyOath", "Law", "ZilleWar.DecPol_LoyaltyOath", "Loyalty Oath in Zille",
            "Every official, teacher, judge and policeman in Zille who served under the Wehzek administration must swear " +
            "allegiance to the Crown of Rizia, or lose his post and his pension.", () => Enacted(LoyaltyOathKey)));
        Cards.Add(new("ZilleWar_Welfare_WehzekSchools", "Welfare", "ZilleWar.DecPol_WehzekSchools", "Wehzek Schools and Courts in Zille",
            "Wehzek-language schools, bilingual courts and street signs in both languages are guaranteed in the towns of Zille " +
            "where Wehzeks live.", () => Enacted(WehzekSchoolsKey)));
        Cards.Add(new("ZilleWar_Economy_SouthernTrade", "Economy", "ZilleWar.DecPol_SouthernTrade", "Southern Trade Routes",
            "Rizian cargoes turned away by Valgsland and its partners travel south through Derdian and Morellan ports, under " +
            "royal guarantees and reduced port fees.", () => Enacted(SouthernTradeKey) && PwEmbargo));
        Cards.Add(new("ZilleWar_Economy_ReparationsSuspended", "Economy", "ZilleWar.DecPol_ReparationsSuspended",
            "Reparations to Wehlen Suspended",
            "The Crown has stopped paying the installments agreed under the Terms of Wraclawitz, holding that a treaty signed " +
            "under the guns of a victorious army does not bind a free kingdom.", () => Enacted(SuspendReparationsKey)));
    }

    // ------------------------------------------------------------------ the twelve decrees

    private static void AddPostWarDecrees()
    {
        string rights = $"{ZilleTreaty.VarSigned} == true && {ZilleTreaty.Term("Rights")} == true";

        Decrees.AddRange(new Decree[]
        {
            new(CivilAdminKey, "Order", OrderPath, "Civil Administration for Zille City",
                "-2 Authority\n-2 Budget\nEnds the Military Administration of Zille",
                "The army officers who have governed Zille city since the guns fell silent hand its town hall, courts and police to " +
                "Rizian civil servants answerable to the Crown. Curfews are lifted, the harbor reopens to civilian shipping at night, " +
                "and the city council meets again under a royal commissioner.\n\n" +
                "Zille city will be governed more cheaply and more gently, and the Zilleans will see that Rizian rule means more than " +
                "checkpoints. The generals of House Azaro, who have grown used to the city, will not hand it over gladly.",
                $"{Over} && ZilleWar.ZilleCity_Held == true && ZilleWar.War_Zille_Liberated == false",
                $"{Authority} -= 2;\n{Budget} -= 2;\nRiziaDLC.LeaningValue_Democratic += 1;\n" + Std(),
                new[] { LowAuthority(1), LowBudget(1) },
                new[] { 1, 1, 0, 0, -1, -1, -1, 0, 1, 1, 1, 0, 1 },
                PwCivilAdmin,
                Open: () => Part),

            new(RebuildHarborKey, "Construction", ConstructionPath, "Rebuild the Harbor of Zille",
                "-2 Authority\n-3 Budget\n~2 Turn Construction\n+1 Budget Per Turn On Completion",
                "Cranes, quays and warehouses wrecked in the fighting for Zille are rebuilt at the Crown's expense, the harbor mouth " +
                "is cleared of wrecks, and the old fish market where the Queen Mother played as a girl is restored stone by stone.\n\n" +
                "Rebuilt, the harbor will bring trade and customs duties back to Zille within two years. Until then the treasury will " +
                "carry the cost, and the merchants of Monqiz will watch a rival port rise in the north.",
                $"{Over} && {PwHolding}",
                $"{Authority} -= 2;\n{Budget} -= 3;\nRiziaDLC.Relations_Estela += 1;\n" + Std("RiziaDLC.RoyalDecrees_Civilian_Passed += 1;"),
                new[] { LowAuthority(1), LowBudget(2) },
                new[] { 1, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 0, 1 },
                PwRebuildHarbor,
                Open: () => Lib || Part),

            new(LoyaltyOathKey, "Order", OrderPath, "Loyalty Oath for the Officials of Zille",
                "-1 Authority\n-1 Global Perception While in Force",
                "Every official, teacher, judge and policeman who served in Zille under the Wehzek administration must swear " +
                "allegiance to the Crown of Rizia before the month is out, or lose his post and his pension.\n\n" +
                "The province will be run by men whose loyalty is sworn, and Brenas will cheer the measure. Many Wehzeks will choose " +
                "to leave rather than swear, and the foreign press will report every family that does.",
                $"{Over} && {PwHolding} && {WarFlags.X(EnactedVar(WehzekSchoolsKey), false)}",
                $"{Authority} -= 1;\nRiziaDLC.Country_PublicOpinion += 1;\nRiziaDLC.LeaningValue_Democratic -= 1;\n" + Std(),
                new[] { LowAuthority(0), ("The treaty guarantees the Wehzeks of Zille their homes and their places", rights) },
                new[] { 1, 1, -1, 0, 1, 1, 1, 0, -1, -1, 0, 0, 1 },
                PwLoyaltyOath,
                Open: () => Lib || Part,
                Leverage: () => -1,
                Rows: new[] { (PerceptionRows, WarFlags.X(EnactedVar(LoyaltyOathKey)), "RiziaDLC.Country_GlobalPerception -= 1;") }),

            new(WehzekSchoolsKey, "Welfare", WelfarePath, "Wehzek Schools and Courts in Zille",
                "-1 Authority\n-1 Budget Per Turn for 3 Turns\n+1 Global Perception While in Force",
                "Wehzek-language schools, bilingual courts and street signs in both languages are guaranteed by royal decree in the " +
                "towns of Zille where Wehzeks live, and Wehzek officials who keep the peace keep their posts.\n\n" +
                "Zille's Wehzeks will have one reason fewer to look north, and the Crown will be praised abroad for its restraint. In " +
                "Brenas they will ask what the war was for, if the enemy's language is still taught in Zille.",
                $"{Over} && {PwHolding} && {WarFlags.X(EnactedVar(LoyaltyOathKey), false)}",
                $"{Authority} -= 1;\nRiziaDLC.Country_PublicOpinion -= 1;\nRiziaDLC.LeaningValue_Democratic += 1;\n" + Std(),
                new[] { LowAuthority(0) },
                new[] { 0, -1, 1, 0, -1, -1, 0, 0, 1, 1, 0, 0, -1 },
                PwWehzekSchools,
                Open: () => Lib || Part,
                Leverage: () => 1,
                Rows: new[] { (PerceptionRows, WarFlags.X(EnactedVar(WehzekSchoolsKey)), "RiziaDLC.Country_GlobalPerception += 1;") }),

            new(ReleasePrisonersKey, "Order", OrderPath, "Release the Wehzek Prisoners of War",
                "-1 Authority\nEnds the Prisoner of War Camps",
                "The Wehzek soldiers still held in Rizian camps since the war are released and taken under Alliance of Nations escort " +
                "to the border, officers and men alike, whatever Wraclawitz has or has not yet paid for them.\n\n" +
                "The camps will close and their guards go home, and the Kingdom will be thanked in Konstantium. Rizia gives up the " +
                "last hostage it held over Wehlen, and the families of our own dead will ask why Smolak's men go home first.",
                Over,
                $"{Authority} -= 1;\nRiziaDLC.Country_PublicOpinion -= 1;\n" + Std(),
                new[] { LowAuthority(0) },
                new[] { 0, -1, 1, 1, -1, -1, 0, 0, 1, 1, 1, 0, 0 },
                PwReleasePrisoners,
                Open: () => PwCampsOpen,
                Rows: new[] { (PerceptionRows, WarFlags.X(EnactedVar(ReleasePrisonersKey)), "RiziaDLC.Country_GlobalPerception += 1;") }),

            new(RansomSoldiersKey, "Order", OrderPath, "Ransom Our Soldiers",
                "-1 Authority\n-3 Budget",
                "The Crown pays Wraclawitz for the release of the Rizian soldiers taken prisoner in Zille, who have waited in Wehzek " +
                "camps since the guns fell silent. The money goes to the Wehzek treasury through Alliance of Nations intermediaries.\n\n" +
                "Mothers in Brenas and Montaklar will see their sons before winter, and the army will remember that the Crown did not " +
                "abandon them. President Smolak will be paid for his victory a second time, and will make sure the world knows it.",
                $"{Over} && {LateState.VarZilleLost} == true",
                $"{Authority} -= 1;\n{Budget} -= 3;\nRiziaDLC.Country_PublicOpinion += 2;\n" + Std(),
                new[] { LowAuthority(0), LowBudget(2) },
                new[] { 0, 1, 0, 1, 1, 1, 0, 0, 1, 1, -1, 0, 0 },
                PwRansomSoldiers,
                Open: () => Lost && TalksDone && Variables.GetString(LateT8.VarPrisoners) != "released" &&
                            !(Variables.GetBool(ZilleTreaty.VarSigned) && Variables.GetBool(ZilleTreaty.Term("Pow")))),

            new(CourtMartialKey, "Order", OrderPath, "Court-Martial of the Zille Commanders",
                "+1 Authority\nEnds the Defeat in Zille Penalty",
                "The generals who commanded the failed operations in Zille are relieved of their commands and brought before a " +
                "court-martial in Porte Drazon, charged with negligence in the face of the enemy.\n\n" +
                "The public will have its culprits, and the Crown will be seen to demand accountability. House Azaro will take the " +
                "trial of its officers as an insult it does not forgive, and the army will remember who was blamed for a war the King " +
                "declared.",
                $"{Over} && ZilleWar.War_Zille_Liberated == false && {WarFlags.X(EnactedVar(InquiryKey), false)} && RiziaDLCSetup.CurrentTurn <= 9",
                $"{Authority} += 1;\nRiziaDLC.Country_PublicOpinion += 2;\n" + Std(),
                Array.Empty<(string, string)>(),
                new[] { 0, 1, 0, 0, -1, -1, 1, 1, 0, 0, 0, 0, 1 },
                PwCourtMartial,
                Open: () => PwDefeatPenalty,
                Rows: new[] { (ProjectionRows, WarFlags.X(EnactedVar(CourtMartialKey)), "RiziaDLC.Country_Military_PowerProjection -= 1;") }),

            new(InquiryKey, "Order", OrderPath, "Royal Commission of Inquiry into the Zille Campaign",
                "-2 Authority",
                "A royal commission of judges, retired officers and members of the House of Delegates is appointed to examine the " +
                "conduct of the Zille campaign, from the declaration of war to the last day of fighting, and to report " +
                "publicly to the Crown.\n\n" +
                "The King accepts his share of the blame before the commission has written a word, and the army is spared a witch " +
                "hunt. The report will make painful reading, and the lessons it draws will serve the army in the wars still to come.",
                $"{Over} && ZilleWar.War_Zille_Liberated == false && {WarFlags.X(EnactedVar(CourtMartialKey), false)} && RiziaDLCSetup.CurrentTurn <= 9",
                $"{Authority} -= 2;\nRiziaDLC.Country_PublicOpinion -= 1;\nRiziaDLC.LeaningValue_Democratic += 1;\n" + Std(),
                new[] { LowAuthority(1) },
                new[] { 0, 0, 1, 1, 1, 0, 0, -1, 1, 1, 1, 0, -1 },
                PwInquiry,
                Open: () => PwFailedCampaign,
                Rows: new[]
                {
                    (PerceptionRows, WarFlags.X(EnactedVar(InquiryKey)), "RiziaDLC.Country_GlobalPerception += 1;"),
                    (ProjectionRows, WarFlags.X(EnactedVar(InquiryKey)), "RiziaDLC.Country_Military_PowerProjection += 1;"),
                }),

            new(SuspendReparationsKey, "Economy", EconomyPath, "Suspend Reparation Payments to Wehlen",
                "-1 Authority\nEnds the Reparations to Wehlen\n-2 Global Perception While in Force",
                "The Crown suspends the installments it agreed to pay Wraclawitz under the Terms of Wraclawitz, on the ground that a " +
                "treaty signed under the guns of a victorious army does not bind a free kingdom.\n\n" +
                "Brenas will cheer and the treasury will breathe again. In Konstantium and Thornbourgh the decree will be read as a " +
                "broken word, and President Smolak will be glad to remind the world of it at every session of the Alliance.",
                $"{Over} && {LateState.VarZilleLost} == true && {WorldModifiers.WehlenReparations} <= -1",
                $"{Authority} -= 1;\nRiziaDLC.Country_PublicOpinion += 1;\n" +
                "RiziaDLC.Diplomacy_Rumburg_NegotiatingPower -= 1;\nRiziaDLC.Diplomacy_Morella_NegotiatingPower -= 1;\n" + Std(),
                new[] { LowAuthority(0) },
                new[] { 1, 1, 0, 0, 1, 1, 1, 1, -1, -1, 0, -1, 1 },
                PwSuspendReparations,
                Open: () => Lost,
                Rows: new[] { (PerceptionRows, WarFlags.X(EnactedVar(SuspendReparationsKey)), "RiziaDLC.Country_GlobalPerception -= 2;") }),

            new(RepayRumburgKey, "Economy", EconomyPath, "Repay the Rumburgian War Credits Early",
                "-4 Budget\nEnds the Rumburgian Credit Repayments",
                "The Royal Treasury repays in one sum what remains of the war credits Queen Beatrice's government extended to Rizia " +
                "during the Zille campaign, years ahead of schedule.\n\n" +
                "Thornbourgh will be pleased, and it will be harder for anyone there to speak of Rizia as a client. The money will be " +
                "missed at home, where it could have rebuilt a harbor or paid a pension.",
                $"{Over} && {WorldModifiers.RumburgRepayment} <= -1",
                $"{Budget} -= 4;\nRiziaDLC.Diplomacy_Rumburg_NegotiatingPower += 1;\n" + Std(),
                new[] { LowBudget(3) },
                new[] { 1, 0, 0, 0, 0, 0, 1, 1, 1, 0, -1, 0, 0 },
                PwRepayRumburg,
                Open: () => Variables.GetInt(WorldModifiers.RumburgRepayment + "_Turns") >= 2),

            new(SettleLespiaKey, "Economy", EconomyPath, "Settle Lespia's Accounts",
                "-1 Authority\n-2 Energy Per Turn for 3 Turns",
                "To close the quarrel of the war years, Rizia offers LesPower Aureus gas at a discount for three years and sends a " +
                "delegation to Perla with the King's personal regrets for promises that were not kept.\n\n" +
                "Lespia's trade, and perhaps its friendship, will return, and Prime Minister Alvarez may think twice before arming " +
                "Rizia's enemies again. Those who know who planned the bombing in Zille will ask why the Crown is paying Perla, and not " +
                "the other way round.",
                // the settlement is paid in Aureus gas: only when Rizia has some (the field bought and kept, or the Turn 6 deal flowing)
                $"{Over} && {SupplyWar.VarLespiaGrievance} == true && ({SupplyWar.Extractions} == true || " +
                $"({SupplyWar.GasFieldBuy} == true && {SupplyWar.GasFieldBuyCancelled} == false))",
                $"{Authority} -= 1;\nRiziaDLC.Diplomacy_Lespia_NegotiatingPower += 2;\n" + Std(),
                new[] { LowAuthority(0), ("Insufficient energy to enact decree", "RiziaDLC.Resources_Energy <= 1") },
                new[] { 0, 0, -1, 0, -1, -1, 0, -1, 1, 0, -1, 1, 1 },
                PwSettleLespia),

            new(SouthernTradeKey, "Economy", EconomyPath, "Redirect Trade Through the South",
                "-2 Authority\n-1 Budget\n+1 Budget Per Turn While the Embargo Lasts",
                "Rizian trading houses are encouraged, with royal guarantees and cheaper port fees, to send the cargoes Valgsland and " +
                "its partners no longer take through Derdian and Morellan ports and on to the markets of the south.\n\n" +
                "The embargo will cost the Kingdom less for as long as it lasts, and Derdia and Morella will profit from the traffic. " +
                "The trade will be slower and dearer than the old routes, and Contana will see in it one more sign that Rizia has " +
                "chosen its camp.",
                Declared,
                $"{Authority} -= 2;\n{Budget} -= 1;\nRiziaDLC.Diplomacy_Derdia_NegotiatingPower += 1;\n" +
                "RiziaDLC.Diplomacy_Morella_NegotiatingPower += 1;\nRiziaDLC.LeaningValue_ProBusiness += 1;\n" + Std(),
                new[] { LowAuthority(1), LowBudget(0) },
                new[] { 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 1, 1 },
                PwSouthernTrade,
                Open: () => PwEmbargo),
        });
    }

    // ------------------------------------------------------------------ once-only checks after the war

    /// <summary>The rebuilt harbor opens two turns after the decree.</summary>
    private static void HarborCompletion()
    {
        if (!PwHarborDone || Variables.GetBool(HarborDoneVar))
        {
            return;
        }

        Variables.Set(HarborDoneVar, true);
        NewsWire.Batch(() =>
        {
            News(RebuildHarborKey + "_Done", "RH", "The Harbor of Zille Reopens", NewsWire.P(
                "Harbor bells rang out over cheering dockers yesterday morning as the first merchant vessel since the war made " +
                "fast along Zille's rebuilt quays. Brand-new cranes tower over stacked warehouses, and the old fish market has " +
                "a sound roof overhead once more.",
                "\"The sea has always kept Zille alive,\" the harbor master told the Royal Herald. \"At last we earn our bread " +
                "from it again, under the Rizian flag.\""));
            News(RebuildHarborKey + "_Done", "G", "Zille Harbor Back in Business", NewsWire.P(
                "ZILLE - Merchant ships are calling at Zille once more, after the Rizian Crown bankrolled the rebuilding of a " +
                "port left in ruins by the war with Wehlen.",
                "Shipping agents in Monqiz already reckon a share of the northern trade will shift to Zille inside a year. Wraclawitz " +
                "has offered no comment."));
        });
    }

    // ------------------------------------------------------------------ what each decree does beyond its vanilla script

    private static void PwCivilAdmin()
    {
        bool legion = Enacted(ZilleanLegionKey);
        if (legion)
        {
            PwAdd("RiziaDLC.Country_PublicOpinion", 1);
        }

        NewsWire.Batch(() =>
        {
            News(CivilAdminKey, "RH", "A Royal Commissioner for Zille", NewsWire.P(
                "By His Majesty's decree, the army officers who governed Zille city since the fighting stopped turned over its " +
                "town hall, courts and police to a royal commissioner yesterday. With the curfew lifted, the city council convenes " +
                "next week for its first sitting since the war.",
                legion
                    ? "Veterans of the Zillean Legion will fill the ranks of the new city police, keeping peace on the very streets " +
                      "they fought to take. \"They are Zille's own, and they are the King's men,\" the commissioner declared."
                    : "\"Soldiers fought to win this city,\" the commissioner told the crowd gathered outside the town hall. \"Now " +
                      "Zille's own citizens will govern it under the Crown.\""));
            if (!FreePressRevoked)
            {
                News(CivilAdminKey, "V", "The Curfew Lifts", NewsWire.P(
                    "For the first time since the shooting stopped, harbor district cafes kept serving past nine last night, and " +
                    "a citizen could walk home without producing papers.",
                    Front.Wehzek.Count == 0
                        // the treaty's Auremina term handed over the last Wehzek city
                        ? "Taken by arms and made whole by treaty, Zille is one again, and the families chased out by the fighting " +
                          "are returning to a city run by clerks rather than colonels."
                        : $"Zille is still sliced in two by {(BorderSigned ? "the new border" : "the armistice line")}, leaving " +
                          $"families on the far side no closer than yesterday. Still, a city run by clerks instead of colonels " +
                          $"is a fairer place to wait for them."));
            }
        });
    }

    private static void PwRebuildHarbor() => NewsWire.Batch(() =>
    {
        News(RebuildHarborKey, "RH", "Work Begins on the Harbor of Zille", NewsWire.P(
            "Royal Navy engineers went to work on Zille's harbor mouth yesterday, hauling out wartime wrecks to launch His Majesty's " +
            "rebuilding of the port's quays, cranes and warehouses.",
            "Her Majesty the Queen Mother, who spent her girlhood just streets from the old fish market, has asked to inspect " +
            "its restoration plans personally."));
    });

    private static void PwLoyaltyOath()
    {
        bool lib = Lib;
        NewsWire.Batch(() =>
        {
            News(LoyaltyOathKey, "RH", "Zille's Officials Swear Allegiance", NewsWire.P(
                "Teachers, judges, clerks and policemen lined up at the town halls of Zille yesterday to swear allegiance to the " +
                "Crown of Rizia. Under a royal decree, every official who served the Wehzek administration has until the end of the " +
                "month to take the oath.",
                "\"Anyone who hopes to serve Zille owes it his loyalty first,\" a palace spokesman declared. Across Brenas, citizens " +
                "hung flags from their windows."));
            News(LoyaltyOathKey, "G", "Wehzek Officials Leave Zille Rather Than Swear", NewsWire.P(
                lib
                    ? "NANTA, RIZIA - Crowded queues backed up at the Nanta ferry this week as Wehzek officials and their families " +
                      "packed up and left Zille rather than swear the Rizian Crown's loyalty oath."
                    : $"ZILLE - Crowded queues backed up at the crossings along {(BorderSigned ? "the new border" : "the armistice line")} " +
                      $"this week as Wehzek officials and their families packed up and left Zille city rather than swear the Rizian " +
                      $"Crown's loyalty oath.",
                "The exodus took schoolteachers, two city-court judges and most of the harbor police with it. Wraclawitz radio " +
                "branded the oath \"an expulsion by other means.\""));
        });
    }

    private static void PwWehzekSchools() => NewsWire.Batch(() =>
    {
        if (!FreePressRevoked)
        {
            News(WehzekSchoolsKey, "V", "Two Languages in Zille", NewsWire.P(
                "Wehzek children walked back into Zille's classrooms this week under a royal decree promising them lessons in " +
                "their mother tongue, bilingual courts and dual-language street signs wherever Wehzeks live.",
                "Nobody cheers a decree like this from a balcony. Still, it might buy something rarer: neighbors who stop glancing " +
                "north."));
        }

        News(WehzekSchoolsKey, "G", "Rizia Guarantees Wehzek Schools in Zille", NewsWire.P(
            "PORTE DRAZON, RIZIA - A royal decree guaranteeing Wehzek-language schools and bilingual courts in Zille has drawn " +
            "prompt approval from Alliance of Nations observers in the province.",
            "Wehzek state radio sneered at the measure as \"crumbs from an occupier's table.\" Envoys in Konstantium took a kinder " +
            "view."));
    });

    private static void PwReleasePrisoners()
    {
        if (Variables.GetString(LateT8.VarPrisoners) == "ransomed")
        {
            Variables.Set(PrisonersRansomedVar, true);
        }

        Variables.Set(LateT8.VarPrisoners, "released");
        NewsWire.Batch(() =>
        {
            News(ReleasePrisonersKey, "G", "Wehzek Prisoners of War Go Home", NewsWire.P(
                "ZILLE - Under Alliance of Nations escort, columns of Wehzek prisoners of war marched north this week, freed by " +
                "the Rizian Crown with no conditions attached.",
                "Families crowded Wraclawitz railway station holding flowers. President Smolak's office thanked the Alliance and " +
                "pointedly left Rizia out."));
            News(ReleasePrisonersKey, "RH", "The Camps Are Closed", NewsWire.P(
                "By His Majesty's command, the Wehzek soldiers held in Rizian camps since the war are going home, and the compounds " +
                "are shutting down for good.",
                "\"Rizia need not fear worn-out men who only want their own beds,\" a palace spokesman remarked."));
        });
    }

    private static void PwRansomSoldiers() => NewsWire.Batch(() =>
    {
        News(RansomSoldiersKey, "RH", "Our Soldiers Come Home", NewsWire.P(
            "The first trains bringing Rizian troops back from Wehzek prison camps pulled into Sallabes yesterday, their release " +
            "secured by Crown funds routed through Alliance of Nations intermediaries.",
            "Mothers from Brenas and Montaklar had crowded the platform since daybreak. \"The King did not leave our boys behind,\" " +
            "one told the Royal Herald. \"That is all I have to say.\""));
        News(RansomSoldiersKey, "G", "Rizia Pays for Its Prisoners", NewsWire.P(
            "WRACLAWITZ, WEHLEN - Rizian troops taken prisoner in Zille have been freed by Wehlen after Porte Drazon paid an undisclosed " +
            "sum through Alliance of Nations intermediaries.",
            "\"Rizia managed to pay for its war twice,\" President Wiktor Smolak jeered at a Wraclawitz rally. \"First in Zille, " +
            "and now right here at the cashier's window.\""));
    });

    private static void PwCourtMartial() => NewsWire.Batch(() =>
    {
        News(CourtMartialKey, "RH", "Zille Commanders to Face Court-Martial", NewsWire.P(
            "Stripped of their posts yesterday, the generals who presided over the failed operations in Zille now face a court-martial " +
            "in Porte Drazon on charges of negligence before the enemy.",
            "\"The Crown demanded victory and received excuses instead,\" a palace spokesman snapped. \"The men to blame will " +
            "answer in full.\""));
        if (!FreePressRevoked)
        {
            News(CourtMartialKey, "V", "Who Sent Them?", NewsWire.P(
                "Yesterday's court-martial order hauls a handful of generals into the dock over the Zille debacle. A few of them " +
                "probably earned their seats.",
                AnDeclaration.Route(
                    "Yet no general stood in Konstantium and signed the declaration of war. The Voice of Rizia can only note that ",
                    "Yet no general stood on the palace balcony and read out the declaration of war. The Voice of Rizia can only note that ") +
                "the dock in Porte Drazon was built too narrow for everyone who belongs there."));
        }
    });

    private static void PwInquiry()
    {
        if (WorldSystems.PalesWar && !Variables.GetBool("RiziaDLC.War_Pales_Won") && !Variables.GetBool("RiziaDLC.War_Pales_Loss"))
        {
            PwAdd("RiziaDLC.War_Pales_RizianWarSupport", 1);
        }

        NewsWire.Batch(() =>
        {
            News(InquiryKey, "RH", "Royal Commission to Examine the Zille Campaign", NewsWire.P(
                "His Majesty has seated a royal commission of judges, retired officers and Delegates to scrutinize the Zille campaign, " +
                AnDeclaration.Route("from the declaration in Konstantium through the final day of fighting.",
                    "from the declaration on the palace balcony through the final day of fighting."),
                "\"His Majesty shoulders his own share of the blame,\" a palace spokesman stated. \"The commission will uncover " +
                "the rest.\""));
            if (!FreePressRevoked)
            {
                News(InquiryKey, "V", "The King Takes His Share", NewsWire.P(
                    "Crowns seldom own up to a blunder. This week ours actually did, seating an inquiry that must publish its " +
                    "findings in the open instead of burying them with the General Staff.",
                    "Its pages will sting. The Voice of Rizia hopes they are read all the same, both by the soldiers who came " +
                    "home from Zille and by whoever draws up the next war."));
            }
        });
    }

    private static void PwSuspendReparations()
    {
        Variables.Set(WorldModifiers.WehlenReparations, 0);
        Variables.Set(WorldModifiers.WehlenReparations + "_Turns", 0);
        NewsWire.Batch(() =>
        {
            News(SuspendReparationsKey, "RH", "Not Another Guilder for Wraclawitz", NewsWire.P(
                "By royal decree, the Crown has halted the installments promised to Wehlen under the Terms of Wraclawitz. \"A " +
                "treaty extorted under the guns of an occupying army holds no claim over a free kingdom,\" a palace spokesman " +
                "declared.",
                "Across Brenas, cheering crowds thronged outside the town halls."));
            News(SuspendReparationsKey, "G", "Rizia Stops Paying Wehlen", NewsWire.P(
                "WRACLAWITZ, WEHLEN - Rizia has stopped paying the reparations it agreed to under the Terms of Wraclawitz. Wehzek " +
                "state radio called the decree \"the act of a debtor who signs his name and then denies it.\"",
                "Envoys in Konstantium warned the move will leave Rizia short of friends at the Alliance. In Thornbourgh and Cavette, " +
                "governments holding Rizian debts of their own are said to be studying the decree line by line."));
        });
    }

    private static void PwRepayRumburg()
    {
        Variables.Set(WorldModifiers.RumburgRepayment, 0);
        Variables.Set(WorldModifiers.RumburgRepayment + "_Turns", 0);
        NewsWire.Batch(() =>
        {
            News(RepayRumburgKey, "RH", "Rizia Pays Its Debts", NewsWire.P(
                "Years ahead of schedule, the Royal Treasury has cleared in one single payment everything left on the war credits " +
                "Queen Beatrice's government extended during the Zille campaign.",
                "\"Rizia remembers its friends with gratitude,\" a palace spokesman said. \"It simply prefers not to live on their " +
                "ledger.\""));
            News(RepayRumburgKey, "G", "Rizia Clears Its Rumburgian Debt Early", NewsWire.P(
                "THORNBOURGH, RUMBURG - Rumburg's treasury confirmed this week that Rizia has paid off its wartime credits in " +
                "full.",
                "Analysts in Thornbourgh noted that settling early leaves Porte Drazon bearing one fewer obligation to its powerful " +
                "neighbor, and strips a useful lever from Queen Beatrice's court."));
        });
    }

    private static void PwSettleLespia()
    {
        // Lespia's support for Pales is decided in the Turn 6 briefing (PalesIncidentPress); a settlement after it cuts it back
        if (Variables.GetInt("RiziaDLC.War_Pales_LespianSupport") > 0 && !Variables.GetBool("RiziaDLC.War_Pales_Won") &&
            !Variables.GetBool("RiziaDLC.War_Pales_Loss"))
        {
            PwAdd("RiziaDLC.War_Pales_LespianSupport", -1);
        }

        NewsWire.Batch(() =>
        {
            News(SettleLespiaKey, "G", "Lespia Accepts Rizian Gas Settlement", NewsWire.P(
                "PERLA, LESPIA - Prime Minister Patricio Alvarez has signed off on three years of cut-rate Aureus gas for LesPower, " +
                "putting to rest a quarrel with Rizia dating back to the Zille war.",
                "\"Lespia never forgets who honors their word,\" Alvarez told reporters. \"Nor do we forget who knows how to settle " +
                "up.\""));
            if (WorldSystems.LespiaExposed && !FreePressRevoked)
            {
                News(SettleLespiaKey, "V", "Paying Perla", NewsWire.P(
                    "For the next three years the Crown will sell gas to Lespia at a loss, wrapped in the King's personal apologies " +
                    "for broken promises.",
                    "An officer out of the Lespian consulate orchestrated the Friendship Day bombing in Zille. Perhaps the Palace " +
                    "can tell us who will mail regrets to the families of its victims."));
            }
        });
    }

    private static void PwSouthernTrade() => NewsWire.Batch(() =>
    {
        News(SouthernTradeKey, "RH", "New Routes for Rizian Trade", NewsWire.P(
            "Backed by Crown guarantees and reduced port fees under a royal decree, Rizian trading houses have begun steering " +
            "cargoes pinched by the Valgish embargo south through Derdian and Morellan ports.",
            "\"Let Valgsland bolt its gates,\" a palace spokesman remarked. \"Plenty of other harbors stand open.\""));
        News(SouthernTradeKey, "G", "Rizian Trade Turns South", NewsWire.P(
            "PORTE DRAZON, RIZIA - Derdian and Morellan ports are reporting a brisk surge in Rizian freight this month as merchants " +
            "work around the embargo laid down by Valgsland and its partners.",
            "Shipping agents caution that the southern detour tacks extra days and expenses onto every run. Chancellor Hegel of " +
            "Valgsland was unmoved. \"A thief always finds a back door,\" he said. \"The embargo holds until Rizia makes its peace " +
            "with Wehlen, and not a day sooner.\""));
    });
}
