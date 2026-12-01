using SuzerainModdingKit;
using static ZilleWar.Talk;
using static ZilleWar.SweepEarlyKit;

namespace ZilleWar;

/// <summary>
/// The Turn 6 Pales war scenes, filling what EarlyT6 left out:
/// - the general staff briefing (c357): the Council Chambers have been a war room since Konstantium, Carlos has been
///   running the Zille war from it, the opt-out hands the south to the Staff but the north stays with the King, and the
///   closing line knows about Zille;
/// - the Duke's war call (c368): the closing line after a won or lost Zille war;
/// - the Aureus deal signing (c369): Reinhart's remark, Vina's question, Laurento's "one war is enough", the speech option;
/// - the balcony speech (c372): the Zille line becomes present (or past) tense;
/// - the war decisions of Turns 4 and 6 (production lines, alert drills, enlistments, the simulation) are reworded while
///   the Zille war colours them;
/// - the papers' Pales war headlines, the simulation, the speech reactions and the arms factories learn about Zille.
/// </summary>
internal static class SweepEarlyT6War
{
    private const string AskedNorthCommand = "ZilleWar.SE_War_Asked_NorthCommand";
    private const string ReportVolunteers = "ZilleWar.SE_War_Report_Volunteers";

    private const string Taddeus = "Taddeus Azaro";
    private const string Laurento = "Laurento Esquibel";
    private const string Vina = "Vina Toras";
    private const string Axel = "Axel Reinhart";

    public static void Register()
    {
        foreach (string v in new[] { AskedNorthCommand, ReportVolunteers })
        {
            Variables.Register(v);
        }

        GeneralStaff();
        DukeCall();
        DealSigning();
        Balcony();
        Decisions();
        Press();
        PalesIncidentPress.Register();
    }

    // ================================================================== c357 The general staff briefing

    private static void GeneralStaff()
    {
        const string conv = "Rizia/Turn 6/SnO_WarEruptionBriefing";
        var t = new Talk(conv, "ZilleWar.SE.War.Staff.");

        // "I had only ever seen members of the Royal Council in this room before." The room has been a war room since Konstantium.
        t.Variant("RoomActive", 99, new[] { 511 }, Active, Narrator,
            "Since Konstantium, the Council Chambers had belonged to the generals. Today there were twice as many of them. Every " +
            "single top-ranking general and admiral in Rizia was in attendance, and the map of Zille had been pushed to the far end " +
            "of the table to make room for Pales.", new[] { "#102" });
        t.Variant("RoomOver", 99, new[] { 511 }, Over, Narrator,
            "After Zille, the Council Chambers had never quite belonged to the councillors again. Today military staff packed " +
            "the hall once more, boots and gold braid wall to wall: every top-ranking general and admiral in Rizia was there.", new[] { "#102" });
        t.Variant("RoomReclamation", 512, new[] { 510 }, Active, Narrator,
            "I had not seen this room so crowded since the opening days of the Reclamation War. Since Konstantium it had hardly " +
            "been empty an hour, yet today even the Zille map had been shoved aside for Pales. Every top-ranking general and admiral " +
            "in Rizia stood waiting.", new[] { "#102" });

        // "...best known for his defense of Porte Drazon during the Uprising." He has run the Zille war from this room.
        t.Variant("CarlosActive", 541, new[] { 543 }, Active, Narrator,
            "Beside them stood General Carlos Robles Azaro, famous for holding Porte Drazon during the Uprising. Since Konstantium " +
            "he had barely seemed to leave this room, directing the war in Zille from the very table in front of us.", new[] { "#542" });
        t.Variant("CarlosOver", 541, new[] { 543 }, Over, Narrator,
            "Beside them stood General Carlos Robles Azaro, quiet and straight-backed. Men knew him for holding Porte Drazon during " +
            "the Uprising; lately, they knew him for the campaign in Zille.", new[] { "#542" });

        // The King hands the invasion of Pales to the Staff ([273]). The north is another matter.
        t.Line("North1", Taddeus,
            "\"The south, then. And the north, Your Majesty? Carlos tells me you have been moving the tokens on the Zille map yourself.\"",
            new[] { "North2" }, condition: $"{Active} and {NotSet(AskedNorthCommand)}", script: Set(AskedNorthCommand, "true"),
            hooks: From(273));
        t.Choice("North2", "\"Zille stays in my hands, General.\"", new[] { "North3" });
        t.Line("North3", Taddeus, "\"As you command.\"", new[] { "North3_n" });
        t.Line("North3_n", Narrator, "Taddeus gave a crisp, soldier's nod.", new[] { "North3_s" });
        t.Line("North3_s", Taddeus,
            "\"The General Staff takes the south; the King holds the north. I have seen worse arrangements in my time.\"",
            new[] { "#264" });

        // "And there it was. The Invasion of Pales was about to begin."
        t.Variant("BeginActive", 469, new[] { 468 }, Active, Narrator,
            "And there it was. The Invasion of Pales stood on the doorstep, and the war in Zille was nowhere near finished.", new[] { "#576" });
        t.Variant("BeginWon", 469, new[] { 468 }, Liberated, Narrator,
            "And there it was. Zille was back in our hands, and the Invasion of Pales was about to begin.", new[] { "#576" });
        t.Variant("BeginLost", 469, new[] { 468 }, AuditT6.Lost, Narrator,
            "And there it was. The Invasion of Pales was about to begin, before Rizia had even put away its mourning for Zille.", new[] { "#576" });
        ForDivided((id, cond, ours, theirs, be) => t.Variant("BeginPart" + id, 469, new[] { 468 }, cond, Narrator,
            $"And there it was. The Invasion of Pales was about to begin, with {ours} back under our flag and {theirs} still stranded " +
            $"behind the armistice line.", new[] { "#576" }));
        t.Register();
    }

