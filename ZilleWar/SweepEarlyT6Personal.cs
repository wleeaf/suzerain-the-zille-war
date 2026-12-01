using SuzerainModdingKit;
using static ZilleWar.Talk;
using static ZilleWar.SweepEarlyKit;

namespace ZilleWar;

/// <summary>
/// The personal scenes of Turn 6 that EarlyT6 only partly covered:
/// - the Sovereign Memorial Commemoration with Estela (P_Cemetary): a minute of silence for the fallen of Zille, what Lena
///   would make of the war, and the vows at Valero's tomb in the right tense;
/// - the date with Lucita in Terador (P_LucitaAzaroUpdate): the empty hangars, Carlos' telephone call from the front, the
///   King's peacetime boasts while an army is in Zille, a toast to the soldiers;
/// - the border investigation (A_BorderInvestigationResults): who runs the Zille war once the war councilor is arrested,
///   and Reinhart's taunt about an army already busy in the north;
/// - the news and reports these scenes enable, and three Turn 6 decisions whose premise the war changes.
/// </summary>
internal static class SweepEarlyT6Personal
{
    private const string Cemetery = "Rizia/Turn 6/P_Cemetary";
    private const string Terador = "Rizia/Turn 6/P_LucitaAzaroUpdate";
    private const string Investigation = "Rizia/Turn 6/A_BorderInvestigationResults";

    private const string Estela = "Estela Toras";
    private const string Lucita = "Lucita Azaro";
    private const string Laurento = "Laurento Esquibel";
    private const string Axel = "Axel Reinhart";

    /// <summary>The King asked Estela what Lena would have made of the war with Wehlen.</summary>
    public const string VarAskedLena = "ZilleWar.SE_Pers_AskedLenaWar";
    /// <summary>The King raised his glass "to our soldiers in Zille" with Lucita in Terador.</summary>
    public const string VarToastZille = "ZilleWar.SE_Pers_ToastZille";

    public static void Register()
    {
        foreach (string v in new[] { VarAskedLena, VarToastZille })
        {
            Variables.Register(v);
        }

        CemeteryScene();
        TeradorScene();
        InvestigationScene();
        Decisions();
        Press();
    }

    public static void OnStep()
    {
    }

    // ================================================================== c370 The National Mausoleum

