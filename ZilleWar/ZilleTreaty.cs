using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.VanillaData;
using Il2Cpp;
using static ZilleWar.Talk;


namespace ZilleWar;

/// <summary>
/// The peace treaty with Wehlen (the turn after the war ends, late in it; replaces vanilla's airship talks). Every outcome
/// ends at the negotiating table, built on vanilla's own negotiation panel: the paged decisions panel that the Turn 5 Wehlen
/// talks use for the Zille Agreement amendment, with a Negotiation Leverage bar and pages of terms.
/// - Victory (the Treaty of Kreleck): Rizia starts with leverage and spends it forcing terms on Wehlen: renunciation of Zille,
///   war reparations, the Auremina gold, oil, a disarmed strait. The big demands come in grades (an indemnity, partial or full
///   reparations; half or all of the gold; discounted, free-for-a-time or half-price oil; a strait closed for ten years or for
///   good), and Smolak's requests (Ricardus, a transit corridor, a consulate, the Wehzeks of Zille) earn leverage back. The
///   opening is the situational opening (11, give or take a point) doubled: 22, enough to force the hardest grade of every
///   big demand (20) with a point or two to spare for a decree that costs leverage, but not the concessions on top of them
///   (13 more) without pressing Smolak at the table, granting his requests or threatening him.
///   Leverage can be raised at the table first: reminding Smolak who
///   won, the Lespian consulate files, or threats: a landing on the Wehzek coast, Derdian missiles over Wraclawitz, and, with
///   Rumburg's nerve agent in the warheads, worse.
/// - Armistice (the Mave Nortus Treaty): Rizia starts at nothing. The line can become a border, Auremina can be bought back, but
///   only by granting what Wehlen asks for.
/// - Defeat (the Terms of Wraclawitz): Rizia starts in debt and must satisfy Wehlen's demands (recognition, reparations, the
///   Queen Mother's house, Ricardus) before Smolak will let it keep anything (Mave Nortus, its prisoners).
/// Smolak signs a draft that leaves the leverage at zero or above. Below zero he refuses; the King can strike out his own
/// demands until Smolak can live with the rest, raise the stakes with a threat he hasn't made yet, or walk away without a treaty.
/// A treaty that settles Zille (renounced, border, recognized) makes peace: Wehlen is Unfriendly instead of Hostile, and the
/// Valgslandian and CSP embargo ends.
/// </summary>
internal static class ZilleTreaty
{
    public const string Conv = "ZilleWar/Late/Treaty";
    public const string VarLeverage = "ZilleWar.Treaty_Leverage";
    /// <summary>The leverage when the draft panel opened: the panel's own bar arithmetic is not trusted (vanilla's panel lets
    /// the bar and its variable drift apart), so the leverage is recounted from it and the terms chosen once the panel closes.</summary>
    private const string VarLeverageAtDraft = "ZilleWar.Treaty_LeverageAtDraft";
    public const string VarSigned = "ZilleWar.Treaty_Signed";
    /// <summary>"renounced" | "border" | "accord" | "recognized" | "terms" | "none"</summary>
    public const string VarKind = "ZilleWar.Treaty_Kind";
    /// <summary>The treaty settles Zille: Wehlen at peace with Rizia (Unfriendly), embargo over.</summary>
    public const string VarPeace = "ZilleWar.Treaty_Peace";
    /// <summary>"" | "invasion" | "missiles" | "gas"</summary>
    public const string VarThreat = "ZilleWar.Treaty_Threat";
    public const string VarTrimmed = "ZilleWar.Treaty_Trimmed";
    private const string VarMapApplied = "ZilleWar.Treaty_MapApplied";
    private const string VarAskedWon = "ZilleWar.Treaty_AskedWon";
    private const string VarAskedFiles = "ZilleWar.Treaty_AskedFiles";
    private const string VarRefused = "ZilleWar.Treaty_Refused";
    private const string VarNewsDone = "ZilleWar.Treaty_NewsDone";
    /// <summary>Bools for the perception rows: a threat of Derdian missiles or a landing (-1), of nerve agent (-3). Set by the
    /// threat scripts and kept in step with <see cref="VarThreat"/>; read by vanilla's global perception recompute.</summary>
    private const string VarThreatArmed = "ZilleWar.Treaty_ThreatArmed";
    private const string VarThreatGas = "ZilleWar.Treaty_ThreatGas";
    /// <summary>Smolak laughed off a landing while the army is in Pales: the empty threat is not offered again.</summary>
    private const string VarThreatMocked = "ZilleWar.Treaty_ThreatMocked";
    /// <summary>The King kept Ricardus although he promised him on the telephone (Smolak's full ceasefire terms).</summary>
    private const string VarRicoKept = "ZilleWar.Treaty_RicoKept";
    /// <summary>The King showed Smolak the consulate file after buying Alvarez's silence over Ramiro.</summary>
    public const string VarRamiroShown = "ZilleWar.Treaty_RamiroShown";
    /// <summary>The Zille cities Rizian troops left when Rizia recognized Wehzek Zille ("Auremina;Nanta").</summary>
    public const string VarWithdrawn = "ZilleWar.Treaty_Withdrawn";
    private const string VarWithdrawDone = "ZilleWar.Treaty_WithdrawDone";
    public const string ModReparations = "ZilleWar.Mod_TreatyReparations";
    public const string ModOil = "ZilleWar.Mod_TreatyOil";
    public const string ModStrait = "ZilleWar.Mod_TreatyStrait";
    public const string ModTrade = "ZilleWar.Mod_TreatyTrade";
    /// <summary>The power projection the Treaty of Kreleck adds (WorldModifiers' rows), kept so military upkeep can leave it out.</summary>
    public const string VarPowerProjection = "ZilleWar.Treaty_PowerProjection";

    private const string Narr = Narrator;
    private const string Smolak = "Wiktor Smolak (R)";
    private const string Laurento = "Laurento Esquibel";

    private const string PanelLib = "Panel_ZilleWar_TreatyKreleck";
    private const string PanelPart = "Panel_ZilleWar_TreatyMaveNortus";
    private const string PanelLost = "Panel_ZilleWar_TreatyWraclawitz";

    public static string Term(string key) => $"ZilleWar.Treaty_T_{key}";

    private static string Is(string v) => $"Variable[\"{v}\"] == true";
    private static string Not(string v) => $"Variable[\"{v}\"] ~= true";
    private static string Lev => V(VarLeverage);
    private static string AddLev(int n) => $"{Lev} = ({Lev} or 0) + ({n}); ";

    // vanilla state
    private const string Missiles = "Variable[\"RiziaDLC.Resources_Military_DerdianMissiles\"] == true";
    private const string NerveGas = "Variable[\"RiziaDLC.Resources_Military_RumburgianNerveGas\"] == true";
    private const string PalesBusy = "(Variable[\"RiziaDLC.Pales_War\"] == true and Variable[\"RiziaDLC.War_Pales_Won\"] ~= true)";
    private const string RicoHeld = "Variable[\"RiziaDLC.Rico_Arrested\"] == true and Variable[\"RiziaDLC.Rico_Extradited\"] ~= true";
    private const string BludishBan = "RiziaDLC.Situation_Order_Wehlen_Terrorism_BludishBan";
    private const string WehzekRights = "RiziaDLC.Situation_Law_WehlenRights_Full";
    private const string Budget = "RiziaDLC.Resources_Budget";
    private const string Authority = "RiziaDLC.Resources_Authority";
    private const string Opinion = "RiziaDLC.Country_PublicOpinion";
    // The files are in hand: found and not burned, not already public (Smolak knows), or the security brief produced the evidence.
    private static readonly string Files =
        "(Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement\"] ~= true and Variable[\"ZilleWar.Ramiro_Choice\"] ~= \"publish\" and " +
        "((Variable[\"ZilleWar.Ramiro_Found\"] == true and Variable[\"ZilleWar.Ramiro_Choice\"] ~= \"bury\") or " +
        "Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement\"] == true))";

    private static readonly string Lib = LK.Lib;
    private static readonly string Part = LK.Part;
    private static readonly string Lost = LK.Lost;
    private static readonly string Cease = LK.Ceasefire;
    // The ceasefire was Smolak's, offered on the telephone and accepted on his terms (SupplyVoices), not sought by the King.
    private static readonly string SmolakCease =
        $"({V(SupplyWar.VarCeasefireTerms)} == \"full\" or {V(SupplyWar.VarCeasefireTerms)} == \"reduced\" or {V(SupplyWar.VarCeasefireTerms)} == \"rights\")";
    private static readonly string KingCease = $"{Cease} and not {SmolakCease}";
    // Ricardus, promised to Smolak with his full ceasefire terms, still held in Rizia.
    private static readonly string RicoPromised =
        $"{V(SupplyWar.VarCeasefireTerms)} == \"full\" and Variable[\"RiziaDLC.Diplomacy_Wehlen_PromiseRicoExtradition\"] == true and {RicoHeld}";
    // The King bought Alvarez's silence over Ramiro on the telephone (the strait for nothing, or compensation).
    private const string RamiroHushed =
        "(Variable[\"ZilleWar.Ramiro_ConfrontOutcome\"] == \"free\" or Variable[\"ZilleWar.Ramiro_ConfrontOutcome\"] == \"compensated\")";
    private const string AnyCityHeldX =
        "(ZilleWar.War_Objective_Captured_Auremina == true || ZilleWar.War_Objective_Captured_Isor == true || ZilleWar.War_Objective_Captured_Nanta == true)";
    private const string NoCityHeldX =
        "ZilleWar.War_Objective_Captured_Auremina == false && ZilleWar.War_Objective_Captured_Isor == false && ZilleWar.War_Objective_Captured_Nanta == false";
    private const string RicoOpen = "RiziaDLC.Rico_Arrested == true && RiziaDLC.Rico_Extradited == false && ZilleWar.Treaty_RicoKept == false";

    // ------------------------------------------------------------------ the panels

    private sealed record Opt(string Key, string Title, int Lev, string Condition = null);

    private sealed record PageSpec(string Key, string Title, string Subtitle, int Min, int Max, Opt[] Options);

    /// <summary><paramref name="Bar"/>: the leverage bar's reach either side of zero.</summary>
    private sealed record PanelSpec(string Name, string Title, string Description, PageSpec[] Pages, int Bar = 15);