    // ================================================================== c368 The Duke's war call

    private static void DukeCall()
    {
        const string conv = "Rizia/Turn 6/FPnT_DukeWarPhoneCall";
        var t = new Talk(conv, "ZilleWar.SE.War.Duke.");

        // EarlyT6 has the Active version of [78].
        // "barely fallen silent" only when the liberation came at Phase III (Turn 6); a Turn 4 or 5 liberation is a season old
        string endT = $"(Variable[\"{VictoryParade.VarEndTurn}\"] or 0)";
        string earlyEnd = $"({endT} == 4 or {endT} == 5)";
        t.Variant("BegunWon", 78, new[] { 88 }, $"{Liberated} and not {earlyEnd}", Narrator,
            "Just like that, the Second Pales War had begun, before the barrels in Zille had even gone cold.", new[] { "#90" });
        t.Variant("BegunWonEarly", 78, new[] { 88 }, $"{Liberated} and {earlyEnd}", Narrator,
            "Just like that, the Second Pales War had begun. Zille had been back under our crown for barely a season.", new[] { "#90" });
        t.Variant("BegunLost", 78, new[] { 88 }, $"{AuditT6.Lost} and {WarFlags.LNot(WarFlags.Ceasefire)}", Narrator,
            "Just like that, the Second Pales War had begun. One defeat this year already burned in my throat. I had no intention " +
            "of losing a second war.",
            new[] { "#90" });
        t.Variant("BegunCeasefire", 78, new[] { 88 }, $"{AuditT6.Lost} and {WarFlags.L(WarFlags.Ceasefire)}", Narrator,
            "Just like that, the Second Pales War had begun. Once this year I had called a halt before finishing what I started. " +
            "I was not going to stop short twice.", new[] { "#90" });
        t.Variant("BegunPart", 78, new[] { 88 }, AuditT6.Part, Narrator,
            "Just like that, the Second Pales War had begun. Zille had stopped short at an armistice line, unfinished. This war, " +
            "I meant to see through.",
            new[] { "#90" });
        t.Register();
    }

    // ================================================================== c369 The Aureus deal signing

