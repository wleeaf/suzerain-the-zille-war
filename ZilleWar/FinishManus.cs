using Il2Cpp;
using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.LK;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// Manus Sazon at the Zille front. Vanilla's Turn 7 talk with Hugo (c395) can only send Manus to Pales. While the Zille
/// war is fought (or Zille city sits on an armistice line), Hugo can suggest Zille instead and the King can send him there
/// with the Brenas levies: Zille was taken from Brenas and House Sazon in 1927. The vanilla machinery for a Manus at war
/// is reused (Manus_SendToWar, Manus_Gone, the protest decision, the codex, the funeral), with its Pales wording rewritten;
/// his fate follows the next Zille operation instead of the Pales war:
/// as in vanilla, he dies if the House Sazon unit is destroyed (Army_Unit_Sazon_Dead rises after he left: "killed",
/// vanilla Manus_DiesInWar); otherwise won lightly "decorated", won or lost at a heavy cost "wounded", lost lightly or the
/// war over without another battle "line" (holding the armistice line, or having covered the retreat).
/// Vina reacts at the dinner and again when the news comes; Leona, Angelica and the endings remember where he served.
/// </summary>
internal static class FinishManus
{
    public const string VarCall = "ZilleWar.Fin_ManusCall";            // the King chose Zille on the phone (c395)
    public const string VarZille = "ZilleWar.Fin_ManusZille";          // Manus went to the Zille front (set when he accepts)
    public const string VarMissing = "ZilleWar.Fin_ManusMissing";      // fate "missing" (expresso)
    public const string VarOps = "ZilleWar.Fin_ManusOpsAtSend";        // operations done when he left
    public const string VarSazonDeadAtSend = "ZilleWar.Fin_SazonDeadAtSend"; // vanilla Army_Unit_Sazon_Dead when he left
    private const string SazonDead = "RiziaDLC.Army_Unit_Sazon_Dead";
    public const string VarFate = "ZilleWar.Fin_ManusFate";            // "" | decorated | wounded | killed | missing | line
    public const string VarFateTurn = "ZilleWar.Fin_ManusFateTurn";
    /// <summary>Manus came back decorated or wounded: House Sazon's +1 (a House row).</summary>
    private const string VarHonored = "ZilleWar.Fin_ManusHonored";
    /// <summary>The King promised Vina a medal for Manus, or the royal train to his bedside: House Sazon's +1 (a House row).</summary>
    private const string VarVinaSazon = "ZilleWar.Fin_ManusVinaSazon";
    private const string VarFateReported = "ZilleWar.Fin_ManusFateReported";
    private const string VarPresumedReported = "ZilleWar.Fin_ManusPresumedReported";
    private const string VarSentNews = "ZilleWar.Fin_ManusSentNews";
    private const string VarVinaDone = "ZilleWar.Fin_ManusVinaDone";
    private const string VarVinaOffered = "ZilleWar.Fin_ManusVinaOffered";
    private const string VarVinaAnswer = "ZilleWar.Fin_ManusVinaAnswer"; // "proud" | "duty" | "visit" | "stay" | "sorry" | "hero" | "kyrute" | "search"

    private const string HugoManus = "Rizia/Turn 7/A_HugoManusPrivateTalk";
    private const string Dinner = "Rizia/Turn 7/P_TorasDinner";
    private const string SazonT10 = "Rizia/Turn 10/DEFAULT GATHERING SCENE/DEFAULT HOUSE SAZON CONVO";
    private const string Strike = "Rizia/Turn 10/STRIKE SCENE/INTRO_NONREFORM/INTRO_NONREFORM Conversation";
    private const string Parade = "Rizia/Turn 10/War_Pales_VictoryParade";
    private const string Rescue = "Rizia/Turn 10/VinaRescueOutcome";
    private const string Continued = "Rizia/Continued Reign";
    private const string VinaConv = "ZilleWar/Finish/VinaManus";

    private const string Hugo = "Hugo Toras";
    private const string Manus = "Manus Sazon";
    private const string Vina = "Vina Toras";
    private const string Leona = "Leona Sazon";
    private const string Angelica = "Angelica Sazon";
    private const string R = Talk.Romus;
    private const string Narr = Talk.Narrator;

    // ------------------------------------------------------------------ Lua

    private static readonly string Call = WarFlags.L(VarCall);
    private static readonly string ZM = WarFlags.L(VarZille);
    private static readonly string NotDead = "Variable[\"RiziaDLC.Manus_DiesInWar\"] ~= true";
    private static string Fate(string f) => $"Variable[\"{VarFate}\"] == \"{f}\"";
    private static readonly string Serving = $"(Variable[\"{VarFate}\"] == nil or Variable[\"{VarFate}\"] == \"\")";
    private static readonly string Missing = And(ZM, Fate("missing"), NotDead);
    private static readonly string Alive = And(ZM, NotDead, $"not ({Fate("missing")})", $"not ({Fate("killed")})");
    private static readonly string Wounded = And(Alive, Fate("wounded"));
    private static readonly string AliveWhole = And(Alive, $"not ({Fate("wounded")})");
    private static readonly string Over = WarFlags.L(WarFlags.Over);

    /// <summary>There is a front in Zille to send him to: the war is fought, or an armistice line runs through Zille.</summary>
    private static readonly string Front = $"({Ongoing}) or ({Part})";

