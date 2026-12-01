using Il2Cpp;
using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.Talk;
using static ZilleWar.SweepEarlyKit;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// Turn 6 religion (part of SweepEarly): the night of the Alignment of the Six Stars with Sal Ignacius
/// (Rizia/Turn 6/A_ReligionBriefing, c360), the charities decision that follows it and the Royal Herald's report of the night.
/// EarlyT6.ReligionBriefing already varies [741] (war being fought), [745], [764], [768], [680] and adds Sal's just-war
/// lines after [109]/[488]. This file covers what that pass missed:
/// - the King's war questions [1227]/[1228] and [741] once the war is over, the opening narration ([1421], [1425], after [1424]);
/// - Sal on Smolak and Derdia ([700], [702], [1172]), a "Derdian warriors for Zille" option at [1586];
/// - the Bludish ban as a ceasefire term ([634], [1042], [1354], [1357]);
/// - Sevrio's letter (after [1539]), the Dastnurist congregations (Zille is a Dastnurist city, and so are Rizia's Wehzeks),
///   and the moment the Alignment appears (after [1406]);
/// - Turn06_Decision_FundReligiousCharities reworded for wartime; the Alignment news gets a war paragraph.
/// </summary>
internal static class SweepEarlyReligion
{
    private const string Conv = "Rizia/Turn 6/A_ReligionBriefing";
    private const string Sal = "Sal Ignacius";

    /// <summary>"guard" | "words" | "suspect": what the King told the Dastnurist archpriests through Sal (war being fought).</summary>
    public const string VarDastnurists = "ZilleWar.SE_Rel_Dastnurists";
    /// <summary>The King told Sal that Rizia needs Derdian warriors to finish the war in Zille (T6, before the Derdia visit).</summary>
    public const string VarDerdiaForZille = "ZilleWar.SE_Rel_DerdiaForZille";

    private const string AskedDastnurists = "ZilleWar.SE_Rel_Asked_Dastnurists";
    private const string ReportDastnurists = "ZilleWar.SE_Rel_Report_Dastnurists";

    private const string AlignmentNews = "Turn06_RH_Briefing_Religion_AlignmentOfTheSixStars";
    private const string Charities = "Turn06_Decision_FundReligiousCharities";

    private const string BludishBanFree = "Variable[\"RiziaDLC.Situation_Order_Wehlen_Terrorism_BludishBan\"] ~= true";
    private const string KnowsMotherFaith = "Variable[\"RiziaDLC.Turn05_MurderInvest_SuspectEstela\"] == true";

    public static void Register()
    {
        foreach (string v in new[] { VarDastnurists, VarDerdiaForZille, AskedDastnurists, ReportDastnurists })
        {
            Variables.Register(v);
        }

        var t = new Talk(Conv, "ZilleWar.SE.Rel.");
        Opening(t);
        WarQuestions(t);
        SmolakAndDerdia(t);
        CeasefireBan(t);
        Sevrio(t);
        Dastnurists(t);
        Alignment(t);
        t.Register();

        // The Royal Herald's report of the night learns about the war.
        News(AlignmentNews, (s, _) => AlignmentText(s));
    }

    // ================================================================== the drive to the observatory

    private static void Opening(Talk t)
    {
        // [1421] (Pales war declared or being prepared): "...the impending war."
        t.Variant("Mind1421Active", 1421, new[] { 1419 }, Active, Narrator,
            "I rubbed my temples, trying to shut out the war in Zille and the one coming in Pales. Clearing my head for one night " +
            "felt hopeless, but I meant to try.",
            new[] { "#804" });
        t.Variant("Mind1421Won", 1421, new[] { 1419 }, Liberated, Narrator,
            "Zille was ours again, and another war was already waiting. I uncurled my fists in my lap. Setting it aside for one " +
            "evening would take effort, yet I had to try.",
            new[] { "#804" });
        t.Variant("Mind1421Lost", 1421, new[] { 1419 }, LostOrStopped, Narrator,
            "Zille still sat heavy in my chest, and now war was coming in Pales too. Putting both down for the night felt impossible; " +
            "still, I had to try.",
            new[] { "#804" });

        // [1425] (joint border investigation): "...the possibility of war with Pales."
        t.Variant("Mind1425Active", 1425, new[] { 1423 }, Active, Narrator,
            "The fighting in Zille kept pulling at me, alongside the threat of a second war with Pales. Shutting both out for " +
            "one evening would not come easily, but I had to try.",
            new[] { "#804" });

        // No Pales crisis: vanilla says nothing ([1424] -> [804]).
        t.Line("MindActive", Narrator, "The fighting in Zille would not leave my head. Still, for one evening, I had to try to " +
                                       "set it aside.",
            new[] { "#804" }, condition: Active, hooks: From(1424));
        t.Line("MindWon", Narrator,
            "Zille was ours again. For this one evening, I let my shoulders drop and chose to believe the worst was behind us.",
            new[] { "#804" }, condition: Liberated, hooks: From(1424));
        t.Line("MindLost", Narrator,
            "Zille stayed with me, and so did the men who never came home from it. Setting that weight down for one night would " +
            "be hard, yet I had to try.",
            new[] { "#804" }, condition: LostOrStopped, hooks: From(1424));
    }

