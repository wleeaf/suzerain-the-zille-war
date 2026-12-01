using SuzerainModdingKit;
using static ZilleWar.Talk;
using static ZilleWar.SweepEarlyKit;

namespace ZilleWar;

/// <summary>
/// Turn 6 at home while the Zille war is fought:
/// - the polio charity match in Montaklar (c376): a minute's silence for the fallen, Azaro officers on leave, Titus's
///   Wehzek worry, Rusty's quip about workers at the front, and Rusty's offer to buy first claim on the Auremina mines;
/// - the House of Delegates results (c363, a sub-conversation of the council): Hugo reads the war into the vote;
/// - Elena's energy overview (c586, also a council sub-conversation): the army's fuel comes first;
/// - before the balcony speech (c373): Hugo's "our armies will not falter" knows where the best regiments are;
/// - the step 1 and 2 decisions (Argno strike, Konstantium media campaign, railway decline, MITZ checkpoint delays)
///   and the news and reports they enable.
/// </summary>
internal static class SweepEarlyT6Home
{
    /// <summary>"pledged" | "refused" | "later": what the King told Rusty Montoro about the Auremina mines at the match.
    /// "pledged" means RRG paid 2 Budget into the war chest for first claim on the Auremina concession.</summary>
    public const string VarRustyZilleGold = "ZilleWar.SE_Home_RustyZilleGold";

    private const string NewsRusty = "ZilleWar.SE_Home_News_RustyGold";

    private const string Football = "Rizia/Turn 6/A_Rusty_FootballGame";
    private const string Hod = "Rizia/Turn 6/HOD Results";
    private const string EnergyConv = "Rizia/Turn 6/ENERGY SITUATION/ENERGY SITUATION Conversation";
    private const string Intro = "Rizia/Turn 6/Intro Section";

    private const string Rusty = "Russello Montoro";
    private const string Titus = "Titus Gordion";
    private const string Hugo = "Hugo Toras";
    private const string Elena = "Elena Werner";

    private static readonly string AureminaHeld = WarFlags.L(ZilleOperation.CapturedVar("Auremina"));
    private static readonly string RustyUnasked = $"(Variable[\"{VarRustyZilleGold}\"] == nil or Variable[\"{VarRustyZilleGold}\"] == \"\")";

    public static void Register()
    {
        foreach (string v in new[] { VarRustyZilleGold, NewsRusty })
        {
            Variables.Register(v);
        }

        FootballMatch();
        HouseResults();
        EnergyOverview();
        BalconyIntro();
        Decisions();
        Press();
    }

    // ================================================================== c376 The charity match in Montaklar