    public static void Register()
    {
        foreach (string v in new[]
                 {
                     VarCall, VarZille, VarMissing, VarOps, VarSazonDeadAtSend, VarFate, VarFateTurn, VarFateReported, VarPresumedReported, VarSentNews,
                     VarVinaDone, VarVinaOffered, VarVinaAnswer, VarHonored, VarVinaSazon,
                 })
        {
            Variables.Register(v);
        }

        Vanilla.Expose(VarZille);
        Vanilla.Expose(VarMissing);
        Vanilla.Expose(VarHonored);
        Vanilla.Expose(VarVinaSazon);
        // House Sazon's standing is rebuilt from scratch at every story fragment (Calculation_Relations_Houses), so the House
        // effects of sending Manus, of his fate and of Vina's answers are rows keyed on saved flags, not one-off script changes.
        WarDecrees.AddRow("HouseOpinions_DialoguesTwelve", $"{VarZille} == true", "RiziaDLC.Country_HouseSazon += 1;");
        WarDecrees.AddRow("HouseOpinions_DialoguesTwelve", $"{VarHonored} == true", "RiziaDLC.Country_HouseSazon += 1;");
        WarDecrees.AddRow("HouseOpinions_DialoguesTwelve", $"{VarMissing} == true", "RiziaDLC.Country_HouseSazon -= 1;");
        WarDecrees.AddRow("HouseOpinions_DialoguesTwelve", $"{VarVinaSazon} == true", "RiziaDLC.Country_HouseSazon += 1;");

        // The Pales war's rules for Manus's death do not apply to a Manus in Zille; "missing" keeps vanilla's Turn 10
        // presumed-dead rule (its Pales_Won test is false in a game without a won Pales war).
        Vanilla.GateInstruction("War_IsManusDead", null, WarFlags.X(VarZille, false));
        Vanilla.GateInstruction("War_ManusMIA_Turn10_Step7", null, $"({WarFlags.X(VarZille, false)} || {WarFlags.X(VarMissing)})");
        // Vanilla's reports are filed on the Pales token; ours go on Zille.
        Vanilla.HideReport("Reports_Floating_ManusDiesInWar", () => Variables.GetBool(VarZille));
        Vanilla.HideReport("Reports_Floating_ManusPresumedDead", () => Variables.GetBool(VarZille));

        RegisterHugoManus();
        RegisterDinner();
        RegisterTurn10();
        RegisterVinaScene();
        RegisterAdarfo();
    }

    // ------------------------------------------------------------------ c445 Turn 9: Adarfo on what became of Manus

    private static void RegisterAdarfo()
    {
        // Vanilla [276] reads Manus_SendToWar as the Pales war: "You sent him to die in your unjustified war." A Manus sent to the
        // Zille line after the fighting is alive and standing guard.
        const string conv = "Rizia/Turn 9/TalkWithAdarfo";
        var t = new Talk(conv, "ZilleWar.Fin.Adarfo9.");
        t.Variant("Guard", 279, new[] { 276 }, And(Alive, $"not ({Lost})"), "Adarfo Sotelato",
            "\"You packed him off to Zille to stand watch over the mess your war left behind, as far from Porte Drazon as a map " +
            "allows. All because he fought for people's rights.\"",
            new[] { "#281" });
        t.Variant("GuardLost", 279, new[] { 276 }, And(Alive, Lost), "Adarfo Sotelato",
            "\"You packed him off to stand watch on the border for your war, as far from Porte Drazon as a map allows. All because " +
            "he fought for people's rights.\"",
            new[] { "#281" });
        t.Register();
    }

    // ------------------------------------------------------------------ c395 Turn 7: Hugo, then the call

    private static void RegisterHugoManus()
    {
        var t = new Talk(HugoManus, "ZilleWar.Fin.Manus7.");

        // Hugo's ways to deal with Manus: vanilla only thinks of Pales.
        t.Choice("HugoAsk", "\"Like putting him in the fight for Zille?\"", new[] { "HugoZ" }, condition: Front, hooks: Talk.From(535));
        t.Choice("HugoShip", "\"There's always the front in Zille. Ship him north.\"", new[] { "HugoZ" }, condition: Front, hooks: Talk.From(1502));
        t.Line("HugoZ", Hugo,
            "\"Exquisite, Your Majesty. Zille was torn from his family, after all; let the Sazon heir go win it back. I doubt " +
            "he has a soldier's bone in him, yet his charm will work wonders on the Brenas troops.\"", new[] { "#540", "#541", "#986" });

        // The call.
        t.Choice("Send", "\"The hour has come for your patriotic duty, Mr. Sazon. You are going to Zille to lead your province's " +
                         "battalion.\"",
            new[] { "#553" },
            condition: And(Front, "Variable[\"RiziaDLC.SuOmina_OrderedToKillManus\"] ~= true", "Variable[\"RiziaDLC.Manus_Arrested\"] ~= true"),
            script: Set(VarCall, "true"), hooks: Talk.From(550));
        t.Variant("M555", 555, new[] { 554 }, Call, Manus,
            "\"Zille. No Sazon has set foot on that soil since my father... since 1927. Ask anyone of my name in Brenas, and they'll " +
            "tell you it was stolen from us.\"",
            new[] { "M555b" });
        t.Line("M555b", Manus, "\"You honor me, Your Majesty. Only, I've never trained as a soldier.\"", new[] { "#556", "#562", "#561", "#558" });

        // Pales named in the rest of the call; Vina's rescue is not his mission in Zille.
        Vanilla.Require(HugoManus, 557, $"not ({Call})");
        t.Variant("R576", 576, new[] { 574 }, Call, R, "\"Fine, then. If you're content leaving Zille in Wehzek hands, stay home.\"", new[] { "#587" });
        t.Variant("R571", 571, new[] { 600, 605 }, Call, R, "\"You will go to Zille, Mr. Sazon. Consider it a royal order.\"", new[] { "#581" });
        t.Variant("M589", 589, new[] { 588 }, Call, Manus, "\"I would never defy my king, Your Majesty. I'll go to Zille.\"", new[] { "#583" });
        t.Variant("M586", 586, new[] { 584 }, Call, Manus, "\"And whatever it takes, I intend to bring Zille home.\"", new[] { "#592" });
        t.Variant("R609", 609, new[] { 608 }, Call, R,
            "\"One fight at a time, Mr. Sazon. Come home victorious from Zille, and we'll take up our reforms again.\"", new[] { "#612" });
        t.Variant("R655", 655, new[] { 653 }, Call, R, "\"Tell Vina goodbye tonight. I expect you in Zille without delay.\"", new[] { "#661" });
        t.Register();

        // He accepted (vanilla 1174 sets Manus_SendToWar): he goes north, and the Brenas levies with him.
        Vanilla.AppendScript(HugoManus, 1174,
            $"if {Call} then " + Set(VarZille, "true") +
            $"Variable[\"{VarOps}\"] = Variable[\"{ZilleCampaign.VarOpsDone}\"] or 0; " +
            $"Variable[\"{VarSazonDeadAtSend}\"] = Variable[\"{SazonDead}\"] or 0; " +
            $"if {Ongoing} then {Talk.Weaken(1)} end " +
            "end");
    }

