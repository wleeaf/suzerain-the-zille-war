using Il2Cpp;
using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Decision;
using static ZilleWar.Talk;
using static ZilleWar.SweepEarlyKit;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// The royal family's evenings in the first weeks of the war (gaps left by EarlyT4/EarlyT5):
/// - the Cantuavo winery (c317) and the drinking game (c318), the night of Konstantium: Duke Hubertus mentions the
///   reservists, the King's "big, bloody war" confession becomes a confession of fact, Lucita's "old army trick" gains a
///   war, and the King no longer sleeps soundly without a thought for the north;
/// - the royal yacht (c320): Manus Sazon on Zille (his father's rebellion cost Brenas that land), Vina on the yacht's upkeep
///   while soldiers sleep in the mud, Vina's answer to a tasteless joke, Hegel's latest letter, the war named as the reason
///   democracy has to wait;
/// - decisions: the rail crisis (T4) and the royal yacht (T5) reworded while the war is fought; the yacht can be handed to
///   the navy as a hospital ship. Rufus Gragg's gossip on the winery and the yacht, and Carlos Azaro's memorial visit, learn
///   about the war.
/// </summary>
internal static class SweepEarlyT5Family
{
    private const string Winery = "Rizia/Turn 4/P_PabelLucitaRomance";
    private const string Drinking = "Rizia/Turn 4/Drinking Game";
    private const string Yacht = "Rizia/Turn 5/P_ManusVinaTalk";

    private const string Hubertus = "Hubertus Toras";
    private const string Lucita = "Lucita Azaro";
    private const string Vina = "Vina Toras";
    private const string Manus = "Manus Sazon";

    private const string Transport = "Turn04_Decision_PublicTransportationWeak_PenaltyWarning";
    private const string YachtDecision = "Turn05_Decision_RoyalYachtRestoration";
    private const string HospitalOption = "Refit the Rizania for the navy as a hospital ship (-1 Budget, +1 Public Opinion)";

    /// <summary>The royal yacht Rizania was handed to the navy as a hospital ship for the Zille front (instead of restored or scrapped).</summary>
    public const string VarYachtHospital = "ZilleWar.SE_Fam_YachtHospital";

    // c317/c318 play right after the declaration (Turn 4 steps 6-7), so "declared" is the war; c320 is Turn 5.
    private static readonly string War = WarFlags.LDeclared;

    public static void Register()
    {
        foreach (string v in new[] { VarYachtHospital })
        {
            Variables.Register(v);
        }

        RegisterWinery();
        RegisterDrinkingGame();
        RegisterYacht();
        RegisterDecisions();
        RegisterPress();

        SuzerainModdingKit.Events.OnDecisionShow += (_, _) => OnDecisionShow();
        SuzerainModdingKit.Events.OnDecisionFinished += (_, e) => OnDecisionFinished(e.SelectedOptionInfo);
    }

    public static void OnStep()
    {
    }

    // ------------------------------------------------------------------ c317 the Cantuavo winery

    private static void RegisterWinery()
    {
        var t = new Talk(Winery, "ZilleWar.SE.Fam.Winery.");

        // [584] Hubertus: "...we don't take your appearance for granted. You've been very busy lately."
        t.Variant("Hubertus", 584, new[] { 577 }, War, Hubertus,
            "\"Still, Your Majesty, we do not take your presence here lightly, not with the country at war. I was down at the " +
            "station tonight to see our reservists off. Half the men on that platform had been picking these very grapes.\"", new[] { "#590" });

        // [371]/[427] "I slept more soundly than I had in months." on the night the trains went north.
        const string sleep = "I slept more deeply than I had in months, clean through until morning. Only once I was awake did " +
                             "it hit me that, somewhere up north, my soldiers had not.";
        t.Variant("Sleep371", 371, new[] { 370 }, War, Narrator, sleep, new[] { "#463" });
        t.Variant("Sleep427", 427, new[] { 426 }, War, Narrator, sleep, new[] { "#463" });
        t.Register();
    }