    // ================================================================== "the role of religion in armed conflict"

    private static void WarQuestions(Talk t)
    {
        // [1227] "We might have to resort to violent actions in Zille. Could you advise me on the matter?"
        t.Variant("Ask1227Active", 1227, new[] { 740 }, Active, Romus,
            "\"Men are dying in Zille right now because I gave the order. Tell me what our faith makes of that.\"", new[] { "#461" });
        t.Variant("Ask1227Won", 1227, new[] { 740 }, Liberated, Romus,
            "\"I took Zille back at the barrel of a gun. Now that it is done, tell me what our faith makes of it.\"", new[] { "#461" });
        t.Variant("Ask1227Lost", 1227, new[] { 740 }, AuditT6.Lost, Romus,
            "\"I sent our boys to die for Zille, and Wehlen still holds it. Tell me what our faith has to say about that.\"", new[] { "#461" });
        ForDivided((id, cond, _, theirs, be) => t.Variant("Ask1227Part" + id, 1227, new[] { 740 }, cond, Romus,
            $"\"I sent our boys to die for Zille, and {theirs} {be} still in Wehzek hands. Tell me what our faith makes of that.\"", new[] { "#461" }));

        // [741] "We may need to reclaim Zille through less peaceful means..." (EarlyT6 covers the war being fought).
        t.Variant("Ask741Won", 741, new[] { 740 }, Liberated, Romus,
            "\"We took Zille back by force. Lay it out plainly for me: what does our doctrine make of what I did, and what follows " +
            "from it?\"", new[] { "#461" });
        ForDivided((id, cond, ours, theirs, _) => t.Variant("Ask741Part" + id, 741, new[] { 740 }, cond, Romus,
            $"\"I fought for Zille and won back {ours}, while {theirs} stayed out of reach. Give it to me straight: what does our " +
            $"faith say of what I did, and what comes of it?\"",
            new[] { "#461" }));
        t.Variant("Ask741Lost", 741, new[] { 740 }, AuditT6.Lost, Romus,
            "\"I took us to war for Zille and failed to win it. Lay it out plainly: what does our faith say of what I did, and " +
            "what follows from it?\"",
            new[] { "#461" });

        // [1228] (Pales war coming): "There is a war on the horizon. How will our faith handle this?"
        t.Variant("Ask1228Active", 1228, new[] { 739 }, Active, Romus,
            "\"We are already fighting in Zille, and another war is gathering on the horizon. How will our faith weather two of " +
            "them?\"", new[] { "#461" });
        t.Variant("Ask1228Over", 1228, new[] { 739 }, WarFlags.L(WarFlags.Over), Romus,
            "\"The dust has barely settled on Zille, and already another war is looming over us. How will our faith bear a second " +
            "one?\"",
            new[] { "#461" });
    }

    // ================================================================== Derdia, Smolak and "another adversary on our doorstep"

