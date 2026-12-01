using SuzerainModdingKit;
using static ZilleWar.LK;

namespace ZilleWar;

/// <summary>
/// Audit of the vanilla story of Turn 8 against the Zille war (see <see cref="Audit"/>). By Turn 8 the war is always over:
/// liberated, divided (Zille city ours, the rest behind an armistice line) or lost, with or without the Pales war. LateT8 and
/// SweepMiddleT8 hold the earlier Turn 8 work; this file adds what the line-by-line pass found missing:
/// - the security brief (c409): the briefing's agenda ("the transfer of Zille to Rizian governance", "Zille's impending
///   reunification"), the evidence discussion (no intelligence sharing with an enemy, no "Zille's return in the bag"), and
///   Lucita's boast about the army after a lost war; the war brief itself is LateT8's;
/// - Rusty on the train (c416): the Lespia evidence "puts Zille in your hands", "good luck in Zille" on the way to Wraclawitz;
/// - the House of Delegates (c422): after a divided or lost war the RPP and RNC openings no longer talk about Smolak's
///   referendum and the Alliance restoring Zille, and the governance debate knows what Rizia holds and whether the King
///   already settled who governs Zille in the Turn 7 session (EarlyT7);
/// - Sal's Wehzek timber (c595) after the border closed;
/// - the Voice-style Geopolitico story about Su Omina in a Zille that stayed Wehzek.
/// </summary>
internal static class AuditT8
{
    private const string Brief = "Rizia/Turn 8/SnO_SecurityBriefAndZille";
    private const string Rusty = "Rizia/Turn 8/RustyCall";
    private const string Hod = "Rizia/Turn 8/A_HouseOfDelegates3";
    private const string Religion = "Rizia/Turn 8/Religious_Affairs/Religious_Affairs Conversation";

    private const string Lucita = "Lucita Azaro";
    private const string Titus = "Titus Gordion";
    private const string Taddeus = "Taddeus Azaro";
    private const string Montoro = "Russello Montoro";
    private const string Adarfo = "Adarfo Sotelato";
    private const string Manus = "Manus Sazon";
    private const string Daria = "Daria de Rava";
    private const string R = Talk.Romus;

    /// <summary>Divided or lost: the war is over and Zille is not (all) ours.</summary>
    private static readonly string NotLibOver = $"({Part}) or ({Lost})";

    /// <summary>The Terms of Wraclawitz recognized Wehzek Zille (ZilleTreaty): the King signed the claim away the turn before.</summary>
    private static readonly string Recognized = $"{V(ZilleTreaty.VarKind)} == \"recognized\"";
    private static readonly string NotRecognized = $"{V(ZilleTreaty.VarKind)} ~= \"recognized\"";

    /// <summary>
    /// A divided Zille, one set of Wehzek cities at a time (Zille city is always held): calls <paramref name="add"/> with a name
    /// suffix, the Lua condition for exactly that set, the cities held and their verb ("Zille city and Nanta", "are"), and the cities
    /// Wehlen kept and theirs ("Isor", "is").
    /// </summary>
    private static void Divided(Action<string, string, string, string, string, string> add)
    {
        foreach (List<string> wehzek in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            var held = new[] { "Zille city" }.Concat(new[] { "Auremina", "Isor", "Nanta" }.Where(c => !wehzek.Contains(c))).ToList();
            add(string.Concat(wehzek), Front.LWehzekExactly(wehzek), Front.Join(held), held.Count > 1 ? "are" : "is",
                Front.Join(wehzek), wehzek.Count > 1 ? "are" : "is");
        }
    }

    /// <summary>A divided end with every Zille city Rizian: the treaty's Auremina term handed over the last one. <see cref="Divided"/>
    /// has no line for it (no city is left Wehzek).</summary>
    private static readonly string AllHeld = And(Part, Front.LWehzekExactly(Array.Empty<string>()));

    /// <summary>The King settled who governs Zille in the Turn 7 House session (EarlyT7).</summary>
    private static readonly string AdminDecided =
        $"{V(EarlyT7.VarZilleAdmin)} == \"brenas\" or {V(EarlyT7.VarZilleAdmin)} == \"imperii\"";

    public static void Register()
    {
        RegisterBrief();
        RegisterRusty();
        RegisterHod();
        RegisterReligion();
    }

    public static void OnStep()
    {
        UpdateNews();
    }

    // ------------------------------------------------------------------ c409 the security brief, first half

