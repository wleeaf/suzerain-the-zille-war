using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.Talk;

namespace ZilleWar;

/// <summary>
/// Vanilla Turn 6 adjusted for the Zille war. Turn 6 is where the vanilla Pales crisis breaks out, so it is the
/// first "two wars at once" turn: the council meeting, the night council, the Duke's calls, the general staff
/// briefing and the balcony speech all learn that Rizia is already fighting Wehlen in the north. Peacetime lines
/// (Wehlen backing Rizia at the AN, "the restoration of Zille" as a future task, "our peaceful nation") get
/// war variants in each character's voice. News that lists Wehlen among Rizia's backers is replaced.
/// NOTE: Phase III is the first scene of Turn 6, so from the council (step 3) on the war is already over. The Active variants
/// below are reachable only if a war were still running; the post-war texts are the Over/Lib/Part/Lost ones (see AuditT6).
/// </summary>
internal static class EarlyT6
{
    // ---- variables other modules can read
    /// <summary>"zille" | "pales" | "both": the King's answer to Taddeus at the Pales staff briefing.</summary>
    public const string VarWarPriority = "ZilleWar.E6_WarPriority";
    /// <summary>Wehlen spoke against Rizia at the Aureus arbitration (its vote lost, as an enemy).</summary>
    public const string VarWehlenVotedAgainst = "ZilleWar.E6_WehlenVotedAgainst";
    /// <summary>Valgsland's voice counted for Rizia at the Aureus arbitration (a war game only).</summary>
    public const string VarValgslandArbitration = "ZilleWar.E6_ValgslandArbitration";
    /// <summary>The King told the generals to spare Zille's old harbor quarter (Estela's sanctuary).</summary>
    public const string VarSpareOldQuarter = "ZilleWar.E6_SpareOldQuarter";
    /// <summary>"paid" | "refused" | "caleqabiz": Alvarez's price for the strait, asked at the Aureus deal signing.</summary>
    public const string VarAlvarezGasPrice = "ZilleWar.E6_AlvarezGasPrice";
    /// <summary>Lucita Azaro was arrested while the Zille war was being fought.</summary>
    public const string VarLucitaArrestedMidWar = "ZilleWar.E6_LucitaArrestedMidWar";

    private const string AskedWehlenSuspect = "ZilleWar.E6_Asked_WehlenSuspect";
    private const string AskedSmolakTaunt = "ZilleWar.E6_Asked_SmolakTaunt";
    private const string AskedNorthSpeech = "ZilleWar.E6_Asked_NorthSpeech";
    private const string AlvarezAsideDone = "ZilleWar.E6_AlvarezAsideDone";

    // news/report guards
    private const string NewsANRuling = "ZilleWar.E6_News_ANRuling";
    private const string NewsBuildup = "ZilleWar.E6_News_Buildup";
    private const string NewsLespiaBothSides = "ZilleWar.E6_News_LespiaBothSides";
    private const string NewsSmolakLespia = "ZilleWar.E6_News_SmolakLespia";
    private const string ReportAzaroOfficers = "ZilleWar.E6_Report_AzaroOfficers";

    // ---- speakers
    private const string Lucita = "Lucita Azaro";
    private const string Taddeus = "Taddeus Azaro";
    private const string Carlos = "Carlos Robles Azaro";
    private const string Hugo = "Hugo Toras";
    private const string Laurento = "Laurento Esquibel";
    private const string Elena = "Elena Werner";
    private const string Estela = "Estela Toras";
    private const string Vina = "Vina Toras";
    private const string Sal = "Sal Ignacius";
    private const string Axel = "Axel Reinhart";
    private const string Titus = "Titus Gordion";
    private const string Alvarez = "Patricio Alvarez (R)";

    // ---- Lua conditions
    private static readonly string Active = WarFlags.LActive;
    private static readonly string Declared = WarFlags.LDeclared;
    // Active is recomputed at step start, while Liberated/Defeated/Ceasefire can flip mid-step (an operation or a ceasefire
    // during the step). The outcome conditions exclude Active so a variant group never shows two versions at once.
    private static readonly string Liberated = $"{WarFlags.L(WarFlags.Liberated)} and {WarFlags.LNot(WarFlags.Active)}";
    private static readonly string Defeated = WarFlags.L(WarFlags.Defeated);
    private static readonly string Ceasefire = WarFlags.L(WarFlags.Ceasefire);
    private static readonly string LostOrStopped =
        $"({Defeated} or {Ceasefire}) and {WarFlags.LNot(WarFlags.Active)} and {WarFlags.LNot(WarFlags.Liberated)}";
    private const string LespiaDeal = "((Variable[\"ZilleWar.Lever_Lespia\"] or 0) > 0 and Variable[\"ZilleWar.Lespia_Withdrawn\"] ~= true)";
    private const string PalesWarComing =
        "(Variable[\"RiziaDLC.Pales_War\"] == true or Variable[\"RiziaDLC.Diplomacy_Pales_PrepareForWar\"] == true or Variable[\"RiziaDLC.Diplomacy_Pales_DeclareWar\"] == true)";

    /// <summary>Lespia holds a grudge (grievance, MITZ betrayal, broken promise) or the strait patrols were lax: no claim that the strait was held shut.</summary>
    private static readonly string LespiaCold =
        $"(Variable[\"{SupplyWar.VarLespiaGrievance}\"] == true or Variable[\"RiziaDLC.MITZ_ScrewedOverLespia\"] == true or " +
        $"Variable[\"{EarlyT5.VarLespiaBetrayed}\"] == true or Variable[\"ZilleWar.Lespia_StraitThin\"] == true)";
    private static bool LespiaColdNow =>
        Variables.GetBool(SupplyWar.VarLespiaGrievance) || Variables.GetBool("RiziaDLC.MITZ_ScrewedOverLespia") ||
        Variables.GetBool(EarlyT5.VarLespiaBetrayed) || Variables.GetBool("ZilleWar.Lespia_StraitThin");

    private static string NotSet(string v) => $"Variable[\"{v}\"] ~= true";

    /// <summary>Lespia closed the strait for nothing, its price paid with the Ramiro file (SupplyAlvarez Free / CFree).</summary>
    private const string HushedFree = "Variable[\"ZilleWar.Ramiro_ConfrontOutcome\"] == \"free\"";

    /// <summary>The cold part of Lespia's mood comes from the Meftiem (the MITZ vote), not only a grievance or thin patrols.</summary>
    private const string Meftiem = "(Variable[\"RiziaDLC.MITZ_ScrewedOverLespia\"] == true or Variable[\"ZilleWar.E5_LespiaBetrayed\"] == true)";

    /// <summary>Nil-safe increment of a vanilla number.</summary>
    private static string Inc(string v, int d) => $"Variable[\"{v}\"] = (Variable[\"{v}\"] or 0) + ({d}); ";

    public static void Register()
    {
        foreach (string v in new[]
                 {
                     VarWarPriority, VarWehlenVotedAgainst, VarValgslandArbitration, VarSpareOldQuarter, VarAlvarezGasPrice, VarLucitaArrestedMidWar,
                     AskedWehlenSuspect, AskedSmolakTaunt, AskedNorthSpeech, AlvarezAsideDone,
                     NewsANRuling, NewsBuildup, NewsLespiaBothSides, NewsSmolakLespia, ReportAzaroOfficers,
                 })
        {
            Variables.Register(v);
        }

        CouncilMeeting();
        IndividualSupport();
        NightCouncil();
        PostIncidentMeeting();
        BorderInvestigation();
        LucitaUpdate();
        DealSigning();
        DukeWarCall();
        GeneralStaff();
        Cemetery();
        BalconyIntro();
        Balcony();
        ReligionBriefing();

        // Geopolitico's Aureus ruling lists Wehlen among Rizia's backers; at war we publish our own copy.
        Vanilla.HideNews("Turn06_G_ANFavoursRiziaNavy", () => Variables.GetBool(WarFlags.Declared));
        Vanilla.HideNews("Turn06_G_ANFavoursRiziaNoNavy", () => Variables.GetBool(WarFlags.Declared));
        // The build-up story ignores the army already fighting in the north.
        Vanilla.HideNews("Turn06_G_RiziaMilitaryBuildup", () => Variables.GetBool(WarFlags.Active));
    }

    // ================================================================== c361 Council meeting (AN ruling, Pales choice)