    private static void SmolakAndDerdia(Talk t)
    {
        // [702] "You did not give into Wehzek pressure to ban Derdians from our borders..."
        t.Variant("NoPressureNotLib", 702, new[] { 696 }, $"{Declared} and {BludishBanFree} and not ({AuditT6.Lib})", Sal,
            "\"Wehlen stayed quiet about the Derdians this time, Your Majesty. I would not mistake that for courtesy. They have " +
            "troubles enough of their own along the line in Zille.\"", new[] { "#677", "#697", "#699" });
        t.Variant("NoPressure", 702, new[] { 696 }, $"{Declared} and {BludishBanFree} and {AuditT6.Lib}", Sal,
            "\"Wehlen no longer has the leverage to bully us into barring Derdians at our borders. As I see it, the door stands " +
            "open now to treat with their Supreme Wiseman.\"", new[] { "#677", "#697", "#699" });

        // [699] "With the bonus that I stood up to Wiktor Smolak." -> [700] "...if events in Zille go from bad to worse." -> [723]
        t.Variant("Worse700Active", 700, new[] { 699 }, Active, Sal,
            "\"Standing up to a man is one thing, Your Majesty; going to war with him is another. Pray Zille does not slide from " +
            "bad to worse.\"",
            new[] { "#986" });
        t.Variant("Worse700Won", 700, new[] { 699 }, Liberated, Sal,
            "\"You pried Zille straight from his grasp, Your Majesty. Supreme Wiseman Azmal respects a strong hand. Let us hope " +
            "it does not teach him to fear yours.\"",
            new[] { "#986" });
        ForDivided((id, cond, _, theirs, be) => t.Variant("Worse700Part" + id, 700, new[] { 699 }, cond, Sal,
            $"\"Yet {theirs} {be} still under his thumb, Your Majesty. Defying President Smolak has already exacted a steep enough " +
            $"price.\"",
            new[] { "#986" }));
        t.Variant("Worse700Lost", 700, new[] { 699 }, AuditT6.Lost, Sal,
            "\"Yet Zille still sits in his fist, Your Majesty. Defying President Smolak has already bled this kingdom dearly enough.\"",
            new[] { "#986" });

        // [1172] "The last thing we need is increased tension that could spill over into violence." ([1171] only knows the Pales war)
        t.Variant("Tension1172", 1172, new[] { 1170 }, Active, Sal,
            "\"Our soldiers are already bleeding in Zille, Your Majesty. The last thing this kingdom can bear is fresh tension " +
            "spilling into open violence.\"",
            new[] { "#1294" });

        // At the Derdia menu ([1586] -> [648] ... [659]): vanilla's "Rizia needs help from Derdia regarding Zille" ([978]) shows while
        // the vanilla Su Omina or ATA situation stands, which the war never clears. This briefing (T6 s6) is always after the war:
        // after a liberation there is nothing left to take; after a treaty that made the line a border or recognized Wehzek Zille,
        // nothing left to move. Otherwise the King speaks of the line. The menu keeps [905], [1164] and [1165].
        string settled = $"Variable[\"{ZilleTreaty.VarSigned}\"] == true and (Variable[\"{ZilleTreaty.VarKind}\"] == \"border\" or " +
                         $"Variable[\"{ZilleTreaty.VarKind}\"] == \"recognized\")";
        Vanilla.Require(Conv, 978, $"not ({AuditT6.Lib}) and not ({Declared} and {settled})");
        t.Variant("Help978Over", 978, new[] { 659 }, $"{AuditT6.NotLib} and not ({settled})", Romus,
            "\"Point is, the line in Zille is not a settled border yet, and Rizia may need Derdia's help to move it. We just have " +
            "to make sure they get something out of it too.\"", new[] { "#657" });
        // (the war is never fought at this briefing, T6 s6: this choice is kept for a war somehow still on)
        t.Choice("Warriors", "\"Point is, Rizia needs Derdian warriors to finish the fight in Zille. All we have to do is make " +
                             "sure they come out ahead too.\"",
            new[] { "#657" }, condition: Active, script: Set(VarDerdiaForZille, "true"), hooks: From(1586));
    }

    // ================================================================== the Bludish ban as one of Smolak's ceasefire terms

