using Il2Cpp;
using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.Talk;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// Vanilla Turn 5 ("Meditations") during the Zille war:
/// - Smolak's state visit to sign a trade pact (Turn05_FPnT_WehlenNegotiations) cannot happen. It is gated off; its
///   bookkeeping that has nothing to do with Wehlen is replayed, and its slot is taken by a council in Palas Rezna on the
///   morning after Konstantium (the AN fallout, the money, the House, Vina's question, Lucita's chess queen).
/// - The MITZ board, the Hegel call, the Morella talks and their debrief, the late-night security council, the royal
///   yacht and the flight home all acknowledge the war instead of a "preliminary agreement with Wehlen".
/// </summary>
internal static class EarlyT5
{
    private const string Mitz = "Rizia/Turn 5/FPnT_MITZBoardMeeting";
    private const string HegelCall = "Rizia/Turn 5/FPnT_MITZHegelCall";
    private const string Morella = "Rizia/Turn 5/FPnT_MorellaNegotiations";
    private const string Feedback = "Rizia/Turn 5/EnT_MorellaNegotiationFeedback";
    private const string Security = "Rizia/Turn 5/SnO_InternalSecurity";
    private const string Yacht = "Rizia/Turn 5/P_ManusVinaTalk";
    private const string Flight = "Rizia/Turn 5/FPnT_MorellaReturnFlight";
    private const string CouncilConv = "ZilleWar/Early/CouncilAfterKonstantium";

    private const string Esquibel = "Laurento Esquibel";
    private const string Elena = "Elena Werner";
    private const string Hugo = "Hugo Toras";
    private const string Vina = "Vina Toras";
    private const string Lucita = "Lucita Azaro";
    private const string Sal = "Sal Ignacius";
    private const string Saltana = "Alma Saltana";
    private const string Hegel = "Emmerich Hegel (R)";
    private const string Alvarez = "Patricio Alvarez (R)";
    private const string Manus = "Manus Sazon";

    /// <summary>The King swore MITZ support to Alvarez at T4 and then voted for nationalization (vanilla c321 [388]).</summary>
    public const string VarLespiaBetrayed = "ZilleWar.E5_LespiaBetrayed";
    /// <summary>"corridor" | "screen" | "closed": how the King answered the boats crossing the Gulf of Moridia.</summary>
    public const string VarRefugeePolicy = "ZilleWar.E5_RefugeePolicy";
    /// <summary>The King issued war bonds at the T5 council (+2 Budget). A liability if the war is lost.</summary>
    public const string VarWarBonds = "ZilleWar.E5_WarBonds";
    /// <summary>What the King told Vina about the people of Zille: "rizian" | "protect" | "smolak".</summary>
    public const string VarVinaAnswer = "ZilleWar.E5_VinaAnswer";

    private const string VarBookkept = "ZilleWar.E5_WehlenTalksBookkept";
    private const string VarCouncilOffered = "ZilleWar.E5_CouncilOffered";
    private const string VarQueenGiven = "ZilleWar.E5_QueenGiven";
    private const string VarWatchtower = "ZilleWar.E5_WatchtowerPublished";
    private const string VarSaltanaReport = "ZilleWar.E5_SaltanaReportFiled";
    /// <summary>The King closed the Palesian line of the bombing inquiry after the consulate files had been published.</summary>
    private const string VarClosedPublic = "ZilleWar.E5_FilesClosedPublic";
    private const string CouncilFragment = "ZilleWar.Pre_EarlyCouncil_T5";

    private static readonly string War = WarFlags.LDeclared;
    private static readonly string Active = WarFlags.LActive;

    public static void Register()
    {
        foreach (string v in new[]
                 {
                     VarLespiaBetrayed, VarRefugeePolicy, VarWarBonds, VarVinaAnswer, VarBookkept, VarCouncilOffered, VarQueenGiven, VarWatchtower,
                     VarSaltanaReport, VarClosedPublic,
                 })
        {
            Variables.Register(v);
        }

        // Smolak's visit to Porte Drazon to sign a trade, migration and counter-terror pact.
        Vanilla.Gate("Turn05_FPnT_WehlenNegotiations", WarFlags.XPeace);
        RegisterWehlenArms();
        // Saltana's communique "urging the speedy return of Zille" (c327 [1040]): replaced by a wartime one.
        Vanilla.HideReport("Turn05_Morella_DemandsZilleReturn", () => Variables.GetBool(WarFlags.Declared));
        // The flag that starts the wartime communique is set only on vanilla's ATA branch ([1040]); the Su Omina-only supply branch
        // ([1208]) must raise it too in a war game.
        Vanilla.AppendScript(Feedback, 1208, $"if {War} then Variable[\"RiziaDLCSupport.Reports_Turn05_Morella_DemandsZilleReturn\"] = true end;");

        ConversationRegistry.RegisterConversation(CouncilConv);
        RegisterCouncil();
        RegisterMitz();
        RegisterHegel();
        RegisterMorella();
        RegisterFeedback();
        RegisterSecurity();
        RegisterYacht();
        RegisterFlight();
    }

    // ------------------------------------------------------------------ Smolak's visit (c326, peace games) under the export controls

    /// <summary>
    /// A peace game where the Royal Arms Export Controls were signed (T2-T4): Elena cannot offer Wehlen Dator rifles, and an
    /// arms promise cannot reach the treaty ([1449]/[1465] lead to the arms-export script only when the promise is set).
    /// </summary>
    private static void RegisterWehlenArms()
    {
        const string conv = "Rizia/Turn 5/FPnT_WehlenNegotiations";
        const string controls = "Variable[\"ZilleWar.Decree_ArmsExportControls\"] == true";
        var t = new Talk(conv, "ZilleWar.E5.WehlenArms.");
        t.Variant("Regs", 161, new[] { 159 }, controls, Elena,
            "\"We cannot offer arms, of course. Your own export controls shut the door on any sale abroad.\"", new[] { "#154" });
        t.Variant("NoRegs", 162, new[] { 160 }, controls, Elena,
            "\"We cannot offer arms, of course. Your own export controls shut the door on any sale abroad.\"", new[] { "#154" });
        foreach (int e in new[] { 1449, 1465 })
        {
            Vanilla.AppendScript(conv, e,
                $"if {controls} then Variable[\"RiziaDLCIsolated.Turn05_WehlenTreaty_PromiseArmsExport\"] = false end;");
        }

        t.Register();
    }

    // ------------------------------------------------------------------ the council after Konstantium (replaces c326's slot)

