using SuzerainModdingKit.Character;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.StoryFragments.Conversation.NodeSelectors;
using SuzerainModdingKit.Utils;
using static SuzerainModdingKit.StoryFragments.Conversation.ConversationNodeHook;

namespace ZilleWar;

/// <summary>
/// Entry point C: the Turn 4 Alliance of Nations session in Konstantium (Rizia/Turn 4/FPnT_ANSouthMerkopa).
/// Smolak has just invoked the AN Threat Mitigation Protocol to delay Zille's return. In his reply,
/// after accusing Wehlen ([332] / [357] / [362]), the King can stop threatening and declare war from the
/// podium. The branch plays out the uproar, Smolak's response, the delegations, the press, and rejoins
/// vanilla at [815] (protocol flag, End()). The news flags of [755] are set in the Rain node instead.
/// </summary>
internal static class AnDeclaration
{
    private const string Conversation = "Rizia/Turn 4/FPnT_ANSouthMerkopa";
    private const string P = "ZilleWar.AN.";

    // vanilla nodes (articy IDs from the game data)
    private const string AfterLegalChillingImplications = "0x0100005200014325"; // [332] "...chilling implications..."
    private const string AfterUnitedContana = "0x0100005200014420";             // [357] "...financial backing ... United Contana."
    private const string AfterPeopleOfZille = "0x01000052000144DE";             // [362] "The people of Zille yearn for their home..."
    private const string TakeMattersIntoOwnHands = "0x01000052000145A2";        // [383]

    public const string VarDeclared = "ZilleWar.War_Declared";
    public const string VarDeclaredTurn = "ZilleWar.War_DeclaredTurn";
    public const string VarPressStatement = "ZilleWar.AN_PressStatement";
    public const string VarLespianNote = "ZilleWar.AN_LespianNote";          // "kept" | "burned"
    public const string VarRumburgCable = "ZilleWar.AN_RumburgCable";      // "grateful" | "careful"
    public const string VarAlvarezStance = "ZilleWar.AN_AlvarezStance";    // "backs" (he had called Zille an illegal occupation) | "restraint"
    /// <summary>How the war was declared: "an" (from the podium in Konstantium) | "speech" (from the balcony of Palas Rezna, see
    /// <see cref="DeclarationSpeech"/>). Nil in games saved before the second route existed, which all declared at the AN.</summary>
    public const string VarDeclaredHow = "ZilleWar.War_DeclaredHow";
    /// <summary>What the King told Laurento in the car when he said he had learned of the war with everyone else.</summary>
    public const string VarLaurentoCar = "ZilleWar.AN_LaurentoCar";        // "talkedout" | "stage" | "sorry"

    /// <summary>True when the war was declared from the balcony of Palas Rezna (the second route), false for the podium or old saves.</summary>
    public static bool FromBalcony => SuzerainModdingKit.Variables.GetString(VarDeclaredHow) == "speech";
    /// <summary>Lua: the war was declared from the balcony.</summary>
    public const string LuaFromBalcony = "Variable[\"" + VarDeclaredHow + "\"] == \"speech\"";
    /// <summary>Lua: the war was declared at the AN (or the save predates the second route).</summary>
    public const string LuaAtTheAn = "Variable[\"" + VarDeclaredHow + "\"] ~= \"speech\"";
    /// <summary>The text for the route the war was declared on: the podium in Konstantium, or the balcony of Palas Rezna.</summary>
    public static string Route(string atTheAn, string fromBalcony) => FromBalcony ? fromBalcony : atTheAn;

    // the declaration music, as vanilla's Pales declaration (Rizia/Turn 6/FPnT_DukeWarPhoneCall [89])
    private const string CrisisMusic = "PlayLoopedMusic(\"R_Crisis\",\"R_Crisis_Loop\"); ";

    /// <summary>
    /// Lua that starts the war, the same on both routes: the war flags, Wehlen at war, and what the declaration ends in vanilla's
    /// bookkeeping. <paramref name="how"/> is recorded in <see cref="VarDeclaredHow"/>. The AN route adds its own vanilla AN flag.
    /// </summary>
    public static string DeclarationScript(string how) =>
        $"Variable[\"{VarDeclared}\"] = true; " +
        $"Variable[\"{VarDeclaredTurn}\"] = 4; Variable[\"{WarState.VarActive}\"] = true; " +
        $"Variable[\"{VarDeclaredHow}\"] = \"{how}\"; " +
        "Variable[\"RiziaDLC.CountryRelation_Wehlen_Neutral\"] = false; Variable[\"RiziaDLC.CountryRelation_Wehlen_Unfriendly\"] = false; " +
        "Variable[\"RiziaDLC.CountryRelation_Wehlen_Friendly\"] = false; Variable[\"RiziaDLC.CountryRelation_Wehlen_Allied\"] = false; " +
        "Variable[\"RiziaDLC.CountryRelation_Wehlen_Hostile\"] = true; Variable[\"RiziaDLC.CountryRelation_Wehlen_AtWar\"] = true; " +
        "UpdateCountryRelationship(\"Rizia_Country_Wehlen\", \"AtWar\"); " + EarlyBookkeeping.DeclarationLua;