    private static readonly PanelSpec[] Panels =
    {
        new(PanelLib, "The Treaty of Kreleck",
            "Wehlen comes to this table beaten, and Rizia holds the strongest hand it has held in a century. Strong, not endless: " +
            "every demand spends leverage, every favor granted to Smolak buys some back. Push the balance below zero, and he puts " +
            "down his pen. A dictated peace raises the Kingdom's standing on its own [+10 Power Projection].",
            new PageSpec[]
            {
                new("LibZille", "Zille", "How finally Wehlen gives up Zille.", 1, 1, new Opt[]
                {
                    new("Renounce", "Wehlen renounces every claim to Zille, now and forever [+2 Power Projection]", -3),
                    new("Strait", "Wehlen recognizes the border at the Strait of Kreleck and says nothing more", -1),
                }),
                new("LibRep", "War Reparations", "The bill Wehlen pays for the war its grip on Zille provoked.", 1, 1, new Opt[]
                {
                    new("RepNone", "No reparations", 0),
                    new("RepLump", "An indemnity of nine billion guilders, paid the day the treaty is signed [+3 Budget]", -1),
                    new("Rep1", "Partial reparations: ten billion guilders over five years [+1 Budget Per Turn]", -2),
                    new("Rep2", "Full reparations: thirty billion guilders, the whole cost of the war, over five years [+3 Budget Per Turn]", -5),
                }),
                new("LibGold", "The Auremina Gold", "The gold bullion Wehlen's garrison carted north before Auremina fell.", 1, 1, new Opt[]
                {
                    new("GoldNone", "Wehlen keeps the gold", 0),
                    new("GoldShare", "Half the gold is returned, and the rest written off [+2 Budget]", -1),
                    new("Gold", "Every bar of the gold is returned [+4 Budget]", -2),
                }),
                new("LibEnergy", "Oil", "What Wehlen's oilfields owe the kingdom that beat it.", 1, 1, new Opt[]
                {
                    new("EnergyNone", "Rizia buys its oil where it likes", 0),
                    new("Oil", "Wehzek oil sold to Rizia at a discount [+1 Energy Per Turn]", -2),
                    new("OilFree", "Wehzek oil delivered free for a time, as reparations in kind [+3 Energy Per Turn for 3 Turns]", -3),
                    new("OilCoal", "Wehzek oil and coal sold to Rizia at half price for as long as the treaty stands [+2 Energy Per Turn]", -4),
                }),
                new("LibStrait", "The Strait of Kreleck", "Which flags may fly on warships between Nanta and the Wehzek coast.", 1, 1, new Opt[]
                {
                    new("StraitOpen", "Wehzek warships keep their right of passage", 0),
                    new("DemilTerm", "No Wehzek warship in the Strait of Kreleck for ten years [+1 Authority, +1 Power Projection]", -1),
                    new("Demil", "No Wehzek warship in the Strait of Kreleck, ever [+1 Authority, +2 Power Projection]", -3),
                }),
                // Rotsla and Wals: Rizian on the map of 1836 and never ceded in any treaty, yet Wehzek since; a known loose end of
                // vanilla's map (StrategicMap paints them Rizian once returned)
                new("LibIsles", "Rotsla and Wals", "The two isles in the Strait of Kreleck. The map of 1836 shows them Rizian, and no " +
                                                   "treaty ever gave them away.", 1, 1, new Opt[]
                {
                    new("IslesNone", "Wehlen keeps Rotsla and Wals", 0),
                    new("IslesWals", "Wals, the smaller isle, is returned to Rizia", -1),
                    new("Isles", "Rotsla and Wals are returned to Rizia, as the map of 1836 shows them [+1 Authority, +1 Power Projection]", -2),
                }),
                new("LibMore", "Concessions", "Extra concessions to wring from a defeated Wehlen.", 0, -1, new Opt[]
                {
                    new("Assets", "Wehzek state property in Zille passes to the Crown [+2 Budget]", -1),
                    new("Army", "Wehlen's army is held to its peacetime strength for ten years [+2 Power Projection]", -3),
                    new("Fleet", "Wehlen's Kreleck flotilla is surrendered to the Royal Rizian Navy [+2 Power Projection]", -2),
                    new("Market", "Rizian goods enter Wehlen free of tariffs [+1 Budget Per Turn]", -2),
                    new("Towns", "Wehlen pays to rebuild the Rizian towns its guns and raiders damaged [+2 Budget, +1 Public Opinion]", -2),
                    new("Apology", "Wehlen admits the occupation of Zille was unlawful and apologizes to its people [+2 Public Opinion]", -1),
                    new("Map", "Every Wehzek map and schoolbook shows Zille as Rizian [+1 Authority]", -1),
                    new("Commission", "A joint commission marks the sea border through the Kreleck Isles and settles every quarrel along it [+1 Global Perception]", -1),
                }),
                new("LibPow", "Prisoners of War", "Thousands of Wehzek troops sit behind Rizian wire. Smolak wants them back.", 1, 1, new Opt[]
                {
                    new("PowFree", "Every prisoner goes home the day the treaty is signed", 2),
                    new("PowSwap", "Prisoners are exchanged, and every Rizian held in Wehlen comes home first [+1 Public Opinion]", 1),
                    new("PowPaid", "Prisoners go home as the reparations are paid", 0),
                    new("PowRansom", "The officers stay until Wehlen pays for them [+2 Budget]", -1),
                }),
                new("LibAsks", "Wehlen's Requests", "Smolak's personal price. Grant one favor, and the harder terms go down easier.", 0, -1, new Opt[]
                {
                    new("Rico", "Ricardus Toras is handed over to Wraclawitz to answer for Smolak Square", 2, RicoOpen),
                    new("Corridor", "Wehzek ferries land at Nanta, and Wehzek trains run on to Sallabes without customs or search [-1 Authority]", 2),
                    new("Consulate", "Wehlen keeps its consulate in Zille city", 1),
                    new("Ban", "Rizia's border is closed to the Bludish Freedom Front", 1, $"{BludishBan} == false"),
                    new("Villa", "President Smolak's villa in Zille is returned to him", 1),
                }),
                new("LibWehzeks", "The Wehzeks of Zille", "The fate of the Wehzeks staying in a Rizian Zille. Smolak keeps a count " +
                                                          "of every soul.", 0, -1, new Opt[]
                {
                    new("Rights", "Wehzek families in Zille keep their homes and their citizenship", 1),
                    new("Language", "Wehzek is still taught in Zille's schools and heard in its courts", 1),
                    new("Amnesty", "No Wehzek civil servant who ran Zille under the occupation is put on trial [-1 Public Opinion]", 1),
                }),
            }, Bar: 45),
        new(PanelPart, "The Mave Nortus Treaty",
            "Neither army broke the other. Smolak will horse-trade the line across Zille for whatever he can pull from Rizia: " +
            "every Rizian demand spends leverage, every Wehzek request granted wins it back. Leave him in the red, and he walks " +
            "away unsigned.",
            new PageSpec[]
            {
                new("PartLine", "The Line", "The fate of the armistice line cutting through Zille.", 1, 1, new Opt[]
                {
                    new("Border", "The line of contact becomes the border between Rizia and Wehlen", -1),
                    new("Aure", "Wehlen withdraws from Auremina and the gold hills, and the new line becomes the border", -4, "ZilleWar.War_Objective_Captured_Auremina == false"),
                    new("Reserve", "Rizia keeps its claim to all of Zille, and the line stays an armistice line", 0),
                }),
                new("PartDam", "War Damages", "Who foots the bill for the ruins on either side of the line.", 1, 1, new Opt[]
                {
                    new("DamNone", "Neither side pays", 0),
                    new("DamThem", "Wehlen pays for the shelling of Zille city [+1 Budget Per Turn]", -3),
                    new("Towns", "Wehlen pays to rebuild the Rizian towns its guns damaged [+2 Budget, +1 Public Opinion]", -2),
                    new("DamUs", "Rizia rebuilds the Wehzek villages along the line [-2 Budget]", 2),
                }),
                new("PartTrade", "Trade and Passage", "What moves across the line and the strait once the guns cool.", 0, -1, new Opt[]
                {
                    new("Passage", "Rizian ships pass the Strait of Kreleck free of Wehzek tolls [+1 Budget Per Turn]", -2),
                    new("Oil", "Wehzek oil is sold to Rizia again [+1 Energy Per Turn]", -1),
                    new("Coal", "Wehzek coal crosses the strait again, at the old price [+1 Energy Per Turn]", -1),
                    new("Families", "Zilleans may cross the line to visit their families [+1 Public Opinion]", -1),
                    new("MaveBack", "Wehzek troops leave Mave Nortus, the Rizian city behind the line", -2, "ZilleWar.MaveNortus_Occupied == true"),
                    new("Commission", "A joint commission marks the line on the ground, village by village, and settles every quarrel along it [+1 Global Perception]", -1),
                }),
                new("PartPow", "Prisoners of War", "Both armies still hold captives from the final push.", 1, 1, new Opt[]
                {
                    new("Exchange", "All prisoners are exchanged at once", 1),
                    new("Hold", "Rizia holds its prisoners until Wehlen keeps its word", -1),
                }),
                new("PartAsks", "Wehlen's Requests", "Smolak's own wishlist. Every item you concede softens his grip on the rest.", 0, -1, new Opt[]
                {
                    new("Rico", "Ricardus Toras is handed over to Wraclawitz to answer for Smolak Square", 2, RicoOpen),
                    new("Rights", "Wehzeks in Zille city keep their homes and their citizenship", 1),
                    new("Ban", "Rizia's border is closed to the Bludish Freedom Front", 1, $"{BludishBan} == false"),
                    new("Dmz", "No soldier of either side within twenty kilometers of the line [-1 Authority]", 2),
                    new("Consulate", "Wehlen reopens its consulate in Zille city", 1),
                    new("Amnesty", "No Wehzek civil servant who stayed in Zille city is put on trial [-1 Public Opinion]", 1),
                }),
            }),
        new(PanelLost, "The Terms of Wraclawitz",
            "Wehlen won the war, and President Smolak means to collect. Rizia opens this table in the red: only by feeding Wehlen's " +
            "demands can the Crown buy back the terms it cannot survive without. Leave him short of his price, and no ink hits " +
            "the page.",
            new PageSpec[]
            {
                new("LostZille", "Zille", "Wehlen wants its victory sealed in ink.", 1, 1, new Opt[]
                {
                    new("Recognize", "Rizia recognizes Wehzek sovereignty over Zille", 4, NoCityHeldX),
                    new("RecognizeW", "Rizia recognizes Wehzek sovereignty over Zille, and Rizian troops leave the Zille cities they hold", 5, AnyCityHeldX),
                    new("Reserve", "Rizia keeps its claim to Zille", 0),
                }),
                new("LostRep", "Reparations to Wehlen", "Smolak's price for the war Rizia started: nine billion guilders.", 1, 1, new Opt[]
                {
                    new("PayNow", "Nine billion guilders, paid at once [-3 Budget]", 3),
                    new("PayLater", "Paid in installments [-1 Budget Per Turn for 3 Turns]", 2),
                    new("PayNone", "Not one guilder", -1),
                }),
                new("LostOurs", "Rizia's Terms", "What Rizia must salvage from a lost war.", 0, -1, new Opt[]
                {
                    new("Mave", "Wehzek troops leave Mave Nortus", -3, "ZilleWar.MaveNortus_Occupied == true"),
                    new("Pow", "Rizian prisoners of war come home before winter", -1),
                    new("Leave", "Rizian families in Zille may leave with their property [+1 Public Opinion]", -1),
                    new("Oil", "Wehzek oil is sold to Rizia again [+1 Energy Per Turn]", -2),
                }),
                new("LostAsks", "Wehlen's Demands", "Smolak's remaining appetite. Each concession you feed him buys breathing " +
                                                    "room elsewhere.", 0, -1, new Opt[]
                {
                    new("House", "The Queen Mother's old house in Zille goes to Smolak's son", 1),
                    new("Rico", "Ricardus Toras is handed over to Wraclawitz to answer for Smolak Square", 2, RicoOpen),
                    new("Ban", "Rizia's border is closed to the Bludish Freedom Front", 1, $"{BludishBan} == false"),
                    new("Rights", "Every Wehzek living in Rizia has the same rights as a Rizian", 1, $"{WehzekRights} == false"),
                    new("Dmz", "No Rizian gun within twenty kilometers of the border [-1 Authority]", 2),
                }),
            }),
    };

    /// <summary>The order in which the King strikes his own demands when Smolak refuses: dearest first. A struck clause on a
    /// one-choice page (Zille, reparations, the gold, oil, the strait, the line, damages, prisoners) falls back to that page's next
    /// milder clause, and the refund is the difference, so the signed treaty always says something on every such page (a struck
    /// border is an accord, not a border; struck full reparations become partial ones, then an indemnity, then none).</summary>
    private static readonly (string Key, int Refund, string Fallback)[] TrimLib =
        { ("Rep2", 3, "Rep1"), ("Army", 3, null), ("Fleet", 2, null), ("OilCoal", 2, "Oil"), ("Demil", 2, "DemilTerm"), ("Market", 2, null), ("Towns", 2, null),
          ("OilFree", 1, "Oil"), ("Oil", 2, "EnergyNone"), ("Rep1", 1, "RepLump"), ("Apology", 1, null), ("Map", 1, null), ("Commission", 1, null),
          ("PowRansom", 1, "PowPaid"), ("DemilTerm", 1, "StraitOpen"), ("Gold", 1, "GoldShare"), ("GoldShare", 1, "GoldNone"), ("RepLump", 1, "RepNone"),
          ("Assets", 1, null), ("Isles", 1, "IslesWals"), ("IslesWals", 1, "IslesNone"), ("Renounce", 2, "Strait") };
    private static readonly (string Key, int Refund, string Fallback)[] TrimPart =
        { ("Aure", 3, "Border"), ("DamThem", 3, "DamNone"), ("Passage", 2, null), ("Towns", 2, "DamNone"), ("Oil", 1, null), ("Coal", 1, null),
          ("Families", 1, null), ("Commission", 1, null), ("Hold", 2, "Exchange"), ("Border", 1, "Reserve"), ("MaveBack", 2, null) };
    private static readonly (string Key, int Refund, string Fallback)[] TrimLost =
        { ("Mave", 3, null), ("Oil", 2, null), ("Pow", 1, null), ("Leave", 1, null), ("PayNone", 1, null) };

    private static bool _added;

    internal static void ResetAdded() => _added = false;

    public static IEnumerable<string> AllTermVars() =>
        Panels.SelectMany(p => p.Pages).SelectMany(g => g.Options).Select(o => Term(o.Key)).Distinct();

    /// <summary>Adds the three panels, their pages and options to the game's entity lists (after every data reload).</summary>
    public static void Install()
    {
        if (_added || EntityDataManager.PagedDecisionPanelsData == null || EntityDataManager.MultipleChoiceOptionData == null)
        {
            return;
        }

        PagedDecisionPanelData template = null;
        foreach (PagedDecisionPanelData p in EntityDataManager.PagedDecisionPanelsData)
        {
            if (p?.NameInDatabase == "Panel_WehlenNegotiationPromises")
            {
                template = p;
                break;
            }
        }

        if (template?.AppBundleProperties == null)
        {
            return;
        }

        int n = 0;
        foreach (PanelSpec panel in Panels)
        {
            var pages = new Il2CppSystem.Collections.Generic.List<string>();
            foreach (PageSpec page in panel.Pages)
            {
                string pageName = $"Page_ZilleWar_Treaty_{page.Key}";
                pages.Add(pageName);
                var options = new Il2CppSystem.Collections.Generic.List<string>();
                foreach (Opt o in page.Options)
                {
                    string optName = $"Option_ZilleWar_Treaty_{page.Key}_{o.Key}";
                    options.Add(optName);
                    string sign = o.Lev >= 0 ? $"+{o.Lev}" : o.Lev.ToString();
                    string title = o.Lev == 0 ? o.Title : $"{o.Title} [{sign} Leverage]";
                    var opt = new MultipleChoiceOptionData
                    {
                        Id = Id(optName),
                        NameInDatabase = optName,
                        Path = $"Rizia/Paged Decisions Panel/ZilleWar Treaty/{page.Key}",
                        IsWIP = false,
                        Notes = string.Empty,
                        AppBundleProperties = template.AppBundleProperties,
                        MultipleChoiceOptionProperties = new MultipleChoiceOptionProperties
                        {
                            Title = title,
                            Condition = o.Condition ?? string.Empty,
                            // only the term: the leverage is recounted from the chosen terms after the panel (Tally)
                            Instruction = $"{Term(o.Key)} = true;",
                            PanelBarIncrement = o.Lev,
                            PanelCounterIncrement = 0,
                        },
                    };
                    ZilleOperation.AddByName(EntityDataManager.multipleChoiceOptionData, opt, x => x.NameInDatabase);
                    ZilleOperation.AddByName(EntityDataManager.MultipleChoiceOptionData, opt, x => x.NameInDatabase);
                    n++;
                }

                var pageData = new MultipleChoicePageData
                {
                    Id = Id(pageName),
                    NameInDatabase = pageName,
                    Path = $"Rizia/Paged Decisions Panel/ZilleWar Treaty/{page.Key}",
                    IsWIP = false,
                    Notes = string.Empty,
                    AppBundleProperties = template.AppBundleProperties,
                    MultipleChoicePageProperties = new MultipleChoicePageProperties
                    {
                        Title = page.Title,
                        Subtitle = page.Subtitle,
                        Options = options,
                        MaximumChoiceCount = page.Max,
                        MinimumChoiceCount = page.Min,
                    },
                };
                ZilleOperation.AddByName(EntityDataManager.multipleChoicePageData, pageData, x => x.NameInDatabase);
                ZilleOperation.AddByName(EntityDataManager.MultipleChoicePageData, pageData, x => x.NameInDatabase);
            }

            var panelData = new PagedDecisionPanelData
            {
                Id = Id(panel.Name),
                NameInDatabase = panel.Name,
                Path = "Rizia/Paged Decisions Panel/ZilleWar Treaty",
                IsWIP = false,
                Notes = string.Empty,
                AppBundleProperties = template.AppBundleProperties,
                PagedDecisionPanelProperties = new PagedDecisionPanelProperties
                {
                    Pages = pages,
                    Title = panel.Title,
                    Description = panel.Description,
                    // Kreleck opens at about 22 (plus the decrees) and the table and Smolak's requests can add some 20 more:
                    // room for it, zero still in the middle. The other two hover around zero.
                    PanelBarMax = panel.Bar,
                    PanelBarMin = -panel.Bar,
                    PanelBarText = "Negotiation Leverage",
                    PanelBarVariable = VarLeverage,
                    PanelCounterText = string.Empty,
                    ConversationOnFinish = string.Empty,
                    PanelCounterVariable = string.Empty,
                    PreventFinishOnNoChange = false,
                    PagedDecisionPanelOnFinish = string.Empty,
                },
            };
            ZilleOperation.AddByName(EntityDataManager.pagedDecisionPanelsData, panelData, x => x.NameInDatabase);
            ZilleOperation.AddByName(EntityDataManager.PagedDecisionPanelsData, panelData, x => x.NameInDatabase);
        }

        _added = true;
        Core.Log.Msg($"Treaty panels installed ({Panels.Length} panels, {n} terms).");
    }