    private static void CeasefireBan(Talk t)
    {
        // Vanilla [1354] is hidden while a ban stands, so the replacement lines lead to the King's war-aware [1354] (Price1354*).
        // Under the war the ban exists only when the King granted it to Smolak: among his ceasefire terms (SupplyVoices), or as a
        // term of the peace treaty (ZilleTreaty "Ban", offered only while there is no ban; it can come before this briefing when the
        // war ended on Turn 4). The declaration clears any earlier ban and the Turn 5 Wehlen talks never happen.
        const string ban = "Variable[\"RiziaDLC.Situation_Order_Wehlen_Terrorism_BludishBan\"] == true";
        string treatyBan = $"{Declared} and {ban} and {WarFlags.L(ZilleTreaty.Term("Ban"))}";
        string banByCeasefire = $"{Declared} and {ban} and {WarFlags.LNot(ZilleTreaty.Term("Ban"))}";
        t.Variant("Deal634Treaty", 634, new[] { 632 }, treatyBan, Sal,
            "\"I can only pray the border ban President Smolak asked for at the treaty table spares us such disruptions ahead. " +
            "Already, it is being condemned on all sides as a 'Golcondist border ban.'\"",
            new[] { "#472", "Price1354Treaty", "#1356", "#1358" });
        t.Variant("Plan1042Treaty", 1042, new[] { 1038 }, treatyBan, Sal,
            "\"As was signing away that point at the peace table, handing President Smolak his ban on Bludish Golcondists.\"",
            new[] { "#1230" });
        t.Variant("Price1354Treaty", 1354, new[] { 634, 729 }, treatyBan, Romus,
            "\"Spare me the lecture. Closing that border bought us peace over Zille, and given the choice, I would sign it again.\"", new[] { "#1355" });

        t.Variant("Deal634", 634, new[] { 632 }, banByCeasefire, Sal,
            "\"I can only pray the border ban President Smolak demanded as his price for the ceasefire spares us such disruptions " +
            "ahead. Already, it is being condemned as a 'Golcondist border ban.'\"",
            new[] { "#472", "Price1354", "#1356", "#1358" });
        t.Variant("Plan1042", 1042, new[] { 1038 }, banByCeasefire, Sal,
            "\"As was bowing to President Smolak's ceasefire demand and shutting our lands to Bludish Golcondists.\"",
            new[] { "#1230" });
        t.Variant("Price1354", 1354, new[] { 634, 729 }, banByCeasefire, Romus,
            "\"Enough of this. That ban was part of the price for stopping the fighting in Zille, and I would pay it again.\"", new[] { "#1355" });

        // [1357] "...But I am with Wehlen in recognizing the threat Golcondists pose."
        t.Variant("Agree1357", 1357, new[] { 1356 }, Declared, Sal,
            "\"We may yet get the chance to reverse it. Still, I never thought I would live to agree with Wiktor Smolak on anything, " +
            "Your Majesty. Least of all now.\"", new[] { "#78" });
    }

    // ================================================================== Sevrio Castellanus's letter

    private static void Sevrio(Talk t)
    {
        // [1539] "...He sent me a message to pass on to you." -> [1544] (the letter: living standards, then the faithful's mood)
        t.Line("LetterActive", Sal,
            "\"First, he asks me to tell you that his sanctuaries bless every company marching north to Zille, and bury their " +
            "dead without taking a guilder. As for the rest of his letter, it is about the living.\"",
            new[] { "#1544" }, condition: Active, hooks: From(1539));
        t.Line("LetterWon", Sal,
            "\"First, he wanted you to know that not a bell in his parishes stood silent the day Zille fell back to us. The rest " +
            "of his letter is about everything bells cannot fix.\"",
            new[] { "#1544" }, condition: Liberated, hooks: From(1539));
        t.Line("LetterLost", Sal,
            "\"First, he asks me to tell you his sanctuaries have not finished burying the men who returned from Zille in coffins. " +
            "The rest of his letter, Your Majesty, is about the living.\"",
            new[] { "#1544" }, condition: LostOrStopped, hooks: From(1539));
    }

    // ================================================================== the Dastnurists: Rizia's Wehzeks, and Zille itself