    private static void RegisterCouncil()
    {
        var t = new Talk(CouncilConv, "ZilleWar.E5.Council.");
        // the Turn 3 gas-for-oil contract, unless vanilla has already cancelled it for missed deliveries
        string rumburgGas = "Variable[\"RiziaDLC.Situation_Diplomacy_EnergyCommitment_Rumburg_Failed\"] ~= true and " +
                            "(Variable[\"RiziaDLC.Situation_Diplomacy_Rumburg_HighEnergyExport\"] == true or " +
                            "Variable[\"RiziaDLC.Situation_Diplomacy_Rumburg_AverageEnergyExport\"] == true)";
        string alvarezBacks = $"{V(AnDeclaration.VarAlvarezStance)} == \"backs\"";

        t.Logic("Start", new[] { "Room" }, hooks: AtStart(CouncilConv),
            script: "SetRichPresence(\"Holding a war council\",\"Palace Rezna\",\"Porte Drazon\"); " +
                    "PlayLoopedMusic(\"R_GridlockLight\",\"R_GridlockLight_Loop\");");
        // The first phase of the offensive has been fought since Konstantium: the red line says how it went (the map now is the
        // map Phase I left, since nothing else has moved since).
        var room = new List<string>();
        string ops1 = $"(Variable[\"{ZilleCampaign.VarOpsDone}\"] or 0) >= 1";
        foreach (List<string> extra in Front.Subsets("Auremina", "Isor", "Nanta").Where(x => x.Count < 3))
        {
            string name = "RoomWon" + string.Concat(extra);
            room.Add(name);
            t.Line(name, Narrator,
                $"Since the battle, that red mark had climbed north of Zille city and looped around {Front.Join(extra)} too. The " +
                $"harbor was ours, and most of the faces around the table looked like they had finally slept.", new[] { "RoomTown" },
                condition: $"{AuditT45.City} and " + string.Join(" and ", new[] { "Auremina", "Isor", "Nanta" }
                    .Select(c => extra.Contains(c) ? Front.LHeld(c) : $"not {Front.LHeld(c)}")));
        }

        room.Add("RoomWon");
        t.Line("RoomWon", Narrator,
            "Since the battle, that red mark had climbed north of Zille city. The harbor was ours, and most of the faces around " +
            "the table looked like they had finally slept.", new[] { "RoomTown" }, condition: AuditT45.City);
        foreach (List<string> got in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            string name = "RoomOther" + string.Concat(got);
            room.Add(name);
            t.Line(name, Narrator,
                $"That red mark still clung south of Zille city, even where it now looped around {Front.Join(got)}. Our first push " +
                $"had won ground, just not the harbor it was meant to take.", new[] { "RoomTown" },
                condition: $"not ({AuditT45.City}) and {ops1} and " + string.Join(" and ", new[] { "Auremina", "Isor", "Nanta" }
                    .Select(c => got.Contains(c) ? Front.LHeld(c) : $"not {Front.LHeld(c)}")));
        }

        room.Add("RoomLost");
        t.Line("RoomLost", Narrator,
            "That red mark still sat south of Zille city. Our first push had come up short, and not a soul around the table needed " +
            "reminding.",
            new[] { "RoomTown" }, condition: $"not ({AuditT45.City}) and {ops1}");
        room.Add("Room2");
        t.Line("Room", Narrator,
            "Someone had pinned a map of Zille over the fireplace and slashed the front across it in red pencil. For the first " +
            "time since my coronation, the Royal Council sat beneath a war.", room.ToArray());
        // A Rizian town the Wehzeks took in Phase I.
        var towns = new List<string>();
        foreach (string c in WarFlags.RizianTowns)
        {
            towns.Add("RoomTown" + c.Replace(" ", ""));
            t.Line("RoomTown" + c.Replace(" ", ""), Narrator,
                $"In one spot, the line broke the wrong way. Around {c}, that red pencil had crept onto our side of the border.", new[] { "Room2" },
                condition: Front.LLostOnly(1, c));
        }

        t.Logic("RoomTown", towns.Concat(new[] { "Room2" }).ToArray());
        t.Line("Room2", Narrator,
            "Laurento had the hollowed look of a man awake since Konstantium. Knowing him, he was.", new[] { "AN1" });

        // the Alliance
        t.Line("AN1", Esquibel,
            "\"The Security Committee wrangled until three in the morning after Konstantium, Your Majesty. They reached no verdict " +
            "on Smolak's protocol, and they have found none on our declaration since.\"", new[] { "AN2Backs", "AN2Deal", "AN2" }, conversant: true);
        t.Line("AN2Backs", Esquibel,
            "\"Lespia killed the censure motion. Prime Minister Alvarez took pains to remind the chamber that he had already branded " +
            "Wehlen's grip on Zille an illegal occupation. Valgsland pushed to have us condemned, while Rumburg and Derdia held " +
            "firm beside us.\"", new[] { "AN3" }, condition: alvarezBacks);
        // Alvarez already sold us the strait on the evening of the declaration: he is not waiting for an offer.
        string lespiaDeal = $"(Variable[\"{SupplyWar.Count(SupplyWar.Lever.Lespia)}\"] or 0) > 0 and Variable[\"{SupplyWar.VarLespiaWithdrawn}\"] ~= true";
        t.Line("AN2Deal", Esquibel,
            "\"Lespia abstained. Mr. Alvarez sold us the strait, Your Majesty, not his vote in committee. Valgsland bayed for " +
            "our condemnation, while Rumburg and Derdia held firm beside us.\"", new[] { "AN3" }, condition: $"not ({alvarezBacks}) and {lespiaDeal}");
        t.Line("AN2", Esquibel,
            "\"Lespia abstained, which in Mr. Alvarez's dictionary means the bidding is open. Valgsland demanded our condemnation, " +
            "while Rumburg and Derdia held firm beside us.\"", new[] { "AN3" }, condition: $"not ({alvarezBacks}) and not ({lespiaDeal})");
        t.Line("AN3", Esquibel,
            "\"Which leaves them without a resolution. For now.\"", new[] { "AN_R1", "AN_R2", "AN_R3" });
        t.Choice("AN_R1", "\"For now is plenty, Laurento.\"", new[] { "AN_R1a" });
        t.Line("AN_R1a", Esquibel,
            "\"Then let us spend every hour of it wisely. The Alliance forgives slowly and loses patience fast, Your Majesty.\"", new[] { "Money1" });
        t.Choice("AN_R2", "\"And United Contana?\"", new[] { "AN_R2a" });
        t.Line("AN_R2a", Esquibel,
            "\"Dead quiet, which chills me more than any tirade. Their ambassador didn't leave the Wehzek embassy all night.\"", new[] { "Money1" });
        t.Choice("AN_R3", "\"Drop the tact, Laurento. You disapprove.\"", new[] { "AN_R3w", "AN_R3a" });
        // the King's confession in the Turn 4 drinking game ("a big, bloody war, just so I can prove myself")
        t.Line("AN_R3w", Esquibel,
            "\"Back at the winery, between the second bottle and the third, you confessed you wanted a big, bloody war. I told " +
            "myself it was the vintage speaking.\"",
            new[] { "AN_R3w_n" }, condition: WarFlags.L(EarlyT4.VarConfessedWar));
        t.Line("AN_R3w_n", Narrator, "Laurento smoothed his cuffs.", new[] { "AN_R3w_s" });
        t.Line("AN_R3w_s", Esquibel, "\"I misread you. Forgive me.\"", new[] { "AN_R3a" });
        t.Line("AN_R3a", Esquibel,
            "\"I am a son of Brenas, Your Majesty. Both the Esquibels and the Sazons have estates in Zille. I have wanted that " +
            "land home just as long as you have. I only prayed we would reclaim it with a pen.\"", new[] { "Money1" });

        // the money
        t.Line("Money1", Elena,
            "\"The plan was to sell Wehlen our gold and buy its oil. Instead, we are footing the bill for a war and scrambling " +
            "for fuel from whoever will sell to us.\"", new[] { "Money2Gas", "Money3" }, conversant: true);
        t.Line("Money2Gas", Elena,
            "\"Meanwhile, our gas keeps flowing north to Thornbourgh every day. The Rumburg contract doesn't pause for a war.\"", new[] { "Money3" },
            condition: rumburgGas);
        t.Line("Money3", Elena,
            "\"I can hold the ledger together for a season, Your Majesty. Not a year.\"", new[] { "M_R1", "M_R2", "M_R3" });
        t.Choice("M_R1", "\"Issue war bonds. Let the crowds cheering in the streets buy themselves a stake in the victory.\"", new[] { "M_R1a" },
            script: Set(VarWarBonds, "true") + "Variable[\"RiziaDLC.Resources_Budget\"] = (Variable[\"RiziaDLC.Resources_Budget\"] or 0) + 2;",
            cost: "+2 Budget, +1 Budget Per Turn While the War Lasts");
        t.Line("M_R1a", Elena,
            "\"That could bring in six billion guilders, if buyers match the headlines. Patriotism buys you cheap credit while " +
            "we're winning, Your Majesty. The day the front turns sour, it's the costliest debt on earth.\"",
            new[] { "House1" });
        t.Choice("M_R2", "\"Then scrape it together, Ms. Werner. That's your job.\"", new[] { "M_R2a" });
        t.Line("M_R2a", Elena,
            "\"So it is, and so I shall. Just see that the minutes show I warned you.\"", new[] { "House1" });
        t.Choice("M_R3", "\"We won't need a year. Zille will be back in our hands long before then.\"", new[] { "M_R3a" });
        t.Line("M_R3a", Elena,
            "\"Every war minister in history has promised a short campaign, Your Majesty. I will still budget for the year.\"", new[] { "House1" });

        // the House
        t.Line("House1", Hugo,
            "\"The House of Delegates has lost its head. Baroness de Rava's benches stood and roared for ten minutes when the " +
            "first guns opened up in Zille.\"",
            new[] { "HouseCity" }.Concat(Front.Subsets("Auremina", "Isor", "Nanta").Select(x => "HouseOther" + string.Concat(x)))
                .Concat(new[] { "House2" }).ToArray(), conversant: true);
        t.Line("HouseCity", Hugo, "\"When word reached them that Zille city had fallen, they raised the roof all over again.\"", new[] { "House2" },
            condition: AuditT45.City);
        // Phase I missed Zille city but took other cities: the benches cheered those.
        foreach (List<string> got in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            t.Line("HouseOther" + string.Concat(got), Hugo,
                $"\"When word reached them that {Front.Join(got)} had fallen, they raised the roof all over again, Zille city or " +
                $"no.\"", new[] { "House2" },
                condition: $"not ({AuditT45.City}) and " + string.Join(" and ", new[] { "Auremina", "Isor", "Nanta" }
                    .Select(c => got.Contains(c) ? Front.LHeld(c) : $"not {Front.LHeld(c)}")));
        }
        t.Line("House2", Hugo,
            "\"Not the Brenas benches, though. Half of them have cousins across the Zille line, and the other half have sons in " +
            "the reserve.\"", new[] { "Sal1" });
        t.Line("Sal1", Sal,
            "\"With your leave, Your Majesty. Wehlen's broadcasts are already preaching that Wruhecists have marched against Dastnurists. " +
            "I beg you, let us never hand them proof for that lie.\"", new[] { "Sal2" }, conversant: true);
        t.Line("Sal2", Sal,
            "\"Dastnurist families in Iza and Sallabes have been loyal Rizians all their lives. This week they sit behind closed " +
            "doors in fear. They should have no cause to.\"", new[] { "Sal_R1", "Sal_R2" });
        t.Choice("Sal_R1", "\"God entrusted every subject in this realm to my care, Grand Wiseman. Whoever lays a hand on them " +
                           "will answer to the Crown.\"", new[] { "Sal_R1a" },
            script: "Variable[\"RiziaDLC.PersonalValue_Religious\"] = (Variable[\"RiziaDLC.PersonalValue_Religious\"] or 0) + 1;");
        t.Line("Sal_R1a", Sal, "\"Halaita. You ease my heart, Your Majesty.\"", new[] { "VinaQ" });
        t.Choice("Sal_R2", "\"We are fighting for soil, not scripture. Let Smolak shout into his microphones.\"", new[] { "Sal_R2a" });
        t.Line("Sal_R2a", Sal, "\"Men seldom bleed for dirt alone, Your Majesty. Someone always whispers that God demands it too.\"", new[] { "VinaQ" });

        // Vina's question, only when she sits on the council (the T1 breakfast); otherwise the council adjourns.
        t.Logic("VinaQ", new[] { "Vina1", "Adjourn" });
        t.Line("Vina1", Vina,
            "\"And what about the people living in Zille? Did anyone ask them?\"", new[] { "V_R1", "V_R2", "V_R3" }, conversant: true,
            condition: "Variable[\"RiziaDLC.Vina_OnCouncil\"] == true");
        t.Choice("V_R1", "\"They will be Rizians again, Vina. That is all the answer they need.\"", new[] { "Vina2R" }, script: Set(VarVinaAnswer, "\"rizian\""));
        t.Choice("V_R2", "\"They will have my protection, Vina. Rizian and Wehzek alike.\"", new[] { "Vina2P" },
            script: Set(VarVinaAnswer, "\"protect\"") + "Variable[\"RiziaDLC.PersonalValue_Pacifist\"] = (Variable[\"RiziaDLC.PersonalValue_Pacifist\"] or 0) + 1;");
        t.Choice("V_R3", "\"Wehlen had twenty-five years to ask them and never once bothered.\"", new[] { "Vina2S" }, script: Set(VarVinaAnswer, "\"smolak\""));
        // the shelling leaves them no other way to be asked: they answer from their cellars
        t.Line("Vina2R", Vina,
            "\"Not all of them will want to be Rizian, Father. Right now they hear the guns from their cellars. Remember that " +
            "when they answer.\"",
            new[] { "Adjourn" });
        t.Line("Vina2P", Vina,
            "\"Then tell them yourself, Father. They are huddled in their cellars listening to the guns, waiting to hear those " +
            "words.\"", new[] { "Adjourn" });
        t.Line("Vina2S", Vina,
            "\"Then don't answer Wehlen's silence with our own, Father. They can hear the guns down in their cellars.\"", new[] { "Adjourn" });

        // Lucita stays behind: the chess queen (vanilla c326 [343]-[378], EnableCollectionItem at [1249])
        t.Line("Adjourn", Narrator,
            "One by one the council filed out. Lucita made a slow show of squaring her papers, and when the heavy door clicked " +
            "shut behind Hugo, she had not moved.", new[] { "Q1" }, conversant: false, script: $"AddConversant(\"{Lucita}\");");
        t.Line("Q1", Lucita,
            "\"Spare me a minute, Your Majesty, before the General Staff swallows the rest of your day.\"", new[] { "Q2" });
        t.Line("Q2", Narrator,
            "She opened her palm. Resting there was a marble chess queen traced in gold, a pair of crossed swords cut cleanly " +
            "into its base. The Azaro sigil.", new[] { "Q3" }, script: "EnableCollectionItem(\"CollectionItem_ChessPiece\");");
        t.Line("Q3", Lucita,
            "\"It belonged to my uncle. After the mutineers killed him, they stripped his country house bare. They carried off " +
            "the whole set, only this piece slipped free in the scramble.\"", new[] { "Q_R1", "Q_R2", "Q_R3" });
        t.Choice("Q_R1", "\"A queen. Worth more than anything else on the board.\"", new[] { "Q_R1a" });
        t.Line("Q_R1a", Lucita,
            "\"She strikes from any angle and shields every square that matters. All of it to keep her king standing.\"", new[] { "Q4" });
        t.Choice("Q_R2", "\"Lucita, I can't take this. It clearly means too much to you.\"", new[] { "Q_R2a" });
        t.Line("Q_R2a", Lucita, "\"It does. Which is why I want you to have it.\"", new[] { "Q4" });
        t.Choice("Q_R3", "\"Twenty-five years ago, Wehzek troops hunted down those very mutineers for my father. Now we're trading " +
                         "fire with them.\"",
            new[] { "Q_R3a" });
        t.Line("Q_R3a", Lucita,
            "\"Smolak's predecessor did us one favor, and Wehlen has been collecting interest on it ever since. Now we have finally " +
            "closed the account.\"",
            new[] { "Q4" });
        t.Line("Q4", Lucita,
            "\"Keep it close. Let it remind you of everything we stand to lose, and what we've already paid.\"", new[] { "Q5" });
        t.Line("Q5", Lucita,
            "\"Blood answers blood. And I fear we haven't seen the last of it.\"", new[] { "Q6" });
        t.Line("Q6", Narrator,
            "I slipped the cool marble into my pocket. When I looked up, she was already at the door, papers tucked under her " +
            "arm.", new[] { "End" });
        t.End();
        t.Register();
    }