    /// <summary>A stable id (FNV-1a): string.GetHashCode is randomized per process, so the same option got a new id every launch.</summary>
    private static string Id(string name)
    {
        uint h = 2166136261;
        foreach (char ch in name)
        {
            h = (h ^ ch) * 16777619;
        }

        return $"0x5A12{h:X8}";
    }

    // ------------------------------------------------------------------ registration

    public static void Register()
    {
        foreach (string v in new[] { VarLeverage, VarLeverageAtDraft, VarSigned, VarKind, VarPeace, VarThreat, VarTrimmed, VarMapApplied, VarAskedWon, VarAskedFiles,
                     VarRefused, VarNewsDone, ModReparations, ModOil, ModStrait, ModTrade, VarThreatArmed, VarThreatGas, VarThreatMocked,
                     VarRicoKept, VarRamiroShown, VarWithdrawn, VarWithdrawDone })
        {
            Variables.Register(v);
        }

        foreach (string v in new[] { VarThreatArmed, VarThreatGas, VarRicoKept, VarRamiroShown })
        {
            Vanilla.Expose(v);
        }

        // A threat at the table costs global image for good: vanilla recomputes perception every step, so a one-off change
        // would vanish at once. Rows in its recompute instead.
        WarDecrees.AddRow("Diplomacy_GlobalPerceptionMisc", $"{VarThreatArmed} == true", "RiziaDLC.Country_GlobalPerception -= 1;");
        WarDecrees.AddRow("Diplomacy_GlobalPerceptionMisc", $"{VarThreatGas} == true", "RiziaDLC.Country_GlobalPerception -= 3;");
        // a joint border commission, signed into the treaty: a border two countries settle by survey, not by guns
        WarDecrees.AddRow("Diplomacy_GlobalPerceptionMisc", $"{VarSigned} == true && {Term("Commission")} == true", "RiziaDLC.Country_GlobalPerception += 1;");

        // Written by the panel options' expresso instructions ("X = true;", "X += n;"), so plain Variable["x"]: the nil-safe
        // read forms are not assignable. Start() sets every term and the leverage before the panel opens.
        foreach (string v in AllTermVars())
        {
            Variables.Register(v);
            Vanilla.ExposePlain(v);
        }

        foreach (string v in new[] { VarSigned, VarPeace })
        {
            Vanilla.Expose(v);
        }

        Variables.Register(VarPowerProjection);
        Vanilla.Expose(VarPowerProjection, isBool: false);

        Vanilla.ExposePlain(VarLeverage);
        ConversationRegistry.RegisterConversation(Conv);
        RegisterTalk();
    }

    /// <summary>
    /// The treaty table opens the turn after the war ends, once that turn's Derdian talks and Rumburg meeting are behind
    /// (step 9 on: missiles and nerve agent may be in hand by then), or at once on any later turn. Talks offered but never
    /// held (no treaty signed or refused) are put back whenever they are missing from the map: the treaty ends the war in
    /// law, and a load must not lose it.
    /// </summary>
    private static void Schedule()
    {
        string kind = Variables.GetString(VarKind);
        bool held = kind is { Length: > 0 } && kind != "nil";
        bool offered = Variables.GetBool(LateT8.VarSmolakT8);
        // offered with no war-end turn: the old wartime meeting (LateT8), not these talks
        if (!Variables.GetBool(WarFlags.Declared) || WarFlow.AtWar || held || (offered && Variables.GetInt(VictoryParade.VarEndTurn) <= 0))
        {
            return;
        }

        int turn = SuzerainModdingKit.GameState.CurrentTurnNum ?? 0, step = SuzerainModdingKit.GameState.CurrentStepNum ?? 0;
        int end = Variables.GetInt(VictoryParade.VarEndTurn);
        int target = end > 0 ? end + 1 : 7;
        if (turn < target || (turn == target && step < 9))
        {
            return;
        }

        const string frag = "ZilleWar.Late_SmolakT8";
        if (SuzerainModdingKit.GameState.StoryFragmentExistsInCurrentStep(frag) || Scheduler.HasQueued(frag) || (offered && FragmentKeeper.Keeps(frag)))
        {
            return;
        }

        (string title, string sub) = LateState.Liberated ? ("The Treaty of Kreleck", "A Wehzek ferry, Strait of Kreleck")
            : LateState.Partial ? ("The Mave Nortus Treaty", Variables.GetBool(WarFlags.Occupied("Mave Nortus")) ? "Schoolhouse on the armistice line" : "Schoolhouse north of Mave Nortus")
            : ("The Terms of Wraclawitz", "Presidential Palace, Wraclawitz");
        try
        {
            SuzerainModdingKit.GameState.AddCustomConversation(Conv);
            if (SuzerainModdingKit.GameState.AddCustomStoryFragment(new CustomConversationFragment(frag, SuzerainStoryPackInfo.Rizia, "Rizia_Country_Wehlen", title, sub,
                    Il2Cpp.ConversationData.ConversationType.ForeignPolicyAndTrade, Conv)))
            {
                Variables.Set(LateT8.VarSmolakT8, true);
                Core.Log.Msg(offered ? $"The peace talks with Wehlen were missing from the map and are put back (turn {turn}, step {step})."
                    : $"The peace talks with Wehlen open (turn {turn}, step {step}).");
            }
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Adding the treaty talks failed: {ex}");
        }
    }

    /// <summary>The same sum as WorldModifiers' Kreleck rows: 10 for the signing, and its hardest terms.</summary>
    private static int KreleckPowerProjection()
    {
        if (!Variables.GetBool(ZilleCampaign.VarLiberated) || !Variables.GetBool(VarSigned))
        {
            return 0;
        }

        return 10 + (On("Renounce") ? 2 : 0) + (On("Army") ? 2 : 0) + (On("Demil") ? 2 : On("DemilTerm") ? 1 : 0) + (On("Fleet") ? 2 : 0) +
               (On("Isles") ? 1 : 0);
    }

    public static void OnStep()
    {
        Install();
        int pp = KreleckPowerProjection();
        if (Variables.GetInt(VarPowerProjection) != pp)
        {
            Variables.Set(VarPowerProjection, pp);
        }

        Schedule();
        ApplyMap();
        // the threat made at the table, for the perception rows (also for talks held before the rows existed)
        string th = Variables.GetString(VarThreat) ?? string.Empty;
        if (th == "gas" && !Variables.GetBool(VarThreatGas))
        {
            Variables.Set(VarThreatGas, true);
        }
        else if (th is "missiles" or "invasion" && !Variables.GetBool(VarThreatArmed))
        {
            Variables.Set(VarThreatArmed, true);
        }

        LogOutcome();

        // Unset, the kind reads "nil": the talks are offered but not yet held.
        if (Variables.GetBool(LateT8.VarSmolakT8) && !Variables.GetBool(VarNewsDone) && Variables.GetString(VarKind) is { Length: > 0 } kind && kind != "nil")
        {
            Variables.Set(VarNewsDone, true);
            try
            {
                NewsWire.Batch(() => Publish(kind));
            }
            catch (Exception ex)
            {
                Core.Log.Error($"Treaty news failed: {ex}");
            }
        }
    }

    private static string _loggedOutcome;

    /// <summary>Once per session and outcome: the treaty's terms and the leverage left, for reading a playtest's log.</summary>
    private static void LogOutcome()
    {
        string kind = Variables.GetString(VarKind) ?? string.Empty;
        if (kind is "" or "nil" && !Variables.GetBool(VarRefused))
        {
            return;
        }

        string terms = string.Join(", ", AllTermVars().Where(Variables.GetBool).Select(v => v.Substring("ZilleWar.Treaty_T_".Length)));
        string line = $"Treaty: kind '{kind}', leverage left {Variables.GetInt(VarLeverage)}, refused once {Variables.GetBool(VarRefused)}, " +
                      $"trimmed {Variables.GetBool(VarTrimmed)}, threat '{Variables.GetString(VarThreat)}', terms: {terms}";
        if (line != _loggedOutcome)
        {
            _loggedOutcome = line;
            Core.Log.Msg(line);
        }
    }

    /// <summary>What a signed treaty does to the map, once (before the news, so the papers read the new map).</summary>
    private static void ApplyMap()
    {
        if (!Variables.GetBool(VarSigned))
        {
            return;
        }

        if (!Variables.GetBool(VarMapApplied))
        {
            Variables.Set(VarMapApplied, true);
            if (Variables.GetBool(Term("Aure")))
            {
                ZilleCampaign.CedeTown("Auremina", toRizia: true);
            }

            if ((Variables.GetBool(Term("Mave")) && Variables.GetString(VarKind) is "recognized" or "terms") || Variables.GetBool(Term("MaveBack")))
            {
                ZilleCampaign.CedeTown("Mave Nortus", toRizia: true);
            }
        }

        // Rizia recognized Wehzek sovereignty over Zille: its troops leave the Zille cities they still held (Auremina, Isor,
        // Nanta). Also for treaties signed before this rule, so the map, the codex and later texts stop calling them Rizian.
        if (Variables.GetString(VarKind) == "recognized" && !Variables.GetBool(VarWithdrawDone))
        {
            Variables.Set(VarWithdrawDone, true);
            List<string> held = Front.Held;
            Variables.Set(VarWithdrawn, string.Join(";", held));
            foreach (string c in held)
            {
                ZilleCampaign.CedeTown(c, toRizia: false);
            }
        }
    }

    private static List<string> Withdrawn() =>
        (Variables.GetString(VarWithdrawn) ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries).Where(c => c != "nil").ToList();

    // ------------------------------------------------------------------ the conversation

    private static string Trim((string Key, int Refund, string Fallback)[] order)
    {
        string s = string.Empty;
        foreach ((string key, int refund, string fallback) in order)
        {
            string fb = fallback == null ? string.Empty : $"{V(Term(fallback))} = true; ";
            s += $"if ({Lev} or 0) < 0 and {Is(Term(key))} then {V(Term(key))} = false; {fb}{AddLev(refund)}{V(VarTrimmed)} = true end; ";
        }

        return s;
    }

    private static string Tally()
    {
        string Sum(PanelSpec panel) => string.Concat(panel.Pages.SelectMany(g => g.Options).Where(o => o.Lev != 0)
            .Select(o => $"if {Is(Term(o.Key))} then {Lev} = {Lev} + ({o.Lev}) end; "));
        return $"{Lev} = ({V(VarLeverageAtDraft)} or 0); " +
               $"if {Lib} then {Sum(Panels[0])}elseif {Part} then {Sum(Panels[1])}else {Sum(Panels[2])}end; ";
    }

    private static string Start()
    {
        // Reset every term (the panel sets the chosen ones), then the opening leverage.
        string reset = string.Concat(AllTermVars().Select(v => $"{V(v)} = false; "));
        return reset + $"{V(VarThreat)} = \"\"; {V(VarThreatMocked)} = false; {V(VarRicoKept)} = false; {V(VarTrimmed)} = false; {V(VarAskedWon)} = false; {V(VarAskedFiles)} = false; {V(VarRefused)} = false; " +
               $"if {Lib} then {Lev} = 11 elseif {Part} then {Lev} = 0 else {Lev} = -4 end; " +
               // only a ceasefire the King sought costs him at the table; Smolak's own offer, accepted on his terms, does not
               $"if {KingCease} and not ({Lib}) then {AddLev(-1)}end; " +
               "if Variable[\"RiziaDLC.CountryRelation_Rumburg_Friendly\"] == true or Variable[\"RiziaDLC.CountryRelation_Rumburg_Allied\"] == true then " + AddLev(1) + "end; " +
               "if Variable[\"RiziaDLC.CountryRelation_Valgsland_Hostile\"] == true then " + AddLev(-1) + "end; " +
               $"if {PalesBusy} then {AddLev(-1)}end; " +
               // a won war weighs far more at the table: the victory's opening doubled, before the decrees' bonus
               $"if {Lib} then {Lev} = ({Lev} or 0) * 2 end; " +
               $"{Lev} = ({Lev} or 0) + (Variable[\"ZilleWar.Decree_TreatyLeverage\"] or 0); " +
               "PlayLoopedMusic(\"R_Negotiations\",\"R_Negotiations_Loop\"); AddConversant(\"Wiktor Smolak (R)\");";
    }

    /// <summary>One clause of a treaty as it is read aloud at the signing: read only if <paramref name="When"/> holds (its
    /// term was chosen), followed by the reactions it draws.</summary>
    private sealed record Clause(string When, string Text, params (string Who, string Say)[] React);

    private static string Has(string key) => Is(Term(key));

    /// <summary>The treaty read aloud, clause by clause, the way vanilla's Treaty of Pales is: a chain of gates, each taking
    /// its clause (and the reactions) when that term was signed, then passing on.</summary>
    private static void ReadAloud(Talk t, string id, string reader, Clause[] clauses, string next)
    {
        for (int i = 0; i < clauses.Length; i++)
        {
            Clause c = clauses[i];
            string here = id + i, after = i + 1 < clauses.Length ? id + (i + 1) : next;
            t.Logic(here, new[] { here + "L", after });
            string[] chain = Enumerable.Range(0, c.React.Length).Select(r => $"{here}R{r}").ToArray();
            t.Line(here + "L", reader, c.Text, new[] { chain.Length > 0 ? chain[0] : after }, condition: c.When);
            for (int r = 0; r < chain.Length; r++)
            {
                t.Line(chain[r], c.React[r].Who, c.React[r].Say, new[] { r + 1 < chain.Length ? chain[r + 1] : after });
            }
        }
    }