    // ------------------------------------------------------------------ c318 the drinking game

    private static void RegisterDrinkingGame()
    {
        var t = new Talk(Drinking, "ZilleWar.SE.Fam.Drinking.");

        // [245] "I wish Rizia would get into a big, bloody war. Just so I can prove myself." That same night, after Konstantium, the wish
        // is granted; EarlyT4's Laurento ("...After Konstantium, I'm no longer sure") answers this line. [716] still records it.
        t.Variant("WantWar", 245, new[] { 244 }, War, Romus,
            "\"Truth is, part of me wanted a big, bloody war, just to prove what I was made of. Now I have one.\"", new[] { "#716" });

        t.Variant("Team", 585, new[] { 584 }, War, Lucita,
            "\"The more intimately you know the people beside you, the sharper you fight as a team. Old army trick. And this council " +
            "has a real war on its hands now.\"", new[] { "#681" });
        t.Variant("Defend", 616, new[] { 615 }, War, Lucita,
            "\"You only know how to defend someone once you know them intimately. Old army trick. Now that we're actually at war, " +
            "we'll be glad of it.\"", new[] { "#692" });

        t.Variant("Sleep527", 527, new[] { 526, 535, 573, 691 }, War, Narrator,
            "I drifted off at last, though my sleep stayed thin and restless. On the nightstand, I had pulled the telephone to " +
            "the edge, right where my hand could reach it.",
            new[] { "#2" });
        t.Register();
    }

    // ------------------------------------------------------------------ c320 the royal yacht

    private static void RegisterYacht()
    {
        var t = new Talk(Yacht, "ZilleWar.SE.Fam.Yacht.");

        // Vina on the yacht's upkeep ([42]/[45]/[48]).
        t.Variant("Upkeep42", 42, new[] { 39 }, Active, Vina,
            "\"Why should Rizia pay to keep the King's pleasure yacht polished while our soldiers are sleeping in the mud up north? " +
            "Don't you agree, Mr. Sazon?\"", new[] { "#43" });
        t.Variant("Upkeep45", 45, new[] { 44 }, Active, Vina,
            "\"Either way, the country has no business paying to keep the King's pleasure yacht gleaming while our soldiers are " +
            "sleeping in the mud up north.\"", new[] { "#46" });
        t.Variant("Upkeep48", 48, new[] { 47 }, Active, Vina,
            "\"But spend public money on a ship? With our soldiers in the mud up north, Mr. Sazon?\"", new[] { "#49" });

        // Settled at the table ([50] -> [54]): the heir of House Sazon on Zille, the land his father's rebellion cost Brenas.
        t.Line("Zille", Manus,
            "\"Before we begin, Your Majesty, allow me one word. I wanted Zille back without a single shot fired. My father's " +
            "rebellion is what cost Brenas that land, and I had hoped my generation could win it back with ink and signatures. " +
            "Instead, Brenas is sending its sons north. All I ask is that you bring as many of them home as you can.\"", new[] { "ZilleHand" }, condition: AuditT45.Fighting, hooks: From(50));
        // The King sought the ceasefire at this turn's War Council.
        t.Line("ZilleCeasefire", Manus,
            "\"Before we begin, Your Majesty, thank you for calling a halt to the fighting. I always wanted Zille back without " +
            "a shot fired, and after the sons Brenas has buried this month, none of us will soon forget why.\"", new[] { "ZilleHand" },
            condition: $"{WarFlags.L(WarFlags.Ceasefire)} and {WarFlags.LNot(WarFlags.Liberated)}", hooks: From(50));
        t.Line("ZilleHand", Narrator, "Under the table, Vina reached over and gripped Manus's hand.", new[] { "#54" });

        // Vina's correspondence with Hegel ([806]/[807] -> [809]): the Chancellor's latest letter.
        t.Line("Hegel", Vina,
            "\"Konstantium didn't put him off. He wrote again: Valgsland will send no ship, he says, yet it will not sit back " +
            "while two governments spend workers' lives over an expired lease. I'm fairly sure he meant for me to show you.\"", new[] { "#809" },
            condition: Active, hooks: From(806, 807));

        // [990] "Cheer up. It's not like anyone died." -> [1014] -> [1015] "Please, Father. You're making it worse."
        t.Variant("Died", 1015, new[] { 1014 }, Active, Vina,
            "\"People are dying up north every day, Father. Try remembering that before you crack a joke.\"", new[] { "#1007" });

        // [1251] "I can't solve our myriad domestic and international crises while shepherding Rizia through the transition..."
        t.Variant("Pressure", 1251, new[] { 1243, 1247, 1249 }, Active, Romus,
            "\"I've got an army in the field and a dozen crises crowding my desk. Don't ask me to steer Rizia into democracy in " +
            "the middle of a war. Maybe in another decade.\"",
            new[] { "#1252" });
        t.Register();
    }