    private static void RegisterBrief()
    {
        var t = new Talk(Brief, "ZilleWar.A8.Brief.");

        // the agenda: there is no transfer of governance to talk about
        S Agenda(string lead) => new(
            Lib: $"\"{lead}the dispatches from Zille, now that the army holds the reins.\"",
            Part: $"\"{lead}the dispatches from Zille and along the armistice line.\"",
            PartBorder: $"\"{lead}the dispatches from Zille and our new border.\"",
            Lost: $"\"{lead}the intelligence out of Zille, and what Wehlen is doing there now.\"");
        foreach ((int entry, int[] parents, string speaker, string lead, string next) in new[]
                 {
                     (533, new[] { 489, 545, 547 }, Titus, "As you know, we're to go over ", "#1311"),
                     (548, new[] { 491 }, Lucita, "As you know, we're to go over ", "#1310"),
                     (848, new[] { 839 }, Titus, "We're to go over ", "#911"),
                     (909, new[] { 841 }, Titus, "Very well. As you know, we're here to go over ", "#911"),
                     (916, new[] { 840 }, Titus, "Of course. As you know, we're here to go over ", "#911"),
                     (917, new[] { 915 }, Titus, "As you know, we're here to go over ", "#911"),
                     (1655, new[] { 1646 }, Lucita, "Thank you, Titus. As you know, we're to go over ", "#1661"),
                     (1658, new[] { 1657, 1718 }, Lucita, "As you already know, we're to go over ", "#1661"),
                     (1689, new[] { 1688 }, Titus, "As you know, we're to go over ", "#1721"),
                     (1720, new[] { 1650, 1719 }, Titus, "As you already know, we're to go over ", "#1721"),
                 })
        {
            Swap(t, Brief, $"Agenda{entry}", entry, parents, speaker, Agenda(lead), new[] { next });
        }

        S Onward(string lead) => new(
            Lib: $"\"{lead}I propose we turn to the business of actually governing Zille.\"",
            Part: $"\"{lead}I think we had better turn to Zille and the armistice line.\"",
            PartBorder: $"\"{lead}I think we had better turn to Zille and the new border.\"",
            Lost: $"\"{lead}I suppose we turn to Zille. What little there is to say.\"");
        foreach ((int entry, int[] parents, string lead, string next) in new[]
                 {
                     (683, new[] { 678, 679, 681, 682 }, "Well, if there's nothing more of the investigation to discuss, General, ", "#684"),
                     (1619, new[] { 1504, 1538, 1539, 1540 }, "Well, if there's nothing more of the investigation to discuss, ", "#1620"),
                     (1625, new[] { 1546, 1547, 1548, 1606 }, "In any case, that's all on my end. ", "#1626"),
                     (1680, new[] { 1675, 1676, 1677, 1679, 1695, 1697, 1698, 1706 }, "Well, if there's nothing left to discuss regarding this matter, ", "#1639"),
                 })
        {
            Swap(t, Brief, $"Onward{entry}", entry, parents, Titus, Onward(lead), new[] { next });
        }

        Swap(t, Brief, "Bombing121", 121, new[] { 117, 707, 708, 713, 714 }, Titus, S.All(
            "\"Every single thing that followed in Zille, the war most of all, leads straight back to the Friendship Day bombing.\""),
            new[] { "#134" });

        // Lespia's motive
        Swap(t, Brief, "Worked1050", 1050, new[] { 1042 }, R, S.All("\"The bastards pulled it off. It ended in war.\""), new[] { "#1063" });
        Swap(t, Brief, "Question1073", 1073, new[] { 1066 }, Lucita, S.All(
            "\"What matters now is what this does to the war we fought over that bomb, and to where we stand with Lespia.\""), new[] { "#1057" });
        Swap(t, Brief, "Question1074", 1074, new[] { 1067 }, Taddeus, S.All(
            "\"That leaves us with one hard question: where this leaves the war we bled for over that bomb, and what we do about " +
            "Lespia.\""), new[] { "#1076" });
        Swap(t, Brief, "Question1075", 1075, new[] { 1072 }, Titus, S.All(
            "\"Which leaves us with a tough call, Your Majesty: where does this leave the war we fought over that bomb, and Lespia?\""), new[] { "#1079" });

        // The Turn 4 intelligence cooperation with Wehlen ended with the war: the evidence is not handed to Wraclawitz
        // automatically (vanilla 1082-1084 publish it at once); the councilor says so and the no-sharing path follows.
        string shared = And(War, "Variable[\"RiziaDLC.Decision_Turn04_WehlenInvestigation_Cooperate\"] == true");
        const string noShare = "\"Whatever intelligence sharing we had with Wehlen died the day war was declared.\"";
        t.Line("NoShareL", Lucita, noShare, new[] { "#1085", "Knew1085", "Pub1085" }, condition: shared, hooks: Talk.From(1057));
        t.Line("NoShareTa", Taddeus, noShare, new[] { "#1086", "Knew1086", "Pub1086" }, condition: shared, hooks: Talk.From(1076));
        t.Line("NoShareTi", Titus, noShare, new[] { "#1087", "Knew1087", "Pub1087" }, condition: shared, hooks: Talk.From(1079));
        // the vanilla sharing branch (publish at once, "he'll have to return Zille", the reunification ceremony) cannot play in a war;
        // its dead-end parents go too, so the no-sharing lines above are the only way forward
        foreach (int id in new[] { 1058, 1077, 1080, 1082, 1083, 1084 })
        {
            Vanilla.Require(Brief, id, $"not ({shared})");
        }

        // after "Wehlen will know we were mistaken / lying" (the arrested scapegoat)
        Swap(t, Brief, "Bag1138", 1138, new[] { 1321, 1362 }, R, new S(
            Lib: "\"Let them talk. Zille is already in our hands.\"",
            Part: "\"Who cares? Smolak has been calling us liars since the first shot was fired.\"",
            Lost: "\"Let him bark. Smolak has been calling us liars since the day this war started.\""), new[] { "#1368" });
        Vanilla.Require(Brief, 1139, Peace); // "...ruin our chances for a peaceful Zille return?"
        Swap(t, Brief, "Cleared1140", 1140, new[] { 1321, 1362 }, R, S.All(
            "\"At least Rizia's name comes out clean. Let Smolak explain why he clung to Zille over a bomb Lespia planted.\""), new[] { "#1368" });

        // keep the evidence as leverage, or not
        Swap(t, Brief, "Lever1141", 1141, new[] { 1111, 1114 }, R, new S(
            Lib: "\"Clever. Zille is already back under our flag, so let this proof earn its keep elsewhere.\"",
            Part: "\"A smart play. That file will buy us far more in Konstantium at the Alliance than in tomorrow's papers.\"",
            Lost: "\"You're right. That proof buys us more leverage at the Alliance in Konstantium than it ever will in the press.\""), new[] { "#1368" });
        Swap(t, Brief, "Lever1142", 1142, new[] { 1111, 1114 }, R, S.All(
            "\"Forget the leverage. Too many of our soldiers are dead over that bomb.\""), new[] { "#1368" });
        Swap(t, Brief, "Lever1143", 1143, new[] { 1111, 1114 }, R, new S(
            Part: "\"If we put this out, does it bring the rest of Zille home?\"",
            Lost: "\"If we go public, does it get Zille back for us?\""), new[] { "#1368" });
        Vanilla.Require(Brief, 1143, $"not ({Lib})");

        // The consulate files (SupplyVoices, Turn 5 or 6) already named Héctor Ramiro: the film confirms him, it does not reveal him.
        string ramiroKnown = And(War, $"{V(SupplyWar.VarRamiroFound)} == true");
        Swap(t, Brief, "Ramiro49", 49, new[] { 195 }, Lucita, S.All(
            "\"Héctor Ramiro. The Lespian consulate's political officer, the very name in those Wehzek police files from Zille. " +
            "Only now we have him on film.\""),
            new[] { "#577" }, when: ramiroKnown);
        Swap(t, Brief, "Ramiro203", 203, new[] { 196 }, Titus, S.All(
            "\"He's been identified as Héctor Ramiro, Your Majesty. A name I imagine still rings a bell.\""), new[] { "#1326" }, when: ramiroKnown);
        Swap(t, Brief, "Ramiro1055", 1055, new[] { 1295 }, Lucita, S.All(
            "\"So Wehlen's police had the right man all along. There is no room for doubt now: Lespia orchestrated the Zille incident.\""), new[] { "#51" }, when: ramiroKnown);
        Swap(t, Brief, "Ramiro1056", 1056, new[] { 1296, 1300 }, Titus, S.All(
            "\"I hate to hand it to Wehlen's police, Your Majesty, but they called it. Lespia set up the Zille incident.\""), new[] { "#200" }, when: ramiroKnown);
        Swap(t, Brief, "Ramiro52", 52, new[] { 51 }, Titus, S.All("\"Lespia, then. And this time we have it on film.\""), new[] { "#97" }, when: ramiroKnown);
        Swap(t, Brief, "Ramiro205", 205, new[] { 199 }, Talk.Narrator, S.All(
            "Nobody spoke. I had read that name before in the files out of Zille. Now it had a face staring back at me."), new[] { "#97" }, when: ramiroKnown);
        // with Lucita in the room: no "This changes everything" (206) for a name the files gave us months ago
        Swap(t, Brief, "Ramiro209", 209, new[] { 201 }, Talk.Narrator, S.All(
            "The room went quiet. I remembered that name from the files out of Zille, cold print on a page. Now it had a face."), new[] { "#97" }, when: ramiroKnown);
        // with Taddeus in the room: no "Dear God... Lespia... Are you sure?" (208)
        Swap(t, Brief, "Ramiro210", 210, new[] { 198 }, Talk.Narrator, S.All(
            "Taddeus let out a low whistle. The name from the files out of Zille, and now a face to go with it."), new[] { "#97" }, when: ramiroKnown);
        // the King's answer to the reveal ([1840]): no disbelief at a name he read months ago
        Vanilla.Require(Brief, 86, $"not ({ramiroKnown})");
        Vanilla.Require(Brief, 89, $"not ({ramiroKnown})");
        Swap(t, Brief, "Known87", 87, new[] { 1840 }, R, S.All(
            "\"Smolak's own police had it right, then. Lespia. I read it in their files, and now I've seen it with my own eyes.\""),
            new[] { "#815" }, when: ramiroKnown);
        // the Golden Guard's path (Titus leads the inquiry): the proof is new, the name is not
        foreach ((int entry, int[] parents, string[] next) in new[]
                 {
                     (534, new[] { 536 }, new[] { "#918", "#543", "#539", "#544" }),
                     (538, new[] { 537 }, new[] { "#543", "#544" }),
                 })
        {
            Swap(t, Brief, $"Guard{entry}", entry, parents, Titus, S.All(
                "\"Your faith in the Golden Guard has paid off, sir. We have our own proof on the Friendship Day bombing now. Not " +
                "Smolak's paper. Ours.\""), next, when: ramiroKnown);
        }

        Swap(t, Brief, "Guard505", 505, new[] { 520 }, Titus, S.All(
            "\"You'll be pleased to know the Guard has made real progress on the Friendship Day bombing, sir. Proof of our own, " +
            "not Smolak's.\""), new[] { "#645", "#508", "#644", "#686" }, when: ramiroKnown);
        foreach ((int entry, int[] parents) in new[] { (564, new[] { 561 }), (565, new[] { 1035 }), (1037, new[] { 1036 }) })
        {
            Swap(t, Brief, $"Guess{entry}", entry, parents, R, S.All("\"Let me guess. Héctor Ramiro.\""), new[] { $"Named{entry}" },
                when: ramiroKnown);
            t.Line($"Named{entry}", Titus, "\"The very same, sir. Smolak's police had his name. Now we can prove it ourselves.\"", new[] { "#577" });
        }

        foreach ((int entry, int parent) in new[] { (567, 563), (568, 562) })
        {
            Swap(t, Brief, $"Named{entry}", entry, new[] { parent }, Titus, S.All(
                "\"Héctor Ramiro, sir. The same man Smolak's police named in Zille, only this time the proof is ours, not theirs.\""),
                new[] { "#577" }, when: ramiroKnown);
        }

        // "Wehzek intelligence has no idea that this evidence has surfaced" ([1085]-[1087]): the files came from Wehlen's own police.
        // Not published: the debate on publishing follows (Lucita's [1101] is LateT8's Intel1101). Published: nothing left to decide.
        string pubFiles = And(ramiroKnown, $"{V(SupplyWar.VarRamiro)} == \"publish\"");
        string keptFiles = And(ramiroKnown, $"{V(SupplyWar.VarRamiro)} ~= \"publish\"");
        string[] intel1101 = { "=ZilleWar.Late.Brief.Intel1101_On", "=ZilleWar.Late.Brief.Intel1101_Lib", "=ZilleWar.Late.Brief.Intel1101_Part",
                               "=ZilleWar.Late.Brief.Intel1101_Lost" };
        const string knewText = "\"Smolak's police knew before we did. He buried it to keep Zille, so don't expect Wraclawitz to thank us " +
                                "for digging it up.\"";
        const string pubText = "\"And the files from Zille are already in every paper in Merkopa, so there's nothing left to decide. " +
                               "This film only nails the lid down.\"";
        foreach ((int entry, int parent, string who, string[] onward) in new[]
                 {
                     (1085, 1059, Lucita, intel1101), (1086, 1078, Taddeus, new[] { "#1092" }), (1087, 1081, Titus, new[] { "#1099" }),
                 })
        {
            Vanilla.Require(Brief, entry, $"not ({ramiroKnown})");
            t.Line($"Knew{entry}", who, knewText, onward, condition: keptFiles, hooks: Talk.From(parent));
            t.Line($"Pub{entry}", who, pubText, new[] { "#1368" }, condition: pubFiles, hooks: Talk.From(parent));
        }

        // Lucita's fingerprint lead (Viktor Karnov, "stationed at their consulate in Zille", [1465]): Ramiro's man, and she says so
        Swap(t, Brief, "Karnov1465", 1465, new[] { 1464, 1467, 1541, 1542, 1543 }, Lucita, S.All(
            "\"Stationed at their consulate in Zille, under the radar for years. Héctor Ramiro's man, Your Majesty. The files from " +
            "Zille gave us the officer who planned it. This is the hand that carried the bomb.\""), new[] { "#1623" }, when: ramiroKnown);
        // a lead that goes cold does not make the culprit unknown: no "unable to determine the main culprit" journal entries
        foreach ((int entry, string who) in new[] { (1622, "Lucita"), (1628, "Titus") })
        {
            Vanilla.AppendScript(Brief, entry,
                $"if {ramiroKnown} then Variable[\"RiziaDLCSupport.Journal_Turn08_Security_Briefing_Investigation_{who}_NoResult\"] = false end");
        }

        // Lucita's offer to close the House: the army is not "stronger than ever" right after losing Zille
        Swap(t, Brief, "Army1870", 1870, new[] { 1867 }, Lucita, new S(
            Lost: "\"Zille bled us, I won't deny it. Even so, thanks to you, Rizia still commands the strongest army it has ever " +
                  "had.\""), new[] { "#1869" });
        t.Register();
    }