    private static void CemeteryScene()
    {
        var t = new Talk(Cemetery, "ZilleWar.SE.Pers.Cemetery.");

        // [4] "...the annual Sovereign Memorial Commemoration..." -> [184] Hugo was overseeing the ceremony.
        t.Line("SilenceActive", Narrator,
            "I looked down at the program in my hand. Hugo had added a line this year: after the roll of kings, a minute of silence " +
            "for the soldiers fallen in Zille. Already, the list of their names ran longer than the list of kings.",
            new[] { "#184" }, condition: Active, hooks: From(4));
        t.Line("SilenceWon", Narrator,
            "I ran my eyes down the program and stopped at the line Hugo had added this year. Right after the roll of kings, a " +
            "minute of silence for the soldiers who had fallen bringing Zille home.",
            new[] { "#184" }, condition: Liberated, hooks: From(4));
        t.Line("SilenceLost", Narrator,
            "Hugo had added one careful line to this year's program: a minute of silence for the soldiers who had fallen in Zille. " +
            "I stared at the bare wording. Nobody at the palace had yet found a way to say what they had died for.",
            new[] { "#184" }, condition: AuditT6.Lost, hooks: From(4));
        ForDivided((id, cond, ours, theirs, _) => t.Line("SilencePart" + id, Narrator,
            $"I read the line Hugo had added to this year's program twice: a minute of silence for the soldiers who had fallen " +
            $"in Zille. They had brought {ours} home. {theirs} still lay beyond an armistice line, and the list of their names " +
            $"ran terribly long.",
            new[] { "#184" }, condition: cond, hooks: From(4)));

        // [291] "To think... if only she was around to talk to Wiktor Smolak now."
        t.Variant("Smolak", 291, new[] { 290 }, Declared, Estela,
            "\"To think... if only she had been here to get Wiktor Smolak in a room before it ever came to guns.\"", new[] { "#587" });

        // [27] Lena persuaded Estela to open the borders to Wehzek refugees: what would she make of a war with Wehlen?
        t.Choice("Lena", "\"Mother... what do you think she would make of this war with Wehlen?\"", new[] { "LenaActive", "LenaWon", "LenaLost" },
            condition: $"({Active} or {Liberated} or {LostOrStopped}) and {NotSet(VarAskedLena)}",
            script: Set(VarAskedLena, "true"), hooks: From(27));
        t.Line("LenaActive", Estela,
            "\"She would ask after the Wehzek families in Zille first, and our soldiers second. Then she would fix you with that " +
            "look and ask what you mean to do with both once the guns fall quiet. Have an answer ready, darling.\"", new[] { "#587" }, condition: Active);
        t.Line("LenaWon", Estela,
            "\"She'd be glad Zille is home. Then she'd pack a bag and catch the first train north, making sure the Wehzeks who " +
            "stayed are treated like Rizians. Somebody ought to.\"", new[] { "#587" }, condition: Liberated);
        t.Line("LenaLost", Estela,
            "\"She would take your hand and not say a word. God knows she had the grace for it. Your mother never quite learned " +
            "that trick.\"",
            new[] { "#587" }, condition: LostOrStopped);

        // [374] (Pales war) "...While I understand you have your sights set on Zille, I believe this is what's best."
        t.Variant("PalesToo", 374, new[] { 383 }, Active, Romus,
            "\"In the spirit of transparency, I mean to reclaim Pales too. Our soldiers will settle Zille. Pales is Father's unfinished " +
            "business, and I refuse to leave it undone.\"", new[] { "#381" });
        t.Variant("PalesNext", 374, new[] { 383 }, Liberated, Romus,
            "\"In the spirit of transparency, Zille was only the start. I intend to take Pales back as well, and put right the " +
            "rest of Father's mistakes.\"", new[] { "#381" });
        t.Variant("PalesAfterLoss", 374, new[] { 383 }, LostOrStopped, Romus,
            "\"In the spirit of transparency, I still mean to reclaim Pales. Zille did not end as I wanted. Pales will be a different " +
            "story.\"",
            new[] { "#381" });

        // [903] (no Pales war) "I vow that I will rectify your mistakes. I will take back Zille and become the greatest king..."
        t.Variant("VowActive", 903, new[] { 896 }, Active, Romus,
            "\"I vow to undo your mistakes. Even as I stand here, our soldiers are taking Zille back, and I will become the greatest " +
            "king Rizia has ever known.\"", new[] { "#905" });
        t.Variant("VowWon", 903, new[] { 896 }, Liberated, Romus,
            "\"Your worst mistake is finally erased, Father. Zille belongs to Rizia again. Now watch me become the greatest king " +
            "this realm has ever known.\"",
            new[] { "#905" });
        t.Variant("VowLost", 903, new[] { 896 }, AuditT6.Lost, Romus,
            "\"I tried to take Zille back by force, Father, and I failed. Hear my vow: it will not be the last time Rizia tries.\"",
            new[] { "#905" });
        t.Variant("VowPart", 903, new[] { 896 }, AuditT6.Part, Romus,
            "\"Zille city is ours again, Father. I swear I will set the rest of your mistakes to rights, and become the greatest " +
            "king Rizia has ever known.\"",
            new[] { "#905" });
        t.Register();
    }

    // ================================================================== c375 The date in Terador

