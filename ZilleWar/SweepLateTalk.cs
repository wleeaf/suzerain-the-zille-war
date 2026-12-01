using static ZilleWar.LK;

namespace ZilleWar;

/// <summary>
/// Turn 9, Turn 10, Turn 11 and ending lines that the Zille war makes false, or where a character obviously would mention
/// it, on top of what LateT9/LateT10 already change:
/// - Turn 9: Chancellor Hegel's "boot on the necks" speech names the war of conquest in Zille (and both wars when the
///   Pales war runs too); at the MITZ board the King no longer says "there's a war going on" after it ended.
/// - Turn 10: Lucita's announcement remembers the war room, Taddeus toasts the troops who went home to Zille, the petition
///   hearing (Taddeus's claim, Titus's reproach), Lucita's new headquarters after a war that cost or lost Zille, House
///   Azaro's spare unit, Daria on the Zille handover, the reform mural, the Foreign Affairs folder (Rumburg's favor in
///   Zille, the war damage in a liberated Zille, the military reputation), and the Pales victory parade.
/// - Endings: the stratocracy jubilee, the dying memory of the Zille beach, a guard's news in prison, and the Turn 11
///   speech when Zille was not won.
/// </summary>
internal static class SweepLateTalk
{
    private const string Hegel = "Rizia/Turn 9/Hegel Side Convo";
    private const string Mitz = "Rizia/Turn 9/FPnT_MITZ_BoardMeeting";
    private const string Announcement = "Rizia/Turn 10/RelationshipAnnouncement";
    private const string Gather = "Rizia/Turn 10/HOUSES GATHER/HOUSES GATHER Conversation";
    private const string Petitions = "Rizia/Turn 10/A_HearingOfPetitions";
    private const string Hod = "Rizia/Turn 10/HODShutdown";
    private const string Azaro = "Rizia/Turn 10/DEFAULT GATHERING SCENE/DEFAULT HOUSE AZARO CONVO";
    private const string Reform = "Rizia/Turn 10/REFORM TALKS/REFORM TALKS Conversation";
    private const string PrimeMinister = "Rizia/Turn 10/TalkWithPrimeMinister";
    private const string ForeignAffairs = "Rizia/Turn 10/Foreign_Affairs/Foreign_Affairs Conversation";
    private const string Parade = "Rizia/Turn 10/War_Pales_VictoryParade";
    private const string Continued = "Rizia/Continued Reign";
    private const string Death = "Rizia/Immediate Death";
    private const string Prison = "Rizia/Prison";
    private const string Speech = "Rizia/Turn 11/Ending_Speech";

    private const string Narr = Talk.Narrator;
    private const string R = Talk.Romus;

    private const string NoPalesWar = "Variable[\"RiziaDLC.Pales_War\"] ~= true";
    private const string NoPalesWarEver = "Variable[\"RiziaDLC.War_Happened\"] ~= true";
    private const string PalesNotWon = "Variable[\"RiziaDLC.War_Pales_Won\"] ~= true";
    private const string PalesNotLost = "not (Variable[\"RiziaDLC.Pales_War\"] == true and Variable[\"RiziaDLC.War_Pales_Won\"] ~= true)";

    private const string RumburgHelped = LateT9.LuaRumburgHelped;

    /// <summary>A divided end with every Zille city Rizian (only after the treaty's Auremina term).</summary>
    private static readonly string AllHeld = And(Part, Front.LWehzekExactly(Array.Empty<string>()));
    private static readonly string BorderKind = $"Variable[\"{ZilleTreaty.VarKind}\"] == \"border\"";

    public static void Register()
    {
        RegisterTurn9();
        RegisterTurn10Court();
        RegisterTurn10Desk();
        RegisterEndings();
    }

    // ------------------------------------------------------------------ Turn 9