    // ------------------------------------------------------------------ c394 Turn 7: Vina at dinner

    private static void RegisterDinner()
    {
        var t = new Talk(Dinner, "ZilleWar.Fin.Dinner.");
        t.Line("Vina", Vina,
            "\"You shipped him off to Zille just to get him away from me. He isn't a soldier, Father. Any day now he could be " +
            "killed, and you'd dress it up as his family's duty.\"",
            new[] { "#257", "#234", "#239", "#238" }, condition: ZM, hooks: Talk.From(230));
        Vanilla.Require(Dinner, 233, $"not ({ZM})");
        Vanilla.Require(Dinner, 58, $"not ({ZM})");
        t.Register();
    }

    // ------------------------------------------------------------------ Turn 10 and the endings

    private static void RegisterTurn10()
    {
        // The Sazons at the birthday gathering.
        var s = new Talk(SazonT10, "ZilleWar.Fin.Sazon10.");
        s.Variant("Front", 171, new[] { 169 }, And(ZM, Serving, NotDead, $"not ({Lost})"), Leona, "\"He sends a letter from Zille " +
                                                                                                  "when he can.\"", new[] { "#172" });
        // Zille city is Wehzek after a lost war: he writes from the border, not from Zille.
        s.Variant("FrontLost", 171, new[] { 169 }, And(ZM, Serving, NotDead, Lost), Leona, "\"He sends a letter from the border " +
                                                                                           "when he can.\"", new[] { "#172" });
        s.Variant("Medal", 171, new[] { 169 }, And(Alive, Fate("decorated"), $"not ({Lost})"), Leona,
            "\"He sends a letter from Zille when he can. They pinned a medal on him after the last push, and not a word about " +
            "it in his own hand.\"",
            new[] { "#172" });
        s.Variant("MedalLost", 171, new[] { 169 }, And(Alive, Fate("decorated"), Lost), Leona,
            "\"He sends a letter from the border when he can. They pinned a medal on him after the last push, and not a word about " +
            "it in his own hand.\"",
            new[] { "#172" });
        s.Variant("Hand", 171, new[] { 169 }, And(Wounded, $"not ({Lost})"), Leona,
            "\"He sends a letter from Zille when he can. Shrapnel still makes his left hand tremble, though he never breathes " +
            "a word of it on paper.\"",
            new[] { "#172" });
        s.Variant("HandLost", 171, new[] { 169 }, And(Wounded, Lost), Leona,
            "\"He sends a letter from the border when he can. Shrapnel still makes his left hand tremble, though he never breathes " +
            "a word of it on paper.\"",
            new[] { "#172" });
        s.Variant("Line", 171, new[] { 169 }, And(Alive, Fate("line"), $"not ({Lost})"), Leona,
            "\"He sends a letter from the Zille line when he can. Mostly mud, sentry shifts, and Wehzek loudspeakers.\"", new[] { "#172" });
        s.Variant("LineLost", 171, new[] { 169 }, And(Alive, Fate("line"), Lost), Leona,
            "\"He sends a letter from the border when he can. Mostly mud, sentry shifts, and Wehzek loudspeakers.\"", new[] { "#172" });
        s.Variant("NoWord", 171, new[] { 169 }, Missing, Leona,
            "\"Not a single letter since the guns fell quiet. The army stamps him missing, and the Wehzeks claim they have no " +
            "record of him.\"",
            new[] { "#93" });

        string[] after879 = { "Hero_On", "Hero_Over", "#891", "#892", "#893" };
        s.Variant("Lineage", 879, new[] { 881 }, Alive, Angelica,
            "\"This family lost Zille before Manus ever drew breath, Your Majesty. If anything good has come of this war, it is " +
            "watching my son finally learn what a Sazon owes his kingdom.\"",
            after879);
        s.Variant("LostA", 879, new[] { 881 }, Missing, Angelica,
            "\"The army sends word that my son is missing, Your Majesty. Missing, as if he were a parcel left behind on a train.\"", new[] { "#929" });
        s.Variant("LostL", 883, new[] { 882 }, Missing, Leona,
            "\"Still no word of Manus, Your Majesty. Every morning I force myself to believe that no news means he is still alive.\"", new[] { "#929" });
        Vanilla.Require(SazonT10, 888, $"not ({Alive})");
        s.Choice("Hero_On", "\"Manus and the Sazon men have done themselves proud. The day Zille is ours, we will welcome him " +
                            "home as a hero.\"", new[] { "#921" },
            condition: And(Alive, Ongoing), hooks: Talk.From(879, 883));
        s.Choice("Hero_Over", "\"Manus and the Sazon men did themselves proud in Zille. Once he is back, he will have a hero's " +
                              "welcome.\"", new[] { "#921" },
            condition: And(Alive, $"not ({Ongoing})"), hooks: Talk.From(879, 883));
        Swap(s, SazonT10, "Proud", 925, new[] { 927 }, Angelica, new S(
            Ongoing: "\"The war takes as long as it takes, Leona. House Sazon lost Zille once; it does my heart good to see us " +
                     "fighting to take it back.\"",
            Lib: "\"And now it is done, Leona. We lost Zille in 1927, and a Sazon helped win it back. I carry that with pride.\"",
            Lost: "\"Zille has slipped from us twice now, Leona. Yet nobody will ever say a Sazon stood by and let it go.\""),
            new[] { "#929" }, when: Alive);
        // divided: the cities won back, by name; on an armistice line or on the border the Mave Nortus Treaty drew
        SweepEarlyKit.ForDivided((id, cond, ours, _, _) => Swap(s, SazonT10, "Proud" + id, 925, new[] { 927 }, Angelica, new S(
            Part: $"\"{ours} {(ours.Contains(" and ") ? "are" : "is")} ours once more, Leona, with a Sazon holding the line. I " +
                  $"take pride in that.\"",
            PartBorder: $"\"{ours} {(ours.Contains(" and ") ? "are" : "is")} ours once more, Leona, with a Sazon watching the new " +
                        $"border. I take pride in that.\""),
            new[] { "#929" }, when: And(Alive, cond)));
        Swap(s, SazonT10, "ProudAll", 925, new[] { 927 }, Angelica, new S(PartBorder:
            "\"Every inch of Zille is ours again, Leona, by steel and by treaty, and a Sazon helped win it back. I take pride " +
            "in that.\""),
            new[] { "#929" }, when: And(Alive, ZilleWar.Front.LWehzekExactly(Array.Empty<string>())));
        // Manus fell in Zille and the war is over: no "when the war is over".
        string fellAfter = And(ZM, "Variable[\"RiziaDLC.Manus_DiesInWar\"] == true", $"not ({Ongoing})", "Variable[\"RiziaDLC.Pales_War\"] ~= true");
        s.Variant("Minds", 1394, new[] { 1392 }, fellAfter, R,
            "\"I'm relieved he's safe from the fighting. With the war behind us, Rizia will need every sharp young mind she can " +
            "find.\"", new[] { "#1402" });
        Vanilla.Require(SazonT10, 1399, $"not ({fellAfter})");
        s.Register();

        // Leona at the strike: "our heir is fighting to reclaim Pales for you".
        var k = new Talk(Strike, "ZilleWar.Fin.Strike10.");
        k.Variant("Heir_On", 328, new[] { 331 }, And(Alive, Ongoing), Leona, "\"Even now, our heir is out there fighting to win " +
                                                                             "Zille back for you.\"", new[] { "#43" });
        k.Variant("Heir_Over", 328, new[] { 331 }, And(Alive, $"not ({Ongoing})", $"not ({Lost})"), Leona,
            "\"Right now, our heir is still standing watch in Zille because you ordered it.\"", new[] { "#43" });
        k.Variant("Heir_Lost", 328, new[] { 331 }, And(Alive, Lost), Leona,
            "\"Our heir is back from Zille, where you sent him on your orders, and he will barely speak of it.\"", new[] { "#43" });
        k.Variant("Heir_Missing", 328, new[] { 331 }, Missing, Leona,
            "\"Not a trace of our heir since the fighting in Zille. And it was you who put him there, Your Majesty.\"", new[] { "#43" });
        k.Register();

        // The Pales victory parade: Manus is not among the Brenas troops.
        var p = new Talk(Parade, "ZilleWar.Fin.Parade10.");
        // He is not there: skip the medals, the achievement and his return home (vanilla [372] -> [161] -> [363]...), to the tanks ([39]).
        p.Variant("Absent", 160, new[] { 158 }, And(Alive, $"not ({Lost})"), Narr,
            "The Brenas levies marched past with an empty space at their head. Manus Sazon was still north in Zille with his battalion.", new[] { "#39" });
        p.Variant("AbsentLost", 160, new[] { 158 }, And(Alive, Lost), Narr,
            "The Brenas levies marched past with an empty space at their head. Manus Sazon was still out on the border with his " +
            "battalion.", new[] { "#39" });
        p.Variant("Saddle", 160, new[] { 158 }, Missing, Narr,
            "A riderless horse paced ahead of the Brenas levies, its saddle empty. Their commander, Manus Sazon, had been missing " +
            "since Zille.", new[] { "#39" });
        p.Register();

        // Vina freed from Pales asks after Manus.
        var r = new Talk(Rescue, "ZilleWar.Fin.Rescue10.");
        r.Variant("Still", 127, new[] { 125 }, And(Alive, $"not ({Lost})"), R, "\"Manus is still up in Zille, sweetheart. Let's " +
                                                                               "save this talk for the day he gets back.\"", new[] { "#142" });
        r.Variant("StillLost", 127, new[] { 125 }, And(Alive, Lost), R, "\"Manus is already on his way back from Zille, sweetheart. " +
                                                                        "We can talk all of this over once he's here.\"", new[] { "#142" });
        r.Variant("Missing", 127, new[] { 125 }, Missing, R, "\"Manus is still missing, sweetheart. If he makes it back to us, " +
                                                             "we'll have this talk then.\"", new[] { "#142" });
        r.Register();

        // Continued Reign: his medals.
        var c = new Talk(Continued, "ZilleWar.Fin.Continued.");
        string[] reign = { "#280", "#281", "#633" };
        c.Variant("Medals", 278, new[] { 276 }, And(AliveWhole, Fate("decorated")), Narr,
            "You caught sight of Manus Sazon near the edge of the crowd, Zille campaign medals catching the light across his chest.\n\nYou...", reign);
        // sent after the fighting (T7 s7): he held the line, and no campaign medal is his
        c.Variant("MedalsLine", 278, new[] { 276 }, And(AliveWhole, $"not ({Fate("decorated")})"), Narr,
            "You caught sight of Manus Sazon near the edge of the crowd, still dressed in the uniform he had worn on the Zille " +
            "line.\n\nYou...", reign);
        c.Variant("MedalsArm", 278, new[] { 276 }, Wounded, Narr,
            "You caught sight of Manus Sazon near the edge of the crowd, Zille campaign medals bright on his coat, his left arm " +
            "still held stiff at his side.\n\nYou...",
            reign);
        c.Variant("MedalsMissing", 278, new[] { 276 }, Missing, Narr,
            "Your eyes searched the edge of the crowd for Manus Sazon. Still listed as missing from Zille, and not a soul in the " +
            "hall could give his family an answer.\n\nYou...", reign);
        c.Register();
    }