    private static void FootballMatch()
    {
        var t = new Talk(Football, "ZilleWar.SE.Home.Football.");

        // "Any threats I should be aware of today, Titus?"
        t.Line("Titus", Titus,
            "\"We doubled the gate checks too, with the war on. Put a crowd this size in one stadium and a Wehzek agent doesn't " +
            "need to be clever.\"",
            new[] { "#48" }, condition: Active, hooks: From(43, 47));

        // Lucita and Taddeus among the Azaro nobles.
        t.Line("Officers", Narrator,
            "Several of the Azaro men around them wore uniform beneath their club scarves. By the end of the week, most of them would be " +
            "back with their regiments in the north.", new[] { "#108" }, condition: Active, hooks: From(64));

        // The opening ceremony.
        t.Line("Silence", Narrator,
            "Before she began, the announcer asked the whole stadium to stand for a minute's silence for the soldiers fallen in " +
            "Zille. Thousands rose around me, the chatter dying tier by tier until nothing filled that minute but the flags cracking " +
            "above the stands. Then she gave her speech.",
            new[] { "#485" }, condition: Declared, hooks: From(85));

        // "She spoke of rising polio numbers in Wehlen..."
        t.Variant("Polio", 499, new[] { 493 }, Active, Narrator,
            "She did not soften the figures: polio was climbing in Wehlen and among the families fleeing the fighting in Zille, " +
            "and only vaccination could keep a pandemic from crossing into Rizia.", new[] { "#497" });

        // "A cause like a war? They can't protest if they're called to the front."
        t.Variant("Front", 1098, new[] { 1087, 1088 }, Active, Romus,
            "\"A cause like the war in Zille? Hard to stage a strike from the front line.\"", new[] { "FrontA" });
        t.Line("FrontA", Rusty,
            "\"Sure. Hard to swing a pick from there, too. Half my Argno night shift got their call-up papers last month.\"", new[] { "#287" });

        // Rusty's deep pockets meet the war chest: first claim on the Auremina mines.
        t.Line("Gold1", Rusty, "\"Speaking of deep pockets, word gets around. That little war of yours up north isn't coming cheap, " +
                               "is it?\"",
            new[] { "Gold2Held", "Gold2" }, condition: $"{Active} and {RustyUnasked}", hooks: From(1100, 1120, 1124, 1073));
        t.Line("Gold2Held", Rusty,
            "\"Our boys are holding Auremina right now. Those hills are the whole reason RRG ever headed north, back before the " +
            "Wehzeks muscled into the pits. So here's my deal. RRG drops six billion guilders into your war chest today, and once " +
            "the shooting stops, RRG gets first claim on the Auremina concession.\"",
            new[] { "Pledge", "Refuse", "Later" }, condition: AureminaHeld);
        t.Line("Gold2", Rusty,
            "\"Those hills around Auremina are the whole reason RRG ever headed north, back before the Wehzeks muscled into the " +
            "pits. So here's my deal. RRG drops six billion guilders into your war chest today, and the day our boys plant the " +
            "flag over Auremina, RRG gets first claim on the concession.\"",
            new[] { "Pledge", "Refuse", "Later" }, condition: $"not ({AureminaHeld})");
        t.Choice("Pledge", "\"Done. Rizian Royal Gold gets first claim on Auremina. See that the money arrives.\"", new[] { "PledgeA" }, cost: "+2 Budget",
            script: Set(VarRustyZilleGold, "\"pledged\"") + Inc("RiziaDLC.Resources_Budget", 2));
        t.Line("PledgeA", Rusty,
            "\"Always a pleasure, Your Majesty. My accountants will be at the Treasury by Monday. Wait till Ms. Werner gets a " +
            "look at them.\"",
            new[] { "#651" });
        t.Choice("Refuse", "\"Rizian soldiers aren't dying to line your shareholders' pockets, Rusty.\"", new[] { "RefuseA" },
            script: Set(VarRustyZilleGold, "\"refused\""));
        t.Line("RefuseA", Rusty,
            "\"Course not. They're dying for Rizia. I just figured Rizia might want someone else picking up the tab for the pumps " +
            "afterward.\"",
            new[] { "#651" });
        t.Choice("Later", "\"Not yet, Rusty. The Treasury will manage on its own.\"", new[] { "LaterA" }, script: Set(VarRustyZilleGold, "\"later\""));
        t.Line("LaterA", Rusty, "\"Sure it will. Ms. Werner always pulls a rabbit out of the hat. The pumps can wait, and I'm " +
                                "a patient man. Well, moderately patient.\"", new[] { "#651" });

        // "But the results didn't count. The proper season had yet to begin."
        t.Line("Boxes", Narrator,
            "Passing the gates on the way out, I spotted a second row of collection boxes set beside the ones for polio research. " +
            "Each bore a hand-lettered sign: For the families of Zille. Even at a glance, they were fuller.",
            new[] { "#1077" }, condition: Active, hooks: From(985));
        t.Register();
    }

    // ================================================================== c363 House of Delegates results (council)