    private static void TeradorScene()
    {
        var t = new Talk(Terador, "ZilleWar.SE.Pers.Terador.");

        // The air force base: half of its squadrons are over Zille. ([766] airforce focus, [769] no focus -> [770])
        t.Line("Hangars", Narrator,
            "Even so, half the hangars gaped empty, their squadrons out over Zille. Everywhere we walked, the ground crews talked " +
            "of little else.",
            new[] { "#770" }, condition: Active, hooks: From(766, 769));

        // [85] The server left to fetch our drinks -> [86] Lucita gestured out the window.
        t.Line("FrontHeld", Lucita,
            "\"Before our drinks arrive: Carlos rang the base this afternoon. Our flag still flies over Zille city, and the Wehzeks " +
            "have called off their counterattacks for the night.\"", new[] { "FrontPause" }, condition: $"{Active} and {CityHeld}", hooks: From(85));
        t.Line("FrontNotHeld", Lucita,
            "\"Before our drinks arrive: Carlos rang the base this afternoon. The Wehzeks still hold Zille city, and his message " +
            "was brief. More shells, less advice.\"", new[] { "FrontPause" }, condition: $"{Active} and not ({CityHeld})", hooks: From(85));
        t.Line("FrontPause", Narrator,
            "Neither of us spoke for a beat. Somewhere to the north, men were digging in for the night while I sat waiting on " +
            "cocktails.",
            new[] { "#86" });

        // [116] "I can't believe we came so close to war. It would've been a terrible mistake."
        t.Variant("CloseToWar", 116, new[] { 94 }, Active, Romus,
            "\"To think we came a hair's breadth from a second war. One is more than enough for this year.\"", new[] { "#117" });

        // [267] "A strong military is like a theater costume... it's ridiculous to use it in real life."
        t.Variant("Costume", 267, new[] { 121, 264 }, Declared, Romus,
            "\"A strong military is like a fine blade. You draw it for Zille, not to squabble over a gas field.\"", new[] { "#283" });

        // [269] "I took the throne with the aim of avoiding conflict. I am proud to have stayed the course."
        t.Variant("Course", 269, new[] { 272 }, Declared, Romus,
            "\"I took this crown to steer clear of needless wars. Zille was necessary. Pales would have been folly.\"", new[] { "CourseA" });
        t.Logic("CourseA", new[] { "CourseOn", "CourseLib", "CoursePart", "CourseLost" });
        t.Line("CourseOn", Lucita,
            "\"Only a lost war gets called needless, Your Majesty. See that Zille doesn't end up one.\"", new[] { "#284" }, condition: Active);
        t.Line("CourseLib", Lucita, "\"Easy to say once you've won yours, Your Majesty.\"", new[] { "#284" }, condition: Liberated);
        t.Line("CoursePart", Lucita,
            "\"You brought part of Zille home, Your Majesty. History can argue over whether the rest makes it needless.\"", new[] { "#284" },
            condition: AuditT6.Part);
        t.Line("CourseLost", Lucita,
            "\"Zille was never needless, Your Majesty. It was finished badly. That is another sin altogether.\"", new[] { "#284" },
            condition: AuditT6.Lost);

        // [279] after "I'm a lover, not a fighter."
        t.Variant("Frisson", 279, new[] { 278 }, Active, Lucita,
            "\"Coming from the man with an army in Zille? Still, what's love without a little frisson?\"", new[] { "#284" });

        // [374] "...reassured them that Rizia will be ready for the next war, if and when it ever comes."
        t.Variant("ReadyActive", 374, new[] { 372 }, Active, Lucita,
            "\"And Zille has put their minds at ease. A king who fights for Rizian soil speaks my family's language.\"", new[] { "#581" });
        t.Variant("ReadyWon", 374, new[] { 372 }, Liberated, Lucita,
            "\"And Zille quieted most of the grumbling. A king who takes back Rizian soil by force speaks my family's language.\"",
            new[] { "#581" });
        t.Variant("ReadyLost", 374, new[] { 372 }, LostOrStopped, Lucita,
            "\"But after Zille, they are asking whether the army you built was ever ready for the war you picked. I have no easy " +
            "answer for them.\"",
            new[] { "#581" });

        // [808] the toast menu.
        t.Choice("Toast", "\"To our men fighting in Zille.\"", new[] { "ToastA" },
            condition: Active, script: Set(VarToastZille, "true"), hooks: From(808));
        t.Line("ToastA", Narrator, "Our glasses met, and she held my gaze without blinking.", new[] { "ToastB" });
        t.Line("ToastB", Lucita, "\"To Zille. May they come home before the next vintage is poured.\"", new[] { "#815" });

        // [674] (gas deal, no Pales war) "Peace between Rizia and Pales, and not a single drop of blood shed."
        t.Variant("Peace", 674, new[] { 541 }, Active, Lucita,
            "\"Peace with Pales, and not a drop of blood spilled in the south. If only Smolak came at so cheap a price.\"",
            new[] { "#690", "#696", "#693", "#682" });
        t.Register();
    }