    private static void DealSigning()
    {
        const string conv = "Rizia/Turn 6/SnO_PalesDealSigning";
        var t = new Talk(conv, "ZilleWar.SE.War.Signing.");

        // Reinhart, after his opening words on the "thaw between Pales and Rizia".
        string[] afterDuke = { "#55", "#54", "#113", "#56" };
        t.Line("DukeActive", Axel,
            "\"Between the two of us, Your Majesty, it is a genuine relief to trade ink with Rizia instead of artillery. My generals " +
            "have been studying every dispatch out of Zille like scripture.\"", afterDuke, condition: Active, hooks: From(51, 52));
        t.Line("DukeWon", Axel,
            "\"I will be candid, Your Majesty: my generals read every dispatch from Zille twice over. I am very glad it is a pen " +
            "we are sharing today.\"", afterDuke, condition: Liberated, hooks: From(51, 52));
        t.Line("DukeLost", Axel,
            "\"I was sorry to read the reports from Zille, Your Majesty, truly I was. All the more reason today matters: Rizia " +
            "still has friends in the south.\"", afterDuke, condition: AuditT6.Lost, hooks: From(51, 52));
        t.Line("DukePart", Axel,
            "\"The casualty lists from Zille made grim reading, Your Majesty, truly they did. Still, word is Zille city flies " +
            "your banner again. On a day like this, it is good to know Rizia still has friends in the south.\"", afterDuke, condition: AuditT6.Part, hooks: From(51, 52));

        // Vina has spent the war in Pales as liaison.
        t.Line("Vina", Vina,
            "\"I can't cross a corridor here without someone asking about Zille, Father. The Duke's ministers, the press, even " +
            "the man polishing the banisters. I tell them I only know what's in the papers, and honestly, that's barely a lie.\"",
            new[] { "#362", "#44", "#45", "#46" }, condition: Active, hooks: From(43));

        // "No time to dwell on that now. We are here to celebrate."
        const string oneWar = "\"Hardly the evening to dwell on that, Your Majesty. We came to celebrate, and frankly, one war " +
                              "at a time is quite enough for any kingdom.\"";
        t.Variant("Laurento174", 174, new[] { 171 }, Active, Laurento, oneWar, new[] { "#339" });
        t.Variant("Laurento181", 181, new[] { 178 }, Active, Laurento, oneWar, new[] { "#6" });

        // Speech option: "we live in a volatile region... Let Rizia and Pales serve as an example."
        t.Variant("Volatile", 270, new[] { 268 }, Active, Romus,
            "\"I know well enough what they say of Rizia in Konstantium these days. Let Rizia and Pales give the region a better " +
            "answer: where an honest bargain is on the table, it need never be settled with guns.\"",
            new[] { "#273" });
        t.Register();
    }

    // ================================================================== c372 The balcony speech

    private static void Balcony()
    {
        const string conv = "Rizia/Turn 6/A_PalaceBalconySpeech";
        var t = new Talk(conv, "ZilleWar.SE.War.Balcony.");

        // "They tried to attack me in Zille but failed. Now, a new threat rises from the south."
        t.Variant("ZilleActive", 27, new[] { 160 }, Active, Romus,
            "\"They tried to kill me in Zille, and they failed! Today our soldiers are in Zille, and a new threat bares its teeth " +
            "from the south. We will face our enemies on every front, and we will win!\"", new[] { "#453" });
        t.Variant("ZilleWon", 27, new[] { 160 }, Liberated, Romus,
            "\"They tried to kill me in Zille, and they failed! Today Zille is ours again. Now a new threat looms from the south, " +
            "and we will answer it the exact same way!\"", new[] { "#453" });
        t.Register();
    }

    // ================================================================== decisions