    private static void RegisterTurn9()
    {
        // Hegel's verdict: vanilla 65 speaks of "violent actions in Zille" (the referendum), 64 of the Pales war only.
        var h = new Talk(Hegel, "ZilleWar.SL.T9.Hegel.");
        Swap(h, Hegel, "Boot65", 65, new[] { 63 }, "Emmerich Hegel (R)", new S(
            Ongoing: "\"And now you've dragged Zille into a war of conquest. Nobody wears a heavier boot than Rizia.\"",
            Lib: "\"And after that war of conquest in Zille, Mr. Toras, Rizia wears the heaviest boot of all.\"",
            Lost: "\"You may have lost your war of conquest in Zille, Mr. Toras, but everyone saw the size of the boot you tried " +
                  "to wear.\""),
            new[] { "#86", "#81", "#82", "#94" });
        // A divided end holds one to four of the Zille cities (all four after the treaty's Auremina term): no fraction.
        Swap(h, Hegel, "Boot65Some", 65, new[] { 63 }, "Emmerich Hegel (R)", new S(
            Part: "\"And after your war in Zille, Rizia wears the heaviest boot of all. Carving off part of a province does not " +
                  "make it less of a conquest.\""),
            new[] { "#86", "#81", "#82", "#94" }, when: $"not ({AllHeld})");
        Swap(h, Hegel, "Boot65All", 65, new[] { 63 }, "Emmerich Hegel (R)", new S(
            Part: "\"And after your war in Zille, Rizia wears the heaviest boot of all. Taking a province by force and stamping " +
                  "a treaty on it is still conquest.\""),
            new[] { "#86", "#81", "#82", "#94" }, when: AllHeld);
        Swap(h, Hegel, "Boot64", 64, new[] { 62 }, "Emmerich Hegel (R)",
            new S(
                Ongoing: "\"Two wars of conquest, Pales and Zille both. Nobody on this continent wears a heavier boot than Rizia.\"",
                Lib: "\"Pales and Zille both. Two wars of conquest, Mr. Toras, and Rizia wears the heaviest boot of all.\"",
                Part: "\"Two wars of conquest, in Pales and in Zille. Dress it up however you like, Rizia wears the heaviest boot " +
                      "of all.\"",
                Lost: "\"Losing in Zille changes nothing when you also dragged Pales to war. Two wars, Mr. Toras: Rizia still " +
                      "wears the heaviest boot of all.\""),
            new[] { "#86", "#78", "#81", "#82", "#94" });

        // The strait was bought with a fifty-year lease of Caleqabiz (SupplyAlvarez): there is no island left to offer the CSP.
        // Vanilla only knows its own ATO lease; every road to "Your island, Caleqabiz" (108, 141, 145) ends as its refusals do.
        string leased = $"{War} and Variable[\"{SupplyWar.VarLespiaLease}\"] == true";
        foreach (int gate in new[] { 108, 141, 145 })
        {
            Vanilla.Require(Hegel, gate, $"not ({leased})");
        }

        h.Line("Leased106", "Emmerich Hegel (R)", "\"You expect me to swallow that after handing Lespia a fifty-year lease on " +
                                                  "your own island?\"",
            new[] { "#110" }, condition: And(leased, "Variable[\"RiziaDLC.Policy_Diplomacy_Caleqabiz_LespiaATO\"] ~= true"), hooks: Talk.From(106));
        h.Logic("Leased140", new[] { "#76" }, condition: And(leased, "Variable[\"RiziaDLC.Policy_Diplomacy_Caleqabiz_LespiaATO\"] ~= true"), hooks: Talk.From(140));
        h.Line("Leased144", "Emmerich Hegel (R)", "\"Fifty years you gave Lespia on your own island. Save your offers: nothing " +
                                                  "under the sun would sway me.\"",
            new[] { "#129" }, condition: And(leased, "Variable[\"RiziaDLC.Policy_Diplomacy_Caleqabiz_LespiaATO\"] ~= true"), hooks: Talk.From(144));
        h.Register();

        // At the MITZ board, without a Pales war, vanilla has the King say "There's a war going on." That holds while Zille is
        // fought; once it is over he has other things on his mind.
        var m = new Talk(Mitz, "ZilleWar.SL.T9.Mitz.");
        Swap(m, Mitz, "Waste", 285, new[] { 284 }, R, new S(
            Lib: "\"Enough games from Morella. I have a whole province to put back together.\"",
            Part: "\"Let Morella stop stalling. I have a garrison sitting in Zille that I have to answer for.\"",
            Lost: "\"I've had enough of Morella stalling. I have plenty waiting to answer for back home.\""),
            new[] { "#290" });
        m.Register();
    }