    private const string Smolak = "Wiktor Smolak (R)";
    private const string Esquibel = "Laurento Esquibel";
    private const string Nines = "Ephraim Nines (R)";
    private const string Alvarez = "Patricio Alvarez (R)";
    private const string Hegel = "Emmerich Hegel (R)";
    private const string Azmal = "Jorga Azmal";
    private const string Reinhart = "Axel Reinhart";
    private const string Narrator = "Narrator";
    private const string Beatrice = "Beatrice Livingston (R)";
    private const string Estela = "Estela Toras";
    private const string Saltana = "Alma Saltana";
    private const string Romus = "Player_Romus";             // spoken choices
    private const string RomusAction = "Player_Romus_Italic"; // action choices ("Say nothing.")

    public static void Register()
    {
        foreach (string v in new[] { VarDeclared, VarDeclaredTurn, VarPressStatement, VarLespianNote, VarRumburgCable, VarAlvarezStance, WarState.VarActive,
                                     VarDeclaredHow, VarLaurentoCar })
        {
            SuzerainModdingKit.Variables.Register(v);
        }

        var inj = new ConversationInjection(Conversation);

        // --- the choice, offered right after each accusation ---
        inj.AddNode(new ConversationNode(
            name: P + "Escalate",
            speakerSelector: new CharacterNameSelector(Romus),
            menuText: "Answer Wehlen with war.",
            text: "\"Wehlen has fed this assembly excuses for quite long enough.\"",
            luaCondition: $"Variable[\"{VarDeclared}\"] ~= true",
            hooks: new[]
            {
                Gate(AfterLegalChillingImplications),
                Gate(AfterUnitedContana),
                Gate(AfterPeopleOfZille),
            },
            nextNodes: Next("Weight")));
        inj.AddNode(Line("Weight", Narrator,
            "My knuckles went white on the timber of the podium. Hundreds of faces stared up from the floor. Say it once, and " +
            "there was no calling it back.",
            Next("Declare", "BackOff")));
        inj.AddNode(new ConversationNode(
            name: P + "BackOff",
            speakerSelector: new CharacterNameSelector(Romus),
            menuText: "Hold back.",
            text: "\"...and even Rizia's patience has a breaking point.\"",
            luaScript: AnDiagnostics.HeldBackScript,
            nextNodes: new ConversationNodeSelector[] { new ConversationNodeArticyIDSelector(TakeMattersIntoOwnHands) }));
        inj.AddNode(new ConversationNode(
            name: P + "Declare",
            speakerSelector: new CharacterNameSelector(Romus),
            menuText: "\"I declare war on Wehlen, here and now.\"",
            text: "\"Twenty-five years ago, my father trusted Zille to a friend who had stood by him. The lease is up, and that " +
                  "friend pockets what was only lent and calls it security.\"",
            // Vanilla Rizia plays its music from Lua (PlayLoopedMusic); the sequencer's PlaySceneMusic names are Sordland's and play
            // nothing here. R_Crisis is the track of vanilla's own declaration of war (the Pales call, c368 [89]).
            luaScript: CrisisMusic + DeclarationScript("an") + "Variable[\"RiziaDLC.Diplomacy_Wehlen_ANSpeech_Aggression\"] = true; ",
            nextNodes: Next("Declare_p2")));

        inj.AddNode(Choice("Declare_p2", "\"Let the Alliance record my words: in the name of the Rizian Crown, I hereby declare " +
                                         "war on Wehlen. Not a single Rizian soldier stands down until Zille is home.\"", Next("Silence")));

        // --- the hall ---
        inj.AddNode(Line("Silence", Narrator,
            "The hall went dead quiet. For three heartbeats, nothing moved but rain hammering the dome.", Next("Uproar")));
        inj.AddNode(Line("Uproar", Narrator,
            "Then the chamber blew apart. Chairs slammed back, delegates leapt up shouting in a dozen tongues, and behind me a " +
            "glass exploded across the marble.",
            Next("Gavel"), script: "PlaySoundEffect(\"AssemblyShouting\");"));
        inj.AddNode(Line("Gavel", Nines,
            "\"Order! Delegates, take your seats! I demand order!\"", Next("Laurento"), conversant: true,
            script: "PlaySoundEffect(\"GavelBang\");"));
        inj.AddNode(Line("Laurento", Esquibel, "\"Your Majesty...\"", Next("Laurento_n")));
        inj.AddNode(Line("Laurento_n", Narrator, "Laurento went chalk-white.", Next("Laurento_s")));
        inj.AddNode(Line("Laurento_s", Esquibel, "\"What have you just done?\"", Next("L1", "L2", "L3")));
        inj.AddNode(Choice("L1", "\"I am cleaning up my father's mess, Laurento. Somebody had to do it.\"", Next("SmolakRises")));
        inj.AddNode(Choice("L2", "\"The only thing left to do, Laurento. Now help me carry it through.\"", Next("SmolakRises")));
        inj.AddNode(Choice("L3", "I gave him no answer. My eyes never left Smolak.", Next("SmolakRises"), menu: "Say nothing."));

        // --- Smolak ---
        inj.AddNode(Line("SmolakRises", Narrator,
            "Wiktor Smolak pushed himself slowly out of his chair. For the first time all day, that wolfish grin had vanished.", Next("Smolak1")));
        inj.AddNode(Line("Smolak1", Smolak,
            "\"President Nines, make sure the clerks get every word of that down. The Kingdom of Rizia has just declared war on " +
            "a member state from your very podium.\"",
            Next("JabScapegoats", "JabApology", "JabDenounce", "JabCooperate", "Smolak2"), conversant: true));
        // Smolak throws the King's own Turn 3 and 4 choices back at him (first matching line plays).
        const string scapegoats = "Variable[\"RiziaDLC.Diplomacy_Wehlen_Scapegoats\"] == true";
        const string apology = "Variable[\"RiziaDLC.Decision_Turn03_ZilleBombApology\"] == true";
        const string denounce = "Variable[\"RiziaDLC.Decision_Turn03_ZilleIncidentResponse_DenounceSO\"] == true";
        const string cooperate = "Variable[\"RiziaDLC.Decision_Turn04_WehlenInvestigation_Cooperate\"] == true";
        inj.AddNode(Line("JabScapegoats", Smolak,
            "\"A month back, His Majesty served up Su Omina men on a platter to take the fall for the Smolak Square bombing. We " +
            "took his hand in good faith. Look what his handshake bought us.\"", Next("Smolak2"), condition: scapegoats));
        inj.AddNode(Line("JabApology", Smolak,
            "\"Only weeks ago, His Majesty offered me such a polite apology for his little speech in Zille. Funny how clear it " +
            "is now: he was only sorry I heard him too soon.\"", Next("Smolak2"), condition: $"not ({scapegoats}) and {apology}"));
        inj.AddNode(Line("JabDenounce", Smolak,
            "\"After the bombing, His Majesty stood up and scolded his own nationalists like naughty boys. Today he leads their " +
            "parade. Let the Alliance pick which face it likes.\"", Next("Smolak2"), condition: $"not ({scapegoats}) and not ({apology}) and {denounce}"));
        inj.AddNode(Line("JabCooperate", Smolak,
            "\"Just days ago, his security men sat across from mine, smiling like old partners out to catch the bombers. Makes " +
            "a man wonder: how many of their questions were about the bombing, and how many were measuring our barracks?\"", Next("Smolak2"),
            condition: $"not ({scapegoats}) and not ({apology}) and not ({denounce}) and {cooperate}"));
        inj.AddNode(Line("Smolak2", Smolak,
            "\"Wehlen never asked for this fight. Still, we will hold every scrap of Zille, and every Wehzek soul who calls it " +
            "home.\"", Next("Smolak3")));
        inj.AddNode(Line("Smolak3", Smolak,
            "\"A lovely speech, Your Majesty. Let us hope your soldiers fight half as well as you talk.\"", Next("S1", "S2", "S3")));
        inj.AddNode(Choice("S1", "\"You can grade my army yourself at the border, Mr. President.\"", Next("Walkout")));
        inj.AddNode(Choice("S2", "\"Zille was never Wehzek soil to defend.\"", Next("Walkout")));
        inj.AddNode(Choice("S3", "\"Enjoy your little plaza, Smolak. We are giving Smolak Square its old name back.\"", Next("Walkout")));
        inj.AddNode(Line("Walkout", Narrator,
            "Smolak gave no reply. He turned on his heel, buttoned his jacket, and strode for the doors. One by one his delegation " +
            "rose and filed out behind him, leaving Wehlen's flag beside a row of empty chairs.", Next("Delegations"),
            script: "PlaySoundEffect(\"Murmuring\");"));

        // --- the delegations ---
        // If Alvarez already called Zille an illegal occupation in his own speech ([221]), he cannot call for restraint now.
        const string lespiaSpoke = "Variable[\"RiziaDLC.Diplomacy_Lespia_WehlenHelp\"] == true";
        inj.AddNode(new ConversationNode(
            name: P + "Delegations",
            text: "Across the floor, heads snapped together. Ministers hissed into aides' ears while half the back row scrambled " +
                  "for the wall telephones.",
            speakerSelector: new CharacterNameSelector(Narrator),
            sequence: Wait(null),
            nextNodes: Next("AlvarezBacks", "Alvarez1")));
        inj.AddNode(Line("AlvarezBacks", Alvarez,
            "\"Lespia put its opinion of Wehlen's occupation of Zille on the record already. How Rizia chooses to settle its own " +
            "account is strictly Rizia's affair.\"", Next("AlvarezBacks2"), conversant: true, condition: lespiaSpoke,
            script: $"Variable[\"{VarAlvarezStance}\"] = \"backs\";"));
        inj.AddNode(Line("AlvarezBacks2", Narrator,
            "He sank back into his chair without sparing Smolak a glance. Behind him, a Lespian aide was already taking down every " +
            "word.", Next("Hegel1", "Hegel1Shielded")));
        inj.AddNode(Line("Alvarez1", Alvarez,
            "\"Lespia urges both nations to show a little restraint.\"", Next("Alvarez2"), conversant: true, condition: $"not ({lespiaSpoke})",
            script: $"Variable[\"{VarAlvarezStance}\"] = \"restraint\";"));
        inj.AddNode(Line("Alvarez2", Narrator,
            "The corner of Alvarez's mouth tugged as he took his seat. Whether he was choking back a scowl or a smirk, I could " +
            "not say.", Next("Hegel1", "Hegel1Shielded")));
        // Hegel announces the embargo (WorldEmbargo) unless vanilla's exclusions shield Rizia from it; then he only threatens.
        inj.AddNode(Line("Hegel1", Hegel,
            "\"Valgsland has heard enough, Mr. Toras. A king who crosses a border to collect a city is a thief with a crown on. " +
            "From this hour no Valgslandian ship will carry your cargo and no Valgslandian bank will lend you a guilder, and every " +
            "nation of the Pact will do the same. Wehlen does not stand alone. Remember that when your soldiers start dying.\"",
            Next("Hegel2"), conversant: true, condition: WorldEmbargo.LuaExposed));
        inj.AddNode(Line("Hegel1Shielded", Hegel,
            "\"Valgsland has heard enough, Mr. Toras. Whatever understanding lies between our governments, it was never a license " +
            "to march on a friend of Contana. Wehlen does not stand alone. Remember that when your soldiers start dying.\"",
            Next("Hegel2"), conversant: true, condition: $"not {WorldEmbargo.LuaExposed}"));
        inj.AddNode(Line("Hegel2", Narrator,
            "He did not wait for the chair. He gathered his papers and walked out after the Wehzeks, stopping at the doors to " +
            "shake the hand of the last of Smolak's aides where the whole hall could see it.", Next("Azmal1")));
        inj.AddNode(Line("Azmal1", Azmal,
            "\"Derdia said long ago that Zille's occupation was an open wound. It was never going to close by itself.\"", Next("ReinhartBlockade", "ReinhartFriendly", "Reinhart1"), conversant: true));
        // Reinhart's tone follows Rizia's dealings with Pales: a gas deal or good relations soften him. Lespia's 25 percent deal
        // (vanilla c314) comes only when Rizia let Pales sell the field to Lespia, and it clears the Cede flag on one path.
        const string palesFriendly =
            "(Variable[\"RiziaDLC.Diplomacy_Pales_GasField_Buy\"] == true and Variable[\"RiziaDLC.Diplomacy_Pales_GasField_BuyCancelled\"] ~= true) or " +
            "(Variable[\"RiziaDLC.Diplomacy_Pales_GasField_Cede\"] == true and Variable[\"RiziaDLC.Diplomacy_Pales_GasField_CedeCancelled\"] ~= true) or " +
            "Variable[\"RiziaDLC.Diplomacy_Lespia_GasField_25PercentDeal\"] == true or " +
            "Variable[\"RiziaDLC.CountryRelation_Pales_Friendly\"] == true or Variable[\"RiziaDLC.CountryRelation_Pales_Allied\"] == true";
        const string blockade = "Variable[\"RiziaDLC.Diplomacy_Pales_Military_BlockDrillship\"] == true";
        inj.AddNode(Line("ReinhartBlockade", Reinhart,
            "\"Your warships have my drillship hemmed in as we speak, King Romus. Forgive me if I don't take your word on where " +
            "this war of yours ends.\"", Next("R1", "R1Blockade", "R2", "R3"), conversant: true, condition: blockade));
        inj.AddNode(Line("ReinhartFriendly", Reinhart,
            "\"Pales and Rizia have settled our peace, King Romus, and I mean to hold to it. Just keep this war inside Zille, " +
            "where it belongs, and far away from my border.\"", Next("R1", "R2", "R3"), conversant: true, condition: $"not ({blockade}) and ({palesFriendly})"));
        inj.AddNode(Line("Reinhart1", Reinhart,
            "\"And once Rizia has swallowed Zille, King Romus? Should Pales start counting down its own days too?\"", Next("R1", "R2", "R3"),
            conversant: true, condition: $"not ({blockade}) and not ({palesFriendly})"));
        inj.AddNode(Choice("R1", "\"My quarrel is with Wehlen, Duke Reinhart, not Pales.\"", Next("Suspend"), condition: $"not ({blockade})"));
        inj.AddNode(Choice("R1Blockade", "\"Those ships are holding a lawful Rizian claim, Duke Reinhart, not staging an invasion.\"", Next("R1Blockade2"),
            condition: blockade));
        inj.AddNode(Line("R1Blockade2", Narrator,
            "Reinhart let out a dry bark of a laugh. At my elbow, Laurento stared up at the ceiling as though the dome's plasterwork " +
            "demanded urgent study.",
            Next("Suspend")));
        inj.AddNode(Choice("R2", "\"That rests in your hands, Reinhart.\"", Next("Suspend")));
        inj.AddNode(Choice("R3", "I ignored him.", Next("Suspend"), menu: "Ignore him."));

        // --- suspension and the press ---
        inj.AddNode(Line("Suspend", Nines,
            "\"I am suspending this session. The Security Committee will gather in emergency sitting within the hour. All delegations " +
            "will clear the floor now.\"",
            Next("SideDoor"), script: "PlaySoundEffect(\"GavelBang\");"));
        inj.AddNode(Line("SideDoor", Narrator,
            "Security guards were already pushing down the aisles. Laurento caught my elbow and hurried me toward a side exit " +
            "before the pack could close in.",
            Next("Saltana0", "Note"), script: "PlayLoopedMusic(\"R_Stress\",\"R_Stress_Loop\");"));
        // If the King's speech never reached the Trade Zone, Saltana asks him in the corridor, so Turn 5's MITZ board has its answer.
        const string mitzUnspoken = "Variable[\"RiziaDLCIsolated.Turn04_ANSpeech_Morella\"] ~= true and Variable[\"RiziaDLC.Diplomacy_Morella_ANSpeech_SideWith\"] ~= true " +
                                    "and Variable[\"RiziaDLC.Diplomacy_Morella_ANSpeech_SideAgainst\"] ~= true";
        inj.AddNode(Line("Saltana0", Narrator,
            "Just past the side door, Alma Saltana blocked the corridor with her arms crossed and a lone aide hovering at her " +
            "shoulder.",
            Next("Saltana1"), condition: mitzUnspoken));
        inj.AddNode(Line("Saltana1", Saltana,
            "\"I won't keep you long. I imagine your schedule just filled right up.\"", Next("Saltana2"), conversant: true));
        inj.AddNode(Line("Saltana2", Saltana,
            "\"Still, I came to Konstantium to ask the Alliance about the Meftiem, and you dodged me. Starting a war does not " +
            "bury the question. Where does Rizia stand on the Trade Zone?\"", Next("M1", "M2", "M3")));
        inj.AddNode(Choice("M1", "\"With Morella. What comes out of the Meftiem ought to belong to the workers who mine it.\"", Next("M1a"),
            script: "Variable[\"RiziaDLC.Diplomacy_Morella_ANSpeech_SideWith\"] = true; " +
                    "Variable[\"RiziaDLC.Diplomacy_Morella_NegotiatingPower\"] = (Variable[\"RiziaDLC.Diplomacy_Morella_NegotiatingPower\"] or 0) + 2; " +
                    "Variable[\"RiziaDLCIsolated.Turn04_ANSpeech_Morella\"] = true;"));
        inj.AddNode(Line("M1a", Saltana,
            "\"Maybe there is more to you than a monarch who redraws maps with tanks. We will find out at the Meftiem.\"", Next("SaltanaGone")));
        inj.AddNode(Choice("M2", "\"The Trade Zone stays as it is, Prime Minister. Rizia will not gut it for Morella or anyone " +
                                 "else.\"", Next("M2a"),
            script: "Variable[\"RiziaDLC.Diplomacy_Morella_ANSpeech_SideAgainst\"] = true; " +
                    "Variable[\"RiziaDLC.Diplomacy_Lespia_NegotiatingPower\"] = (Variable[\"RiziaDLC.Diplomacy_Lespia_NegotiatingPower\"] or 0) + 1; " +
                    "Variable[\"RiziaDLCIsolated.Turn04_ANSpeech_Morella\"] = true;"));
        inj.AddNode(Line("M2a", Saltana,
            "\"Take your own land back at gunpoint and keep a fist in ours. Well, nobody can accuse you of inconsistency.\"", Next("SaltanaGone")));
        inj.AddNode(Choice("M3", "\"We can talk trade once the shooting stops.\"", Next("M3a"),
            script: "Variable[\"RiziaDLCIsolated.Turn04_ANSpeech_Morella\"] = true;"));
        inj.AddNode(Line("M3a", Saltana,
            "\"The board meets next month, war or no war. I'll expect an answer by then.\"", Next("SaltanaGone")));
        inj.AddNode(Line("SaltanaGone", Narrator,
            "She shifted aside just enough to let us through, her aide already scratching notes.", Next("Note")));
        inj.AddNode(Line("Note", Narrator,
            "Further down the hall, a young Lespian aide clipped past our shoulders. Before his footsteps faded, a folded slip " +
            "sat in Laurento's palm.",
            Next("NoteRead")));
        inj.AddNode(Line("NoteRead", Esquibel, "\"Prime Minister Alvarez.\"", Next("NoteRead_n")));
        inj.AddNode(Line("NoteRead_n", Narrator, "Laurento read the lines twice before handing it over.", Next("NoteRead_s")));
        inj.AddNode(Line("NoteRead_s", Esquibel,
            "\"'Lespia is ready to discuss practical arrangements. Discreetly.' That man never pours a drink for free.\"",
            Next("NoteGas", "NoteMitz", "NoteFavor")));
        const string ownsAureus = "Variable[\"RiziaDLC.Diplomacy_Pales_GasField_Buy\"] == true and Variable[\"RiziaDLC.Diplomacy_Pales_GasField_BuyCancelled\"] ~= true";
        const string noItzPromise = "Variable[\"RiziaDLC.Diplomacy_Lespia_PromiseITZSupport\"] ~= true";
        inj.AddNode(Line("NoteGas", Esquibel,
            "\"And I know what the bill will be. We beat LesPower to the Aureus field, and he has coveted that gas ever since " +
            "the Duke came to us.\"",
            Next("N1", "N2"), condition: ownsAureus));
        inj.AddNode(Line("NoteMitz", Esquibel,
            "\"Hardly a mystery what he wants. Lespia still has no promise on the Meftiem, and the board sits next month.\"",
            Next("N1", "N2"), condition: $"not ({ownsAureus}) and {noItzPromise}"));
        inj.AddNode(Line("NoteFavor", Esquibel,
            "\"He already holds your word on the Meftiem. Whatever favor he intends to collect next, he is probably still inventing " +
            "it.\"",
            Next("N1", "N2"), condition: $"not ({ownsAureus}) and not ({noItzPromise})"));
        inj.AddNode(Choice("N1", "\"Burn it. I am not fighting a war with Lespia's hands in my pockets.\"", Next("PressWarning"),
            script: $"Variable[\"{VarLespianNote}\"] = \"burned\";"));
        inj.AddNode(Choice("N2", "\"Pocket it. A crooked ally is still an ally in wartime.\"", Next("PressWarning"),
            script: $"Variable[\"{VarLespianNote}\"] = \"kept\";"));
        inj.AddNode(Line("PressWarning", Esquibel,
            "\"Thirty seconds until every lens in Konstantium is shoved in your face, Your Majesty. What line do I give them?\"", Next("Press1", "Press2")));
        inj.AddNode(Choice("Press1", "\"Leave them to me. A king does not hide behind aides.\"", Next("Flashbulbs")));
        inj.AddNode(Choice("Press2", "\"Give them one line: Rizia is taking back what is hers, and nothing else.\"", Next("Car"),
            script: $"Variable[\"{VarPressStatement}\"] = \"brief\";"));
        inj.AddNode(Line("Flashbulbs", Narrator,
            "The doors swung open onto a blinding wash of flashbulbs. \"Your Majesty, is Rizia at war?\" \"Did Rumburg sign off " +
            "on this?\" \"What happens to the Wehzeks in Zille?\"",
            Next("Q1", "Q2", "Q3"), script: "PlaySoundEffect(\"CameraShutter\");"));
        inj.AddNode(Choice("Q1", "\"Rizia marches against Wehlen's army, and against no one else.\"", Next("Car"),
            script: $"Variable[\"{VarPressStatement}\"] = \"occupier\";"));
        inj.AddNode(Choice("Q2", "\"No Wehzek family in Zille has anything to fear under the Rizian crown. That is my word.\"", Next("Car"),
            script: $"Variable[\"{VarPressStatement}\"] = \"assurance\";"));
        inj.AddNode(Choice("Q3", "I kept my jaw shut and shouldered past them.", Next("Car"), menu: "Push through without a word.",
            script: $"Variable[\"{VarPressStatement}\"] = \"silent\";"));

        // --- the ride out ---
        inj.AddNode(Line("Car", Narrator,
            "Before the car door shut, Laurento had the telephone clamped to his ear. Only clipped words reached me.",
            Next("Car_s"), script: "PlayLoopedMusic(\"R_Uncertainty\",\"R_Uncertainty_Loop\");"));
        inj.AddNode(Line("Car_s", Esquibel, "\"Mobilization... The border... Mave Nortus.\"", Next("CarLook")));
        // He is the foreign minister, and he learned of the war at the same moment as every other delegation in the hall.
        inj.AddNode(Line("CarLook", Narrator,
            "Between calls, he rested the heavy receiver across his knees and held my gaze without blinking.", Next("CarLaurento")));
        inj.AddNode(Line("CarLaurento", Esquibel,
            "\"Allow me one observation before that bell goes off again, Your Majesty. I found out my country was at war in the " +
            "exact same breath as the delegate from Kyrute.\"",
            Next("CarLaurento2")));
        inj.AddNode(Line("CarLaurento2", Esquibel,
            "\"By morning, every ambassador we have will swear on his honor that none of this was planned. For once they will " +
            "be telling the truth, and not a soul will believe them.\"",
            Next("K1", "K2", "K3")));
        inj.AddNode(Choice("K1", "\"You know very well you would have talked me out of it, Laurento.\"", Next("K1a"),
            script: $"Variable[\"{VarLaurentoCar}\"] = \"talkedout\";"));
        inj.AddNode(Line("K1a", Esquibel, "\"I would certainly have tried, Your Majesty. That is what you pay me for.\"", Next("GeneralStaff")));
        inj.AddNode(Choice("K2", "\"Smolak picked this stage, Laurento. I met him on it.\"", Next("K2a"),
            script: $"Variable[\"{VarLaurentoCar}\"] = \"stage\";"));
        inj.AddNode(Line("K2a", Esquibel,
            "\"He chose it well, then. He walked into that hall as the injured party, and he walked out of it the same way.\"", Next("GeneralStaff")));
        inj.AddNode(Choice("K3", "\"Fair enough. You deserved to hear it from me before the chamber did.\"", Next("K3a"),
            script: $"Variable[\"{VarLaurentoCar}\"] = \"sorry\";"));
        inj.AddNode(Line("K3a", Esquibel, "\"I appreciate that, Your Majesty. Next time, a day's warning would be nice. Even an " +
                                          "hour.\"", Next("GeneralStaff")));
        inj.AddNode(Line("GeneralStaff", Esquibel,
            "\"The General Staff will meet us in Porte Drazon, Your Majesty. They have already pulled the maps out and begun drafting " +
            "plans.\"", Next("EnvoysIntro", "Receiver")));
        inj.AddNode(Line("EnvoysIntro", Narrator, "Laurento paused, his hand tightening on the receiver.", Next("Envoys"),
            condition: "Variable[\"RiziaDLC.Decision_Turn03_DiplomaticEnvoy_Wehlen\"] == true"));
        inj.AddNode(Line("Envoys", Esquibel,
            "\"My people in Wraclawitz, Your Majesty. The mission we sent up this winter was sitting right inside their Foreign " +
            "Ministry when you spoke. Word just reached me: they are being driven to the border as we speak.\"", Next("Receiver"),
            condition: "Variable[\"RiziaDLC.Decision_Turn03_DiplomaticEnvoy_Wehlen\"] == true"));
        inj.AddNode(Line("Receiver", Narrator,
            "The telephone rang again. Laurento listened for a moment, then held the receiver out to me.",
            Next("Receiver_s"), script: "PlaySoundEffect(\"PhoneRingPickUp\");"));
        inj.AddNode(Line("Receiver_s", Esquibel, "\"The Queen Mother, Your Majesty.\"", Next("Estela1")));
        inj.AddNode(Line("Estela1", Estela,
            "\"I caught it over the radio, darling. The whole palace heard you. Even the maids are weeping down in the kitchens.\"", Next("EstelaHurt"), conversant: true));
        inj.AddNode(Line("EstelaHurt", Estela,
            "\"Your father made plenty of blunders in his time, Romus, and still he never left me to hear of them over the wireless.\"",
            Next("EstelaStab", "Estela2")));
        inj.AddNode(Line("EstelaStab", Estela,
            "\"When I told you to smile, preach unity and stick a knife in their back, I didn't mean on stage in front of the " +
            "whole Alliance. Still, I won't pretend I'm not delighted.\"", Next("Estela2"), condition: "Variable[\"RiziaDLCIsolated.Turn04_EstelaTalk_Wehlen\"] == true"));
        inj.AddNode(Line("Estela2", Estela,
            "\"Valero handed Zille over to buy himself a friend, then spent twenty-five years whispering to himself that it was " +
            "only a loan. It was past time somebody knocked to collect.\"", Next("Estela3")));
        inj.AddNode(Line("Estela3", Estela,
            "\"Bring me home, Romus. Bring every last one of them home.\"", Next("E1", "E2", "E3")));
        inj.AddNode(Choice("E1", "\"You have my word, Mother. I will.\"", Next("Cable")));
        inj.AddNode(Choice("E2", "\"Don't make this about our old house, Mother. This is for Rizia.\"", Next("Cable")));
        inj.AddNode(Choice("E3", "\"Just pray it ends fast, Mother.\"", Next("Cable")));
        inj.AddNode(Line("Cable", Esquibel, "\"One last wire, Your Majesty.\"", Next("Cable_n")));
        inj.AddNode(Line("Cable_n", Narrator, "Laurento held up a telegram sheet.", Next("Cable_s")));
        inj.AddNode(Line("Cable_s", Esquibel,
            "\"Thornbourgh. The Queen must have sent it the second the news hit her desk.\"",
            Next("CableRead")));
        inj.AddNode(Line("CableRead", Narrator,
            "He read it in his flattest diplomat's voice, and by line two he was fighting a grin.", Next("Cable2", "Cable2Half", "Cable2NoEmbargo")));
        inj.AddNode(Line("Cable2", Beatrice,
            "\"Romus, my dear. The wireless informs me you have started a war. Really, one prefers to hear family news before " +
            "the papers print it. Rumburg is behind you, naturally, and we cut off Smolak's oil months ago, so spare yourself " +
            "the plea. Do wrap it up briskly. Dragged-out wars bleed treasuries dry, and they are uglier still on thrones.\"", Next("Cable3"), condition: SupplyWar.LuaOilCut));
        inj.AddNode(Line("Cable2Half", Beatrice,
            "\"Romus, my dear. The wireless informs me you have started a war. Really, one prefers to hear family news before " +
            "the papers print it. Rumburg is behind you, naturally. We cut our imports of Smolak's oil in half months ago at your " +
            "asking, and I expect you are coming for the other half now. Ring me once you are done making speeches.\"", Next("Cable3"), condition: SupplyWar.LuaOilHalved));
        inj.AddNode(Line("Cable2NoEmbargo", Beatrice,
            "\"Romus, my dear. The wireless informs me you have started a war. Really, one prefers to hear family news before " +
            "the papers print it. Rumburg is behind you, naturally. We are still buying Smolak's oil, which I imagine you will " +
            "be eager to discuss. Ring me once you are done making speeches.\"", Next("Cable3"), condition: $"not ({SupplyWar.LuaOilCut}) and not ({SupplyWar.LuaOilHalved})"));
        inj.AddNode(Line("Cable3", Esquibel, "\"Even a war cannot dent Her Majesty's wit.\"", Next("Cable3_n")));
        inj.AddNode(Line("Cable3_n", Narrator, "Laurento creased the telegram shut.", Next("Cable3_s")));
        inj.AddNode(Line("Cable3_s", Esquibel, "\"Still, she is in our corner, and Valgsland will know it by sunrise.\"",
            Next("C1", "C2")));
        inj.AddNode(Choice("C1", "\"Wire her back. Tell her Rizia will not forget who stood by us.\"", Next("Rain"),
            script: $"Variable[\"{VarRumburgCable}\"] = \"grateful\";"));
        inj.AddNode(Choice("C2", "\"Send word I will call from Porte Drazon. She and I have plenty to settle.\"", Next("Rain"),
            script: $"Variable[\"{VarRumburgCable}\"] = \"careful\";"));
        inj.AddNode(new ConversationNode(
            name: P + "Rain",
            text: "Rain streaked the car glass again. By the time we reached the airfield, it was coming down in sheets.",
            speakerSelector: new CharacterNameSelector(Narrator),
            // Skip vanilla [755] but keep what it does: it enables the three AN news items of the day. In a war game their texts are
            // rewritten (WorldPress.OnStep), so the flags are set here on purpose. Then the protocol flag ([815]) and vanilla's End().
            // The vanilla protest reports ([805]-[812], "in the weeks since Smolak's AN announcement") are stale on the day war is
            // declared; EarlyT4 files wartime reports on the ATA and Su Omina in Zille instead.
            luaScript: "PlayCustomMapMusic(\"Rizia_Map_Music_Tense\"); PlaySoundEffect(\"Rain\"); " +
                       "Variable[\"RiziaDLCSupport.News_Turn04_RH_ZilleAnnouncement\"] = true; " +
                       "Variable[\"RiziaDLCSupport.News_Turn04_G_AN_WehlenAnnouncement\"] = true; " +
                       "Variable[\"RiziaDLCSupport.News_Turn04_G_AN_Hegel\"] = true;",
            nextNodes: new ConversationNodeSelector[] { new ConversationNodeArticyIDSelector(VanillaProtocolAndEnd) }));

        foreach (ConversationNode n in Extra)
        {
            inj.AddNode(n);
        }

        foreach (ConversationNode n in inj.Nodes)
        {
            LuaLint.Record(n.Name, n.LuaCondition, n.LuaScript);
        }

        inj.Register();
        Core.Log.Msg("Registered the AN declaration-of-war branch (Turn 4, Konstantium).");
    }