    // ------------------------------------------------------------------ the MITZ board (c321)

    private static void RegisterMitz()
    {
        var t = new Talk(Mitz, "ZilleWar.E5.Mitz.");

        // [576] "I was sorry to hear you were unable to reach an agreement with Wehlen..."
        t.Variant("Saltana", 576, new[] { 575 }, War, Saltana,
            "\"I won't lie and say it pains me to watch someone finally push back against Wiktor Smolak. Still, you walked into " +
            "the Meftiem straight off a battlefield. Forgive my ministers if they're eyeing the doors.\"", new[] { "S_R1", "S_R2", "S_R3" });
        t.Choice("S_R1", "\"Zille belongs to Rizia. I am only taking back what is rightfully ours.\"", new[] { "S_R1a" });
        t.Line("S_R1a", Saltana,
            "\"Every army that ever crossed a border in this region sang the same tune. Shall we get back to the gold?\"", new[] { "#49" });
        t.Choice("S_R2", "\"Leave Wehlen outside the door today, Prime Minister.\"", new[] { "S_R2a" });
        t.Line("S_R2a", Saltana,
            "\"With pleasure. It's the only thing under this roof nobody is demanding I nationalize.\"", new[] { "#49" });
        t.Choice("S_R3", "\"Smolak forced my hand the day he refused to return Zille.\"", new[] { "S_R3a" });
        t.Line("S_R3a", Saltana,
            "\"Maybe so. Even then, I would rather have seen it settled without more coffins. This region has buried quite enough " +
            "people.\"",
            new[] { "#49" });

        // "...not since my talk with President Smolak" / "My recent talk with President Smolak..."
        t.Variant("NoTalk1", 555, new[] { 31 }, War, Romus,
            "\"Not a chance. Not while we're still paying for this war. We can't afford to lose another ounce of gold.\"", new[] { "#566" });
        t.Variant("NoTalk2", 562, new[] { 27 }, War, Romus,
            "\"Putting it mildly, Ms. Werner. With this war still to pay for, I can't spare a single bar of gold.\"", new[] { "#569" });

        // Elena on gold demand: the war is why the royalties matter.
        t.Variant("Gold", 255, new[] { 254 }, Active, Elena,
            "\"Meanwhile, Rumburg's appetite for Rizian gold hasn't dipped a fraction, and the war is bleeding the treasury dry. " +
            "Those Meftiem royalties are one lifeline we cannot afford to cut.\"", new[] { "#257" });

        // Betraying the MITZ promise to Alvarez (vanilla also cancels Diplomacy_Lespia_WehlenHelp here).
        Vanilla.AppendScript(Mitz, 388, $"if {War} then " + Set(VarLespiaBetrayed, "true") + " end;");

        // Alvarez's parting jab, if his navy is holding the strait for us.
        t.Line("AlvarezSea", Alvarez,
            "\"And do keep in mind whose hulls are blocking Wehzek tankers from your little war, Your Majesty. Always pays to " +
            "have friends in high places, and on the water too.\"", new[] { "#853" }, condition: $"{Active} and Variable[\"{SupplyWar.VarLespiaStrait}\"] == true and Variable[\"ZilleWar.Lespia_StraitThin\"] ~= true", hooks: From(852));
        t.Register();
    }

