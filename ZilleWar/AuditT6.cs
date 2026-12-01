using SuzerainModdingKit;
using static ZilleWar.Talk;
using static ZilleWar.SweepEarlyKit;

namespace ZilleWar;

/// <summary>
/// Audit of the vanilla story of Turn 6 against the Zille war (see <see cref="Audit"/>).
/// Turn 6 is the hinge: the War Council and Phase III play in step 1, so from step 2 on the war is over (liberated,
/// divided or lost). The earlier sweeps wrote most Turn 6 lines for a war still being fought and for a lost war; this pass
/// gives every post-war scene its liberated / divided / lost reading:
/// - shared Lua and C# state helpers (<see cref="Lib"/>, <see cref="Part"/>, <see cref="Lost"/>, <see cref="ByP"/>) used by the
///   other Turn 6 files, which now tell a divided Zille (Zille city ours, the rest behind an armistice line) from a lost one;
/// - the council meeting (c361): "the path of peace", Vina's "start a war", Lucita's "pay any price to avoid conflict" and the
///   northern divisions after the war;
/// - the night council (c359), the Pales meeting (c358), the border investigation (c371), the Terador date (c375), the deal
///   signing (c369), the general staff briefing (c357), the family before the balcony (c373) and the speech (c372): peacetime
///   lines ("our peaceful nation", "the path of peaceful conflict resolution", "I hoped it would never come to this",
///   "It's been some time" to the general who ran the Zille councils) get post-war versions;
/// - the royal yacht's extra costs (no Wehlen timber in a war; no restoration at all once the yacht became a hospital ship),
///   the Vendonesam troop request and the trade-war windfall after the war, and the Herald's football report.
/// </summary>
internal static class AuditT6
{
    // ------------------------------------------------------------------ Lua state (Turn 6 and later)

    public static readonly string On = WarFlags.LActive;
    public static readonly string Over = WarFlags.L(WarFlags.Over);
    public static readonly string Lib = $"{WarFlags.L(WarFlags.Liberated)} and {WarFlags.LNot(WarFlags.Active)}";
    /// <summary>Divided: the war is over, Zille city is Rizian, the rest of the province is Wehzek behind an armistice line.</summary>
    public static readonly string Part = $"{Over} and {WarFlags.LNot(WarFlags.Liberated)} and {WarFlags.L(WarFlags.ZilleCityHeld)}";
    /// <summary>Lost: the war is over and Zille city is still Wehzek.</summary>
    public static readonly string Lost = $"{Over} and {WarFlags.LNot(WarFlags.Liberated)} and {WarFlags.LNot(WarFlags.ZilleCityHeld)}";
    /// <summary>Over without liberation: divided or lost.</summary>
    public static readonly string NotLib = $"{Over} and {WarFlags.LNot(WarFlags.Liberated)}";
    private static readonly string AureminaHeld = WarFlags.L(ZilleOperation.CapturedVar("Auremina"));
    /// <summary>Lost, and Rizian troops still hold Auremina, Isor or Nanta behind the armistice line (no treaty has handed them back).</summary>
    public static readonly string LostSome = $"{Lost} and ({WarFlags.L(ZilleOperation.CapturedVar("Auremina"))} or " +
        $"{WarFlags.L(ZilleOperation.CapturedVar("Isor"))} or {WarFlags.L(ZilleOperation.CapturedVar("Nanta"))})";
    /// <summary>Lost, and no city of the province is in Rizian hands.</summary>
    public static readonly string LostNone = $"{Lost} and {WarFlags.LNot(ZilleOperation.CapturedVar("Auremina"))} and " +
        $"{WarFlags.LNot(ZilleOperation.CapturedVar("Isor"))} and {WarFlags.LNot(ZilleOperation.CapturedVar("Nanta"))}";

    // ------------------------------------------------------------------ C# state

    /// <summary>Zille city is in Rizian hands now (after the war: divided or liberated).</summary>
    public static bool CityHeldNow => Variables.GetBool(WarFlags.Declared) && Variables.GetBool(ZilleOperation.CapturedVar("Zille"));