    // ------------------------------------------------------------------ Vina hears the news

    private static void RegisterVinaScene()
    {
        ConversationRegistry.RegisterConversation(VinaConv);
        var t = new Talk(VinaConv, "ZilleWar.Fin.VinaManus.");
        t.Logic("Start", new[] { "Open" }, hooks: Talk.AtStart(VinaConv), script: "PlaySceneMusic(Suspense);");
        t.Line("Open", Narr, "I still had the dispatch from Zille open in my hands when my study door swung wide without a knock.",
            new[] { "Dec1", "Wou1", "Kil1", "Mis1" }, script: $"AddConversant(\"{Vina}\");");

        // decorated
        t.Line("Dec1", Vina, "\"They pinned a medal on him. Did you even know? His aunt had to read it in the Herald before anyone " +
                             "bothered telling me.\"",
            new[] { "Dec2" }, condition: Fate("decorated"));
        t.Line("Dec2", Vina, "\"They say he led a charge. Manus, of all people, who used to apologize to waiters.\"", new[] { "DecA", "DecB" });
        t.Choice("DecA", "\"He earned every bit of it. I'll pin the next one on myself.\"", new[] { "DecAr" },
            script: Set(VarVinaAnswer, "\"proud\"") + Set(VarVinaSazon, "true"));
        t.Line("DecAr", Vina, "\"Then bring him home so he can wear it. That's all I want.\"", new[] { "Close" });
        t.Choice("DecB", "\"He answered his duty. Thousands of men did the same.\"", new[] { "DecBr" }, script: Set(VarVinaAnswer, "\"duty\""));
        t.Line("DecBr", Vina, "\"I don't love thousands of others, Father. Though I forget how little love counts for under this " +
                              "roof.\"", new[] { "Close" });

        // wounded
        t.Line("Wou1", Vina, "\"He's lying in the field hospital at Dapalle. Shrapnel, they said, as casually as if they were " +
                             "talking about rain.\"",
            new[] { "Wou2" }, condition: Fate("wounded"));
        t.Line("Wou2", Vina, "\"I'm going to him. Don't tell me whether I'm allowed, Father. Just get me a car.\"", new[] { "WouA", "WouB" });
        t.Choice("WouA", "\"Use the royal train. Pack whatever you think he'll need.\"", new[] { "WouAr" },
            script: Set(VarVinaAnswer, "\"visit\"") + Set(VarVinaSazon, "true"));
        t.Line("WouAr", Narr, "She paused a beat, looking like she might throw her arms around me. Then she turned and ran, calling " +
                              "for her coat down the hall.",
            new[] { "End" });
        t.Choice("WouB", "\"A field hospital is no place for a princess. Leave him to the surgeons.\"", new[] { "WouBr" },
            script: Set(VarVinaAnswer, "\"stay\""));
        t.Line("WouBr", Vina, "\"Right. Silly of me. A princess belongs wherever she makes the nicest photograph.\"", new[] { "Close" });

        // killed
        t.Line("Kil1", Narr, "Her eyes were raw from crying. She wouldn't sit.", new[] { "Kil2" }, condition: Fate("killed"));
        t.Line("Kil2", Vina, "\"You put him there. You picked the one battlefield no Sazon could ever turn down.\"", new[] { "KilA", "KilB" });
        t.Choice("KilA", "\"Oh, sweetheart. I'm sorry. I'm so sorry.\"", new[] { "KilAr" }, script: Set(VarVinaAnswer, "\"sorry\""));
        t.Line("KilAr", Vina, "\"Save it. Not today. Tomorrow you can look sorry for the cameras.\"", new[] { "Close" });
        t.Choice("KilB", "\"He fell a hero. Brenas will not forget his name.\"", new[] { "KilBr" }, script: Set(VarVinaAnswer, "\"hero\""));
        t.Line("KilBr", Vina, "\"Let Brenas have its heroes. I wanted Manus.\"", new[] { "Close" });

        // missing
        t.Line("Mis1", Vina, "\"Missing. You know what the army means when they write that? It means nobody went back for him.\"",
            new[] { "MisA", "MisB" }, condition: Fate("missing"));
        t.Choice("MisA", "\"I will ask Kyrute to lean on Wraclawitz for their prisoner rolls. If Manus is alive, we'll find him.\"", new[] { "MisAr" },
            script: Set(VarVinaAnswer, "\"kyrute\""));
        t.Line("MisAr", Vina, "\"Make the call today, then. Not after the next council. Today.\"", new[] { "Close" });
        t.Choice("MisB", "\"Our men are still looking. I can't promise you more than that.\"", new[] { "MisBr" }, script: Set(VarVinaAnswer, "\"search\""));
        t.Line("MisBr", Vina, "\"Your soldiers are the ones who left him behind.\"", new[] { "Close" });

        t.Line("Close", Narr, "She walked out without looking back. I was still gripping the dispatch.", new[] { "End" });
        t.End();
        t.Register();
    }