    // [815] sets RiziaDLC.Situation_Diplomacy_AN_ThreatMitigationProtocol and leads to End().
    private const string VanillaProtocolAndEnd = "0x0100006500009E70";

    private static ConversationNodeHook Gate(string articyId) =>
        new(new ConversationNodeArticyIDSelector(articyId), HookMode.ConditionGated);

    private static ConversationNodeSelector[] Next(params string[] names) =>
        names.Select(n => (ConversationNodeSelector)new ConversationNodeModdedNameSelector(P + n)).ToArray();

    /// <summary>Continuation nodes of long lines (split like Talk.Line does), added to the injection in Register.</summary>
    private static readonly List<ConversationNode> Extra = new();

    private static ConversationNode Line(string name, string speaker, string text, ConversationNodeSelector[] next,
        bool conversant = false, string sequence = null, string condition = null, string script = null)
    {
        List<string> parts = Talk.SplitSpeech(text);
        for (int i = 1; i < parts.Count; i++)
        {
            Extra.Add(new ConversationNode(
                name: $"{P}{name}_p{i + 1}",
                text: parts[i],
                speakerSelector: new CharacterNameSelector(speaker),
                nextNodes: i == parts.Count - 1 ? next : Next($"{name}_p{i + 2}")));
        }

        return new(
            name: P + name,
            text: parts[0],
            speakerSelector: new CharacterNameSelector(speaker),
            sequence: Wait(sequence),
            luaScript: LuaFix.Rewrite((conversant ? $"AddConversant(\"{speaker}\"); " : string.Empty) + script),   // vanilla Rizia adds conversants in Lua, quoted
            luaCondition: LuaFix.Rewrite(condition),
            nextNodes: parts.Count > 1 ? Next($"{name}_p2") : next);
    }

    // A node with its own sequence replaces the default one, which is what waits for the player to click on.
    // Vanilla ends such sequences with WaitForMessage(Continue); without it the next line shows at once.
    private static string Wait(string sequence) =>
        string.IsNullOrEmpty(sequence) ? sequence : sequence.TrimEnd().TrimEnd(';') + "; WaitForMessage(Continue);";

    // The conversation's default actor here is a technical actor, not the King, so choices must name him
    // explicitly or the game plays them as ordinary lines. Action choices use the italic narration actor.
    private static ConversationNode Choice(string name, string text, ConversationNodeSelector[] next, string menu = null, string script = null,
        string condition = null) =>
        new(name: P + name, text: text, menuText: menu, luaScript: LuaFix.Rewrite(script), nextNodes: next, luaCondition: LuaFix.Rewrite(condition),
            speakerSelector: new CharacterNameSelector(menu != null && !text.StartsWith("\"") ? RomusAction : Romus));
}
