using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.LK;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// Turn 9 for a Rizia that went to war over Zille:
/// - the referendum (c448, c441) and Smolak's "Zille for Pales" call (c434) are gated off (LateState); Smolak calls
///   anyway, from a different place each time: a gloat, a sore loser's offer, a threat, or a permanent line;
/// - Queen Beatrice's tea (c433) talks about the war she helped fight instead of "You are getting Zille back", and the
///   flight home looks down on the real Zille;
/// - the return speech (c440) plays only after a liberation (vanilla gates it on ZilleReturn_Success): the formal ceremony
///   in a city still rebuilding, keeping the Turn 7 decision on who governs Zille; a divided war gets its homecoming in
///   VictoryParade instead;
/// - Turn 9 is always after the war (WarFlow ends it by Turn 6): every "Ongoing" variant below is a dead safety net;
///   Smolak cannot offer a ceasefire here (that was Turns 4-6), and Beatrice's embargo talk is the post-war "PostEmbargo" node;
/// - the Morella mediation (c436) stops calling a war "a delicate situation".
/// </summary>
internal static class LateT9
{
    private const string Tea = "Rizia/Turn 9/FPnT_GRACERumburgMeeting";
    private const string Speech = "Rizia/Turn 9/A_ZilleReturnedSpeech";
    private const string Mediation = "Rizia/Turn 9/Morella Derdia Mediation";
    private const string CallConv = "ZilleWar/Late/SmolakT9";

    private const string Beatrice = "Beatrice Livingston (R)";
    private const string Smolak = "Wiktor Smolak (R)";
    private const string Estela = "Estela Toras";
    private const string Narr = Talk.Narrator;
    private const string R = Talk.Romus;

    public const string VarCallOffered = "ZilleWar.Late_SmolakT9Offered";
    public const string VarRecognized = "ZilleWar.Late_RecognizedWehzekZille";
    public const string VarLinePermanent = "ZilleWar.Late_LinePermanent";
    public const string VarNanta = "ZilleWar.Late_NantaWarning";            // "deal" | "threat" | "trust" (ReactionsForeign)
    public const string VarRumburgOwed = "ZilleWar.Late_RumburgOwed";
    public const string VarEmbargoLifted = "ZilleWar.Late_RumburgEmbargoLifted";
    private const string VarVoteNews = "ZilleWar.Late_News_WehzekVote";

    /// <summary>"yes" | "no": Rumburg's oil cut (or halved purchases) held when the war ended. Latched once, at the end of the war,
    /// so "Rumburg helped in the war" stays a fact about the war after vanilla cancels the Turn 3 deal (missed gas deliveries).</summary>
    public const string VarRumburgOilInWar = "ZilleWar.Late_RumburgOilInWar";

    private const string LuaOilInWar =
        "(Variable[\"" + VarRumburgOilInWar + "\"] == \"yes\" or (Variable[\"" + VarRumburgOilInWar + "\"] ~= \"no\" and (" +
        SupplyWar.LuaOilCut + " or " + SupplyWar.LuaOilHalved + ")))";

    /// <summary>The one definition of "Rumburg helped in the Zille war": the oil cut or halved while the war lasted (the Turn 3
    /// deal or the telephone embargo), any telephone lever (BFF raids, BFF fighters) or war credits.</summary>
    public const string LuaRumburgHelped =
        "(" + LuaOilInWar +
        " or (Variable[\"ZilleWar.Lever_BffRaids\"] or 0) > 0 or (Variable[\"ZilleWar.Lever_BffFighters\"] or 0) > 0" +
        " or (Variable[\"ZilleWar.Rumburg_Credits\"] or 0) > 0)";

    private static bool OilInWar
    {
        get
        {
            string s = Variables.GetString(VarRumburgOilInWar);
            return s == "yes" || (s != "no" && SupplyWar.RumburgEmbargo);
        }
    }

    public static bool RumburgHelpedNow =>
        OilInWar ||
        Variables.GetInt(SupplyWar.Count(SupplyWar.Lever.BffRaids)) > 0 || Variables.GetInt(SupplyWar.Count(SupplyWar.Lever.BffFighters)) > 0 ||
        Variables.GetInt(SupplyWar.VarRumburgCredits) > 0;

    private static readonly string RumburgHelped = LuaRumburgHelped;
    private static readonly string Over = WarFlags.L(WarFlags.Over);

    /// <summary>Queen Beatrice telephoned during the war (SupplyBeatrice's call counter).</summary>
    private static readonly string BeatriceCalled = "((Variable[\"ZilleWar.Call_Beatrice_Count\"] or 0) > 0)";

    /// <summary>Rumburg is not buying Wehzek oil now, or only half: the Turn 3 export deal or the telephone embargo, unless
    /// vanilla has cancelled the deal since (missed gas deliveries).</summary>
    private static readonly string RumburgEmbargo = "(" + SupplyWar.LuaOilCut + " or " + SupplyWar.LuaOilHalved + ")";

    /// <summary>The King threatened Wraclawitz with gas or missiles at the treaty table (ZilleTreaty).</summary>
    private static readonly string ThreatGas = $"{Talk.V(ZilleTreaty.VarThreat)} == \"gas\"";
    private static readonly string ThreatMissiles = $"{Talk.V(ZilleTreaty.VarThreat)} == \"missiles\"";

