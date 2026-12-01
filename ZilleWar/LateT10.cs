using SuzerainModdingKit;
using static ZilleWar.LK;

namespace ZilleWar;

/// <summary>
/// Turn 10, the epilogue and the endings for a Rizia that went to war over Zille. Liberation reuses vanilla's
/// "Zille returned" content (LateState sets ZilleReturn_Success); this class swaps the lines that cannot be true after
/// a war: Laurento's farewell, the Queen Mother's reproach, the Foreign Affairs folder on Zille, Angelica Sazon's
/// grievance, "Wiktor Smolak sends his regards", the Wehzek tobacco, Wehzek help against unrest, the epilogue titles
/// (the Restorer for a liberated Zille; never the Peaceful; a lost war can make the Frailer), Continued Reign's border
/// item, Estela's last years in Peaceful Power Transition and Exile, and the Civil War's Wehzek offer.
/// </summary>
internal static class LateT10
{
    private const string Executions = "Rizia/Turn 10/Executions";
    private const string Gather = "Rizia/Turn 10/HOUSES GATHER/HOUSES GATHER Conversation";
    private const string CouncilMeeting = "Rizia/Turn 10/CouncilMeeting";
    private const string Announcement = "Rizia/Turn 10/RelationshipAnnouncement";
    private const string ForeignAffairs = "Rizia/Turn 10/Foreign_Affairs/Foreign_Affairs Conversation";
    private const string Sazon = "Rizia/Turn 10/DEFAULT GATHERING SCENE/DEFAULT HOUSE SAZON CONVO";
    private const string NatDes = "Rizia/Turn 10/NATIONAL DESTABILIZATION";
    private const string Epilogue = "Rizia/Epilogue";
    private const string Continued = "Rizia/Continued Reign";
    private const string Peaceful = "Rizia/Peaceful Power Transition";
    private const string Exile = "Rizia/Exile";
    private const string CivilWar = "Rizia/Civil War";

    private const string Laurento = "Laurento Esquibel";
    private const string Narr = Talk.Narrator;
    private const string R = Talk.Romus;

    private const string VarRamiroNews = "ZilleWar.Late_News_Ramiro";
    private const string VarSazonReport = "ZilleWar.Late_Report_SazonLevies";
    private const string VarNantaReport = "ZilleWar.Late_Report_Nanta";

    public static void Register()
    {
        foreach (string v in new[] { VarRamiroNews, VarSazonReport, VarNantaReport })
        {
            Variables.Register(v);
        }

        RegisterTurn10();
        RegisterEpilogue();
        RegisterEndings();
    }

    /// <summary>One-shot news and reports that follow choices made in Turns 8 and 9.</summary>
    public static void OnStep()
    {
        if (!LateState.Declared)
        {
            return;
        }

        int turn = LateState.Turn;
        if (turn >= 8 && Variables.GetString(LateT8.VarRamiro) == "seized" && !Variables.GetBool(VarRamiroNews))
        {
            Variables.Set(VarRamiroNews, true);
            NewsWire.Publish("Late_RamiroSeized", "G", "Rizian Troops Storm Lespian Consulate in Zille", string.Join("\n\n",
                "Rizian soldiers entered Lespia's harbor-front consulate in Zille city by force and arrested Héctor Ramiro, a " +
                "Lespian political officer whom Porte Drazon accuses of masterminding the 1950 Friendship Day bombing.",
                "Lespia promptly recalled its ambassador, branding the raid \"an act of piracy against diplomatic soil.\" Kyrute " +
                "reminded both capitals of their obligations under consular immunity conventions. Rizia, notably, has said nothing " +
                "about what was in the consulate's safe."));
        }

        if (turn >= 10 && LateState.Liberated && !Variables.GetBool(VarSazonReport) && Variables.GetBool("RiziaDLC.ZilleOwnership_Brenas"))
        {
            Variables.Set(VarSazonReport, true);
            NewsWire.Report("Late_SazonLevies", "Rizia_City_Zille", "Sazon Levies Parade in Zille",
                "House Sazon's levies, many of them veterans of the Zille campaign, paraded through Zille city to mark the province's " +
                "return to Brenas. They marched under Sazon colors rather than the Crown's, and the crowd cheered Duke Sazon's " +
                "name louder than the King's. Garrison officers note that the levies kept their rifles after the war, and no order " +
                "has been issued to collect them.");
        }

        if (turn >= 10 && LateState.Liberated && !Variables.GetBool(VarNantaReport))
        {
            Variables.Set(VarNantaReport, true);
            string nanta = Variables.GetString(LateT9.VarNanta);
            // no deal, no threat and no trust (the King hung up, or never took the call): nothing happened in Nanta worth a report
            if (nanta is "deal" or "threat" or "trust")
            NewsWire.Report("Late_Nanta", "Rizia_City_Nanta", nanta == "threat" ? "Wehzek Leaflets in Nanta" : "Nanta Quiet",
                nanta == "deal"
                    ? "The last Wehzek prisoners of war crossed the strait from Nanta this week. Since then the city has been calm, and the leaflets " +
                      "that used to appear on market days have stopped. Local officials credit the King's understanding with President Smolak."
                    : nanta == "trust"
                    ? "The Wehlen-printed leaflets that previously appeared in Nanta's Wehzek quarter on market days have stopped. " +
                      "The garrison reports a calm month, and local officials credit the Crown's policy toward the city's Wehzeks."
                    : "Wehlen-printed leaflets have appeared in Nanta's Wehzek quarter, calling on \"the Wehzeks of Zille\" to " +
                      "refuse Rizian identity papers. The garrison has doubled its patrols. No one has claimed responsibility, " +
                      "though the paper is Wehzek army stock.");
        }
    }