    // ------------------------------------------------------------------ Chancellor Hegel's call (c322)

    private static void RegisterHegel()
    {
        var t = new Talk(HegelCall, "ZilleWar.E5.Hegel.");

        // "I don't know. Go to war?" -> "Rizia is not in any position to start a war with anyone."
        t.Variant("AnotherWar", 464, new[] { 440 }, War, Romus, "\"What else? Start another war?\"", new[] { "AnotherWar2", "AnotherWar3" });
        t.Line("AnotherWar2", Hegel,
            "\"Another one? You can barely finish the one you started in Zille, Mr. Toras. Keep your second front out of the " +
            "Meftiem, or you will find Valgsland standing on it.\"", new[] { "#459" }, condition: Active);
        t.Line("AnotherWar3", Hegel,
            "\"After Zille, nothing you do would surprise me, Mr. Toras. A bull that has tasted blood seldom stops at one fence. " +
            "That is why I am on this line.\"", new[] { "#459" }, condition: $"not ({Active})");

        // "As a member of GRACE, Rizia is obliged to stay uninvolved."
        const string retort = "\"Uninvolved? Your soldiers are shooting Wehzeks in Zille as we speak, Mr. Toras. Spare me the " +
                              "GRACE sermon. I have read your scripture, and it is written in other people's blood.\"";
        t.Variant("Uninvolved1", 230, new[] { 222 }, Active, Hegel, retort, new[] { "#233" });
        t.Variant("Uninvolved2", 436, new[] { 432 }, Active, Hegel, retort, new[] { "#438" });

        // In a war game Valgsland sells Rizia nothing: no naval upgrade (vanilla Military_Valgsland_AcceptNavalAid, which would
        // bring Valgslandian submarines after Cavette). Hegel still wants Lespia out of the Meftiem. Under the embargo his price
        // is the embargo itself: deliver, and he eases it (-2 to -1 Budget per turn, WorldEmbargo). With no embargo to ease he
        // offers to keep Valgsland's name off the sanctions motion at the Alliance (LateT8 reads LuaHegelServed).
        const string embargo =
            "\"Let us be clear, Mr. Toras. Valgsland will not ship a single rivet to a crown making war on a friend of Contana, " +
            "and every Wehzek ship that asks for our harbors will find them open. Our embargo holds until your troops march home.\"";
        const string embargoStopped =
            "\"Let us be clear, Mr. Toras. Valgsland will not ship a single rivet to a crown that made war on a friend of Contana. " +
            "Our embargo holds until that line is settled, and not one day less.\"";
        const string stick =
            "\"Still, an embargo can be tightened, or it can be loosened. See that Lespia leaves the Meftiem empty-handed at " +
            "Cavette, and I will let a little Contanan trade back into your ports. Half of it, Mr. Toras, not a crate more. " +
            "Refuse me, and every Contanan harbor stays shut to you until your last soldier has left Zille.\"";
        const string stickNoEmbargo =
            "\"Still, a war has a price, and I set it. See that Lespia leaves the Meftiem empty-handed, and Valgsland keeps its " +
            "signature off the sanctions motion at the Alliance. Refuse me, and I will draft that motion with my own pen and " +
            "carry it to every delegation in Konstantium myself.\"";
        void Stick(string k, string intro, string introStopped, string introNoEmbargo, string introNoEmbargoStopped, int vanilla, int[] parents,
            string ask)
        {
            t.Variant(k, vanilla, parents, $"{War} and {SupplyWar.EmbargoOn} and {Active}", Hegel, intro, new[] { k + "S" });
            // "V", not "Q": the kit's 32-bit Articy ids made StickAQ collide with StickB2.
            t.Variant(k + "V", vanilla, parents, $"{War} and {SupplyWar.EmbargoOn} and not ({Active})", Hegel, introStopped, new[] { k + "S" });
            t.Variant(k + "N", vanilla, parents, $"{War} and not {SupplyWar.EmbargoOn} and {Active}", Hegel, introNoEmbargo, new[] { k + "SN" });
            // the embargo follows the city: after a ceasefire or a lost end without it there is none, and the war has stopped
            t.Variant(k + "NS", vanilla, parents, $"{War} and not {SupplyWar.EmbargoOn} and not ({Active})", Hegel, introNoEmbargoStopped,
                new[] { k + "SN" });
            // what he offers is recorded where it is said: the embargo eased, or Valgsland's name off the sanctions motion
            t.Line(k + "S", Hegel, stick, new[] { k + "1", k + "2", k + "3" }, script: Set(SupplyWar.VarHegelOffer, "\"ease\""));
            t.Line(k + "SN", Hegel, stickNoEmbargo, new[] { k + "1", k + "2", k + "3" }, script: Set(SupplyWar.VarHegelOffer, "\"alliance\""));
            t.Choice(k + "1", "\"You woke a king in the dead of night to issue threats, Mr. Hegel?\"", new[] { k + "1a" });
            t.Line(k + "1a", Hegel, "\"I am reading you the forecast, Mr. Toras. You chose the weather the day your army crossed " +
                                    "the border. Do not complain to me about the rain.\"",
                new[] { ask });
            t.Choice(k + "2", "\"Lespian hulls are keeping Wehzek convoys out of Zille, and you expect me to betray my only friend " +
                              "at sea?\"",
                new[] { k + "2a" }, condition: $"Variable[\"{SupplyWar.VarLespiaStrait}\"] == true");
            t.Line(k + "2a", Hegel,
                "\"A friend who runs a meter on you. Mr. Alvarez would auction that strait off to Wraclawitz tomorrow if the bid " +
                "came in high enough, and we both know it.\"", new[] { ask });
            t.Choice(k + "3", "\"So if Lespia walks out empty-handed, Valgsland just looks the other way on Zille?\"", new[] { k + "3a" });
            t.Line(k + "3a", Hegel,
                "\"Valgsland never looks away, Mr. Toras. We weigh what merits a vote. Cutting Lespia out of the Meftiem does. " +
                "Your squalid little border war does not, and Wehlen will go on having our friendship whatever you decide.\"", new[] { ask });
        }

        Stick("StickA", embargo, embargoStopped,
            "\"Valgsland hands out no favors to a crown making war on a friend of Contana, Mr. Toras. Do not mistake this call " +
            "for goodwill. Wehlen has our goodwill. You have my attention, and you will not enjoy it.\"",
            "\"Valgsland hands out no favors to a crown that made war on a friend of Contana, Mr. Toras. Do not mistake this call " +
            "for goodwill. Wehlen has our goodwill. You have my attention, and you will not enjoy it.\"", 282, new[] { 276, 277, 278, 279, 281 }, "#412");
        Stick("StickB",
            "\"Valgsland will not trade a crate with a crown fighting a friend of Contana, Mr. Toras, and the Wehzeks will find " +
            "our harbors open for as long as you keep shooting at them. Our embargo holds until your soldiers come home.\"",
            "\"Valgsland will not trade a crate with a crown that fought a friend of Contana, Mr. Toras. Our embargo holds until " +
            "that line is settled, and not one day less.\"",
            "\"Valgsland hands no rewards to a crown fighting a friend of Contana, Mr. Toras. Wehlen has our friendship. You have " +
            "my attention, and you will not enjoy it.\"",
            "\"Valgsland hands no rewards to a crown that fought a friend of Contana, Mr. Toras. Wehlen has our friendship. You " +
            "have my attention, and you will not enjoy it.\"", 517, new[] { 515, 587 }, "#550");

        // Agreeing: the promise without the aid (vanilla 386 sets PromiseITZTakeover and its journal entry).
        string promise = Set("RiziaDLC.Diplomacy_Valgsland_PromiseITZTakeover", "true") +
                         Set("RiziaDLCSupport.Journal_Turn05_Valgsland_PromiseLespiaOutofMITZ", "true");
        t.Variant("Yes1", 334, new[] { 315, 326, 412, 413, 414 }, War, Romus,
            "\"Agreed. Lespia leaves the Meftiem empty-handed. Just make sure Valgsland keeps its end.\"", new[] { "Yes1a" });
        t.Line("Yes1a", Hegel, "\"Valgsland never forgets a debt or a promise, Mr. Toras. Nor an insult. My eyes will be on " +
                               "Cavette.\"", new[] { "#386" });
        Vanilla.Require(HegelCall, 335, $"({War}) ~= true");
        t.Variant("Yes2", 611, new[] { 549, 550, 559, 610 }, War, Romus,
            "\"Count on it. Lespia leaves the Meftiem empty-handed.\"", new[] { "Yes2a" });
        t.Logic("Yes2a", new[] { "#386" }, script: promise);
        // Not yes, not no (vanilla [612] counted on Valgslandian support, which a war game does not get).
        t.Variant("Maybe2", 612, new[] { 549, 550, 559, 610 }, War, Romus,
            "\"I'm making no promises tonight, Mr. Hegel. We'll see what's left of Lespia's stake once Cavette wraps up.\"", new[] { "Maybe2a" });
        t.Line("Maybe2a", Hegel, "\"No promises. How very royal. Then hear mine, Mr. Toras: when the Alliance takes up Zille, " +
                                 "Valgsland will speak first, and it will not speak kindly.\"", new[] { "#656" });

        // The Pales arbitration: even in a war game Valgsland backs Rizia's reading of ANDOR, for its own sake. A ruling for Pales
        // would put the waters around Valgsland's own islands in question, and Pales is the ATO's man in the south; Hegel says so
        // and makes clear it is no favor. The thanks that follow in vanilla are skipped (he wants none), and his statement is
        // printed (Turn05_G_ValgslandArbitrationSupport) with a line on the embargo beside it.
        const string arbitration =
            "\"And in your arbitration against Pales, Valgsland will argue your reading of ANDOR. Do not thank me. Islands carry " +
            "the same waters as coastlines, ours included, and I will not hand Remaz and its ATO patrons a precedent. You happen to " +
            "be standing on the right side of it.\"";
        const string arbitrationAlso =
            "\"One more thing. Valgsland will speak for your claim in the Pales arbitration, Mr. Toras, and not one word of it will " +
            "be for you. A ruling for Remaz would hand the ATO the islands of every nation in the Antacean, Valgsland's among them.\"";
        t.Variant("Arb1", 649, new[] { 647 }, War, Hegel, arbitration, new[] { "#359" });
        t.Variant("Arb2", 659, new[] { 657 }, War, Hegel, arbitrationAlso, new[] { "#348" });
        t.Variant("Arb3", 669, new[] { 667 }, War, Hegel, arbitrationAlso, new[] { "#394" });
        t.Variant("Arb4", 679, new[] { 677 }, War, Hegel, arbitration, new[] { "#596" });
        SweepEarlyKit.AppendNews("Turn05_G_ValgslandArbitrationSupport", _ =>
            "The statement stands beside an embargo that Valgsland still enforces against Rizia over Zille. Chancellor Hegel's office " +
            "insisted that the two \"have nothing to do with each other.\" In Kyow, as everywhere, a principle is easiest to defend " +
            "when it costs nothing.");
        t.Register();
    }