    /// <summary>Lua: exactly <paramref name="n"/> of Auremina, Isor and Nanta are still Wehzek (Zille city held).</summary>
    private static string WehzekCount(int n) =>
        "(" + string.Join(" or ", Front.Subsets("Auremina", "Isor", "Nanta").Where(s => s.Count == n).Select(Front.LWehzekExactly)) + ")";

    public static void Register()
    {
        foreach (string v in new[] { VarCallOffered, VarRecognized, VarLinePermanent, VarNanta, VarRumburgOwed, VarEmbargoLifted, VarVoteNews, VarRumburgOilInWar })
        {
            Variables.Register(v);
        }

        // read by WorldModifiers' House Sazon rows
        Vanilla.Expose(VarRecognized);
        Vanilla.Expose(VarLinePermanent);

        ConversationRegistry.RegisterConversation(CallConv);
        RegisterTea();
        RegisterSpeech();
        RegisterMediation();
        RegisterCall();
    }

    public static void OnStep()
    {
        // the war just ended: remember whether Rumburg's oil cut held while it lasted
        if (LateState.Declared && Variables.GetBool(WarFlags.Over) && Variables.GetString(VarRumburgOilInWar) is not ("yes" or "no"))
        {
            Variables.Set(VarRumburgOilInWar, SupplyWar.RumburgEmbargo ? "yes" : "no");
        }

        if (!LateState.Declared || LateState.Turn != 9)
        {
            return;
        }

        if (LateState.Lost && !Variables.GetBool(VarVoteNews) && LateState.Step >= 8)
        {
            Variables.Set(VarVoteNews, true);
            NewsWire.Publish("Late_WehzekVote", "G", "Wehlen Holds Vote in Zille", string.Join("\n\n",
                "Wehlen has staged what it styles a \"referendum on reunification with the Wehzek motherland\" across the Zille " +
                "region. Wehzek state radio claims ninety-seven percent approval, a figure no foreign observer was allowed in " +
                "to check.",
                (SuzerainModdingKit.Variables.GetBool(WarFlags.Occupied("Mave Nortus")) ? "Rizian families who fled across the armistice line say ballot boxes" : "Rizian families who fled across the border at Mave Nortus say ballot boxes")+" in the harbor district of Zille were carried in " +
                "already sealed. President Smolak called the result \"the final word on the matter,\" and announced a national holiday."));
        }

        // vanilla's Smolak call (c434) had Turn 9 step 8
        if (LateState.Step < 8 || Variables.GetBool(VarCallOffered))
        {
            return;
        }

        const string frag = "ZilleWar.Late_SmolakT9";
        if (GameState.StoryFragmentExistsInCurrentStep(frag))
        {
            return;
        }

        try
        {
            GameState.AddCustomConversation(CallConv);
            if (GameState.AddCustomStoryFragment(new CustomConversationFragment(frag, SuzerainStoryPackInfo.Rizia, "Rizia_City_Monqiz",
                "An Evening in Monqiz", "Palas Toras, Monqiz", Il2Cpp.ConversationData.ConversationType.ForeignPolicyAndTrade, CallConv)))
            {
                Variables.Set(VarCallOffered, true);
            }
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Adding the Turn 9 Smolak call failed: {ex}");
        }
    }

    // ------------------------------------------------------------------ c433 tea with Beatrice

