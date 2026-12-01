using HarmonyLib;
using Il2Cpp;
using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.Talk;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// The second road to war. The King did not declare war from the podium at the Turn 4 Alliance session, whatever he answered
/// Smolak there. The scene opens on that answer: after accusing Wehlen (or holding back at the podium) his words are taken as a
/// threat to make good; after offering Smolak understanding, a private dialogue or the benefit of the doubt, war now would be a
/// reversal in front of the world, and the advisors say so (and the speech opens by explaining it). Back at Palas Rezna that evening he
/// talks it through with Laurento, Lucita and Hugo (<see cref="DecisionConv"/>): keep to the talks (vanilla goes on, nothing is
/// changed) or prepare a declaration. If he prepares one, the next scene is his address from the palace balcony
/// (<see cref="SpeechConv"/>), modelled on vanilla's Pales war speech (Rizia/Turn 6/A_PalaceBalconySpeech c372, with its Intro
/// Section c373 and Outro c374): Hugo's words in the sitting room, who stands beside him, the crowd, a hub of topics from his
/// notes grounded in this game (Smolak's protocol, the Friendship Day bombing and what the King did about it, his father and
/// the lease, the people of Zille, friends abroad), the noble houses, the armed forces and the people, an impact counter
/// (<see cref="VarImpact"/>, like Turn06_WarSpeech_Impact) and the declaration itself, which runs exactly the AN declaration's
/// script (<see cref="AnDeclaration.DeclarationScript"/>) with <see cref="AnDeclaration.VarDeclaredHow"/> = "speech".
/// Turn 4 (game flow): step 6 is the AN session with two decisions, step 7 the winery, 8 the Sordland offer, 9 the bonds. Both
/// scenes are added in step 6 right after the AN session, from a prefix on the step evaluation
/// (<see cref="Patch_DeclarationScenesBeforeStepEvaluation"/>), so step 6 stays open for them and they play before the winery;
/// the war starts on Turn 4 exactly as it does from the podium. The step evaluation after the speech offers the Turn 4 War
/// Council (WarCouncil.OfferCouncil), which waits for anything still pending (their fragment names carry the Scheduler's tier 0
/// prefix "ZilleWar.Pre_EarlyCouncil_").
/// </summary>
internal static class DeclarationSpeech
{
    public const string DecisionConv = "ZilleWar/Early/RoadToWar";
    public const string SpeechConv = "ZilleWar/Early/BalconyDeclaration";
    private const string DecisionFragment = "ZilleWar.Pre_EarlyCouncil_T4_RoadToWar";
    private const string SpeechFragment = "ZilleWar.Pre_EarlyCouncil_T4_BalconySpeech";

    private const string AnFragment = "Turn04_FPnT_ANSouthMerkopa";
    private const string WineryFragment = "Turn04_P_PabelLucitaRomance";

    /// <summary>"war" | "peace": what the King decided after Konstantium (nil if the scene never played).</summary>
    public const string VarRoad = "ZilleWar.T4_RoadToWar";
    /// <summary>The impact of the balcony speech (vanilla's Turn06_WarSpeech_Impact for this one).</summary>
    public const string VarImpact = "ZilleWar.T4_WarSpeech_Impact";
    /// <summary>Who stood beside the King on the balcony: "family" | "hugo" | "vina" | "alone".</summary>
    public const string VarBeside = "ZilleWar.T4_WarSpeech_Beside";
    /// <summary>How the King declared it at the end of the speech: "heavy" | "talks" | "father".</summary>
    public const string VarDeclaredLine = "ZilleWar.T4_WarSpeech_Declaration";

    private const string VarDecisionOffered = "ZilleWar.T4_RoadToWar_Offered";
    private const string VarSpeechOffered = "ZilleWar.T4_WarSpeech_Offered";

    // per-scene hub bookkeeping (reset when the scene starts)
    private const string AskWin = "ZilleWar.T4_Road_AskedWin";
    private const string AskWorld = "ZilleWar.T4_Road_AskedWorld";
    private const string AskWait = "ZilleWar.T4_Road_AskedWait";
    private const string Topics = "ZilleWar.T4_WarSpeech_Topics";
    private const string Addresses = "ZilleWar.T4_WarSpeech_Addresses";
    private const string TalkedProtocol = "ZilleWar.T4_WarSpeech_TalkedProtocol";
    private const string TalkedBombing = "ZilleWar.T4_WarSpeech_TalkedBombing";
    private const string TalkedFather = "ZilleWar.T4_WarSpeech_TalkedFather";
    private const string TalkedZille = "ZilleWar.T4_WarSpeech_TalkedZille";
    private const string TalkedFriends = "ZilleWar.T4_WarSpeech_TalkedFriends";
    private const string AddressedHouses = "ZilleWar.T4_WarSpeech_AddressedHouses";
    private const string AddressedArmy = "ZilleWar.T4_WarSpeech_AddressedArmy";
    private const string AddressedPeople = "ZilleWar.T4_WarSpeech_AddressedPeople";
    /// <summary>The line just spoken landed (raised the impact): the crowd answers that line, not only the running total.</summary>
    private const string Struck = "ZilleWar.T4_WarSpeech_Struck";

    private const string Hugo = "Hugo Toras";
    private const string Vina = "Vina Toras";
    private const string Estela = "Estela Toras";
    private const string Lucita = "Lucita Azaro";
    private const string Laurento = "Laurento Esquibel";