    // ================================================================== c371 The border investigation

    private static void InvestigationScene()
    {
        var t = new Talk(Investigation, "ZilleWar.SE.Pers.Investigation.");

        // [152] Reinhart's taunt is covered by AuditT6 (ReinhartLib/Part/Lost); the war is over by T6 s8.

        // [172] after the call that ends in the arrest: who now runs the war in the north?
        t.Line("Carlos", Laurento,
            "\"Someone had better ring General Robles Azaro and tell him he is short a war councilor. Better he hears it from " +
            "the palace than off the wireless.\"",
            new[] { "#173" }, condition: WarFlags.LDeclared, hooks: From(172));
        t.Register();
    }

    // ================================================================== decisions

    private static void Decisions()
    {
        Decision("Turn06_Decision_Protest_MediaCensorship", o => !IsActive ? null : o.TrimEnd() +
            "\n\nTo the protesters, the war in Zille only sharpens the grievance. Word from the front reaches Iza solely through " +
            "official bulletins, and several of the marching students hail from the city's Wehzek families, charging that the " +
            "censors let through only what the palace wants read about the war.");
        Decision("Turn06_Decision_ProvincialObstruction_PenaltyWarning", o => !IsActive ? null : o.TrimEnd() +
            "\n\nNow the bottleneck is biting into the war effort. Requisitions bound for the Zille front pile up unsigned on " +
            "provincial desks, leaving the General Staff to complain that its orders move through the provinces slower than its " +
            "own trains.");
        Decision("Turn06_Decision_WestTradeReduced_Penalty", o => !IsActive ? null : BeforeTag(o,
            "Buyers sourcing spare parts and ammunition for the Zille front are being kept waiting longest of all."));
    }

    // ================================================================== press