    // ------------------------------------------------------------------ Turn 10

    private static void RegisterTurn10()
    {
        var ex = new Talk(Executions, "ZilleWar.Late.Executions.");
        Swap(ex, Executions, "Regards", 135, new[] { 113 }, R, new S(
            Ongoing: "\"With Zille's compliments.\"", Lib: "\"Zille sends its warm regards.\"", Part: "\"Take Zille's regards with you.\"",
            Lost: "\"No regards from Zille. Not after everything that place cost us.\""), new[] { "#146" });
        ex.Register();

        var g = new Talk(Gather, "ZilleWar.Late.Gather.");
        Swap(g, Gather, "Tobacco", 894, new[] { 892 }, "Russello Montoro", new S(
            Ongoing: "\"Can't import these anymore. Something about a war, I hear. Sound familiar?\"",
            Part: "\"Still can't move these at home. The army treats every truck out of Zille like it's running contraband. Don't " +
                  "worry, I'm working on it.\"",
            Lost: "\"Can't import these anymore. Something about a war we had. Sound familiar?\""), new[] { "#895" });
        g.Register();

        var c = new Talk(CouncilMeeting, "ZilleWar.Late.Council10.");
        Swap(c, CouncilMeeting, "Regret", 55, new[] { 53 }, Laurento, new S(
            Ongoing: "\"Still, it weighs on me that diplomacy never had its turn in Zille. For everyone's sake, I hope those guns " +
                     "fall silent soon.\"",
            Lost: "\"Still, it weighs on me that diplomacy never had its turn in Zille. Konstantium has a long memory, and it " +
                  "will not soon forget what we did there.\""),
            new[] { "#112" });
        // divided: the cities on each side, by name
        SweepEarlyKit.ForDivided((id, cond, ours, theirs, be) => Swap(c, CouncilMeeting, "Regret" + id, 55, new[] { 53 }, Laurento, new S(
            Part: $"\"{ours} {Are(ours)} back in our hands, while {theirs} {be} still stranded behind a line of trenches. That " +
                  $"is the hardest sort of peace to tend, and I am sorry I will not be here to help you hold it.\"",
            PartBorder: $"\"{ours} {Are(ours)} ours again, and {theirs} {be} on the other side of a treaty border. Ink or trenches, " +
                        $"that remains the hardest sort of peace to tend. I am sorry I will not be here to help you hold it.\""),
            new[] { "#112" }, when: cond));
        // a divided war whose treaty handed over the last Wehzek city (Auremina): all of Zille is ours by treaty
        Swap(c, CouncilMeeting, "RegretAll", 55, new[] { 53 }, Laurento, new S(PartBorder:
            "\"Every inch of Zille is ours, signed and sealed by treaty. Smolak put his name to it, yes, though he will nurse " +
            "the grudge. I am sorry I will not be here to help you mind that peace.\""),
            new[] { "#112" }, when: AllHeld);
        Swap(c, CouncilMeeting, "Feat", 111, new[] { 109 }, Laurento, new S(Lib:
            "\"I am a diplomat, Your Majesty; I would sooner have brought Zille home with a pen than a rifle. Still, home it is, " +
            "and I will not insult you by pretending to regret it.\""),
            new[] { "#40" });
        c.Register();

        var a = new Talk(Announcement, "ZilleWar.Late.Announcement.");
        Swap(a, Announcement, "OneJob", 353, new[] { 351 }, "Estela Toras", new S(
            Ongoing: "\"And on top of everything, my Zille is still a battlefield. Forgive me, darling, but you had one job!\"",
            Part: "\"And poor Zille carved up like a Sunday roast. Thank heaven my old street landed on the right side of the " +
                  "line, though small thanks to anyone in this room.\"",
            Lost: "\"And as if that weren't enough, you marched to war for my Zille and lost it. Honestly, darling, you had one " +
                  "job!\""), new[] { "#317" });
        a.Register();

        var f = new Talk(ForeignAffairs, "ZilleWar.Late.FA.");
        Swap(f, ForeignAffairs, "Unchanged", 227, new[] { 203 }, Narr, new S(
            Lib: "\"Rizian administrators have held Zille since the liberation. The harbor is clear of Wehzek troops, though Wraclawitz " +
                 "still lodges a fresh protest every week.\"",
            Ongoing: "\"The fighting in Zille drags on. Neither army has shifted the line in months, yet both keep bleeding men " +
                     "for it every week.\""),
            new[] { "#916" });
        // lost, not recognized: Rizia may still hold Auremina, Isor or Nanta behind the armistice line
        string notRecognized = $"not ({WarFlags.L(LateT9.VarRecognized)})";
        Swap(f, ForeignAffairs, "UnchangedLost", 227, new[] { 203 }, Narr, new S(
                Lost: "\"Zille stays in Wehzek hands. Since the war ended, President Smolak has doubled his garrison and dug fortifications " +
                      "across the hills overlooking the city.\""),
            new[] { "#916" }, when: And(notRecognized, Front.LWehzekExactly(Front.Cities)));
        foreach (List<string> heldLost in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            string held = Front.Join(heldLost);
            var wehzekLost = Front.Cities.Where(c => !heldLost.Contains(c)).ToList();
            Swap(f, ForeignAffairs, "UnchangedLost" + string.Concat(heldLost), 227, new[] { 203 }, Narr, new S(
                    Lost: $"\"Zille city itself stays under Wehzek occupation, its garrison doubled by President Smolak since the " +
                          $"war. The armistice line still cuts across the province, where {held} {Remain(held)} under our administration.\""),
                new[] { "#916" }, when: And(notRecognized, Front.LWehzekExactly(wehzekLost)));
        }

        Swap(f, ForeignAffairs, "UnchangedRecognized", 227, new[] { 203 }, Narr, new S(
                Lost: "\"By treaty, Zille is Wehlen's now. Smolak's garrison holds the city, and the hills above it stand fortified " +
                      "against any return.\""),
            new[] { "#916" }, when: WarFlags.L(LateT9.VarRecognized));
        // divided: the cities on each side of the line, by name (Zille city is always ours)
        SweepEarlyKit.ForDivided((id, cond, ours, theirs, be) => Swap(f, ForeignAffairs, "UnchangedLine" + id, 227, new[] { 203 }, Narr, new S(
                Part: $"\"The armistice line still cuts through Zille. {ours} {Remain(ours)} under our administration, while {theirs} " +
                      $"{Stay(theirs)} in Wehzek hands. Alliance observers keep logging violations on both sides.\"",
                PartBorder: $"\"A formal treaty border now divides Zille. {ours} {Remain(ours)} under our administration, while " +
                            $"{theirs} {Lie(theirs)} on the far side. So far, Alliance observers report few incidents.\""),
            new[] { "#916" }, when: cond));
        Swap(f, ForeignAffairs, "UnchangedAll", 227, new[] { 203 }, Narr, new S(PartBorder:
            "\"The treaty border now runs along the strait, placing all four cities of Zille under our administration. Alliance " +
            "observers have had few incidents to report.\""),
            new[] { "#916" }, when: AllHeld);
        Swap(f, ForeignAffairs, "Crackdown", 205, new[] { 917 }, Narr, new S(
            Lib: "\"In Zille, Rizian military police are quietly rounding up the Wehzek agents and collaborators left behind. " +
                 "Little noise is made, though the lists are long.\"",
            Ongoing: "\"Behind Wehzek lines, the military police are sweeping up anyone even suspected of aiding our troops.\"",
            Part: "\"Across the line, Wehzek military police are tracking down everyone who came out to cheer our columns when " +
                  "they first crossed the river.\"",
            Lost: "\"Wehzek military police have been rounding up Zilleans who raised our colors during the war. We estimate several " +
                  "hundred arrests.\""),
            new[] { "#920" });
        // [923] "Wehlen has pledged to respect the terms of the amended Zille Agreement": the 1927 agreement is void in a war game,
        // and Wehlen stays Hostile until a peace treaty. Reached when the Wehzeks in Rizia hold full rights (Smolak's ceasefire,
        // the Lost treaty's Rights term, or a peacetime law).
        string peace = $"Variable[\"{ZilleTreaty.VarPeace}\"] == true";
        const string noPledge = "\"Wehzeks within our borders still hold the rights we granted them, yet Wraclawitz has offered " +
                                "no pledge in return. Until a peace treaty is signed, normal relations remain out of reach.\"";
        const string pledge = "\"Still, Wehlen has pledged to honor the treaty that closed the war. Relations between our capitals " +
                              "remain frosty, though not beyond a thaw.\"";
        Swap(f, ForeignAffairs, "Pledge", 923, new[] { 921 }, Narr, new S(Lib: noPledge, Part: noPledge, Lost: noPledge), new[] { "#924" },
            when: $"not ({peace})");
        Swap(f, ForeignAffairs, "PledgePeace", 923, new[] { 921 }, Narr, new S(Lib: pledge, Part: pledge, Lost: pledge), new[] { "#924" },
            when: peace);
        f.Register();

        var s = new Talk(Sazon, "ZilleWar.Late.Sazon.");
        Swap(s, Sazon, "Smolak1275", 1275, new[] { 1268, 1271 }, "Angelica Sazon", new S(
            Ongoing: "\"Yes, I know. A war for Zille, and still no end to it. Brenas sends its sons, and the Crown sends telegrams.\"",
            Lost: "\"Yes, I am well aware. None of us imagined Your Majesty would march us into a war for Zille only to lose it. " +
                  "Brenas laid its sons in the ground for nothing.\""),
            new[] { "#1276" });
        SweepEarlyKit.ForDivided((id, cond, ours, theirs, be) => Swap(s, Sazon, "Smolak1275" + id, 1275, new[] { 1268, 1271 }, "Angelica Sazon", new S(
            Part: $"\"Your Majesty took {ours} and left {theirs} in Smolak's grip. Brenas expected more for the lives of its sons.\""), new[] { "#1276" }, when: cond));
        Swap(s, Sazon, "Smolak1275All", 1275, new[] { 1268, 1271 }, "Angelica Sazon", new S(PartBorder:
            "\"Zille is ours again, yes, after a war and a treaty besides. Do not forget it was Brenas's sons who settled the " +
            "bill for both.\""), new[] { "#1276" }, when: AllHeld);
        Swap(s, Sazon, "Losing1162", 1162, new[] { 1161 }, "Angelica Sazon", new S(
                Lib: "\"Especially after Zille. Our sons won it back for you, and the Crown still has not found a word of thanks.\"",
                Lost: "\"Especially after the humiliation in Zille.\""),
            new[] { "#1264" });
        SweepEarlyKit.ForDivided((id, cond, ours, theirs, be) => Swap(s, Sazon, "Losing1162" + id, 1162, new[] { 1161 }, "Angelica Sazon", new S(
                Part: $"\"Especially after Zille. Our sons won back {ours} for you, while {theirs} still {Sit(theirs)} stranded " +
                      $"behind a line of trenches.\"",
                PartBorder: $"\"Especially after Zille. Our sons won back {ours} for you, yet {theirs} {Lie(theirs)} across a border " +
                            $"sealed by treaty.\""),
            new[] { "#1264" }, when: cond));
        Swap(s, Sazon, "Losing1162All", 1162, new[] { 1161 }, "Angelica Sazon", new S(PartBorder:
            "\"Especially after Zille. Our sons carried that province home, and the Crown has yet to offer them thanks.\""), new[] { "#1264" }, when: AllHeld);
        s.Register();

        var n = new Talk(NatDes, "ZilleWar.Late.NatDes.");
        var aid = new S(
            Ongoing: "\"As for Wehlen, while our men are still fighting in Zille, they would sooner march against us than for " +
                     "us.\"",
            Lib: "\"And Wehlen? They would sooner send troops against us than watch us keep Zille.\"",
            Part: "\"And Wehlen, after the war in Zille, would sooner send troops against us than to our aid.\"",
            Lost: "\"And Wehlen, after what it did to us in Zille, would sooner send troops against us than lift a finger to help.\"");
        Swap(n, NatDes, "Wehlen7", 7, new[] { 108 }, Laurento, aid, new[] { "#683" });
        Swap(n, NatDes, "Wehlen105", 105, new[] { 107 }, Laurento, aid, new[] { "#683" });
        n.Register();
    }

