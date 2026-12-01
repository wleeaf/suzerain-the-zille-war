using static ZilleWar.LK;

namespace ZilleWar;

/// <summary>
/// Sweep of the Turn 8 domestic and wedding scenes, read line by line:
/// the general council (hub c419, security c590, economy c591, garden c592), Manus's constitution (c407),
/// Hugo's resignation (c413), the night before the wedding (c414) and the wedding (c417).
/// LateT8 already covers the foreign-affairs briefing, Rusty's train, the House, the wedding mood line, Hugo's Rico lines
/// in c593 and Lucita's line on the night before; nothing here touches those entries.
/// </summary>
internal static class SweepMiddleT8
{
    private const string Hugo = "Hugo Toras";
    private const string Elena = "Elena Werner";
    private const string Manus = "Manus Sazon";
    private const string Lucita = "Lucita Azaro";
    private const string Beatrice = "Beatrice Livingston (R)";
    private const string Rayne = "Anton Rayne (R)";
    private const string R = Talk.Romus;

    private static string ZilleOnly => EarlyT7.ZilleOnly;
    private static string NoPales => EarlyT7.NoPales;
    /// <summary>A divided end with every Zille city Rizian (only after the treaty's Auremina term).</summary>
    private static readonly string AllHeld = And(Part, Front.LWehzekExactly(Array.Empty<string>()));
    private const string LivingBad = "Variable[\"RiziaDLC.Situation_Welfare_LivingStandards_Bad\"] == true";

    /// <summary>Rumburg actually helped (oil deal, levers or credits), not merely rang.</summary>
    private const string BeatriceHelped = LateT9.LuaRumburgHelped;

    public static void Register()
    {
        RegisterCouncilHub();
        RegisterSecurity();
        RegisterEconomy();
        RegisterGarden();
        RegisterConstitution();
        RegisterHugoLeaves();
        RegisterNightBefore();
        RegisterWedding();
    }

    // ------------------------------------------------------------------ c419 the general council: Hugo's welcome and the unrest report

    private static void RegisterCouncilHub()
    {
        const string conv = "Rizia/Turn 8/A_GeneralCouncilMeeting";
        var t = new Talk(conv, "ZilleWar.SM.T8.Council.");
        // "Commanding the armed forces must be taking its toll on you. We've barely seen one another outside of the War Room lately."
        EarlyT7.Widen(t, "WarRoom13", 4, 13, ZilleOnly);
        // "the war doesn't make things any easier" / "the economic squeeze caused by the war" (Hugo and Vina): the Zille war's bill,
        // still being paid after the fighting stops.
        string squeeze = And(War, NoPales);
        EarlyT7.Widen(t, "Squeeze174", 171, 174, squeeze);
        EarlyT7.Widen(t, "Squeeze178", 175, 178, squeeze);
        EarlyT7.Widen(t, "Squeeze201", 198, 201, squeeze);
        EarlyT7.Widen(t, "Squeeze205", 202, 205, squeeze);
        t.Register();
    }

    // ------------------------------------------------------------------ c590 security: no peacetime army overview while the army fights

    private static void RegisterSecurity()
    {
        const string conv = "Rizia/Turn 8/SECURITY/SECURITY Conversation";
        var t = new Talk(conv, "ZilleWar.SM.T8.Security.");
        t.Logic("Front", C("Busy"), condition: ZilleOnly, hooks: Talk.From(3));
        Councilor(t, "Busy", "", new[] { "BusyR1", "BusyR2" },
            lucita: "\"Respectfully, Your Majesty, most of our divisions are in Zille, and the tally shifts by the hour. I'd rather " +
                    "brief you over the maps at the war table than recite stale ink here.\"",
            taddeus: "\"Half the army is in Zille, Your Majesty, and the other half is strapping on kit to follow. Any count I " +
                     "give you now will be wrong by supper. You'll get the real numbers at the war table.\"",
            titus: "\"Sir, most of our divisions are tied up in Zille. The general staff asked to hold the briefing until we're " +
                   "standing over the war table.\"");
        t.Choice("BusyR1", "\"Very well. At the war table, then.\"", new[] { "#2" });
        t.Choice("BusyR2", "\"Plain answer. Are we winning?\"", C("Win"));
        Councilor(t, "Win", "", new[] { "#2" },
            lucita: "\"We are, Your Majesty. Inch by inch, and it's costing us dearly. I'll show you both.\"",
            taddeus: "\"We are, Your Majesty. Ask me again on the other side of the next push.\"",
            titus: "\"So the general staff claims, sir. I'll trust it the day I see our flags go up.\"");
        t.Register();
    }