    /// <summary>Picks the text for a latched press state: fought now, won, divided (Zille city ours) or lost.</summary>
    public static string ByP(string state, string active, string won, string part, string lost) =>
        state == StActive ? active : state == StWon ? won : CityHeldNow ? part : lost;

    private static bool IsOverNow => IsDeclared && !WarFlow.AtWar;

    // ------------------------------------------------------------------ speakers and guards

    private const string Hugo = "Hugo Toras";
    private const string Lucita = "Lucita Azaro";
    private const string Laurento = "Laurento Esquibel";
    private const string Vina = "Vina Toras";
    private const string Titus = "Titus Gordion";
    private const string Axel = "Axel Reinhart";
    private const string Carlos = "Carlos Robles Azaro";
    private const string Estela = "Estela Toras";
    private const string Rusty = "Russello Montoro";

    private const string AskedWehlen = "ZilleWar.A6_Asked_WehlenSuspect";
    private const string YachtHospital = "ZilleWar.SE_Fam_YachtHospital";   // SweepEarlyT5Family.VarYachtHospital

    public static void Register()
    {
        Variables.Register(AskedWehlen);
        Vanilla.Expose(YachtHospital);

        CouncilMeeting();
        NightCouncil();
        BorderInvestigation();
        Terador();
        DealSigning();
        GeneralStaff();
        Cemetery();
        BalconyIntro();
        Balcony();
        Football();
        Decisions();
    }

    public static void OnStep()
    {
        // The yacht gate reads this flag in expresso: never leave it nil.
        Il2CppPixelCrushers.DialogueSystem.Lua.Run($"if Variable[\"{YachtHospital}\"] == nil then Variable[\"{YachtHospital}\"] = false end");
    }

    // ================================================================== c361 Council meeting (step 3, after the war)

    private static void CouncilMeeting()
    {
        const string conv = "Rizia/Turn 6/A_CouncilMeeting";
        var t = new Talk(conv, "ZilleWar.A6.Council.");

        // [143] "Thank you, Mr. Esquibel, for helping us stay on the path of peace."
        t.Variant("PeaceOver", 143, new[] { 137 }, Over, Romus,
            "\"Thank you, Mr. Esquibel. After Zille, I'd nearly forgotten how good it feels to strike a bargain at a table.\"", new[] { "#848" });

        // [690] Vina: "And I also know it was you who singlehandedly decided to start a war, Father."
        t.Variant("SecondWarOver", 690, new[] { 689 }, Over, Vina,
            "\"And I know just as well that you chose a second war all on your own, Father. The earth over Brenas's graves from " +
            "the first hasn't even settled.\"", new[] { "#698" });

        // [862] Lucita: "...a signal to our neighbors that Rizia is willing to pay any price to avoid conflict."
        t.Variant("AnyPrice", 862, new[] { 861 }, WarFlags.LDeclared, Lucita,
            "\"I'll be blunt: I opposed this purchase from day one. We bled Wehlen for every ridge in Zille, only to pay Pales " +
            "for gas that is already half ours. Our neighbors won't know whether to fear us or invoice us.\"", new[] { "#863" });

        // [747] "I will signal the general staff immediately." The army has only just come out of Zille.
        string[] after747 = { "#748", "#749", "#750" };
        t.Line("NorthLib", Lucita,
            "\"I can pull the northern divisions south, Your Majesty. That leaves Zille's garrison lean, true, though Smolak won't " +
            "be in any shape to poke at it this year.\"", after747, condition: Lib, hooks: From(747));
        t.Line("NorthPart", Lucita,
            "\"The bulk of the northern army isn't moving off the armistice line, Your Majesty. Smolak's divisions are dug in " +
            "right across from us, and I won't trust Zille city to Wehzek courtesy.\"", after747, condition: Part, hooks: From(747));
        t.Line("NorthLost", Lucita,
            "\"Don't expect miracles overnight, Your Majesty. The northern divisions just limped home from Zille and are still " +
            "patching their ranks. Give me time, or give me guilders.\"", after747, condition: LostNone, hooks: From(747));
        t.Line("NorthLostHeld", Lucita,
            "\"Don't expect them south tomorrow, Your Majesty. Most of the northern army is still pinned to the Zille armistice " +
            "line, and the divisions that made it back are still rebuilding. I'll need time, or I'll need guilders.\"", after747, condition: LostSome, hooks: From(747));
        t.Register();
    }