    // ------------------------------------------------------------------ Turn 10, the court and the houses

    private static void RegisterTurn10Court()
    {
        // Lucita's news: vanilla only remembers the Pales war or a referendum fight in Zille. (Only while Zille is fought, which
        // can no longer happen in Turn 10: the war ended years before her pregnancy.)
        var a = new Talk(Announcement, "ZilleWar.SL.T10.Announce.");
        a.Line("ZilleBlur", "Lucita Azaro", "\"The weeks have blurred together since the war in Zille began. Here I was, blaming " +
                                            "the nausea on nerves.\"",
            new[] { "#37" }, condition: And(Ongoing, NoPalesWar), hooks: Talk.From(46));
        a.Register();

        // Taddeus's birthday toast to the Queen Mother, who was born in Zille (vanilla 510 "men and women in uniform"). Vanilla
        // reaches 510 only in a Pales war (Rumburg asked for a ceasefire), and it leads on to Taddeus "out of Pales" (41) and
        // Carlos "handling operations in Pales" (828): the toasts replace it only there. Without a Pales war Carlos gives the
        // toast (vanilla 514, "Camp Domus").
        var g = new Talk(Gather, "ZilleWar.SL.T10.Gather.");
        string noPalesVictory = "Variable[\"RiziaDLC.Pales_War\"] == true and Variable[\"RiziaDLC.War_Objective_Captured_Pales\"] ~= true and Variable[\"RiziaDLC.War_WehlenJoined\"] ~= true";
        g.Line("ToastOn", "Taddeus Azaro", "\"Happy birthday, Your Royal Highness. Our men and women out on the Zille front look " +
                                           "to your grit and stand taller for it.\"",
            new[] { "#41", "#39", "#533" }, condition: And(Ongoing, noPalesVictory), hooks: Talk.From(506));
        g.Line("ToastLib", "Taddeus Azaro", "\"Happy birthday, Your Royal Highness. It was your spirit that marched our troops " +
                                            "all the way home to Zille.\"",
            new[] { "#41", "#39", "#533" }, condition: And(Lib, noPalesVictory), hooks: Talk.From(506));
        g.Line("ToastPart", "Taddeus Azaro", "\"Happy birthday, Your Royal Highness. Our men and women still on duty in Zille " +
                                             "take heart from a spine like yours.\"",
            new[] { "#41", "#39", "#533" }, condition: And(Part, noPalesVictory), hooks: Talk.From(506));
        Swap(g, Gather, "Carlos514", 514, new[] { 513 }, "Carlos Robles Azaro", new S(
                Lib: "\"Happy birthday, Your Royal Highness. Every man and woman who brought Zille home took strength from your " +
                     "example.\"",
                Part: "\"Happy birthday, Your Royal Highness. Our men and women serving in Zille still look to your steady example.\""),
            new[] { "#38", "#530", "#515" }, when: NoPalesWar);
        g.Register();

        // The Hearing of Petitions: the Zille war is part of every soldier's case.
        var p = new Talk(Petitions, "ZilleWar.SL.T10.Petitions.");
        p.Line("TaddeusZille", "Taddeus Azaro", "\"Your banner flies over Zille because my soldiers carried it there. Do not forget " +
                                                "it.\"",
            new[] { "#333" }, condition: And(Lib, PalesNotWon), hooks: Talk.From(343));
        p.Line("TitusZille", "Titus Gordion", "\"You handed the army to House Azaro, and they marched it straight into defeat " +
                                              "in Zille. Under my command, that would never have happened.\"",
            new[] { "#355" }, condition: And(Lost, PalesNotLost, "Variable[\"RiziaDLC.Council_Security_Titus\"] ~= true"), hooks: Talk.From(351));
        Swap(p, Petitions, "Someday", 276, new[] { 439 }, "Taddeus Azaro", new S(
                Part: "\"That line in Zille is borrowed time, sire. The day it snaps, I will gladly die a thousand deaths for " +
                      "this proud kingdom.\"",
                Lost: "\"Zille is an open wound, sire. When the next war comes to settle it, I am ready to die a thousand deaths " +
                      "for my proud kingdom.\""),
            new[] { "#333" });
        p.Register();

        // House Azaro's spare unit: vanilla says "no wars on the horizon" whenever the Pales war is not on.
        var az = new Talk(Azaro, "ZilleWar.SL.T10.Azaro.");
        Swap(az, Azaro, "Unit", 273, new[] { 134 }, "Taddeus Azaro", new S(
            Ongoing: "\"I can spare a unit from our provincial army. Most of our men are tied up in Zille, and this lot has been " +
                     "itching for real work.\"",
            Lib: "\"Take a unit from our provincial army. They marched back from Zille with their blood hot and nothing to swing " +
                 "at since.\"",
            Part: "\"We can lend you a unit from our provincial army. Plenty of our regiments are still stuck on garrison duty " +
                  "in Zille, but I can shake one loose.\"",
            Lost: "\"Take a unit from our provincial army. They came home from Zille angry, with plenty left to prove.\""),
            new[] { "#117", "#268", "#213" });
        az.Register();

        // Lucita's case for the new military headquarters. Vanilla 1145 ("Losing the war") needs a lost Pales war; without any
        // Pales war, a weak army hears 1144 and a strong one 1140, neither of which knows about Zille.
        var hod = new Talk(Hod, "ZilleWar.SL.T10.Hod.");
        Swap(hod, Hod, "Setback", 1144, new[] { 1142 }, "Lucita Azaro", new S(
            Lib: "\"Taking Zille bled us of more men and machines than the palace cares to announce. Give us this headquarters, " +
                 "and we rebuild our strength and get back on that path.\"",
            Part: "\"The fighting in Zille cost us more men and machines than we dare admit outside this room. With this headquarters, " +
                  "we rebuild our strength and put ourselves back on that path.\"",
            Lost: "\"Losing Zille gutted our momentum; there's no polite way to dress it up. Still, with this headquarters, we " +
                  "can rebuild the military and get back on that path.\""),
            new[] { "#1151" }, when: NoPalesWarEver);
        Swap(hod, Hod, "Strong", 1140, new[] { 1138 }, "Lucita Azaro", new S(
            Lost: "\"Zille went sideways, yes, but the Rizian Armed Forces still have teeth, and with the Delegates out of the " +
                  "way... we could make it happen tomorrow.\""),
            new[] { "#1132" });
        hod.Register();

        // Daria on giving Zille to Brenas, months after the army took it.
        var rf = new Talk(Reform, "ZilleWar.SL.T10.Reform.");
        Swap(rf, Reform, "Unstable", 875, new[] { 878 }, "Daria de Rava", new S(Lib:
            "\"I cannot offer you that promise either, Your Majesty. The ground in Zille has barely cooled since the fighting, " +
            "and the province is far too fragile to change hands yet again.\""),
            new[] { "#876" });
        rf.Register();

        // The reform mural on the motorcade route: someone added a soldier to its Zille.
        var pm = new Talk(PrimeMinister, "ZilleWar.SL.T10.PM.");
        pm.Line("Soldier", Narr, "I caught a lone Rizian soldier added over the painted harbor of Zille. Someone else had already " +
                                 "painted out his rifle.",
            new[] { "#272" }, condition: Lib, hooks: Talk.From(271));
        pm.Register();

        // The Pales victory parade: the regiments back from Zille march too (vanilla 204 shows Wehzek troops instead).
        var pa = new Talk(Parade, "ZilleWar.SL.T10.Parade.");
        pa.Line("ZilleWon", Narr, "Behind them came the Zille regiments, fresh battle honors bright on their colors. The roar " +
                                  "from the crowd swelled a notch higher as they passed.",
            new[] { "#60" }, condition: Lib, hooks: Talk.From(203), script: "PlaySoundEffect(\"CheerCrowd\");");
        pa.Line("ZillePart", Narr, "Behind them came the regiments back from Zille, thinner in the ranks than when they had marched " +
                                   "out. Their colors still carried the stain of the line, and the crowd's cheers fell quiet.",
            new[] { "#60" }, condition: Part, hooks: Talk.From(203));
        pa.Line("ZilleLost", Narr, "Behind them marched the regiments that had fought in Zille. The cheering faltered for a moment, then picked up again, a little too loudly.",
            new[] { "#60" }, condition: Lost, hooks: Talk.From(203));
        pa.Register();
    }