    // ------------------------------------------------------------------ c591 economy: Elena counts the cost of the war

    private static void RegisterEconomy()
    {
        const string conv = "Rizia/Turn 8/ECONOMY/ECONOMY Conversation";
        var t = new Talk(conv, "ZilleWar.SM.T8.Economy.");
        // While the Zille war is fought: vanilla's war lines ("the war has influenced my department very negatively", the war
        // profits tax, "We are doing our best to end the war as quickly as possible").
        EarlyT7.Widen(t, "War59", 56, 59, ZilleOnly);
        // After it: the bill.
        foreach ((string sfx, string state, string text) in new[]
                 {
                     ("PartAll", AllHeld, "\"Ink on a treaty stops the artillery, Your Majesty, not the invoices. We're footing " +
                                          "the garrison bill for all of Zille now, and the war pensions will sit in my budget " +
                                          "from here on out.\""),
                     ("Lib", Lib, "\"We brought Zille home, Your Majesty, and the invoice walked right through the door behind " +
                                  "it. I'm still settling bills for shells and fuel, and widows' pensions will weigh on us for " +
                                  "a generation. In a few years, the Auremina mines might claw some of it back.\""),
                     ("Part", And(Part, $"not ({AllHeld})"), "\"The armistice put the guns to rest, Your Majesty, not the Treasury's " +
                                                             "bills. We're paying to garrison our side of the line in Zille, and " +
                                                             "the war pensions are a permanent fixture in my budget now.\""),
                     ("Lost", And(Lost, Front.LWehzekExactly(Front.Cities)), "\"There is no polite way to read this ledger, Your " +
                                                                             "Majesty. The Zille campaign drained the war chest " +
                                                                             "dry, and the only thing left on our books to show " +
                                                                             "for it is widows' pensions.\""),
                 })
        {
            t.Line("Bill" + sfx, Elena, text, new[] { "#68" }, condition: And(state, NoPales), hooks: Talk.From(56));
        }

        // Lost only means Zille city is Wehzek: Auremina, Isor or Nanta can still be Rizian (no recognized treaty handed them back)
        foreach (List<string> held in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            var wehzek = Front.Cities.Where(c => !held.Contains(c)).ToList();
            t.Line("BillLostH" + string.Concat(held.Select(c => c[0])), Elena,
                $"\"There's no gentle way to read these books, Your Majesty. The Zille campaign bled the war chest dry. Yes, we " +
                $"still hold {Front.Join(held)}, which means we pay to garrison {(held.Count > 1 ? "them" : "it")}, while the widows' " +
                $"pensions sit on the Treasury for a generation.\"",
                new[] { "#68" }, condition: And(Lost, Front.LWehzekExactly(wehzek), NoPales), hooks: Talk.From(56));
        }

        t.Register();
    }

    // ------------------------------------------------------------------ c592 the garden: Manus and Sal on the war

    private static void RegisterGarden()
    {
        const string conv = "Rizia/Turn 8/Garden/Garden Conversation";
        var t = new Talk(conv, "ZilleWar.SM.T8.Garden.");
        string bad = And(ZilleOnly, LivingBad);
        EarlyT7.Widen(t, "Worsened100", 88, 100, And(War, NoPales, LivingBad)); // "especially since the war began"
        EarlyT7.Widen(t, "StopWar127", 122, 127, bad);                         // "stop the war as soon as possible"
        EarlyT7.Widen(t, "Pleading215", 210, 215, bad);                        // "pleading for an end to the war"
        EarlyT7.Widen(t, "Fighting565", 562, 565, ZilleOnly);                  // "I'm fighting a war, son."
        t.Register();
    }

    // ------------------------------------------------------------------ c407 Manus and the constitution

    private static void RegisterConstitution()
    {
        const string conv = "Rizia/Turn 8/A_Reform_Manus";
        var t = new Talk(conv, "ZilleWar.SM.T8.Reform.");
        t.Line("Rearview", Manus, "\"Naturally, I hope the war in Zille is well behind us by the time these reforms pass. No constitution " +
                                  "should share its ink with a casualty list.\"",
            new[] { "#210" }, condition: ZilleOnly, hooks: Talk.From(814));
        t.Register();
    }