    private static void Decisions()
    {
        foreach (string name in new[] { "Turn04_Decision_War_UpgradeProductionLinesOne", "Turn06_Decision_War_UpgradeProductionLinesTwo" })
        {
            Decision(name, _ => !Variables.GetBool(WarFlags.TwoWars) ? null :
                "The kingdom's new military factories are running around the clock, and the shelves are still emptying. With the " +
                "army fighting in Zille and on the Palesian border at once, both fronts are burning through shells, vehicles and " +
                "spare parts faster than the depots can restock them. The General Staff wants at least one production line expanded " +
                "immediately, though every upgrade will pull harder on a power grid already near its limit.");
            Decision(name, _ => !IsActive ? null :
                "Since war was declared in Konstantium, the kingdom's new military factories have hardly shut their doors for " +
                "an hour. Out north, the army is burning through shells, vehicles and spare parts faster than the depots can restock " +
                "them. The General Staff is pressing to expand at least one production line before the next offensive, though " +
                "every upgrade will bite deeper into a power grid already under strain.");
            Decision(name, _ => !IsWon ? null :
                "Victory in Zille left the army's depots stripped bare. With its modern military factories already humming, the " +
                "kingdom has the base to replace what was spent and scale up production of Land and Air Units, whether to keep " +
                "the army sharp for the next conflict or to sell battle-tested Rizian arms on the international market.");
            Decision(name, _ =>
            {
                if (!AuditT6.CityHeldNow || WarFlow.AtWar)
                {
                    return null;
                }

                // a signed border treaty replaces the armistice line; its Auremina term can hand over the last Wehzek city
                string line = Variables.GetString(ZilleTreaty.VarKind) == "border" ? "the new border" : "the armistice line";
                string ended = Front.Wehzek.Count == 0
                    ? "The war in Zille ended with every city of the province back in Rizian hands, the last of them by treaty, and"
                    : $"The war in Zille ended in an armistice, with {Front.HeldWords} won back and {Front.WehzekWords} still in Wehzek hands, and";
                return ended + " the army must replace the tanks, aircraft and equipment it spent in the north. The kingdom's modern " +
                       $"military factories offer a solid foundation to rebuild, and the General Staff wants {line} held by an army that is " +
                       "never short of anything.";
            });
            Decision(name, _ =>
                "The war in Zille ended without the victory the kingdom had been promised, leaving the army to replace the tanks, " +
                "aircraft and equipment lost in the north. Rizia's modern military factories give it a solid base to rebuild, " +
                "and the General Staff is adamant that the kingdom never again goes to war short of supply.");
        }

        Decision("Turn06_Decision_War_Both_AlertDrills", _ => !IsActive ? null :
            "Fighting Pales in the south while Wehlen still contests Zille has pulled our fighter squadrons thin between the Palesian " +
            "border and the northern skies. Putting them on frequent quick-reaction alert drills would keep pilots and airframes " +
            "poised to scramble at a moment's notice, raising the tempo of air support. The catch is plain on the flight line: " +
            "constant readiness will grind down crews who have already been flying sorties over Zille for weeks.");

        Decision("Turn06_Decision_WarEnlistments", _ => !IsActive ? null :
            "Following the declaration of war, the public answer to the call to arms has been uneven. For many households, this " +
            "is the second summons in a single season: with the northern army still locked in Zille, recruitment officers note " +
            "that a number of volunteers are asking for postings north instead of south. The official war recruitment report gauges " +
            "the country's appetite for the fight and sets the manpower pool for the Palesian campaign.");
        Decision("Turn06_Decision_WarEnlistments", _ => !IsWon ? null :
            "Following the declaration of war, citizens have answered the call to arms in varying numbers. With the triumph in " +
            "Zille still fresh, the summons has met a buoyant public, and veterans of the northern campaign have been among the " +
            "first back in the recruitment queues. The official war recruitment report measures the kingdom's resolve for the " +
            "fight and establishes the manpower pool as the new conflict opens.");
        Decision("Turn06_Decision_WarEnlistments", _ => !AuditT6.CityHeldNow || WarFlow.AtWar ? null :
            "Following the declaration of war, the country's answer to the call to arms has been mixed. Coming hard on the heels " +
            "of the Zille armistice, the summons found a weary but steady public: veterans who marched into Zille city are already " +
            "lining up again, while families with sons still posted along the armistice line hesitate to give up another. The " +
            "official war recruitment report tallies the nation's commitment and sets the manpower pool as the conflict begins.");
        Decision("Turn06_Decision_WarEnlistments", _ =>
            "Following the declaration of war, citizens have answered the call to arms with uneven enthusiasm. Coming so soon " +
            "after the war in Zille closed without victory, the summons has met a wary public, and families that already gave " +
            "sons to the north are reluctant to send them south. The official war recruitment report tracks the kingdom's willingness " +
            "to fight and sets the manpower pool for the start of the conflict.");

        Decision("Turn06_Decision_OperationTutorial", _ =>
            "General Azaro wants the King at the table for a strategic simulation ahead of the invasion of Pales. His Majesty " +
            "has already directed operations in Zille, but the General makes no bones about it: Pales is a different kind of war, " +
            "with a fortified river line, mountain passes in the west, and an enemy that has spent years preparing for us.");
    }