    // ------------------------------------------------------------------ every step

    public static void OnStep()
    {
        bool zm = Variables.GetBool(VarZille);
        ApplyTexts(zm);
        if (!zm)
        {
            return;
        }

        int turn = GameState.CurrentTurnNum ?? 0;
        if (!Variables.GetBool(VarSentNews))
        {
            Variables.Set(VarSentNews, true);
            NewsWire.Report("Fin_ManusSent", WorldSystems.ZilleToken, "Sazon Heir Joins the Brenas Levies",
                "Manus Sazon, heir to House Sazon and until this week leader of the Rizian People's Party, has departed Porte " +
                "Drazon to assume command of the Brenas provincial battalion on the Zille front. Officers report that several " +
                "hundred volunteers from Iza and Sallabes followed him north within days, many of them grandsons of men who lost " +
                "their land in Zille in 1927. The General Staff has attached the battalion to the forces facing the Wehzek garrison.");
        }

        ResolveFate(turn);
        ReportPresumedDead();
        OfferVina(turn);
    }

    private static void ResolveFate(int turn)
    {
        // an unset variable reads "nil", which is no fate yet
        if (ZilleCampaign.Str(VarFate).Length > 0)
        {
            return;
        }

        int sent = Variables.GetInt(VarOps);
        int done = ZilleCampaign.OperationsDone;
        string fate = null;
        string objective = null;
        if (done > sent)
        {
            int k = sent + 1;
            // a phase that took a city and lost none counts as a success here, even if it missed part of its aim (Nanta, not Isor)
            ZilleWar.Front.Phase phase = ZilleWar.Front.Of(k);
            bool won = Variables.GetBool(ZilleCampaign.ResultVar(k)) && (phase == null || phase.Lost.Count == 0) || phase is { Gain: true };
            int dead = Variables.GetInt(ZilleCampaign.PlayerDeadVar(k));
            // As in vanilla, Manus lives and dies with the House Sazon unit: if it was destroyed, so was he. Otherwise the
            // operation decides: a victory decorates him (or wounds him if it was costly), a defeat sends him back wounded
            // from a bloody retreat or leaves him holding the new line.
            bool sazonLost = Variables.GetInt(SazonDead) > Variables.GetInt(VarSazonDeadAtSend);
            fate = sazonLost ? "killed" : won ? (dead >= 3 ? "wounded" : "decorated") : (dead >= 3 ? "wounded" : "line");
            string[] hist = ZilleCampaign.Str(ZilleCampaign.VarHistory).Split(';', StringSplitOptions.RemoveEmptyEntries);
            if (hist.Length >= k && Enum.TryParse(hist[k - 1].Split(':')[0], out Objective o))
            {
                objective = ZilleCampaign.Info(o).Codename;
            }
        }
        else if (!WarFlow.AtWar)
        {
            fate = "line";
        }

        if (fate == null)
        {
            return;
        }

        Variables.Set(VarFate, fate);
        Variables.Set(VarFateTurn, turn);
        Variables.Set(VarMissing, fate == "missing");
        // House Sazon's +1 / -1 for these fates are rows keyed on VarHonored and VarMissing (see Register)
        Variables.Set(VarHonored, fate is "decorated" or "wounded");
        switch (fate)
        {
            case "killed":
                Variables.Set("RiziaDLC.Manus_DiesInWar", true);
                Variables.Set("RiziaDLCSupport.News_Floating_RH_ManusFuneral", true);
                break;
        }

        PublishFate(fate, objective);
    }