    // ------------------------------------------------------------------ c413 Hugo resigns: no negotiations, no extradition

    private static void RegisterHugoLeaves()
    {
        const string conv = "Rizia/Turn 8/A_HugoLeaves";
        var t = new Talk(conv, "ZilleWar.SM.T8.HugoLeaves.");
        // "I must... congratulate you on negotiating the successful return of Zille." / "...your negotiations with Wehlen did not result
        // in Zille's return." Then "Despite the terrible cost that has been paid."
        Swap(t, conv, "Congrats107", 107, new[] { 105 }, Hugo, new S(Lib: "\"Permit me to... congratulate you, Your Majesty, on " +
                                                                          "liberating Zille.\""), new[] { "#108" });
        Swap(t, conv, "Sorry109", 109, new[] { 106 }, Hugo, new S(
            Ongoing: "\"It pained me... to hear the fighting in Zille still has no end in sight.\"",
            Lib: "\"It was a relief... to hear the guns have fallen quiet in Zille at last.\""), new[] { "#110" });
        Swap(t, conv, "Sorry109P", 109, new[] { 106 }, Hugo, new S(Part: "\"It grieved me... to hear Zille has been left torn " +
                                                                         "in two.\""), new[] { "#110" },
            when: $"not ({AllHeld})");
        // every city of Zille is Rizian, the last one by treaty
        Swap(t, conv, "Sorry109A", 109, new[] { 106 }, Hugo, new S(Part: "\"It was a comfort... to hear all of Zille is back in " +
                                                                         "Rizian hands, at last.\""), new[] { "#110" },
            when: AllHeld);
        // a ceasefire without Zille city is no defeat on paper (War_Zille_Defeated stays false)
        Swap(t, conv, "Sorry109L", 109, new[] { 106 }, Hugo, new S(Lost: "\"My heart sank... when word came of our defeat in Zille.\""), new[] { "#110" },
            when: $"not ({Ceasefire})");
        Swap(t, conv, "Sorry109C", 109, new[] { 106 }, Hugo, new S(Lost: "\"It pained me... to hear the guns went silent while " +
                                                                         "Zille city still answers to Wehlen.\""),
            new[] { "#110" }, when: Ceasefire);
        // The King's answers assumed Rico was traded for Zille.
        Swap(t, conv, "Sacrifice15", 15, new[] { 113 }, R, new S(
            Lib: "\"Our men won Zille back without Rico, Uncle. He stays right where he is until I know where his loyalties lie.\""), new[] { "#116" },
            when: "Variable[\"RiziaDLC.Rico_Extradited\"] ~= true");
        Swap(t, conv, "Word115", 115, new[] { 114 }, R, new S(
            Ongoing: "\"Not while I have a war on my hands, Uncle. Rico stays right where he is until it's over.\"",
            Lib: "\"Our troops took Zille back without needing Rico, Uncle. Until I can trust him, he isn't going anywhere.\"",
            Part: "\"I made the call I had to make. With Wehlen still staring across our border, I can't afford a mistake where " +
                  "Rico is concerned.\"",
            Lost: "\"I stood by what I thought was right. After Zille, I can't afford to misjudge a single soul.\""), new[] { "#116" },
            when: "Variable[\"RiziaDLC.Rico_Extradited\"] ~= true");
        // Rico was handed to Wehlen under the full ceasefire terms the King accepted during the war (the treaty table or LateT8)
        const string gaveWord = "\"I gave Smolak my word to end the war, Uncle. I could not take it back the moment the guns went quiet.\"";
        const string promised = "Variable[\"RiziaDLC.Diplomacy_Wehlen_PromiseRicoExtradition\"] == true";
        Swap(t, conv, "Word115X", 115, new[] { 114 }, R, new S(Part: gaveWord, Lost: gaveWord), new[] { "#116" },
            when: $"Variable[\"RiziaDLC.Rico_Extradited\"] == true and {promised}");
        // or the King granted Smolak's request for him at the treaty table, weeks after the guns went quiet
        Swap(t, conv, "Word115T", 115, new[] { 114 }, R, new S(
            Part: "\"When Smolak asked for Rico at that table, Uncle, I chose the treaty over my cousin.\"",
            Lost: "\"Wehlen had the upper hand at that table, Uncle. Rico was part of the price they wrung out of me for that " +
                  "treaty.\""), new[] { "#116" },
            when: $"Variable[\"RiziaDLC.Rico_Extradited\"] == true and not ({promised})");
        t.Register();
    }