    private static void CouncilMeeting()
    {
        var t = new Talk("Rizia/Turn 6/A_CouncilMeeting", "ZilleWar.E6.Council.");

        // [39] decides whether Wehlen backs Rizia at the arbitration. A country at war with us does not: it speaks against us,
        // which costs us its vote and nothing more (like Lespia and the ATO behind Pales, an opponent adds no point to Pales).
        // Valgsland's voice counts here instead (see below).
        Vanilla.Require("Rizia/Turn 6/A_CouncilMeeting", 40, WarFlags.LPeace);
        t.Logic("WehlenAgainst", new[] { "#42" }, condition: Declared, hooks: From(39),
            script: Set(VarWehlenVotedAgainst, "true") + Set("RiziaDLC.Diplomacy_Wehlen_Arbitration_Support", "false") +
                    Set(VarValgslandArbitration, "true") + Inc("RiziaDLC.Arbitration_TotalSupport", 1));

        // In a war game the arbitration counts three things vanilla leaves out (only in a war game: peace games stay vanilla):
        // - Valgsland: Hegel argues Rizia's reading of ANDOR at the committee (his Turn 5 call), against Pales and its ATO backers.
        //   Wehlen's vote is gone with the war; Valgsland's takes its place (one point).
        // - Morella: a Meftiem deal struck with Saltana at Cavette (a renegotiated split, or a nationalization that left Morella a
        //   share) earns her voice, whatever her standing (vanilla [30] wants standing 1 or her support bought at the Meftiem).
        // - Derdia: Jorga Azmal always backs Rizia's claim in a war game (vanilla [37] wants standing 2 or his support bought).
        // (Valgsland's point is counted in WehlenAgainst above, the war game's branch at [39].)
        string morellaVanilla = "(Variable[\"RiziaDLC.Diplomacy_Morella_NegotiatingPower\"] >= 1 or Variable[\"RiziaDLC.MITZ_Demand_PalesANSupport\"] == true)";
        string cavetteDeal = "(" + string.Join(" or ", new[]
        {
            "MITZ_Renegotiation_SameShare", "MITZ_Renegotiation_LargerShare", "MITZ_Renegotiation_SmallerShare", "MITZ_Renegotiation_SameShareNoLespia",
            "MITZ_Nationalization_SmallerShare", "MITZ_Nationalization_LargerShare",
        }.Select(v => $"Variable[\"RiziaDLC.{v}\"] == true")) + ")";
        t.Logic("MorellaDeal", new[] { "#32" }, condition: $"{Declared} and not {morellaVanilla} and {cavetteDeal}", hooks: From(29));
        string derdiaVanilla = "(Variable[\"RiziaDLC.Diplomacy_Derdia_NegotiatingPower\"] >= 2 or Variable[\"RiziaDLC.Diplomacy_Derdia_ANSpeech_MakeHappy\"] == true " +
                               "or Variable[\"RiziaDLC.Decision_Turn05_DerdiaANSupport_Given\"] == true)";
        t.Logic("DerdiaFaith", new[] { "#33" },
            condition: $"{Declared} and not {derdiaVanilla}",
            hooks: From(36));

        // The King has just ordered preparations to invade Pales, with the army already fighting in Zille.
        t.Line("TwoFronts1", Lucita,
            "\"Hold on, Your Majesty, before I go. Our northern divisions are already stretched across Zille. Open the Alca front " +
            "now, and I am parrying Wehlen with one arm while swinging at Pales with the other.\"",
            new[] { "TwoFronts2" }, condition: Active, hooks: From(747));
        t.Line("TwoFronts2", Elena,
            "\"One war fits in the royal ledger, Your Majesty. Two do not. Something is going to break in the treasury, and I " +
            "would rather pick what breaks than let the bills pick for us.\"", new[] { "TwoFronts3" });
        t.Line("TwoFronts3", Laurento,
            "\"President Smolak must be popping corks already. Every Rizian boot marching south is one less in Zille, and he can " +
            "count.\"",
            new[] { "TwoFronts4" });
        t.Line("TwoFronts4", Hugo,
            "\"Or Smolak learns Rizia can fight two fronts and win both. Your father never managed it. To my mind, that is reason " +
            "enough to try.\"",
            new[] { "TwoFronts5" });
        t.Line("TwoFronts5", Lucita,
            "\"The general staff will draft plans for both. Just do not keep them guessing on which front comes first, Your Majesty. " +
            "Not for long.\"",
            new[] { "#748", "#749", "#750" });

        // The blockade order: "If they fire at us, we will declare war."
        t.Line("Stretched", Lucita,
            "\"Fair warning, though: our ships are already pulled taut between the Aureus field and the Zille coast. Should Pales " +
            "open fire, I have no spare squadron waiting in reserve.\"",
            new[] { "#573" }, condition: Active, hooks: From(554));
        t.Register();
    }

    // ================================================================== c364 AN individual support

    private static void IndividualSupport()
    {
        var t = new Talk("Rizia/Turn 6/AN Individual Support", "ZilleWar.E6.ANSupport.");
        // [21] "Chancellor Hegel of Valgsland made an especially heartfelt plea to uphold the original interpretation of ANDOR,
        // without mentioning Rizia by name": in a war game he says why, and that it was no favor.
        t.Variant("Hegel", 21, new[] { 19, 20 }, Declared, Laurento,
            "\"Chancellor Hegel argued for the original reading of ANDOR with real feeling, and never once said the word Rizia. " +
            "He made a point of telling the press that Valgsland's embargo stands. He wasn't helping us. He was making sure Pales " +
            "and its ATO friends didn't win.\"", new[] { "#22" });
        t.Line("Wehlen", Laurento,
            "\"Wehlen's delegates, to nobody's surprise, voted down anything with Rizia's crest on it. Their envoy even lectured " +
            "the committee that we had no business redrawing maps with tanks.\"",
            new[] { "#16" }, condition: Declared, hooks: From(13));
        t.Line("LespiaBothWays", Laurento,
            "\"Prime Minister Alvarez sided with Pales anyway, I see. Selling us the strait in the north while backing Reinhart " +
            "in the south. Classic Alvarez, really.\"",
            new[] { "#29", "#30" }, condition: $"{Active} and {LespiaDeal} and not {LespiaCold}", hooks: From(28));
        t.Line("LespiaBothWaysOver", Laurento,
            "\"Prime Minister Alvarez voted with Pales regardless. He sold us the strait while our army was in Zille, then turned " +
            "right around to back Reinhart in the south. Classic Alvarez.\"",
            new[] { "#29", "#30" }, condition: $"{AuditT6.Over} and {LespiaDeal} and not {LespiaCold} and not ({HushedFree})", hooks: From(28));
        t.Line("LespiaBothWaysFree", Laurento,
            "\"Prime Minister Alvarez still voted with Pales, naturally. Handed us the strait for free while our army was in Zille, " +
            "just to keep Mr. Ramiro out of the press, and now he rallies behind Reinhart in the south. I cannot say I am surprised.\"",
            new[] { "#29", "#30" }, condition: $"{AuditT6.Over} and {LespiaDeal} and {HushedFree}", hooks: From(28));
        t.Line("LespiaBothWaysCold", Laurento,
            "\"Prime Minister Alvarez sided with Pales all the same. He pledged us the strait, sulked through keeping it after " +
            "the Meftiem, and now backs Reinhart in the south. Really, who expected better?\"",
            new[] { "#29", "#30" }, condition: $"{AuditT6.Over} and {LespiaDeal} and {LespiaCold} and {Meftiem} and not ({HushedFree})", hooks: From(28));
        t.Line("LespiaBothWaysSour", Laurento,
            "\"Prime Minister Alvarez sided with Pales all the same. He pledged us the strait, sulked through holding up his end, " +
            "and now backs Reinhart in the south. Really, who expected better?\"",
            new[] { "#29", "#30" }, condition: $"{AuditT6.Over} and {LespiaDeal} and {LespiaCold} and not {Meftiem} and not ({HushedFree})", hooks: From(28));
        t.Register();
    }

    // ================================================================== c359 Night council after the Pales incident

    private static void NightCouncil()
    {
        var t = new Talk("Rizia/Turn 6/SnO_Incident", "ZilleWar.E6.Night.");

        // On the way to the chambers.
        t.Choice("Titus", "\"Titus, tell me straight. Is it Zille? Did something break at the front?\"", new[] { "TitusA" },
            condition: Active, hooks: From(19));
        t.Line("TitusA", Titus,
            "\"Not from what I heard, Your Majesty. Word came from the south, nothing more. They kept the rest quiet.\"", new[] { "#142" });

        // The suspects: nobody mentions the one man who gains most from a second front.
        t.Choice("Wehlen", "\"What about Wehlen? Nobody needs us tied up on a second front more than Smolak.\"", new[] { "Wehlen1" },
            condition: $"{Active} and {NotSet(AskedWehlenSuspect)}", script: Set(AskedWehlenSuspect, "true"), hooks: From(175));
        t.Line("Wehlen1", Lucita,
            "\"Sounds just like him. Smolak cannot beat us in Zille, so he wants us bleeding somewhere else.\"", new[] { "Wehlen2" });
        t.Line("Wehlen2", Hugo,
            "\"Wehzek troops down at the River Alca? I hardly think so. Whoever lit this fuse, though, Smolak will be first to " +
            "applaud them.\"",
            new[] { "Wehlen3" });
        t.Line("Wehlen3", Laurento,
            "\"Or Pales is betting our hands are too full in the north to strike back. Either way, Your Majesty, someone is taking " +
            "our measure tonight.\"",
            new[] { "#175" });
        t.Register();
    }