    private static void PublishFate(string fate, string objective)
    {
        if (Variables.GetBool(VarFateReported))
        {
            return;
        }

        Variables.Set(VarFateReported, true);
        string op = string.IsNullOrEmpty(objective) ? "the last offensive" : objective;
        string token = WorldSystems.ZilleToken;
        try
        {
            switch (fate)
            {
                case "decorated":
                    NewsWire.Report("Fin_ManusDecorated", token, "Sazon Heir Decorated",
                        $"Manus Sazon has been awarded the Cross of Valor for his conduct during {op}. Battalion officers report " +
                        $"that he led the Brenas levies forward on foot when their company commander fell and held the position " +
                        $"until relieved. With no military training before the war, Mr. Sazon reportedly asked that the citation " +
                        $"name his men rather than himself.");
                    NewsWire.Publish("Fin_ManusDecorated", "RH", "Manus Sazon Decorated for Bravery",
                        $"The heir to House Sazon has repaid His Majesty's trust in full measure. When the Brenas company commander " +
                        $"fell during {op}, Manus Sazon stepped into the breach and drove his levies straight through the Wehzek " +
                        $"line, earning the Cross of Valor.\n\n\"I merely followed where my men were already headed,\" Mr. Sazon " +
                        $"told a correspondent at the front. Back in Iza, jubilant crowds thronged outside Palas Sazon, cheering " +
                        $"a family name that for a quarter of a century the city dared utter only in whispers.");
                    break;
                case "wounded":
                    NewsWire.Report("Fin_ManusWounded", token, "Sazon Heir Wounded",
                        $"Manus Sazon was wounded by shell fragments during {op} while leading the Brenas battalion forward. He " +
                        $"was evacuated to the field hospital at Dapalle, where surgeons describe his arm and shoulder injuries " +
                        $"as serious but not life-threatening. He has been recommended for the Cross of Valor and has asked to " +
                        $"return to his battalion as soon as he can hold a rifle.");
                    break;
                case "missing":
                    NewsWire.Report("Fin_ManusMissing", token, "Manus Sazon Missing",
                        $"Manus Sazon remains unaccounted for following the collapse of our line during {op}. Survivors of the " +
                        $"Brenas battalion last saw him organizing the withdrawal of the wounded. Wraclawitz has neither confirmed " +
                        $"nor denied holding him prisoner.");
                    NewsWire.Publish("Fin_ManusMissing", "V", "Where Is Manus Sazon Now?",
                        $"His Majesty packed the leader of the opposition off to the front, and now not a soul in government can " +
                        $"tell us where he is. Manus Sazon has been gone since {op}, while the brass who sent him north brush off " +
                        $"every question with the same stale line: inquiries are ongoing.\n\nIn Iza, his supporters are already " +
                        $"keeping vigil outside the provincial barracks. We echo their question: who is going to answer for him?");
                    break;
                case "killed":
                    NewsWire.Report("Fin_ManusKilled", token, "Manus Sazon Killed in Action",
                        $"Manus Sazon, heir to House Sazon and former leader of the Rizian People's Party, was killed in action " +
                        $"during {op}. He fell with much of the Brenas battalion under his command. His remains have been recovered " +
                        $"and will be returned to Sallabes.");
                    break;
                case "line":
                    NewsWire.Report("Fin_ManusLine", token, "Sazon Battalion Holds the Line", Variables.GetBool(WarFlags.ZilleCityHeld)
                        ? "With fighting in Zille halted, the Brenas battalion under Manus Sazon has been posted to the armistice " +
                          "line north of Zille city. Its officers report nightly Wehzek patrols and loudspeaker broadcasts urging " +
                          "Rizian soldiers to go home. Mr. Sazon has reportedly responded to the broadcasts by ordering his men " +
                          "to sing louder."
                        : "When the offensive broke down, Manus Sazon's Brenas battalion covered the retreat to the old border " +
                          "and returned in good order, one of the few units to do so. Mr. Sazon is unhurt. His officers report " +
                          "that he refused a car and walked the last miles beside the stretchers.");
                    break;
            }
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Manus fate news failed: {ex.Message}");
        }
    }