    private static void HouseResults()
    {
        var t = new Talk(Hod, "ZilleWar.SE.Home.Hod.");

        // The war counts at the polls (c366, the Turn 6 tally; [188] is the last step before RNC and RPP are compared). Phase III
        // is fought before this council, so the result is known. It moves votes class by class, so Hugo's breakdown of the
        // middle and lower classes tells the same story as the result: a liberation wins each of them over (one voter from the
        // RPP and one new one), Zille city held under an armistice the lower class, a lost war hands one of each to the RPP.
        // The overall tally (VotingCalc) moves with them, vote for vote.
        const string calc = "Rizia/Turn 6/Calculations";
        const string rnc = "RiziaDLCIsolated.Turn06_VotingCalc_RNC", rpp = "RiziaDLCIsolated.Turn06_VotingCalc_RPP";
        string V(string v) => $"(Variable[\"{v}\"] or 0)";
        string Add(string v, int n) => $"Variable[\"{v}\"] = {V(v)} + {n}; ";
        // one voter of a class from one party to the other (if that party has any), the tally with it
        string Move(string cls, string from, string to, string calcFrom, string calcTo) =>
            $"if {V($"RiziaDLCIsolated.Voting_{cls}_{from}")} > 0 then {Add($"RiziaDLCIsolated.Voting_{cls}_{from}", -1)}" +
            $"{Add(calcFrom, -1)}end; {Add($"RiziaDLCIsolated.Voting_{cls}_{to}", 1)}{Add(calcTo, 1)}";
        string Win(string cls) => Move(cls, "RPP", "RNC", rpp, rnc) + Add($"RiziaDLCIsolated.Voting_{cls}_RNC", 1) + Add(rnc, 1);
        Vanilla.AppendScript(calc, 188,
            $"if {Liberated} then {Win("MiddleClass")}{Win("LowerClass")}" +
            $"elseif {AuditT6.Part} then {Move("LowerClass", "RPP", "RNC", rpp, rnc)}" +
            $"elseif {AuditT6.Lost} then {Move("MiddleClass", "RNC", "RPP", rnc, rpp)}{Move("LowerClass", "RNC", "RPP", rnc, rpp)}end");

        // After "The RNC holds the power."
        t.Line("HoldsWar", Hugo,
            "\"The war did half our campaigning for us. Few voters with sons fighting in Zille care to change governments while " +
            "the guns are still hot.\"",
            new[] { "#257" }, condition: Active, hooks: From(249));
        // The liberation counts at the polls (c366, below): when the middle and lower classes went to the RPP anyway, it is what
        // kept the RNC in power, and Hugo says so plainly.
        string classesLost = "(Variable[\"RiziaDLCIsolated.Voting_MiddleClass_RNC\"] <= 2 or Variable[\"RiziaDLCIsolated.Voting_LowerClass_RNC\"] <= 1)";
        // (replaces [249] "All in all, I don't see anything that should concern us ... The RNC holds the power.")
        t.Variant("HoldsWonSaved", 249, new[] { 242 }, $"{Liberated} and {classesLost}", Hugo,
            "\"The RNC holds the House, Your Majesty, but make no mistake: Zille saved us, not the party. The tenements and the " +
            "workshops voted against us over bread and rent. Everyone else went to the polls with the church bells still ringing " +
            "for the liberation.\"", new[] { "HoldsWonSaved2" });
        t.Line("HoldsWonSaved2", Hugo,
            "\"Gratitude like that does not last until the next election. Whatever ails those districts, it will still be there " +
            "when the flags come down.\"", new[] { "#257" });
        t.Line("HoldsWon", Hugo,
            "\"Zille lent a welcome hand. Nothing draws voters to the polls quite like a victory.\"",
            new[] { "#257" }, condition: $"{Liberated} and not {classesLost} and Variable[\"RiziaDLC.HouseElections_RNCWinsSeats\"] ~= true",
            hooks: From(249));
        // the Coalition's landslide (vanilla [13], "over three-quarters of delegates") after a liberation
        t.Line("Landslide", Hugo,
            "\"Thank Zille for the lion's share, Your Majesty. People went to the polls with the church bells still ringing for " +
            "the liberation, past Coalition posters bearing a single photograph: our soldiers in Zille's great square.\"",
            new[] { "#83" }, condition: Liberated, hooks: From(13));
        t.Line("LandslidePart", Hugo,
            "\"Give Zille city the credit, I'd say. With the harbor back under our flag and their sons back at the table, voters " +
            "rewarded the Crown.\"",
            new[] { "#83" }, condition: AuditT6.Part, hooks: From(13));
        t.Line("HoldsLost", Hugo,
            "\"Small mercies, then. The voters held their fire over Zille. For now.\"",
            new[] { "#257" }, condition: AuditT6.Lost, hooks: From(249));
        t.Line("HoldsPart", Hugo,
            "\"The armistice earned its keep. Zille city is ours again, and their sons are coming home. For most voters, that " +
            "settles the account.\"",
            new[] { "#257" }, condition: AuditT6.Part, hooks: From(249));

        // After "The RPP has now become a real threat."
        t.Line("ThreatWar", Hugo,
            "\"Sazon's people went village to village across Brenas, reading the Zille casualty lists aloud at every stop. Ugly " +
            "business, and it worked.\"",
            new[] { "#256" }, condition: Active, hooks: From(250));
        t.Line("ThreatWon", Hugo,
            "\"Even Zille couldn't bail us out. The public saves its gratitude for the soldiers, not the Crown.\"",
            new[] { "#256" }, condition: Liberated, hooks: From(250));
        t.Line("ThreatLost", Hugo,
            "\"Zille handed them a club, of course. The RPP has been knocking on every widow's door in Brenas, asking what her " +
            "husband died for.\"",
            new[] { "#256" }, condition: AuditT6.Lost, hooks: From(250));
        t.Line("ThreatPart", Hugo,
            "\"The armistice only fed them ammunition. All across Brenas, the RPP is asking every widow why the line stopped where " +
            "it did.\"",
            new[] { "#256" }, condition: AuditT6.Part, hooks: From(250));
        t.Register();
    }