    // ================================================================== c358 Meeting with the Duke after the incident

    private static void PostIncidentMeeting()
    {
        const string conv = "Rizia/Turn 6/SnO_PalesPostIncidentMeeting";
        var t = new Talk(conv, "ZilleWar.E6.Duke.");
        string[] after257 = { "#240", "#238", "#258", "#244" };

        // "Do you think Pales can stand against Rizia?"
        t.Variant("StandActive", 257, new[] { 239 }, Active, Axel,
            "\"You already have one war burning in the north, Your Majesty. Rizian boys are dying in Zille over a lease your father " +
            "signed. Are you truly eager to bleed on the Alca too?\"", after257);
        t.Variant("StandLiberated", 257, new[] { 239 }, Liberated, Axel,
            "\"I saw what your regiments did in Zille, Your Majesty. Believe me, I watched every move. Still, I am not Smolak, " +
            "and Pales is no lease.\"",
            after257);
        // A lost war can still hold Auremina, Isor or Nanta: then the army has not come home from the province.
        string heldRest = "(" + string.Join(" or ", new[] { "Auremina", "Isor", "Nanta" }.Select(c => $"Variable[\"ZilleWar.War_Objective_Captured_{c}\"] == true")) + ")";
        t.Variant("StandLost", 257, new[] { 239 }, $"{AuditT6.Lost} and not {heldRest}", Axel,
            "\"Your men only just marched back from Zille empty-handed, Your Majesty. If I stood in your shoes, I would think " +
            "twice before rushing into another war.\"", after257);
        t.Variant("StandLostHeld", 257, new[] { 239 }, $"{AuditT6.Lost} and {heldRest}", Axel,
            "\"Smolak kept the city of Zille, Your Majesty, while your troops sit behind an armistice line on whatever slice of " +
            "the province they took. In your place, I would not be eager for another war.\"", after257);
        t.Variant("StandPart", 257, new[] { 239 }, AuditT6.Part, Axel,
            "\"Part of Zille still lies behind Smolak's line, Your Majesty. Your soldiers already have a long border to guard. " +
            "Adding the Alca to their watch seems rather rash.\"",
            after257);

        // The suspects.
        t.Choice("Suspect", "\"Wehlen.\"", new[] { "Suspect1", "Suspect1Lib", "Suspect1Over" }, condition: Declared, hooks: From(464));
        t.Line("Suspect1", Axel,
            "\"Smolak? The man already has his hands full with your divisions. Still, I will give you this: nothing would delight " +
            "him more than watching us tear at each other's throats.\"",
            new[] { "Suspect2", "Suspect3" }, condition: Active);
        t.Line("Suspect1Lib", Axel,
            "\"Smolak? He barely finished losing Zille to you. I doubt he has the stomach for more. Still, watching us go for " +
            "each other's throats would make his day.\"", new[] { "Suspect2", "Suspect3" }, condition: Liberated);
        t.Line("Suspect1Over", Axel,
            "\"Smolak? The smoke has barely cleared from his fight with you. Still, I will grant you one thing: watching us go " +
            "for each other's throats would delight him.\"", new[] { "Suspect2", "Suspect3" }, condition: AuditT6.NotLib);
        t.Choice("Suspect2", "\"Every division I pull south is one less staring him down. Ask yourself who profits from that.\"", new[] { "Suspect4" });
        t.Choice("Suspect3", "\"Smolak has been playing us against each other since the day he decided Zille's lease belonged " +
                             "in his pocket.\"", new[] { "Suspect4" });
        t.Line("Suspect4", Axel,
            "\"My investigators turned up no sign of Wehzek agents anywhere along the Alca, Your Majesty. Bring me proof and I " +
            "will read every page. On suspicion alone, my hands are tied.\"",
            new[] { "#779" });

        // Lespia, with proof: the Wehzek police files from Zille named a Lespian officer behind the Friendship Day bombing.
        // The files came out of the Wehzek police headquarters in Zille (SupplyVoices). Once published, they are no secret to offer.
        string files = "((Variable[\"ZilleWar.Ramiro_Found\"] == true and Variable[\"ZilleWar.Ramiro_Choice\"] ~= \"bury\") or " +
                       "Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement\"] == true or Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement\"] == true)";
        string pub = "(Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement\"] == true or Variable[\"ZilleWar.Ramiro_Choice\"] == \"publish\")";
        t.Choice("LespiaProof", "\"It would not be his first time. The Wehzek police files we seized in Zille put a Lespian officer " +
                                "behind the Friendship Day bombing. Say the word, and copies reach your desk tonight.\"",
            new[] { "LespiaProof2" }, condition: $"{Declared} and {files} and not {pub}", hooks: From(793));
        t.Choice("LespiaProofPub", "\"It is hardly his first trick. You read what we published out of Zille: a Lespian officer " +
                                   "planned the Friendship Day bombing.\"",
            new[] { "LespiaProofPub2" }, condition: $"{Declared} and {pub}", hooks: From(793));
        t.Line("LespiaProofPub2", Narrator, "Reinhart held his tongue a long beat. I watched his eyes narrow, and when he spoke " +
                                            "again, the irony was gone.", new[] { "LespiaProofPub3" });
        t.Line("LespiaProofPub3", Axel,
            "\"I read it, Your Majesty. Everyone on the continent did. Alvarez laughs it off as a conspiracy theory, and when " +
            "your papers ran it, I chalked it up to wartime spin. Maybe I was too quick to.\"",
            new[] { "#798" }, script: "Variable[\"RiziaDLC.Diplomacy_Pales_NegotiatingPower\"] = (Variable[\"RiziaDLC.Diplomacy_Pales_NegotiatingPower\"] or 0) + 1; ");
        t.Line("LespiaProof2", Narrator, "Reinhart froze for a beat, weighing the offer. When he met my gaze again, every trace " +
                                         "of irony had left his voice.", new[] { "LespiaProof3" });
        t.Line("LespiaProof3", Axel,
            "\"The Zille bombing. Rumors reached us, yes, but I pinned them on Smolak. If those files hold what you claim, Your " +
            "Majesty, send them. Discreetly. Perla does not need to know they crossed my desk.\"",
            new[] { "#798" }, script: "Variable[\"RiziaDLC.Diplomacy_Pales_NegotiatingPower\"] = (Variable[\"RiziaDLC.Diplomacy_Pales_NegotiatingPower\"] or 0) + 1; ");
        t.Register();
    }

    // ================================================================== c371 The border investigation: arrest Lucita?

    private static void BorderInvestigation()
    {
        var t = new Talk("Rizia/Turn 6/A_BorderInvestigationResults", "ZilleWar.E6.Arrest.");
        t.Line("Hugo", Hugo,
            "\"Put her in chains now, Romus, and you lock up the woman who ran your Zille campaign. Half the officers who bled " +
            "up there carry the Azaro name.\"",
            new[] { "Laurento" }, condition: Declared, hooks: From(70));
        t.Line("Laurento", Laurento,
            "\"Shield her, and Pales will tell the whole Alliance that Rizia manufactures incidents to pick its wars. With Zille " +
            "still fresh, Your Majesty, we cannot survive that reputation.\"",
            new[] { "#71" });
        t.Register();
    }

    // ================================================================== c375 Lucita's update