    // ------------------------------------------------------------------ c416 Rusty on the train

    private static void RegisterRusty()
    {
        var t = new Talk(Rusty, "ZilleWar.A8.Rusty.");

        // The consulate files (SupplyVoices) named Héctor Ramiro during the war: the King knows who planned the bombing.
        string files = And(War, $"{V(SupplyWar.VarRamiroFound)} == true");
        // "I destroyed the evidence ... as a favor to Prime Minister Alvarez" ([585], gated only on Discovered, which the files set):
        // only true if it was destroyed (the Alvarez visit, c423)
        Vanilla.Require(Rusty, 585, $"not ({files}) or Variable[\"RiziaDLC.Zille_Destroyed_LespianEvidence\"] == true");
        // "Lespia organized the Friendship Day bombing? I'm going to need some cold, hard evidence" and "We've already found and
        // arrested the responsible party. Case closed."
        Vanilla.Require(Rusty, 734, $"not ({files})");
        Vanilla.Require(Rusty, 735, $"not ({files})");
        t.Choice("KnownHint", "\"Lespia. I know, Rusty. Smolak's own police had it on file. What I could use is proof of my own, " +
                              "not Smolak's.\"", new[] { "#743" }, condition: files, hooks: Talk.From(732));
        // files burned ("bury"): Discovered stays false, yet the King has read them; he answers as one who knows ([942])
        Vanilla.Require(Rusty, 941, $"not ({files})");
        t.Choice("KnownBurned", "\"I already know Lespia was behind the bombing, Rusty. Your information means nothing to me.\"", new[] { "#943" },
            condition: And(files, "Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement\"] ~= true"), hooks: Talk.From(939));
        Swap(t, Rusty, "Smile540", 540, new[] { 881, 884, 886 }, Montoro, new S(
            Lib: "\"Pity nobody snapped a photo of old Smolak's face when he had to sit across from you in his own strait. I'd " +
                 "have framed it.\"",
            Part: "\"Do me one favor, at least. Get somebody to snap old Smolak's face when he's stuck in the same hall as you " +
                  "in Konstantium.\"",
            Lost: "\"Do me one favor, Your Majesty. Next time old Smolak offers his hand, make sure you count your fingers afterward.\""), new[] { "#486" });

        // Smolak and Zille are no longer the King's daily fight once the war is over
        Swap(t, Rusty, "Focus434", 434, new[] { 433 }, R, S.All(
            "\"My hands are full with Zille's future and whatever stunt Smolak pulls next, and you pick now to whine at me for " +
            "a seat in government? Have you no shame at all?\""),
            new[] { "#479" });
        Swap(t, Rusty, "Focus463", 463, new[] { 462 }, R, S.All(
            "\"I have Zille's future and Smolak's next move on my plate, and you choose this moment to whine about your bruised " +
            "expectations? You ought to be ashamed of yourself.\""),
            new[] { "#482" });
        Swap(t, Rusty, "Incident930", 930, new[] { 928 }, Montoro, S.All(
            "\"And one particular batch of transactions ties Lespia dead to rights to that little incident that gave Smolak his " +
            "war over Zille.\""),
            new[] { "#932", "#933", "#939" });

        // Rusty's evidence against Lespia, in a Rizia that already fought the war the bomb started
        Swap(t, Rusty, "Hands606", 606, new[] { 595, 602 }, Montoro, S.All(
            "\"Because it pins the bomb that started your war straight on Lespia. Let's see the Alliance paint you as the villain " +
            "after that.\""), new[] { "#633" });
        Swap(t, Rusty, "Hands609", 609, new[] { 594 }, Montoro, S.All(
            "\"Come on, Your Majesty. This proves it was Lespia's bomb that kicked off your war.\""), new[] { "#633" });
        Swap(t, Rusty, "Hands610", 610, new[] { 607 }, Montoro, S.All(
            "\"Let me help you out, Your Majesty. Hand them this, and nobody alive can call your war unjustified.\""), new[] { "#633" });
        Swap(t, Rusty, "Leap956", 956, new[] { 955 }, Montoro, S.All(
            "\"I'm ready to burn my bridges with Lespia and hand you proof their bomb started your war, just so you and I can " +
            "keep building Rizia into an economic powerhouse.\""),
            new[] { "#963" });
        Swap(t, Rusty, "Pass999", 999, new[] { 1031 }, Montoro, S.All(
            "\"You're really going to walk away from what I'm putting on the table? It'd show the whole world who actually lit " +
            "the fuse on your war.\""),
            new[] { "#1025", "Pass1019", "#1021" });
        t.Choice("Pass1019", "\"I don't need your proof to justify my war.\"", new[] { "#1029" });

        // no Turn 8 talks with Smolak in a war game (the treaty is behind him): the evidence comes "later", not before a meeting
        Swap(t, Rusty, "Copies1071", 1071, new[] { 577, 583 }, Montoro, S.All("\"I can have it in your hands soon. Not today, " +
                                                                              "give me a bit.\""), new[] { "#578" });
        Swap(t, Rusty, "Copies1072", 1072, new[] { 742, 744 }, Montoro, S.All("\"I'll get it to you. Not today, but before long.\""), new[] { "#747" });
        Swap(t, Rusty, "Copies1081", 1081, new[] { 937 }, Montoro, S.All("\"Not today, no. Give me a little time, and you'll have " +
                                                                         "plenty to hit Lespia with later.\""),
            new[] { "#945", "#949", "#957", "#951" });
        Swap(t, Rusty, "Copies1082", 1082, new[] { 935, 937, 959 }, Montoro, S.All("\"Not today. Still, you'll have it in plenty " +
                                                                                   "of time to make Lespia sweat later.\""),
            new[] { "#945", "#949", "#957" });

        // the treaty is behind him: the trip goes to the Alliance in Konstantium, not into Zille
        foreach ((string name, int entry, int[] parents, string[] next) in new[]
                 {
                     ("Luck653", 653, new[] { 651, 1179 }, new[] { "#681", "#685", "#686", "#687" }),
                     ("Luck668", 668, new[] { 666 }, new[] { "#679", "#680", "#681", "#685", "#687" }),
                     ("Luck832", 832, new[] { 830, 831, 833, 834, 837, 838 }, new[] { "#283" }),
                 })
        {
            Swap(t, Rusty, name, entry, parents, Montoro, new S(Part: "\"Give the Alliance hell in Konstantium, Your Majesty.\"", Lost: "\"Watch your back in " +
                                                                                                                               "Konstantium. You'll need " +
                                                                                                                               "to.\""), next);
        }

        // Mave Nortus held by Wehlen after the armistice: the train stops short of it
        string maveHeld = WarFlags.L(WarFlags.Occupied("Mave Nortus"));
        Swap(t, Rusty, "Train3", 3, new[] { 719, 720 }, Talk.Narrator, new S(
            Lib: "The greenery of Brenas blurred past my carriage window as the royal train rattled toward the border. Mave Nortus, " +
                 "where this train used to stop, still sat in Wehzek hands, and nobody in Wraclawitz had named a day to leave.",
            Part: "The green countryside of Brenas blurred past my window as the royal train hammered toward the border. Mave " +
                  "Nortus, where we used to stop, lay on the Wehzek side of the armistice line now.",
            PartBorder: "The green countryside of Brenas slipped past my carriage glass as the royal train rolled toward the border. " +
                        "Mave Nortus, our old station, stood on the Wehzek side of the new border now.",
            Lost: "Brenas's green fields streamed past my window as the royal train clattered toward the border. Mave Nortus, " +
                  "where the royal train had always stopped, belonged to the Wehzek side of the armistice line now."),
            new[] { "#8" }, when: maveHeld);
        Swap(t, Rusty, "Pabel23", 23, new[] { 19 }, "Pabel Adria", S.All(
            "\"Best keep it brief, I'm afraid. We'll be pulling up to the border any minute now.\""), new[] { "#36" }, when: maveHeld);

        Swap(t, Rusty, "Onwards716", 716, new[] { 283, 709, 1070 }, Talk.Narrator, new S(
            Part: "The carriage rattled on, bearing us toward the armistice line.",
            PartBorder: "The carriage rattled on, carrying us toward the new border.",
            Lost: "The train rattled on toward the border, where Wehzek flags waited on the far side."), new[] { "#1086" });
        t.Register();
    }