    // ================================================================== c359 Night council, c358 meeting with the Duke

    private static void NightCouncil()
    {
        var t = new Talk("Rizia/Turn 6/SnO_Incident", "ZilleWar.A6.Night.");

        // [19] -> [9]/[10]/[11]: a summons at night, weeks after an armistice.
        t.Choice("TitusPart", "\"Titus? Tell me it isn't the north. Did Wehlen break the armistice?\"", new[] { "TitusA" },
            condition: NotLib, hooks: From(19));
        t.Choice("TitusLib", "\"Titus? Tell me it's not Zille. Has Wehlen come back for it?\"", new[] { "TitusA" },
            condition: Lib, hooks: From(19));
        t.Line("TitusA", Titus, "\"I don't think so, Your Majesty. They only told me it's the south, and not a word more.\"", new[] { "#142" });

        // [23] Hugo: "I'm afraid we'll be facing our biggest crisis yet."
        t.Variant("Crisis", 23, new[] { 17, 22 }, WarFlags.LDeclared, Hugo,
            "\"Another crisis, I'm afraid, and no small one. Forgive me for saying so, Your Majesty, but right now the whole realm " +
            "needs steady, level-headed leadership.\"", new[] { "#25" });

        // The suspects, after the war.
        t.Choice("Wehlen", "\"What if Wehlen staged this? A second front is the gift Smolak has been praying for.\"", new[] { "WehlenLib", "WehlenNotLib" },
            condition: $"{Over} and {NotSet(AskedWehlen)}", script: Set(AskedWehlen, "true"), hooks: From(175));
        t.Line("WehlenLib", Lucita,
            "\"I wouldn't put it past him. Smarting from losing Zille, he'd relish watching us bleed on a second front.\"",
            new[] { "Wehlen2" }, condition: Lib);
        t.Line("WehlenNotLib", Lucita,
            "\"Just his style. His divisions are still sitting right across the armistice line; watching ours march south would " +
            "make his month.\"", new[] { "Wehlen2" }, condition: NotLib);
        t.Line("Wehlen2", Hugo,
            "\"Wehzek troops sneaking down to the River Alca? Hardly. Though you can wager Smolak is already pouring a drink to " +
            "whoever set this off.\"",
            new[] { "Wehlen3" });
        t.Line("Wehlen3", Laurento,
            "\"Or Pales is betting Zille left us too spent to hit back. Either way, Your Majesty, someone is taking our measure " +
            "tonight.\"",
            new[] { "#175" });

        // [440]-[442] Laurento: "Is this not reckless?" -> [418]
        t.Line("RecklessLib", Laurento,
            "\"Your Majesty, we've barely caught our breath from one war. The Zille proclamations are still wet on the parchment.\"",
            new[] { "#418" }, condition: Lib, hooks: From(442));
        t.Line("RecklessNotLib", Laurento,
            "\"The northern front has barely gone quiet, Your Majesty. Wehzek artillery is still pointed straight at our men across " +
            "that line.\"",
            new[] { "#418" }, condition: NotLib, hooks: From(442));
        t.Register();
    }

    // ================================================================== c371 The border investigation

    private static void BorderInvestigation()
    {
        var t = new Talk("Rizia/Turn 6/A_BorderInvestigationResults", "ZilleWar.A6.Arrest.");

        // [36] "I always did suspect Duchess Azaro of being disingenuous in her pacifism." She sat on the Zille war councils.
        t.Variant("Pacifism", 36, new[] { 33 }, WarFlags.LDeclared, Romus,
            "\"She already drew up one war for me. I suppose she developed a taste for it.\"", new[] { "#40" });

        // [152] Reinhart: "We defended ourselves against Rizia once. We are ready to do so again." -> [153]
        t.Line("ReinhartLib", Axel, "\"You beat Smolak in Zille, I'll grant you that. We are not Smolak.\"", new[] { "#153" }, condition: Lib, hooks: From(152));
        t.Line("ReinhartPart", Axel, "\"Your army only managed part of Zille, Your Majesty, and it's still pinned down on that " +
                                     "line. Don't expect me to buy that it's ready for another fight.\"",
            new[] { "#153" }, condition: Part, hooks: From(152));
        t.Line("ReinhartLost", Axel, "\"You threw your army at Zille, Your Majesty, and came up short. Don't expect me to believe " +
                                     "it suddenly has the stomach for more.\"",
            new[] { "#153" }, condition: Lost, hooks: From(152));
        t.Register();
    }