    private static void RegisterTalk()
    {
        var t = new Talk(Conv, "ZilleWar.Treaty.");
        t.Logic("Start", new[] { "Lib1", "Part1", "Part1H", "Lost1" }, hooks: AtStart(Conv), script: Start());

        string maveHeld = WarFlags.L(WarFlags.Occupied("Mave Nortus"));
        string maveOurs = WarFlags.LNot(WarFlags.Occupied("Mave Nortus"));
        string legionAmnesty = Has("LegionAmnesty");

        // ================================================================ victory: the Kreleck ferry
        t.Line("Lib1", Narr, "It was time to make our victory official. Laurento had spent three days arguing over where the treaty " +
                             "would be signed, and in the end it was neither shore: a Wehzek ferry, anchored in the middle of the " +
                             "Strait of Kreleck.", new[] { "Lib2" }, condition: Lib);
        t.Line("Lib2", Narr, "The band of the Royal Navy played the anthem on the deck of our escort as we came alongside. Behind " +
                             "us, half the fishing fleet of Nanta had followed us out of the harbor, every boat flying the Rizian flag.",
            new[] { "Lib3" });
        t.Line("Lib3", Narr, "I looked back at the coast. My mother grew up by that harbor, before the lease, before the Wehzek " +
                             "flags. She had waited a quarter of a century to see it Rizian again.", new[] { "Lib4" });
        t.Line("Lib4", Narr, "So had the men we buried in Zille, and they would not see it at all.", new[] { "Lib5" });
        t.Line("Lib5", Narr, "President Smolak was waiting in the passenger lounge, beneath a portrait of himself nobody had " +
                             "thought to take down. He hadn't shaved, and his uniform wore none of its medals today.", new[] { "Lib6" });
        t.Line("Lib6", Narr, "He did not stand when we came in.", new[] { "LibHand", "LibCold", "LibTired" });
        t.Choice("LibHand", "I crossed the lounge and held out my hand.", new[] { "LibHand2" }, menu: "Offer him your hand.");
        t.Line("LibHand2", Narr, "Smolak looked at it for a long moment. Then he took it. His grip was weaker than I remembered.", new[] { "LibHand3" });
        t.Line("LibHand3", Smolak, "\"Gracious in victory. My father always warned me about kings like you. He said they're the worst " +
                                   "kind.\"", new[] { "Lib7" });
        t.Choice("LibCold", "\"Mr. President. Let's not pretend this is a social call.\"", new[] { "LibCold2" });
        t.Line("LibCold2", Smolak, "\"Thank God. I'm a terrible pretender, whatever my newspapers say.\"", new[] { "Lib7" });
        t.Choice("LibTired", "\"You look tired, Wiktor.\"", new[] { "LibTired2" });
        t.Line("LibTired2", Smolak, "\"I've had a long war, Your Majesty. You'd know. You gave it to me.\"", new[] { "Lib7" });
        t.Line("Lib7", Smolak, "\"Since your boys helped themselves to my villa in Zille, I'd like my khisha pipes back. My son gave " +
                               "me those.\"", new[] { "Lib8" });
        t.Line("Lib8", Smolak, "\"Don't mistake this for begging. Wehlen doesn't beg. I'm here because my boys sit in your camps eating " +
                               "your bread and learning your songs, and their mothers write to me every single day.\"", new[] { "Lib9" });
        t.Line("Lib9", Narr, "He said it lightly. His hands, folded on the table, did not.", new[] { "Lib10" });
        t.Line("Lib10", Narr, "Laurento leaned in as he set the draft between us.", new[] { "Lib11" });
        t.Line("Lib11", Laurento, "\"Your Majesty, I have sat at a good many tables for this kingdom. I have never sat at one this " +
                                  "strong. Whatever we write today, he has to sign it. Only not quite everything.\"", new[] { "Lib12" });
        t.Line("Lib12", Smolak, "\"Well, then. You brought a treaty, and I brought a pen. Read me your wishes, Your Majesty, and I'll " +
                                "tell you what each of them costs me at home.\"", new[] { "RF_Open" });

        // ================================================================ armistice: the schoolhouse commission
        const string commission = "under an Alliance of Nations flag someone had ironed for the occasion.";
        t.Line("Part1", Narr, "The armistice commission met in a village schoolhouse north of Mave Nortus, " + commission, new[] { "Part1b" },
            condition: LK.And(Part, maveOurs));
        t.Line("Part1H", Narr, "The armistice commission met in a village schoolhouse on the armistice line, with Wehzek-held Mave " +
                               "Nortus in plain view from its windows, " + commission, new[] { "Part1b" }, condition: LK.And(Part, maveHeld));
        t.Line("Part1b", Narr, "The children's drawings were still pinned to the walls: houses, a yellow sun, a cow, a soldier with a " +
                               "rifle taller than he was. Nobody had thought to take them down, and once we saw them, nobody had the " +
                               "heart to.", new[] { "Part2" });
        t.Line("Part2", Narr, "An observer from President Nines' office sat between the two delegations with a stopwatch. President " +
                              "Smolak had come in person, and so had I. Neither of us had planned to, and neither of us would admit it.",
            new[] { "Part3" });
        // what each side holds: Zille city is Rizian; Auremina, Isor and Nanta may be either (never all three: that is a liberation)
        string isor = WarFlags.L(ZilleOperation.CapturedVar("Isor")), nanta = WarFlags.L(ZilleOperation.CapturedVar("Nanta"));
        string noIsor = WarFlags.LNot(ZilleOperation.CapturedVar("Isor")), noNanta = WarFlags.LNot(ZilleOperation.CapturedVar("Nanta"));
        string noAure = $"not ({LK.Auremina})";
        t.Line("Part3", Smolak, "\"Your Majesty. Look at us: two grown men in a schoolroom, and neither of us did his homework.\"",
            new[] { "Part4", "Part4I", "Part4N", "Part4IN", "Part4A", "Part4AI", "Part4AN" });
        t.Line("Part4", Smolak, "\"You're sitting in Zille city while I hold the high ground above it. My boys watch yours shave every " +
                                "morning. Either we draw a border along that line, or we both keep paying for it.\"",
            new[] { "Part5" }, condition: LK.And(noAure, noIsor, noNanta));
        foreach ((string id, string port, string cond) in new[] { ("I", "Isor", LK.And(noAure, isor, noNanta)), ("N", "Nanta", LK.And(noAure, noIsor, nanta)) })
        {
            t.Line("Part4" + id, Smolak, $"\"You're sitting in Zille city and {port}, and I've got the hills right over your harbor. My " +
                                         "boys watch yours shave every morning. Either we turn that line into a border, or we both " +
                                         "keep paying for it.\"",
                new[] { "Part5" }, condition: cond);
        }

        t.Line("Part4IN", Smolak, "\"You've got Zille city and both my ports, and I'm sitting in the gold hills between them with rifles " +
                                  "looking down on you from three sides. Make that line a border, or we both keep paying for it.\"",
            new[] { "Part5" }, condition: LK.And(noAure, isor, nanta));
        t.Line("Part4A", Smolak, "\"You're sitting in Zille city and my gold hills, while I hold Isor and Nanta with gunboats watching " +
                                 "your boys walk the beach. Turn that line into a border, or we both keep paying for it.\"",
            new[] { "Part5" }, condition: LK.And(LK.Auremina, noIsor, noNanta));
        foreach ((string id, string ours, string mine, string cond) in new[] { ("AI", "Isor", "Nanta", LK.And(LK.Auremina, isor, noNanta)), ("AN", "Nanta", "Isor", LK.And(LK.Auremina, noIsor, nanta)) })
        {
            t.Line("Part4" + id, Smolak, $"\"You've got Zille city, my gold hills, and {ours}. I've got {mine}, and my gunboats watch " +
                                         "your boys walk the beach. Either we make that line a border, or we both keep paying for it.\"",
                new[] { "Part5" }, condition: cond);
        }

        string[] cease = { "CeaseLR", "CeaseL", "CeaseC", "CeaseS", "PalesL", "RicoP", "RF_Open" };
        t.Line("Part5", Narr, "He glanced at the drawings on the wall, and for a moment he looked his age.", new[] { "Part6" });
        t.Line("Part6", Smolak, "\"I brought a shopping list, and I bet you did too. Let's see whose runs longer.\"", cease);
        // the King asked for the ceasefire, perhaps after turning down Smolak's own offer on the telephone
        string refusedSmolak = $"{V(SupplyWar.VarSmolakRefused)} == true";
        t.Line("CeaseLR", Smolak, "\"I rang you up with a ceasefire, and you turned your royal nose up at it. Then you came asking for " +
                                  "one yourself before the barrels had cooled. In Wehlen, we remember who said no, and who came asking.\"",
            new[] { "PalesL", "RicoP", "RF_Open" }, condition: $"{KingCease} and {refusedSmolak}");
        t.Line("CeaseL", Smolak, "\"You asked for the ceasefire before the barrels had even cooled. We remember who asked first.\"",
            new[] { "PalesL", "RicoP", "RF_Open" }, condition: $"{KingCease} and not ({refusedSmolak})");
        // Smolak offered the ceasefire himself, and the King paid his price on the telephone, or named his own (the counter)
        string countered = $"{V(SupplyWar.VarSmolakAnswer)} == \"countered\"";
        t.Line("CeaseC", Smolak, "\"You took my ceasefire over the telephone and talked me all the way down to one condition. Fine. At " +
                                 "least we start as two men who honor a handshake.\"",
            new[] { "PalesL", "RicoP", "RF_Open" }, condition: $"{Cease} and {SmolakCease} and {countered}");
        t.Line("CeaseS", Smolak, "\"You accepted my ceasefire on the telephone, terms and all. Good. We start as two men who keep " +
                                 "their word.\"",
            new[] { "PalesL", "RicoP", "RF_Open" }, condition: $"{Cease} and {SmolakCease} and not ({countered})");
        t.Line("PalesL", Smolak, "\"And half your army is busy in Pales. I do read the papers, you know.\"", new[] { "RicoP", "RF_Open" }, condition: PalesBusy);

        // Ricardus was one of Smolak's full ceasefire terms: he collects him before the draft
        t.Line("RicoP", Smolak, "\"One small piece of housekeeping first. The night the guns stopped, you promised me your cousin " +
                                "Ricardus over the telephone. My police have been waiting at the station ever since.\"",
            new[] { "RicoGive", "RicoKeep" }, condition: RicoPromised);
        t.Choice("RicoGive", "\"A king keeps his word. Ricardus goes to Wraclawitz.\"", new[] { "RicoGive2" },
            script: Set("RiziaDLC.Rico_Extradited", "true") + Add("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower", 1) +
                    "EnableCodexEntry(\"Characters_Family_RicoToras_Extradited\"); ");
        t.Line("RicoGive2", Smolak, "\"There it is: a king who keeps his word. My police will be delighted. Now, where were we?\"", new[] { "RF_Open" });
        t.Choice("RicoKeep", "\"Ricardus stays on Rizian soil. That bargain died with the shooting.\"", new[] { "RicoKeep2" },
            script: Set(VarRicoKept, "true") + AddLev(-2) + Add("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower", -1));
        t.Line("RicoKeep2", Smolak, "\"Then we open this draft with a broken promise, and I'm putting it on your tab. I collect grudges, " +
                                    "Your Majesty.\"", new[] { "RF_Open" });

        // ================================================================ defeat: summoned to Wraclawitz
        t.Line("Lost1", Narr, "The cable from Wraclawitz was worded like an invitation. Laurento advised me to accept the courtesy, " +
                              "since I would be going anyway.", new[] { "Lost2" }, condition: Lost);
        t.Line("Lost2", Narr, "Wraclawitz had hung out its flags for us. People lined the streets from the airfield to see a beaten " +
                              "king go by. Most of them were silent, which was worse than jeering.", new[] { "Lost3" });
        t.Line("Lost3", Narr, "Smolak received me in the presidential palace, beneath framed photographs of his soldiers in Zille. " +
                              "He had arranged the chairs himself, and made sure mine sat lower.", new[] { "Lost4" });
        t.Line("Lost4", Smolak, "\"Your Majesty! Welcome to Wehlen at last. I wanted you to have a proper look around, since you were " +
                                "once so desperate to visit.\"", new[] { "LostOver", "LostQuiet", "LostTour" });
        t.Choice("LostOver", "\"Let's get this over with.\"", new[] { "LostOver2" });
        t.Line("LostOver2", Smolak, "\"Spoken like a man in a hurry to get home. I understand. Home is a little smaller now.\"", new[] { "Lost5" });
        t.Choice("LostQuiet", "I said nothing.", new[] { "LostQuiet2" }, menu: "Say nothing.");
        t.Line("LostQuiet2", Narr, "I didn't answer him. He seemed to enjoy that as well.", new[] { "Lost5" });
        t.Choice("LostTour", "\"I came here for peace, Mr. President, not for a tour.\"", new[] { "LostTour2" });
        t.Line("LostTour2", Smolak, "\"Then you'll have both. I'm a generous host.\"", new[] { "Lost5" });
        t.Line("Lost5", Smolak, "\"The treaty is in front of you to read at your leisure. But allow me to read the main points myself. " +
                                "I've been practicing.\"", new[] { "Lost6" });
        t.Line("Lost6", Smolak, "\"Rizia recognizes Wehzek Zille. Rizia pays nine billion guilders for the war it started. And a few " +
                                "modest courtesies: a house, a cousin, a border closed to certain friends of yours.\"", new[] { "Lost7" });
        var lostHeld = Front.Subsets("Auremina", "Isor", "Nanta").ToList();
        string[] lostHeldIds = lostHeld.Select(h => "Lost8H" + string.Concat(h.Select(c => c[0]))).ToArray();
        t.Line("Lost7", Smolak, "\"Put your name to what I want, and perhaps we'll find room in the margin for what you want. That's how " +
                                "peace gets written when only one side has won.\"",
            lostHeldIds.Concat(cease).ToArray());
        // Rizian troops still sit in Zille cities Smolak counts as his: recognition (RecognizeW) sends them home, the claim keeps them
        for (int i = 0; i < lostHeld.Count; i++)
        {
            var wehzek = new[] { "Zille", "Auremina", "Isor", "Nanta" }.Where(c => !lostHeld[i].Contains(c)).ToList();
            t.Line(lostHeldIds[i], Smolak, $"\"And don't forget your boys still dug in at {Front.Join(lostHeld[i])}. Sign off on my " +
                                           "victory, and they march home. Cling to your claim, and they stay right under my " +
                                           "artillery's nose.\"",
                cease, condition: Front.LWehzekExactly(wehzek));
        }

        // ================================================================ the hub: what the King brings to the table first
        t.Logic("Hub", new[] { "AskWon", "AskHeld", "AskFiles", "ThreatMenu", "Draft" });
        t.Choice("AskWon", "\"Your garrison in Zille laid down its rifles, Mr. President. Wehlen didn't come here to haggle. It came " +
                           "here to sign.\"", new[] { "AskWon2" },
            condition: LK.And(Lib, Not(VarAskedWon)), script: Set(VarAskedWon, "true") + AddLev(2));
        t.Line("AskWon2", Smolak, "\"Ah. Straight for the wound.\"", new[] { "AskWon3" });
        t.Line("AskWon3", Narr, "For a moment the showman went out of him. He looked past me, through the porthole, toward the coast " +
                                "of Zille.", new[] { "AskWon4" });
        t.Line("AskWon4", Smolak, "\"Fair. You won. Everyone on this boat knows it, and my newspapers will know it by morning. Go on.\"", new[] { "Hub" });
        t.Choice("AskHeld", "\"The Rizian flag flies over Zille city, and it isn't coming down. Start there.\"", new[] { "AskHeld2" },
            condition: LK.And(Part, Not(VarAskedWon)), script: Set(VarAskedWon, "true") + AddLev(1));
        t.Line("AskHeld2", Smolak, "\"Over whatever my artillery left standing. Still, I've raised flags over worse ruins. Fine. We start " +
                                   "there.\"", new[] { "Hub" });
        t.Choice("AskFiles", "\"Read this before we talk terms. Rizia didn't bomb Smolak Square. A Lespian officer did.\"", new[] { "AskFiles1" },
            condition: LK.And(Files, Not(VarAskedFiles)),
            // the file Alvarez paid to bury: showing it breaks that bargain, and Perla will hear of it
            script: Set(VarAskedFiles, "true") + AddLev(1) +
                    $"if {RamiroHushed} then {V(VarRamiroShown)} = true; {Add("RiziaDLC.Diplomacy_Lespia_NegotiatingPower", -2)}end; ");
        t.Logic("AskFiles1", new[] { "AskFiles2R", "AskFiles2" });
        // the consulate files were his own police's work (SupplyVoices): he knows them, and only learns that the King does too
        string policeFile = $"{V(SupplyWar.VarRamiroFound)} == true and {V(SupplyWar.VarRamiro)} ~= \"bury\"";
        t.Line("AskFiles2R", Narr, "Smolak looked at the top sheet and never turned the page. He didn't need to. The letterhead was his " +
                                   "own police's.", new[] { "AskFiles3R" },
            condition: policeFile);
        t.Line("AskFiles3R", Smolak, "\"So that's where my investigators' dossier walked off to.\"", new[] { "AskFiles3R_n" });
        t.Line("AskFiles3R_n", Narr, "He folded the sheets into his coat.", new[] { "AskFiles3R_s" });
        t.Line("AskFiles3R_s", Smolak, "\"Alvarez, everybody's dear friend. I'll remember who handed me this. It still doesn't change who " +
                                       "sent the tanks.\"",
            new[] { "AskFilesL", "Hub" });
        t.Line("AskFiles2", Narr, "Smolak read the pages twice, his jaw working. When he looked up, something behind his eyes had shifted, " +
                                  "if only an inch.", new[] { "AskFiles3" },
            condition: $"not ({policeFile})");
        t.Line("AskFiles3", Smolak, "\"Alvarez. Who else but Alvarez, everybody's favorite friend.\"", new[] { "AskFiles3_n" });
        t.Line("AskFiles3_n", Narr, "He folded the sheets into his coat.", new[] { "AskFiles3_s" });
        t.Line("AskFiles3_s", Smolak, "\"I'll remember you brought me this, Your Majesty. It still doesn't change who sent the tanks.\"",
            new[] { "AskFilesL", "Hub" });
        t.Line("AskFilesL", Narr, "Laurento kept his eyes on his notes. By morning Perla would know which file had crossed this table, " +
                                  "and what it had cost them.",
            new[] { "Hub" }, condition: RamiroHushed);

        // threats, one per negotiation
        // a landing is no threat while the army is in Pales: once Smolak has laughed at it, only the missiles are left to offer
        string landing = $"not ({Lost}) and not ({PalesBusy} and {Is(VarThreatMocked)})";
        t.Choice("ThreatMenu", "\"Allow me to spell out what happens if we walk away unsigned.\"", new[] { "Th" }, condition: $"{V(VarThreat)} == \"\" and (({landing}) or {Missiles})");
        t.Logic("Th", new[] { "ThInvade", "ThMissile", "ThGas", "ThBack" });
        t.Choice("ThInvade", "\"My divisions are a day's sail from your shore. The next landing will be on Wehzek beaches, not Rizian " +
                             "ones.\"", new[] { "ThInvadeBusy", "ThInvade2" },
            condition: landing);
        t.Line("ThInvadeBusy", Smolak, "\"With what army, Your Majesty? Half of yours is stuck in Pales, and the other half is busy " +
                                       "propping it up. Try a better bluff.\"", new[] { "Hub" },
            condition: PalesBusy, script: Set(VarThreatMocked, "true"));
        t.Line("ThInvade2", Smolak, "\"Beaches. The man threatens me with beaches.\"", new[] { "ThInvade2_n" },
            script: Set(VarThreat, "\"invasion\"") + $"if {Lib} then {AddLev(2)}else {AddLev(1)}end; " + Set(VarThreatArmed, "true"));
        t.Line("ThInvade2_n", Narr, "He drummed his knuckles on the table.", new[] { "ThInvade2_s" });
        t.Line("ThInvade2_s", Smolak, "\"Wehlen has a long coastline and a short navy. You know it, and I know you know it. Fine.\"", new[] { "Hub" });
        t.Choice("ThMissile", "\"Rizia fields Derdian missiles now. From our side of the border, they reach Wraclawitz. I'd rather not " +
                              "test their accuracy.\"", new[] { "ThMissile2" },
            condition: Missiles, script: Set(VarThreat, "\"missiles\"") + $"if {Lib} then {AddLev(3)}else {AddLev(2)}end; " + Set(VarThreatArmed, "true"));
        t.Line("ThMissile2", Narr, "Smolak was silent for a long beat. Then he laughed, far too loudly for the room, and his eyes never " +
                                   "joined in.", new[] { "ThMissile3" });
        t.Line("ThMissile3", Smolak, "\"Azmal's fireworks. The old fanatic sells them to everyone who hates me, which is a crowded market. " +
                                     "All right, Your Majesty. I'm listening.\"", new[] { "Hub" });
        t.Choice("ThGas", "\"And Queen Beatrice was kind enough to fill a few of those warheads with something worse than explosives.\"",
            new[] { "ThGas2" },
            condition: $"{Missiles} and {NerveGas}",
            script: Set(VarThreat, "\"gas\"") + $"if {Lib} then {AddLev(5)}else {AddLev(4)}end; " + Set(VarThreatGas, "true") +
                    Add("RiziaDLC.LeaningValue_Democratic", -1) + Add("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", -1));
        t.Line("ThGas2", Narr, "Nobody moved. Beside me, Laurento stared at me as if a stranger had taken my seat.", new[] { "ThGas3" });
        t.Line("ThGas3", Smolak, "\"You'd drop gas on my capital.\"", new[] { "ThGas3_n" });
        t.Line("ThGas3_n", Narr, "It was not a question.", new[] { "ThGas3_s" });
        t.Line("ThGas3_s", Smolak, "\"Eight hundred thousand people. My wives. My son.\"", new[] { "ThGas4" });
        t.Line("ThGas4", Smolak, "\"I believe you, Your Majesty. I have never paid a king a darker insult. Name your terms.\"", new[] { "ThGas5" });
        t.Line("ThGas5", Narr, "Laurento leaned in. His whisper was tight and dry.", new[] { "ThGas5_s" });
        t.Line("ThGas5_s", Laurento, "\"Whatever he signs today, Your Majesty, the whole world will know by Sunday how you made him sign " +
                                     "it.\"", new[] { "Hub" });
        t.Choice("ThBack", "\"Never mind. Let's keep this civilized.\"", new[] { "Hub" }, script: Set(VarThreat, "\"\""));

        // ================================================================ the draft
        string panelFor = $"if {Lib} then ShowPagedDecisionsPanel(\"{PanelLib}\") elseif {Part} then ShowPagedDecisionsPanel(\"{PanelPart}\") else ShowPagedDecisionsPanel(\"{PanelLost}\") end;";
        t.Choice("Draft", "\"Let's put pen to the draft.\"", new[] { "Draft2" });
        t.Line("Draft2", Narr, "Laurento uncapped his pen and turned the draft toward me. We went through it together, clause by clause.",
            new[] { "Panel" });
        t.Logic("Panel", new[] { "Read" }, script: Set(VarLeverageAtDraft, $"({Lev} or 0)") + panelFor);
        // An empty node between the panel and anything that reads its terms, as vanilla does (c326 864-866): a line's links are
        // evaluated when the line is reached, which is while the panel is still open.
        t.Line("Read", Narr, "Laurento wrote each of our choices into the margin in his neat hand and slid the pages across. Smolak read " +
                             "them slowly, his lips moving.", new[] { "Tally" });
        // the leverage the draft leaves: what was on the table when it opened, less every demand, plus every favor granted
        t.Logic("Tally", new[] { "ReadNext" }, script: Tally());
        t.Logic("ReadNext", new[] { "ReadRico", "Verdict" });
        t.Line("ReadRico", Smolak, "\"Keep your dossier. I want the cousin of yours who spoke for the bombers.\"", new[] { "Verdict" },
            condition: $"{Is(Term("Rico"))} and {Is(VarAskedFiles)}");

        // ---- the verdict
        t.Logic("Verdict", new[] { "Accept", "Refuse" });
        t.Logic("Accept", new[] { "Ceremony" }, condition: $"({Lev} or 0) >= 0");
        t.Line("Refuse", Smolak, "\"No. Absolutely not.\"", new[] { "Refuse_n" },
            condition: $"({Lev} or 0) < 0", script: Set(VarRefused, "true"));
        t.Line("Refuse_n", Narr, "He pushed the pages back across the table.", new[] { "Refuse_s" });
        t.Line("Refuse_s", Smolak, "\"I can't carry this back to Wraclawitz. My own generals would hang me with it, and they'd be right " +
                                   "to.\"",
            new[] { "RefusedBy1", "RefusedBy2", "RefusedBy3" });
        // how far the draft is from his signature, in Laurento's words (the leverage bar shows the number)
        string[] choices = { "R1", "R2", "R3" };
        t.Line("RefusedBy1", Laurento, "\"He's close, Your Majesty. One clause too many, perhaps two.\"", choices,
            condition: $"({Lev} or 0) >= -2");
        t.Line("RefusedBy2", Laurento, "\"We've asked for a good deal more than he can carry home, Your Majesty. Three or four clauses " +
                                       "more than he can bear.\"", choices,
            condition: $"({Lev} or 0) < -2 and ({Lev} or 0) >= -6");
        t.Line("RefusedBy3", Laurento, "\"We've asked for the moon, Your Majesty. No man could sign this and go home.\"", choices,
            condition: $"({Lev} or 0) < -6");
        t.Choice("R1", "\"Show me which lines are choking you, Mr. President, and I'll cut them.\"", new[] { "R1b" },
            script: $"if {Lib} then {Trim(TrimLib)}elseif {Part} then {Trim(TrimPart)}else {Trim(TrimLost)}end; ");
        t.Line("R1b", Narr, "We went back down the draft, line by line. Laurento drew a neat line through every clause Smolak refused, " +
                            "and dated each cut.", new[] { "R1c", "R1d" });
        t.Logic("R1c", new[] { "Ceremony" }, condition: $"({Lev} or 0) >= 0");
        t.Line("R1d", Smolak, "\"Still too much. Even stripped down, what's left on that page asks more than Wehlen can give.\"",
            new[] { "R2", "R3" }, condition: $"({Lev} or 0) < 0");
        t.Choice("R2", "\"Then let's speak a plainer language.\"", new[] { "Th2" }, condition: $"{V(VarThreat)} == \"\" and ((not ({Lost}) and not ({PalesBusy})) or {Missiles})");
        t.Logic("Th2", new[] { "Th2Invade", "Th2Missile", "Th2Gas" });
        t.Choice("Th2Invade", "\"Refuse to sign, and my troops will argue the rest on your beaches.\"", new[] { "ThInvade2b" },
            condition: $"not ({Lost}) and not ({PalesBusy})",
            script: Set(VarThreat, "\"invasion\"") + $"if {Lib} then {AddLev(2)}else {AddLev(1)}end; " + Set(VarThreatArmed, "true"));
        t.Line("ThInvade2b", Smolak, "\"My beaches.\"", new[] { "ThInvade2b_n" });
        t.Line("ThInvade2b_n", Narr, "His eyes dropped to the map and stayed there.", new[] { "ThInvade2b_s" });
        t.Line("ThInvade2b_s", Smolak, "\"Let me read it again.\"", new[] { "Verdict2" });
        t.Choice("Th2Missile", "\"Our Derdian missiles reach Wraclawitz from behind this line. Pick up the pen.\"", new[] { "ThMissile2b" }, condition: Missiles,
            script: Set(VarThreat, "\"missiles\"") + $"if {Lib} then {AddLev(3)}else {AddLev(2)}end; " + Set(VarThreatArmed, "true"));
        t.Line("ThMissile2b", Smolak, "\"Azmal's toys.\"", new[] { "ThMissile2b_n" });
        t.Line("ThMissile2b_n", Narr, "A heavy quiet settled over him.", new[] { "ThMissile2b_s" });
        t.Line("ThMissile2b_s", Smolak, "\"All right. Let me read it one more time.\"", new[] { "Verdict2" });
        t.Choice("Th2Gas", "\"Rumburgian nerve gas in Derdian warheads, falling on Wraclawitz. Sign.\"", new[] { "ThGas2b" }, condition: $"{Missiles} and {NerveGas}",
            script: Set(VarThreat, "\"gas\"") + $"if {Lib} then {AddLev(5)}else {AddLev(4)}end; " + Set(VarThreatGas, "true") +
                    Add("RiziaDLC.LeaningValue_Democratic", -1) + Add("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", -1));
        t.Line("ThGas2b", Narr, "The color left Smolak's face. Laurento closed his eyes.", new[] { "ThGas3b" });
        t.Line("ThGas3b", Smolak, "\"You'd really do it. God have mercy on us both.\"", new[] { "Verdict2" });
        t.Logic("Verdict2", new[] { "Sign2", "Refuse2" });
        t.Logic("Sign2", new[] { "Ceremony" }, condition: $"({Lev} or 0) >= 0");
        t.Line("Refuse2", Smolak, "\"Rattle every saber you like. No leader can sign a bill his country can't pay.\"", new[] { "R1", "R3" }, condition: $"({Lev} or 0) < 0");
        t.Choice("R3", "\"Then we're done. No treaty.\"", new[] { "NoDeal" });

        // ---- no treaty
        string noDeal = Set(VarSigned, "false") + Set(VarKind, "\"none\"") + Set(VarPeace, "false") +
                        $"if {Lib} then {V(LateT8.VarPrisoners)} = \"held\" end; " +
                        $"if {Lost} then {V(LateT8.VarTerms)} = \"refused\" end; " + Add("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower", -1);
        t.Line("NoDeal", Smolak, "\"Fine. We both go home with nothing and leave the mess to our grandchildren. See you in Konstantium, " +
                                 "Your Majesty, and do bring a better lawyer.\"",
            new[] { "NoDealLib", "NoDealOther" }, script: noDeal);
        t.Line("NoDealLib", Narr, "He left his prisoners' letters on the table. I don't think he forgot them.", new[] { "ByeLib" }, condition: Lib);
        t.Logic("NoDealOther", new[] { "ByePart", "ByeLost" });

        // ================================================================ the ceremony: Smolak says yes, the treaty is read
        t.Logic("Ceremony", new[] { "AccLibT", "AccLib", "AccPart", "AccLostT", "AccLost" });
        t.Line("AccLibT", Smolak, "\"There. That one I can carry home, if I don't stop to look at it.\"", new[] { "LibRead1" },
            condition: $"{Lib} and {Is(VarTrimmed)}");
        t.Line("AccLib", Smolak, "\"It's a terrible treaty, Your Majesty. It's also the one I'm going to sign.\"", new[] { "LibRead0" },
            condition: Lib);
        t.Line("LibRead0", Smolak, "\"Read it aloud, Esquibel. If my name goes under it, I want to hear how it sounds.\"", new[] { "LibRead1" });
        t.Line("LibRead1", Narr, "Laurento rose, buttoned his jacket, and read the treaty aloud, as custom demanded, so that both " +
                                 "delegations would hear every word they were about to sign.", new[] { "LibRead2" });
        t.Line("LibRead2", Laurento, "\"The Treaty of Kreleck, between the Kingdom of Rizia and the Republic of Wehlen, ending the war " +
                                     "over the province of Zille.\"", new[] { "LibArt0" });
        ReadAloud(t, "LibArt", Laurento, new Clause[]
        {
            new(Has("Renounce"), "\"The Republic of Wehlen renounces, now and for all time, every claim to the province of Zille: its " +
                                 "cities, its waters and its people.\"",
                (Narr, "Smolak closed his eyes while Laurento read it, and kept them closed until the next clause.")),
            new(Has("Strait"), "\"The Republic of Wehlen recognizes the Strait of Kreleck as the border between the two states.\""),
            new(Has("Rep2"), "\"The Republic of Wehlen accepts responsibility for the war, and will pay the Kingdom thirty billion " +
                             "guilders in reparations, the full cost of the war, in installments over five years.\"",
                (Smolak, "\"Thirty billion. My grandchildren will be paying for your roads, Your Majesty. I hope they're good roads.\"")),
            new(Has("Rep1"), "\"The Republic of Wehlen will pay the Kingdom ten billion guilders in reparations, in installments over " +
                             "five years.\""),
            new(Has("RepLump"), "\"The Republic of Wehlen will pay the Kingdom an indemnity of nine billion guilders on the day of " +
                                "signing.\""),
            new(Has("Gold"), "\"Every bar of gold taken from the vaults of Auremina will be returned to the Rizian treasury within " +
                             "thirty days.\"",
                (Smolak, "\"My generals swore that gold would be safer in Wraclawitz. They were right, for about a month.\"")),
            new(Has("GoldShare"), "\"Half of the gold taken from Auremina will be returned to the Rizian treasury, and the rest is " +
                                  "written off.\""),
            new(Has("OilCoal"), "\"For as long as this treaty stands, Wehzek oil and coal will be sold to the Kingdom at half price.\"",
                (Smolak, "\"Half price. You won the war, and now you want to win the winter too.\"")),
            new(Has("OilFree"), "\"For a term of three years, the Republic of Wehlen will deliver oil to the Kingdom free of charge, as " +
                                "reparations in kind.\""),
            new(Has("Oil"), "\"Wehzek oil will be sold to the Kingdom at a discount fixed by this treaty.\""),
            new(Has("Demil"), "\"No Wehzek warship will ever again enter the Strait of Kreleck.\"",
                (Narr, "Through the porthole, a Wehzek gunboat rode at anchor off the far shore. Smolak watched it for a long time.")),
            new(Has("DemilTerm"), "\"For ten years, no Wehzek warship will enter the Strait of Kreleck.\""),
            new(Has("Isles"), "\"The isles of Rotsla and Wals, Rizian on the map of 1836 and never lawfully ceded, are returned to the " +
                              "Crown.\"",
                (Smolak, "\"Two rocks and a lighthouse. Take them. The gulls never paid their taxes anyway.\"")),
            new(Has("IslesWals"), "\"The isle of Wals is returned to the Crown.\""),
            new(Has("Assets"), "\"All property of the Wehzek state in Zille passes to the Crown.\""),
            new(Has("Army"), "\"For ten years, the armed forces of the Republic of Wehlen will not exceed their peacetime strength.\"",
                (Smolak, "\"So I'm to defend Wehlen with a marching band. Wonderful.\"")),
            new(Has("Fleet"), "\"The Wehzek flotilla of the Strait of Kreleck is surrendered to the Royal Rizian Navy. Its crews will be " +
                              "sent home.\"",
                (Narr, "One of the Wehzek officers behind Smolak turned his face to the wall.")),
            new(Has("Market"), "\"Rizian goods will enter Wehlen free of any tariff.\""),
            new(Has("Towns"), "\"The Republic of Wehlen will pay to rebuild every Rizian town damaged by its guns.\""),
            new(Has("Apology"), "\"The Republic of Wehlen acknowledges that its occupation of Zille was unlawful, and apologizes to the " +
                                "people of Zille.\"",
                (Narr, "Smolak's jaw tightened. That clause, I knew, cost him more than all the money in the treaty."),
                (Smolak, "\"An apology. You could have just taken another billion, Your Majesty.\"")),
            new(Has("Map"), "\"Every map and schoolbook printed in Wehlen will show Zille as Rizian.\""),
            new(Has("Commission"), "\"A joint commission will mark the sea border through the Kreleck Isles and settle every dispute " +
                                   "along it.\""),
            new(Has("PowFree"), "\"All prisoners of war will return home on the day of signing.\"",
                (Narr, "Smolak let out a long breath. For the first time that morning, he smiled without performing it."),
                (Smolak, "\"They'll be home for supper. Thank you.\"")),
            new(Has("PowSwap"), "\"Prisoners of war will be exchanged, and every Rizian held in Wehlen will come home first.\""),
            new(Has("PowPaid"), "\"Prisoners of war will be released as the reparations are paid.\"",
                (Smolak, "\"So my boys are collateral now. Their mothers will adore you.\"")),
            new(Has("PowRansom"), "\"Wehzek officers will remain in Rizian custody until the Republic of Wehlen pays for their release.\""),
            new(Has("Rico"), "\"Ricardus Toras will be handed over to the Republic of Wehlen, to stand trial for the bombing of Smolak " +
                             "Square.\"",
                (Narr, "Laurento's voice did not waver on my cousin's name. I wasn't sure mine would have.")),
            new(Has("Corridor"), "\"Wehzek ferries may land at Nanta, and Wehzek trains may run on to Sallabes without customs or search.\""),
            new(Has("Consulate"), "\"The Republic of Wehlen keeps its consulate in Zille city.\""),
            new(Has("Ban"), "\"The Kingdom closes its border to the Bludish Freedom Front.\""),
            new(Has("Villa"), "\"President Smolak's villa in Zille is returned to him.\"",
                (Smolak, "\"With the pipes, I trust.\"")),
            new(Has("Rights"), "\"Wehzek families in Zille will keep their homes and their citizenship.\""),
            new(Has("Language"), "\"Wehzek will still be taught in Zille's schools and heard in its courts.\""),
            new(Has("Amnesty"), "\"No Wehzek civil servant who served in Zille under the occupation will be put on trial.\""),
            new(legionAmnesty, "\"There will be no reprisals against the families of the Zillean Legion.\""),
        }, "LibSign1");
        t.Line("LibSign1", Narr, "Laurento laid the pages down. The aides set the copies and a pen in front of Smolak.", new[] { "LibSign2" });
        t.Line("LibSign2", Narr, "He held the pen above the line for a long moment, looking past me, through the porthole, at the " +
                                 "coast of Zille.", new[] { "LibSign3" });
        t.Line("LibSign3", Narr, "I wondered what he saw there. A province, a mistake, twenty-five years of his country's flags.",
            new[] { "LibWait", "LibKind", "LibHard" });
        t.Choice("LibWait", "I said nothing, and let him look.", new[] { "Sign" }, menu: "Let him look.");
        t.Choice("LibKind", "\"Take your time, Mr. President. It's a long coastline to say goodbye to.\"", new[] { "Sign" });
        t.Choice("LibHard", "\"Sign it, Smolak.\"", new[] { "Sign" });

        // ---- the armistice line, read by our side under the observer's eye
        t.Line("AccPart", Smolak, "\"Acceptable. Not good, not fair, but acceptable, which in my experience is what peace looks like.\"",
            new[] { "PartRead1" }, condition: Part);
        t.Line("PartRead1", Narr, "The observer stopped his watch and asked that the treaty be read aloud. Laurento read our copy. A " +
                                  "Wehzek clerk followed along in his, line by line, like a schoolboy checking a dictation.",
            new[] { "PartRead2" });
        t.Line("PartRead2", Laurento, "\"The Mave Nortus Treaty, between the Kingdom of Rizia and the Republic of Wehlen, under the " +
                                      "observation of the Alliance of Nations.\"", new[] { "PartArt0" });
        ReadAloud(t, "PartArt", Laurento, new Clause[]
        {
            new(Has("Border"), "\"The line of contact in Zille, as drawn on the map annexed to this treaty, becomes the border between " +
                               "the Kingdom of Rizia and the Republic of Wehlen.\"",
                (Narr, "Outside the window, a Wehzek sentry and one of ours were sharing a cigarette across the line. By tonight it " +
                       "would be a border, and they would have to stop.")),
            new(Has("Aure"), "\"Wehzek forces will withdraw from Auremina and the gold hills, and the line so moved becomes the border " +
                             "between the Kingdom of Rizia and the Republic of Wehlen.\"",
                (Narr, "Smolak ran his thumbnail along the new line on his copy of the map, as if he could rub it out.")),
            new(Has("Reserve"), "\"The Kingdom of Rizia keeps its claim to all of Zille. The line remains an armistice line, under the " +
                                "eye of the Alliance of Nations.\"",
                (Narr, "The observer made a note. It looked like a long one.")),
            new(Has("DamThem"), "\"The Republic of Wehlen will pay for the damage its guns did to Zille city.\""),
            new(Has("Towns"), "\"The Republic of Wehlen will pay to rebuild the Rizian towns its guns struck.\""),
            new(Has("DamUs"), "\"The Kingdom of Rizia will rebuild the Wehzek villages along the line.\""),
            new(Has("Passage"), "\"Rizian ships will pass the Strait of Kreleck free of Wehzek tolls.\""),
            new(Has("Oil"), "\"Wehzek oil will be sold to the Kingdom again.\""),
            new(Has("Coal"), "\"Wehzek coal will cross the strait again, at the old price.\""),
            new(Has("Families"), "\"Zilleans may cross the line to visit their families.\"",
                (Narr, "The Wehzek clerk, a Zillean by his accent, stopped writing for a moment and looked toward the window.")),
            new(Has("MaveBack"), "\"Wehzek forces will leave the Rizian city of Mave Nortus.\""),
            new(Has("Commission"), "\"A joint commission will mark the line on the ground, village by village, and settle every dispute " +
                                   "along it.\""),
            new(Has("Exchange"), "\"All prisoners of war will be exchanged at once.\""),
            new(Has("Hold"), "\"The Kingdom of Rizia will hold its prisoners until the Republic of Wehlen has kept its word.\"",
                (Smolak, "\"Trust. Such a lovely thing between neighbors.\"")),
            new(Has("Rico"), "\"Ricardus Toras will be handed over to the Republic of Wehlen, to stand trial for the bombing of Smolak " +
                             "Square.\"",
                (Narr, "Laurento read my cousin's name in the same even voice as everything else.")),
            new(Has("Rights"), "\"Wehzeks in Zille city will keep their homes and their citizenship.\""),
            new(Has("Ban"), "\"The Kingdom closes its border to the Bludish Freedom Front.\""),
            new(Has("Dmz"), "\"No soldier of either side will stand within twenty kilometers of the line.\""),
            new(Has("Consulate"), "\"The Republic of Wehlen will reopen its consulate in Zille city.\""),
            new(Has("Amnesty"), "\"No Wehzek civil servant who stayed in Zille city will be put on trial.\""),
            new(legionAmnesty, "\"There will be no reprisals against the families of the Zillean Legion.\""),
        }, "PartSign1");
        t.Line("PartSign1", Narr, "Two copies, two pens. The observer held up his stopwatch as if he were about to start a race.",
            new[] { "PartNoWin", "PartQuiet", "PartBetter" });
        t.Choice("PartNoWin", "\"Neither of us won this, Mr. President. But at least the shelling stops tonight.\"", new[] { "Sign" });
        t.Choice("PartQuiet", "I signed without a word.", new[] { "Sign" }, menu: "Sign without a word.");
        t.Choice("PartBetter", "\"A line on a map. Zille deserved better from both of us.\"", new[] { "Sign" });

        // ---- Wraclawitz: Smolak reads his own terms
        t.Line("AccLostT", Smolak, "\"There. You see how much easier this is when you stop arguing?\"", new[] { "LostRead1" },
            condition: $"{Lost} and {Is(VarTrimmed)}");
        t.Line("AccLost", Smolak, "\"There. You see? You and I can do business.\"", new[] { "LostRead1" }, condition: Lost);
        t.Line("LostRead1", Narr, "Smolak took the pages back and stood to read them aloud himself. He had plainly been looking forward " +
                                  "to it.", new[] { "LostRead2" });
        t.Line("LostRead2", Smolak, "\"The Terms of Wraclawitz, between the Republic of Wehlen and the Kingdom of Rizia.\"", new[] { "LostArt0" });
        ReadAloud(t, "LostArt", Smolak, new Clause[]
        {
            new(Has("Recognize"), "\"The Kingdom of Rizia recognizes the sovereignty of the Republic of Wehlen over the province of " +
                                  "Zille, its cities and its waters.\"",
                (Narr, "He read it slowly, and looked at me over the top of the page when he had finished.")),
            new(Has("RecognizeW"), "\"The Kingdom of Rizia recognizes the sovereignty of the Republic of Wehlen over the province of " +
                                   "Zille, and Rizian troops will leave the Zille cities they still hold within fourteen days.\"",
                (Narr, "I thought of the men in those cities, who had held them through everything, and who would now march out " +
                       "past Wehzek guns.")),
            new(Has("Reserve"), "\"The Kingdom of Rizia keeps its claim to Zille.\"",
                (Smolak, "\"A king's hobby, like stamps. Keep it, Your Majesty. It costs me nothing.\"")),
            new(Has("PayNow"), "\"The Kingdom of Rizia will pay the Republic nine billion guilders in reparations on the day of signing.\"",
                (Narr, "Nine billion. I thought of the hospitals that money would have built.")),
            new(Has("PayLater"), "\"The Kingdom of Rizia will pay the Republic nine billion guilders in reparations, in three installments.\"",
                (Narr, "Nine billion. I thought of the hospitals that money would have built.")),
            new(Has("PayNone"), "\"No reparations are owed. A generous clause, I think. Do remember it.\""),
            new(Has("Mave"), "\"Wehzek troops will leave the Rizian city of Mave Nortus.\""),
            new(Has("Pow"), "\"Rizian prisoners of war will be home before winter.\"",
                (Narr, "It was the only line in the treaty I wanted to hear twice.")),
            new(Has("Leave"), "\"Rizian families in Zille may leave with their property.\"",
                (Narr, "Leave. Not stay. I made myself listen to the end of it.")),
            new(Has("Oil"), "\"Wehzek oil will be sold to Rizia again.\""),
            new(Has("House"), "\"The house in Zille where Queen Mother Estela grew up passes to my son.\"",
                (Smolak, "\"He's terribly excited. He's already chosen the wallpaper.\"")),
            new(Has("Rico"), "\"Ricardus Toras will be handed over to the Republic, to answer for Smolak Square.\""),
            new(Has("Ban"), "\"The Kingdom closes its border to the Bludish Freedom Front.\""),
            new(Has("Rights"), "\"Every Wehzek living in Rizia will have the same rights as a Rizian.\""),
            new(Has("Dmz"), "\"No Rizian gun will stand within twenty kilometers of the border.\""),
            new(legionAmnesty, "\"There will be no reprisals against the families of the Zillean Legion. You see? I can be kind.\""),
        }, "LostSign1");
        t.Line("LostSign1", Narr, "He signed with a flourish and turned the pages toward me. The pen was still warm from his hand.",
            new[] { "LostSignQuiet", "LostSignDuty", "LostSignWarn" });
        t.Choice("LostSignQuiet", "I signed. Nobody on our side of the table applauded.", new[] { "Sign" }, menu: "Sign the treaty.");
        t.Choice("LostSignDuty", "\"As harsh as these terms are, I am obliged to accept them.\"", new[] { "Sign" });
        t.Choice("LostSignWarn", "\"Enjoy it, Mr. President. History has a long memory, and so does Rizia.\"", new[] { "Sign" });

        // ================================================================ signing
        t.Logic("Sign", new[] { "SignGas", "SignMissile", "SignInvade", "SignLib", "SignPart", "SignLost" },
            script: SignScript() + " PlaySoundEffect(\"Signing\");");
        t.Line("SignGas", Smolak, "\"There. My signature, bought at gunpoint. Enjoy your triumph, Your Majesty. I'll carry this day to my " +
                                  "grave, and you've just brought that grave a good deal closer.\"",
            new[] { "GasNote" }, condition: $"{V(VarThreat)} == \"gas\"");
        t.Line("SignMissile", Smolak, "\"Signed. Tell Azmal his rockets closed their first deal without leaving the pad. Knowing him, he'll " +
                                      "want a cut.\"",
            new[] { "AfterSign" }, condition: $"{V(VarThreat)} == \"missiles\"");
        t.Line("SignInvade", Smolak, "\"Signed. Keep your fleet on your own side of the water, Your Majesty. My beaches belong to my " +
                                     "children.\"",
            new[] { "AfterSign" }, condition: $"{V(VarThreat)} == \"invasion\"");
        t.Line("SignLib", Smolak, "\"Signed. That ink is for my soldiers, not for your crown. And tell your mother I kept her garden up. " +
                                  "Mostly.\"", new[] { "AfterSign" }, condition: Lib);
        t.Line("SignPart", Smolak, "\"Signed. A border cut straight through a province. Our grandfathers would have called it an unfinished " +
                                   "war. We call it a treaty. Civilized, aren't we?\"",
            new[] { "AfterSign" }, condition: Part);
        t.Line("SignLost", Smolak, "\"Signed. A pleasure, Your Majesty. You and I can still strike a deal. I just drive the harder bargain.\"",
            new[] { "AfterSign" }, condition: Lost);
        t.Line("GasNote", Narr, "Laurento blotted the ink with slow care. He did not congratulate me. I noticed.", new[] { "ByeLib", "ByePart", "ByeLost" });

        t.Logic("AfterSign", new[] { "LibCheer", "PartNote", "LostNote" });
        // the King's words when the war is won, as at the Treaty of Pales
        t.Line("LibCheer", Narr, "The Rizian delegation broke into applause. Even the Wehzek stewards, I noticed, did not look sorry " +
                                 "that it was over.", new[] { "LibHome", "LibOver", "LibDead" }, condition: Lib);
        t.Choice("LibHome", "\"And with that... Zille is home. Glovurius axa Rizia!\"", new[] { "LibNote" });
        t.Choice("LibOver", "\"And with that, I declare this war over.\"", new[] { "LibNote" });
        t.Choice("LibDead", "\"This is for every soldier who didn't come home to see it.\"", new[] { "LibNote" });
        t.Line("LibNote", Laurento, "\"Congratulations, Your Majesty. Twenty-five years, and it's done.\"", new[] { "ByeLib" });
        t.Line("PartNote", Laurento, "\"It isn't everything, Your Majesty. But Zille city is ours now in law, and not only in arms.\"",
            new[] { "ByePart" }, condition: Part);
        t.Line("LostNote", Laurento, "\"I know how hard this was, Your Majesty. But it's over. Now we can bury our dead.\"", new[] { "ByeLost" });

        // ================================================================ goodbyes
        t.Line("ByeLib", Narr, "When I stepped out on deck, the fishing boats of Nanta were sounding their horns one after another, a " +
                               "ragged chorus all the way back to the harbor.", new[] { "ByeLib2" }, condition: Lib,
            script: "PlaySoundEffect(\"BoatWhistle\");");
        t.Line("ByeLib2", Narr, "I stood at the rail until Smolak's launch was a speck against the Wehzek shore, and then a while longer. " +
                                "My mother's harbor was Rizian again. I wished she had been there to hear it.", new[] { "End" });
        t.Line("ByePart", Narr, "The observer clicked his stopwatch off and wrote down the time. Outside, a village boy was selling " +
                                "apples to soldiers of both armies, and charging them both the same.", new[] { "ByePart2" }, condition: Part);
        t.Line("ByePart2", Narr, "On the way out, I looked at the drawings on the wall once more. The soldier with the giant rifle had " +
                                 "been drawn smiling.", new[] { "End" });
        t.Line("ByeLost", Narr, "Wehzek flags lined every street on the drive back to the airfield. Passing the railway station, I saw a " +
                                "wall covered in chalk: the names of their men who never came home from Zille.", new[] { "ByeLost2" });
        t.Line("ByeLost2", Narr, "I knew there would be a wall like it in Rizia. I would have to stand in front of it.", new[] { "End" });
        t.End();
        t.Register();
    }