    // ------------------------------------------------------------------ decisions

    private static void RegisterDecisions()
    {
        Decision(Transport, o => !IsActive ? null :
            "Rizia's public transport network was already straining under growing demand and swelling passenger numbers. Since " +
            "the declaration of war, military trains hauling reservists, munitions and fuel north have claimed priority on every " +
            "line, leaving civilian timetables in tatters. Transport officials are pressing for urgent action, warning that tracks " +
            "and rolling stock worn this thin could soon fail the army alongside the public.\n\nYour decision will shape daily " +
            "life across the realm, and how quickly our soldiers reach the front.");
        Decision(YachtDecision, o => !IsActive ? null :
            "Commissioned in 1901, the royal yacht Rizania is beginning to show her age. Restoring her would carry real symbolic " +
            "weight for the Crown, yet it would tie up the Monqiz yards and their craftsmen when the navy needs every berth for " +
            "the war in the north. Selling the antique vessel is one way out. The navy, however, has asked whether a fast hull " +
            "with wide state rooms might carry the wounded home from the front.");
    }

    private static void OnDecisionShow()
    {
        if (DecisionManager.CurrentDecisionName != YachtDecision || !IsActive || Variables.GetInt("RiziaDLC.Resources_Budget") < 1)
        {
            return;
        }

        DecisionManager.AddOption(HospitalOption);
    }

    private static void OnDecisionFinished(DecisionOptionInfo o)
    {
        if (o?.DecisionName != YachtDecision || o.Text != HospitalOption)
        {
            return;
        }

        try
        {
            Lua("Variable[\"RiziaDLC.Resources_Budget\"] = (Variable[\"RiziaDLC.Resources_Budget\"] or 0) - 1; " +
                "Variable[\"RiziaDLC.Country_PublicOpinion\"] = (Variable[\"RiziaDLC.Country_PublicOpinion\"] or 0) + 1;");
            Variables.Set(VarYachtHospital, true);
            NewsWire.Publish("SE_Fam_YachtHospital", "RH", "Royal Yacht Rizania Joins the Fleet as a Hospital Ship", P(
                "The RN Rizania will forgo a fresh coat of paint for a far nobler duty. By His Majesty's command, the storied " +
                "royal yacht, commissioned in 1901, has been turned over to the Royal Navy. At the Monqiz yards, she is being " +
                "refitted as a hospital ship to ferry wounded soldiers home from the northern front.",
                "Her state rooms are being cleared to serve as wards, and her dining saloon will become an operating theater. " +
                "\"For half a century, the Rizania has carried kings,\" a palace spokesman declared. \"It is only fitting that " +
                "she now carry the brave men who fight for them.\""));
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Royal yacht hospital option failed: {ex}");
        }
    }

    // ------------------------------------------------------------------ press