    // ------------------------------------------------------------------ c422 the House of Delegates

    private static void RegisterHod()
    {
        var t = new Talk(Hod, "ZilleWar.A8.Hod.");

        // Hugo on the way in (LateT8 has his first line): the King's answers
        // the vanilla openings "acknowledging the imminent return" (LateT8 welcomes Zille home in a liberated game)
        foreach (int id in new[] { 140, 215, 620 })
        {
            Vanilla.Require(Hod, id, WarFlags.LNot(WarFlags.Liberated));
        }

        Swap(t, Hod, "Sugar46", 46, new[] { 40 }, R, new S(
            Lost: "\"Spare me the comfort, Uncle. We lost Zille, and now Pales is slipping away too.\""), new[] { "#69" }, when: PalesWar);
        Swap(t, Hod, "Sugar46N", 46, new[] { 40 }, R, new S(
            Lost: "\"Spare me the politeness, Uncle. We lost Zille, and this mess with Pales isn't going a bit better.\""), new[] { "#69" }, when: $"not ({PalesWar})");
        Divided((id, w, _, _, theirs, tb) =>
        {
            Swap(t, Hod, "Sugar46P" + id, 46, new[] { 40 }, R, new S(
                Part: $"\"Don't dress it up for me, Uncle. {theirs} {tb} still in Wehzek hands, and now we're losing Pales.\""), new[] { "#69" }, when: And(PalesWar, w));
            Swap(t, Hod, "Sugar46NP" + id, 46, new[] { 40 }, R, new S(
                Part: $"\"Don't dress it up for me, Uncle. {theirs} {tb} still under Wehlen's boot, and the Pales affair is going " +
                      $"no better.\""), new[] { "#69" },
                when: And($"not ({PalesWar})", w));
        });
        Swap(t, Hod, "Sugar46A", 46, new[] { 40 }, R, new S(
            Part: "\"Save the comfort, Uncle. Zille is ours, only after a treaty finished what the army started, and now we're " +
                  "losing Pales.\""),
            new[] { "#69" }, when: And(PalesWar, AllHeld));
        Swap(t, Hod, "Sugar46NA", 46, new[] { 40 }, R, new S(
            Part: "\"Save the comfort, Uncle. We needed a treaty to finish what our army started in Zille, and this Pales affair " +
                  "isn't going any better.\""),
            new[] { "#69" }, when: And($"not ({PalesWar})", AllHeld));
        Swap(t, Hod, "Strong85", 85, new[] { 82 }, R, new S(
            Part: "\"As long as our government stays strong, Zille will be ours in the end.\"",
            Lost: "\"As long as our government stays strong, Zille will be ours in the end.\""), new[] { "#86" }, when: And(NotRecognized, $"not ({AllHeld})"));
        Swap(t, Hod, "Strong85A", 85, new[] { 82 }, R, new S(
            Part: "\"Keep our government steady, and nobody takes Zille back from us.\""), new[] { "#86" }, when: AllHeld);
        Swap(t, Hod, "Strong85R", 85, new[] { 82 }, R, new S(
            Lost: "\"So long as our government holds firm, Rizia will mend from the price Zille took out of us.\""), new[] { "#86" }, when: Recognized);

        // The openings after a divided or lost war (LateT8 swaps the first sentence): the speeches that follow talked about
        // Smolak's referendum and the Alliance restoring Zille. Each speaker gets a war version that joins vanilla again.
        Divided((id, w, ours, _, _, _) => t.Line("AdPart" + id, Adarfo,
            $"\"{ours}, paid for with the lives of our sons. The RPP stood against this war from day one, and we'll leave it to " +
            $"others to call that a victory.\"",
            new[] { "AdSplit" }, condition: And(War, Part, w), hooks: Talk.From(175)));
        t.Line("AdPartAll", Adarfo,
            "\"All of Zille, in the end, though the army took only part of it and a treaty gave the rest. The RPP opposed this war from the first day, and we will leave it to others to call that a victory.\"",
            new[] { "AdSplit" }, condition: And(War, AllHeld), hooks: Talk.From(175));
        t.Line("AdLost", Adarfo, "\"The RPP told this chamber that miners and farmhands would foot the bill for a war over Zille, " +
                                 "not Sazons or de Ravas. It gives me no joy to stand here proven right.\"",
            new[] { "AdSplit" }, condition: And(War, Lost), hooks: Talk.From(175));
        // reform path: Hugo's aside and Daria's hand (vanilla 353); otherwise Adarfo's tirade against the Crown (vanilla 151)
        t.Logic("AdSplit", new[] { "AdReform", "AdTirade" });
        t.Logic("AdReform", new[] { "#353" }, condition: "Variable[\"RiziaDLC.Reform_Path\"] == true");
        t.Line("AdTirade", Adarfo, "\"But we are sadly not surprised. This is a country ruled by a family that gave away an entire region to stay in power, and then sent our sons to take it back.\"",
            new[] { "#151" }, condition: "Variable[\"RiziaDLC.Reform_Path\"] ~= true");

        Divided((id, w, ours, ob, theirs, tb) => t.Line("ManPart" + id, Manus,
            $"\"Brenas gave its sons to this war, and {ours} {ob} ours again because of them. Yet {theirs} {tb} still caught behind " +
            $"Wehzek wire. I pray the Zilleans on both sides of it will one day come home to a Rizia that has truly changed for " +
            $"the better.\"",
            new[] { "#569" }, condition: And(War, Part, w), hooks: Talk.From(490)));
        t.Line("ManPartAll", Manus,
            "\"Brenas buried its sons for this war, and at last all of Zille is ours, part won by arms and part won by treaty. " +
            "I only hope its people are coming back to a Rizia that has genuinely changed for the better.\"",
            new[] { "#569" }, condition: And(War, AllHeld), hooks: Talk.From(490));
        t.Line("ManLost", Manus, "\"We sent the sons of Brenas out to bring Zille home, and they returned empty-handed. This chamber " +
                                 "owes their families far more than fine speeches. When Zille does come back to us, I hope it " +
                                 "finds a Rizia that has changed for the better.\"",
            new[] { "#569" }, condition: And(War, Lost, NotRecognized), hooks: Talk.From(490));
        t.Line("ManLostR", Manus, "\"We sent the sons of Brenas to bring Zille home. They came back without it, and then the Crown signed it away in Wraclawitz. This House owes their families more than speeches, and Brenas will not stop asking for Zille back.\"",
            new[] { "#569" }, condition: And(War, Lost, Recognized), hooks: Talk.From(490));

        Divided((id, w, ours, ob, theirs, _) => t.Line("DarPart" + id, Daria,
            $"\"Even so, {ours} {ob} free at last, and the RNC has every confidence {theirs} will soon follow.\"",
            new[] { "#685" }, condition: And(War, Part, w), hooks: Talk.From(625)));
        t.Line("DarPartAll", Daria, "\"Even so, every inch of Zille stands free today, and the RNC honors the soldiers who delivered " +
                                    "it.\"",
            new[] { "#685" }, condition: And(War, AllHeld), hooks: Talk.From(625));
        t.Line("DarLost", Daria, "\"Even so, the RNC will never surrender our claim to Zille, and nor will the Crown.\"",
            new[] { "#685" }, condition: And(War, Lost, NotRecognized), hooks: Talk.From(625));
        // the King signed Wehzek Zille away at Wraclawitz: the RNC does not follow him there
        t.Line("DarLostR", Daria, "\"Even so, the RNC will never relinquish our claim to Zille, no matter what His Majesty put " +
                                  "his name to in Wraclawitz.\"",
            new[] { "#685" }, condition: And(War, Lost, Recognized), hooks: Talk.From(625));

        Swap(t, Hod, "Future271", 271, new[] { 270 }, Daria, new S(
            Lost: "\"Wehlen can posture as it likes, Zille will fly our flag again. Our duty now is to look ahead and settle how " +
                  "it will be reintegrated.\""),
            new[] { "#756" }, when: NotRecognized);
        Swap(t, Hod, "Future271R", 271, new[] { 270 }, Daria, new S(
            Lost: "\"The Crown may have signed Zille away, yet the RNC has not. We must still look ahead and settle how it will " +
                  "one day be reintegrated.\""),
            new[] { "#756" }, when: Recognized);
        Divided((id, w, ours, ob, theirs, _) => Swap(t, Hod, "Future271P" + id, 271, new[] { 270 }, Daria, new S(
            Part: $"\"{ours} {ob} back in Rizian hands, and {theirs} will join us in due course. We must look ahead and decide " +
                  $"how the region is reintegrated.\""),
            new[] { "#756" }, when: w));
        Swap(t, Hod, "Future271A", 271, new[] { 270 }, Daria, new S(
            Part: "\"Every last city of Zille is ours again. Now we must look ahead and decide how the region is to be reintegrated.\""),
            new[] { "#756" }, when: AllHeld);
        Swap(t, Hod, "Future755", 755, new[] { 754 }, Daria, new S(
            Part: "\"We have to look ahead. Zille city is back in our hands, and we still have to settle how it will be governed.\"",
            Lost: "\"We have to look ahead. When Zille comes back to us, this House will still face the question of how to reintegrate " +
                  "it.\""),
            new[] { "#778" }, when: NotRecognized);
        Swap(t, Hod, "Future755R", 755, new[] { 754 }, Daria, new S(
            Lost: "\"We have to look ahead. Treaty or no treaty, the question remains how Zille will one day be reintegrated.\""),
            new[] { "#778" }, when: Recognized);

        // the governance debate: what Rizia holds, and whether the King already decided it in the Turn 7 session
        const string decided = "His Majesty has already settled who will govern Zille, though not everyone in this chamber cares " +
                               "to accept it.";
        foreach ((string name, int entry, int parent, string lead, string tail, string next) in new[]
                 {
                     ("Gov389", 389, 396, "My colleague from the RPP seems to have overlooked one crucial fact. ", " May I?", "#552"),
                     ("Gov708", 708, 710, "Do let me finish, Mr. Sotelato. I still hold the floor. ", "", "#1714"),
                     ("Gov769", 769, 771, "If you please, Mr. Sazon, I have not yielded the floor. ", "", "#713"),
                 })
        {
            Swap(t, Hod, name, entry, new[] { parent }, Daria, new S(Lib: $"\"{lead}{decided}{tail}\""), new[] { next }, when: AdminDecided);
        }

        foreach ((string name, int entry, int parent, string lead, string tail, string next) in new[]
                 {
                     ("Gov398", 398, 397, "My colleague from the RPP appears to be missing one vital point. ", " May I?", "#552"),
                     ("Gov712", 712, 711, "Your turn will come, Mr. Sotelato. I am not done speaking. ", "", "#1714"),
                     ("Gov773", 773, 772, "One moment, Mr. Sazon. I have not finished my remarks. ", "", "#713"),
                 })
        {
            Swap(t, Hod, name + "D", entry, new[] { parent }, Daria, new S(Part: $"\"{lead}{decided}{tail}\"", Lost: $"\"{lead}{decided}{tail}\""), new[] { next }, when: AdminDecided);
            Swap(t, Hod, name, entry, new[] { parent }, Daria, new S(
                Part: $"\"{lead}Zille city is back in our hands, yet the region's future governance remains unsettled.{tail}\"",
                Lost: $"\"{lead}Zille is out of our grasp for now, not forever, and its future governance is still unsettled.{tail}\""),
                new[] { next }, when: And($"not ({AdminDecided})", NotRecognized));
            Swap(t, Hod, name + "R", entry, new[] { parent }, Daria, new S(
                Lost: $"\"{lead}His Majesty may have signed Zille away in Wraclawitz, yet the RNC did not. Its future governance " +
                      $"remains unsettled.{tail}\""),
                new[] { next }, when: And($"not ({AdminDecided})", Recognized));
        }

        Swap(t, Hod, "Gov954", 954, new[] { 957 }, Daria, new S(Lib: "\"His Majesty has already settled who governs Zille, though " +
                                                                     "certain benches here refuse to accept it.\""),
            new[] { "#959" }, when: AdminDecided);
        Swap(t, Hod, "Gov955D", 955, new[] { 958 }, Daria, new S(Part: "\"His Majesty has already spoken on who will govern Zille, " +
                                                                       "even if not everyone in this room accepts it.\"", Lost: "\"His Majesty has already " +
                                                                                                                                                                               "ruled on who governs " +
                                                                                                                                                                               "Zille, though some in " +
                                                                                                                                                                               "this chamber still chafe " +
                                                                                                                                                                               "at it.\""),
            new[] { "#959" }, when: AdminDecided);
        Swap(t, Hod, "Gov955", 955, new[] { 958 }, Daria, new S(
            Part: "\"Now that Zille city is ours again, we cannot leave its governance hanging.\"",
            Lost: "\"Zille will return to us in time, and we ought to settle its governance before it does.\""),
            new[] { "#959" }, when: And($"not ({AdminDecided})", NotRecognized));
        Swap(t, Hod, "Gov955R", 955, new[] { 958 }, Daria, new S(
            Lost: "\"Treaty or not, Zille will return to Rizia one day, and this House must settle how it will be governed.\""),
            new[] { "#959" }, when: And($"not ({AdminDecided})", Recognized));
        Swap(t, Hod, "Mind964", 964, new[] { 961 }, R, new S(
            Lib: "\"My thanks, Baroness de Rava, yet my mind on Zille is already set. I do not need this House to remake it for " +
                 "me.\"",
            Part: "\"I hear you, Baroness de Rava, yet my decision on Zille already stands. This House will not overturn it for " +
                  "me.\"",
            Lost: "\"Enough, Baroness de Rava. I have already given my word on Zille, and this House is not going to rewrite it " +
                  "for me.\""),
            new[] { "#970" }, when: AdminDecided);

        Swap(t, Hod, "Scars530", 530, new[] { 514, 515, 522, 523, 524, 525 }, Daria, new S(
            Lib: "\"Let us also remember that Zille is still bruised and broken from the war we fought to win it. Rebuilding it " +
                 "demands the full weight of the Crown.\"",
            Part: "\"I would remind this House that Zille still carries the wounds of the war we fought there. Rebuilding it calls " +
                  "for the full authority of the Crown.\"",
            Lost: "\"I would add that on the day Zille returns to us, it will still carry the wounds of this war. Rebuilding it " +
                  "will demand nothing less than the full strength of the Crown.\""),
            new[] { "#294" });
        Divided((id, w, _, _, theirs, tb) => Swap(t, Hod, "Ours532" + id, 532, new[] { 535 }, Adarfo, new S(
            Part: $"\"We can all see right through you, Ms. de Rava. {theirs} {tb}n't even back in our hands, and here you are " +
                  $"carving up Zille's reconstruction to line your own family's pockets.\""),
            new[] { "#1195" }, when: w));

        Swap(t, Hod, "Ours532A", 532, new[] { 535 }, Adarfo, new S(
            Part: "\"Spare us the noble speech, Ms. de Rava. The ink isn't even dry on the treaty, and you're already plotting " +
                  "how to turn Zille's reconstruction into a windfall for your own family.\""),
            new[] { "#1195" }, when: AllHeld);

        // Adarfo's "might as well remain Wehzek" and the King's "when Wehlen hands Zille back"
        var dividedIds = new List<string>();
        Divided((id, _, _, _, _, _) => dividedIds.Add(id));
        string[] after547 = new[] { "#1020", "#1024", "Res1055_Lib", "Res1055_Lost", "Res1055R_Lost" }
            .Concat(dividedIds.Select(id => "Res1055P" + id + "_Part")).Concat(new[] { "Res1055A_Part", "#1028" }).ToArray();
        Swap(t, Hod, "Wehzek547", 547, new[] { 546 }, Adarfo, new S(
            Lib: "\"If we can't manage that much, we might as well have left Zille to Wehlen.\""), after547);
        Divided((id, w, _, _, theirs, _) => Swap(t, Hod, "Wehzek547P" + id, 547, new[] { 546 }, Adarfo, new S(
            Part: $"\"If we can't manage that, {theirs} might as well stay under Wehlen.\""), after547, when: w));
        Swap(t, Hod, "Wehzek547A", 547, new[] { 546 }, Adarfo, new S(
            Part: "\"If we fail them on that, we might as well have left Zille to Wehlen.\""), after547, when: AllHeld);
        Swap(t, Hod, "Res1055A", 1055, new[] { 547 }, R, new S(
            Part: "\"We can revisit this once Zille has caught its breath under Rizian rule. Now, is there anything else on today's " +
                  "agenda?\""),
            new[] { "#1056" }, when: AllHeld);
        Swap(t, Hod, "Wrest299A", 299, new[] { 302 }, R, new S(
            Part: "\"Zille's reintegration can wait until things settle under Rizian rule. What else do we have on the agenda, " +
                  "Mr. Speaker?\""),
            new[] { "#310" }, when: AllHeld);
        Swap(t, Hod, "Squabble965A", 965, new[] { 968 }, R, new S(
            Part: "\"The ink is barely dry on that treaty and the two of you are already at each other's throats over Zille? We " +
                  "have bigger matters before us.\""),
            new[] { "#1084" }, when: AllHeld);
        Swap(t, Hod, "Res1055", 1055, new[] { 547 }, R, new S(
            Lib: "\"We'll pick this back up once Zille is formally returned to the realm. Until then, is there any other business " +
                 "on the agenda?\"",
            Lost: "\"Save this argument for the day Zille is back in our hands. For now, what other business is on the agenda?\""), new[] { "#1056" },
            when: NotRecognized);
        Swap(t, Hod, "Res1055R", 1055, new[] { 547 }, R, new S(
            Lost: "\"There is nothing left to debate. I put my signature to Wraclawitz and gave up Zille; this House is welcome " +
                  "to curse me for it. What else is on the agenda?\""),
            new[] { "#1056" }, when: Recognized);
        Divided((id, w, _, _, theirs, tb) =>
        {
            Swap(t, Hod, "Res1055P" + id, 1055, new[] { 547 }, R, new S(
                Part: $"\"We can revisit this the day {theirs} {tb} back in our hands. Until then, is there anything else on the " +
                      $"agenda?\""), new[] { "#1056" }, when: w);
            Swap(t, Hod, "Wrest299P" + id, 299, new[] { 302 }, R, new S(
                Part: $"\"We will take up Zille's reintegration once {theirs} {tb} back with us. What else is on today's agenda, " +
                      $"Mr. Speaker?\""), new[] { "#310" }, when: w);
            Swap(t, Hod, "Squabble965P" + id, 965, new[] { 968 }, R, new S(
                Part: $"\"{theirs} {tb} still in Wehzek hands, and you two are already carving up Zille between yourselves? Enough. " +
                      $"This House has weightier business today.\""),
                new[] { "#1084" }, when: w);
        });
        // Hugo after the session, on Manus's claim to Zille
        string brenas = $"{V(EarlyT7.VarZilleAdmin)} == \"brenas\"";
        string imperii = $"{V(EarlyT7.VarZilleAdmin)} == \"imperii\"";
        Swap(t, Hod, "Nerve1486", 1486, new[] { 1467 }, "Hugo Toras", S.All(
            "\"You handed Zille to the Sazon boy on that very floor, Your Majesty. No sooner is the gift in his lap than he stands " +
            "up begging for more.\""), new[] { "#1487" }, when: brenas);
        Swap(t, Hod, "Nerve1486I", 1486, new[] { 1467 }, "Hugo Toras", S.All(
            "\"What gall on that Sazon boy. You settled Zille for Porte Drazon, and he still demands it to your face.\""), new[] { "#1487" }, when: imperii);
        Swap(t, Hod, "Army1500", 1500, new[] { 1498, 1514 }, R, S.All(
            "\"I handed Zille to Brenas myself. If the Sazons ever muster an army there, I'll know exactly whose fault it is.\""), new[] { "#1515" }, when: brenas);
        Swap(t, Hod, "Trick1502", 1502, new[] { 1504 }, R, new S(
            Lib: "\"I won't waste sleep on this until Zille is formally back in the realm. The army still runs it, and Smolak " +
                 "hasn't run out of friends there.\""),
            new[] { "#1526" }, when: $"not ({AdminDecided})");
        Swap(t, Hod, "Decided1502", 1502, new[] { 1504 }, R, S.All("\"My mind is settled on Zille, Hugo. Let the House talk itself " +
                                                                   "hoarse.\""),
            new[] { "#1526" }, when: AdminDecided);
        Swap(t, Hod, "Decided1506", 1506, new[] { 1505 }, R, new S(Part: "\"I've already made my ruling on Zille, Hugo. Let the " +
                                                                         "House wear out its lungs.\""),
            new[] { "#1526" }, when: AdminDecided);

        // Manus's hope for the Zilleans, who in a liberated Zille have already left Smolak's regime
        Swap(t, Hod, "Free568", 568, new[] { 566, 567 }, Manus, new S(
            Lib: "\"My hope is simple: that in a Rizia changed for the better, they finally know the freedom President Smolak " +
                 "refused them.\""), new[] { "#569" });

        // "with the return of Zille we will regain millions of new citizens"
        foreach ((string name, int entry, int parent, string speaker, string next, bool pales) in new[]
                 {
                     ("Citizens690", 690, 688, Adarfo, "#692", true), ("Citizens691", 691, 689, Adarfo, "#692", false),
                     ("Citizens761", 761, 759, Manus, "#765", true), ("Citizens762", 762, 760, Manus, "#765", false),
                 })
        {
            string tail = speaker == Manus ? "They'll need schools and real work, not grand speeches." : "It falls on us to make sure not " +
                                                                                                "a single one of them is left " +
                                                                                                "behind.";
            string pal = pales ? " Pales will add still more once it is ours." : string.Empty;
            Swap(t, Hod, name, entry, new[] { parent }, speaker, new S(
                Lost: $"\"The day Zille finally comes home{(pales ? ", to say nothing of Pales," : ",")} millions of new citizens " +
                      $"will fall under our care, many of Wehzek descent. {tail}\""),
                new[] { next }, when: NotRecognized);
            Swap(t, Hod, name + "R", entry, new[] { parent }, speaker, new S(
                Lost: $"\"His Majesty signed Zille away. Still, if it ever returns{(pales ? ", to say nothing of Pales," : ",")} " +
                      $"millions of new citizens will become our charge, many of Wehzek descent. {tail}\""),
                new[] { next }, when: Recognized);
            string n = name, sp = speaker, nx = next;
            Divided((id, w, ours, _, _, _) => Swap(t, Hod, n + "P" + id, entry, new[] { parent }, sp, new S(
                Part: $"\"With {ours} back inside our borders, hundreds of thousands of new citizens now share this country, many " +
                      $"of Wehzek descent.{pal} {tail}\""),
                new[] { nx }, when: w));
            Swap(t, Hod, n + "A", entry, new[] { parent }, sp, new S(
                Part: $"\"With all of Zille back inside our borders, hundreds of thousands of new citizens now share this country, " +
                      $"many of Wehzek descent.{pal} {tail}\""),
                new[] { nx }, when: AllHeld);
        }

        foreach ((string name, int entry, int parent, bool pales) in new[] { ("Rejoins1103", 1103, 1576, true), ("Rejoins1107", 1107, 1577, false) })
        {
            string n = name;
            bool pl = pales;
            Divided((id, w, _, _, theirs, tb) => Swap(t, Hod, n + "P" + id, entry, new[] { parent }, Manus, new S(
                Part: $"\"Once {theirs} {(tb == "are" ? "rejoin" : "rejoins")} us{(pl ? " -- to say nothing of Pales --" : string.Empty)} " +
                      $"we will welcome many thousands of new citizens. How do we make sure none of them are left on the margins?\""),
                new[] { "#1109", "#1112", "#1225", "#1226" }, when: w));
            Swap(t, Hod, n + "A", entry, new[] { parent }, Manus, new S(
                Part: $"\"Now that Zille is home, we have welcomed many thousands of new citizens{(pl ? ", and Pales may bring more" : string.Empty)}. " +
                      $"How do we make sure none of them are pushed to the margins?\""),
                new[] { "#1109", "#1112", "#1225", "#1226" }, when: AllHeld);
        }

        Swap(t, Hod, "Unity1144", 1144, new[] { 1143 }, Daria, new S(
            Part: "\"This armistice in Zille has left national unity sorely bruised. We must find a way to steady public morale.\"",
            PartBorder: "\"The war for Zille, and the treaty that settled it, have left our national unity frayed. We must give " +
                        "the country reason to keep its spirits up.\""),
            new[] { "#1145" });
        // a ceasefire without Zille city is no defeat on paper (War_Zille_Defeated stays false)
        Swap(t, Hod, "Unity1144L", 1144, new[] { 1143 }, Daria, new S(
            Lost: "\"Our defeat in Zille has cut deep into national unity. We must find ways to shore up the country's morale.\""), new[] { "#1145" },
            when: $"not ({Ceasefire})");
        Swap(t, Hod, "Unity1144C", 1144, new[] { 1143 }, Daria, new S(
            Lost: "\"That ceasefire leaving Zille city in Wehzek hands has cut deep into our national unity. We must find ways " +
                  "to shore up the country's morale.\""),
            new[] { "#1145" }, when: Ceasefire);
        t.Register();
    }