    /// <summary>Divided, and every Zille city Rizian: the Mave Nortus Treaty handed over the last one (Auremina).</summary>
    private static readonly string AllHeld = And(Part, Front.LWehzekExactly(Array.Empty<string>()));

    // verbs for a list of cities ("Zille city is", "Zille city and Nanta are")
    private static bool Many(string cities) => cities.Contains(" and ");
    private static string Are(string cities) => Many(cities) ? "are" : "is";
    private static string Remain(string cities) => Many(cities) ? "remain" : "remains";
    private static string Stay(string cities) => Many(cities) ? "stay" : "stays";
    private static string Lie(string cities) => Many(cities) ? "lie" : "lies";
    private static string Sit(string cities) => Many(cities) ? "sit" : "sits";

    // ------------------------------------------------------------------ the epilogue titles

    private static void RegisterEpilogue()
    {
        var t = new Talk(Epilogue, "ZilleWar.Late.Epilogue.");
        // after the Conqueror check: Zille won back by war
        t.Logic("Restorer", new[] { "#94" }, condition: Lib, script: Set(LateState.VarTitleRestorer, "true"), hooks: Talk.From(40));
        // never the Peaceful after a declaration of war
        t.Logic("NotPeaceful", new[] { "#58" }, condition: War, hooks: Talk.From(54));
        // a lost war for Zille, with a weak army, is remembered as frailty
        t.Logic("Frailer", new[] { "#94" },
            condition: And(Lost, "Variable[\"RiziaDLC.Situation_Diplomacy_PowerProjection_Weak\"] == true"),
            script: Set("RiziaDLC.Title_Frailer", "true"), hooks: Talk.From(62));
        t.Register();
    }