    // ------------------------------------------------------------------ the press

    private static bool On(string key) => Variables.GetBool(Term(key));

    /// <summary>The towns of the province Wehlen still holds under a border treaty (Auremina changes hands only if the treaty says so).</summary>
    private static string WehzekTowns()
    {
        var left = new List<string>();
        foreach (string town in new[] { "Auremina", "Isor", "Nanta" })
        {
            bool rizian = Variables.GetBool(ZilleOperation.CapturedVar(town)) || (town == "Auremina" && On("Aure"));
            if (!rizian)
            {
                left.Add(town);
            }
        }

        return left.Count switch
        {
            0 => string.Empty,
            1 => left[0],
            2 => left[0] + " and " + left[1],
            _ => left[0] + ", " + left[1] + " and " + left[2],
        };
    }

    private static void Publish(string kind)
    {
        string threat = Variables.GetString(VarThreat) ?? string.Empty;
        int rep = Variables.GetInt(ModReparations);
        string repText = rep >= 2 ? " Full monthly war reparations will flow from Wraclawitz for years to come." : rep == 1 ? " Monthly reparations " +
                                                                                                                    "from Wehlen will follow."
            : On("RepLump") ? " Wraclawitz clears its debt with a single indemnity on signing, nothing more." : string.Empty;
        string extras = string.Join(" ", new[]
        {
            On("Gold") ? "The Auremina bullion the Wehzek garrison hauled north must be shipped straight back." : null,
            On("GoldShare") ? "Half the Auremina bullion the Wehzek garrison carted north is bound back for the Kingdom." : null,
            On("Assets") ? "All Wehzek state holdings in Zille pass directly to the Crown." : null,
            On("Oil") ? "Wehzek crude will flow south again, at a discount Wraclawitz had no say in." : null,
            On("OilFree") ? "For a set term, Wehlen ships oil south free of charge as reparations in kind." : null,
            On("OilCoal") ? "For as long as the treaty holds, Rizia buys Wehzek oil and coal at half price." : null,
            On("Demil") ? "The Strait of Kreleck is closed to Wehzek warships forever." : null,
            On("DemilTerm") ? "For the next ten years, no Wehzek warship may sail the Strait of Kreleck." : null,
            On("Isles") ? "Rotsla and Wals, the isles in the Strait of Kreleck that the map of 1836 shows as Rizian, return to the Crown." : null,
            On("IslesWals") ? "The isle of Wals returns to Rizia, while Rotsla stays Wehzek." : null,
            On("Army") ? "Wehlen's armed forces are capped at peacetime strength for ten years." : null,
            On("Fleet") ? "Wehlen's flotilla in the Strait of Kreleck passes to the Royal Rizian Navy." : null,
            On("Market") ? "Rizian exports cross into Wehlen free of all tariffs." : null,
            On("Towns") ? "Wraclawitz will fund the rebuilding of every Rizian town its guns scarred." : null,
            On("Apology") ? "Wehlen formally concedes its occupation of Zille was unlawful and tenders an apology to the province's " +
                            "people." : null,
            On("Map") ? "Every Wehzek atlas and schoolbook must henceforth print Zille as Rizian." : null,
            On("Commission") ? "Through the Kreleck Isles, a joint commission will chart and fix the sea border." : null,
            On("Rico") ? "In a harsh concession, the King's cousin Ricardus Toras is surrendered to Wehzek justice." : null,
            On("Corridor") ? "Wehzek trains will roll across Rizia from Nanta to Sallabes untouched by customs or search." : null,
            On("Consulate") ? "The Crown lets Wehlen keep its Zille city consulate." : null,
            On("Villa") ? "President Smolak even gets the keys back to his villa in Zille." : null,
            On("Rights") && !LateState.Lost ? "No Wehzek family in Zille will lose its home or its citizenship." : null,
            On("Language") ? "The Wehzek tongue keeps its place in Zille's schools and courtrooms." : null,
            On("Amnesty") ? "Wehzek civil servants who administered Zille under the occupation are spared the dock." : null,
        }.Where(x => x != null));

        switch (kind)
        {
            case "renounced":
            case "border" when Variables.GetBool(ZilleCampaign.VarLiberated):
                NewsWire.Publish("Treaty", "RH", kind == "renounced" ? "Wehlen Renounces Zille Forever" : "Wehlen Recognizes Rizia's Border at the Strait",
                    NewsWire.P(
                        "Aboard a Wehzek ferry riding at anchor in the middle of the Strait of Kreleck, President Wiktor Smolak " +
                        "has finally set his signature to the Treaty of Kreleck. " + (kind == "renounced"
                            ? "Wehlen forfeits every last claim to Zille forever, confirming in law what Rizian arms have already " +
                              "won."
                            : "Wehlen accepts the strait as the frontier between our two states, sealing in law what Rizian arms " +
                              "already won in Zille.") + repText,
                        extras.Length > 0 ? extras : "His Majesty held fast to his terms, and Wehlen yielded.",
                        "A quarter-century after a lease whose ink should never have dried, a Rizian King has written the final " +
                        "word on Zille."));
                NewsWire.Publish("Treaty", "G", "Wehlen Signs the Treaty of Kreleck", NewsWire.P(
                    "Wehlen and Rizia have signed a treaty ending the war over Zille. Wraclawitz gives up the province" + (rep > 0 ? " and pays reparations" : string.Empty) +
                    "; prisoners of war are to go home " + (On("PowFree") ? "at once." : On("PowRansom") ? "once Wehlen ransoms its officers."
                        : On("PowSwap") ? "in an exchange, with the Rizians held in Wehlen first." : "as the treaty is honored."),
                    "In Konstantium, diplomats are already calling the settlement the harshest dictated to any Merkopan state " +
                    "since the Reclamation War. On the quay, President Smolak struck a defiant note for reporters, declaring he " +
                    "had signed \"for the mothers of Wehlen, and for no one else.\""));
                break;
            case "border":
                NewsWire.Publish("Treaty", "RH", "A Border at Last Through Zille", NewsWire.P(
                    "In a schoolhouse near Mave Nortus, under the flag of the Alliance of Nations, His Majesty and President Smolak have signed " +
                    "the Mave Nortus Treaty. The armistice line through Zille becomes the border of the Kingdom" +
                    (On("Aure") ? ", and Wehzek troops are to leave Auremina and the gold hills." : ".") + (On("MaveBack") ? " Wehlen's soldiers also " +
                                                                                                                             "vacate Mave Nortus." : string.Empty) + repText,
                    (WehzekTowns().Length > 0 ? "Not all of Zille returns. " : "Nearly all of Zille returns. ") + "What stands secure is " +
                                                                                                              "Zille city, its harbor " +
                                                                                                              "and its people, home " +
                                                                                                              "for good behind a frontier " +
                                                                                                              "no Wehzek general may " +
                                                                                                              "cross again."));
                // how much of the province the border leaves Rizian (Zille city always; Auremina may come with the treaty)
                int ours = Front.Held.Count + (On("Aure") && !Variables.GetBool(ZilleOperation.CapturedVar("Auremina")) ? 1 : 0);
                NewsWire.Publish("Treaty", "V", ours <= 1 ? "One City, Signed and Sealed" : ours == 2 ? "Half a Province, Signed and Sealed" : "Most of a Province, Signed and Sealed", NewsWire.P(
                    "Where our soldiers stood when the guns fell silent, the politicians have inked a border. On this side, families " +
                    "who remained Rizian for a generation are Rizian in law at last. Just across that line, families who longed " +
                    "for the same birthright are left under Wehzek law." +
                    (On("Families") ? " Small mercy though it is, the treaty lets them cross to visit." : string.Empty) +
                    (On("Commission") ? " A joint commission will stake the frontier village by village, so no resident is left " +
                                        "guessing whose law rules their doorway." : string.Empty),
                    "Ministers sign treaties for wall maps. This one will be read over kitchen tables on both sides of a schoolhouse."));
                NewsWire.Publish("Treaty", "G", "Rizia and Wehlen Turn the Armistice Line into a Border", NewsWire.P(
                    "The Mave Nortus Treaty fixes the border between Rizia and Wehlen along the line of contact in Zille" +
                    (On("Aure") ? ", moved north to give Auremina and its gold hills to Rizia." : ".") +
                    (WehzekTowns().Length > 0 ? " " + WehzekTowns() + (WehzekTowns().Contains(" and ") ? " remain Wehzek." : " remains Wehzek.") : string.Empty) +
                    " Alliance observers are slated to monitor the new border through its first year." +
                    (On("Oil") || On("Coal") ? " Wehzek " + (On("Oil") && On("Coal") ? "oil and coal" : On("Oil") ? "oil" : "coal") + " will cross the strait to Rizia again." : string.Empty) +
                    (On("Towns") ? " Wraclawitz will foot the bill to rebuild the Rizian towns its guns battered." : string.Empty)));
                break;
            case "accord":
                NewsWire.Publish("Treaty", "G", "Rizia and Wehlen Sign an Accord, but Leave Zille Unsettled", NewsWire.P(
                    "The Mave Nortus commission has yielded a narrow accord on prisoners and damages while leaving the border " +
                    "untouched. Rizia holds fast to its claim over all of Zille, so the province stays bisected by an armistice " +
                    "line under the gaze of two armies and an Alliance observer with a stopwatch."));
                break;
            case "recognized":
                List<string> left = Withdrawn();
                string leftWords = Front.Join(left);
                NewsWire.Publish("Treaty", "RH", "The King Signs for Peace", NewsWire.P(
                    "In Wraclawitz, His Majesty has signed the treaty that ends the war with Wehlen. Rizia recognizes Wehzek sovereignty over Zille, " +
                    "and in return the Kingdom has peace on its northern border" + (On("Mave") ? " and Mave Nortus back from Wehzek hands." : ".") +
                    (left.Count > 0 ? $" The Royal Army will withdraw from {leftWords} in proud order, its colors flying." : string.Empty),
                    "It is a hard peace. It is also the end of the funerals, and the Herald is glad of that, and makes no apology for it."));
                NewsWire.Publish("Treaty", "V", "The Price of Wraclawitz", NewsWire.P(
                    "Zille belongs to Wehlen now, signed away by the King's own hand. " +
                    (left.Count > 0 ? $"Our troops must pack up and abandon {leftWords}, ground they won and held in blood. " : string.Empty) +
                    (On("PayNow") ? "Nine billion guilders left our treasury on the spot. " :
                        On("PayLater") ? "Nine billion guilders will bleed from our treasury in installments. " : string.Empty) +
                    "A war promised as Zille's homecoming has instead closed the door on it for good.",
                    "Somewhere in Zille tonight, a family is reaching up to pull down the Rizian flag it dared hang in the window " +
                    "last spring."));
                NewsWire.Publish("Treaty", "G", "Rizia Recognizes Wehzek Zille", NewsWire.P(
                    "By signing a treaty in Wraclawitz, Rizia has formally conceded Wehzek sovereignty over Zille, bringing the " +
                    "conflict to a close on Wehlen's terms. " +
                    (left.Count > 0 ? $"Rizian forces are required to evacuate {leftWords}. " : string.Empty) +
                    "Contanan envoys framed the outcome as \"a return to the facts.\""));
                break;
            case "terms":
                NewsWire.Publish("Treaty", "G", "Rizia Signs Terms in Wraclawitz but Keeps Its Claim", NewsWire.P(
                    (On("PayNone")
                        ? "In Wraclawitz, Rizia has put its name to Wehzek terms while holding two lines: not a guilder in reparations, " +
                          "and no recognition of Wehzek sovereignty over Zille. "
                        : On("PayNow") || On("PayLater")
                        ? "In Wraclawitz, Rizia has yielded to Wehzek demands on prisoners and reparations while still withholding " +
                          "recognition of Wehzek sovereignty over Zille. "
                        : "In Wraclawitz, Rizia has signed Wehzek terms while shelving reparations for another day and withholding " +
                          "recognition of Wehzek sovereignty over Zille. ") +
                    "President Smolak mocked Rizia's claim as \"a king's hobby, like stamps.\"" + (On("Mave") ? " Wehzek forces are to " +
                                                                                                         "vacate Mave Nortus." : string.Empty)));
                break;
            default:
                NewsWire.Publish("Treaty", "G", "Talks on Zille Collapse", NewsWire.P(
                    "Peace talks between Rizia and Wehlen have broken down with no treaty in hand. President Smolak vowed to bring " +
                    "the dispute before the Alliance of Nations; Rizia's envoys departed without comment."));
                break;
        }

        if (threat == "gas")
        {
            NewsWire.Publish("TreatyThreat", "G", "Rizia Threatened Gas Attack on Wraclawitz, Diplomats Say", NewsWire.P(
                "Diplomats briefed by the Wehzek delegation say the King of Rizia threatened during the Zille talks to strike " +
                "Wraclawitz with nerve agent fitted to Derdian missiles. Tellingly, Rizian officials have yet to issue a denial.",
                "The nerve agent is reportedly of Rumburgian make; Thornbourgh has declined all comment. In Konstantium, three " +
                "delegations have already petitioned for an emergency session."));
            NewsWire.Report("TreatyThreat", SuzerainTokenName.RiziaCountryValgsland, "Valgsland Calls for Action over the Gas Threat", NewsWire.P(
                "Chancellor Hegel seized on the Wraclawitz threat without hesitation, branding it \"the moment the Rizian monarchy " +
                "showed the world what it is.\" He intends to table a sanctions motion at the next Alliance session. \"A man who " +
                "threatens a city with gas has no business wearing a crown,\" he told reporters, \"and before long he will not.\"",
                "Our embassy reports that the Valgslandian press now refers to His Majesty as \"the Gas King.\""));
            NewsWire.Report("TreatyThreat", SuzerainTokenName.RiziaCountryRumburg, "Thornbourgh Is Embarrassed", NewsWire.P(
                "Queen Beatrice's government has indicated privately that Rumburg did not supply Rizia with a nerve agent to have " +
                "it named across a negotiating table. Our ambassador was received at the Exchequer for eleven minutes."));
        }
        else if (threat == "missiles")
        {
            NewsWire.Publish("TreatyThreat", "G", "Derdian Missiles at the Negotiating Table", NewsWire.P(
                "Diplomats say Rizia's envoys made a point during the Zille talks of reminding Wehlen that Derdian missiles in " +
                "Rizian hands can reach Wraclawitz. Supreme Wiseman Jorga Azmal of Derdia welcomed the mention, calling it \"a " +
                "fine advertisement.\""));
        }
    }