    // ================================================================== c375 The date in Terador

    private static void Terador()
    {
        var t = new Talk("Rizia/Turn 6/P_LucitaAzaroUpdate", "ZilleWar.A6.Terador.");

        // [116] "I can't believe we came so close to war. It would've been a terrible mistake."
        t.Variant("CloseOver", 116, new[] { 94 }, Over, Romus,
            "\"I still can't believe how close we came to a second war. Zille was more than enough for one year.\"", new[] { "#117" });

        // [279] "What's love without a little frisson?"
        t.Variant("FrissonOver", 279, new[] { 278 }, Over, Lucita,
            "\"Rich, coming from the man who just marched to war for Zille. Still, what's love without a little frisson?\"", new[] { "#284" });

        // [674] "Peace between Rizia and Pales, and not a single drop of blood shed. Who would have thought."
        // Six Rizian soldiers died at the fort in the border incident (c359), so "no blood" is said only without it.
        const string fort = "Variable[\"RiziaDLC.War_Incident_Border\"] == true";
        t.Variant("PeaceOver", 674, new[] { 541 }, $"{Over} and not ({fort})", Lucita,
            "\"Peace with Pales, and the south stays quiet. After Zille, even I'll take that.\"",
            new[] { "#690", "#696", "#693", "#682" });
        t.Variant("PeaceOverFort", 674, new[] { 541 }, $"{Over} and {fort}", Lucita,
            "\"Peace with Pales, even after losing six of our boys at that fort. After Zille, I'll still take it.\"",
            new[] { "#690", "#696", "#693", "#682" });

        // [808] the toast menu.
        t.Choice("Toast", "\"To the men who never came home from Zille.\"", new[] { "ToastA" }, condition: Over, hooks: From(808));
        t.Line("ToastA", Narrator, "She didn't look away as our glasses touched.", new[] { "ToastB" });
        t.Line("ToastB", Lucita, "\"To them. And to the ones who made it back.\"", new[] { "#815" });
        t.Register();
    }

    // ================================================================== c369 The Aureus deal signing

    private static void DealSigning()
    {
        var t = new Talk("Rizia/Turn 6/SnO_PalesDealSigning", "ZilleWar.A6.Signing.");

        // [270] "...we live in a volatile region... Let Rizia and Pales serve as an example to all those around us."
        t.Variant("Volatile", 270, new[] { 268 }, Over, Romus,
            "\"I've heard what they whisper about Rizia in Konstantium since Zille. Let Pales and Rizia prove to this region that " +
            "where an honest deal can be struck, it doesn't take guns to seal it.\"", new[] { "#273" });

        // [271] "It is my intention that Rizia continue on the path of peaceful conflict resolution."
        t.Variant("Path", 271, new[] { 268 }, Lib, Romus,
            "\"Zille required steel, and that chapter is closed. Everything else, Rizia intends to work out across a table. Merkopa " +
            "can still count on us as a steady trading partner.\"", new[] { "#273" });
        t.Variant("PathPart", 271, new[] { 268 }, Part, Romus,
            "\"Zille city flies our colors again; the rest belongs at the negotiating table. Rizia will remain one of Merkopa's " +
            "most dependable trading partners.\"", new[] { "#273" });
        t.Variant("PathLost", 271, new[] { 268 }, Lost, Romus,
            "\"Where force fell short in Zille, Rizia will turn to the negotiating table. We mean to stay one of Merkopa's most " +
            "dependable trading partners.\"", new[] { "#273" });

        // [534] "My kingdom believes that our partnerships with our neighbors are our greatest asset."
        t.Variant("Partners", 534, new[] { 533 }, WarFlags.LDeclared, Romus,
            "\"Set aside our feud with Wehlen: my kingdom still holds its ties with its neighbors as its truest asset. We will " +
            "invest in those bonds, even when it costs our own coffers.\"", new[] { "#543" });
        t.Register();
    }