    private static void RegisterPress()
    {
        // Rufus Gragg's party column, written as if nothing had happened in Konstantium.
        foreach (string name in new[] { "Turn04_RH_Gossip_Winery", "Turn04_RH_Gossip_Winery_Lucita" })
        {
            bool lucita = name.EndsWith("Lucita", StringComparison.Ordinal);
            News(name, (_, _) => WineryGossip(lucita),
                _ => lucita ? "Rufus Gragg’s Royal Gossip: King, Duchess Pop The Cork as the Country Goes to War"
                            : "Rufus Gragg’s Royal Gossip: War or No War, Valenqiris Uncorks");
        }

        // "Which color will the King paint his boat?" while the navy fights.
        News("Turn05_RH_Decision_RoyalYachtRestoration_Gossip", (_, _) => P(
                "No sooner did the Treasury announce funds to restore the King's Royal Yacht, the RN Rizania, than letters began " +
                "pouring onto your humble columnist's desk. Not to debate the shade of paint, dear readers, though gold is still " +
                "the only truly royal choice. No, everyone is writing about the timing.",
                "With our boys up north and the Monqiz yards running round the clock for the navy, more than a few of you are " +
                "asking whether the old girl could not have waited a few more months. The palace insists the refit is a matter " +
                "of national heritage and will not delay a single warship. Naturally, your columnist takes them at their word, " +
                "and will keep counting the ships all the same."),
            _ => "Rufus Gragg's Royal Gossip: New Paint for the Royal Yacht, Now?", s => s == StActive);

        // The Commander of the Armed Forces at a southern memorial in the middle of the northern war.
        Report("Turn05_Montaklar_CarlosVisitsMemorial", (_, _) => P(
                "General Carlos Robles Azaro paid a brief visit to the mausoleum near the southern border to honor the fallen " +
                "soldiers of the Reclamation War before returning to the general staff and the war in Zille. Azaro is the sole " +
                "surviving officer of the encircled brigade at Ziqes.",
                "He placed a wreath at the memorial as the royal band played a mournful hymn. Accompanying officers report that " +
                "he stood in silence before the names of his fallen comrades for some time, and that on the drive back to the " +
                "airfield he asked only for the latest casualty lists from the north."),
            when: s => s == StActive);
    }

    private static string WineryGossip(bool lucita)
    {
        var paragraphs = new List<string>
        {
            "Anyone who missed the \"Romus the Red\" uncorking gala in Qalus last night was surely hunched over the wireless like " +
            "the rest of us. Winemaking's favorite power couple, Lord Eduard and Lady Sephina, threw open their doors to the Royal " +
            "Family, the Royal Council and the cream of the Valenqiris elite, from estate owner and noted wine patron Fabien Toras " +
            "to heavyweight investor Gustav Montrel.",
            AnDeclaration.Route("Forget the wine. Inside the tent, all anyone talked about was Konstantium.",
                "Forget the wine. Inside the tent, all anyone talked about was the King's speech from the palace balcony that " +
                "morning.") +
            " Between pours, your humble columnist kept score: three viscounts bragging at full volume about their sons in the " +
            "reserve, and one baroness who made sure nobody within earshot escaped hearing she had already knitted her first pair " +
            "of socks for the front.",
        };
        if (Variables.GetBool(EarlyT4.VarToastSoldiers))
        {
            paragraphs.Add("And the King? His Majesty raised the very first glass of his own vintage to the soldiers marching north. " +
                           "There wasn't a dry eye in the tent, and only partly because of the wine.");
        }

        if (lucita)
        {
            paragraphs.Add("But the real guest of honor was Duchess and Councilor Lucita Azaro, whose gorgeous gown was turning heads " +
                           "even before His Majesty invited her onstage to pour the first glass together. Who was minding the war while our " +
                           "War Councilor was minding the wine? Don't write in, dear readers. It was a rhetorical question.");
        }

        paragraphs.Add("A fabulous night of dancing, hobnobbing and -- of course -- sampling the wares ensued, though unfortunately we " +
                       "members of the press were kicked out of the venue before anything juicy could happen. You'll just have to use " +
                       "your imagination.");
        return P(paragraphs.ToArray());
    }
}