    // ================================================================== c586 Elena's energy overview (council)

    private static void EnergyOverview()
    {
        var t = new Talk(EnergyConv, "ZilleWar.SE.Home.Energy.");
        t.Line("Fuel", Elena,
            "\"Before we begin, Your Majesty, the war has thrown off every figure in this dossier. Army fuel requisitions for " +
            "the northern front have nearly doubled since the declaration, and the General Staff gets first claim on every barrel.\"",
            new[] { "#167" }, condition: Active, hooks: From(50, 51));
        t.Line("FuelOver", Elena,
            "\"Fair warning before we read further, Your Majesty: the Zille campaign is written all over these numbers. The army " +
            "burned through a full winter's fuel up north, and our depots stand first in line to be refilled.\"",
            new[] { "#167" }, condition: AuditT6.Over, hooks: From(50, 51));
        t.Register();
    }

    // ================================================================== c373 Before the balcony speech

    private static void BalconyIntro()
    {
        var t = new Talk(Intro, "ZilleWar.SE.Home.Intro.");
        // "Look at how prepared we are, Madam Queen Mother. Our armies will not falter."
        t.Variant("Prepared", 103, new[] { 107 }, Active, Hugo,
            "\"See how well prepared we stand, Madam Queen Mother. Even with our finest regiments fighting in Zille, our armies " +
            "will not falter.\"",
            new[] { "#110" });
        t.Register();
    }

    // ================================================================== decisions

    private static void Decisions()
    {
        Decision("Turn06_Decision_MalenyevistWorkersStrike", o => !IsActive ? null :
            "Work has stopped across every trade in Argno. Laborers throughout the city have walked out in solidarity, demanding " +
            "better conditions for all, regardless of profession. With the army fighting in Zille, the strike has also stalled " +
            "the railway workshops and depots that keep supply trains moving to the front. Reports point to former Rizian Royal " +
            "Gold worker Adarfo Sotelato behind the walkout, which has hit the RRG-run mines just outside the city as well. The " +
            "General Staff demands the trains be put back on the rails; the strikers reply that a kingdom able to pay for a war " +
            "can afford to treat its workers better.");
        Decision("Turn06_Decision_PublicTransportationWorse_Penalty", o => !IsActive ? null : BeforeTag(o,
            "Since the war broke out, the army has commandeered locomotives, carriages and crews for the northern front, leaving " +
            "civilian timetables in shreds."));
        Decision("Turn06_Decision_DelaysAtMITZCheckpoints_Penalty", o => !IsActive ? null : o.TrimEnd() +
            " Off the record, Morellan officials have made it clear they are combing through every truck for war materiel bound " +
            "for the Zille front.");
        Decision("Turn06_Decision_MediaCampaign", o =>
            AnDeclaration.Route(
                "Ever since the King declared war on Wehlen from the Alliance of Nations podium, Konstantium has talked endlessly ",
                "Ever since the King declared war on Wehlen from his palace balcony, a day after the Alliance session, Konstantium has talked endlessly ") +
            "of Rizia, mostly through Wehzek diplomats casting the Zille campaign as an unprovoked conquest. A serious media blitz " +
            "based in Konstantium, Kyrute, that busy crossroads of international diplomacy and lobbying, could put Rizia's side " +
            "before foreign embassies and the press and claw back some of the goodwill the declaration cost us.");
    }

    // ================================================================== press