    private static void Dastnurists(Talk t)
    {
        int[] beforeGolcondists = { 1347, 1348, 1400, 1401, 1402 }; // every Sal line that leads into [622] "As for the Golcondist community..."
        string once = WarFlags.LNot(AskedDastnurists);

        t.Line("Dast1", Sal,
            "\"One more matter concerning the Dastnurists, Your Majesty. Since Konstantium, vandals have smeared paint across " +
            "the doors of their Wehzek sanctuaries in Iza, and 'Wehzek' is the gentlest word left there.\"",
            new[] { "Dast2" }, condition: $"{Active} and {once}", script: Set(AskedDastnurists, "true"), hooks: From(beforeGolcondists));
        t.Line("Dast2", Sal,
            "\"Their archpriests asked me, without mincing words, whether the Crown still counts their flocks as Rizians. They " +
            "reminded me too that Zille is a Dastnurist city. Half of them have cousins caught there, under Wehzek curfews and " +
            "our own shells alike.\"",
            new[] { "DastMother", "DastMenu" });
        t.Line("DastMother", Narrator,
            "For a heartbeat I saw my mother, raised in Zille, stealing out of the palace after dark to kneel at a Dastnurist " +
            "service.",
            new[] { "DastMenu" }, condition: KnowsMotherFaith);
        t.Logic("DastMenu", new[] { "Guard", "Words", "Suspect" });

        t.Choice("Guard", "\"Put royal police outside their sanctuaries. Wehzek or not, they live under my crown.\"", new[] { "GuardA" },
            cost: "-1 Budget", script: Set(VarDastnurists, "\"guard\"") + Inc("RiziaDLC.Resources_Budget", -1));
        t.Line("GuardA", Sal, "\"A merciful order, Your Majesty.\"", new[] { "GuardA_n" });
        t.Line("GuardA_n", Narrator, "Sal smoothed a crease from his robes.", new[] { "GuardA_s" });
        t.Line("GuardA_s", Sal,
            "\"Plenty will ask why the Crown shields Dastnurist altars while their sons fight Wehzeks in Zille. Leave me to " +
            "answer them.\"",
            new[] { "#622" });

        t.Choice("Words", "\"Assure them my quarrel is with Wiktor Smolak, never with their faith.\"", new[] { "WordsA" },
            script: Set(VarDastnurists, "\"words\""));
        t.Line("WordsA", Sal,
            "\"They will hold onto your words, Your Majesty. In wartime, a minority clings to whatever crumb it is offered.\"", new[] { "#622" });

        t.Choice("Suspect", "\"If the Wehzeks among them have any sense, they will stay quiet and out of sight until this war " +
                            "is done.\"", new[] { "SuspectA" },
            script: Set(VarDastnurists, "\"suspect\""));
        t.Line("SuspectA", Sal, "\"I will not pretend every Wruhecist in Porte Drazon will mourn that.\"", new[] { "SuspectA_n" });
        t.Line("SuspectA_n", Narrator, "Sal let a beat pass.", new[] { "SuspectA_s" });
        t.Line("SuspectA_s", Sal, "\"Yet a frightened flock scatters, Your Majesty, and rarely back toward the shepherd.\"",
            new[] { "#622" });

        // After the war: one line, no question.
        t.Line("DastWon", Sal,
            "\"Since Zille returned to us, the Dastnurist archpriests have made one request, Your Majesty. Its sanctuaries are " +
            "theirs, and they ask that the Crown honor them as Rizian houses of God, not spoils of war.\"",
            new[] { "#622" }, condition: $"{Liberated} and {once}", script: Set(AskedDastnurists, "true"), hooks: From(beforeGolcondists));
        t.Line("DastLost", Sal,
            "\"Word from Iza's Dastnurist archpriests is grim, Your Majesty: their cousins in Zille are paying the bill for our " +
            "war. Wehlen has padlocked every sanctuary suspected of hiding Rizian troops.\"",
            new[] { "#622" }, condition: $"{AuditT6.Lost} and {once}", script: Set(AskedDastnurists, "true"), hooks: From(beforeGolcondists));
        t.Line("DastPart", Sal,
            "\"Iza's Dastnurist archpriests tell me their kin beyond the armistice line are paying the price for our war. Wehlen " +
            "has padlocked every sanctuary it even suspects of praying for a Rizian victory.\"",
            new[] { "#622" }, condition: $"{AuditT6.Part} and {once}", script: Set(AskedDastnurists, "true"), hooks: From(beforeGolcondists));
    }

    // ================================================================== the Alignment appears