    // ================================================================== c357 The general staff briefing

    private static void GeneralStaff()
    {
        var t = new Talk("Rizia/Turn 6/SnO_WarEruptionBriefing", "ZilleWar.A6.Staff.");

        // [512] "The last time I had seen the room this full was at the start of the Reclamation War."
        t.Variant("RoomOver", 512, new[] { 510 }, Over, Narrator,
            "I had only seen the war room this packed twice before: at the Zille council, and years earlier when the Reclamation " +
            "War began. Not a single senior general or admiral in Rizia was missing from the table.", new[] { "#102" });

        // [544] "General Azaro. It's been some time." -> [553] "Too long, Your Majesty." Carlos ran the Zille councils with the King.
        t.Variant("Again", 544, new[] { 548, 549, 550 }, WarFlags.LDeclared, Romus, "\"General. Back over a map so soon.\"", new[] { "AgainA" });
        t.Line("AgainA", Carlos, "\"Indeed, Your Majesty. Same table, different border.\"", new[] { "#127" });

        // After Lucita's "our forces are already mobilized" ([131]): the northern army after a divided or lost war.
        t.Line("NorthPart", Carlos,
            "\"One caution, Your Majesty: the northern army group doesn't leave the Zille armistice line. Smolak still has divisions " +
            "staring across it, and I won't gut that front for Pales.\"", new[] { "#261" }, condition: Part, hooks: From(131));
        t.Line("NorthLost", Carlos,
            "\"One caution, Your Majesty. The northern divisions are still licking their wounds from Zille, and they stay put " +
            "on that armistice line. An unguarded border is Smolak's favorite invitation.\"", new[] { "#261" }, condition: Lost, hooks: From(131));
        t.Register();
    }

    // ================================================================== c370 The cemetery

    private static void Cemetery()
    {
        var t = new Talk("Rizia/Turn 6/P_Cemetary", "ZilleWar.A6.Estela.");

        // [255] and [623] Estela: "your attention should be on the rightful restoration of Zille, not Pales!"
        t.Variant("Zille255Lib", 255, new[] { 622 }, Lib, Estela, "\"Zille is ours again, Romus! Really, isn't one war enough " +
                                                                  "for a lifetime?\"", new[] { "#259" });
        ForDivided((id, cond, _, theirs, be) => t.Variant("Zille255Part" + id, 255, new[] { 622 }, cond, Estela,
            $"\"{theirs} {be} still held behind Smolak's line, and now you want Pales too?\"", new[] { "#259" }));
        t.Variant("Zille255Lost", 255, new[] { 622 }, Lost, Estela, "\"You couldn't even win back Zille, Romus, and you're reaching " +
                                                                    "for Pales?\"", new[] { "#259" });
        t.Variant("Zille623Lib", 623, new[] { 98 }, Lib, Estela,
            "\"Leaning on divine intervention alone is sheer folly. And Zille is already back in our hands. Isn't one war enough " +
            "for you?\"", new[] { "#259" });
        ForDivided((id, cond, _, theirs, be) => t.Variant("Zille623Part" + id, 623, new[] { 98 }, cond, Estela,
            $"\"Leaning on divine intervention alone is sheer folly. For that matter, {theirs} {be} still in Smolak's grip, and " +
            $"here you are eyeing Pales.\"", new[] { "#259" }));
        t.Variant("Zille623Lost", 623, new[] { 98 }, Lost, Estela,
            "\"Leaning on divine intervention alone is sheer folly. Need I remind you that Zille is still flying Wehzek colors " +
            "while you eye Pales?\"",
            new[] { "#259" });

        // The vows at Valero's tomb (EarlyT6 has the war being fought and the liberation).
        t.Variant("Part182", 182, new[] { 82 }, Part, Romus,
            "\"We took Zille city back. I won't rest until the rest of his blunder is undone.\"", new[] { "#502" });
        t.Variant("Lost182", 182, new[] { 82 }, Lost, Romus,
            "\"I marched to war to undo the folly of him giving Zille away so lightly. I'm not done.\"", new[] { "#502" });
        t.Variant("Part261", 261, new[] { 266 }, Part, Romus,
            "\"Zille city flies our flag again. That is how I honor his memory, and it is not the end of it.\"", new[] { "#271" });
        t.Variant("Lost261", 261, new[] { 266 }, Lost, Romus,
            "\"I fought for Zille and couldn't win it back. One day I will reclaim what he gave away.\"", new[] { "#271" });
        t.Variant("Part262", 262, new[] { 265 }, Part, Romus,
            "\"By God's grace, our flag flies over Zille city again. The rest will follow.\"", new[] { "#273" });
        t.Variant("Lost262", 262, new[] { 265 }, Lost, Romus,
            "\"We fought for Zille, and God saw fit to withhold it from us. For now.\"", new[] { "#273" });
        t.Variant("Part263", 263, new[] { 269 }, Part, Romus,
            "\"Giving up Zille was a wound Rizia never forgot. I went to war to take it back, and at least part of it is ours " +
            "again.\"",
            new[] { "#272" });
        t.Variant("Lost263", 263, new[] { 269 }, Lost, Romus,
            "\"Surrendering Zille was one of Rizia's greatest tragedies. I went to war to take it back, and I failed. That is not the end of it.\"",
            new[] { "#272" });
        t.Variant("Part270", 270, new[] { 268 }, Part, Romus,
            "\"Surrendering Zille was a tragedy for Rizia. I took Zille city back by force of arms, and I'd give that order again.\"",
            new[] { "#274" });
        t.Variant("Lost270", 270, new[] { 268 }, Lost, Romus,
            "\"Giving up Zille was one of Rizia's darkest tragedies. I went to war to reclaim it; now I'll find another road.\"",
            new[] { "#274" });

        // After a liberation the reclaiming is done: Estela's [321] and the King's [324]/[325] answers in the past tense.
        t.Variant("Lib321", 321, new[] { 503 }, Lib, Estela, "\"Still, it makes me proud that it was my son who brought it home.\"", new[] { "#405" });
        t.Variant("Lib324", 324, new[] { 260 }, Lib, Romus,
            "\"We can dwell on the loss until the end of time. What mattered was having the resilience to take back what was ours.\"", new[] { "#328" });
        t.Variant("Lib325", 325, new[] { 260 }, Lib, Romus, "\"Maybe. That didn't make taking it back come any cheaper.\"", new[] { "#327" });
        t.Register();
    }