    private static void LucitaUpdate()
    {
        const string conv = "Rizia/Turn 6/P_LucitaAzaroUpdate";
        var t = new Talk(conv, "ZilleWar.E6.Lucita.");

        // "I didn't want to risk further jeopardizing the return of Zille."
        t.Variant("OneWarActive", 274, new[] { 273 }, Active, Romus,
            "\"I appreciate a good fight as much as anyone, believe me. Still, one war at a time. Our boys are still in Zille.\"", new[] { "OneWarActiveA" });
        t.Line("OneWarActiveA", Lucita, "\"Smolak is certainly learning how Rizia disciplines unruly neighbors. One hard lesson " +
                                        "at a time.\"",
            new[] { "#284" });
        t.Variant("OneWarWon", 274, new[] { 273 }, Liberated, Romus,
            "\"We only just won Zille back. I had no intention of staking it on Pales.\"", new[] { "OneWarWonA" });
        t.Line("OneWarWonA", Lucita, "\"We took Zille, and Pales noticed. Why else do you think Reinhart suddenly found his manners?\"", new[] { "#284" });
        t.Variant("OneWarLost", 274, new[] { 273 }, LostOrStopped, Romus,
            "\"After Zille, the men needed breath. Not another war.\"", new[] { "OneWarLostA" });
        t.Logic("OneWarLostA", new[] { "OneWarLostA1", "OneWarLostCease", "OneWarPartA" });
        t.Line("OneWarLostA1", Lucita, "\"And Smolak would have laughed at us from Wraclawitz if we'd lost a war and then gone looking for another.\"", new[] { "#284" },
            condition: $"not ({AuditT6.Part}) and {WarFlags.LNot(WarFlags.Ceasefire)}");
        t.Line("OneWarLostCease", Lucita, "\"And Smolak would have laughed at us from Wraclawitz if we'd stopped short and then gone looking for another war.\"",
            new[] { "#284" }, condition: $"not ({AuditT6.Part}) and {Ceasefire}");
        t.Line("OneWarPartA", Lucita,
            "\"And Smolak is crouched right behind his armistice line, hoping we slip. Let him keep waiting.\"", new[] { "#284" },
            condition: AuditT6.Part);

        // "How is House Azaro feeling about the fact that we aren't at war right now?"
        t.Variant("AzaroWar", 289, new[] { 287 }, Active, Romus,
            "\"And is House Azaro coping with the hardship of fighting only one war?\"", new[] { "#291" });

        // "My house has begun to complain..."
        t.Line("AzaroComplaint", Lucita,
            "\"They grumble that Azaro regiments do the bleeding in Zille while the papers hand the glory to everyone else.\"",
            new[] { "#859" }, condition: Active, hooks: From(246));
        t.Register();
    }

    // ================================================================== c369 The Aureus deal signing

    private static void DealSigning()
    {
        const string conv = "Rizia/Turn 6/SnO_PalesDealSigning";
        var t = new Talk(conv, "ZilleWar.E6.Signing.");

        // "It is my intention that Rizia continue on the path of peaceful conflict resolution."
        t.Variant("Peace", 271, new[] { 268 }, Active, Romus,
            "\"Even while our soldiers fight to restore Zille, Rizia chooses peace wherever peace can be struck. We remain one " +
            "of Merkopa's steadiest trading partners.\"", new[] { "#273" });

        // Alvarez collects on the Strait of Kreleck once the cameras are gone (he is present when Rizia did not buy the field).
        const string alvarezHere = "Variable[\"RiziaDLC.Diplomacy_Pales_GasField_Buy\"] ~= true";
        t.Line("Aside", Narrator,
            "Once the signing wrapped and the crowd drifted toward the buffet, Alvarez slipped a hand under my elbow and guided " +
            "me to a quiet window, well out of camera range.", new[] { "Aside1" },
            condition: $"{Declared} and {LespiaDeal} and {alvarezHere} and {NotSet(AlvarezAsideDone)}",
            script: Set(AlvarezAsideDone, "true") + $"AddConversant(\"{Alvarez}\"); AddConversant(\"{Laurento}\");", hooks: From(374));
        t.Logic("Aside1", new[] { "Aside1On", "Aside1Over", "Aside1Cold", "Aside1Sour" });
        t.Line("Aside1On", Alvarez,
            "\"My admirals have been keeping the Strait of Kreleck bolted shut for you, Your Majesty. Wehzek tankers are sitting " +
            "at anchor in Wraclawitz gathering rust on your account. And today, look at that: the Aureus gas starts flowing.\"", new[] { "Aside2" }, condition: $"{Active} and not {LespiaCold}");
        t.Line("Aside1Over", Alvarez,
            "\"My admirals kept the Strait of Kreleck locked down for you while your army was busy in Zille, Your Majesty. Wehzek " +
            "tankers sat rotting at anchor in Wraclawitz on your account. And today, the Aureus gas starts flowing.\"", new[] { "Aside2" },
            condition: $"{AuditT6.Over} and not {LespiaCold}");
        t.Line("Aside1Cold", Alvarez,
            "\"My admirals kept watch over the Strait of Kreleck while your army was in Zille, Your Majesty, if not with quite " +
            "the warmth I first promised. You remember the Meftiem. I certainly do. Still, today the Aureus gas starts flowing.\"",
            new[] { "Aside2" }, condition: $"{AuditT6.Over} and {LespiaCold} and {Meftiem}");
        t.Line("Aside1Sour", Alvarez,
            "\"My admirals kept an eye on the Strait of Kreleck while your troops were in Zille, Your Majesty, though without " +
            "the warmth I once promised. Even so, today the Aureus gas starts flowing.\"",
            new[] { "Aside2" }, condition: $"{AuditT6.Over} and {LespiaCold} and not {Meftiem}");
        t.Line("Aside2", Alvarez,
            "\"Grudges do not pay the bills, Your Majesty. Invoices do. Sell Lespia six units of your Aureus share for six billion " +
            "guilders, between friends?\"",
            new[] { "Pay", "Caleqabiz", "PaidMoney", "RamiroFree", "RamiroFile", "Refuse" });
        t.Choice("Pay", "\"Rizia settles its accounts, Mr. Prime Minister. Take the gas.\"", new[] { "PayA" }, cost: "-6 Energy, +2 Budget",
            script: Set(VarAlvarezGasPrice, "\"paid\"") + Inc("RiziaDLC.Resources_Energy", -6) + Inc("RiziaDLC.Resources_Budget", 2) +
                    Inc("RiziaDLC.Diplomacy_Lespia_NegotiatingPower", 1));
        t.Line("PayA", Alvarez, "\"A pleasure doing business, Your Majesty. I always knew we spoke the same language.\"", new[] { "Laurento" });
        t.Choice("Caleqabiz", "\"Lespia already took Caleqabiz for fifty years. That was your price, Prime Minister, and you shook " +
                              "on it.\"", new[] { "CaleqabizA" },
            condition: "Variable[\"ZilleWar.Lespia_Caleqabiz\"] == true",
            script: Set(VarAlvarezGasPrice, "\"caleqabiz\""));
        t.Line("CaleqabizA", Alvarez, "\"Fair enough. Never hurts a man to ask twice.\"", new[] { "CaleqabizA_n" });
        t.Line("CaleqabizA_n", Narrator, "Alvarez lifted his glass toward me without a flicker of shame.", new[] { "Laurento" });
        // the strait was paid for in guilders every turn of the war (SupplyAlvarez Money3/Money4)
        t.Choice("PaidMoney", "\"We paid Lespia in guilders every single month of that war. That was our bargain, and you took " +
                              "the money.\"", new[] { "PaidMoneyA" },
            condition: $"Variable[\"{SupplyWar.VarLespiaPaid}\"] == true and Variable[\"ZilleWar.Lespia_Caleqabiz\"] ~= true",
            script: Set(VarAlvarezGasPrice, "\"guilders\""));
        t.Line("PaidMoneyA", Alvarez,
            "\"Like clockwork, every month. Your treasury is a dream client, Your Majesty. Still, you cannot fault a man for trying " +
            "twice.\"", new[] { "Laurento" });
        // the strait was had for nothing with the Ramiro file, or the file is still in the King's safe
        t.Choice("RamiroFree", "\"We agreed to leave Mr. Ramiro buried, Prime Minister. Should I start talking?\"", new[] { "RamiroA" },
            condition: "Variable[\"ZilleWar.Ramiro_ConfrontOutcome\"] == \"free\"", script: Set(VarAlvarezGasPrice, "\"ramiro\""));
        t.Choice("RamiroFile", "\"Let us talk about Héctor Ramiro first, Prime Minister. Then see if you still want the gas.\"", new[] { "RamiroA" },
            condition: "Variable[\"ZilleWar.Ramiro_Choice\"] == \"leverage\" and Variable[\"ZilleWar.Ramiro_Confronted\"] ~= true",
            script: Set(VarAlvarezGasPrice, "\"ramiro\"") + Set("ZilleWar.Ramiro_Confronted", "true") + Inc("RiziaDLC.Diplomacy_Lespia_NegotiatingPower", -1));
        t.Line("RamiroA", Narrator, "Alvarez's smile froze right where it sat.", new[] { "RamiroA_s" });
        t.Line("RamiroA_s", Alvarez, "\"Perhaps the gas can wait for another year, Your Majesty.\"", new[] { "RamiroA_n" });
        t.Line("RamiroA_n", Narrator, "Without another glance, he drifted back toward the buffet.", new[] { "Laurento" });
        t.Choice("Refuse", "\"Six units of gas for six billion guilders? Do not dress it up as friendship, Prime Minister. Call " +
                           "it extortion.\"", new[] { "RefuseA" },
            script: Set(VarAlvarezGasPrice, "\"refused\"") + Inc("RiziaDLC.Diplomacy_Lespia_NegotiatingPower", -2));
        t.Line("RefuseA", Alvarez,
            "\"Extortion sounds so crude. I prefer 'terms'. My admirals will be crushed, Your Majesty. It gets awfully dull idling " +
            "off Kreleck.\"",
            new[] { "Laurento" });
        t.Line("Laurento", Narrator, "Laurento waited until Alvarez had stepped away, then murmured to me.", new[] { "Laurento_s" });
        t.Line("Laurento_s", Laurento, "\"Waited until the cameras cleared out. Alvarez down to the bone.\"", new[] { "#375", "#376" });
        t.Register();
    }