    private static void Alignment(Talk t)
    {
        // [1406] "Below, the city hushed..." -> [321] Sal: "My God... it's even more breathtaking..."
        t.Line("StarsActive", Narrator,
            "Far to the north, under those same six stars, our soldiers lay dug in around Zille. I wondered if any of them dared " +
            "take their eyes off the dark to look up.",
            new[] { "#321" }, condition: Active, hooks: From(1406));
        t.Line("StarsWon", Narrator,
            "Those same six stars hung over Zille that night, over streets that were Rizian once more. For once, I did not care " +
            "whether the sky meant it as an omen.",
            new[] { "#321" }, condition: Liberated, hooks: From(1406));
        t.Line("StarsLost", Narrator,
            "Those same six lights shone over Zille that night, cold above the fields where we had left our dead. I stared up " +
            "and wondered what St. Wruhec made of it.",
            new[] { "#321" }, condition: $"{Defeated} and {WarFlags.LNot(WarFlags.ZilleCityHeld)}", hooks: From(1406));
        t.Line("StarsPart", Narrator,
            "Those same six stars lit Zille that night, back in our hands at last, and the stalled line beyond it that never moved.",
            new[] { "#321" }, condition: $"{Defeated} and {WarFlags.L(WarFlags.ZilleCityHeld)}", hooks: From(1406));
        t.Line("StarsCeasefire", Narrator,
            "Over Zille, those same six stars shone down on Wehzek sentries walking the line we had agreed to. Peace, if you could " +
            "call it that.",
            new[] { "#321" }, condition: CeasefireOnly, hooks: From(1406));
    }

    // ================================================================== step logic: news, report, decision text

    public static void OnStep()
    {
        bool declared = Variables.GetBool(WarFlags.Declared);
        RewriteCharities(!declared ? null : Variables.GetBool(WarFlags.Active) ? CharitiesWar : CharitiesAfter);

        if (!declared || Turn < 6)
        {
            return;
        }

        DastnuristReport();
    }

    private static string AlignmentText(string state)
    {
        string war = By(state,
            "Up on the Zille front, army chaplains gathered men of the northern army for open-air services, and across the lines " +
            "outside the city, His Majesty's soldiers turned their eyes skyward between watches. \"When the heavens line up like " +
            "this,\" one chaplain told our correspondent, \"it is because they stand with our King, and with Zille.\"",
            "In newly liberated Zille, enjoying its first nights back under the Rizian banner, citizens packed the old harbor " +
            "walls to watch the sky align. Dastnurist and Wruhecist families stood shoulder to shoulder, lighting candles for " +
            "the brave soldiers who brought the city home.",
            "Across the villages of Brenas, families of the men who did not come home from Zille kept quiet vigil beneath the " +
            "aligned stars, setting lit candles in sanctuary windows. Grand Wiseman Ignacius urged the faithful across the realm " +
            "to hold them in their prayers.");

        return P(
            "Across the kingdom, the rare Alignment of the Six Stars drew Rizians out of their homes and into the streets. Citizens " +
            "from every walk of life paused their evening routines to watch the six bright points fall into line overhead, sharing " +
            "an unforgettable hush of awe under the night sky.",
            "Across Rizia, local organizers set up public viewing spots equipped with telescopes and guided talks for anyone wishing " +
            "to take a closer look. Families, neighbors, and complete strangers filled parks and open squares, waiting their turn " +
            "at the eyepieces and sharing the sight together.",
            war,
            "At the Porte Drazon observatory tower, His Majesty King Romus watched the alignment at the side of Wiseman Sal Ignacius, " +
            "lending the night all the weight of Crown and Sanctuary. Their open enthusiasm struck a chord with the crowds gathered " +
            "nearby, a reassuring glimpse of a sovereign fully in step with his people.",
            "When the Alignment of the Six Stars drew to a close, Rizians returned to their daily routines carrying more than " +
            "a fond memory. Even in testing times, the kingdom still knows how to stand beneath one sky as one people.");
    }