    private static void RegisterTea()
    {
        var t = new Talk(Tea, "ZilleWar.Late.Tea.");
        int[] counts = { 1, 2, 3 };
        string[] outcome = new[] { "LibHelped", "LibAlone", "LibRefused" }
            .Concat(counts.SelectMany(k => new[] { "Part" + k, "PartBorder" + k, "PartArmistice" + k }))
            .Concat(new[] { "LostHelped", "LostAlone", "LostRefused" }).ToArray();
        string[] start = new[] { "On", "OnNoEmbargo", "Gas" }.Concat(outcome).ToArray();
        t.Logic("Zille1", start, condition: War, hooks: Talk.From(534));
        t.Logic("Zille2", start, condition: War, hooks: Talk.From(538));

        // the King named her nerve agent across the treaty table, in front of an Alliance observer (ZilleTreaty)
        t.Line("Gas", Beatrice, "\"Before your tea goes cold, Romus, a word. Rumburg did not sell you that agent to be brandished " +
                                "at Smolak under an Alliance observer's nose.\"",
            new[] { "GasR1", "GasR2" }, condition: And(Over, ThreatGas));
        t.Choice("GasR1", "\"He signed, didn't he?\"", new[] { "GasR1b" });
        t.Line("GasR1b", Beatrice, "\"A pistol across the table would have done as much, my dear, without burying my Exchequer " +
                                   "in awkward letters.\"", new[] { "GasAfter" });
        t.Choice("GasR2", "\"Pure theater, Beatrice. I was bluffing.\"", new[] { "GasR2b" });
        t.Line("GasR2b", Beatrice, "\"An awfully costly piece of theater. My Exchequer has spent the whole week answering pointed " +
                                   "letters over it.\"", new[] { "GasAfter" });
        t.Logic("GasAfter", outcome);

        t.Line("On", Beatrice, "\"And then there is your war. I cannot keep my refineries on Rizian gas and good intentions forever, Romus. Rumburg will need Wehzek oil for what's coming, and what's coming is not in Zille.\"",
            new[] { "OnMore", "OnLift" }, condition: And(Ongoing, RumburgEmbargo));
        t.Line("OnNoEmbargo", Beatrice, "\"And then there is your war. My ministers ask me every morning when it ends, Romus, and I have run out of clever answers. I don't enjoy running out of anything.\"",
            new[] { "OnMore" }, condition: And(Ongoing, $"not {RumburgEmbargo}"));
        t.Choice("OnMore", "\"Give me a few more months, Beatrice.\"", new[] { "OnMore2" });
        t.Line("OnMore2", Beatrice, "\"Every general in history has begged for a few more months. You have until spring, Romus. " +
                                    "Come the thaw, my ministers will make their own arrangements with Wraclawitz, and Smolak " +
                                    "never turns away a buyer.\"", new[] { "#592" });
        t.Choice("OnLift", "\"Lift the embargo, then. Rizia can fight without it.\"", new[] { "OnLift2" },
            condition: RumburgEmbargo,
            script: Set(VarEmbargoLifted, "true") +
                    $"if (Variable[\"{ZilleCampaign.VarStrength}\"] or 8) < 10 then Variable[\"{ZilleCampaign.VarStrength}\"] = (Variable[\"{ZilleCampaign.VarStrength}\"] or 8) + 1 end; " +
                    Add("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", 1));
        // after the war: the embargo is still on (Turn 3 export deal or the telephone embargo), and Beatrice asks for it back
        t.Logic("EmbargoGate", new[] { "PostEmbargo", "#592" });
        t.Line("PostEmbargo", Beatrice, "\"The shooting has stopped, Romus, yet my refineries are still starved of Wehzek oil. " +
                                        "Have we punished Smolak quite enough?\"",
            new[] { "PostLift", "PostKeep" }, condition: And(Over, RumburgEmbargo, $"{V(VarEmbargoLifted)} ~= true"));
        t.Choice("PostLift", "\"Lift it, Beatrice. Rizia can stand on its own.\"", new[] { "OnLift2" },
            script: Set(VarEmbargoLifted, "true") + Add("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", 1));
        t.Choice("PostKeep", "\"Not yet. Let Smolak choke on it a bit longer.\"", new[] { "PostKeep2" });
        t.Line("PostKeep2", Beatrice, "\"Spite is a dreadfully dear pastime. Take my word for it. Now, have a biscuit.\"", new[] { "#592" });
        t.Line("OnLift2", Beatrice, "\"Thank you, my dear. Almost a shame you spared me having to say it; I do so enjoy being " +
                                    "gracious.\"", new[] { "#592" });

        t.Line("LibHelped", Beatrice, "\"A bang-up job in Zille, my dear, with plenty of Rumburgian backing, and Smolak knows " +
                                      "down to the last favor who lent a hand. Naturally, there is a bill. Rumburg keeps a long " +
                                      "ledger.\"",
            new[] { "LibGold" }, condition: And(Lib, RumburgHelped));
        t.Line("LibAlone", Beatrice, "\"You retook Zille without once calling Thornbourgh, I see. Half of me admires the nerve, " +
                                     "and half takes offense. I shall indulge both.\"",
            new[] { "LibGold" }, condition: And(Lib, $"not {RumburgHelped}", $"not {BeatriceCalled}"));
        t.Line("LibRefused", Beatrice, "\"I offered you Rumburg's help on the telephone, and you turned down every bit of it. And then you took Zille without me. I'm told that's called independence.\"",
            new[] { "LibGold" }, condition: And(Lib, $"not {RumburgHelped}", BeatriceCalled));
        t.Logic("LibGold", new[] { "LibGoldR", "LibGoldM", "LibMenu" });
        // a debt only where Rumburg helped; otherwise a promise for next time (LibOurs keeps the menu from ever being empty)
        t.Logic("LibMenu", new[] { "LibPay", "LibNext", "LibOurs" });
        // what the King promised her in Thornbourgh about Zille's gold (EarlyT7Diplomacy)
        t.Line("LibGoldR", Beatrice, "\"Nor have I forgotten Rumburg's first refusal on the Auremina gold. My bankers have the " +
                                     "contract ready on my desk. In fact, they drafted it in Thornbourgh the very night you gave " +
                                     "your word.\"",
            new[] { "LibMenu" }, condition: $"{V(EarlyT7.VarZilleGold)} == \"rumburg\"");
        t.Line("LibGoldM", Beatrice, "\"Zille's gold goes to the highest bidder, as you reminded me in Thornbourgh. Fair enough. " +
                                     "Rumburg will outbid the room, and you may discover our coin carries a heavier price.\"",
            new[] { "LibMenu" }, condition: $"{V(EarlyT7.VarZilleGold)} == \"market\"");
        t.Choice("LibPay", "\"You'll have what Rizia owes, Beatrice.\"", new[] { "LibPay2" }, condition: RumburgHelped,
            script: Set(VarRumburgOwed, "true") + Add("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", 1));
        t.Choice("LibNext", "\"Next time the guns come out, Beatrice, Thornbourgh gets my first call.\"", new[] { "LibPay2" }, condition: $"not {RumburgHelped}",
            script: Add("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", 1));
        t.Line("LibPay2", Beatrice, "\"Mind you remember that when Sordland comes knocking. Believe me, it will.\"", new[] { "EmbargoGate" });
        t.Choice("LibOurs", "\"Rizian blood bought Zille back. Nobody else's.\"", new[] { "LibOurs2" }, script: Add("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", -1));
        t.Line("LibOurs2", Beatrice, "\"Spoken like a king who has never gone begging for his own oil. Let us see how long that " +
                                     "pride keeps you warm.\"", new[] { "EmbargoGate" });

        // how much of the province is Rizian: three of Auremina, Isor and Nanta still Wehzek (only the city held), two (half), or one
        foreach (int k in counts)
        {
            string share = k switch { 1 => "Most of a province", 2 => "Half a province", _ => "One city" };
            string road = k switch
            {
                1 => "So your army ran out of road one city short of the whole province",
                2 => "So your army ran out of road halfway to the sea",
                _ => "So your army took the city and ran out of road",
            };
            string tail = " Still, you pried more out of Smolak than he meant to yield.\"";
            t.Line("Part" + k, Beatrice, $"\"A ceasefire. How dreadfully Kyrutian. {share}, and a neat row of trenches.{tail}",
                new[] { "PartR1", "PartR2" }, condition: And(Part, WehzekCount(k), Ceasefire, $"not ({BorderTreaty})"));
            t.Line("PartBorder" + k, Beatrice, $"\"A tidy little treaty. How dreadfully Kyrutian. {share}, and a border nailed " +
                                               $"down in ink.{tail}",
                new[] { "PartR1", "PartR2" }, condition: And(Part, WehzekCount(k), BorderTreaty));
            t.Line("PartArmistice" + k, Beatrice, $"\"{road}, leaving a fresh trench line carved straight through Zille.{tail}",
                new[] { "PartR1", "PartR2" }, condition: And(Part, WehzekCount(k), $"not ({Ceasefire})", $"not ({BorderTreaty})"));
        }

        t.Choice("PartR1", "\"It's a beginning.\"", new[] { "PartR3" });
        t.Choice("PartR2", "\"We held every inch we could.\"", new[] { "PartR3" });
        t.Line("PartR3", Beatrice, "\"Hmph. Do drop me a line when you figure out whether to boast or apologize.\"", new[] { "EmbargoGate" });

        t.Line("LostHelped", Beatrice, "\"I stretched Rumburg's backing further than my ministers could stomach, and you lost " +
                                       "the city anyway. You will not be getting a second round of favors.\"",
            new[] { "LostR1", "LostR2" }, condition: And(Lost, RumburgHelped));
        t.Line("LostAlone", Beatrice, "\"You started a war without consulting me and lost it without a word. Imagine my delight " +
                                      "reading about both over the morning papers, Romus.\"",
            new[] { "LostR1", "LostR2" }, condition: And(Lost, $"not {RumburgHelped}", $"not {BeatriceCalled}"));
        // she did call during the war (SupplyBeatrice), and he took nothing
        t.Line("LostRefused", Beatrice, "\"I rang you myself with Rumburg's help on the line, and you waved away every scrap of " +
                                        "it, only to lose the city anyway. They do say independence is priceless.\"",
            new[] { "LostR1", "LostR2" }, condition: And(Lost, $"not {RumburgHelped}", BeatriceCalled));
        t.Choice("LostR1", "\"I deserved that.\"", new[] { "LostR1b" });
        t.Line("LostR1b", Beatrice, "\"Quite right. Have another cup.\"", new[] { "EmbargoGate" });
        t.Choice("LostR2", "\"It's not as though Rumburg broke open its arsenals for us.\"", new[] { "LostR2b" }, script: Add("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", -1));
        t.Line("LostR2b", Beatrice, "\"Rumburg never opens its arsenals wide for anyone, my dear. That is precisely why they are " +
                                    "still full.\"", new[] { "EmbargoGate" });

        // two wars at once
        Swap(t, Tea, "Wars189", 189, new[] { 191 }, Beatrice, new S(Ongoing: "\"How are your wars getting on, Romus? You collect " +
                                                                             "them like fine wines.\""),
            new[] { "#852" }, when: PalesWar);
        Swap(t, Tea, "WarsAfter", 189, new[] { 191 }, Beatrice, new S(
                Lib: "\"Zille barely cooled and already it's Pales. Quite the appetite for wars, Romus. How is this one going?\"",
                Part: "\"Half a war in Zille, and straight on to Pales. You never finish one dish before ordering another, Romus. " +
                      "How fares this one?\"",
                Lost: "\"I assumed Zille would cure your taste for gunpowder for a season or two. Clearly not. How is this one " +
                      "going?\""),
            new[] { "#852" }, when: PalesWar);

        // the flight home
        foreach ((string sfx, string state, string text) in new[]
                 {
                     ("On", Ongoing, "The General Staff had ordered the pilot well clear of the front, forcing us the long way " +
                                     "home over empty water. I pressed my forehead to the cold glass, knowing the guns were still " +
                                     "hammering somewhere to the north."),
                     ("Lib", Lib, "The harbor below still wore its war scars, yet our colors flew bright above the customs house. " +
                                  "Zille was home at last. Keeping it would be the harder fight."),
                     ("Lost", Lost, "We passed close enough for me to spot the Wehzek banner snapping over the lighthouse. Without " +
                                    "a word from me, the pilot banked us away."),
                 })
        {
            t.Line("Flight" + sfx, Narr, text, new[] { "#351" }, condition: state, hooks: Talk.From(625));
        }

        // divided: what lies beyond the line depends on which ports Wehlen kept
        string isor = Front.LHeld("Isor"), nanta = Front.LHeld("Nanta");
        foreach ((string sfx, string ports, string beyond) in new[]
                 {
                     ("Ports", $"not {isor} and not {nanta}", "North of it, the iron cranes of Isor and Nanta still swung under " +
                                                              "a Wehzek flag."),
                     ("Isor", $"not {isor} and {nanta}", "Beyond it, Isor's harbor cranes still swung under a Wehzek flag."),
                     ("Nanta", $"{isor} and not {nanta}", "Beyond it, Nanta's harbor cranes still swung under a Wehzek flag."),
                     ("Hills", $"{isor} and {nanta}", "Beyond it, a Wehzek flag still snapped above Auremina's mine heads."),
                 })
        {
            t.Line("FlightPartBorder" + sfx, Narr, $"From the window I traced the new border, a jagged seam of old trenches cutting " +
                                                   $"from the hills down to the sea. {beyond}",
                new[] { "#351" }, condition: LK.And(Part, BorderTreaty, ports), hooks: Talk.From(625));
            t.Line("FlightPart" + sfx, Narr, $"I looked down on the armistice line, a raw seam of trenches cutting from the hills " +
                                             $"all the way to the sea. {beyond}",
                new[] { "#351" }, condition: LK.And(Part, $"not ({BorderTreaty})", ports), hooks: Talk.From(625));
        }

        t.Register();
    }