    // ================================================================== c368 The Duke war call

    private static void DukeWarCall()
    {
        const string conv = "Rizia/Turn 6/FPnT_DukeWarPhoneCall";
        var t = new Talk(conv, "ZilleWar.E6.DukeCall.");

        // "I'm sure I don't need to remind you of how much stronger the Rizian Armed Forces are..." -> "And?"
        t.Variant("AndActive", 56, new[] { 49, 53 }, Active, Axel,
            "\"Your army is tied up in Zille, Your Majesty. What, pray tell, is left over for me?\"", new[] { "#48" });
        t.Variant("AndLiberated", 56, new[] { 49, 53 }, Liberated, Narrator,
            "Only the hum of the line answered me for a beat.", new[] { "AndLiberated_s" });
        t.Line("AndLiberated_s", Axel, "\"I... saw what your army did in Zille. And?\"", new[] { "#48" });
        t.Variant("AndLost", 56, new[] { 49, 53 }, LostOrStopped, Axel,
            "\"Stronger? Odd, Wehlen didn't look too convinced.\"", new[] { "#48" });

        t.Choice("Smolak", "\"Wiktor Smolak thought he could pocket what belonged to us. Go ask him how that went.\"", new[] { "SmolakActive", "SmolakWon" },
            condition: $"({Active} or {Liberated}) and {NotSet(AskedSmolakTaunt)}", script: Set(AskedSmolakTaunt, "true"), hooks: From(45));
        t.Line("SmolakActive", Axel,
            "\"Last I checked, Smolak still holds part of it, and your men are still knee-deep in mud trying to pry it loose.\"",
            new[] { "#48" }, condition: Active);
        t.Line("SmolakWon", Narrator, "The line went quiet for a heartbeat.", new[] { "SmolakWon_s" }, condition: Liberated);
        t.Line("SmolakWon_s", Axel, "\"Smolak wasn't ready for you. Pales is.\"", new[] { "#48" });

        t.Variant("Begun", 78, new[] { 88 }, Active, Narrator,
            "I lowered the receiver. Just like that, the Second Pales War had begun, with Rizia fighting on two borders.", new[] { "#90" });
        t.Register();
    }

    // ================================================================== c357 The general staff briefing on the invasion of Pales

    private static void GeneralStaff()
    {
        const string conv = "Rizia/Turn 6/SnO_WarEruptionBriefing";
        var t = new Talk(conv, "ZilleWar.E6.Staff.");
        string blockade = "Variable[\"RiziaDLC.Diplomacy_Pales_Military_BlockDrillship\"] == true";

        // After Lucita: "our ground forces will be ready to cross the border within 48 hours."
        t.Line("Q1", Taddeus,
            "\"Hold off on Pales for a second, Lieutenant. The general staff needs one answer from you first, and it is not one " +
            "a soldier can give.\"",
            new[] { "Q2" }, condition: Active, hooks: From(131));
        t.Line("Q2", Carlos,
            "\"The northern army group is fully committed in Zille, Your Majesty, holding the line from Mave Nortus to the coast. " +
            "Every division we pull south thins that front, and Smolak counts our divisions just as closely as we count his.\"",
            new[] { "Q3Blockade", "Q3" });
        t.Line("Q3Blockade", Lucita,
            "\"Nor can my ships be in three seas at once. Half the fleet is tied to the Aureus field, the rest are chasing Wehzek " +
            "convoys up north. Anything I send into the Gulf of Ales leaves a hole in one or the other.\"",
            new[] { "Q3Lespia", "Q4" }, condition: blockade);
        t.Line("Q3", Lucita,
            "\"My fleet cannot guard the Strait of Kreleck and the Gulf of Ales at the same time. Shift ships south, and Wehzek " +
            "convoys will smell the gap within a week.\"", new[] { "Q3Lespia", "Q4" }, condition: $"not ({blockade})");
        t.Line("Q3Lespia", Lucita,
            "\"Lespia is plugging Kreleck for us at the moment. Even so, I would not wager a campaign on Prime Minister Alvarez's " +
            "patience.\"",
            new[] { "Q4" }, condition: LespiaDeal);
        t.Line("Q4", Taddeus,
            "\"So tell us, Your Majesty. Which war comes first?\"", new[] { "Zille", "Pales", "Both" });
        t.Choice("Zille", "\"Zille. The north keeps every man it has. Pales gets whatever is left.\"", new[] { "ZilleA" },
            script: Set(VarWarPriority, "\"zille\""));
        t.Line("ZilleA", Taddeus, "\"Pales with one hand, then. It has been done before.\"", new[] { "ZilleA_n" });
        t.Line("ZilleA_n", Narrator, "A grim smile tugged at Taddeus's mouth.", new[] { "ZilleA_s" });
        t.Line("ZilleA_s", Taddeus, "\"Usually badly. Still, it has been done.\"", new[] { "Close" });
        t.Choice("Pales", "\"Pales. Hold the north where it stands and send everything you can spare south.\"", new[] { "PalesA" },
            script: Set(VarWarPriority, "\"pales\""));
        t.Line("PalesA", Carlos,
            "\"Understood, Your Majesty. Zille shifts to the defensive, and I will wire the northern commanders to dig in and " +
            "hold.\"",
            new[] { "Close" });
        t.Choice("Both", "\"Neither comes second. We fight both.\"", new[] { "BothA" },
            script: Set(VarWarPriority, "\"both\""));
        t.Line("BothA", Taddeus, "\"Your father said the same in 1923, Lieutenant. I was there.\"", new[] { "BothA_n" });
        t.Line("BothA_n", Narrator, "Taddeus tapped the map.", new[] { "BothA_s" });
        t.Line("BothA_s", Taddeus, "\"We will not fight both at once. Zille holds, Pales breaks, then we turn north again.\"",
            new[] { "Close" });
        t.Line("Close", Narrator,
            "Aides glided around the table in hushed steps, nudging silver tokens across Zille and golden ones across Pales. I " +
            "caught the sideways glances nobody dared voice: not a soul in that room could remember Rizia fighting on two borders " +
            "at once.",
            new[] { "#261" });

        // Zille already won before the Pales war.
        t.Line("FreeNorth", Carlos,
            "\"At least we have one bright spot, Your Majesty. With Zille secured, the northern army group can march south. And " +
            "Pales knows what happened to the Wehzeks. That alone is worth a division.\"",
            new[] { "#261" }, condition: Liberated, hooks: From(131));

        // Carlos' order of battle, after the tanks.
        t.Line("Northern", Carlos,
            "\"To be clear, Your Majesty, those numbers leave out the northern army group. Those divisions are tied down in Zille, " +
            "and we cannot move them without giving up the front there.\"",
            new[] { "#414" }, condition: Active, hooks: From(410, 411, 412, 413));

        // Lucita's navy, after the submarines.
        t.Line("Subs", Lucita,
            "\"Some of those submarines are still north of the Gulf of Moridia, stalking Wehzek tankers. I can pull them south, " +
            "but Smolak will know the very day they leave.\"",
            new[] { "#449" }, condition: Active, hooks: From(446, 447));

        // Lespian destroyers in the Palesian navy, while Lespia closes Kreleck for us.
        t.Line("Customers1", Lucita,
            "\"And yes, Your Majesty, straight from the very same Lespian shipyards. Alvarez sells us the strait up north and " +
            "sells Reinhart his destroyers in the south.\"", new[] { "Customers2" }, condition: $"{Active} and {LespiaDeal}", hooks: From(167, 189));
        t.Line("Customers1Over", Lucita,
            "\"And yes, Your Majesty, straight from the same Lespian shipyards. Alvarez sold us the strait while we bled for Zille, " +
            "and kept selling Reinhart destroyers the whole time.\"", new[] { "Customers2" },
            condition: $"{AuditT6.Over} and {LespiaDeal} and not {LespiaCold} and not ({HushedFree})", hooks: From(167, 189));
        t.Line("Customers1Cold", Lucita,
            "\"And yes, Your Majesty, straight from the same Lespian shipyards. Alvarez pledged us the strait while we fought " +
            "for Zille, dragged his feet holding it, and sold Reinhart destroyers the whole time.\"", new[] { "Customers2" },
            condition: $"{AuditT6.Over} and {LespiaDeal} and {LespiaCold} and not ({HushedFree})", hooks: From(167, 189));
        // the strait was had for nothing, with the Ramiro file (SupplyAlvarez Free / CFree): nothing was sold
        t.Line("Customers1Free", Lucita,
            "\"And yes, Your Majesty, straight from the same Lespian shipyards. Alvarez handed us the strait for free during Zille " +
            "with Ramiro's file hanging over him, and kept selling Reinhart destroyers the whole time.\"", new[] { "Customers2" },
            condition: $"{AuditT6.Over} and {LespiaDeal} and {HushedFree}", hooks: From(167, 189));
        t.Line("Customers2", Taddeus, "\"Lespia never keeps allies, Lieutenant. Just customers.\"", new[] { "#177" });
        t.Register();
    }