    // ------------------------------------------------------------------ Turn 10, the new government's Foreign Affairs folder

    private static void RegisterTurn10Desk()
    {
        var f = new Talk(ForeignAffairs, "ZilleWar.SL.T10.FA.");

        // Carlos Azaro's recommendation on the Rumburg-Sordland war: vanilla only remembers Rumburgian help in Pales.
        Swap(f, ForeignAffairs, "Rumburg", 804, new[] { 802 }, Narr, S.All(
            "\"When no one else would lift a finger for us in Zille, Queen Beatrice came through, and Datefort remembers its debts. " +
            "My recommendation is that we repay the favor before she has to call it in.\""),
            new[] { "#309" }, when: RumburgHelped);

        // Zille liberated: the report on its reintegration says nothing about the war that brought it back.
        f.Line("Damage", Narr,
            "\"Crews are still clearing and rebuilding Zille city's harbor district after the fighting, while Wraclawitz refuses " +
            "to admit the province is lost. Over the border, Wehzek radio still calls our administration an occupation.\"",
            new[] { "Prisoners", "PrisonersTreaty", "#228" }, condition: Lib, hooks: Talk.From(217, 218));
        f.Line("Prisoners", Narr, "\"Our camps still hold Wehzek prisoners of war waiting on an exchange that President Smolak " +
                                  "won't even sit down to discuss.\"",
            new[] { "#228" }, condition: $"{V(LateT8.VarPrisoners)} == \"held\" and {V(ZilleTreaty.VarSigned)} ~= true");
        f.Line("PrisonersTreaty", Narr, "\"The Wehzek prisoners in our camps are set to go home in step with Wehlen's payments " +
                                        "under the Treaty of Kreleck.\"",
            new[] { "#228" }, condition: $"{V(LateT8.VarPrisoners)} == \"held\" and {V(ZilleTreaty.VarSigned)} == true");

        // The military report.
        Swap(f, ForeignAffairs, "Buildup", 341, new[] { 344 }, Narr, new S(Lib:
            "\"At the same time, your reign's military buildup has put Rizia squarely in the ranks of the region's serious powers. " +
            "Both Valgsland and Lespia took quiet note of how quickly the Zille campaign was settled.\""),
            new[] { "#347" });
        Swap(f, ForeignAffairs, "Weak", 342, new[] { 345 }, Narr, new S(Lost:
            "\"At the same time, a hollowed-out army and the defeat in Zille have left Rizia looking exposed. Hardly anyone abroad " +
            "buys our talk of peaceful intentions now, and fewer still think we have the muscle to defend our interests.\""),
            new[] { "#357" });
        Swap(f, ForeignAffairs, "Intentions", 348, new[] { 342 }, Narr, new S(
            Ongoing: "\"After Zille, our neighbors no longer wonder what we intend. They wonder whether we have the strength to " +
                     "defend our interests.\"",
            Lib: "\"After Zille, nobody in the neighborhood laughs off our army. A few still question our intentions, but none " +
                 "can afford to ignore our guns.\"",
            Part: "\"After Zille, no neighbor has any illusions about our intentions. What they question now is our ability to " +
                  "defend our interests.\""),
            new[] { "#357" });
        f.Register();
    }