    // ------------------------------------------------------------------ c595 the sanctuary timber from Wehlen

    private static void RegisterReligion()
    {
        var t = new Talk(Religion, "ZilleWar.A8.Religion.");
        // the Wehzek timber was chosen before the war; the border closed with the declaration
        Swap(t, Religion, "Timber909", 909, new[] { 879 }, "Sal Ignacius", S.All(
            "\"We had begun bringing timber in from Wehlen, Your Majesty, before the war shut the border. A pity. The builders " +
            "must make do with pine from Valenqiris now, and the work moves slowly.\""),
            new[] { "#916" });
        t.Register();
    }

    // ------------------------------------------------------------------ news

    private const string TensionsNews = "Turn08_G_ZilleTensionsRise";

    /// <summary>Su Omina's attacks in a Zille that stayed Wehzek after the war (LateState hides the item once Zille city is ours).</summary>
    private static void UpdateNews()
    {
        bool lost = LateState.Lost;
        if (lost)
        {
            WorldText.News(TensionsNews, null,
                "Casualties have remained light, yet a string of attacks likely carried out by the Rizian nationalist group Su " +
                "Omina has left Zille's residents on edge. Ever since Rizia's offensive stalled and the armistice left the city " +
                "in Wehzek hands, Wehlen has tightened its hold on the region: checkpoints now guard every road out of the old " +
                "town, and a curfew clears the streets after dark.\n\nWraclawitz lays every bomb at Porte Drazon's door, though " +
                "substantial evidence has yet to materialize and the group continues to evade capture. Accounts of Su Omina silencing " +
                "its own have also emerged, with suspected members often found dead in their homes.");
        }
        else
        {
            WorldText.RestoreNews(TensionsNews);
        }
    }
}