    /// <summary>Vanilla's Turn 10 rule declares a missing Manus presumed dead; its report is filed on Pales, so ours replaces it.</summary>
    private static void ReportPresumedDead()
    {
        if (Variables.GetString(VarFate) != "missing" || !Variables.GetBool("RiziaDLC.Manus_DiesInWar") || Variables.GetBool(VarPresumedReported))
        {
            return;
        }

        Variables.Set(VarPresumedReported, true);
        NewsWire.Report("Fin_ManusPresumedDead", WorldSystems.ZilleToken, "Manus Sazon Presumed Dead",
            "The General Staff has formally declared Manus Sazon, heir to House Sazon and former leader of the Rizian People's " +
            "Party, missing in action and presumed dead. No trace of him has been found since the fighting in Zille, and Wraclawitz " +
            "still lists no Rizian officer by that name among its prisoners.");
    }

    private static void OfferVina(int turn)
    {
        string fate = Variables.GetString(VarFate);
        if (fate is not ("decorated" or "wounded" or "killed" or "missing") || Variables.GetBool(VarVinaDone) ||
            Variables.GetInt(VarVinaOffered) >= turn || turn < Variables.GetInt(VarFateTurn) || turn > 10 || (GameState.CurrentStepNum ?? 0) < 2)
        {
            return;
        }

        foreach (string away in new[] { "RiziaDLC.Vina_Hostage", "RiziaDLC.Vina_Escapes", "RiziaDLC.Vina_EarlyExile", "RiziaDLC.Vina_TravelsAbroad",
                                         "RiziaDLC.Vina_FuneralHappened" })
        {
            if (Variables.GetBool(away))
            {
                return;
            }
        }

        string frag = $"ZilleWar.Late_ManusVina_T{turn}";
        if (GameState.StoryFragmentExistsInCurrentStep(frag))
        {
            return;
        }

        try
        {
            GameState.AddCustomConversation(VinaConv);
            if (GameState.AddCustomStoryFragment(new CustomConversationFragment(frag, SuzerainStoryPackInfo.Rizia, SuzerainTokenName.RiziaCityPorteDrazon,
                "News from Zille", "The King's study, Palas Rezna", ConversationData.ConversationType.Personal, VinaConv)))
            {
                Variables.Set(VarVinaOffered, turn);
                Variables.Set(VarVinaDone, true);
            }
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Adding Vina's scene about Manus failed: {ex}");
        }
    }