    // ------------------------------------------------------------------ c414 the night before the wedding

    private static void RegisterNightBefore()
    {
        const string conv = "Rizia/Turn 8/P_NightBeforeWedding";
        var t = new Talk(conv, "ZilleWar.SM.T8.Night.");
        // "After an endless day of war briefings and strategy planning sessions..."
        EarlyT7.Widen(t, "Briefings189", 194, 189, ZilleOnly);

        // Lucita's proposal: "We've held our ground against Pales. But when it comes to the two of us... I surrender."
        string[] after148 = { "#794", "#88", "#150", "#793" };
        t.Line("Battle", Lucita, "\"Granted, that was before you and I had an actual war on our hands.\"",
            new[] { "SurrOn", "SurrLib", "SurrPart", "SurrLost" }, condition: And(War, NoPales), hooks: Talk.From(145));
        t.Line("SurrOn", Lucita, "\"We've stood our ground against the Wehzeks, haven't we? Still... where the two of us are concerned, " +
                                 "Your Majesty, I surrender.\"",
            after148, condition: Ongoing);
        t.Line("SurrLib", Lucita, "\"Zille never gave in to us. We had to pry it loose, town by town. Between the two of us, though... " +
                                  "well, Your Majesty, I surrender.\"",
            after148, condition: Lib);
        t.Line("SurrPart", Lucita, "\"We marched into Zille city and refused to let it go. With you, though... well, Your Majesty, " +
                                   "I surrender.\"",
            after148, condition: Part);
        t.Line("SurrLost", Lucita, "\"Losing never came easily to me, Your Majesty. Zille gave me a hard lesson in it. So between " +
                                   "the two of us... I surrender.\"",
            after148, condition: Lost);
        t.Register();
    }

    // ------------------------------------------------------------------ c417 the royal wedding

    private static void RegisterWedding()
    {
        const string conv = "Rizia/Turn 8/A_RoyalWedding";
        var t = new Talk(conv, "ZilleWar.SM.T8.Wedding.");

        // Generic war lines also fit a Zille war that is still being fought.
        EarlyT7.Widen(t, "Solemn83", 96, 83, ZilleOnly);        // "We're still at war. I've got to look solemn and determined."
        EarlyT7.Widen(t, "Honor254", 255, 254, ZilleOnly);      // Hugo: "in this time of war"
        EarlyT7.Widen(t, "Toast949", 950, 949, ZilleOnly);      // "In this time of war, it is especially important..."
        t.Logic("Troops", new[] { "#1074", "#1091" }, condition: ZilleOnly, hooks: Talk.From(1088)); // the troops in the toast
        EarlyT7.Widen(t, "Lucita1101", 1098, 1101, ZilleOnly);  // "invaluable counsel and support during the war"
        EarlyT7.Widen(t, "Victory1203", 1207, 1203, ZilleOnly); // "We shall lead our troops to victory, hand in hand!"

        // Beatrice, who has been paying for part of the war.
        Swap(t, conv, "Bea329", 329, new[] { 328 }, Beatrice, new S(
            Ongoing: "\"Why, I wouldn't miss it for the world, my dear. Not even for your war, Romus, which my ministers now spend " +
                     "more time dissecting than my own budget.\"",
            Lib: "\"I wouldn't miss it for the world, my dear. And well done on Zille, truly. Just do try to remember whose treasury " +
                 "helped pick up the tab.\"",
            Part: "\"I wouldn't miss it for the world, my dear. Zille's harbor and a royal wedding besides: that is more than " +
                  "most kings manage in an entire reign.\"",
            Lost: "\"I wouldn't miss it for the world, my dear. Your family has had quite enough grim news out of Zille, Romus. " +
                  "Let's give them one victory today, shall we?\""),
            new[] { "#330" }, when: BeatriceHelped);

        // Rayne's toast to Wehlen's friends (a Sordland game with the Wehzek joint operation, and Zille "returned").
        Swap(t, conv, "Rayne687", 687, new[] { 685 }, Rayne,
            S.All("\"Sordland has always called Wehlen a friend, Your Majesty. Still, whatever's happened in Zille, I'd like to " +
                  "think we can call Rizia one too.\""),
            new[] { "#692" });
        t.Register();
    }
}