    private static void Press()
    {
        foreach (string name in new[] { "Turn06_RH_Sov_Memorial_Commemoration", "Turn06_RH_Sov_Memorial_NoVina" })
        {
            bool noVina = name.EndsWith("NoVina", StringComparison.Ordinal);
            News(name, (s, _) => P(
                    "High above Porte Drazon, Rizia gathered at the National Mausoleum for the annual Sovereign Memorial Commemoration, " +
                    "paying solemn homage to its late monarchs. " + By(s,
                        "For the first time in living memory, the roll of kings gave way to a hushed minute of silence for the " +
                        "Royal Army soldiers fallen in the war for Zille. Outside the mausoleum gates, families from Brenas and " +
                        "Cardesse stood among the crowd with sons still at the front.",
                        "For the first time in living memory, the roll of kings gave way to a minute of silence for the Royal " +
                        "Army soldiers who gave their lives to bring Zille back to the Kingdom. In the front rows stood several " +
                        "veterans of the campaign, a few still wearing their bandages.",
                        "Once the roll of kings closed, a heavy minute of silence followed for the soldiers who fell in Zille. " +
                        "Turnout was noticeably thinner than in past years, and palace officials requested that the press refrain " +
                        "from photographing the bereaved families.",
                        $"After the roll of kings, the assembly bowed its head in a minute of silence for the soldiers who brought " +
                        $"{Front.HeldWords} home. {Front.WehzekWords} still {(Front.Wehzek.Count > 1 ? "lie" : "lies")} behind " +
                        $"the armistice line, and the families of the fallen kept quietly to the back of the crowd."),
                    "All eyes turned to former queen Estela Toras, appearing at the ceremony for the first time since the passing " +
                    "of her late husband, the king. Given the deep bond they shared across the years, her poised presence drew " +
                    "quiet admiration for her strength and resilience." +
                    (noVina ? " Yet one shadow lingered over the gathering: Princess Vina, held captive in Pales, was sorely missed." : ""),
                    "Honoring the crowns of yesterday, the ceremony reminded every citizen that Rizia endures through unity and " +
                    "remembrance, never more so than in an hour when that unity stands on trial."),
                s => s == StActive || s == StWon
                    ? "Sovereign Memorial Commemoration Honors the Fallen of Zille"
                    : "Kings and Soldiers Remembered at Sovereign Memorial Commemoration");
        }

        News("Turn06_G_BorderIncidentHandled", (s, _) => P(
                "Foreign capitals have commended Rizia and Pales for defusing their recent border incident, after Rizia moved " +
                "swiftly to arrest those responsible once their hand in the plot came to light. Envoys from both ATO and CSP noted " +
                "their satisfaction that the flashpoint did not widen into a broader conflict.",
                s == StActive
                    ? "In Konstantium, the relief was hardly for Pales alone. With the Rizian army already committed against Wehlen " +
                      "in Zille, diplomats had braced for a second front in the south. \"King Romus already has one war too many,\" " +
                      "one ATO official remarked. \"For once, he seems to know it.\""
                    : "So close on the heels of the Zille war, the restraint drew marked relief in Konstantium. Diplomats there " +
                      "had begun to worry that the kingdom had developed a taste for redrawing its borders by force.",
                s == StActive
                    ? "Even so, the arrest strips Rizia of the councilor steering the Zille campaign. Wehzek state radio wasted " +
                      "no time branding the shake-up \"a sign of panic in Porte Drazon.\""
                    : "Duchess Lucita Azaro, the architect of Rizia's Zille campaign, remains held in custody in Porte Drazon."),
            s => s == StActive ? "Rizia Arrests War Councilor, Averting a Second Front" : null);

        News("Turn06_RH_LucitaArrested", (s, _) => P(
            "Shockwaves are rippling across the Kingdom after the arrest on treason charges of Duchess Lucita Azaro, scion of " +
            "royal House Azaro and interim Councilor of War and Security. Authorities accuse the Duchess of staging a false flag " +
            "attack along the Pales border, a reckless scheme that might well have dragged Rizia into a second war with the Grand " +
            "Duchy.",
            "Her arrest came on the heels of a joint international inquiry commissioned by His Majesty and Palesian Duke Axel " +
            "Reinhart. What drove the Duchess to such lengths remains a mystery, yet across the realm her conduct is viewed as " +
            "a bitter betrayal of nation and Crown alike.",
            s == StActive
                ? "The timing could scarcely be graver. As Councilor of War, the Duchess oversaw the Royal Army's campaign in " +
                  "Zille; until a successor is named, direction passes to General Carlos Robles Azaro. The Herald is assured that " +
                  "northern operations continue as planned, and that our soldiers at the front answer to the Crown before any " +
                  "family."
                : "Earlier this year, as Councilor of War, the Duchess oversaw the Royal Army's Zille campaign. Pressed on whether " +
                  "the conduct of that war will now face scrutiny as well, palace officials kept their counsel.",
            "His Majesty King Romus has voiced profound disappointment at the Duchess's conduct, affirming that justice will run " +
            "its course strictly under the laws of the land."));

        Report("Turn06_Terador_AirbaseVisit", (_, _) =>
            "Accompanied by Duchess Azaro, King Romus toured the Terador air force base to inspect Rizia's air forces and meet " +
            "several of the kingdom's most decorated pilots. With a number of the base's squadrons away flying in support of the " +
            "Royal Army's operations in Zille, the King reportedly spent much of his visit with the ground crews preparing aircraft " +
            "for the northern front.", when: s => s == StActive);
    }
}