    // ------------------------------------------------------------------ vanilla texts that name Pales

    private static readonly Dictionary<string, string> OriginalJournal = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> OriginalDecision = new(StringComparer.Ordinal);

    private static void ApplyTexts(bool zm)
    {
        try
        {
            if (!zm)
            {
                WorldText.RestoreNews("Turn07_RH_ManusSentToWar");
                WorldText.RestoreNews("Turn07_V_ManusToWar");
                WorldText.RestoreNews("Floating_RH_ManusFuneral");
                WorldText.RestoreCodex("Characters_PartyLeaders_ManusSazon_Commander");
                WorldText.RestoreCodex("Characters_PartyLeaders_ManusSazon_DiedInWar");
                Journal("Turn07_Manus_SendToWar", null);
                DecisionDescription("Turn07_Decision_Manus_Gone_SentToWar", null);
                return;
            }

            WorldText.News("Turn07_RH_ManusSentToWar", "Manus Sazon Sent to Zille Front", NewsWire.P(
                "Word came yesterday that Manus Sazon, heir to House Sazon, is departing at once for Zille to command his province's " +
                "battalion in the war. In a public statement, Mr. Sazon declared that no Sazon could sit idly at home while Rizian " +
                "soldiers fight for the ground his family lost in 1927, pledging to serve the troops in any way he can.",
                "Though Mr. Sazon has never smelled gunpowder, news of his posting has stirred surprise, raised eyebrows, and " +
                "a measure of quiet hope across the realm. Throughout Brenas, where the wound of Zille has never healed, loyalists " +
                "of House Sazon trust that their young lord's presence will put fresh heart into the levies at the front.",
                "For now, no successor has been named to fill his seat in the House of Delegates."));
            WorldText.News("Turn07_V_ManusToWar", "Manus Sazon Sent to the Zille Meatgrinder", NewsWire.P(
                "Is Manus Sazon's sudden call-up just the Crown's neatest way to get rid of him? Eyebrows shot up across the kingdom " +
                "at word that Manus is stepping back from politics for Zille, shipped off to a war declared without a single vote " +
                "in the House he led.",
                "The Palace knew precisely which nerve to press. No Sazon could turn his back on Zille, and no opposition leader " +
                "can hold the floor from a trench. How tidy for the Crown: the convenient chance of losing its loudest critic " +
                "somewhere nobody will ask questions. Nobody ought to die in a war waged to settle a king's family business!"));
            WorldText.News("Floating_RH_ManusFuneral", "House Sazon Holds Funeral for War Hero Heir", NewsWire.P(
                "With all the solemnity due to Rizia's third noble house, House Sazon today laid its gallant young heir, Manus " +
                "Sazon, to rest after his fall in the war for Zille. Citizens and dignitaries stood shoulder to shoulder along " +
                "the avenues of Sallabes, honoring a hero struck down in his prime for Crown and country upon the very soil his " +
                "family lost a quarter of a century ago.",
                "Even His Majesty Romus Toras made no effort to hide his grief, offering the Sazon family the Crown's condolences " +
                "and vowing that Manus had not fallen for nothing."));
            ReplaceCodex("Characters_PartyLeaders_ManusSazon_Commander",
                ("the Second Reclamation War against Pales", "the war to liberate Zille, the land his family lost in 1927"));
            ReplaceCodex("Characters_PartyLeaders_ManusSazon_DiedInWar",
                ("during the Invasion of Pales", "in the war for Zille"));
            Journal("Turn07_Manus_SendToWar", "I ordered Manus Sazon north to the Zille front.");
            DecisionDescription("Turn07_Decision_Manus_Gone_SentToWar", d => d
                .Replace("to the front lines in the war against the Grand Duchy of Pales", "to the front lines in the war for Zille")
                .Replace("in the war against the Grand Duchy of Pales", "in the war for Zille"));
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Manus texts failed: {ex.Message}");
        }
    }

    private static void ReplaceCodex(string name, params (string from, string to)[] swaps)
    {
        string text = WorldText.OriginalText("codex", name);
        if (text == null)
        {
            return;
        }

        foreach ((string from, string to) in swaps)
        {
            text = text.Replace(from, to);
        }

        WorldText.Codex(name, null, text);
    }

    private static void Journal(string name, string text)
    {
        foreach (var list in new[] { EntityDataManager.journalEntriesData, EntityDataManager.JournalEntriesData })
        {
            if (list == null)
            {
                continue;
            }

            foreach (JournalEntryData j in list)
            {
                JournalEntryProperties p = j?.JournalEntryProperties;
                if (p == null || j.NameInDatabase != name)
                {
                    continue;
                }

                if (!OriginalJournal.ContainsKey(name))
                {
                    OriginalJournal[name] = p.Description;
                }

                string wanted = text ?? OriginalJournal[name];
                if (p.Description != wanted)
                {
                    p.Description = wanted;
                }
            }
        }
    }

    private static void DecisionDescription(string name, Func<string, string> rewrite)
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
                if (p == null || d.NameInDatabase != name)
                {
                    continue;
                }

                if (!OriginalDecision.ContainsKey(name))
                {
                    OriginalDecision[name] = p.Description ?? string.Empty;
                }

                string wanted = rewrite != null ? rewrite(OriginalDecision[name]) : OriginalDecision[name];
                if (p.Description != wanted)
                {
                    p.Description = wanted;
                }
            }
        }
    }
}