    // ================================================================== press

    private static void Press()
    {
        Func<string, bool> active = s => s == StActive;

        News("Turn06_RH_PalesWarStart", (s, _) => s == StActive
                ? P("Dispatches from the Palesian border began pouring in overnight, and by dawn no doubt remained: Rizia and " +
                    "Pales are at war once more, even as our gallant troops in the north push forward to bring Zille back to the " +
                    "Crown.",
                    "The Palace has yet to issue a word on these first reports, though King Romus will address the realm later " +
                    "today. The Royal Herald stands firmly behind our men on both fronts and lifts its prayers for victory, from " +
                    "Zille's harbor all the way to the banks of the Alca.",
                    "Glovurius Axa Rizia!")
                : P("As the first reports of fighting broke along the Palesian border last night, one truth rang out beyond doubt: " +
                    "Rizia and Pales are at war once again! " + AuditT6.ByP(s, "",
                        "The very army that returned Zille to the Crown this year now wheels south.",
                        "The very army that brought Zille city back to the Crown this year now wheels south.",
                        "Fresh from giving everything it had in Zille this year, that same proud army turns south, ready to finish " +
                        "what it begins."),
                    "The Palace has held its silence on the first dispatches, though His Majesty King Romus will address the kingdom " +
                    "later today. Until then, the Royal Herald pledges its steadfast loyalty to our gallant soldiers and prays " +
                    "for their triumph on the field.",
                    "Glovurius Axa Rizia!"),
            s => s == StActive ? "Glory To The Troops! Rizia Now Fights On Two Fronts" : null);

        News("Turn06_V_PalesWarStart", (s, o) => s != StActive
                ? P(o, AuditT6.ByP(s, "",
                    "The King's Zille war is not even a season old, and already he has dragged us into another. Families who just " +
                    "buried their sons for Zille can now watch the trains pull out for the south.",
                    $"The cannons in Zille have scarcely cooled, {Front.WehzekWords} {Front.Is(Front.Wehzek)} still sitting behind " +
                    $"Wehzek lines, and the King has already picked himself a fresh war. The families who buried their sons for " +
                    $"Zille city now get to watch the trains roll south.",
                    "The King bungled one war this year and his cure is to launch a second. Families who buried their sons for " +
                    "Zille, and got nothing for their grief, will now watch the trains roll south."))
                : P(
                "Twice in a single season, the unthinkable has happened. While Rizian soldiers are still dying in Zille, the King " +
                "has dragged the kingdom into a second war, this time against Pales.",
                "Palesian families along the border were jolted awake in the dead of night by artillery shells pounding their " +
                "border posts first. Now word is coming through that Rizian troops have crossed onto Palesian soil, turning an " +
                "overnight barrage into what looks every bit like a full-scale invasion.",
                "The Voice of Rizia condemns this barbaric act outright. In Brenas, families who have not yet buried their sons " +
                "from the northern front must now watch the trains pull out for the south. Our thoughts remain with our brother " +
                "population in Pales, and with everyone forced to serve in either of the King's wars."),
            s => s == StActive ? "Not One War, But Two" : null);

        News("Turn06_G_PalesWarStart", (s, o) => s != StActive
                ? P(o, AuditT6.ByP(s, "",
                    "The assault follows mere weeks after Rizia wrested Zille from Wehlen by force of arms. \"Konstantium had " +
                    "hoped a single campaign would quiet the King's ambitions,\" one diplomat told Geopolitico. \"Instead, it " +
                    "appears to have whetted his appetite.\"",
                    $"The offensive opens just weeks after Rizia's Zille war with Wehlen froze along an armistice that left {Front.HeldWords} " +
                    $"under Rizian control and {Front.WehzekWords} in Wehzek hands. In Wraclawitz, President Wiktor Smolak's office " +
                    $"offered a single dry line: Wehlen \"takes note\" of where the Rizian army is headed.",
                    "Rizia's war with Wehlen over Zille ended only weeks ago, with the Kingdom still shut out of the city, yet " +
                    "the invasion is already underway. \"Denied a victory in the north, a king goes hunting for one in the south,\" " +
                    "one diplomat in Konstantium remarked."))
                : P(
                "Overnight dispatches report Rizian forces shelling Palesian border posts, breaching Palesian airspace, and rolling " +
                "the first tank columns across the frontier. Every indicator points to a full-scale invasion, launched while Rizia's " +
                "army is still locked in combat with Wehlen over the Zille region.",
                "King Romus is slated to issue a formal declaration of war in an address this afternoon. Both CSP and ATO envoys " +
                "have swiftly denounced the incursion and demanded an immediate Rizian withdrawal. In Wraclawitz, President Wiktor " +
                "Smolak's office kept its response to a frosty minimum: Wehlen \"takes note\" of Rizia's choice to split its army."),
            s => s == StActive ? "Rizia Opens Second Front, Invades Pales" : null);

        News("Turn06_V_Decision_OperationTutorial", (_, _) => P(
                "Recent military exercises by the Rizian armed forces, directed by King Romus himself with General Taddeus Azaro " +
                "at his elbow, turned into an embarrassment as His Majesty hurled wave after wave of troops straight into well-fortified " +
                "positions.",
                "We had hoped one real war in Zille would cure the King of his taste for bloodshed. Evidently, he still wants " +
                "seconds."),
            _ => "The King Plays at War, Again");

        foreach (string name in new[] { "Turn06_G_WarSpeech_CautiousPublic", "Turn06_G_WarSpeech_GalvanizedPublic", "Turn06_G_WarSpeech_UnitedPublic" })
        {
            AppendNews(name, s => s == StActive
                ? "Abroad, the speech was read alongside the news from Zille, where the same army is still at war with Wehlen. \"Two wars " +
                  "and one treasury,\" a diplomat in Konstantium remarked. \"The applause will be the cheapest part.\""
                : "Abroad, the speech was read as the second declaration of war from Porte Drazon in a single year, weeks after the guns " +
                  "fell silent in Zille. \"The applause will be the cheapest part,\" a diplomat in Konstantium remarked.");
        }

        AppendReport("Turn06_FolceDator_MilitaryIndustryOutputIncrease", _ =>
            "Much of the first output, factory managers say, is already promised to the northern army in Zille.", active);
        AppendReport("Turn06_Mermi_TroopMovements", _ =>
            "Officers note that the columns are thinner than planned. The best-equipped divisions remain committed in Zille.", active);
    }

    public static void OnStep()
    {
        bool enlisted = Variables.GetBool("RiziaDLC.Decision_Turn06_WarEnlistments_Massive") ||
                        Variables.GetBool("RiziaDLC.Decision_Turn06_WarEnlistments_Moderate") ||
                        Variables.GetBool("RiziaDLC.Decision_Turn06_WarEnlistments_Low");
        if (!enlisted || !IsActive || Turn > 7 || !Once(ReportVolunteers))
        {
            return;
        }

        NewsWire.Report("SE6_Volunteers", "Rizia_City_MaveNortus", "Mave Nortus Volunteers Ask to Be Sent North", P(
            "Recruitment offices in Mave Nortus have been overwhelmed since the King's balcony speech, though not quite as the " +
            "General Staff intended. Many of the young men queuing outside asked to join the northern army in Zille rather than " +
            "the divisions bound for Pales, and several recruiting officers admitted they had stopped asking.",
            "\"My brother is outside Zille,\" one volunteer told reporters. \"I am not going to the Alca while he is still up " +
            "there.\""));
    }
}