    // ------------------------------------------------------------------ the endings

    private static void RegisterEndings()
    {
        var c = new Talk(Continued, "ZilleWar.SL.End.Continued.");
        const string baton = "\nThe orchestra conductor raised his baton, eyes fixed on you for the nod.";
        Swap(c, Continued, "Praise", 625, new[] { 623 }, Narr, new S(
            Ongoing: "A hush fell across the hall as Lucita stepped forward, honoring Rizia's troops for their courage and service, " +
                     "then asking the room to remember the men still fighting in Zille." + baton,
            Lib: "The chatter died away as Lucita stepped forward, praising Rizia's soldiers for their courage and service before " +
                 "reading out, one by one, the regiments that took Zille harbor." + baton,
            Part: "The hall went quiet as Lucita stepped forward, praising Rizia's soldiers for their bravery and service before " +
                  "naming, one by one, the regiments that held Zille harbor." + baton,
            Lost: "A heavy quiet fell over the hall as Lucita stepped forward, commending Rizia's troops for their bravery and " +
                  "service before asking the room to remember the men who never came home from Zille." + baton),
            new[] { "#621" });
        c.Register();

        var d = new Talk(Death, "ZilleWar.SL.End.Death.");
        const string last = "\nWith your last breath, you thought it was...";
        Swap(d, Death, "Beach", 93, new[] { 91 }, Narr, new S(
            Ongoing: "You blinked and were a child again, racing across the Zille beach your soldiers were still fighting for. " +
                     "You held a Rizian flag high, its colors bright against the blue sky." + last,
            Lib: "You blinked and were a child again, racing across the Zille beach your soldiers would one day storm. You held " +
                 "a Rizian flag aloft, its colors fierce and bright against the blue sky." + last,
            Part: "You blinked and were a child again, running along the Zille beach your soldiers would one day storm. A Rizian " +
                  "flag streamed from your hand, its colors stark against the open blue sky." + last,
            Lost: "You blinked and were a child again, running along the Zille beach your soldiers would one day die trying to " +
                  "reach. In your hand, a Rizian flag flared bright against the blue sky." + last),
            new[] { "#40", "#41", "#42" });
        d.Register();

        var p = new Talk(Prison, "ZilleWar.SL.End.Prison.");
        p.Line("ZilleLib", Narr, "A loose-lipped guard told you the new government had kept Zille. At least your one victory outlived " +
                                 "your crown.",
            new[] { "#304" }, condition: Lib, hooks: Talk.From(340));
        p.Line("ZillePart", Narr, "Word slipped from a guard that the armistice line in Zille still held, with Zille city still " +
                                  "in the new government's hands. Whatever they had promised Wehlen in return, no one bothered " +
                                  "to tell you.",
            new[] { "#304" }, condition: And(Part, $"Variable[\"{ZilleTreaty.VarKind}\"] ~= \"border\""), hooks: Talk.From(340));
        p.Line("ZillePartBorder", Narr, "A guard let slip that the border you signed at Mave Nortus still held and Zille city " +
                                        "remained under the new government. Naturally, nobody came down to ask what you thought " +
                                        "of it.",
            new[] { "#304" }, condition: And(Part, $"Variable[\"{ZilleTreaty.VarKind}\"] == \"border\""), hooks: Talk.From(340));
        string kind = $"Variable[\"{ZilleTreaty.VarKind}\"]";
        string signedT = $"Variable[\"{ZilleTreaty.VarSigned}\"] == true";
        p.Line("ZilleLost", Narr, "Word reached you through a guard that the new government had recognized Wehzek sovereignty " +
                                  "over Zille. Behind these walls, it surprised no one.",
            new[] { "#304" }, condition: And(Lost, WarFlags.L(LateT9.VarRecognized), $"{kind} ~= \"recognized\""), hooks: Talk.From(340));
        p.Line("ZilleLostTreaty", Narr, "A guard let slip that the new government had signed away Zille, recognizing Wehzek sovereignty " +
                                        "in a Wraclawitz palace draped in Wehzek flags. Not a single soul in the prison looked " +
                                        "surprised.",
            new[] { "#304" }, condition: And(Lost, $"{kind} == \"recognized\""), hooks: Talk.From(340));
        p.Line("ZilleLostTerms", Narr, "Word came through a guard that the King had put his name to Wehzek terms in Wraclawitz " +
                                       "while keeping the claim to Zille on paper. Nobody in the prison gave that paper much of " +
                                       "a future.",
            new[] { "#304" }, condition: And(Lost, WarFlags.LNot(LateT9.VarRecognized), $"{kind} == \"terms\""), hooks: Talk.From(340));
        p.Line("ZilleLostNo", Narr, "A guard mentioned in passing that the new government no longer spoke of Zille at all. Nothing " +
                                    "had been signed, and no one was asking for the province back.",
            new[] { "#304" }, condition: And(Lost, WarFlags.LNot(LateT9.VarRecognized), $"not ({signedT})"), hooks: Talk.From(340));
        p.Register();

        // The Turn 11 speech has a Zille line only when Zille came back.
        var s = new Talk(Speech, "ZilleWar.SL.End.Speech.");
        s.Choice("LostHonest", "\"I will not stand here and pretend we won Zille. Nor will I ever tell you it was not worth fighting " +
                               "for.\"",
            new[] { "#203" }, condition: Lost, hooks: Talk.From(163));
        s.Choice("LostOwn", "\"We fought to bring Zille home and came up short. Put that failure on my crown, not on our soldiers.\"",
            new[] { "#203" }, condition: Lost, hooks: Talk.From(163));
        // Part: an armistice line, or a border signed at the treaty; every city Rizian after the treaty's Auremina term.
        string partSome = And(Part, $"not ({AllHeld})");
        string partLine = And(partSome, $"not ({BorderKind})");
        string partBorder = And(Part, BorderKind);
        const string cityText = "\"Zille city is Rizian again. In time, the rest of the province will come home too.\"";
        const string lineText = "\"Our soldiers bled to bring Zille city home. That armistice line will not stand forever.\"";
        const string borderText = "\"Our soldiers brought Zille city back, and my signature fixed the border that keeps it Rizian.\"";
        const string allText = "\"Every city in Zille stands under our flag again, won by our soldiers and locked in at the table.\"";
        s.Choice("PartCity", cityText, new[] { "#203" }, condition: partSome, hooks: Talk.From(163));
        s.Choice("PartLine", lineText, new[] { "#203" }, condition: partLine, hooks: Talk.From(163));
        s.Choice("PartBorder", borderText, new[] { "#203" }, condition: partBorder, hooks: Talk.From(163));
        s.Choice("AllHeld", allText, new[] { "#203" }, condition: AllHeld, hooks: Talk.From(163));
        foreach ((string sfx, int from) in new[] { ("B", 177), ("C", 668) })
        {
            s.Choice("LostHonest" + sfx, "\"I will not stand here and pretend we won Zille. Nor will I ever tell you it was not " +
                                         "worth fighting for.\"",
                new[] { "#178" }, condition: Lost, hooks: Talk.From(from));
            s.Choice("LostOwn" + sfx, "\"We fought to bring Zille home and came up short. Put that failure on my crown, not on " +
                                      "our soldiers.\"",
                new[] { "#178" }, condition: Lost, hooks: Talk.From(from));
            s.Choice("PartCity" + sfx, cityText, new[] { "#178" }, condition: partSome, hooks: Talk.From(from));
            s.Choice("PartLine" + sfx, lineText, new[] { "#178" }, condition: partLine, hooks: Talk.From(from));
            s.Choice("PartBorder" + sfx, borderText, new[] { "#178" }, condition: partBorder, hooks: Talk.From(from));
            s.Choice("AllHeld" + sfx, allText, new[] { "#178" }, condition: AllHeld, hooks: Talk.From(from));
        }

        s.Register();
    }
}