    // ------------------------------------------------------------------ Cavette (c323)

    private static void RegisterMorella()
    {
        var t = new Talk(Morella, "ZilleWar.E5.Morella.");

        // After a liberation no Zille city is Wehzek: Rizia does not ask Morella's help to take Zille back ([983] -> [225], the
        // only way to [243]/[234]), nor to extricate it from Wehzek hands ([863]). The rest of both menus stays.
        string notLib = $"{WarFlags.LNot(WarFlags.Liberated)}";
        Vanilla.Require(Morella, 983, notLib);
        Vanilla.Require(Morella, 863, notLib);
        t.Variant("Ask", 225, new[] { 983 }, Active, Romus,
            "\"You already know our armies are fighting Wehlen in Zille. I'm asking for Morella's help to finish it.\"", new[] { "#985" });
        t.Variant("Peaceful", 240, new[] { 234 }, War, Romus,
            "\"Calling Wehlen in was my father's doing. Putting an end to it is mine, by whatever means it takes.\"", new[] { "#255" });
        // [268] "So that's your backup plan now that diplomatic efforts have failed."
        t.Variant("Partisans", 268, new[] { 270 }, Active, Saltana,
            "\"Running supplies to partisans behind a live front? Don't call that covert shipping, that's joining your war. Morella " +
            "has already buried too many sons for the quarrels of House Toras.\"", new[] { "P_R1", "P_R2", "P_R3" });
        t.Choice("P_R1", "\"We both knew it would end here. You cannot reason with a man like Wiktor Smolak.\"", new[] { "P_R1a" });
        t.Line("P_R1a", Saltana, "\"On that much, I won't argue with you. Radios and medicine can cross the Gulf under a Morellan " +
                                 "manifest. Rifles stay off my decks, and my crews stay well clear of the fighting.\"", new[] { "#284" });
        t.Choice("P_R2", "\"I'm not asking Morella to fire a shot. Just look the other way on the water.\"", new[] { "P_R2a" });
        t.Line("P_R2a", Saltana,
            "\"Our coast guard has been known to drag its feet on Wehzek distress calls. Don't confuse that with helping you.\"", new[] { "#284" });
        t.Choice("P_R3", "\"Forget House Toras, Prime Minister. Think of it as putting a bruise on Smolak.\"", new[] { "P_R3a" });
        t.Line("P_R3a", Saltana,
            "\"Now that is a pitch I can actually sell to my cabinet.\"", new[] { "#284" });

        // Why do you want our aircraft?
        t.Choice("Planes", "\"We're at war with Wehlen, and I refuse to put Rizian pilots into aircraft older than they are.\"", new[] { "Planes2" },
            condition: Active, hooks: From(417));
        t.Line("Planes2", Saltana,
            "\"So you mean to keep going. My aircraft, then. Not my pilots, and not my name on the invoice.\"", new[] { "#444" });
        t.Register();
    }

    // ------------------------------------------------------------------ the debrief with Elena and Laurento (c327)

    private static void RegisterFeedback()
    {
        var t = new Talk(Feedback, "ZilleWar.E5.Feedback.");

        t.Variant("Internal", 376, new[] { 377 }, Active, Esquibel,
            "\"Now that our soldiers are on the ground in Zille, Your Majesty, backing from inside the region pays double. Every " +
            "family willing to shelter a Rizian patrol is worth a full platoon.\"", new[] { "#387" });
        t.Variant("External", 384, new[] { 383 }, Active, Esquibel,
            "\"With our army in the field, we need every friendly voice we can muster in Konstantium. Right now, the choir is " +
            "alarmingly thin.\"", new[] { "#387" });
        t.Variant("Crates", 629, new[] { 627 }, Active, Esquibel,
            "\"Well asked, Your Majesty. With our soldiers already fighting in Zille, every crate that lands in partisan hands " +
            "is worth a battalion. I withdraw my reservations. For now.\"", new[] { "#636" });
        t.Variant("Neighbors", 635, new[] { 633 }, Active, Esquibel,
            "\"A wise request, Your Majesty. Ms. Saltana will never applaud a war. But she may yet say, loudly, that Wehlen started " +
            "this one in 1927 and refused to end it this year.\"", new[] { "#508" });
        t.Variant("ArbitrationStopped", 999, new[] { 997 }, AuditT45.Stopped, Esquibel,
            "\"Wehlen, naturally, will argue against us. Smolak's envoy has already lectured the committee that a kingdom fresh " +
            "off a war cannot be trusted with an economic zone.\"", new[] { "#1002" });
        t.Variant("Arbitration", 999, new[] { 997 }, Active, Esquibel,
            "\"Wehlen will speak against us, naturally. Smolak's envoy has already informed the committee, quite solemnly, that " +
            "a kingdom at war cannot be trusted with an economic zone.\"", new[] { "#1002" });
        t.Variant("Planes1", 341, new[] { 337 }, Active, Elena,
            "\"With Wehzek planes over Zille, I'm hardly going to tell you aircraft are a luxury. Still, I'd like to know if they'll " +
            "arrive for the fighting, or just the victory parade.\"", new[] { "#352", "#355", "#356", "#357" });
        t.Variant("Planes2", 343, new[] { 342 }, Active, Elena,
            "\"And with a war draining the treasury, I'd sooner put what little we have into shells we can use now than aircraft " +
            "that may turn up after the fighting ends.\"", new[] { "#352", "#355", "#356", "#357" });
        t.Register();
    }

    // ------------------------------------------------------------------ the late-night security council (c324)