    // ---- game state the scenes read
    private const string LucitaHere = "Variable[\"RiziaDLC.Council_Security_Lucita\"] ~= false and Variable[\"RiziaDLC.Lucita_Arrested\"] ~= true " +
                                      "and Variable[\"RiziaDLC.Lucita_Executed\"] ~= true";
    // How the King answered Smolak at the AN (AnDiagnostics.VarReply, vanilla's [427]/[428] flags). Hard: he accused Wehlen or
    // ended on vanilla's aggressive note. Soft: he offered understanding, a private dialogue or the benefit of the doubt, or ended
    // on vanilla's appeasing note, and never turned on Wehlen. Anything else (praise for Alvarez, no reply recorded) is neither.
    private static readonly string Reply = $"Variable[\"{AnDiagnostics.VarReply}\"]";
    private static readonly string Hard =
        $"{Reply} == \"accused\" or {Reply} == \"heldback\" or Variable[\"RiziaDLC.Diplomacy_Wehlen_ANSpeech_Aggression\"] == true";
    /// <summary>Lua: at the AN the King offered Smolak patience and never turned on him (see <see cref="OfferedPatience"/>).</summary>
    public static string LuaOfferedPatience => Soft;
    private static readonly string Soft =
        $"({Reply} == \"understood\" or {Reply} == \"private\" or {Reply} == \"benefit\" or " +
        $"Variable[\"RiziaDLC.Diplomacy_Wehlen_ANSpeech_Appeasement\"] == true) and not ({Hard})";
    private const string StrongArmy = "Variable[\"RiziaDLC.Situation_Diplomacy_PowerProjection_Strong\"] == true or " +
                                      "Variable[\"RiziaDLC.Situation_Diplomacy_PowerProjection_Overwhelming\"] == true";
    private const string LespiaSpoke = "Variable[\"RiziaDLC.Diplomacy_Lespia_WehlenHelp\"] == true";
    private const string Scapegoats = "Variable[\"RiziaDLC.Diplomacy_Wehlen_Scapegoats\"] == true";
    private const string Apology = "Variable[\"RiziaDLC.Decision_Turn03_ZilleBombApology\"] == true";
    private const string Cooperated = "Variable[\"RiziaDLC.Decision_Turn04_WehlenInvestigation_Cooperate\"] == true";
    private const string DefendedSO = "Variable[\"RiziaDLC.Decision_Turn03_ZilleIncidentResponse_DefendSO\"] == true";
    private const string AtaActive = "Variable[\"RiziaDLC.Situation_Diplomacy_Zille_ATAActive\"] == true";
    private const string Religious = "Variable[\"RiziaDLC.Prologue_Religious\"] == true";
    private static string Friends => $"({LespiaSpoke}) or ({SupplyWar.LuaOilCut}) or ({SupplyWar.LuaOilHalved})";

    public static void Register()
    {
        foreach (string v in new[]
                 {
                     VarRoad, VarImpact, VarBeside, VarDeclaredLine, VarDecisionOffered, VarSpeechOffered, AskWin, AskWorld, AskWait, Topics,
                     Addresses, TalkedProtocol, TalkedBombing, TalkedFather, TalkedZille, TalkedFriends, AddressedHouses, AddressedArmy,
                     AddressedPeople, Struck,
                 })
        {
            Variables.Register(v);
        }

        ConversationRegistry.RegisterConversation(DecisionConv);
        ConversationRegistry.RegisterConversation(SpeechConv);
        RegisterDecision();
        RegisterSpeech();
    }

    // ------------------------------------------------------------------ scheduling

    /// <summary>
    /// Each step evaluation (from <see cref="EarlyT4.OnStep"/>): on Turn 4, once the AN session is over and no war was declared
    /// there, offer the decision; once the King has chosen war, offer the speech. Both go into the current step, so the
    /// declaration happens on Turn 4 and the War Council follows it on Turn 4, as after the podium.
    /// </summary>
    public static void OnStep()
    {
        if (!GameState.IsCurrentStoryPack(SuzerainStoryPackInfo.Rizia) || GameState.CurrentTurnNum != 4 ||
            Variables.GetBool(AnDeclaration.VarDeclared))
        {
            return;
        }

        bool anOver = Vanilla.Done(AnFragment) || Variables.GetBool("RiziaDLC.Situation_Diplomacy_AN_ThreatMitigationProtocol");
        if (!anOver)
        {
            return;
        }

        if (!Variables.GetBool(VarDecisionOffered))
        {
            // The scene belongs between Konstantium and the evening at the winery; an older save already past it never sees it.
            if (Vanilla.Done(WineryFragment))
            {
                return;
            }

            if (Offer(DecisionFragment, DecisionConv, "After Konstantium", "Personal Office, Palas Rezna",
                    ConversationData.ConversationType.SecurityAndOrder))
            {
                Variables.Set(VarDecisionOffered, true);
                Core.Log.Msg($"Turn 4: no war was declared at the AN (reply '{Variables.GetString(AnDiagnostics.VarReply)}'); the decision after Konstantium is offered.");
            }

            return;
        }

        if (Variables.GetString(VarRoad) == "war" && !Variables.GetBool(VarSpeechOffered) &&
            Offer(SpeechFragment, SpeechConv, "Address from the Balcony", "Balcony of Palas Rezna, Porte Drazon",
                ConversationData.ConversationType.Administration))
        {
            Variables.Set(VarSpeechOffered, true);
            Core.Log.Msg("Turn 4: the King chose war after Konstantium; the balcony speech is offered.");
        }
    }

    /// <summary>C# twin of the Soft condition: at the AN the King offered Smolak patience (understanding, a private dialogue,
    /// the benefit of the doubt, or vanilla's appeasing ending) and never turned on him.</summary>
    public static bool OfferedPatience()
    {
        string reply = Variables.GetString(AnDiagnostics.VarReply);
        bool hard = reply is "accused" or "heldback" || Variables.GetBool("RiziaDLC.Diplomacy_Wehlen_ANSpeech_Aggression");
        return !hard && (reply is "understood" or "private" or "benefit" || Variables.GetBool("RiziaDLC.Diplomacy_Wehlen_ANSpeech_Appeasement"));
    }

    private static bool Offer(string fragment, string conv, string title, string description, ConversationData.ConversationType type)
    {
        if (GameState.StoryFragmentExistsInCurrentStep(fragment))
        {
            return true;
        }

        try
        {
            GameState.AddCustomConversation(conv);
            return GameState.AddCustomStoryFragment(new CustomConversationFragment(fragment, SuzerainStoryPackInfo.Rizia,
                SuzerainTokenName.RiziaCityPorteDrazon, title, description, type, conv));
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Adding '{fragment}' failed: {ex}");
            return false;
        }
    }

    // ------------------------------------------------------------------ the evening after Konstantium