    // ================================================================== c370 The cemetery: Estela

    private static void Cemetery()
    {
        const string conv = "Rizia/Turn 6/P_Cemetary";
        var t = new Talk(conv, "ZilleWar.E6.Estela.");

        // Pales-war branch: "...when his attention should be focused on the rightful restoration of Zille."
        t.Variant("Know77Active", 77, new[] { 76 }, Active, Estela,
            "\"I know enough: my own son already has half his army fighting in Zille, and still went hunting for a second war " +
            "in the south.\"", new[] { "#78" });
        t.Variant("Know77Won", 77, new[] { 76 }, Liberated, Estela,
            "\"I know my son finally brought Zille home, and before the dust even settled, went chasing after another war.\"", new[] { "#78" });
        t.Variant("Know77Lost", 77, new[] { 76 }, LostOrStopped, Estela,
            "\"I know my son couldn't finish his war in Zille, and now he's betting a second one in Pales will make the country " +
            "forget.\"",
            new[] { "#78" });

        t.Variant("See257Active", 257, new[] { 256 }, Active, Estela,
            "\"I see a son who hasn't even finished his war in Zille, already itching to start another in Pales.\"", new[] { "#258" });
        t.Variant("See257Over", 257, new[] { 256 }, WarFlags.L(WarFlags.Over), Estela,
            "\"I see a son who already had his war over Zille, and somehow still hasn't had his fill of it.\"", new[] { "#258" });
        t.Variant("Zille255", 255, new[] { 622 }, Active, Estela,
            "\"Your men are still fighting in Zille, Romus! Finish that mess before you go after Pales!\"", new[] { "#259" });
        t.Variant("Zille623", 623, new[] { 98 }, Active, Estela,
            "\"Counting on divine intervention alone is folly, darling. And speaking of sense, you still have a war burning in " +
            "Zille. End it before you start on Pales.\"",
            new[] { "#259" });

        // No Pales war: the Zille vows become present tense.
        t.Variant("Vow182", 182, new[] { 82 }, Active, Romus,
            "\"Our soldiers are fighting in Zille right now. He gave it away like nothing, and I mean to undo that mistake.\"", new[] { "#502" });
        t.Variant("Vow261", 261, new[] { 266 }, Active, Romus,
            "\"Our men are fighting for Zille right now. Whatever he gave away, I'll bring back.\"", new[] { "#271" });
        t.Variant("Vow262", 262, new[] { 265 }, Active, Romus,
            "\"Our soldiers are bleeding for Zille right now. God willing, I'll win back what he gave away.\"", new[] { "#273" });
        t.Variant("Vow263", 263, new[] { 269 }, Active, Romus,
            "\"Surrendering Zille was one of Rizia's deepest wounds. That is why I sent our army to take it back.\"", new[] { "#272" });
        t.Variant("Vow270", 270, new[] { 268 }, Active, Romus,
            "\"Surrendering Zille was a humiliation Rizia could not endure. I went to war to tear it back, no matter what it costs.\"",
            new[] { "#274" });
        t.Variant("Won182", 182, new[] { 82 }, Liberated, Romus,
            "\"Zille flies our flag again. He gave it away like nothing, and I undid his mistake.\"", new[] { "#502" });
        t.Variant("Won261", 261, new[] { 266 }, Liberated, Romus,
            "\"Zille is back under our crown. That's my tribute to him.\"", new[] { "#271" });
        t.Variant("Won262", 262, new[] { 265 }, Liberated, Romus,
            "\"Thank God, Zille is ours at last. No better way to honor his memory.\"", new[] { "#273" });
        t.Variant("Won263", 263, new[] { 269 }, Liberated, Romus,
            "\"Surrendering Zille left a scar across this whole kingdom. That is why I marched to war for it, and why it's ours " +
            "again.\"",
            new[] { "#272" });
        t.Variant("Won270", 270, new[] { 268 }, Liberated, Romus,
            "\"Surrendering Zille was a disgrace this kingdom couldn't live with. I took it back with steel, because nothing else " +
            "worked.\"",
            new[] { "#274" });

        // Estela's grandmother and the Dastnurist sanctuary in Zille.
        // The war is over by now (Phase III plays in step 1), so the promise is asked for in hindsight: did the guns spare it?
        t.Line("SanctWon", Estela,
            "\"It's ours again, isn't it? Up on the hill above the harbor, two streets from where I was born. Did your guns leave " +
            "any of it standing?\"",
            new[] { "Spare", "NoPromise" }, condition: Liberated, hooks: From(773));
        t.Choice("Spare", "\"I told the generals to keep shells off the old harbor quarter, Mother.\"", new[] { "SpareA" },
            script: Set(VarSpareOldQuarter, "true") + Inc("RiziaDLC.Relations_Estela", 1));
        t.Line("SpareA", Estela, "\"Oh, thank you, darling.\"", new[] { "SpareA_n" });
        t.Line("SpareA_n", Narrator, "Her fingers pressed into my palm.", new[] { "SpareA_s" });
        t.Line("SpareA_s", Estela, "\"Just don't tell the generals why. They'd laugh.\"", new[] { "#774" });
        t.Choice("NoPromise", "\"I couldn't pick where the shells fell, Mother.\"", new[] { "NoPromiseA" });
        t.Line("NoPromiseA", Estela,
            "\"No. I suppose a king can't. Once the roads clear, I'll go see for myself.\"", new[] { "NoPromiseA_n" });
        t.Line("NoPromiseA_n", Narrator, "Her gaze slipped past my shoulder and stayed there.", new[] { "#774" });
        t.Line("SanctLost", Estela,
            "\"And I suppose I'll never lay eyes on it again. Not while Smolak's banner still hangs over that harbor.\"",
            new[] { "#774" }, condition: AuditT6.Lost, hooks: From(773));
        t.Line("SanctPart", Estela,
            "\"It fell on our side of the line, didn't it? Up on the hill above the harbor, two streets from where I was born. " +
            "Did your guns leave any of it standing?\"",
            new[] { "Spare", "NoPromise" }, condition: AuditT6.Part, hooks: From(773));
        t.Register();
    }

    // ================================================================== c373 Before the balcony speech (family)

    private static void BalconyIntro()
    {
        const string conv = "Rizia/Turn 6/Intro Section";
        var t = new Talk(conv, "ZilleWar.E6.Intro.");
        t.Variant("Crucible", 4, new[] { 1 }, Active, Hugo,
            "\"One war tests a king, Romus. Two will either break you or make you. Even Queen Lyza never fought on both borders " +
            "at once. Survive both, and nobody will dare question House Toras again.\"", new[] { "#5", "#6", "#31", "#42", "#9" });
        t.Variant("Burden", 21, new[] { 23 }, Active, Vina,
            "\"Two wars, Father. Brenas is still burying its sons for Zille, and now Cardesse gets its turn. You chose this, so " +
            "you'll have to carry the weight of it.\"",
            new[] { "#74" });
        t.Variant("Again", 105, new[] { 104 }, Active, Estela,
            "\"Valero signed Zille away and bled an army dry in Pales. Look at me, Romus. Don't you dare lose both.\"",
            new[] { "#106" });
        t.Variant("AgainWon", 105, new[] { 104 }, Liberated, Estela,
            "\"You brought Zille home. Now look at me, Romus. Don't let Pales beat us a second time.\"", new[] { "#106" });
        t.Register();
    }

    // ================================================================== c372 The balcony speech