    // ------------------------------------------------------------------ c440 the return speech, after a war

    private static void RegisterSpeech()
    {
        var t = new Talk(Speech, "ZilleWar.Late.Speech.");
        t.Line("Bedroom", Estela, "\"Those brutes turned my old bedroom into an artillery post. Naturally they did. You could " +
                                  "always see the whole harbor from that window.\"",
            new[] { "Spared", "#37" }, condition: War, hooks: Talk.From(161));
        // the King's promise at the Turn 6 cemetery to spare the old harbor quarter (EarlyT6)
        t.Line("Spared", Estela, "\"Still, the old quarter stands, and Grandmother's sanctuary on the hill right with it. I asked " +
                                 "the keeper myself. He swore the shells parted round it like water round a stone. You kept your " +
                                 "word, darling. Just don't let your generals hear I noticed.\"",
            new[] { "#37" }, condition: WarFlags.L(EarlyT6.VarSpareOldQuarter));
        Swap(t, Speech, "Streets", 72, new[] { 71 }, Narr, new S(Lib:
            "Festival crowds packed the avenues, shoulders brushing beneath timber scaffolding that still wrapped half the harbor " +
            "front. Between the freshly painted facades, a roofless tenement waited quietly for its turn."),
            new[] { "SignNamed", "SignFedo", "Sign" });
        // the King named the square at the victory parade (VictoryParade)
        string sq = $"Variable[\"{VictoryParade.VarSquare}\"]";
        string Named = $"{sq} == \"liberation\" or {sq} == \"romus\" or {sq} == \"fallen\"";
        string FedoSign = $"{WarFlags.L(CityEvents.Flag("Zille_BannerRaised"))} or {sq} == \"fedo\"";
        t.Line("SignNamed", Narr, "I stopped at the corner of the square beneath the new sign the city's painters had hung the " +
                                  "night of our victory parade. The paint was hardly dry, yet someone had already set flowers " +
                                  "below it.",
            new[] { "MotherNamed" }, condition: Named);
        // vanilla 79 ("before we tackle the task of renaming squares") assumes no renaming yet: the parade already did it
        t.Line("MotherNamed", Estela, "\"Your parade gave the square its name, darling. Give Zille time to wear it in before someone " +
                                      "gets clever and drags the old one back.\"", new[] { "#83", "NamedKeep", "#80" });
        t.Choice("NamedKeep", "\"It stays as it is. Zille has watched enough men tear down its street signs.\"", new[] { "#87" });
        t.Line("SignFedo", Narr, "At the square's corner, screwed a touch crooked where our troops had put it back in the war's " +
                                 "opening days, hung the old enamel sign: Fedo Square. Someone had laid flowers beneath it.",
            new[] { "MotherFedo" }, condition: FedoSign);
        t.Line("MotherFedo", Estela, "\"Fedo Square. Oh, darling, Papa would have cried to see it. Not once did he let that other " +
                                     "name cross his lips, not even to the Wehzek governor's face.\"", new[] { "#256" });
        t.Line("Sign", Narr, "Our troops had pulled down the Smolak Square sign the very week they entered the city. In its place " +
                             "hung a plain, blank board, waiting for a hand to name it.", new[] { "Mother" },
            condition: $"not ({Named}) and not ({FedoSign})");
        t.Line("Mother", Estela, "\"Not a soul dared name it without your say-so, darling. Make it official before some fool tries " +
                                 "to nail the old sign back up.\"", new[] { "#83", "Leave", "#79", "#80" });
        t.Choice("Leave", "\"Leave the board blank. The people of Zille earned the right to name their own square.\"", new[] { "Leave2" });
        t.Line("Leave2", Estela, "\"How terribly democratic, darling. They'll call it Fedo Square regardless. Every soul here " +
                                 "always did.\"", new[] { "#256" });
        t.Line("Plaque", Narr, "Beside the memorial to the Friendship Day bombing victims stood a second plaque, raised overnight. " +
                               "Down its face ran the names of the regiments that had fought from the river to the sea.",
            new[] { "#315" }, condition: Lib, hooks: Talk.From(75));

        // the King already decided who governs Zille (Turn 7): the speech can only announce that decision
        string brenas = "Variable[\"ZilleWar.E7_ZilleAdmin\"] == \"brenas\"";
        string imperii = "Variable[\"ZilleWar.E7_ZilleAdmin\"] == \"imperii\"";
        foreach (int id in new[] { 195, 196, 201, 208, 209, 211 })
        {
            Vanilla.Require(Speech, id, $"not ({War} and {imperii})");
        }

        foreach (int id in new[] { 197, 198, 199, 200, 210, 212 })
        {
            Vanilla.Require(Speech, id, $"not ({War} and {brenas})");
        }

        // ownership was already set at the liberation: keep one ownership flag and one authority value
        Vanilla.AppendScript(Speech, 213, $"if {War} then Variable[\"RiziaDLC.ZilleOwnership_RiziaImperii\"] = false; Variable[\"RiziaDLC.Authority_Modifier_TerritorialReclaimation\"] = 1 end");
        Vanilla.AppendScript(Speech, 214, $"if {War} then Variable[\"RiziaDLC.ZilleOwnership_Brenas\"] = false; Variable[\"RiziaDLC.Authority_Modifier_TerritorialReclaimation\"] = 2 end");
        t.Register();
    }