    // ================================================================== c373 Before the balcony speech

    private static void BalconyIntro()
    {
        var t = new Talk("Rizia/Turn 6/Intro Section", "ZilleWar.A6.Intro.");

        // [4] Hugo: "War is a crucible. If you can face it head-on and survive, you will be unbreakable."
        t.Variant("Crucible", 4, new[] { 1 }, Over, Hugo,
            "\"War is a forge, Romus. You already walked through the fire in Zille; come out of this one standing, and not a soul " +
            "will dare question House Toras again.\"", new[] { "#5", "#6", "#31", "#42", "#9" });

        // [9] "I hoped it would never come to this." The King declared the first war himself.
        t.Variant("Hoped", 9, new[] { 4 }, WarFlags.LDeclared, Romus,
            "\"I prayed one war would be the end of it. Still, if the storm is back at our door, I'll hold the helm for Rizia " +
            "as best I can.\"",
            new[] { "#54" });

        // [21] Vina: "It was your choice to go to war, Father. You've got to bear the burden."
        t.Variant("Burden", 21, new[] { 23 }, Over, Vina,
            "\"You chose a second war, Father. Now you have to carry what comes with it.\"", new[] { "#74" });

        // [103] Hugo: "Look at how prepared we are, Madam Queen Mother. Our armies will not falter."
        t.Variant("Prepared", 103, new[] { 107 }, Lost, Hugo,
            "\"Look at how ready we are, Madam Queen Mother. Zille was a harsh teacher for our armies; they won't stumble a second " +
            "time.\"",
            new[] { "#110" });

        // [116] Vina: "I just hope that less blood will be spilled than during the Reclamation War."
        t.Variant("Blood", 116, new[] { 111 }, Over, Vina, "\"I only pray we don't bury as many boys as we did in Zille.\"", new[] { "#119" });
        t.Register();
    }