    private static void Balcony()
    {
        const string conv = "Rizia/Turn 6/A_PalaceBalconySpeech";
        var t = new Talk(conv, "ZilleWar.E6.Balcony.");

        // "Wehlen, despite years of alliance, refrained from standing by us when it mattered most."
        t.Variant("WehlenPart", 200, new[] { 51 }, AuditT6.Part, Romus,
            "\"Wehlen, still clinging to part of Zille behind an armistice line, stood against us yet again. They will not hold " +
            "it forever.\"",
            new[] { "#341" });
        t.Variant("Wehlen", 200, new[] { 51 }, $"{Declared} and not ({Liberated}) and not ({AuditT6.Part})", Romus,
            "\"Wehlen, keeping our people in Zille under its boot, stood against us once again. That occupation will not last.\"",
            new[] { "#341" });
        t.Variant("WehlenWon", 200, new[] { 51 }, Liberated, Romus,
            "\"Wehlen, driven from Zille, barked against us in Konstantium. Let them. Their words have no more bite than their " +
            "army did.\"",
            new[] { "#341" });

        // "Our peaceful nation now faces war, imposed by our southern neighbor."
        t.Variant("Peaceful", 88, new[] { 90, 91, 92, 93, 94 }, Active, Romus,
            "\"While our men still fight to bring Zille home, our southern neighbor has forced a second war upon us.\"",
            new[] { "#148" });

        // A topic among "other subjects": the soldiers already in the north.
        t.Choice("North", "\"Up north, our regiments are already fighting to bring Zille home. Today, I ask every Rizian to shoulder " +
                          "a second burden.\"",
            new[] { "NorthA" }, menu: "Speak of the soldiers in Zille.",
            condition: $"{Active} and {NotSet(AskedNorthSpeech)}", script: Set(AskedNorthSpeech, "true"), hooks: From(157));
        t.Line("NorthA", Romus,
            "\"Both Wiktor Smolak and Axel Reinhart mistook Rizian patience for fear. Two borders, one kingdom. We will settle " +
            "with them both.\"",
            new[] { "NorthB" });
        t.Line("NorthB", Narrator,
            "A roar broke over the palace gardens and echoed off the stone behind me. Listening from the rail, I knew the louder " +
            "cheer had been for Zille, not Pales.",
            new[] { "#442" }, script: Inc("RiziaDLC.Turn06_WarSpeech_Impact", 1));
        t.Choice("NorthWon", "\"Our army has already brought Zille back to the Crown. What those men did to Wehlen in the north, " +
                             "they will do again in the south.\"",
            new[] { "NorthWonA" }, menu: "Speak of the victory in Zille.",
            condition: $"{Liberated} and {NotSet(AskedNorthSpeech)}", script: Set(AskedNorthSpeech, "true"), hooks: From(157));
        t.Line("NorthWonA", Narrator,
            "They drowned out the rest of my sentence before it left my lips. \"Zille! Zille!\" I had to wait at the lectern until " +
            "the chant broke.",
            new[] { "#442" }, script: Inc("RiziaDLC.Turn06_WarSpeech_Impact", 1));
        t.Choice("NorthPart", "\"Our men won back Zille city, and they still hold their watch on the armistice line. Today, I " +
                              "ask this kingdom to shoulder a second burden.\"",
            new[] { "NorthPartA" }, menu: "Speak of the soldiers in Zille.",
            condition: $"{AuditT6.Part} and {NotSet(AskedNorthSpeech)}", script: Set(AskedNorthSpeech, "true"), hooks: From(157));
        t.Line("NorthPartA", Narrator,
            "The crowd erupted, and the roar swelled higher still the moment I read out the regiments that had taken Zille city.",
            new[] { "#442" }, script: Inc("RiziaDLC.Turn06_WarSpeech_Impact", 1));
        t.Choice("NorthLost", "\"Good Rizian men gave all they had for Zille. I refuse to let their blood be forgotten, and I " +
                              "ask that same courage of us today.\"",
            new[] { "NorthLostA" }, menu: "Speak of the fallen of Zille.",
            condition: $"{AuditT6.Lost} and {NotSet(AskedNorthSpeech)}", script: Set(AskedNorthSpeech, "true"), hooks: From(157));
        t.Line("NorthLostA", Narrator, "A heavy hush fell over the gardens. Then one slow clap caught, spread through the crowd, " +
                                       "and refused to die down.",
            new[] { "#442" }, script: Inc("RiziaDLC.Turn06_WarSpeech_Impact", 1));
        t.Register();
    }

    // ================================================================== c360 Sal and the religious briefing

    private static void ReligionBriefing()
    {
        const string conv = "Rizia/Turn 6/A_ReligionBriefing";
        var t = new Talk(conv, "ZilleWar.E6.Sal.");

        t.Variant("Context", 741, new[] { 740 }, Active, Romus,
            "\"My men are already bleeding against Wehlen in Zille, Sal. Tell me how the faith weighs what I've started.\"", new[] { "#461" });
        t.Variant("Troubles", 745, new[] { 744 }, Declared, Romus,
            "\"I don't let the generals see it, Sal, but the war for Zille sits heavy on me. Does Wruhecism justify it?\"", new[] { "#86" });
        t.Variant("Divine", 764, new[] { 763 }, Active, Romus,
            "\"Sal, how do we know whether this war with Wehlen belongs to the divine order?\"", new[] { "#109" });
        t.Variant("Discern", 768, new[] { 767 }, Active, Romus,
            "\"How are we meant to tell if this war with Wehlen measures up to the text you speak of?\"", new[] { "#488" });
        t.Variant("DivineOver", 764, new[] { 763 }, AuditT6.Over, Romus,
            "\"How can I ever be sure that our war with Wehlen stood within the divine order?\"", new[] { "#109" });
        t.Variant("DiscernOver", 768, new[] { 767 }, AuditT6.Over, Romus,
            "\"How can I tell now whether our war with Wehlen lived up to the text you speak of?\"", new[] { "#488" });

        // After the just-war doctrine.
        t.Line("Hearth", Sal,
            "\"St. Wruhec pardoned the blade drawn to guard one's own hearth, Your Majesty. He had no mercy for the blade that " +
            "forgot its scabbard. Make sure you know where Zille ends.\"", new[] { "#110" },
            condition: $"{Active} and not {PalesWarComing}", hooks: From(109, 488));
        t.Line("TwoSwords", Sal,
            "\"Even one righteous war weighs heavily on a king's soul, Your Majesty. Two is a reckoning the Almighty will demand " +
            "of you in person. Keep your answer ready.\"", new[] { "#110" },
            condition: $"{Active} and {PalesWarComing}", hooks: From(109, 488));
        t.Line("HearthOver", Sal,
            "\"St. Wruhec pardoned the blade drawn for one's own hearth, Your Majesty. Yet he insisted it return to its scabbard " +
            "once the work was done. Keep both halves of that lesson close.\"", new[] { "#110" },
            condition: $"{AuditT6.Over} and not {PalesWarComing}", hooks: From(109, 488));
        t.Line("TwoSwordsOver", Sal,
            "\"One war leaves a deep enough mark on a soul, Your Majesty, and you have already borne one this year. Weigh your " +
            "answer before reaching for a second. The Almighty will ask for it.\"", new[] { "#110" },
            condition: $"{AuditT6.Over} and {PalesWarComing}", hooks: From(109, 488));

        // Derdia: "this could anger President Smolak... and further complicate Zille's return."
        t.Variant("Azmal", 680, new[] { 703 }, Declared, Sal,
            "\"Bear in mind, Your Majesty: President Smolak is already your enemy, and Supreme Wiseman Azmal is not your friend " +
            "just yet.\"", new[] { "#714" });
        t.Register();
    }

    // ================================================================== news and reports

    public static void OnStep()
    {
        if (!GameState.IsCurrentStoryPack(SuzerainStoryPackInfo.Rizia) || (GameState.CurrentTurnNum ?? 0) < 6 || !Variables.GetBool(WarFlags.Declared))
        {
            return;
        }

        ANRuling();
        Buildup();
        LespiaBothSides();
        SmolakOnLespia();
        AzaroOfficers();
    }

    private static bool Once(string guard)
    {
        if (Variables.GetBool(guard))
        {
            return false;
        }

        Variables.Set(guard, true);
        return true;
    }

    /// <summary>The ruling's backers, as the Turn 6 council counted them (c361: Rumburg always; Morella, Derdia and, in a war
    /// game, Valgsland when they spoke for Rizia).</summary>
    private static string Backers()
    {
        var who = new List<string> { "Rumburg" };
        foreach ((string v, string name) in new[]
                 {
                     ("RiziaDLC.Diplomacy_Morella_Arbitration_Support", "Morella"), ("RiziaDLC.Diplomacy_Derdia_Arbitration_Support", "Derdia"),
                     (VarValgslandArbitration, "Valgsland"),
                 })
        {
            if (Variables.GetBool(v))
            {
                who.Add(name);
            }
        }

        return who.Count == 1 ? "Rumburg backed that position."
            : who.Count == 2 ? $"{who[0]} and {who[1]} backed that position."
            : $"{string.Join(", ", who.Take(who.Count - 1))}, and {who[^1]} all backed that position" +
              (who.Contains("Valgsland") ? ", Valgsland for reasons entirely its own." : ".");
    }