    private static void RegisterSecurity()
    {
        var t = new Talk(Security, "ZilleWar.E5.Security.");

        // The files from the Wehzek police headquarters in Zille (SupplyVoices: Smolak's own investigators traced the parts through
        // CircuitRise Systems to Héctor Ramiro, a Lespian officer at the consulate, behind the Friendship Day bombing) were
        // read before this meeting: the Palesian parts are a footnote, not a lead. Skip the "investigate Pales" debate.
        string found = $"{War} and Variable[\"{SupplyWar.VarRamiroFound}\"] == true";
        string lucitaLeads = "Variable[\"RiziaDLC.Turn03_Security_LucitaLeadsInvestigation\"] == true";
        Vanilla.Require(Security, 21, $"({found}) ~= true");
        Vanilla.Require(Security, 22, $"({found}) ~= true");
        t.Logic("Files", new[] { "FilesL", "FilesT" }, condition: found, hooks: From(20));
        // Hugo's opening ([1291]): the breakthrough is the files from Zille, not news to anyone at the table
        t.Variant("Breakthrough", 1291, new[] { 1289 }, found, Hugo,
            "\"Your Majesty, we called you here about the Friendship Day bombing. Between our own inquiry and the files from Zille, " +
            "we finally have something solid to put on the table.\"", new[] { "#20" });
        t.Line("FilesL", Narrator, "Lucita laid her Friendship Day bombing dossier on the table, rested her palm on the cover, " +
                                   "and, for once, did not open it.",
            new[] { "FilesL2" }, condition: lucitaLeads);
        t.Line("FilesL2", Lucita,
            "\"My people traced components of the device to a Palesian electronics firm, Your Majesty. Before Zille, I would have " +
            "urged you to turn the whole inquiry straight on Pales. Then our soldiers walked out of the Wehzek police headquarters " +
            "in Zille with Smolak's own file in their hands.\"",
            new[] { "FilesL3" });
        t.Line("FilesL3", Lucita,
            "\"CircuitRise Systems made the sale, and the parts went straight to Héctor Ramiro at the Lespian consulate. Pales " +
            "sold the wire. Lespia struck the match.\"",
            new[] { "FilesHugo" });
        t.Line("FilesT", Narrator, "Titus set his bombing file down with a dull thump, right beside the half-burned papers recovered " +
                                   "from the Wehzek police headquarters in Zille.",
            new[] { "FilesT2" }, condition: $"not ({lucitaLeads})");
        t.Line("FilesT2", "Titus Gordion",
            "\"CircuitRise Systems sold the Palesian parts, sir, and they landed with Héctor Ramiro at the Lespian consulate. " +
            "No point wasting your evening on Pales. The man who drew up that bombing takes his orders from Perla.\"", new[] { "FilesHugo" });
        t.Line("FilesHugo", Hugo,
            "\"So Wehlen had Su Omina wrong all along. Not that anyone at this table will sleep easier for knowing it.\"",
            new[] { "FilesC1", "FilesC2" });
        string published = $"{V(SupplyWar.VarRamiro)} == \"publish\"";
        string closed = Set("RiziaDLC.Turn05_Security_InvestigateEndInvestigation", "true") +
                        $"if {published} then {V(VarClosedPublic)} = true end; ";
        t.Choice("FilesC1", "\"Close the Palesian lead. We know who was behind it.\"", new[] { "FilesC1L", "FilesC1T" }, script: closed);
        t.Line("FilesC1L", Lucita, "\"Consider it closed, Your Majesty. Ramiro's file stays open in my drawer, though. Lespia " +
                                   "reaches a long way, and I mean to see where it stops.\"",
            new[] { "#96" }, condition: lucitaLeads);
        t.Line("FilesC1T", "Titus Gordion", "\"Done, sir. Ramiro's file isn't leaving my desk.\"", new[] { "#96" }, condition: $"not ({lucitaLeads})");
        // keeping one man on the supplier is still an inquiry into Pales: vanilla's later branches (the framing route, [671]) need one
        t.Choice("FilesC2", "\"Leave one man on the Palesian supplier. Somebody at CircuitRise sold bomb parts to a stranger, " +
                            "and I want to know who.\"", new[] { "FilesC2L", "FilesC2T" },
            script: Set("RiziaDLC.Turn05_Security_InvestigateBombingPales", "true"));
        t.Line("FilesC2L", Lucita, "\"One man, then. Quietly. Pales has enough reasons to dislike us this year.\"", new[] { "#96" }, condition: lucitaLeads);
        t.Line("FilesC2T", "Titus Gordion", "\"One man, sir. No noise.\"", new[] { "#96" }, condition: $"not ({lucitaLeads})");

        // Without a lead investigator (neither Lucita nor Titus was given the case at Turn 3), vanilla has no breakthrough ([1290])
        // and the King asks for news ([4]) to hear "Unfortunately, no... circumstantial" ([16]) and Su Omina blamed ([17]), then the
        // fingerprints' dead end. With the files read, he asks what has come of them instead, and the topic closes ([1293]).
        t.Variant("NewsFiles", 4, new[] { 12 }, found, Romus,
            "\"The files our soldiers took from the Wehzek police in Zille named Héctor Ramiro. Has anything come of it since?\"",
            new[] { "NewsFilesA", "NewsFilesB" });
        t.Line("NewsFilesA", Lucita,
            "\"Only noise, Your Majesty. Perla calls the files a Wehzek forgery, and Wraclawitz keeps blaming Su Omina on the radio, " +
            "as if the whole world hadn't read Smolak's own police reports.\"",
            new[] { "NewsFilesHugo" }, condition: published);
        t.Line("NewsFilesB", Lucita,
            "\"Nothing we can act on, Your Majesty. Ramiro hides behind his diplomatic passport, and Wehlen still blames Su Omina in " +
            "public. Smolak won't contradict his own story, even with his police files in our hands.\"",
            new[] { "NewsFilesHugo" }, condition: $"not ({published})");
        t.Line("NewsFilesHugo", Hugo,
            "\"So we know who lit the fuse, and the only men who could swear to it are Smolak's own policemen. What a world.\"",
            new[] { "NewsFilesT" });
        t.Line("NewsFilesT", "Titus Gordion",
            "\"Then Su Omina never touched that bomb, sir. Whatever else they've done, I'll strike that one from their file.\"",
            new[] { "#1293" });

        // Closing the inquiry after the files were published: the Herald cannot say the Crown keeps silent about the perpetrators.
        const string closedText =
            "The Crown has formally closed the Palesian branch of its inquiry into the Zille Friendship Day bombing. According " +
            "to a Palace spokesman, the files recovered from Wehzek police in Zille leave \"no question worth a policeman's evening\" " +
            "about who truly stood behind the attack, naming Héctor Ramiro of the Lespian consulate as its architect.\n\nThe blast " +
            "killed three Wehzek civilians and gave Wehlen its chosen pretext to refuse Zille's return. The Herald cannot help " +
            "noting that Wraclawitz, which sat on these very same files for months, has yet to explain why it kept them hidden " +
            "from the world.";
        foreach (string news in new[] { "Turn05_RH_Security_BlameBombingEndInvestigation", "Turn05_RH_Security_BlameBombingEndInvestigationIncludeScapegoats" })
        {
            SweepEarlyKit.News(news, (_, _) => closedText, _ => "Crown Closes Palesian Line of Zille Bombing Inquiry",
                _ => Variables.GetBool(VarClosedPublic));
        }

        // "Rizia's Mysterious Silence on Zille Friendship Day Bombing" (Geopolitico): not after the Crown published the files.
        foreach (string news in new[] { "Turn05_V_Security_BlameBombingNoOne", "Turn05_V_Security_WehlenBombingNoOneIncludeScapegoats" })
        {
            Vanilla.HideNews(news, () => Variables.GetBool(WarFlags.Declared) && Variables.GetString(SupplyWar.VarRamiro) == "publish");
        }

        // Framing Ricardus for the bombing (c324 [796]) after Rizia has published who planned it: the King no longer considers it.
        Vanilla.Require(Security, 796, $"not ({War} and {published})");

        // The royal yacht (c320): the King asks Vina, bound for Pales, about the bombing. With the files read, he knows who planned it.
        var y = new Talk(Yacht, "ZilleWar.E5.YachtFiles.");
        y.Variant("Ask", 180, new[] { 182 }, found, Romus,
            "\"A Lespian officer planned the Friendship Day bombing, Vina, but the pieces still came out of a Palesian factory. " +
            "If anyone lets slip who at CircuitRise made the sale, I want their name.\"",
            new[] { "#186" });
        y.Register();

        // The Turn 6 council (c361): Lucita's "ties between Pales and the bombing" after the files named Ramiro.
        var c = new Talk("Rizia/Turn 6/A_CouncilMeeting", "ZilleWar.E5.CouncilFiles.");
        c.Variant("Ties", 406, new[] { 817 }, found, Lucita,
            "\"Have we already forgotten that a Palesian factory shipped the parts for the Zille bomb? Lespia planned the blast, " +
            "Your Majesty, yet Reinhart's export controls were conveniently blind.\"",
            new[] { "#157" });
        c.Register();

        // [1425] "...especially after our failure to come to a diplomatic agreement" (and [471] "despite the agreement we signed").
        t.Variant("Casus", 1425, new[] { 1424 }, War, Lucita,
            "\"Point at Su Omina now without hard proof, and we hand Smolak his casus belli after the fact. He'll stand before " +
            "the Alliance and swear we went to war to shield our own bombers.\"", new[] { "#53" });
        Vanilla.Require(Security, 1423, $"not ({War})");
        // Hugo [19]/[23]: "tread carefully... the last thing we need is an escalation of violence."
        t.Variant("SonsStopped", 19, new[] { 18 }, AuditT45.Stopped, Hugo,
            "\"I hear your concern, Your Majesty. Still, whoever lit that fuse, it was our sons who fought and died in Zille, " +
            "and their families are still counting the empty chairs. This inquiry only earns its keep if it wins us votes in Konstantium.\"", new[] { "#65" });
        t.Variant("Sons", 19, new[] { 18 }, Active, Hugo,
            "\"I hear your concern, Your Majesty. Yet whoever lit that fuse, our sons are dying in Zille tonight. This inquiry " +
            "only earns its keep if it wins us votes in Konstantium.\"", new[] { "#65" });

        // Border security: in wartime the boats are not only Bluds.
        t.Variant("Boats", 97, new[] { 1468 }, Active, Lucita,
            "\"Boats are pouring across the Gulf of Moridia, and it isn't only Bluds anymore. Since the fighting started, whole " +
            "Wehzek families on the Zille coast have been putting to sea in anything that floats.\"", new[] { "Boats2" });
        t.Line("Boats2", Hugo,
            "\"And how many are Smolak's agents in fishermen's clothes? In wartime, Your Majesty, every hull on that water is " +
            "a risk.\"", new[] { "B_R1", "B_R2", "B_R3" });
        t.Choice("B_R1", "\"Open a safe corridor for the families fleeing Zille. My war is with Smolak's army, not his people.\"", new[] { "B_R1a" },
            condition: "Variable[\"RiziaDLC.Resources_Budget\"] >= 1", script: Set(VarRefugeePolicy, "\"corridor\"") +
                    "Variable[\"RiziaDLC.Resources_Budget\"] = (Variable[\"RiziaDLC.Resources_Budget\"] or 0) - 1; " +
                    "Variable[\"RiziaDLC.LeaningValue_Democratic\"] = (Variable[\"RiziaDLC.LeaningValue_Democratic\"] or 0) + 1;",
            cost: "-1 Budget, +1 Global Perception for 2 Turns");
        t.Line("B_R1a", Lucita,
            "\"It won't come cheap, and a few of Smolak's people will walk right in behind the families. Still, it will play well " +
            "in Konstantium. Leave it to me.\"", new[] { "#186" });
        t.Choice("B_R2", "\"Screen every boat that makes shore. Intern every man of fighting age until this war ends.\"", new[] { "B_R2a" },
            script: Set(VarRefugeePolicy, "\"screen\"") +
                    "Variable[\"RiziaDLC.LeaningValue_Democratic\"] = (Variable[\"RiziaDLC.LeaningValue_Democratic\"] or 0) - 1;");
        t.Line("B_R2a", Lucita,
            "\"Easy enough. We'll need extra guards for the camps at Sallabes, and Wehlen's radio won't have to invent a word " +
            "of its propaganda.\"", new[] { "#186" });
        t.Choice("B_R3", "\"Close the waters. We have no room, and the navy has a war to fight.\"", new[] { "B_R3a" },
            script: Set(VarRefugeePolicy, "\"closed\""), cost: "-1 Global Perception for 2 Turns");
        t.Line("B_R3a", Lucita,
            "\"Then the patrols will turn them around. Only remember who signed off on it, Your Majesty, when the first boat never " +
            "makes it back.\"", new[] { "#186" });

        // Su Omina in a war zone.
        t.Variant("SuOmina", 204, new[] { 203 }, Active, Lucita,
            "\"The moment we declared war, they stopped drilling and went to work. Su Omina cells cut the rail line between Zille " +
            "and Nanta, and they've been feeding our officers the coordinates of Wehzek batteries. Say what you like about their " +
            "methods, they're earning every guilder now.\"",
            new[] { "#209", "#205", "#210", "#320" });
        t.Register();
    }