    // ================================================================== c372 The balcony speech

    private static void Balcony()
    {
        var t = new Talk("Rizia/Turn 6/A_PalaceBalconySpeech", "ZilleWar.A6.Balcony.");

        // [88] "Our peaceful nation now faces war, imposed by our southern neighbor."
        // Rizia chose this war itself (prepare or declare at the Turn 6 council): "imposed by our southern neighbor" would be false.
        const string chose = "(Variable[\"RiziaDLC.Diplomacy_Pales_PrepareForWar\"] == true or Variable[\"RiziaDLC.Diplomacy_Pales_DeclareWar\"] == true)";
        t.Variant("PeacefulChose", 88, new[] { 90, 91, 92, 93, 94 }, $"{Over} and {chose}", Romus,
            "\"This year we already marched to war for Zille. Today Rizia takes up arms again, to settle the Aureus field and " +
            "a dispute that has dragged on far too long.\"", new[] { "#148" });
        t.Variant("PeacefulLib", 88, new[] { 90, 91, 92, 93, 94 }, $"{Lib} and not {chose}", Romus,
            "\"Scarcely have we brought Zille back to the fold, and already our southern neighbor forces us back to arms.\"", new[] { "#148" });
        t.Variant("PeacefulNotLib", 88, new[] { 90, 91, 92, 93, 94 }, $"{NotLib} and not {chose}", Romus,
            "\"While Rizia still grieves the sons we lost in Zille, our southern neighbor dares drag us into another war.\"", new[] { "#148" });

        // [27] "They tried to attack me in Zille but failed. Now, a new threat rises from the south." (EarlyT6: war fought, liberated)
        t.Variant("ZilleLost", 27, new[] { 160 }, Lost, Romus,
            "\"They tried to murder me in Zille, and they failed. Zille still sits in Wehzek hands, a wrong I will never accept. " +
            "Now a fresh threat rises from the south.\"", new[] { "#453" });
        t.Variant("ZillePart", 27, new[] { 160 }, Part, Romus,
            "\"They tried to cut me down in Zille, and they failed. Today our banner flies over Zille city once more. Now another " +
            "threat rises in the south, and we shall answer it the same way.\"", new[] { "#453" });
        t.Register();
    }

    // ================================================================== c376 The charity match (step 2, after the war)