    private static void RegisterDecision()
    {
        var t = new Talk(DecisionConv, "ZilleWar.E4.Road.");
        t.Logic("Start", new[] { "Open" }, hooks: AtStart(DecisionConv),
            script: "SetRichPresence(\"Deciding on war\",\"Palace Rezna\",\"Porte Drazon\"); " +
                    "PlayLoopedMusic(\"R_Uncertainty\",\"R_Uncertainty_Loop\"); " +
                    Set(AskWin, "false") + Set(AskWorld, "false") + Set(AskWait, "false"));
        t.Line("Open", Narrator,
            "That evening, back at Palas Rezna, I drew a few of my closest advisors into the study. Out in the city, Smolak's " +
            "voice was still rattling off every wireless.", new[] { "Protocol" });
        t.Line("Protocol", Laurento,
            "\"As the protocol reads, Zille remains Wehzek until the Alliance agrees the threat is gone. Naturally, President " +
            "Smolak gets to define the threat. Months, Your Majesty, or years. As long as it suits him.\"", new[] { "Meant", "Patience", "Lucita", "LucitaSoft", "Hugo" },
            conversant: true);
        t.Line("Meant", Laurento,
            "\"And after what you said on that floor, every envoy in Konstantium has his pen poised, waiting to see if you meant " +
            "a word of it.\"",
            new[] { "Lucita", "Hugo" }, condition: Hard);
        t.Line("Patience", Laurento,
            "\"Forgive me, Your Majesty, but this morning you stood before the entire Alliance and offered President Smolak patience. " +
            "If our troops move now, every delegation in Konstantium will say you smiled for the chamber while loading the guns.\"",
            new[] { "LucitaSoft", "Hugo" }, condition: Soft);
        t.Line("Lucita", Lucita,
            "\"Then stop waiting, Your Majesty. Wehlen's garrison in Zille has the entire Strait of Kreleck between it and any " +
            "relief. Say the word, and our army is on the border within the week.\"", new[] { "Hugo" }, conversant: true,
            condition: $"({LucitaHere}) and not ({Soft})");
        t.Line("LucitaSoft", Lucita,
            "\"Patience was a useful mask to wear in Konstantium, Your Majesty. There is no law saying you must keep it on at " +
            "home. Wehlen's garrison in Zille still has the entire Strait of Kreleck between it and its reinforcements.\"", new[] { "Hugo" }, conversant: true,
            condition: $"({LucitaHere}) and ({Soft})");
        t.Line("Hugo", Hugo,
            "\"Your father lent Zille away with the scratch of a pen, Romus. Fetching it back will cost us far heavier coin than " +
            "ink.\"",
            new[] { "Hugo2" }, conversant: true);
        t.Line("Hugo2", Hugo,
            "\"If it is to be war, then let it be done properly. Your people should hear it from you. Not from a newsreader, and not " +
            "from Konstantium.\"", new[] { "HugoSoft", "Menu" });
        t.Line("HugoSoft", Hugo,
            "\"Remember, they heard you promise patience. If you mean to break that word now, give them the reason yourself. Smolak " +
            "will be only too happy to supply his own.\"", new[] { "Menu" }, condition: Soft);

        t.Logic("Menu", new[] { "QWin", "QWorld", "QWait", "War", "Peace" });
        t.Choice("QWin", "\"Lucita, can we win this?\"", new[] { "WinStrong", "WinWeak" },
            condition: $"{V(AskWin)} ~= true and ({LucitaHere})", script: Set(AskWin, "true"));
        t.Line("WinStrong", Lucita,
            "\"Wehlen fields fewer men than we do, and half their strength is pinned watching Rumburg. Taking Zille is the easy " +
            "half. Keeping it will test us.\"",
            new[] { "Menu" }, condition: StrongArmy);
        t.Line("WinWeak", Lucita,
            "\"I won't sugarcoat it. Our army is a shadow of what it was in your father's day. Even so, the garrison in Zille " +
            "is stranded, and they know it.\"",
            new[] { "Menu" }, condition: $"not ({StrongArmy})");
        t.Choice("QWorld", "\"How will the world take it, Laurento?\"", new[] { "World", "WorldLespia" },
            condition: $"{V(AskWorld)} ~= true", script: Set(AskWorld, "true"));
        t.Line("WorldLespia", Laurento,
            "\"Alvarez called Wehlen's hold on Zille an occupation in front of the whole Alliance. That gives us cover, right " +
            "up until the afternoon it stops suiting him. Hegel will stand up for Smolak in every hall in Konstantium and demand " +
            "sanctions, of course, and he will make whatever trouble he can besides. And Smolak will run to every " +
            "microphone he can find saying he warned them about Rizia.\"", new[] { "Menu" }, condition: LespiaSpoke);
        t.Line("World", Laurento,
            "\"Hegel will take Smolak's side and demand sanctions before the ink dries, and he will make whatever trouble he can " +
            "besides. Lespia will sit on the fence and tally what our friendship " +
            "is worth. As for Smolak, he will tell every capital that listens he warned them about us.\"", new[] { "Menu" }, condition: $"not ({LespiaSpoke})");
        t.Choice("QWait", "\"Suppose we wait?\"", new[] { "Wait" }, condition: $"{V(AskWait)} ~= true", script: Set(AskWait, "true"));
        t.Line("Wait", Laurento,
            "\"Smolak still has to sit across from us. There is a treaty to be wrung out of him, and if he stalls, we can press " +
            "the Alliance to grant Zille a vote. It is tedious, Your Majesty, and slow. Still, nobody buries a son for it.\"", new[] { "Menu" });

        t.Choice("War", "\"Draft the declaration of war. Tomorrow morning, I step onto the balcony and tell the country myself.\"", new[] { "War2" },
            script: Set(VarRoad, "\"war\""));
        t.Line("War2", Hugo,
            "\"Leave the gardens and the Golden Guard to me. If Rizia marches, it hears the call from its King.\"", new[] { "War3" });
        t.Line("War3", Laurento,
            "\"I will send word to the embassies tonight, Your Majesty. Common courtesy says they should hear of a war an hour " +
            "ahead of the radio.\"",
            new[] { "War4" });
        t.Line("War4", Narrator,
            "Once the door shut behind them, I stared at a blank sheet of paper, ink drying on my nib, long before I wrote the " +
            "first word.", new[] { "End" });

        t.Choice("Peace", "\"No. We return to the bargaining table. I mean to bring Zille home without a war.\"", new[] { "Peace2" },
            script: Set(VarRoad, "\"peace\""));
        t.Line("Peace2", Laurento,
            "\"You have my gratitude, Your Majesty. When Smolak sits across from us next month, I will see he brings more to the " +
            "table than a hollow protocol.\"",
            new[] { "Peace3", "Peace4" });
        t.Line("Peace3", Lucita, "\"Very well, Your Majesty. Should he waste your patience, the army will still be waiting.\"", new[] { "Peace4" },
            condition: LucitaHere);
        t.Line("Peace4", Hugo, "\"Prudent, perhaps. Time will judge tonight, and in my experience it rarely judges kindly.\"", new[] { "End" });
        t.End();
        t.Register();
    }