    // ------------------------------------------------------------------ the royal yacht (c320)

    private static void RegisterYacht()
    {
        var t = new Talk(Yacht, "ZilleWar.E5.Yacht.");

        t.Variant("Escort", 13, new[] { 7, 11, 12 }, Active, Narrator,
            "Two gray corvettes shadowed us at a polite distance; Lucita had refused to let me cast off until I accepted the escort.", new[] { "#14" });

        const string wehzeks = "Yes, I hear how awkward that sounds while we're at war with Wraclawitz. Yet these Wehzeks fled " +
                               "Smolak's kind decades ago. Win their ballots, and you prove we are fighting a government, not " +
                               "a people.";
        const string wehzeks2 = "I hear how odd that sounds while our soldiers are fighting up north. Win their ballots anyway, " +
                                "and you prove this war targets a government, not a people.";
        const string wehzeks3 = "Our soldiers are fighting a government, not a people. Let these Wehzeks back that at the ballot " +
                                "box, and we take the elections too.";
        t.Variant("Base1", 880, new[] { 877 }, Active, Manus,
            $"\"Rumburgians and ethnic Valgs would lean toward the monarchists. Mobilize the Wehzek, Derdian and Morellan base " +
            $"right now, though, and we can pull enough votes to come out ahead. {(wehzeks)}\"", new[] { "#886" });
        t.Variant("Base2", 891, new[] { 890 }, Active, Manus,
            $"\"Still, if we get to work mobilizing the Wehzek, Derdian and Morellan base now, we can gather enough votes to come " +
            $"out ahead. {(wehzeks2)}\"", new[] { "#893", "#895" });
        t.Variant("Base3", 1098, new[] { 1095, 1096 }, Active, Manus,
            $"\"Rumburgians and ethnic Valgs are going to break monarchist. Rally the Wehzek, Derdian and Morellan base right now, " +
            $"though, and we stand to hold a real margin over the last elections. {(wehzeks3)}\"", new[] { "#915" });

        t.Variant("Fuel", 585, new[] { 587 }, Active, Romus,
            "\"Do you see now, Vina? That's why the Pales deal isn't optional. Our own gas can't keep the tanks running in Zille " +
            "anymore. If Reinhart shuts the valve, Smolak won't even have to beat us.\"", new[] { "#678" });
        t.Register();
    }

    // ------------------------------------------------------------------ the flight home from Morella (c329)

    private static void RegisterFlight()
    {
        var t = new Talk(Flight, "ZilleWar.E5.Flight.");
        t.Variant("North", 32, new[] { 31 }, Active, Narrator,
            "I ought to have been turning over Morella and the future of the MITZ as the engines droned on. Instead, my mind kept " +
            "pulling north, back to the soldiers waiting on word from Zille.", new[] { "#33" });
        t.Register();
    }

    // ------------------------------------------------------------------ steps