    private static void ANRuling()
    {
        bool navy = Variables.GetBool("RiziaDLCSupport.News_Turn06_G_ANFavoursRiziaNavy");
        bool noNavy = Variables.GetBool("RiziaDLCSupport.News_Turn06_G_ANFavoursRiziaNoNavy");
        if (!(navy || noNavy) || !Once(NewsANRuling))
        {
            return;
        }

        NewsWire.Publish("E6_ANRuling", "G", "Disputed Gas Field Should Be Shared, AN Rules", P(
            "The Alliance of Nations has issued its long-awaited ruling on the Aureus gas field dispute, deciding that overlapping " +
            "maritime borders entitle Rizia and Pales to an equal share of the reserves. The committee rejected Pales's claim " +
            "that Caleqabiz should not carry the same maritime radius as mainland Rizia, affirming it as part of Rizia proper. " +
            Backers(),
            (WarFlow.AtWar
                ? AnDeclaration.Route(
                    "Wehlen, fighting Rizia since the King's declaration in Konstantium, cast its vote against the ruling.",
                    "At war with Rizia since the King's declaration from his palace balcony, Wehlen was never going to back the " +
                    "ruling: it voted no.")
                : "Wehlen, fresh out of its war with Rizia over Zille, cast its vote against the ruling.") +
            " Its envoy told the committee flatly that \"a kingdom carving borders with tanks has no business asking this assembly " +
            "to draw its maps.\"",
            "While disappointment lingers in Rizia over falling short of full exploitation rights, the AN urged both capitals " +
            "to divide the field peacefully and get to work on repairing diplomatic relations." +
            (navy
                ? "\n\nThe committee saved its sharpest rebuke for the Rizian warships still patrolling near the field, condemning " +
                  "their presence as a blatant breach of international law and demanding an immediate withdrawal."
                : "")));
    }

    private static void Buildup()
    {
        if (!Variables.GetBool("RiziaDLCSupport.News_Turn06_G_RiziaMilitaryBuildup") || !Variables.GetBool(WarFlags.Active) || !Once(NewsBuildup))
        {
            return;
        }

        NewsWire.Publish("E6_Buildup", "G", "Already at War in Zille, Rizia Masses Troops on Pales Border", P(
            "Capitals across Merkopa are watching Rizia's military buildup along the Palesian frontier with undisguised alarm. " +
            "Multiple divisions have been spotted heading south in recent days, while Rizian warplanes skirt Palesian airspace " +
            "nearly every day, even as the kingdom's northern army remains tied up in its war with Wehlen over Zille.",
            "\"Nobody in Konstantium expected King Romus to open a second front while the first is still on fire,\" one diplomat " +
            "remarked to Geopolitico. \"Then again, nobody here expected him to light the first one, either.\"",
            "Both ATO and CSP have pressed Rizia for restraint. Rumburg, predictably, defended the buildup, insisting any nation " +
            "has every right to shift troops within its own borders as it pleases. Wehzek state radio greeted the news with open " +
            "relish, assuring listeners that \"every Rizian soldier sent south is one fewer who will ever reach Zille.\""));
    }

    private static void LespiaBothSides()
    {
        // The Pales war starts on Turn 6, after the Zille war has ended: past tense.
        // Whether Lespia arms Pales at all is decided at entry 48 of the war-eruption briefing (PalesIncidentPress.LespianSupport),
        // several steps after Pales_War is set: 0 = it stays out (no story), 1 = a token shipment, 2 = it arms Pales fully. Wait
        // until the level is known before spending the once-flag. EarlyT7 files its own version when this one has not run.
        if (!Variables.GetBool(WarFlags.PalesWar))
        {
            return;
        }

        int level = Variables.GetInt("RiziaDLC.War_Pales_LespianSupport");
        if (level <= 0 || Variables.GetBool("ZilleWar.E7_News_LespiaBothSides") || !Once(NewsLespiaBothSides))
        {
            return;
        }

        bool strait = Variables.GetInt("ZilleWar.Lever_Lespia") > 0 && !Variables.GetBool(SupplyWar.VarLespiaWithdrawn) && !LespiaColdNow;
        NewsWire.Publish("E6_LespiaBothSides", "G",
            level == 1
                ? (strait ? "Lespia Sends Token Armor to Pales After Guarding Kreleck for Rizia" : "A Token Shipment of Lespian Armor Reaches Pales")
                : strait ? "Lespian Shipyards Arm Pales After Lespian Navy Guarded Kreleck for Rizia" : "Lespian Armor Reaches Pales as Rizia Goes to War Again",
            P(
                level == 1
                    ? "A small shipment of Lespian armor reached Pales this year, which Lespia calls a commercial order" +
                      (strait ? ", after Lespian warships kept the Strait of Kreleck closed to the Wehzek convoys supplying Zille. " : ". ") +
                      "Having already fought Wehlen over Zille earlier this year, Rizia now faces a second neighbor with Perla's " +
                      "stamp on a handful of the crates."
                    : strait
                    ? "Lespian destroyers delivered to the Palesian navy this year now face the Rizian fleet in the Gulf of Ales, " +
                      "even after Lespian warships sealed the Strait of Kreleck against Wehzek convoys supplying Zille. By arming " +
                      "Pales while shutting the strait for Porte Drazon, Lespia managed to play both sides of Rizia's two wars."
                    : "Lespian armored vehicles and destroyers shipped to Pales in recent months now confront the Rizian army " +
                      "along the River Alca. Having fought Wehlen over Zille earlier this year, Rizia now faces a second neighbor " +
                      "supplied out of Perla.",
                "Confronted with the contradiction, a spokesman for Prime Minister Patricio Alvarez did not blink, stating that " +
                "Lespia \"honors every contract it signs, and expects its partners to honor theirs.\"",
                "Observers in Konstantium point out that LesPower's stake in the Aureus field hinges on Pales surviving this war, " +
                "while Lespia's feud with Wraclawitz made the strait an easy favor to sell. \"Alvarez has always liked having " +
                "both sides in his debt,\" one noted."));
    }

    private static void SmolakOnLespia()
    {
        if (!Variables.GetBool("SharedSupport.News_G_WehlenCondemnsLespia") || Variables.GetInt("ZilleWar.Lever_Lespia") <= 0 || Variables.GetBool(SupplyWar.VarLespiaWithdrawn) || LespiaColdNow || !Once(NewsSmolakLespia))
        {
            return;
        }

        // After a liberation Wehlen has no garrison left in Zille.
        string route = ZilleCampaign.Liberated
            ? "cutting the sea route to the garrison Wehlen once kept in Zille"
            : "cutting the sea route between the Wehzek mainland and its garrison in Zille";

        NewsWire.Publish("E6_SmolakLespia", "G", "Smolak: Lespia Lends Its Navy to Rizian Aggression", P(
            "WRACLAWITZ, WEHLEN - President Wiktor Smolak has accused Lespia of \"lending its navy to Rizian aggression,\" delivering " +
            "his fiercest tirade yet against Prime Minister Patricio Alvarez's government.",
            $"For weeks, Lespian warships have shut the Strait of Kreleck to Wehzek shipping, {(route)}. \"Perla preaches neutrality " +
            $"over breakfast and blockades our ports by afternoon,\" Smolak scoffed. \"We won't forget which flags flew over that " +
            $"strait.\"",
            "Reached for comment, Lespia's foreign ministry had none."));
    }

    private static void AzaroOfficers()
    {
        if (!Variables.GetBool("RiziaDLC.Lucita_Arrested") || !Once(ReportAzaroOfficers))
        {
            return;
        }

        bool atWar = WarFlow.AtWar;
        if (atWar)
        {
            Variables.Set(VarLucitaArrestedMidWar, true);
        }

        NewsWire.Report("E6_AzaroOfficers", "Rizia_City_Montaklar", "Azaro Officers Question Command After Duchess's Arrest", P(
            "The arrest of Duchess Lucita Azaro has caused deep unease among the officers of House Azaro who served on the Zille front. " +
            "Several regimental commanders are reported to have asked the general staff, in writing, who now speaks for " +
            (atWar ? "the war council in Porte Drazon." : "the Zille garrison."),
            "In Montaklar, Azaro retainers gathered outside the family's townhouse through the night. \"The Duchess sent our sons " +
            "north,\" one of them told reporters. \"Now the Crown has sent her to a cell. Who is running this " + (atWar ? "war?\"" : "army?\""),
            (atWar ? "General Carlos Robles Azaro has assumed day-to-day command of operations in the north"
                : ZilleCampaign.Liberated ? "General Carlos Robles Azaro has taken over the army holding Zille"
                : "General Carlos Robles Azaro has taken over the army on the armistice line") +
            " and has called on all officers to \"serve the Crown, whatever their family's grievances.\""));
    }

    private static string P(params string[] paragraphs) => string.Join("\n\n", paragraphs);
}