    /// <summary>What a signed treaty does: every chosen term, the kind of peace it makes, and the old meeting's variables.</summary>
    private static string SignScript()
    {
        string on(string key) => Is(Term(key));
        return Set(VarSigned, "true") +
               // the kind of treaty
               $"if {Lib} then if {on("Renounce")} then {V(VarKind)} = \"renounced\" else {V(VarKind)} = \"border\" end; {V(VarPeace)} = true " +
               $"elseif {Part} then if {on("Reserve")} then {V(VarKind)} = \"accord\"; {V(VarPeace)} = false else {V(VarKind)} = \"border\"; {V(VarPeace)} = true end " +
               $"else if {on("Recognize")} or {on("RecognizeW")} then {V(VarKind)} = \"recognized\"; {V(VarPeace)} = true else {V(VarKind)} = \"terms\"; {V(VarPeace)} = false end end; " +
               // money and goods
               $"if {on("Rep2")} then {V(ModReparations)} = 3 elseif {on("Rep1")} or {on("DamThem")} then {V(ModReparations)} = 1 end; " +
               $"if {on("RepLump")} then {Add(Budget, 3)}end; " +
               $"if {on("Gold")} then {Add(Budget, 4)}elseif {on("GoldShare")} then {Add(Budget, 2)}end; " +
               $"if {on("Assets")} then {Add(Budget, 2)}end; if {on("PowRansom")} then {Add(Budget, 2)}end; " +
               $"if {on("Towns")} then {Add(Budget, 2)}{Add(Opinion, 1)}end; " +
               // oil (and coal) on the HUD line WorldModifiers keeps for the treaty: free deliveries for three turns (its _Turns
               // counter ends them), or a lasting discount; at Mave Nortus oil and coal are separate clauses and add up
               $"if {on("OilFree")} then {V(ModOil)} = 3; {V(ModOil + "_Turns")} = 3 elseif {on("OilCoal")} or ({on("Oil")} and {on("Coal")}) then {V(ModOil)} = 2 " +
               $"elseif {on("Oil")} or {on("Coal")} then {V(ModOil)} = 1 end; " +
               $"if {on("Passage")} then {V(ModStrait)} = 1 end; if {on("Market")} then {V(ModTrade)} = 1 end; " +
               $"if {on("Apology")} then {Add(Opinion, 2)}end; if {on("PowSwap")} then {Add(Opinion, 1)}end; if {on("Amnesty")} then {Add(Opinion, -1)}end; " +
               $"if {on("DamUs")} then {Add(Budget, -2)}end; if {on("PayNow")} then {Add(Budget, -3)}end; " +
               // nine billion in three installments (WorldModifiers counts the line down and ends it)
               $"if {on("PayLater")} then {V(WorldModifiers.WehlenReparations)} = -1; {V(WorldModifiers.WehlenReparations + "_Turns")} = 3 end; " +
               $"if {on("Demil")} or {on("DemilTerm")} then {Add(Authority, 1)}end; if {on("Map")} then {Add(Authority, 1)}end; if {on("Isles")} then {Add(Authority, 1)}end; " +
               $"if {on("Dmz")} then {Add(Authority, -1)}end; if {on("Corridor")} then {Add(Authority, -1)}end; " +
               $"if {on("Families")} or {on("Leave")} then {Add(Opinion, 1)}end; " +
               // Wehlen's requests
               $"if {on("Rico")} then Variable[\"RiziaDLC.Rico_Extradited\"] = true; EnableCodexEntry(\"Characters_Family_RicoToras_Extradited\") end; " +
               $"if {on("Ban")} then Variable[\"{BludishBan}\"] = true end; " +
               $"if {on("Rights")} and {Lost} then Variable[\"{WehzekRights}\"] = true end; " +
               // the old meeting's variables, read by the Alliance session, Turn 9 and the endings
               $"if {on("PowFree")} then {V(LateT8.VarPrisoners)} = \"released\" elseif {on("PowPaid")} then {V(LateT8.VarPrisoners)} = \"held\" " +
               $"elseif {on("PowRansom")} then {V(LateT8.VarPrisoners)} = \"ransomed\" elseif {on("Exchange")} or {on("PowSwap")} then {V(LateT8.VarPrisoners)} = \"exchanged\" " +
               $"elseif {on("Hold")} then {V(LateT8.VarPrisoners)} = \"held\" end; " +
               $"if {Lost} then if {on("Pow")} then {V(LateT8.VarPrisoners)} = \"released\" else {V(LateT8.VarPrisoners)} = \"held\" end end; " +
               $"if {on("PayNow")} or {on("PayLater")} then {V(LateT8.VarTerms)} = \"paid\" elseif {on("PayNone")} then {V(LateT8.VarTerms)} = \"refused\" " +
               $"elseif {Part} then {V(LateT8.VarTerms)} = \"line\" end; " +
               $"if {on("House")} then {V(LateT8.VarEstelaHome)} = true end; " +
               $"if {V(VarKind)} == \"recognized\" then {V(LateT9.VarRecognized)} = true end; " +
               $"if {Part} and {V(VarKind)} == \"border\" then {V(LateT9.VarLinePermanent)} = true end; " +
               // peace with Wehlen: Unfriendly, not Hostile (LateState holds it there)
               $"if {V(VarPeace)} == true then Variable[\"RiziaDLC.Diplomacy_Wehlen_NegotiatingPower\"] = -3 end; ";
    }
}