    public static void OnStep()
    {
        if (GameState.CurrentTurnNum == 5)
        {
            GateArmsExportOption();
        }

        if (GameState.CurrentTurnNum != 5 || !Variables.GetBool(WarFlags.Declared))
        {
            return;
        }

        if (!Variables.GetBool(VarBookkept))
        {
            Variables.Set(VarBookkept, true);
            ReplayWehlenTalksBookkeeping();
        }

        // A war already lost (or stopped) at the first operation has no council to hold about bonds, fronts and a season's costs.
        if (!Variables.GetBool(VarCouncilOffered) && WarFlow.AtWar && !GameState.StoryFragmentExistsInCurrentStep(CouncilFragment))
        {
            try
            {
                GameState.AddCustomConversation(CouncilConv);
                if (GameState.AddCustomStoryFragment(new CustomConversationFragment(CouncilFragment, SuzerainStoryPackInfo.Rizia,
                    SuzerainTokenName.RiziaCityPorteDrazon, "The Council After Konstantium", "Council Chambers, Palas Rezna",
                    ConversationData.ConversationType.Administration, CouncilConv)))
                {
                    Variables.Set(VarCouncilOffered, true);
                }
            }
            catch (Exception ex)
            {
                Core.Log.Error($"Adding the T5 council failed: {ex}");
            }
        }

        // Lucita's chess queen is a collectible granted at the council; with no council (the war is already over), grant it quietly.
        if (!Variables.GetBool(VarCouncilOffered) && !WarFlow.AtWar && !Variables.GetBool(VarQueenGiven))
        {
            Variables.Set(VarQueenGiven, true);
            try
            {
                Il2CppPixelCrushers.DialogueSystem.Lua.Run("EnableCollectionItem(\"CollectionItem_ChessPiece\")");
            }
            catch (Exception ex)
            {
                Core.Log.Warning($"Chess queen grant failed: {ex.Message}");
            }
        }

        int step = GameState.CurrentStepNum ?? 0;
        if (step >= 3 && !Variables.GetBool(VarWatchtower))
        {
            Variables.Set(VarWatchtower, true);
            bool city = Variables.GetBool(ZilleOperation.CapturedVar("Zille"));
            const string title = "WHR Reports Abuses on Both Sides of the Zille Front";
            if (ZilleCampaign.Liberated)
            {
                // Phase I took all four cities: the war ended on Turn 4, and the report looks back at it
                NewsWire.Publish("E5_Watchtower", "G", "WHR Reports on the Conduct of the Zille Campaign", P(
                    "The Watchtower of Human Rights has released its first assessment of the Zille war, which closed with the " +
                    "region under Rizian control. On Wehlen's side, investigators document the internment of Rizian-speaking men " +
                    "of fighting age during the weeks before Wehzek garrisons pulled out, held, as one witness told the group, " +
                    "\"without charge or a lawyer.\"",
                    "Rizia fares no better in the findings. The report cites the shelling of the harbor district during the fight " +
                    "for Zille city, the detention of Wehzek municipal officials under the Rizian military administration, and " +
                    "reprisals against Wehzek families by irregulars it calls \"armed and directed from across the old border.\"",
                    "WHR is pressing Porte Drazon to admit independent observers into the military administration's detention " +
                    "centers. So far, the Rizian government has offered no reply."));
            }
            else if (!WarFlow.AtWar)
            {
                // a ceasefire on Turn 4: the guns are silent, the line is not
                NewsWire.Publish("E5_Watchtower", "G", title, P(
                    "The Watchtower of Human Rights has released its first assessment of the Zille war, now frozen under a ceasefire. " +
                    "On Wehlen's side, investigators record the internment of Rizian-speaking men of fighting age across the towns " +
                    "Wehlen still holds, detained, in one witness's words, \"without charge or a lawyer.\"",
                    city
                        ? "Rizia receives equally blunt scrutiny. Investigators cite the shelling of the harbor district during " +
                          "the fight for Zille city, alongside the detention of Wehzek municipal officials since the city passed " +
                          "under Rizian military administration."
                        : "Rizia receives equally blunt scrutiny. The dossier records shells falling near residential streets " +
                          "on Zille city's outskirts, as well as raids on Wehzek police posts by irregulars it calls \"armed and " +
                          "directed from across the border.\"",
                    "WHR is urging both capitals to admit observers on either side of the line of contact and allow separated " +
                    "families to cross. Neither government has answered."));
            }
            else
            {
                NewsWire.Publish("E5_Watchtower", "G", title, P(
                    "The Watchtower of Human Rights has published its first report on the war in Zille. On the Wehzek side, it lists the " +
                    "internment of Rizian-speaking men of fighting age " +
                    (city ? "in the towns Wehlen still holds" : "in the region") + ", held, in the words of one witness, " +
                    "\"without charge or a lawyer.\"",
                    city
                        ? "Rizia is spared none of the report's criticism. Investigators detail the shelling of the harbor district " +
                          "during the battle for Zille city, the detention of Wehzek municipal officials since the city passed " +
                          "under Rizian military administration, and raids on Wehzek police posts by irregulars it describes as " +
                          "\"armed and directed from across the border.\""
                        : "Rizia is spared none of the report's criticism. Investigators cite shells landing near residential " +
                          "streets on the outskirts of Zille city, alongside raids on Wehzek police posts by irregulars it labels " +
                          "\"armed and directed from across the border.\"",
                    "WHR is pressing both governments to admit observers into the region and establish safe corridors for civilians. " +
                    "So far, neither capital has replied."));
            }
        }

        if (!Variables.GetBool(VarSaltanaReport) && Variables.GetBool("RiziaDLCSupport.Reports_Turn05_Morella_DemandsZilleReturn"))
        {
            Variables.Set(VarSaltanaReport, true);
            // The King may already have sought the ceasefire at this turn's War Council.
            bool stopped = !WarFlow.AtWar || Variables.GetBool(WarFlags.Ceasefire);
            // A liberation: every Zille city is Rizian, so there is no line of contact and nothing left for Wehlen to annex.
            bool liberated = ZilleCampaign.Liberated;
            if (liberated)
            {
                NewsWire.Report("E5_SaltanaCommunique", SuzerainTokenName.RiziaCountryMorella, "Morella Welcomes the End of Fighting in Zille", P(
                    "In a diplomatic communique sent to both Porte Drazon and Wraclawitz, Prime Minister Alma Saltana has welcomed the end " +
                    "of the fighting in Zille and called on both governments to keep the peace under the auspices of the Alliance of " +
                    "Nations. The note places the blame for the war squarely on Wehlen's refusal to honor the 1927 lease.",
                    "Saltana also warned that Morella \"will not accept the transformation of the Gulf of Moridia into a battlefield,\" " +
                    "and that any Wehzek attempt to retake the region by force would be met with heavy sanctions."));
                return;
            }

            NewsWire.Report("E5_SaltanaCommunique", SuzerainTokenName.RiziaCountryMorella,
                stopped ? "Morella Calls for Talks Over Zille" : "Morella Calls for Ceasefire Talks Over Zille", P(
                stopped
                    ? "In a diplomatic communique sent to both Porte Drazon and Wraclawitz, Prime Minister Alma Saltana has welcomed the " +
                      "end of the fighting in Zille and called for talks under the auspices of the Alliance of Nations before the line " +
                      "of contact hardens into a border. The note places the blame for the war squarely on Wehlen's refusal to honor " +
                      "the 1927 lease."
                    : "In a diplomatic communique sent to both Porte Drazon and Wraclawitz, Prime Minister Alma Saltana has called " +
                      "for a ceasefire in Zille and talks under the auspices of the Alliance of Nations. The note places the blame " +
                      "for the war squarely on Wehlen's refusal to honor the 1927 lease.",
                "Saltana also warned that Morella \"will not accept the transformation of the Gulf of Moridia into a battlefield,\" " +
                "and that any Wehzek attempt to annex the region outright would be met with heavy sanctions."));
        }
    }

    /// <summary>
    /// The Royal Arms Export Controls (a decree, so also in peace games): Smolak's visit (c326) cannot promise Wehlen small arms.
    /// The "Small Arms" option of the Wehlen promises panel is hidden while the decree is in force. Entity data is reloaded with
    /// the game's data, so the gate is put back on every Turn 5 step.
    /// </summary>
    private static void GateArmsExportOption()
    {
        const string gate = "ZilleWar.Decree_ArmsExportControls == false";
        var options = EntityDataManager.MultipleChoiceOptionData;
        if (options == null)
        {
            return;
        }

        foreach (MultipleChoiceOptionData o in options)
        {
            if (o?.NameInDatabase != "ExportOption_Arms" || o.MultipleChoiceOptionProperties == null ||
                o.Path == null || !o.Path.Contains("Wehlen Negotiations Promises Panel"))
            {
                continue;
            }

            string c = o.MultipleChoiceOptionProperties.Condition;
            if (c == null || !c.Contains(gate))
            {
                o.MultipleChoiceOptionProperties.Condition = string.IsNullOrWhiteSpace(c) ? gate : $"({c}) && {gate}";
            }
        }
    }

    /// <summary>What Turn05_FPnT_WehlenNegotiations does that has nothing to do with Wehlen (c326 [1398], [1205], [1314],
    /// [1329], [1399]). [1403] "Wehlen will once again provide vital support to safeguard the Rizian Crown" is left out.</summary>
    private static void ReplayWehlenTalksBookkeeping()
    {
        string lua =
            "Variable[\"RiziaDLCSupport.Codex_Characters_ForeignLeaders_PatricioAlvarez\"] = false; " +
            "Variable[\"RiziaDLCSupport.Codex_Characters_ForeignLeaders_PatricioAlvarez_1953\"] = true; " +
            "Variable[\"RiziaDLCSupport.Reports_Turn05_Montaklar_TaddeusReturnsHome\"] = true; " +
            "if Variable[\"RiziaDLC.Diplomacy_Pales_Military_BlockDrillship\"] == true then Variable[\"RiziaDLCSupport.News_Turn05_G_ATOConcernNavalBlockade\"] = true end; " +
            "if Variable[\"RiziaDLC.Situation_Diplomacy_Pales_ANDORArbitration\"] == true then Variable[\"RiziaDLCSupport.News_Turn05_G_RumburgANSupport\"] = true end; " +
            "Variable[\"RiziaDLCSupport.News_Turn05_G_MITZMorellaDemandsNationalization\"] = true;";
        foreach (string code in new[] { lua, "UpdateProgress(\"Progress_Construction_PalesPipeline\", 50)" })
        {
            try
            {
                Il2CppPixelCrushers.DialogueSystem.Lua.Run(LuaFix.Rewrite(code));
            }
            catch (Exception ex)
            {
                Core.Log.Warning($"T5 bookkeeping failed: {ex.Message}");
            }
        }

        Core.Log.Msg("Replayed the non-Wehlen bookkeeping of Turn05_FPnT_WehlenNegotiations.");
    }

    private static string P(params string[] paragraphs) => string.Join("\n\n", paragraphs);
}