    // ------------------------------------------------------------------ the balcony

    private static void RegisterSpeech()
    {
        var t = new Talk(SpeechConv, "ZilleWar.E4.Balcony.");
        // Struck: whether the line just spoken landed (it raised the impact), so the crowd's answer follows that line, not only
        // the running total
        string Impact(int n) => Add(VarImpact, n) + Set(Struck, "true");
        string plain = Set(Struck, "false");
        string reset = string.Concat(new[]
        {
            VarImpact, Topics, Addresses,
        }.Select(v => Set(v, "0"))) + string.Concat(new[]
        {
            TalkedProtocol, TalkedBombing, TalkedFather, TalkedZille, TalkedFriends, AddressedHouses, AddressedArmy, AddressedPeople, Struck,
        }.Select(v => Set(v, "false")));
        string struck = $"{V(Struck)} == true";
        string warm = $"({V(VarImpact)} or 0) >= 4";

        // vanilla c372 [504] -> [159]: the rich presence, then R_FallingIntoPlace before the first line
        t.Logic("Start", new[] { "Room" }, hooks: AtStart(SpeechConv),
            script: "SetRichPresence(\"Declaring war from the balcony\",\"Balcony of Palace Rezna\",\"Porte Drazon\"); " +
                    "PlayLoopedMusic(\"R_FallingIntoPlace\",\"R_FallingIntoPlace_Loop\"); " + reset);

        // ================================================================ the sitting room (after c373)
        t.Line("Room", Narrator,
            "The crowd had been gathering since dawn. From the second-floor sitting room of Palas Rezna I could hear it through the " +
            "tall windows: not words yet, only a low, steady sound, like the sea heard from a long way inland.",
            new[] { "Portrait" });
        t.Line("Portrait", Narrator,
            "My father watched from above the hearth, painted in the uniform he wore the year he signed the Zille Agreement. I was " +
            "in the room that day. I remember the scratch of his pen, and how pleased everyone looked.", new[] { "Portrait2" });
        t.Line("Portrait2", Narrator, "Twenty-five years. Long enough for a loan to start looking like a gift.", new[] { "Notes" });
        t.Line("Notes", Narrator,
            "My speech lay on the writing desk, four pages in my own hand. I had crossed out the first line so many times the paper " +
            "had worn thin.", new[] { "HugoWord" });
        t.Line("HugoWord", Hugo,
            "\"Remember who is down there, Romus. Not the newspapers, not Konstantium. Mothers. Every one of them is about to hear " +
            "her son's name in your voice, whether you say it or not.\"",
            new[] { "I1", "I2", "I3" }, conversant: true);
        t.Choice("I1", "\"Then I owe them the truth, not a parade. Zille was lent, Uncle, never given. Today I call the loan due, and " +
                       "I will tell them what it costs.\"", new[] { "I1a" });
        t.Line("I1a", Estela, "\"Your father would have given them a speech about honor and treaties, darling. Talk to them about home " +
                              "instead. Honor never brought anybody back.\"", new[] { "Guard" }, conversant: true);
        t.Choice("I2", "\"And if they don't believe a word of it?\"", new[] { "I2a" });
        t.Line("I2a", Estela, "\"They will, darling. Half of them have been saying it at their kitchen tables for twenty-five years. " +
                              "They have only been waiting for someone up here to say it too.\"", new[] { "Guard" }, conversant: true);
        t.Choice("I3", "\"I told myself it would never come to this.\"", new[] { "I3a" });
        t.Line("I3a", Vina, "\"Then tell them that, Father. It's the one line on those pages they'll know you didn't rehearse.\"",
            new[] { "Guard" }, conversant: true);

        t.Line("Guard", Narrator,
            "A Golden Guard officer appeared in the doorway, the light catching on his breastplate, and murmured to Hugo that all was " +
            "ready.", new[] { "Beside" });
        t.Line("Beside", Hugo, "\"Will you have any of the family beside you out there?\"", new[] { "B1", "B2", "B3", "B4" });
        t.Choice("B1", "\"All of you. Let them see the whole family.\"", new[] { "B1a" }, script: Set(VarBeside, "\"family\""));
        t.Line("B1a", Estela, "\"The whole family, out in the open. Your father would have liked that much, at least.\"", new[] { "Wait" },
            conversant: true);
        t.Choice("B2", "\"You, Uncle. Walk out with me.\"", new[] { "B2a" }, script: Set(VarBeside, "\"hugo\""));
        t.Line("B2a", Hugo, "\"It would be my honor, my nephew.\"", new[] { "Wait" });
        t.Choice("B3", "\"Vina. Let them see the future they're being asked to fight for.\"", new[] { "B3a" }, script: Set(VarBeside, "\"vina\""));
        t.Line("B3a", Vina, "\"I'll stand beside you, Father. Just don't expect me to smile.\"", new[] { "Wait" }, conversant: true);
        t.Choice("B4", "\"No. I'll carry this out there alone.\"", new[] { "B4a" }, script: Set(VarBeside, "\"alone\""));
        t.Line("B4a", Hugo, "\"Very well, Romus. We will be just inside.\"", new[] { "Wait" });

        // ================================================================ the balcony (c372 [458] -> [82], [83])
        t.Logic("Wait", new[] { "Out" }, script: "PlaySoundEffect(\"WaitingSpeech\");");
        t.Line("Out", Narrator,
            "When the doors opened, the sound struck me like heat from an oven. The gardens were full to the railings, and beyond " +
            "them the avenues were full too, all the way to the river: flags, hats, children on their fathers' shoulders.",
            new[] { "Sheet" });
        t.Line("Sheet", Narrator,
            "Near the front, a group of Zilleans had painted the name of their city on a bedsheet and were holding it up between two " +
            "broom handles. The paint had run in the night's rain. Nobody had thought to fix it.", new[] { "Hush" });
        t.Line("Hush", Narrator,
            "I put my hands on the microphone stand. The noise fell away row by row, from the front back to the gates, until all I " +
            "could hear were the flags, and my own breath in the loudspeakers.", new[] { "O1", "O2", "O3" });
        t.Choice("O1", "\"My fellow Rizians.\"", new[] { "Open" });
        t.Choice("O2", "\"Subjects of Rizia.\"", new[] { "Open" });
        t.Choice("O3", "\"I stand before you today with grave news for this realm.\"", new[] { "Open" });
        // After offering Smolak patience at the AN, the King must first explain why it has run out (the reversal is public).
        t.Logic("Open", new[] { "P1", "P2", "P3", "PS1", "PS2", "PS3" });
        string notSoft = $"not ({Soft})";
        t.Choice("P1", "\"Yesterday in Konstantium, Wehlen looked the whole world in the face and refused to give Zille back. Not " +
                       "this year, not next. Not ever, if they can help it.\"", new[] { "Echo" },
            condition: notSoft, script: plain);
        t.Choice("P2", "\"For twenty-five years we waited for Zille to come home. We waited politely. And in Konstantium we were " +
                       "told, politely, to sit back down and keep waiting.\"", new[] { "Echo" },
            condition: notSoft, script: Impact(1));
        t.Choice("P3", "\"What I am about to say will cost Rizia dearly. I want you to know that if there were any other road left " +
                       "open, I would be walking it now, and not standing here.\"", new[] { "Echo" },
            condition: notSoft, script: Impact(1));
        t.Choice("PS1", "\"In Konstantium, with the whole world watching, I offered President Smolak patience. He smiled, and took our " +
                        "restraint for permission to keep Zille forever.\"",
            new[] { "Echo" }, condition: Soft, script: Impact(1));
        t.Choice("PS2", "\"I went to Konstantium hoping for peace. I came home with a protocol that had no city in it, no family, and " +
                        "not a single date on the calendar.\"", new[] { "Echo" },
            condition: Soft, script: Impact(1));
        t.Choice("PS3", "\"Some of you will remind me that I promised patience. I did, and I meant it. But do not mistake a King's " +
                        "patience for his surrender.\"", new[] { "Echo" },
            condition: Soft, script: plain);
        t.Line("Echo", Narrator,
            "My voice came back to me from the loudspeakers down the avenue, half a beat late, as if the whole city were repeating " +
            "it after me.", new[] { "Hub" });

        // ================================================================ the notes (c372 [148]: one topic at a time, each once)
        t.Logic("Hub", new[] { "TProtocol", "TBombing", "TFather", "TZille", "TFriends", "TOn" });
        string Topic(string flag) => Set(flag, "true") + Add(Topics, 1);
        t.Choice("TProtocol", "I turned to my notes on Smolak's protocol.", new[] { "Protocol" }, menu: "Talk about Smolak's protocol.",
            condition: $"{V(TalkedProtocol)} ~= true", script: Topic(TalkedProtocol));
        t.Choice("TBombing", "I paused, and spoke of the bombing in Smolak Square.", new[] { "Bombing" }, menu: "Talk about the bombing on Friendship Day.",
            condition: $"{V(TalkedBombing)} ~= true", script: Topic(TalkedBombing));
        t.Choice("TFather", "I spoke my father's name.", new[] { "Father" }, menu: "Talk about King Valero and the lease.",
            condition: $"{V(TalkedFather)} ~= true", script: Topic(TalkedFather));
        t.Choice("TZille", "I spoke to the people of Zille.", new[] { "Zille" }, menu: "Talk about the people of Zille.",
            condition: $"{V(TalkedZille)} ~= true", script: Topic(TalkedZille));
        t.Choice("TFriends", "I spoke of our friends abroad.", new[] { "Friends" }, menu: "Talk about our friends abroad.",
            condition: $"{V(TalkedFriends)} ~= true and ({Friends})", script: Topic(TalkedFriends));
        t.Choice("TOn", "I folded my notes away. What came next, I didn't need to read.", new[] { "Arms" }, menu: "Move on to the call to arms.",
            condition: $"({V(Topics)} or 0) >= 2");

        // Each topic: what the King says, what he tells of it, and what the garden does with it (by how the line landed).
        void Close(string id, string told, string hot, string cold)
        {
            if (told != null)
            {
                t.Line(id + "Told", Narrator, told, new[] { id + "Crowd" });
            }

            t.Logic(id + "Crowd", new[] { id + "Hot", id + "Cold" });
            t.Line(id + "Hot", Narrator, hot, new[] { "Hub" }, condition: $"{struck} or {warm}", script: "PlaySoundEffect(\"StandApplause\");");
            t.Line(id + "Cold", Narrator, cold, new[] { "Hub" });
        }

        // Smolak's protocol
        t.Logic("Protocol", new[] { "Pr1", "Pr2", "Pr3" });
        t.Choice("Pr1", "\"In Konstantium, President Smolak told the world Zille is not safe in our hands. He has held it for " +
                        "twenty-five years. If it is not safe, I ask him: who made it so?\"",
            new[] { "ProtocolTold" }, script: Impact(1));
        t.Choice("Pr2", "\"A lease is a promise with an end date. My father signed for twenty-five years, in good faith. The years " +
                        "are over. The promise has been broken, and not by us.\"",
            new[] { "ProtocolTold" }, script: Impact(1));
        t.Choice("Pr3", "\"They brought a protocol to Konstantium and called it peace. Read it, and you will find no date in it, no " +
                        "city, no family coming home. Only a lock, and Wehlen keeping the key.\"", new[] { "ProtocolTold" }, script: plain);
        Close("Protocol",
            "I held up the copy Laurento had carried home from Konstantium, so they could see how thin it was. Eleven pages, and " +
            "not a single date.",
            "Someone near the fountain shouted \"Shame!\" and the word went round the gardens like a struck bell.",
            "The crowd stayed quiet, but it was not the quiet of people who disagreed. They were listening the way a family listens " +
            "to a will being read.");

        // the Friendship Day bombing, as this King handled it
        t.Logic("Bombing", new[] { "Bo1", "BoScapegoats", "BoApology", "BoCooperate", "BoDefend", "Bo2" });
        t.Choice("Bo1", "\"I stood in Zille on Friendship Day. I heard the blast. And then I watched Wehzek tanks roll down the " +
                        "avenues of a city Wehlen had sworn, on paper, to give back.\"",
            new[] { "BombingTold" }, script: Impact(1));
        t.Choice("BoScapegoats", "\"Wehlen demanded someone to blame for Smolak Square, and we gave them men. They took them, thanked " +
                                 "us, and kept Zille all the same.\"",
            new[] { "BombingTold" }, condition: Scapegoats, script: Impact(1));
        t.Choice("BoApology", "\"I swallowed my pride and apologized to President Smolak for what I said in Zille. He put my apology " +
                              "in his pocket and kept our land.\"",
            new[] { "BombingTold" }, condition: Apology, script: Impact(1));
        t.Choice("BoCooperate", "\"Our police opened every file to Wehlen's investigators. Every one. Wehlen answered that trust by " +
                                "telling the world we are a danger to Zille.\"",
            new[] { "BombingTold" }, condition: Cooperated, script: Impact(1));
        t.Choice("BoDefend", "\"Wehlen blames Rizian patriots for the blast in Smolak Square. It has had months to prove it. It has " +
                             "not laid one shred of proof before the world.\"",
            new[] { "BombingTold" }, condition: DefendedSO, script: plain);
        t.Choice("Bo2", "\"Wehzek families died in Smolak Square, and Rizia grieved with them. But grief is not a deed of ownership, " +
                        "and Wehlen has used its dead to keep our land.\"",
            new[] { "BombingTold" }, script: plain);
        Close("Bombing",
            "I told them what I had seen that day: the glass in the street, the shoes, a Wehzek policeman carrying a Rizian child " +
            "out of the smoke without stopping to ask whose she was.",
            "The garden went very still. Then, from somewhere near the back, one voice began the prayer for the dead, and the " +
            "people around it took it up.",
            "Nobody cheered. Here and there, heads bowed. It was not a moment for cheering, and they knew that before I did.");

        // King Valero and the lease
        t.Logic("Father", new[] { "Fa1", "Fa2", "Fa3" });
        t.Choice("Fa1", "\"My father lent Zille to an ally who had stood at his shoulder in a hard year. He believed in that friendship. " +
                        "I was there when he signed. Today, his son ends the mistake that grew from it.\"",
            new[] { "FatherTold" }, script: Impact(1));
        t.Choice("Fa2", "\"For twenty-five years, King Valero kept his word to Wehlen, down to the last comma. Wehlen has repaid him " +
                        "by forgetting what the word 'lent' means.\"",
            new[] { "FatherTold" }, script: Impact(1));
        t.Choice("Fa3", "\"I will not stand here and defend my father's bargains. I loved him. But I did not inherit his crown to keep " +
                        "his mistakes.\"", new[] { "FatherTold" }, script: plain);
        Close("Father",
            "I didn't turn to look at the windows behind me, where I knew his portrait hung. I didn't need to.",
            "Old men in the front rows nodded slowly. They remembered 1927, and some of them, I think, had been waiting a long " +
            "time to hear a Toras say it.",
            "They heard me out in silence. Valero had been a beloved king, and hearing his son speak of his mistake was hard for " +
            "them. It was hard for me.");

        // the people of Zille
        t.Logic("Zille", new[] { "Zi1", "ZiAta", "Zi2", "Zi3" });
        t.Choice("Zi1", "\"To the Rizians of Zille, who kept our language in their kitchens and our songs in their churches under " +
                        "a foreign flag for twenty-five years: hold on a little longer. We are coming for you.\"",
            new[] { "ZilleTold" }, script: Impact(1));
        t.Choice("ZiAta", "\"When no one else would stand up for the Rizians of Zille, the Ariana Toras Association held them " +
                          "together. You did not wait for us. You will never have to stand alone again.\"",
            new[] { "ZilleTold" }, condition: AtaActive, script: Impact(1));
        t.Choice("Zi2", "\"And to every Wehzek family in Zille: this quarrel is not with you. Stay in your homes and keep your shops " +
                        "open. Under the Rizian crown, your doors will be as safe as ours.\"", new[] { "ZilleTold" }, script: plain);
        t.Choice("Zi3", "\"Zille is Rizian. It was Rizian before any treaty, and it will be Rizian after this one. Anyone who cannot " +
                        "live with that is free to go.\"", new[] { "ZilleTold" }, script: Impact(1));
        Close("Zille",
            "I thought of my mother as a girl, by that harbor, before any of it. I didn't say so. If I had, I would not have been " +
            "able to say anything else.",
            "The Zilleans by the gates were holding their bedsheet as high as their arms would go. One of them, an old man, had " +
            "given up trying to hide that he was crying.",
            "Down by the gates, the bedsheet with Zille's name on it rose a little higher. The people around it were quiet, but " +
            "they made room for it.");

        // friends abroad, as they actually stood
        t.Logic("Friends", new[] { "FrLespia", "FrOilCut", "FrOilHalf", "Fr1" });
        t.Choice("FrLespia", "\"Even Lespia rose on the floor in Konstantium and called Wehlen's hold on Zille by its true name: an " +
                             "occupation.\"",
            new[] { "FriendsCrowd" }, condition: LespiaSpoke, script: Impact(1));
        t.Choice("FrOilCut", "\"Rumburg stopped buying Wehzek oil months ago. Our true friends have already shown where they stand, " +
                             "and they did it before anyone asked.\"",
            new[] { "FriendsCrowd" }, condition: SupplyWar.LuaOilCut, script: Impact(1));
        t.Choice("FrOilHalf", "\"Rumburg has already cut its Wehzek oil purchases in half. When the hour comes, our friends will not " +
                              "stand aside.\"",
            new[] { "FriendsCrowd" }, condition: SupplyWar.LuaOilHalved, script: Impact(1));
        t.Choice("Fr1", "\"We have asked no foreign capital for permission, and we will not. Rizia needs nobody's leave to bring its " +
                        "own people home.\"", new[] { "FriendsCrowd" }, script: plain);
        Close("Friends", null,
            "Applause, sharp and proud. Whatever the foreign papers said tomorrow, the people in the gardens had made up their minds " +
            "today.",
            "A murmur went round. Friends abroad were good to hear about. The sons on the trains would be their own.");

        // ================================================================ the call to arms (c372 [160] -> [310])
        t.Line("Arms", Narrator, "I looked out over the gardens: the soldiers in their lines along the paths, and their families pressed " +
                                 "in behind them, close enough to touch their sleeves.",
            new[] { "Address" });
        t.Logic("Address", new[] { "AHouses", "AArmy", "APeople", "AEnd" });
        string Addressed(string flag) => Set(flag, "true") + Add(Addresses, 1);
        t.Choice("AHouses", "I called upon the noble houses.", new[] { "Houses" }, menu: "Address the noble houses.",
            condition: $"{V(AddressedHouses)} ~= true", script: Addressed(AddressedHouses));
        t.Choice("AArmy", "I looked down at our soldiers.", new[] { "Army" }, menu: "Address the Rizian Armed Forces.",
            condition: $"{V(AddressedArmy)} ~= true", script: Addressed(AddressedArmy));
        t.Choice("APeople", "I spoke to the people.", new[] { "People" }, menu: "Address the people.",
            condition: $"{V(AddressedPeople)} ~= true", script: Addressed(AddressedPeople));
        t.Choice("AEnd", "I let the silence settle before the end.", new[] { "Conclude" }, menu: "Conclude the speech.",
            condition: $"({V(Addresses)} or 0) >= 1");

        t.Line("Houses", Narrator, "In the pavilion to the right of the balcony, where the great houses had their seats, faces turned up " +
                                   "toward me.", new[] { "Ho1", "Ho2", "Ho3" });
        t.Choice("Ho1", "\"House Azaro has held our northern frontier for generations. General Taddeus and his daughter Lucita will " +
                        "not fail Rizia now, and Rizia will not forget them.\"",
            new[] { "HousesBeat" }, script: Impact(1));
        t.Choice("Ho2", "\"The square where Wehlen parades its tanks once carried the name of Duke Fedo Sazon. House Sazon will help " +
                        "us put that name back where it belongs.\"",
            new[] { "HousesBeat" }, script: Impact(1));
        t.Choice("Ho3", "\"House Toras signed Zille away on loan. It is only right that House Toras brings it home.\"", new[] { "HousesBeat" },
            script: Impact(1));
        t.Line("HousesBeat", Narrator, "Heads in the pavilion turned to one another. A promise made in front of a crowd is the hardest kind " +
                                       "to break, for them as much as for me.", new[] { "Address" });

        t.Line("Army", Narrator, "Along the paths, boots snapped together as the soldiers came to attention. Their families kept their " +
                                 "eyes on them, not on me.", new[] { "Ar1", "Ar2", "Ar3", "ArGod" });
        t.Choice("Ar1", "\"Soldiers, sailors and airmen of Rizia: we do not send you north as conquerors. You go to open a door that " +
                        "should never have been locked, and to bring your own countrymen through it.\"",
            new[] { "ArmyBeat" }, script: Impact(1));
        t.Choice("Ar2", "\"Some of you will not come back. I will not pretend otherwise to your faces. But I promise you this: your " +
                        "King will know every name, and so will Zille.\"", new[] { "ArmyBeat" }, script: Impact(1));
        t.Choice("Ar3", "\"Wehlen's garrison sits alone across the strait. Strike hard and strike fast, and you will be home before " +
                        "the harvest.\"", new[] { "ArmyBeat" });
        t.Choice("ArGod", "\"May the Almighty hold His shield over you in Zille, and guide every one of you safely home.\"", new[] { "ArmyBeat" },
            condition: Religious, script: Impact(1));
        t.Line("ArmyBeat", Narrator, "At the end of the front rank, a young corporal was trying very hard not to cry, and failing. The " +
                                     "sergeant beside him did not look at him. He only moved half a step closer.", new[] { "Address" });

        t.Line("People", Narrator, "I looked past the soldiers, to the people behind them.", new[] { "Pe1", "Pe2", "Pe3" });
        t.Choice("Pe1", "\"Every hearth in Rizia will feel this war. Bread will cost more, and the letters will come less often. I " +
                        "ask you to carry that with me, and I promise you will not carry it for nothing.\"",
            new[] { "PeopleBeat" }, script: Impact(1));
        t.Choice("Pe2", "\"The army will not win this war alone. Our fields, our mines and our factories will carry it to Zille as " +
                        "surely as our soldiers will.\"", new[] { "PeopleBeat" }, script: Impact(1));
        t.Choice("Pe3", "\"Go back to your lives. Open your shops tomorrow and send your children to school. Leave Zille to the army. " +
                        "That is what it is for.\"", new[] { "PeopleBeat" });
        t.Line("PeopleBeat", Narrator, "A woman near the front had a boy of five or six on her shoulders. He was waving a paper flag at me " +
                                       "with great seriousness, and she was holding his ankles very tightly.", new[] { "Address" });

        // ================================================================ the conclusion and the declaration (c372 [402]; c374)
        t.Logic("Conclude", new[] { "C4", "C3", "C2", "C1" });
        t.Line("C4", Narrator, "Below me the gardens had become one great held breath. People had climbed the railings and the statues " +
                               "to see, and nobody was telling them to come down.",
            new[] { "Last" }, condition: $"({V(VarImpact)} or 0) >= 7");
        t.Line("C3", Narrator, "The crowd had warmed to me line by line. Flags were up now, all the way back to the gates, and the " +
                               "faces under them were waiting.",
            new[] { "Last" }, condition: $"({V(VarImpact)} or 0) >= 5 and ({V(VarImpact)} or 0) < 7");
        t.Line("C2", Narrator, "Here and there, heads had begun to nod. They were with me, slowly, the way people come round to a hard " +
                               "truth.",
            new[] { "Last" }, condition: $"({V(VarImpact)} or 0) >= 3 and ({V(VarImpact)} or 0) < 5");
        t.Line("C1", Narrator, "The faces below were tight and still, weighing every word before they let it in.",
            new[] { "Last" }, condition: $"({V(VarImpact)} or 0) < 3");
        t.Line("Last", Narrator, "Then there was nothing left on the page but the last line. I had written it a dozen times. I had never " +
                                 "once said it aloud.", new[] { "Last2" });
        t.Line("Last2", Narrator, "I thought of the trains that would leave the city that afternoon, and of the letters that would come " +
                                  "back on them in the months ahead. Some of those would be the kind nobody opens at the door.",
            new[] { "D1", "D2", "D3" });
        t.Choice("D1", "\"I take no joy in what I say now. As of this hour, the Kingdom of Rizia is at war with the Republic of " +
                       "Wehlen.\"", new[] { "Declared" },
            script: Set(VarDeclaredLine, "\"heavy\""));
        t.Choice("D2", "\"We have talked for twenty-five years. We are done talking. From this hour, Rizia is at war with Wehlen, " +
                       "and we will not stop until Zille is home.\"",
            new[] { "Declared" }, script: Set(VarDeclaredLine, "\"talks\"") + Impact(1));
        t.Choice("D3", "\"As my father's son, and as your King, I declare war upon the Republic of Wehlen. We are bringing Zille " +
                       "home.\"", new[] { "Declared" },
            script: Set(VarDeclaredLine, "\"father\"") + Impact(1));
        // exactly what the declaration at the AN sets, minus the AN's own speech flag
        t.Logic("Declared", new[] { "Silence" }, script: AnDeclaration.DeclarationScript("speech"));
        t.Line("Silence", Narrator, "For a moment, nothing. The words went out over the gardens and down the avenues, and the whole city " +
                                    "seemed to hold them.", new[] { "Cry1", "Cry2", "Cry3" });
        t.Choice("Cry1", "\"Glovurius axa Rizia!\"", new[] { "Cheer" }, script: Add("RiziaDLC.Said_GlovuriusAxaRizia", 1));
        t.Choice("Cry2", "\"For King and for Rizia!\"", new[] { "Cheer" });
        t.Choice("Cry3", "\"Halaita!\"", new[] { "Cheer" }, script: Add("RiziaDLC.Said_Halaita", 1));

        t.Logic("Cheer", new[] { "Roar", "Murmur" });
        t.Line("Roar", Narrator,
            "Then the sound came back up at me, a wall of it, rolling out of the gardens and down every avenue until it seemed all " +
            "of Porte Drazon was shouting at once.",
            new[] { "After" }, condition: $"({V(VarImpact)} or 0) >= 6", script: "PlaySoundEffect(\"CheerCrowd2\");");
        t.Line("Murmur", Narrator,
            "The applause came in waves, uncertain at first. Then, somewhere near the gates, the Zilleans began to sing, and the " +
            "gardens sang with them. Quietly at first. Then louder.",
            new[] { "After" }, condition: $"({V(VarImpact)} or 0) < 6", script: "PlaySoundEffect(\"SingNationalAnthem\");");

        // who stood beside him, and how it went
        t.Logic("After", new[] { "AfHugo", "AfHugoLow", "AfVina", "AfVinaLow", "AfFamily", "AfFamilyLow", "AfAlone", "AfAloneLow" });
        string high = $"({V(VarImpact)} or 0) >= 6", low = $"({V(VarImpact)} or 0) < 6";
        string beside(string who) => $"{V(VarBeside)} == \"{who}\"";
        t.Line("AfHugo", Hugo, "\"They heard it from their King himself, Romus. They will remember that long after today.\"", new[] { "Hand" },
            condition: $"{beside("hugo")} and {high}");
        t.Line("AfHugoLow", Hugo, "\"They heard you out, Romus. That is a beginning. From here, the soldiers will have to finish the " +
                                  "argument.\"",
            new[] { "Hand" }, condition: $"{beside("hugo")} and {low}");
        t.Line("AfVina", Vina, "\"They believed every word, Father. I just hope we earn it.\"", new[] { "Hand" }, condition: $"{beside("vina")} and {high}");
        t.Line("AfVinaLow", Vina, "\"Look at them, Father. They're frightened. So am I.\"", new[] { "Hand" },
            condition: $"{beside("vina")} and {low}");
        t.Line("AfFamily", Estela, "\"If Valero had found a voice like that in 1927, darling, none of us would be standing out here this " +
                                   "morning.\"", new[] { "Hand" },
            condition: $"{beside("family")} and {high}");
        t.Line("AfFamilyLow", Estela, "\"Never mind, darling. Armies win wars, not cheers.\"", new[] { "Hand" },
            condition: $"{beside("family")} and {low}");
        string aloneCond = $"{V(VarBeside)} ~= \"hugo\" and {V(VarBeside)} ~= \"vina\" and {V(VarBeside)} ~= \"family\"";
        t.Line("AfAlone", Narrator, "I stood alone at the cold railing while the cheering fell into a rhythm, beat by beat, until the " +
                                    "whole city was chanting my name.",
            new[] { "Hand" }, condition: $"{aloneCond} and {high}");
        t.Line("AfAloneLow", Narrator, "I stayed at the railing while the crowd thinned and drifted away, slow and hushed, the way people " +
                                       "leave a church.",
            new[] { "Hand" }, condition: $"{aloneCond} and {low}");
        t.Line("Hand", Narrator, "When I finally let go of the microphone stand, my hands were shaking. I put them behind my back so " +
                                 "nobody below would see.", new[] { "Trains" });
        t.Line("Trains", Narrator, "By noon the first trains of reservists were pulling out of Porte Drazon, bound north. At the station, " +
                                   "the band played the anthem twice through, because nobody could bear to be the one to stop it.",
            new[] { "End" },
            script: "PlaySoundEffect(\"TrainWhistle\");");
        t.End();
        t.Register();
    }
}

/// <summary>
/// The scenes after Konstantium are added before the game decides whether the step is complete. SMK's step event is a
/// postfix: by then, with the AN session the last scene of step 6, the game has already moved on to step 7 (the winery), and a
/// scene added there could be played after the winery. Added here, it keeps step 6 open.
/// </summary>
[HarmonyPatch(typeof(GameFlowManager), nameof(GameFlowManager.EvaluateCurrentStep))]
internal static class Patch_DeclarationScenesBeforeStepEvaluation
{
    private static void Prefix()
    {
        try
        {
            DeclarationSpeech.OnStep();
            AnHomecoming.OnStep();
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Turn 4 declaration scenes: {ex.Message}");
        }
    }
}