    private static void Football()
    {
        const string conv = "Rizia/Turn 6/A_Rusty_FootballGame";
        var t = new Talk(conv, "ZilleWar.A6.Football.");

        // [1098] "A cause like a war? They can't protest if they're called to the front." -> [1099] "Yeah, but neither can they work."
        t.Variant("Front", 1098, new[] { 1087, 1088 }, Over, Romus,
            "\"Rally them with a war? Rusty, we only just finished fighting one in Zille.\"", new[] { "FrontA" });
        t.Line("FrontA", Rusty,
            "\"Yeah, and half my Argno night shift came back from it asking for a raise. Funny what a rifle does to a man's nerve.\"", new[] { "#287" });

        // Rusty's offer for the Auremina mines, once the gold hills are Rizian (liberated, or divided with Auremina taken).
        string unasked = $"(Variable[\"{SweepEarlyT6Home.VarRustyZilleGold}\"] == nil or Variable[\"{SweepEarlyT6Home.VarRustyZilleGold}\"] == \"\")";
        t.Line("Gold1", Rusty, "\"Speaking of deep pockets, though. Our boys are sitting on Auremina now, and I hear that campaign " +
                               "of yours wasn't exactly a bargain.\"",
            new[] { "Gold2" }, condition: $"{Over} and {AureminaHeld} and {unasked}", hooks: From(1100, 1120, 1124, 1073));
        t.Line("Gold2", Rusty,
            "\"Those hills are what drew RRG north in the first place, before the Wehzeks got their hands on the pits. So here's " +
            "the deal: RRG puts six billion guilders in the Treasury today to help pay off your war tab, and we get first claim " +
            "on the Auremina concession.\"",
            new[] { "Pledge", "Refuse", "Later" });
        t.Choice("Pledge", "\"Done. Rizian Royal Gold gets first claim on Auremina. Send the guilders.\"", new[] { "PledgeA" }, cost: "+2 Budget",
            script: Set(SweepEarlyT6Home.VarRustyZilleGold, "\"pledged\"") + Inc("RiziaDLC.Resources_Budget", 2));
        t.Line("PledgeA", Rusty,
            "\"Now you're talking, Your Majesty. My accountants will be knocking on the Treasury doors come Monday. Bet Ms. Werner's " +
            "going to be thrilled.\"",
            new[] { "#651" });
        t.Choice("Refuse", "\"My men didn't die in those hills to line your shareholders' pockets, Rusty.\"", new[] { "RefuseA" },
            script: Set(SweepEarlyT6Home.VarRustyZilleGold, "\"refused\""));
        t.Line("RefuseA", Rusty,
            "\"Never said they did. They died for Rizia. I just figured Rizia might want somebody to foot the bill for the pumps.\"", new[] { "#651" });
        t.Choice("Later", "\"Not today, Rusty. Let the Treasury finish counting what the war cost.\"", new[] { "LaterA" },
            script: Set(SweepEarlyT6Home.VarRustyZilleGold, "\"later\""));
        t.Line("LaterA", Rusty, "\"Oh, it will. Ms. Werner never misses a coin. I'm a patient man, Your Majesty. Not a saint, " +
                                "mind you, just patient.\"", new[] { "#651" });

        // [985] "But the results didn't count." The collection boxes by the gates.
        t.Line("Boxes", Narrator,
            "Heading out through the gates, I slowed at the collection boxes. Next to the row for polio research, someone had " +
            "lined up a second set under hand-lettered signs: For the families of our fallen in Zille. They were far fuller.",
            new[] { "#1077" }, condition: Over, hooks: From(985));
        t.Register();

        // The Herald's match report learns about the minute's silence (SweepEarlyT6Home adds it to the ceremony).
        foreach (string name in new[] { "Turn06_RH_Football_Default", "Turn06_RH_Football_KingGoal", "Turn06_RH_Football_RustyKickoff" })
        {
            AppendNews(name, s => By(s,
                "Before the opening whistle, the entire stadium rose in a solemn minute's silence for our brave soldiers fighting " +
                "in Zille, with collection boxes for their families stationed at every gate.",
                "Before the opening whistle, the entire stadium rose in a solemn minute's silence for the heroes who gave their " +
                "lives bringing Zille home, with collection boxes for their families stationed at every gate.",
                "Before the opening whistle, the entire stadium rose in a solemn minute's silence for the brave men who fell in " +
                "Zille, with collection boxes for their families stationed at every gate."));
        }
    }

    // ================================================================== decisions

    private static void Decisions()
    {
        // The royal yacht: no Wehlen timber in a war, and no restoration at all once the yacht serves as a hospital ship.
        Vanilla.Gate("Turn06_Decision_RoyalYachtRestorationExtraCosts", $"{WarFlags.XPeace} || {WarFlags.X(YachtHospital, false)}");
        Decision("Turn06_Decision_RoyalYachtRestorationExtraCosts", _ =>
            "Work on the royal yacht, a proud fixture of the Crown since 1901, has hit an unexpected snag. With the war shutting " +
            "Rizian buyers out of the Wehzek mills that supplied her original timber, shipwrights must either pay a steep foreign " +
            "premium or make do with domestic wood. How the Crown answers will weigh on both the treasury and the fate of this " +
            "historic vessel.");

        Decision("Turn06_Decision_VendonesamTroopRequest", o => !IsOverNow ? null : o.TrimEnd() + "\n\n" + (ZilleCampaign.Liberated
            ? "The general staff has filed a formal objection. With part of the northern army still tied up garrisoning Zille, " +
              "their memo warns, sparing a whole division for Vendonesam leaves the realm dangerously thin."
            : "The general staff has put its objection in writing. With the northern army still manning the Zille armistice line, " +
              "their memo warns, any division shipped to Vendonesam is pulled from the one border that has yet to go quiet."));

        Decision("Turn06_Decision_SuperpowerTradeWar_Penalty", o => !IsOverNow ? null : BeforeTag(o,
            "With the Treasury still settling the tab from the Zille war, this windfall could scarcely have arrived at a better " +
            "hour."));
    }
}