    // ------------------------------------------------------------------ the endings

    private static void RegisterEndings()
    {
        // Turn 9's call with Smolak (LateT9): a line made permanent, or Wehzek Zille recognized on paper, is remembered here.
        string permanent = WarFlags.L(LateT9.VarLinePermanent);
        string recognized = WarFlags.L(LateT9.VarRecognized);
        var cr = new Talk(Continued, "ZilleWar.Late.Continued.");
        Swap(cr, Continued, "Border", 453, new[] { 447 }, Narr, new S(
            Lib: "With Zille restored to the Crown, the border provocateurs to the north had mostly gone quiet, though a few clashes " +
                 "had already broken out.\nYour advice was to...",
            Ongoing: "In Zille, the war had hardened into a long, grinding stalemate. Across Brenas, families had stopped even " +
                     "unfolding the casualty lists.\nYour advice was to..."),
            new[] { "#200", "#199", "#201" });
        Swap(cr, Continued, "BorderLine", 453, new[] { 447 }, Narr, new S(
            Part: "Zille's armistice line held by a thread. Each month brought another probing Wehzek patrol, and each session " +
                  "of the Alliance brought President Smolak back to the podium demanding Zille city.\nYour advice was to...",
            Lost: "Emboldened by your defeat, Wehzek border guards in Zille no longer bothered with restraint. Twice that spring, " +
                  "their shells fell on Rizian farms along the line.\nYour advice was to..."),
            new[] { "#200", "#199", "#201" }, when: $"not ({permanent}) and not ({recognized})");
        // how the line or the recognition came about: the treaty (ZilleTreaty) or Smolak's Turn 9 call
        string kind = $"Variable[\"{ZilleTreaty.VarKind}\"]";
        string byTreaty = $"{kind} == \"border\" or {kind} == \"recognized\"";
        Swap(cr, Continued, "BorderSigned", 453, new[] { 447 }, Narr, new S(
            Part: "What had been a front line through Zille was now a fixed border, struck over a telephone call from Monqiz and " +
                  "surveyed by the Alliance. Smolak put up his sign in both languages, and the Sazons spat every time they passed " +
                  "it.\nYour advice was to...",
            Lost: "On paper, Zille was Wehlen's for good, signed away to unlock the accounts Wehlen had frozen. The border stayed " +
                  "quiet. Brenas did not, and never forgave the bargain.\nYour advice was to..."),
            new[] { "#200", "#199", "#201" }, when: $"(({permanent}) or ({recognized})) and not ({byTreaty})");
        Swap(cr, Continued, "BorderTreaty", 453, new[] { 447 }, Narr, new S(
            Part: "What had been a front line through Zille was now a fixed border, signed under the Alliance's flag in a schoolhouse " +
                  "near Mave Nortus. Smolak raised his sign in both languages, and the Sazons spat every time they passed it.\nYour " +
                  "advice was to...",
            Lost: "On paper, Zille belonged to Wehlen now, conceded in Wraclawitz on terms Smolak had written himself. The border " +
                  "stayed quiet. Brenas did not, and never forgave it.\nYour advice was to..."),
            new[] { "#200", "#199", "#201" }, when: $"(({permanent}) or ({recognized})) and ({byTreaty})");
        cr.Register();

        string homeTaken = WarFlags.L(LateT8.VarEstelaHome);
        var pt = new Talk(Peaceful, "ZilleWar.Late.Peaceful.");
        Swap(pt, Peaceful, "Mother", 468, new[] { 466 }, Narr, new S(
            Lib: "Grown homesick at last, your mother moved back to her old house in Zille's harbor district, which the Crown " +
                 "had kept in the family. You saw her off yourself, promising to visit as often as you could.\nYour focus turned " +
                 "to...",
            Ongoing: "Homesick for Zille, your mother asked every month whether the war there was finally over. Until one day, " +
                     "she simply stopped asking.\nYour focus turned to...",
            Part: "Too homesick to care how close the armistice line lay, your mother moved back to her old house in Zille's harbor " +
                  "district, only a few miles from it. You saw her off, promising to visit whenever you could.\nYour focus turned " +
                  "to...",
            PartBorder: "Too homesick to mind how close the new border ran, your mother moved back to her old house in Zille's " +
                        "harbor district, just a few miles from it. You saw her off, promising to visit whenever you could.\nYour " +
                        "focus turned to...",
            Lost: "Homesick enough to swallow her pride, your mother petitioned Wehlen to let her spend her last years in her " +
                  "old house in Zille's harbor district. Wraclawitz took four months to send a single-line reply. She never asked " +
                  "again.\nYour focus turned to..."),
            new[] { "#280", "#281", "#282", "#396" }, when: $"not ({homeTaken})");
        // the house Smolak asked for in Wraclawitz (LateT8), and got
        Swap(pt, Peaceful, "MotherHouse", 468, new[] { 466 }, Narr, new S(
            Lost: "Homesick and asking for nothing else, your mother petitioned Wehlen for one last visit to her old garden in " +
                  "Zille. Smolak's son lived in the house now, signed over by your own hand in Wraclawitz. The reply was a single " +
                  "line. She never asked again.\nYour focus turned to..."),
            new[] { "#280", "#281", "#282", "#396" }, when: homeTaken);
        pt.Register();

        var ex = new Talk(Exile, "ZilleWar.Late.Exile.");
        Swap(ex, Exile, "Mother", 544, new[] { 537 }, Narr, new S(
            Lib: "Even with loving family and friends around her, you could tell Estela never quite belonged in her new home.\nAs " +
                 "her health began to fade, she went back to Zille's harbor district, where she grew up, asking for nothing beyond " +
                 "a room with a view of the sea. She told you she hoped you would find peace. You...",
            Ongoing: "Even with loving family and friends around her, you could tell Estela never quite belonged in her new home.\nEvery " +
                     "morning she read the newspapers for word from the war in Zille. The last time you saw her, she told you " +
                     "quietly that she hoped you would find peace. You...",
            Part: "Even with loving family and friends around her, you could tell Estela never quite belonged in her new home.\nAs " +
                  "her health began to fade, she went back to her old house in Zille's harbor district, on the Rizian side of " +
                  "the armistice line. Before stepping aboard the boat, she looked back and told you she hoped you would find " +
                  "peace. You...",
            PartBorder: "Even with loving family and friends around her, you could tell Estela never quite belonged in her new " +
                        "home.\nAs her health began to fade, she went back to her old house in Zille's harbor district, on the " +
                        "Rizian side of the new border. Before stepping aboard the boat, she looked back and told you she hoped " +
                        "you would find peace. You...",
            Lost: "Even with loving family and friends around her, you could tell Estela never quite belonged in her new home.\nAs " +
                  "her health began to fade, she petitioned Wehlen to let her live out her final days in Zille's harbor district, " +
                  "where she had grown up. Wehlen flatly refused the mother of the king who had invaded it. She read the letter " +
                  "twice, set it down, and told you she hoped you would find peace. You..."),
            new[] { "#545", "#546", "#604" });
        ex.Register();

        var cw = new Talk(CivilWar, "ZilleWar.Late.CivilWar.");
        cw.Line("Wehlen", Narr,
            "Unwilling to take sides, most of the international community refused to step in on your behalf at this time.\nPresident " +
            "Smolak offered you no troops. Instead, he sent them to the Zille border, to shield the Zilleans, he said, should " +
            "the fighting spill north.",
            new[] { "#23" }, condition: NotLib, script: Add("RiziaDLC.Epilogue_CivilWar_WinPoints", -1), hooks: Talk.From(585));
        cw.Line("WehlenLib", Narr,
            "Unwilling to take sides, most of the international community refused to step in on your behalf at this time.\nMeanwhile, " +
            "in Nanta, Wehzek irregulars supplied with weapons from across the strait rose up against the Rizian garrison.",
            new[] { "#23" }, condition: And(Lib, $"Variable[\"{LateT9.VarNanta}\"] ~= \"deal\" and Variable[\"{LateT9.VarNanta}\"] ~= \"trust\""), script: Add("RiziaDLC.Epilogue_CivilWar_WinPoints", -1), hooks: Talk.From(585));
        cw.Line("WehlenLibDeal", Narr,
            "Unwilling to take sides, most of the international community refused to step in on your behalf at this time.\nIn " +
            "Nanta, at least, the Wehzek quarter honored its word and kept its shutters drawn.",
            new[] { "#23" }, condition: And(Lib, $"Variable[\"{LateT9.VarNanta}\"] == \"deal\""), script: Add("RiziaDLC.Epilogue_CivilWar_WinPoints", -1), hooks: Talk.From(585));
        cw.Line("WehlenLibTrust", Narr,
            "Unwilling to take sides, most of the international community refused to step in on your behalf at this time.\nIn " +
            "Nanta, at least, the Wehzek quarter stayed quiet behind closed shutters.",
            new[] { "#23" }, condition: And(Lib, $"Variable[\"{LateT9.VarNanta}\"] == \"trust\""), script: Add("RiziaDLC.Epilogue_CivilWar_WinPoints", -1), hooks: Talk.From(585));
        Vanilla.AppendScript(CivilWar, 382,
            $"if {War} then Variable[\"RiziaDLCText.ZilleWarAlly\"] = \"The Zilleans who had cheered your soldiers into Zille city fought by your side as well.\" end");
        cw.Register();
    }
}