    private static void DastnuristReport()
    {
        string answer = Variables.GetString(VarDastnurists);
        if (answer != "guard" && answer != "suspect")
        {
            return;
        }

        if (!Once(ReportDastnurists))
        {
            return;
        }

        bool charity = Variables.GetBool("RiziaDLC.Decision_Turn06_FundReligiousCharities_Dastnurist") ||
                       Variables.GetBool("RiziaDLC.Decision_Turn06_FundReligiousCharities_FundAll");
        if (answer == "guard")
        {
            NewsWire.Report("SE_Rel_SanctuaryGuards", "Rizia_City_Iza", "Police Posted Outside Dastnurist Sanctuaries", NewsWire.P(
                "By order of the Crown, Royal police have been posted outside Dastnurist sanctuaries in Iza and Porte Drazon after " +
                "a string of incidents in which sanctuary doors were painted with anti-Wehzek slogans since the declaration of " +
                "war in Konstantium.",
                "\"We were told our sons and grandsons were suspects,\" an elderly member of an Iza congregation said. \"Now there " +
                "is a policeman at our door who says he is there for us. We will see.\"" +
                (charity ? " The Crown's recent donation to the community's leading charity has also been noted with gratitude." : ""),
                "Some Wruhecist parishes in Brenas have complained that police would be better used guarding the homes of soldiers' " +
                "families."));
        }
        else
        {
            NewsWire.Report("SE_Rel_WehzekHarassment", "Rizia_City_Iza", "Wehzek Families in Iza Report Harassment", NewsWire.P(
                "Several Wehzek-speaking families in Iza have reported broken windows, threatening letters, and a defaced Dastnurist " +
                "sanctuary in the weeks since war with Wehlen began. Local police called the incidents \"regrettable\" but said " +
                "they had \"more urgent matters\" in wartime.",
                "Community leaders say a number of young Wehzek men have stopped attending services altogether, and that some " +
                "have left the city. Wehzek state radio has seized on the reports as proof that \"Rizia persecutes the Wehzek " +
                "nation wherever it finds it.\""));
        }
    }

    // ================================================================== Turn06_Decision_FundReligiousCharities

    private sealed class Rewrite
    {
        public string Description;
        public string[] Options; // same order as vanilla's six options
    }

    private static readonly Rewrite CharitiesWar = new()
    {
        Description =
            "Faith runs deep in Rizia, and the war in Zille has made people lean on it harder than ever. Wruhecist charities are " +
            "putting food on the tables of families whose men marched north, while Dastnurist congregations, many of them Wehzek, " +
            "have watched their donors dry up since Konstantium. The Crown can back a Wruhecist, Golcondist, or Dastnurist charity, " +
            "each with its own creed and sway in Rizian society, or keep every guilder for the war effort and fund no religious " +
            "organization at all.",
        Options = new[]
        {
            "Support Wruhecist charities keeping soldiers' families fed (-1 Budget)",
            "Aid the Golcondist charity (-1 Budget)",
            "Support Dastnurist charities serving Iza's Wehzek quarters (-1 Budget)",
            "Support every Nurity charity (-3 Budget)",
            "Fund none; keep every guilder for the war (-1 Authority)",
            "Fund none, every coin goes to the war",
        },
    };

    private static readonly Rewrite CharitiesAfter = new()
    {
        Description =
            "Faith runs deep through Rizian life, and the war over Zille has left the faithful with grim work to do. The Sanctuary's " +
            "charities are tending the wounded and keeping the families of the fallen afloat, while Dastnurist congregations, " +
            "many of them Wehzek, still meet cold shoulders from their neighbors. The Crown can back a Wruhecist, Golcondist, " +
            "or Dastnurist charity, each with its own creed and pull across the realm, or withhold state money from all of them " +
            "and hold a more secular line.",
        Options = new[]
        {
            "Support Wruhecist charities tending veterans' families (-1 Budget)",
            "Aid the Golcondist charity (-1 Budget)",
            "Support Dastnurist charities serving Iza's Wehzek quarters (-1 Budget)",
            "Support every Nurity charity (-3 Budget)",
            "Fund none (-1 Authority)",
            "Fund none",
        },
    };

    private static (string desc, string[] options)? _original;

    private static void RewriteCharities(Rewrite text)
    {
        try
        {
            foreach (var list in new[] { EntityDataManager.decisionsData, EntityDataManager.DecisionsData, EntityDataManager.AllDecisionsData })
            {
                if (list == null)
                {
                    continue;
                }

                foreach (DecisionData d in list)
                {
                    DecisionProperties p = d?.DecisionProperties;
                    if (d?.NameInDatabase != Charities || p?.Options == null || p.Options.Count != CharitiesWar.Options.Length)
                    {
                        continue;
                    }

                    if (_original == null)
                    {
                        var vanillaTexts = new string[p.Options.Count];
                        for (int i = 0; i < vanillaTexts.Length; i++)
                        {
                            vanillaTexts[i] = p.Options[i].Text;
                        }

                        _original = (p.Description, vanillaTexts);
                    }

                    (string desc, string[] options) = text != null ? (text.Description, text.Options) : _original.Value;
                    p.Description = desc;
                    for (int i = 0; i < options.Length; i++)
                    {
                        p.Options[i].Text = options[i];
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Could not reword {Charities}: {ex.Message}");
        }
    }
}