    private static void Press()
    {
        News("Turn06_G_Decision_MediaCampaign", (s, _) => P(
                "For weeks now, Rizian diplomats and a small battalion of hired publicists have been working the corridors of " +
                "Konstantium to sell King Romus' war over Zille. Glossy pamphlets now clutter the waiting rooms of half the city's " +
                "embassies, complete with portraits of Rizian families rooted in Zille for generations and pointed reminders of " +
                "the 1927 Zille Agreement, under which Rizia lent the territory to Wehlen in thanks for helping put down the 1926 " +
                "uprising. \"Wehlen was given a loan, not a gift,\" runs one tagline. \"The loan has expired.\"",
                "Wehzek envoys have brushed the blitz aside as \"gold-plated propaganda.\" Even so, several delegations that thundered " +
                AnDeclaration.Route(
                    "against the war declaration on the Alliance of Nations floor are quietly striking a milder note behind closed doors.",
                    "against the war declaration in the Alliance of Nations hall are quietly striking a milder note behind closed doors.") +
                (s == StWon ? " As one Kyrutian official dryly observed, nothing sharpens the ink on a pamphlet quite like winning." : "")),
            _ => "Rizia Makes Its Case in Konstantium");

        News("Turn06_V_Decision_PublicTransportationWorse", (_, _) => P(
            "Somehow, King Romus has found a way to sink Rizia's public transport even deeper into the ditch. Just 36% of trains " +
            "now leave on schedule, a collapse from the 74% mark when he took the throne, and an entire rail line carrying millions " +
            "through Porte Drazon, Monqiz and every town between has simply gone dead.",
            "Railway bureaucrats are quick to blame the army for stripping away the best locomotives and veteran crews to haul " +
            "troops and shells north to Zille. Convenient, if you have a short memory: we at the Voice remember Rizians waiting " +
            "on overdue trains long before a single soldier marched on Zille.",
            "Enough excuses: when will our trains finally run on time!"), when: s => s == StActive);

        News("Turn06_RH_Decision_MalenyevistWorkerStrike_TroubleMakersDispersed", (_, _) => P(
            "In a shameful breach of public duty, Malenyevist workers in the town of Argno laid down their tools even as our soldiers " +
            "fight in Zille. Worse still, they actively blocked honest colleagues from clocking in and earning their wages.",
            "Thankfully, the Crown answered swiftly and broke the strike with force. A realm at war has no patience for idle hands, " +
            "and the men at the front cannot wait for Argno's Malenyevists to recover an appetite for work."), when: s => s == StActive);

        // "...and wished us a peaceful future": not while the guns are firing in Zille, nor as if they never had.
        Report("Turn06_Kyrute_CongratulateSuccesfulElections", (s, _) => s == StActive
            ? "The Republic of Kyrute extended its formal congratulations to the Kingdom of Rizia for holding a successful election in time " +
              "of war. It cited a desire for continued diplomatic relations with our Kingdom, and urged King Romus to seek an end to the " +
              "fighting in Zille \"through the institutions of the Alliance of Nations, which sit in Konstantium for a reason.\""
            : "The Republic of Kyrute has sent formal congratulations to the Kingdom of Rizia on holding a successful election " +
              "so soon after its war with Wehlen. Its dispatch expressed hope for enduring diplomatic ties with our Kingdom and " +
              "wished us a peaceful future, \"now that the guns in Zille have fallen silent.\"");
    }

    public static void OnStep()
    {
        if (Variables.GetString(VarRustyZilleGold) != "pledged" || !Once(NewsRusty))
        {
            return;
        }

        NewsWire.Publish("SE_Home_RustyGold", "V", "Montoro's Gold Goes to War", P(
            "Rizian Royal Gold has quietly transferred some six billion guilders to the Royal Treasury, days after its chief executive Russello Montoro " +
            "was seen sharing the royal tribune with King Romus at the charity match in Montaklar. In exchange, sources at the Treasury " +
            "tell the Voice, RRG has been promised first claim on the gold mines of Auremina " +
            (WarFlow.AtWar ? "once the fighting in Zille is over." : "now that the fighting in Zille is over."),
            (WarFlow.AtWar ? "\"Our sons are dying in Zille just so Montoro can dig his pits,\"" : "\"Our sons died in Zille just so Montoro " +
                                                                                          "can dig his pits,\"") +
            " one miner in Argno told us. RRG declined to comment, beyond a " +
            "statement that the company is \"proud to stand behind our boys at the front.\""));
    }
}