    // ------------------------------------------------------------------ c436 Morella and Derdia

    private static void RegisterMediation()
    {
        var t = new Talk(Mediation, "ZilleWar.Late.Mediation.");
        Swap(t, Mediation, "Delicate", 166, new[] { 165 }, R, new S(
            Ongoing: "\"My kingdom is at war with Wehlen. I am not throwing open our sanctuaries to fresh crowds while Wehzek " +
                     "agents are slipping across the border.\"",
            Lib: "\"We only just buried our dead from Wehlen. I won't go courting new trouble.\"",
            Part: "\"Our line against Wehlen in Zille hangs by a thread. I can't afford a second fire.\"",
            Lost: "\"We just lost a war to Wehlen. I'm in no mood to invite another crisis.\""), new[] { "#161" });
        t.Register();
    }

    // ------------------------------------------------------------------ the Turn 9 call from Smolak (replaces c434)

    private static void RegisterCall()
    {
        var t = new Talk(CallConv, "ZilleWar.Late.Smolak9.");
        t.Logic("Start", new[] { "Phone" }, hooks: Talk.AtStart(CallConv), script: "PlayLoopedMusic(\"R_Negotiations\",\"R_Negotiations_Loop\");");
        t.Line("Phone", Narr, "I stood out on the balcony of Palas Toras, watching the sun dip below the port of Monqiz, when " +
                              "an aide stepped out with the blue telephone and a grimace. President Smolak was on the line. Personal, " +
                              "he said.",
            new[] { "Hello" }, script: "AddConversant(\"Wiktor Smolak (R)\"); PlaySoundEffect(\"PhonePickUp\");");
        t.Line("Hello", Smolak, "\"Your Majesty! I do hope I'm not interrupting. Is that the sea behind you? How charming. All " +
                                "I have for company here is my cabinet.\"", new[] { "Pipe" });
        // a divided Zille, one set of Wehzek cities at a time: what each side keeps, in Smolak's words
        var divided = Front.Subsets("Auremina", "Isor", "Nanta").Select(w =>
        {
            var ports = new[] { "Isor", "Nanta" };
            var ours = new List<string> { "your city" };
            var theirs = new List<string>();
            if (w.Contains("Auremina"))
            {
                theirs.Add("my hills");
            }
            else
            {
                ours.Add("your gold hills");
            }

            var lostPorts = ports.Where(w.Contains).ToList();
            var keptPorts = ports.Where(p => !w.Contains(p)).ToList();
            ours.Add(keptPorts.Count == 2 ? "both harbors" : keptPorts.Count == 1 ? keptPorts[0] : null);
            theirs.Add(lostPorts.Count == 2 ? "my two harbors" : lostPorts.Count == 1 ? lostPorts[0] : null);
            return (id: string.Concat(w), cond: Front.LWehzekExactly(w),
                ours: Front.Join(ours.Where(x => x != null)), theirs: Front.Join(theirs.Where(x => x != null)));
        }).ToList();

        string[] outcomes = new[] { "TreatyLost", "TreatyTerms", "TreatyPart" }.Concat(divided.Select(d => "TreatyAccord" + d.id))
            .Concat(new[] { "Lost1", "Lib1T", "Lib1" }).Concat(divided.Select(d => "Part1" + d.id)).ToArray();
        t.Line("Pipe", Narr, "A long, wet bubble hissed through the receiver. His khisha pipe, I told myself. I hoped.",
            new[] { "OnRefusedBefore", "On1", "On1b", "ThreatGas", "ThreatMissiles" }.Concat(outcomes).ToArray());
        // the treaty table (ZilleTreaty): the King threatened Wraclawitz itself, and Smolak said he would remember it
        t.Line("ThreatGas", Smolak, "\"First things first, Your Majesty. I haven't slept right since we signed that treaty. My " +
                                    "wives keep asking if you'd truly have gassed Wraclawitz. I look them in the eye and say yes.\"",
            outcomes, condition: And(Over, ThreatGas));
        t.Line("ThreatMissiles", Smolak, "\"One small confession first, Your Majesty. I made my generals measure how far Azmal's " +
                                         "missiles reach from your border. Turns out you had your math right. I've moved my bed " +
                                         "down to the cellar.\"",
            outcomes, condition: And(Over, ThreatMissiles));
        // the Zille treaty (ZilleTreaty, the turn after the war) already settled what these calls used to offer
        string signed = $"{V(ZilleTreaty.VarKind)} == ";
        t.Line("TreatyLost", Smolak, "\"I rang to try out magnanimity, my new hobby. The ink on our treaty is barely dry and you " +
                                     "haven't broken it yet. In Wraclawitz, people are calling it a miracle.\"",
            new[] { "TreatyLost2" }, condition: And(Lost, $"{signed}\"recognized\""));
        t.Line("TreatyLost2", Smolak, "\"Oh, I don't want a thing. That's the real luxury of winning. Sleep well, Your Majesty. " +
                                      "Give my love to the house in Zille. Ah, wait.\"", new[] { "Bye" });
        t.Line("TreatyTerms", Smolak, "\"Call this a gesture of goodwill, Your Majesty. You signed in Wraclawitz yet clung to " +
                                      "your claim on Zille when I asked for it. Hang on to it, truly. It keeps my cabinet laughing.\"",
            new[] { "Bye" }, condition: And(Lost, $"{signed}\"terms\""));
        foreach (var d in divided)
        {
            t.Line("TreatyAccord" + d.id, Smolak, $"\"Your reservation on Zille is neatly filed away, Your Majesty. I'll just hang " +
                                                  $"on to {d.theirs} and watch your claim expire.\"",
                new[] { "Bye" }, condition: And(Part, d.cond, $"{signed}\"accord\""));
        }
        t.Line("TreatyPart", Smolak, "\"Ink's barely dry on our new border, Your Majesty, and my customs boys already impounded " +
                                     "a goat. A Rizian goat, no less. I had to ring for instructions.\"",
            new[] { "TreatyPart2" }, condition: And(Part, $"{signed}\"border\""));
        t.Line("TreatyPart2", Smolak, "\"Relax, I'm teasing. Really, I just wanted to hear if you regret the bargain. No need " +
                                      "to answer. Nobody ever admits it.\"", new[] { "Bye" });
        // the ceasefire he offered during the war (SupplyVoices) and was refused
        t.Line("OnRefusedBefore", Smolak, "\"You've spat on every single offer I sent your way, Your Majesty. I stood before a " +
                                          "packed square in Wraclawitz and told them you preferred funerals to sense, yet here " +
                                          "I am ringing you again. Look what this miserable war has done to my pride.\"",
            new[] { "On1", "On1b" }, condition: And(Ongoing, $"{V(SupplyWar.VarSmolakAnswer)} == \"refused\""));

        // ongoing
        t.Line("On1", Smolak, "\"Your little brawl in Pales, my little brawl in Zille. Hardly seems neighborly that you get two " +
                              "wars while I'm stuck with just one. Then again, we could shut one of them down tonight.\"",
            new[] { "OnHub" }, condition: And(Ongoing, PalesWar));
        t.Line("On1b", Smolak, "\"Months now we've been burying each other's boys over a gulf and a handful of hills. I'm worn " +
                               "thin, and you sound no better. Let's shut it down tonight.\"",
            new[] { "OnHub" }, condition: And(Ongoing, $"not ({PalesWar})"));
        t.Logic("OnHub", new[] { "OnYes", "OnNo", "OnLespia" });
        t.Choice("OnYes", "\"A ceasefire where the lines stand tonight. Have your generals call mine.\"", new[] { "OnYes2" }, script: Set(WarFlow.VarCeasefire, "true"));
        t.Line("OnYes2", Smolak, "\"There now! Two sensible men and one telephone line. The Alliance ought to put us on payroll.\"", new[] { "Bye" });
        t.Choice("OnNo", "\"I won't cut deals with the butcher who shelled Rizian children.\"", new[] { "OnNo2", "OnNo3" },
            script: $"if {PalesWar} then " + Add("RiziaDLC.War_Pales_Resistance", 1) + " end; ");
        t.Line("OnNo2", Smolak, "\"Well, don't act shocked if a few bored Wehzek volunteers turn up in Pales. You know how restless " +
                                "young men get once spring hits.\"", new[] { "Bye" }, condition: PalesWar);
        t.Line("OnNo3", Smolak, "\"More mud it is, then, and more condolence letters to mothers. Yours and mine.\"", new[] { "Bye" }, condition: $"not ({PalesWar})");
        t.Choice("OnLespia", "\"My friends in the Lespian navy say hello.\"", new[] { "OnLespia2" },
            condition: "(Variable[\"ZilleWar.Lever_Lespia\"] or 0) > 0 and Variable[\"ZilleWar.Lespia_Withdrawn\"] ~= true");
        t.Line("OnLespia2", Smolak, "\"Ha! Alvarez, naturally. Did he mention he sells me fuel on the side? Ask your friend who " +
                                    "keeps my convoys topped up. Sweet dreams, Your Majesty.\"", new[] { "Bye" });

        // lost
        t.Line("Lost1", Smolak, "\"Tonight I'm feeling generous, Your Majesty. Let's drop the royal theater: I won, you lost, " +
                                "and it's high time we both acted like adults about it.\"", new[] { "Lost2" },
            condition: And(Lost, $"{V(ZilleTreaty.VarSigned)} ~= true"));
        t.Line("Lost2", Smolak, "\"Recognize Wehzek Zille, properly and in ink. Think of your father's old lease, only this time " +
                                "nobody's putting an expiry date on it. Do that, and Wehlen unfreezes every Rizian account we " +
                                "seized in Zille. Six billion guilders, Your Majesty. I made them count it twice myself.\"",
            new[] { "LostYes", "LostNo" });
        // House Sazon's anger is a row keyed on VarRecognized (WorldModifiers): House standing is rebuilt at every fragment
        t.Choice("LostYes", "\"Send the papers. My treasury needs the guilders more than my pride needs a fight.\"", new[] { "LostYes2" }, cost: "+2 Budget",
            script: Set(VarRecognized, "true") + Add("RiziaDLC.Resources_Budget", 2) + Add("RiziaDLC.Country_PublicOpinion", -1));
        t.Line("LostYes2", Smolak, "\"Splendid! The history books will call it statesmanship. Your mother will probably have a " +
                                   "fruitier word for it.\"", new[] { "Bye" });
        t.Choice("LostNo", "\"Save the ink. Rizia will never sign Zille away.\"", new[] { "LostNo2", "LostNo3" });
        t.Line("LostNo2", Smolak, "\"Have fun in Pales, then. My boys will line the riverbank with popcorn to watch the show.\"", new[] { "Bye" }, condition: PalesWar);
        t.Line("LostNo3", Smolak, "\"No rush, we'll chat again next year. Patience is my finest virtue. Wehlen has held Zille " +
                                  "for twenty-five years, and I can sit tight for twenty-five more.\"", new[] { "Bye" }, condition: $"not ({PalesWar})");

        // liberated
        t.Line("Lib1T", Smolak, "\"I signed your treaty down to the last comma, Your Majesty. Wehlen hands back Zille, fair and " +
                                "square. Funny thing, though: it never mentions what the Wehzeks in Nanta think of their new king, " +
                                "and I always keep an ear out for my countrymen.\"",
            new[] { "RF_Regime" }, condition: And(Lib, $"{V(ZilleTreaty.VarSigned)} == true"));
        t.Line("Lib1", Smolak, "\"I lose a province, you inherit a migraine. Every Wehzek living in Nanta is a quiet vote against " +
                               "your crown, Your Majesty, and nobody counts votes better than I do.\"",
            new[] { "RF_Regime" }, condition: And(Lib, $"{V(ZilleTreaty.VarSigned)} ~= true"));
        t.Line("Lib2", Smolak, "\"What a pity if those poor folks thought their motherland had forgotten them. Mostly a pity for " +
                               "you, of course.\"", new[] { "LibDeal", "RF_LibTrust", "RF_LibTrustA", "RF_LibEase", "LibThreat", "LibHang" });
        t.Choice("LibDeal", "\"Your agents stay out of Nanta, and the last of your prisoners walk free.\"", new[] { "LibDeal2" },
            condition: $"{V(LateT8.VarPrisoners)} == \"held\"",
            script: Set(VarNanta, "\"deal\"") + Set(LateT8.VarPrisoners, "\"released\""));
        t.Line("LibDeal2", Smolak, "\"Deal. Nanta will turn quiet as a chapel for you. Almost eerily quiet. That's what peace " +
                                   "sounds like, isn't it?\"", new[] { "Bye" });
        t.Choice("LibThreat", "\"Lay one finger on Nanta, and you'll hear Rizian guns rolling up to the strait.\"", new[] { "LibThreat2" }, script: Set(VarNanta, "\"threat\""));
        t.Line("LibThreat2", Smolak, "\"Such a temper! You won the war, Your Majesty. Smile a little.\"", new[] { "Bye" });
        t.Choice("LibHang", "Hang up.", new[] { "LibHang2" });
        t.Line("LibHang2", Narr, "Smolak was still talking when I dropped the receiver back into the aide's hands.", new[] { "End" });

        // divided
        foreach (var d in divided)
        {
            t.Line("Part1" + d.id, Smolak, $"\"Why not turn this trench line into a proper border? You hold {d.ours}, I hold {d.theirs}, " +
                                           $"and a century from now our grandchildren can bicker over it at the Alliance.\"",
                new[] { "PartYes", "PartNo" }, condition: And(Part, d.cond, $"{signed}nil or {V(ZilleTreaty.VarKind)} == \"none\""));
        }

        // House Sazon's anger is a row keyed on VarLinePermanent (WorldModifiers)
        t.Choice("PartYes", "\"Fine. Turn the line into a border and let the Alliance map it out.\"", new[] { "PartYes2" },
            script: Set(VarLinePermanent, "true"));
        t.Line("PartYes2", Smolak, "\"Marvelous! I'll commission a border sign right away. Something tasteful, in both languages.\"", new[] { "Bye" });
        t.Choice("PartNo", "\"Zille is one province, Smolak. A ditch of trenches won't carve it in half.\"", new[] { "PartNo2" });
        t.Line("PartNo2", Smolak, "\"Oh, it changes things a bit, Your Majesty. Go ask the folks living beside it.\"", new[] { "Bye" });

        t.Line("Bye", Narr, "The receiver clicked dead against my ear. Below in the port, someone let off fireworks for a wedding.", new[] { "End" });
        t.End();
        t.Register();
    }
}
