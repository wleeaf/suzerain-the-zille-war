using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.LK;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// Turn 8 for a Rizia that went to war over Zille. The war is always over by now (liberated, divided or lost); the "Ongoing"
/// texts below are kept for completeness but never play.
/// - the airship talks with Smolak (c424) are replaced by one meeting per outcome: a prisoner exchange on the Kreleck ferry,
///   an armistice commission (Zille city ours, with or without Auremina), or Smolak's terms in Wraclawitz;
/// - the security brief (c409) skips the peacetime Zille contingency plan for a post-war brief: the armistice line or the
///   occupation, the Lespia evidence, Héctor Ramiro in the Lespian consulate of a Zille city we hold, the Auremina gold;
///   it starts both where vanilla's Zille half starts (891) and where the evidence discussion joins it (878);
/// - the Alliance of Nations session (c401) gets its Zille item back as Smolak's resolution, with a roll-call vote (no
///   reparations demanded if the King already paid them in Wraclawitz); Smolak can open the sanctions debate (c402); Van
///   Hoorten's Heljiland plea (c403) becomes a mirror;
/// - Alvarez (c423) remembers what Lespia did in the war and what it was paid, and the Caleqabiz offers follow the island's
///   war-time status (naval rights or a fifty-year lease);
/// - lines that assume a treaty or a handover are swapped in the council (c589), Rusty's call (c416), the House of
///   Delegates (c422), Hugo (c413, c593), Lucita (c414) and the wedding (c417). AuditT8 has the rest of the line-by-line pass.
/// </summary>
internal static class LateT8
{
    private const string AN = "Rizia/Turn 8/FPnT_ANSession";
    private const string Sanctions = "Rizia/Turn 8/Sanctions";
    private const string Heljiland = "Rizia/Turn 8/Heljiland Dispute";
    private const string Brief = "Rizia/Turn 8/SnO_SecurityBriefAndZille";
    private const string AlvarezVisit = "Rizia/Turn 8/FPnT_AlvarezVisit";
    private const string Council = "Rizia/Turn 8/FOREIGNAFFAIRS/FOREIGNAFFAIRS Conversation";
    private const string Rusty = "Rizia/Turn 8/RustyCall";
    private const string Hod = "Rizia/Turn 8/A_HouseOfDelegates3";
    private const string Wedding = "Rizia/Turn 8/A_RoyalWedding";
    private const string HugoLeaves = "Rizia/Turn 8/A_HugoLeaves";
    private const string HugoConfronts = "Rizia/Turn 8/HugoConfronts/HugoConfronts Conversation";
    private const string NightBefore = "Rizia/Turn 8/P_NightBeforeWedding";
    private const string SmolakConv = "ZilleWar/Late/SmolakT8";

    private const string Smolak = "Wiktor Smolak (R)";
    private const string Nines = "Ephraim Nines (R)";
    private const string Hegel = "Emmerich Hegel (R)";
    private const string Laurento = "Laurento Esquibel";
    private const string Alvarez = "Patricio Alvarez (R)";
    private const string Hugo = "Hugo Toras";
    private const string Narr = Talk.Narrator;
    private const string R = Talk.Romus;

    public const string VarAgnolia = "ZilleWar.Late_AgnoliaSympathy";
    public const string VarLespiaAccused = "ZilleWar.Late_LespiaAccused";
    public const string VarRamiro = "ZilleWar.Late_Ramiro";                 // "seized" | "released" | "sealed"
    public const string VarGold = "ZilleWar.Late_AureminaGold";             // "rrg" | "crown" | "sazon"
    public const string VarOccupation = "ZilleWar.Late_Occupation";         // "martial" | "amnesty" | "generals"
    public const string VarANResult = "ZilleWar.Late_ANResult";             // "passed" | "failed"
    public const string VarPrisoners = "ZilleWar.Late_Prisoners";           // "released" | "ransomed" | "held" | "exchanged"
    public const string VarTerms = "ZilleWar.Late_SmolakTerms";             // "paid" | "refused" | "line" | "rebuild"
    public const string VarEstelaHome = "ZilleWar.Late_EstelaHomeTaken";
    public const string VarSmolakT8 = "ZilleWar.Late_SmolakT8Offered";
    private const string VarAsked = "ZilleWar.Late_Asked";
    private const string VarVote = "ZilleWar.Late_ANVote";
    /// <summary>The Zille share of the AN financial sanctions (a negative per-turn Budget amount inside vanilla's
    /// Budget_Modifier_ANSanctions), so it can be added back when vanilla's sanctions debate (c402) assigns that variable.</summary>
    private const string VarANZille = "ZilleWar.Late_ANZilleSanction";
    /// <summary>House Sazon was given the Auremina mines (a House row: a script change to a House is erased at the next scene).</summary>
    private const string VarGoldSazon = "ZilleWar.Late_GoldSazon";
    /// <summary>Rusty's Turn 6 pledge: RRG paid six billion for first claim on the Auremina concession.</summary>
    private static readonly string Pledged = $"Variable[\"{SweepEarlyT6Home.VarRustyZilleGold}\"] == \"pledged\"";

    /// <summary>Mave Nortus, the border town, is still held by Wehlen after the armistice.</summary>
    private static readonly string MaveHeld = WarFlags.L(WarFlags.Occupied("Mave Nortus"));
    private static readonly string MaveOurs = WarFlags.LNot(WarFlags.Occupied("Mave Nortus"));
    /// <summary>Divided, and every Zille city Rizian: the Mave Nortus Treaty handed over the last one (Auremina).</summary>
    private static readonly string AllHeld = And(Part, Front.LWehzekExactly(Array.Empty<string>()));
    /// <summary>Some phase of the war took a Zille city (Zille, Auremina, Isor or Nanta), even if Wehlen took it back.</summary>
    private static readonly string EverTaken = $"Variable[\"{EarlyT7Diplomacy.VarAnyCityEverTaken}\"] == true";

    public static void Register()
    {
        foreach (string v in new[] { VarAgnolia, VarLespiaAccused, VarRamiro, VarGold, VarOccupation, VarANResult, VarPrisoners, VarTerms, VarEstelaHome, VarSmolakT8, VarANZille, VarGoldSazon })
        {
            Variables.Register(v);
        }

        Vanilla.Expose(VarGoldSazon);
        WarDecrees.AddRow("HouseOpinions_DialoguesTwelve", $"{VarGoldSazon} == true", "RiziaDLC.Country_HouseSazon += 1;");

        ConversationRegistry.RegisterConversation(SmolakConv);
        ZilleTreaty.Register();
        RegisterAnSession();
        RegisterSanctions();
        RegisterHeljiland();
        RegisterBrief();
        RegisterAlvarez();
        RegisterCouncil();
        RegisterRusty();
        RegisterHod();
        RegisterSmallScenes();
        RegisterSmolak();
    }

    public static void OnStep()
    {
        ZilleTreaty.OnStep();
        // After the war the treaty table is scheduled by ZilleTreaty (the turn after the war ends); this is only the
        // back-channel meeting for a war still running on Turn 8, which the state model rules out.
        if (!WarFlow.AtWar || LateState.Turn != 8 || LateState.Step < 11 || !LateState.Declared || Variables.GetBool(VarSmolakT8))
        {
            return;
        }

        string frag = "ZilleWar.Late_SmolakT8";
        if (GameState.StoryFragmentExistsInCurrentStep(frag))
        {
            return;
        }

        // After the war every outcome goes to the treaty table (ZilleTreaty); the old back-channel meeting only for a war still on.
        string conv = WarFlow.AtWar ? SmolakConv : ZilleTreaty.Conv;
        (string title, string sub) = WarFlow.AtWar ? ("A Line to Wraclawitz", "Railway siding, Mave Nortus")
            : LateState.Liberated ? ("The Treaty of Kreleck", "A Wehzek ferry, Strait of Kreleck")
            : LateState.Partial ? ("The Mave Nortus Treaty", Variables.GetBool(WarFlags.Occupied("Mave Nortus")) ? "Schoolhouse on the armistice line" : "Schoolhouse north of Mave Nortus")
            : ("The Terms of Wraclawitz", "Presidential Palace, Wraclawitz");
        try
        {
            GameState.AddCustomConversation(conv);
            GameState.AddCustomStoryFragment(new CustomConversationFragment(frag, SuzerainStoryPackInfo.Rizia, "Rizia_Country_Wehlen", title, sub,
                Il2Cpp.ConversationData.ConversationType.ForeignPolicyAndTrade, conv));
            Variables.Set(VarSmolakT8, true);
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Adding the Turn 8 Smolak meeting failed: {ex}");
        }
    }

    // ------------------------------------------------------------------ c401 the Alliance of Nations session

    private static string Rel(string country, params string[] states) =>
        "(" + string.Join(" or ", states.Select(s => $"Variable[\"RiziaDLC.CountryRelation_{country}_{s}\"] == true")) + ")";

    private static string Vote(string who) => $"ZilleWar.Late_V_{who}";

    private static void RegisterAnSession()
    {
        var t = new Talk(AN, "ZilleWar.Late.AN.");

        // The consulate files were published during the war: Rusty's evidence confirms what the chamber already read ([152] "Gasps").
        string filesOut = And(War, $"Variable[\"{SupplyWar.VarRamiro}\"] == \"publish\"");
        Swap(t, AN, "Evidence152", 152, new[] { 147 }, Narr, S.All(
            "One of my aides approached President Nines' podium with the evidence Rusty had given us. Few in the chamber looked " +
            "surprised. Most of them had read the files from Zille months ago."), new[] { "#154" }, when: filesOut);
        // the RRG nationalisation (c421 [8]): "Covering up Lespia's involvement in the Wehlen bombing was a huge favor"
        Vanilla.Require("Rizia/Turn 8/RRG Nationalization", 8, $"not ({filesOut})");

        // the arrival (declared from the podium; the balcony route follows)
        Swap(t, AN, "Foyer", 9, new[] { 7 }, Narr, when: AnDeclaration.LuaAtTheAn, s: new S(
            Ongoing: "I paused in the foyer, adjusting my cuffs. The last time I stood under this roof, I declared war from its " +
                     "podium. Nobody had forgotten. Half the passing delegations suddenly found the ceiling moldings riveting.",
            Lib: "I took in the foyer as camera bulbs popped near the doors. No leader here had filled more front pages this year " +
                 "than I had. Half the room stepped forward to shake my hand; the other half angled to be caught refusing.",
            Part: "I surveyed the foyer, catching stiff nods and quick glances away. The last time I stood in this hall, I declared " +
                  "war from its podium. Now the guns had stopped mid-stride, and no one knew what name to put on the wreckage.",
            Lost: "I stepped into the foyer and kept my eyes level. The last time I visited this building, I declared war from " +
                  "its podium. Over by the coat check, the Wehzek delegation broke into a loud laugh. I walked past without looking."),
            next: new[] { "#56" });
        // the second route: the King left Konstantium without declaring and declared war the next morning from Palas Rezna
        Swap(t, AN, "FoyerB", 9, new[] { 7 }, Narr, when: AnDeclaration.LuaFromBalcony, s: new S(
            Ongoing: "I slowed in the foyer to button my coat as conversations died two paces ahead of me. The last time I walked " +
                     "through these doors, I left without a declaration, then proclaimed war from my own balcony the next morning. " +
                     "Nobody had forgotten. Passing envoys studied their folders and the high arches with sudden, pious devotion.",
            Lib: "I took in the foyer as camera bulbs popped near the doors. No leader here had filled more front pages this year " +
                 "than I had. Half the room stepped forward to shake my hand; the other half angled to be caught refusing.",
            Part: "Cool nods followed me across the foyer, none lingering long enough to risk a handshake. The last time I stood " +
                  "in this hall, I said nothing of war, then declared it from my own balcony the next morning. Now the guns had " +
                  "stopped short of an answer, and not a soul in the room knew what to call the wreckage.",
            Lost: "I crossed the foyer with my jaw set, keeping my gaze straight ahead. The last time I left this building, I " +
                  "walked out without a declaration, only to make one at home the next morning. By the coat check, the Wehzek " +
                  "delegation burst into a loud laugh pitched for my ears. I held my stride and did not turn my head."),
            next: new[] { "#56" });

        // the Lespia evidence, before the session
        string published = "(Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement\"] == true or Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement_Rusty\"] == true)";
        Swap(t, AN, "Evidence98", 98, new[] { 100 }, Laurento, S.All(
            "\"If this gets out, the Alliance might finally see our war for what it was: a reckoning Lespia quietly arranged.\""),
            new[] { "#104", "#106", "Justify" }, when: "not " + published);
        Swap(t, AN, "Evidence98P", 98, new[] { 100 }, Laurento, S.All(
            "\"Now that the truth is in print, the Alliance might finally see our war for what it was: a reckoning Lespia quietly " +
            "arranged.\""),
            new[] { "#104", "#106", "Justify" }, when: published);
        t.Choice("Justify", "\"Then our war needs no apology. Let the hall hear it.\"", new[] { "#108" }, condition: War);
        Swap(t, AN, "Evidence102", 102, new[] { 101 }, Laurento, new S(Lib:
            "\"We hardly need it to keep Zille. Still, putting this out now would make President Smolak's speech today remarkably " +
            "awkward to deliver.\""),
            new[] { "#104", "#106" });
        Swap(t, AN, "Evidence120", 120, new[] { 122 }, R, S.All(
            "\"One move kills the sanctions and gags Smolak before he even reaches the podium. Two wins for the price of one.\""), new[] { "#124" });
        Swap(t, AN, "Speech169", 169, new[] { 168 }, R, new S(Lib:
            "\"Lespia struck the match in Zille. Wehlen hid behind the smoke to steal what was never theirs. Rizia merely came " +
            "in and put out the fire.\""),
            new[] { "#186" }, script: Set(VarLespiaAccused, "true"));
        Swap(t, AN, "Speech172", 172, new[] { 167 }, R, S.NotLib(
            "\"Lespia's bomb drove us straight into this war. Every grave in Zille, Rizian and Wehzek alike, belongs squarely " +
            "on Patricio Alvarez's books.\""),
            new[] { "#186" }, script: Set(VarLespiaAccused, "true") + Add("RiziaDLC.Diplomacy_Lespia_NegotiatingPower", -1));

        // Rusty's evidence at the podium: vanilla dates the bombing 1951 here and 1950 everywhere else (the mod's Ramiro coverage too)
        Swap(t, AN, "Proof153", 153, new[] { 154 }, R, S.All(
            "\"Before this assembly, I place conclusive proof that Lespia orchestrated the 1950 Friendship Day bombing.\""), new[] { "#165" });

        // the agenda always includes Zille in a war game
        t.Logic("Agenda1", new[] { "#139" }, condition: War, hooks: Talk.From(136));
        t.Logic("Agenda2", new[] { "#142" }, condition: War, hooks: Talk.From(143));

        // the Zille item: replaces "Zille Territory Issue" (c404)
        string conv = "AddConversant(\"Wiktor Smolak (R)\"); ";
        t.Logic("Item", new[] { "Open" }, condition: War, hooks: Talk.From(29),
            script: conv + Set(VarAsked, "false") + "PlayLoopedMusic(\"R_Impasse\",\"R_Impasse_Loop\");");
        t.Line("Open", Nines, "\"That brings us to the final item on today's docket: the situation in the Zille region. The floor " +
                              "belongs to the Republic of Wehlen.\"",
            new[] { "On1", "Lib1", "Part1", "Part1B", "Lost1" });

        // Smolak's speech, one per outcome
        t.Line("On1", Narr, "President Smolak reached the podium before Nines finished his sentence. He had not bothered with " +
                            "notes.", new[] { "On2", "On2B" }, condition: Ongoing);
        t.Line("On2", Smolak, "\"Dear fellow leaders! Only a year ago, right here behind this microphone, the King of Rizia declared " +
                              "war on my country. In a temple built for peace!\"", new[] { "On3" }, condition: AnDeclaration.LuaAtTheAn);
        t.Line("On2B", Smolak, "\"Dear fellow leaders! Just a year ago, the King of Rizia sat right here in this hall and heard " +
                               "me out. The very next morning? He strolls onto his grand palace balcony and declares war on my " +
                               "country. Not a single word more to this assembly!\"",
            new[] { "On3" }, condition: AnDeclaration.LuaFromBalcony);
        t.Line("On3", Smolak, "\"Ever since, good Wehzek boys have been bleeding in Zille. Twenty-five years Wehlen kept that " +
                              "province safe, while Rizia couldn't even guard its own King at a parade!\"", new[] { "On4" });
        t.Line("On4", Smolak, "\"Wehlen asks this Alliance for an immediate ceasefire along the line our armies hold tonight, " +
                              "with observers to keep it honest. Everyone here knows I respect the rule of law. Let us see if " +
                              "the King of Rizia does too.\"", new[] { "Reply" });

        t.Line("Lib1", Narr, "President Smolak dragged his feet to the podium, wearing the heavy face of a man burying something " +
                             "expensive.", new[] { "Lib2" }, condition: Lib);
        t.Line("Lib2", Smolak, "\"Dear fellow leaders, you all know Wiktor Smolak. I am not a whiner.\"", new[] { "Lib3", "Lib3T" });
        t.Line("Lib3", Smolak, "\"Yet Rizian tanks rolled over a Wehzek province, chased Wehzek families out of their own doors, " +
                               "and this Alliance sat on its hands. Not a word! Tell me, what good is this grand hall if not for " +
                               "this?\"", new[] { "Lib4" },
            condition: $"{V(ZilleTreaty.VarPeace)} ~= true");
        t.Line("Lib3T", Smolak, "\"Yet a province that lived under our flag for twenty-five years fell to Rizian tanks while this " +
                                "Alliance sat mute. Not a peep! Now you get a treaty to read instead.\"", new[] { "Lib4T", "Lib4G", "Lib4Gas" },
            condition: $"{V(ZilleTreaty.VarPeace)} == true");
        t.Line("Lib4", Smolak, "\"Wehlen asks this Alliance to condemn Rizia's occupation of Zille and put the lawful administration " +
                               "back in charge until a proper settlement is reached.\"", new[] { "Reply" },
            condition: $"{V(ZilleTreaty.VarPeace)} ~= true");
        // a treaty was signed on the Kreleck ferry before this session (ZilleTreaty): Wehlen keeps its word, and asks for a record
        t.Line("Lib4T", Smolak, "\"Wehlen signed a treaty, and unlike some people in this room, Wehlen keeps its word. All I ask " +
                                "is that you condemn the war that forced my pen, before the next small country gets the same lesson.\"", new[] { "Reply" },
            condition: $"{V(ZilleTreaty.VarPeace)} == true and {V(ZilleTreaty.VarThreat)} ~= \"gas\" and {V(ZilleTreaty.VarThreat)} ~= \"missiles\"");
        t.Line("Lib4G", Smolak, "\"Wehlen signed a treaty, and we keep our word. Still, you deserve to hear how that ink got dry. " +
                                "The King of Rizia looked me in the eye across the table and promised to rain Derdian missiles " +
                                "on Wraclawitz. Condemn that, if your conscience works at all.\"", new[] { "Reply" },
            condition: $"{V(ZilleTreaty.VarPeace)} == true and {V(ZilleTreaty.VarThreat)} == \"missiles\"");
        t.Line("Lib4Gas", Smolak, "\"Wehlen signed a treaty, and we keep our word. Still, this hall deserves to know what bought " +
                                  "my signature. The King of Rizia sat right across from me and swore he would pack Rumburgian " +
                                  "nerve agent into Derdian missiles and drop them on Wraclawitz. Hundreds of thousands of souls. " +
                                  "If this building condemns anything on earth, condemn that.\"", new[] { "Reply" },
            condition: $"{V(ZilleTreaty.VarPeace)} == true and {V(ZilleTreaty.VarThreat)} == \"gas\"");

        t.Line("Part1", Narr, "President Smolak marched to the podium with a rolled map of Zille tucked under his arm, the ceasefire " +
                              "line slashed across it in red pencil.", new[] { "Part2", "Part2B" },
            condition: And(Part, $"not ({BorderTreaty})"));
        // the Mave Nortus Treaty made the line a border before this session
        t.Line("Part1B", Narr, "President Smolak marched to the podium with a rolled map of Zille tucked under his arm, the new " +
                               "border slashed across it in red pencil.", new[] { "Part2", "Part2B" },
            condition: And(Part, BorderTreaty));
        // the King threatened Wraclawitz at the treaty table (ZilleTreaty): Smolak tells the Alliance before he asks for anything
        string missiles = $"{V(ZilleTreaty.VarThreat)} == \"missiles\"";
        string gas = $"{V(ZilleTreaty.VarThreat)} == \"gas\"";
        string noThreat = $"{V(ZilleTreaty.VarThreat)} ~= \"missiles\" and {V(ZilleTreaty.VarThreat)} ~= \"gas\"";
        t.Line("PartThM", Smolak, "\"Oh, and you ought to know how His Majesty negotiates. Across a table at Mave Nortus, he looked " +
                                  "me dead in the eye and promised to drop Derdian missiles on Wraclawitz.\"",
            new[] { "Part3", "Part3T" }, condition: missiles);
        t.Line("PartThG", Smolak, "\"Oh, and you ought to know how His Majesty negotiates. Across a table at Mave Nortus, he promised " +
                                  "to load Rumburgian nerve agent into Derdian missiles and rain them on Wraclawitz.\"", new[] { "Part3", "Part3T" }, condition: gas);
        t.Logic("PartDemand", new[] { "Part3", "Part3T" }, condition: noThreat);
        t.Line("Part2", Smolak, "\"His Majesty squats in Zille city behind a ditch full of rifles and calls it a glorious homecoming. " +
                                "Well, everything beyond those trenches is Wehzek, and Wehzek it stays.\"", new[] { "PartThM", "PartThG", "PartDemand" },
            condition: $"not ({BorderTreaty})");
        t.Line("Part2B", Smolak, "\"His Majesty squats in Zille city behind a border carved out by his tanks and calls it a glorious " +
                                 "homecoming. Well, everything on the far side is Wehzek, and Wehzek it stays.\"", new[] { "PartThM", "PartThG", "PartDemand" },
            condition: BorderTreaty);
        t.Line("Part3", Smolak, "\"Wehlen asks this Alliance to put observers on that line and state plainly that not a single " +
                                "border in South Merkopa has been moved by force. Not one!\"", new[] { "Reply" },
            condition: $"{V(ZilleTreaty.VarPeace)} ~= true");
        t.Line("Part3T", Smolak, "\"He and I signed a treaty and drew a border right across Zille. All Wehlen asks is for Alliance " +
                                 "observers to sit on it, so nobody tries shoving it again at gunpoint. Especially him.\"", new[] { "Reply" },
            condition: $"{V(ZilleTreaty.VarPeace)} == true");

        t.Line("Lost1", Narr, "The Wehzek benches erupted as President Smolak strolled to the podium. He basked in every clap " +
                              "before finally raising a hand for quiet.", new[] { "Lost2", "Lost2C", "Lost2S" }, condition: Lost,
            script: "PlaySoundEffect(\"AssemblyApplauseShouting\");");
        string paid = $"{V(VarTerms)} == \"paid\"";
        string unpaid = $"{V(VarTerms)} ~= \"paid\"";
        t.Line("Lost2", Smolak, "\"Dear fellow leaders! I once said I would have to drag King Romus to the bargaining table. In the end I had to drag him to the battlefield. But it was all worth it.\"", new[] { "LostThM", "LostThG", "LostDemand" },
            condition: $"not ({Ceasefire})");
        // the King sought the ceasefire himself: nobody dragged him anywhere (SupplyVoices sets Ceasefire_Terms only when the King
        // accepted Smolak's own offer, on Smolak's terms)
        string smolakCease = "Variable[\"ZilleWar.Ceasefire_Terms\"] == \"full\" or Variable[\"ZilleWar.Ceasefire_Terms\"] == \"reduced\" " +
                             "or Variable[\"ZilleWar.Ceasefire_Terms\"] == \"rights\"";
        t.Line("Lost2C", Smolak, "\"Dear fellow leaders! I once said I would have to drag King Romus to the bargaining table. In the end he came to it himself, with his hat in his hand. Zille is Wehzek, and I think we can all agree it was worth it.\"", new[] { "LostThM", "LostThG", "LostDemand" },
            condition: And(Ceasefire, $"not ({smolakCease})"));
        t.Line("Lost2S", Smolak, "\"Dear fellow leaders! I once said I would have to drag King Romus to the bargaining table. In the end I offered him peace, and he paid my price for it. Zille is Wehzek, and I think we can all agree it was worth it.\"", new[] { "LostThM", "LostThG", "LostDemand" },
            condition: And(Ceasefire, smolakCease));
        t.Line("LostThM", Smolak, "\"Oh, and let this Alliance hear how His Majesty bargains. Sitting in my own Wraclawitz, across " +
                                  "my table, he promised to drop Derdian missiles on my capital.\"",
            new[] { "Lost3", "Lost3Paid", "Lost3Rec" }, condition: missiles);
        t.Line("LostThG", Smolak, "\"Oh, and let this Alliance hear how His Majesty bargains. Sitting across my table in Wraclawitz, " +
                                  "he promised to pack Rumburgian nerve agent into Derdian missiles and drop them on my capital.\"", new[] { "Lost3", "Lost3Paid", "Lost3Rec" }, condition: gas);
        t.Logic("LostDemand", new[] { "Lost3", "Lost3Paid", "Lost3Rec" }, condition: noThreat);
        t.Line("Lost3", Smolak, "\"Wehlen asks this Alliance to stamp what our soldiers already proved: Zille is Wehzek. And Rizia " +
                                "ought to pay the bill for the war it started.\"", new[] { "Reply" },
            condition: $"{unpaid} and {V(ZilleTreaty.VarKind)} ~= \"recognized\"");
        // the King paid Smolak's bill in Wraclawitz (the Turn 8 meeting, before this session)
        t.Line("Lost3Rec", Smolak, "\"Wehlen asks only that you file what King Romus already signed in Wraclawitz. Zille is Wehzek, " +
                                   "with his royal flourish right at the bottom. I kept the pen he used. Might hang it over my " +
                                   "desk.\"",
            new[] { "Reply" }, condition: $"{V(ZilleTreaty.VarKind)} == \"recognized\"");
        t.Line("Lost3Paid", Smolak, "\"Wehlen asks only that you confirm what our soldiers already settled: Zille is Wehzek. As " +
                                    "for the damages, His Majesty kindly agreed to pay up, and I do love a prompt customer.\"",
            new[] { "Reply" }, condition: $"{paid} and {V(ZilleTreaty.VarKind)} ~= \"recognized\"");

        // the King's reply
        t.Logic("Reply", new[] { "Rep1", "Rep2", "Rep3", "Rep4", "Rep5", "Rep5C", "Rep7", "Rep6" });
        t.Choice("Rep1", "\"Your lease ran out and you stayed anyway. Rizia didn't invade; we came to collect our property.\"", new[] { "AfterReply" }, condition: And(NotLib, $"{V(ZilleTreaty.VarKind)} ~= \"recognized\""));
        t.Choice("Rep2", "\"Every grave in Zille is on your head, Smolak. You chose not to leave.\"", new[] { "AfterReply" }, condition: And(NotLib, $"not ({Lost})"));
        t.Choice("Rep3", "\"Zille was never yours to lose. The lease ran out, Wehlen stalled, and Rizia took back its own.\"", new[] { "AfterReply" }, condition: Lib);
        t.Choice("Rep4", "\"Renting a house does not put your name on the deed. Wehlen squatted in Zille so long it forgot who " +
                         "owned the land.\"", new[] { "AfterReply" }, condition: Lib);
        t.Choice("Rep5", "\"We lost a fight, not our title. The lease is dead today, and it will still be dead tomorrow.\"", new[] { "AfterReply" }, condition: And(Lost, $"not ({Ceasefire})", $"{V(ZilleTreaty.VarKind)} ~= \"recognized\""));
        t.Choice("Rep5C", "\"Rizia laid down its arms by its own choice, not on its knees. The lease is expired today, and it " +
                          "stays expired tomorrow.\"", new[] { "AfterReply" }, condition: And(Lost, Ceasefire, $"{V(ZilleTreaty.VarKind)} ~= \"recognized\""));
        t.Choice("Rep7", "\"I signed what Wraclawitz demanded. Even so, the lease is expired today, and it will stay expired tomorrow.\"", new[] { "AfterReply" },
            condition: And(Lost, $"{V(ZilleTreaty.VarKind)} == \"recognized\""));
        t.Choice("Rep6", "\"Ask Lespia who wired the bomb in Smolak Square. Someone bought this war long before I ever stepped " +
                         "to that podium.\"", new[] { "Rep6a" },
            condition: "Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement\"] == true or Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement_Rusty\"] == true",
            script: Set(VarLespiaAccused, "true") + Add("RiziaDLC.Diplomacy_Lespia_NegotiatingPower", -2));
        t.Line("Rep6a", Narr, "Across the aisle, Prime Minister Alvarez suddenly found his fingernails fascinating. Not one Lespian " +
                              "delegate clapped for anything the rest of the afternoon.", new[] { "AfterReply" });
        t.Line("AfterReply", Laurento, "\"Good speech, Your Majesty. Just remember they vote on the war, not the rhetoric.\"", new[] { "Tally" });

        // the roll call
        // Hegel keeps Valgsland's name off the motion only if the King delivered what he promised him: Lespia out of the Meftiem.
        string hegel = $"if {Rel("Valgsland", "Friendly", "Allied")} or {SupplyWar.LuaHegelServed} then {V(Vote("Hegel"))} = 0 else {V(Vote("Hegel"))} = 1 end; ";
        string angry = $"(Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement\"] == true or Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement_Rusty\"] == true " +
                       $"or {V(VarLespiaAccused)} == true or {V(VarRamiro)} == \"seized\" or Variable[\"ZilleWar.Ramiro_Choice\"] == \"publish\" " +
                       $"or Variable[\"ZilleWar.Lespia_Withdrawn\"] == true or Variable[\"{SupplyWar.VarLespiaGrievance}\"] == true " +
                       $"or {Rel("Lespia", "Hostile", "Unfriendly")})";
        string helped = $"((Variable[\"ZilleWar.Lever_Lespia\"] or 0) > 0 or Variable[\"ZilleWar.Lespia_AllianceVote\"] == true or {Rel("Lespia", "Friendly", "Allied")})";
        string lespia = $"if {angry} then {V(Vote("Alvarez"))} = 1; {V(Vote("Walker"))} = 0 elseif {helped} then {V(Vote("Alvarez"))} = -1; {V(Vote("Walker"))} = -1 " +
                        $"else {V(Vote("Alvarez"))} = 0; {V(Vote("Walker"))} = 0 end; ";
        // Beatrice's last call promised "the proper things at the Alliance": only the insult about her sister (Rumburg_Insulted) or a
        // cold relation costs her vote; a plain refusal of her terms keeps it.
        string rumburg = $"if {Rel("Rumburg", "Hostile", "Unfriendly")} or Variable[\"ZilleWar.Rumburg_Insulted\"] == true then {V(Vote("Beatrice"))} = 0 else {V(Vote("Beatrice"))} = -1 end; ";
        string derdia = $"if {Rel("Derdia", "Hostile")} then {V(Vote("Azmal"))} = 1 else {V(Vote("Azmal"))} = -1 end; ";
        string bad = "Variable[\"RiziaDLC.Situation_Diplomacy_GlobalImage_Bad\"] == true";
        string morella = $"if {Rel("Morella", "Hostile", "Unfriendly")} or {bad} then {V(Vote("Saltana"))} = 1 elseif {Rel("Morella", "Friendly", "Allied")} then {V(Vote("Saltana"))} = -1 else {V(Vote("Saltana"))} = 0 end; ";
        string pales = $"if Variable[\"RiziaDLC.War_Pales_Won\"] == true then {V(Vote("Reinhart"))} = 9 " +
                       $"elseif Variable[\"RiziaDLC.Pales_War\"] == true or {Rel("Pales", "Hostile", "Unfriendly", "AtWar")} then {V(Vote("Reinhart"))} = 1 " +
                       $"elseif {Rel("Pales", "Friendly", "Allied")} then {V(Vote("Reinhart"))} = -1 else {V(Vote("Reinhart"))} = 0 end; ";
        string sordland = $"if {Rel("Sordland", "Friendly", "Allied")} and not ({bad}) then {V(Vote("Rayne"))} = 0 else {V(Vote("Rayne"))} = 1 end; ";
        string agnolia = $"if {V(VarAgnolia)} == true then {V(Vote("VanHoorten"))} = -1 else {V(Vote("VanHoorten"))} = 0 end; ";
        string sum = $"{V(VarVote)} = 1 + {V(Vote("Hegel"))} + 1 + {V(Vote("Azmal"))} + {V(Vote("Alvarez"))} + {V(Vote("Walker"))} + {V(Vote("VanHoorten"))} + " +
                     $"{V(Vote("Rayne"))} + {V(Vote("Saltana"))} + {V(Vote("Beatrice"))}; " +
                     $"if {V(Vote("Reinhart"))} ~= 9 then {V(VarVote)} = {V(VarVote)} + {V(Vote("Reinhart"))} end; ";
        string addAll = "AddConversant(\"Jorga Azmal\"); AddConversant(\"Patricio Alvarez (R)\"); AddConversant(\"Dwight Walker (R)\"); " +
                        "AddConversant(\"Maartin Van Hoorten (R)\"); AddConversant(\"Anton Rayne (R)\"); AddConversant(\"Axel Reinhart\"); " +
                        "AddConversant(\"Alma Saltana\"); AddConversant(\"Beatrice Livingston (R)\"); AddConversant(\"Emmerich Hegel (R)\"); " +
                        "AddConversant(\"Leon Malenyev (R)\"); ";
        t.Logic("Tally", new[] { "VoteIntro" }, script: hegel + lespia + rumburg + derdia + morella + pales + sordland + agnolia + sum + addAll);
        t.Line("VoteIntro", Narr, "President Nines tapped his gavel and opened the floor. Down the rows, each delegation stood " +
                                  "to call its vote on Wehlen's motion.", new[] { "V_Smolak" }, script: "PlaySoundEffect(\"GavelBang\");");
        t.Line("V_Smolak", Smolak, "\"Aye from Wehlen. Shocking, I know.\"", Roll("Hegel"));
        Delegate(t, "Hegel", Hegel, new[] { "V_Malenyev_Aye" });
        Delegate(t, "Malenyev", "Leon Malenyev (R)", Roll("Azmal"), alwaysAye: true);
        Delegate(t, "Azmal", "Jorga Azmal", Roll("Alvarez"));
        Delegate(t, "Alvarez", Alvarez, Roll("Walker"));
        Delegate(t, "Walker", "Dwight Walker (R)", Roll("VanHoorten"));
        Delegate(t, "VanHoorten", "Maartin Van Hoorten (R)", Roll("Rayne"));
        Delegate(t, "Rayne", "Anton Rayne (R)", Cat(Roll("Reinhart"), "V_Reinhart_skip"));
        Delegate(t, "Reinhart", "Axel Reinhart", Roll("Saltana"));
        t.Logic("V_Reinhart_skip", Roll("Saltana"), condition: $"{V(Vote("Reinhart"))} == 9");
        Delegate(t, "Saltana", "Alma Saltana", Roll("Beatrice"));
        Delegate(t, "Beatrice", "Beatrice Livingston (R)", new[] { "Count" });

        string removeAll = addAll.Replace("AddConversant", "RemoveConversant") + "RemoveConversant(\"Wiktor Smolak (R)\"); ";
        string passed = $"{V(VarVote)} > 0";
        t.Line("Count", Narr, "Above the stage, the tally board clacked down the columns. Before the last number flipped, the " +
                              "whole hall went dead quiet.", new[] { "Pass", "Fail" });
        t.Line("Pass", Nines, "\"The resolution carries.\"", new[] { "PassOn", "PassLib", "PassLibT", "PassPart", "PassPartB", "PassLost", "PassLostPaid" }, condition: passed, script: Set(VarANResult, "\"passed\"") + "PlaySoundEffect(\"VoteRoar\");");
        t.Line("Fail", Nines, "\"The resolution fails to carry.\"", new[] { "FailOn", "FailLib", "FailPart", "FailLost", "FailLostPaid" }, condition: $"not ({passed})", script: Set(VarANResult, "\"failed\"") + "PlaySoundEffect(\"VoteRoarNeutral\");");

        string weakSanctions = "Variable[\"RiziaDLC.Situation_Diplomacy_ANSanctions_Weak\"] = Variable[\"RiziaDLC.Situation_Diplomacy_ANSanctions_Weak\"] == true or Variable[\"RiziaDLC.Situation_Diplomacy_ANSanctions_Heavy\"] ~= true; ";

        // ongoing: a ceasefire call
        t.Line("PassOn", Nines, "\"The Alliance of Nations calls upon Rizia and Wehlen to cease fire at once along the current " +
                                "line of contact, overseen by Alliance observers.\"",
            new[] { "PassOnHub" }, condition: Ongoing);
        t.Logic("PassOnHub", new[] { "AcceptCease", "Defy" });
        t.Choice("AcceptCease", "\"We will respect the Alliance's ruling. Wire the front and tell the generals to hold fire.\"", new[] { "AcceptCease2" },
            script: Set(WarFlow.VarCeasefire, "true"));
        t.Line("AcceptCease2", Laurento, "\"Prudent, Your Majesty. And marvel of marvels, tomorrow's papers might even agree with " +
                                         "me.\"", new[] { "Close" });
        t.Choice("Defy", "\"Let them vote. We finish what we started.\"", new[] { "Defy2" }, cost: "-1 Budget Per Turn",
            script: weakSanctions + Add("RiziaDLC.Budget_Modifier_ANSanctions", -1) + Add(VarANZille, -1) + Add("RiziaDLC.Diplomacy_Valgsland_NegotiatingPower", -1));
        t.Line("Defy2", Laurento, "\"Then they will bill us for every single week of it, Your Majesty. Half the finance ministers " +
                                  "in this hall are already doing the sums.\"", new[] { "Close" });
        t.Line("FailOn", Smolak, "\"Fine! Wehlen will defend itself the way it always has: with nobody's help at all.\"", new[] { "Close" }, condition: Ongoing);

        // liberated: condemnation or silence
        t.Line("PassLib", Nines, "\"This Alliance formally condemns Rizia's use of force in Zille and calls for the prior administration " +
                                 "to be restored pending a settlement.\"",
            new[] { "PassLib2" }, condition: And(Lib, $"{V(ZilleTreaty.VarPeace)} ~= true"), script: weakSanctions + Add("RiziaDLC.Budget_Modifier_ANSanctions", -1) + Add(VarANZille, -1));
        t.Line("PassLibT", Nines, "\"This Alliance formally condemns the use of force in Zille, while taking note of the treaty " +
                                  "signed aboard the Kreleck ferry.\"",
            new[] { "PassLib2" }, condition: And(Lib, $"{V(ZilleTreaty.VarPeace)} == true"), script: weakSanctions + Add("RiziaDLC.Budget_Modifier_ANSanctions", -1) + Add(VarANZille, -1));
        t.Line("PassLib2", Laurento, "\"Paper without bayonets, Your Majesty. No one is marching into Zille over this. Still, " +
                                     "it will trail us into every foreign office for years, and our merchants will feel it.\"", new[] { "Close" });
        t.Line("FailLib", Nines, "\"The Alliance of Nations formally takes note of events in the Zille region.\"", new[] { "FailLib2" }, condition: Lib,
            script: Set("RiziaDLC.Situation_Diplomacy_AN_ThreatMitigationProtocol", "false"));
        t.Line("FailLib2", Laurento, "\"'Takes note.' In this building, Your Majesty, that is diplomatic code for 'keep it.'\"", new[] { "Close" });

        // divided: observers on the line
        t.Line("PassPart", Nines, "\"Alliance observers shall deploy along the Zille ceasefire line. For the record, this body " +
                                  "recognizes no border altered by force.\"",
            new[] { "PassPart2" }, condition: And(Part, $"{V(ZilleTreaty.VarKind)} ~= \"border\""));
        t.Line("PassPartB", Nines, "\"Alliance observers shall deploy along the Zille border. For the record, this body recognizes " +
                                   "no border altered by force.\"",
            new[] { "PassPart2" }, condition: And(Part, $"{V(ZilleTreaty.VarKind)} == \"border\""));
        t.Line("PassPart2", Laurento, "\"Observers on the line, and Zille city firmly on our side of it. We can live with that, " +
                                      "Your Majesty. Smolak will simply have to stomach it.\"", new[] { "Close" });
        t.Line("FailPart", Laurento, "\"No observers, then. The line is ours to guard, and his to probe. I would not cut the garrison in Zille city just yet.\"", new[] { "Close" }, condition: Part);

        // lost: reparations
        t.Line("PassLost", Nines, "\"This Alliance affirms Wehlen's administration of Zille and imposes financial penalties on " +
                                  "Rizia until compensation is settled.\"",
            new[] { "PassLost2" }, condition: And(Lost, unpaid), script: weakSanctions + Add("RiziaDLC.Budget_Modifier_ANSanctions", -2) + Add(VarANZille, -2));
        t.Line("PassLost2", Smolak, "\"Thank you, friends, thank you! Wehlen has a big heart. We will even let His Majesty pay " +
                                    "in installments.\"", new[] { "Close" });
        t.Line("FailLost", Smolak, "\"No? Suit yourselves. Wehlen knows how to collect its own debts.\"", new[] { "Close" }, condition: And(Lost, unpaid));
        t.Line("PassLostPaid", Nines, "\"The Alliance of Nations hereby affirms the Republic of Wehlen's administration of the " +
                                      "Zille region.\"", new[] { "PassLostPaid2" },
            condition: And(Lost, paid));
        t.Line("PassLostPaid2", Laurento, "\"We paid Smolak off in Wraclawitz, Your Majesty, and he turned it into a victory lap. " +
                                          "Small mercy, at least the Alliance didn't send a bill of its own.\"", new[] { "Close" });
        t.Line("FailLostPaid", Smolak, "\"No? Ah, who cares. Wehlen's check already cleared.\"", new[] { "Close" }, condition: And(Lost, paid));

        t.Logic("Close", new[] { "#6" }, script: removeAll);
        t.Register();
    }

    private static string[] Roll(string who) => new[] { $"V_{who}_Aye", $"V_{who}_Nay", $"V_{who}_Abs" };

    private static void Delegate(Talk t, string who, string speaker, string[] next, bool alwaysAye = false)
    {
        string v = V(Vote(who));
        if (alwaysAye)
        {
            t.Line($"V_{who}_Aye", speaker, "\"Aye.\"", next);
            return;
        }

        t.Line($"V_{who}_Aye", speaker, "\"Aye.\"", next, condition: $"{v} == 1");
        t.Line($"V_{who}_Nay", speaker, "\"Nay.\"", next, condition: $"{v} == -1");
        t.Line($"V_{who}_Abs", speaker, "\"Abstain.\"", next, condition: $"{v} == 0");
    }

    // ------------------------------------------------------------------ c402 sanctions: Smolak speaks first, Hegel names the war

    private static void RegisterSanctions()
    {
        // In a war game the Valgsland accusation also stands on the war alone (vanilla needs a bad image and a
        // hostile Valgsland; the Lespian one needs the Pales war).
        // A King who grounded his submarines when Hegel asked (the war-time call: "or Valgsland moves for sanctions") was promised
        // no motion; only the gas threat at the treaty table brings it back.
        string yielded = $"{V(SupplyWar.VarValgslandCall)} == \"yielded\"";
        Vanilla.AppendScript(AN, 24,
            $"if {War} and ((not {Rel("Valgsland", "Friendly", "Allied")} " +
            $"and not {SupplyWar.LuaHegelServed} and not ({yielded})) or {V(ZilleTreaty.VarThreat)} == \"gas\") then " +
            "Variable[\"RiziaDLCIsolated.ANSanctionAccusation_Valgsland_GlobalImage\"] = true end");
        // Vanilla's verdict assigns the sanctions outright (-3 or -6): the Zille share from the Alliance's resolution stays on top.
        string zilleShare = $"if {War} and (Variable[\"{VarANZille}\"] or 0) ~= 0 then Variable[\"RiziaDLC.Budget_Modifier_ANSanctions\"] = " +
                            $"(Variable[\"RiziaDLC.Budget_Modifier_ANSanctions\"] or 0) + Variable[\"{VarANZille}\"] end";
        Vanilla.AppendScript(Sanctions, 240, zilleShare);
        Vanilla.AppendScript(Sanctions, 241, zilleShare);

        var t = new Talk(Sanctions, "ZilleWar.Late.Sanctions.");
        t.Line("Smolak1", Narr, "Before Hegel could even reach the steps, President Smolak popped up from the Wehzek bench to " +
                                "claim first word. The Chancellor gave a thin, pleased nod and stepped aside.",
            new[] { "Smolak2On", "Smolak2Lib", "Smolak2Part", "Smolak2Lost" }, condition: War, script: "AddConversant(\"Wiktor Smolak (R)\");", hooks: Talk.From(269));
        t.Line("Smolak2On", Smolak, "\"Guilty of invading a quiet province. Guilty of shelling a city full of folks who never " +
                                    "begged to be 'liberated.' Whatever the Chancellor says next, I second every word.\"",
            new[] { "Smolak3", "Smolak3Skip" }, condition: Ongoing);
        t.Line("Smolak2Lib", Smolak, "\"Guilty of raw occupation. Guilty of kicking Wehzek families out of homes they lived in " +
                                     "for twenty-five years. Whatever the Chancellor says next, I second every word.\"",
            new[] { "Smolak3", "Smolak3Skip" }, condition: Lib);
        t.Line("Smolak2Part", Smolak, "\"Guilty of picking a fight it couldn't finish, then strutting around Zille city as if " +
                                      "it had. Whatever the Chancellor says next, I second every word.\"",
            new[] { "Smolak3", "Smolak3Skip" }, condition: Part);
        t.Line("Smolak2Lost", Smolak, "\"Guilty of picking a war and getting beaten, which back home is the far bigger sin. Whatever " +
                                      "the Chancellor says next, I second every word.\"",
            new[] { "Smolak3", "Smolak3Skip" }, condition: Lost);
        t.Line("Smolak3", Smolak, "\"Oh, and if Rizian coin paid Bludish terrorists to torch my ports, make sure the clerk writes " +
                                  "that down too.\"", new[] { "Smolak4" },
            condition: "(Variable[\"ZilleWar.Lever_BffRaids\"] or 0) > 0 or Variable[\"RiziaDLC.Resources_Military_RumburgianBFFMercenaries\"] == true");
        t.Logic("Smolak4", new[] { "#111" }, script: "RemoveConversant(\"Wiktor Smolak (R)\");");
        // the Smolak3 line is optional; when it does not apply, go straight on
        t.Logic("Smolak3Skip", new[] { "Smolak4" }, condition: "not ((Variable[\"ZilleWar.Lever_BffRaids\"] or 0) > 0 or Variable[\"RiziaDLC.Resources_Military_RumburgianBFFMercenaries\"] == true)");

        t.Line("HegelWar", Hegel, "\"Rizia waited for no ballot, no treaty, and certainly not for this Alliance. It marched an " +
                                  "army into Zille waving a piece of expired paper, never once asking the people who actually " +
                                  "live there. That was no liberation. It was a robbery with a brass band.\"",
            new[] { "#12", "#13" }, condition: War, hooks: Talk.From(11));
        t.Line("HegelFleet", Hegel, "\"The Democratic Republic of Valgsland will not sit back while a crown carves up borders " +
                                    "at gunpoint. Our fleet in the Antacean is now on alert.\"",
            new[] { "#26" }, condition: And(War, $"not ({Lost})", $"not ({SupplyWar.LuaHegelServed})", $"not ({yielded}) or {V(ZilleTreaty.VarThreat)} == \"gas\""),
            hooks: Talk.From(132, 13));   // after the Su Omina accusation, or straight on when there is none
        t.Register();
    }

    // ------------------------------------------------------------------ c403 Heljiland, a mirror

    private static void RegisterHeljiland()
    {
        var t = new Talk(Heljiland, "ZilleWar.Late.Heljiland.");
        // after Van Hoorten's "Would you not defend it?" ([26]); Laurento's line replaces vanilla [31] "He has a point."
        t.Line("Mirror", Narr, "He never once spoke Zille's name. Half the hall still swiveled toward my bench.", new[] { "Laurento" },
            condition: War, hooks: Talk.From(26));
        t.Line("Laurento", Laurento, "\"He isn't wrong, and neither are we. Which is precisely why nobody here dares admit it.\"", new[] { "#33", "#32", "#34", "#83" });
        Vanilla.Require(Heljiland, 31, Peace);
        Vanilla.AppendScript(Heljiland, 56, $"if {War} then {V(VarAgnolia)} = true end");
        t.Register();
    }

    // ------------------------------------------------------------------ c409 the security brief

    private static void RegisterBrief()
    {
        var t = new Talk(Brief, "ZilleWar.Late.Brief.");

        // investigation half: lines that expect the investigation to win Zille back by treaty (the rest of the first half,
        // including the intelligence-sharing path, is AuditT8's)
        Swap(t, Brief, "Intel1101", 1101, new[] { 1085 }, "Lucita Azaro", S.All(
            "\"Put it in the papers, Your Majesty. Once the world sees who really lit the fuse, Smolak's martyr act collapses " +
            "overnight.\""), new[] { "#1102" });
        foreach ((string name, int entry, int parent) in new[] { ("Intel1112", 1112, 1095), ("Intel1113", 1113, 1098) })
        {
            Swap(t, Brief, name, entry, new[] { parent }, "Titus Gordion", S.All(
                "\"Clearing Rizia's name pulls the teeth right out of every speech Smolak plans to give in Konstantium.\""), new[] { "#1114" });
        }

        // the Zille half: the peacetime contingency plan becomes a war brief, then the vanilla farewells
        t.Logic("Start", new[] { "Front_L", "Front_Ta", "Front_Ti" }, condition: War, hooks: Talk.From(891, 878),
            script: "PlayLoopedMusic(\"R_Uncertainty\",\"R_Uncertainty_Loop\");");
        string[] afterFront = { "Bastards", "Buried", "Evidence", "Consulate", "State" };
        FrontReport(t, afterFront);

        t.Line("Bastards", "Lucita Azaro", "\"A year ago you leaned back in that chair and told me to bomb the bastards. I honestly " +
                                           "thought you were joking, Your Majesty.\"",
            new[] { "BastardsR1", "BastardsR2" }, condition: And(CouncilLucita, Ongoing));
        t.Choice("BastardsR1", "\"Artillery is never a joke, Lucita.\"", new[] { "BastardsR3" });
        t.Choice("BastardsR2", "\"Honestly, so did I at first.\"", new[] { "BastardsR3" });
        t.Logic("BastardsR3", new[] { "Buried", "Evidence", "Consulate", "State" });

        // the Lespia evidence, if found and not yet published
        string found = "Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement\"] == true and Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement\"] ~= true";
        // the consulate files the King had burned during the war (SupplyVoices "Bury"): the truth comes back by another road
        t.Logic("Buried", new[] { "Bur_L", "Bur_Ta", "Bur_Ti" }, condition: And(found, "Variable[\"ZilleWar.Ramiro_Choice\"] == \"bury\""));
        Councilor(t, "Bur", "\"You ordered the consulate files burned in Zille, Your Majesty, yet the name never burned with them. " +
                            "Our own investigators traced Héctor Ramiro by another trail, and this time the proof is ours, not " +
                            "Smolak's.\"",
            new[] { "Evidence" });
        t.Logic("Evidence", new[] { "Ev_L", "Ev_Ta", "Ev_Ti" }, condition: found);
        // the case for publishing has been made already (the investigation half, or the consulate files): this asks for the decision
        Councilor(t, "Ev", "\"Which brings us to the Lespian file, Your Majesty. We cannot sit on it past today. Do we hand it " +
                           "to the press, or lock it in the safe?\"",
            new[] { "EvPublish", "EvKeep", "EvLater" },
            taddeus: "\"One last thing, Lieutenant: the Lespian evidence. No more stalling on it today. Do we put it in the newspapers, " +
                     "or keep it locked in the safe?\"",
            titus: "\"That still leaves the Lespian evidence, sir. We need a clear order before the day is out. Do we release " +
                   "it, or keep it under lock and key?\"");
        t.Choice("EvPublish", "\"Release it to the press. Let everyone see who planted that bomb in Smolak Square.\"", new[] { "EvPublish2" },
            script: Set("RiziaDLC.Zille_Publicized_LespianInvolvement", "true") + Add("RiziaDLC.Diplomacy_Lespia_NegotiatingPower", -2) +
                    $"if {Ongoing} and (Variable[\"ZilleWar.Lever_Lespia\"] or 0) > 0 and (Variable[\"{ZilleCampaign.VarStrength}\"] or 8) < 10 then " +
                    $"Variable[\"{ZilleCampaign.VarStrength}\"] = (Variable[\"{ZilleCampaign.VarStrength}\"] or 8) + 1 end; ");
        t.Line("EvPublish2", Narr, "Every morning paper across Merkopa would carry it by dawn. Somewhere in Perla, I pictured " +
                                   "a telephone already ringing off its hook.", new[] { "Consulate", "State" });
        t.Choice("EvKeep", "\"Lock it away. Alvarez held up his end in the strait, and I know what a good secret is worth.\"", new[] { "Consulate", "State" },
            condition: "(Variable[\"ZilleWar.Lever_Lespia\"] or 0) > 0 and Variable[\"ZilleWar.Lespia_Withdrawn\"] ~= true and " +
                       "Variable[\"ZilleWar.Lespia_StraitThin\"] ~= true and " +
                       $"Variable[\"{SupplyWar.VarLespiaGrievance}\"] ~= true and Variable[\"RiziaDLC.MITZ_ScrewedOverLespia\"] ~= true");
        t.Choice("EvLater", "\"Not yet. Save that card for when it counts.\"", new[] { "Consulate", "State" });

        // Héctor Ramiro, in a consulate inside a city we hold
        // (the supply-war module may already have searched the consulate during the war: ZilleWar.Ramiro_Found)
        string ramiro = And("Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement\"] == true or Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement_Rusty\"] == true",
            WarFlags.L(WarFlags.ZilleCityHeld), "Variable[\"ZilleWar.Ramiro_Found\"] ~= true");
        t.Logic("Consulate", new[] { "Cons_L", "Cons_Ta", "Cons_Ti" }, condition: ramiro);
        Councilor(t, "Cons", "\"One last thing. The Lespian consulate down on Zille city's harbor front: they never shut the doors " +
                             "after the city fell, and Héctor Ramiro never left the building. Our men have watched the steps since. " +
                             "Oddly enough, the day we put a name to him, his fireplace started smoking. Paper, by the smell of " +
                             "it.\"",
            new[] { "ConsStorm", "ConsFree", "ConsSeal" },
            titus: "\"One more matter, sir. Lespia's consulate on Zille city's harbor front stayed open after the city fell, and " +
                   "Héctor Ramiro never walked out. The Golden Guard has kept eyes on the door ever since. Now his fireplace is " +
                   "going nonstop, and the men on watch say it smells of burning paper.\"");
        t.Choice("ConsStorm", "\"Break the door down. Bombers get no diplomatic shield.\"", new[] { "ConsStorm2" },
            script: Set(VarRamiro, "\"seized\"") + Add("RiziaDLC.Diplomacy_Lespia_NegotiatingPower", -3) + Add("RiziaDLC.LeaningValue_Democratic", -1));
        t.Line("ConsStorm2", Narr, "By sundown, Ramiro was in a Porte Drazon cell and his safe sat on my desk, its steel door " +
                                   "blown off the hinges. Lespia recalled its ambassador before my breakfast went cold.", new[] { "State" });
        t.Choice("ConsFree", "\"Let him sail home. Alvarez will know whose mercy put him aboard.\"", new[] { "ConsFree2" },
            script: Set(VarRamiro, "\"released\"") + Add("RiziaDLC.Diplomacy_Lespia_NegotiatingPower", 2));
        t.Line("ConsFree2", Narr, "Two days later, Ramiro stood at the rail of a Lespian freighter pulling out of Zille, giving " +
                                  "our soldiers on the quay a cheerful little wave. Prime Minister Alvarez sent over a case of " +
                                  "wine. No card.", new[] { "State" });
        t.Choice("ConsSeal", "\"Cordon the place off. Let him sweat inside.\"", new[] { "State" }, script: Set(VarRamiro, "\"sealed\""));

        // the state of the war: one decision each
        t.Logic("State", new[] { "OnPartisans_L", "OnPartisans_Ta", "OnPartisans_Ti", "LibOcc_L", "LibOcc_Ta", "LibOcc_Ti", "PartLine_L", "PartLine_Ta", "PartLine_Ti", "PartLineB_L", "PartLineB_Ta", "PartLineB_Ti", "LostRef_L", "LostRef_Ta", "LostRef_Ti", "LostRefH_L", "LostRefH_Ta", "LostRefH_Ti", "LostRefN_L", "LostRefN_Ta", "LostRefN_Ti", "LostRefHN_L", "LostRefHN_Ta", "LostRefHN_Ti" });

        Councilor(t, "OnPartisans", "\"Su Omina's cells behind Wehzek lines want rifles and funds. Give them this much: they know " +
                                    "every goat track in those hills. Still, they fight ugly, and Wehlen will cry war crime at " +
                                    "the Alliance over every ambush they run.\"",
            new[] { "OnArm", "OnNoArm" }, condition: Ongoing);
        t.Choice("OnArm", "\"Send the rifles. They know those hills better than our generals do.\"", new[] { "Gold" }, cost: "-1 Budget",
            script: Add("RiziaDLC.Resources_Budget", -1) + Talk.Weaken(1));
        t.Choice("OnNoArm", "\"No. We fight this war in uniform.\"", new[] { "Gold" });

        Councilor(t, "LibOcc", "\"The army has been running Zille on emergency decrees since the guns stopped. The generals want " +
                               "martial law kept tight until the last Wehzek rifle is turned in. Laurento wants an amnesty, so " +
                               "the Wehzek families who stayed can stop sleeping in their clothes.\"",
            new[] { "LibMartial", "LibAmnesty", "LibGenerals" }, condition: Lib);
        t.Choice("LibMartial", "\"Keep martial law on them until every last Wehzek rifle is turned in.\"", new[] { "Gold" },
            script: Set(VarOccupation, "\"martial\"") + Add("RiziaDLC.LeaningValue_Democratic", -1), cost: "-1 Global Perception for 3 Turns");
        t.Choice("LibAmnesty", "\"Give amnesty to any conscript who drops his rifle. We came to reclaim Zille, not break it.\"", new[] { "Gold" },
            script: Set(VarOccupation, "\"amnesty\"") + Add("RiziaDLC.LeaningValue_Democratic", 1), cost: "+1 Global Perception for 3 Turns");
        t.Choice("LibGenerals", "\"I won't second-guess the generals yet.\"", new[] { "Gold" }, script: Set(VarOccupation, "\"generals\""));

        Councilor(t, "PartLine", "\"The line is holding, though Wehzek patrols still feel it out most nights. Give the engineers " +
                                 "money for concrete and wire, and anyone trying to retake Zille city will pay for it in blood.\"",
            new[] { "PartFortify", "PartObservers" }, condition: And(Part, $"not ({BorderTreaty})"));
        // the Mave Nortus Treaty made the line a border
        Councilor(t, "PartLineB", "\"The new border is holding, and the Wehzeks stay on their side, most nights anyway. Fund concrete " +
                                  "and wire, and our engineers will see that they keep their manners.\"",
            new[] { "PartFortify", "PartObservers" }, condition: And(Part, BorderTreaty));
        t.Choice("PartFortify", "\"Fortify the line.\"", new[] { "Gold" }, cost: "-1 Budget", script: Add("RiziaDLC.Resources_Budget", -1));
        t.Choice("PartObservers", "\"Let the Alliance observers earn their keep. We have spent enough there.\"", new[] { "Gold" });

        Councilor(t, "LostRef", "\"A few dozen refugees from Zille still turn up at Mave Nortus every night. Families who cheered " +
                                "when our troops marched in, and aren't staying put to see how long Smolak's police remember a " +
                                "face.\"",
            new[] { "LostCamps", "LostClose" }, condition: And(Lost, MaveOurs, EverTaken));
        Councilor(t, "LostRefH", "\"A few dozen refugees from Zille still slip across the armistice line every night, sneaking " +
                                 "through Wehzek-held Mave Nortus. Families who cheered our army when it arrived, and won't wait " +
                                 "around for Smolak's police to remember a face.\"",
            new[] { "LostCamps", "LostClose" }, condition: And(Lost, MaveHeld, EverTaken));
        // no Zille city was ever taken: the families fled for the flag they showed, not for an army they cheered
        Councilor(t, "LostRefN", "\"A few dozen refugees from Zille still straggle across at Mave Nortus every night. Families " +
                                 "who put out our flag when the war began, and aren't staying to see how long Smolak's police " +
                                 "remember a face.\"",
            new[] { "LostCamps", "LostClose" }, condition: And(Lost, MaveOurs, $"not ({EverTaken})"));
        Councilor(t, "LostRefHN", "\"A few dozen refugees from Zille still slip past the armistice line every night, threading " +
                                  "right through Wehzek-held Mave Nortus. Families who hung our flag out when the war started, " +
                                  "and won't stay put for Smolak's police to remember their faces.\"",
            new[] { "LostCamps", "LostClose" }, condition: And(Lost, MaveHeld, $"not ({EverTaken})"));
        t.Choice("LostCamps", "\"House them properly in Brenas. They stood by us; we owe them a roof.\"", new[] { "Gold" }, cost: "-1 Budget",
            script: Add("RiziaDLC.Resources_Budget", -1) + Add("RiziaDLC.Country_PublicOpinion", 1));
        t.Choice("LostClose", "\"Seal the crossing. We can't play landlord to all of Zille.\"", new[] { "Gold" }, script: Add("RiziaDLC.LeaningValue_Democratic", -1));


        // who gets the Auremina gold
        string rustyFree = "Variable[\"RiziaDLC.Rusty_Arrested\"] ~= true and Variable[\"RiziaDLC.Rusty_Fled\"] ~= true";
        // Beatrice's Turn 7 answer (EarlyT7Diplomacy) settles who buys the gold; Rusty's paid pledge on the concession must still be
        // honored or refunded, whatever she was told
        string goldOpen = And(Auremina, $"not ({Lost})", $"not ({Ongoing})",
            "Variable[\"ZilleWar.E7_ZilleGold\"] == nil or Variable[\"ZilleWar.E7_ZilleGold\"] == \"\" or Variable[\"ZilleWar.E7_ZilleGold\"] == \"later\" " +
            $"or {Pledged}");
        t.Logic("Gold", Cat(C("Gold"), C("GoldB"), C("GoldP"), C("GoldPB"), "ToFarewell"));
        string open = And(goldOpen, $"not ({Pledged})");
        Councilor(t, "Gold", "\"Last item: Auremina. The shafts are underwater, though the gold hasn't gone anywhere. Rizian Royal " +
                             "Gold wasted no time writing the War Ministry. Montoro wants his concession back, and he's dangling " +
                             "six billion guilders to get it.\"",
            new[] { "GoldRrg", "GoldCrown", "GoldSazon" }, condition: And(open, rustyFree));
        Councilor(t, "GoldB", "\"Then there is Auremina. The mines are flooded, but the veins are still sitting in those hills. " +
                              "Rizian Royal Gold's board has already written the War Ministry. With Montoro out of the picture, " +
                              "they are tripping over themselves to please the Crown, offering six billion guilders for the concession.\"",
            new[] { "GoldRrg", "GoldCrown", "GoldSazon" }, condition: And(open, $"not ({rustyFree})"));
        // Rusty already paid six billion for first claim during the war (SweepEarlyT6Home/AuditT6): he collects, or gets his money back
        string pledgedOpen = And(goldOpen, Pledged);
        Councilor(t, "GoldP", "\"Then there's Auremina. Flooded shafts, plenty of gold still sitting in those hills. Montoro put " +
                              "six billion guilders into the war chest for first claim on the concession, and he has already written " +
                              "to collect.\"",
            new[] { "GoldRrgP", "GoldCrownP", "GoldSazonP" }, condition: And(pledgedOpen, rustyFree));
        Councilor(t, "GoldPB", "\"One more: Auremina. The shafts are flooded, though the gold is still sitting in those hills. " +
                               "Montoro paid six billion guilders into the war chest for first claim on the concession. Now that " +
                               "he is gone, his board is knocking to collect.\"",
            new[] { "GoldRrgP", "GoldCrownP", "GoldSazonP" }, condition: And(pledgedOpen, $"not ({rustyFree})"));
        t.Choice("GoldRrg", "\"Hand the concession to Rizian Royal Gold. Let them foot the bill for the pumps.\"", new[] { "ToFarewell" }, cost: "+2 Budget",
            script: Set(VarGold, "\"rrg\"") + Add("RiziaDLC.Resources_Budget", 2));
        t.Choice("GoldCrown", "\"The mines stay under the Crown. Rizian boys bled for those hills.\"", new[] { "ToFarewell" }, script: Set(VarGold, "\"crown\""));
        t.Choice("GoldSazon", "\"Brenas lost those hills in 1927. Put House Sazon back in charge of them.\"", new[] { "ToFarewell" },
            script: Set(VarGold, "\"sazon\"") + Set(VarGoldSazon, "true"));
        t.Choice("GoldRrgP", "\"A deal is a deal. Rizian Royal Gold paid for first claim, so they get it.\"", new[] { "ToFarewell" },
            script: Set(VarGold, "\"rrg\""));
        t.Choice("GoldCrownP", "\"The Crown keeps the mines. Wire Montoro his six billion back and be done with it.\"", new[] { "ToFarewell" }, cost: "-2 Budget",
            script: Set(VarGold, "\"crown\"") + Add("RiziaDLC.Resources_Budget", -2));
        t.Choice("GoldSazonP", "\"Refund Montoro every guilder and put House Sazon in charge of the mines.\"", new[] { "ToFarewell" }, cost: "-2 Budget",
            script: Set(VarGold, "\"sazon\"") + Set(VarGoldSazon, "true") + Add("RiziaDLC.Resources_Budget", -2));
        t.Logic("ToFarewell", new[] { "#278" });

        // farewell narration and the one farewell line that assumes Zille is still to be won
        foreach ((string name, int entry, int[] parents) in new[] { ("Close428", 428, new[] { 427, 1309, 2442 }), ("Close434", 434, new[] { 433 }) })
        {
            Swap(t, Brief, name, entry, parents, Narr, new S(
                Ongoing: "Once the room emptied, the war in Zille stayed behind with me, spread across a map that hadn't shifted " +
                         "in weeks.",
                Lib: "Zille was back under the Crown. Holding it, I was starting to see, would be the real fight.",
                Lost: "Zille was lost again, and no lease would ever hand it back this time. I stared at the table for a long " +
                      "while."), new[] { "#1285" });
            // divided: the cities on each side of the line, by name (an armistice line, or the border the Mave Nortus Treaty drew)
            string n = name;
            SweepEarlyKit.ForDivided((id, cond, ours, theirs, be) => Swap(t, Brief, n + "P" + id, entry, parents, Narr, new S(
                Part: $"{ours} {(ours.Contains(" and ") ? "were" : "was")} ours, while {theirs} watched every move through field " +
                      $"glasses. I sat wondering how long a line drawn in mud could possibly hold.",
                PartBorder: $"{ours} {(ours.Contains(" and ") ? "were" : "was")} ours, while {theirs} stared back across the new " +
                            $"border. I sat wondering how long a treaty signed in a schoolhouse could really hold."),
                new[] { "#1285" }, when: cond));
            // the treaty handed over the last Wehzek city: all of Zille is ours
            Swap(t, Brief, n + "All", entry, parents, Narr, new S(PartBorder:
                "All of Zille was back under the Crown, finished by treaty where our soldiers stopped. Keeping it, I was starting " +
                "to realize, would be the real test."),
                new[] { "#1285" }, when: AllHeld);
        }
        Swap(t, Brief, "Lucita309", 309, new[] { 308 }, "Lucita Azaro", new S(Lib: "\"Good. And this time, we don't let go.\""), new[] { "#101" });

        // the newspaper about an "imminent transfer of governance" never runs in a war game
        Vanilla.AppendScript(Brief, 1032, $"if {War} then Variable[\"RiziaDLCSupport.News_Turn08_SecurityBrief_ZilleTransfer\"] = false end");
        t.Register();
    }

    private static void FrontReport(Talk t, string[] next)
    {
        string on = "\"The front has hardly moved since the last operation. The Wehzeks are dug in above the river, and their " +
                    "boats still probe the strait every night. The General Staff wants the next push before the autumn rains.\"";
        string lib = "\"Zille is ours from the river to the sea, Your Majesty. A few Wehzek holdouts remain hidden in the hills, " +
                     "and our engineers are still clearing wrecks from the harbor.\"";
        string lost = "\"Wehlen still holds Zille city and the whole region, Your Majesty. Smolak's police have spent the months " +
                      "since going door to door for anyone who cheered our army.\"";
        var texts = new List<(string sfx, string state, string text)> { ("On", Ongoing, on), ("Lib", Lib, lib) };
        // divided: name the cities on each side, of an armistice line or of the border the Mave Nortus Treaty drew
        SweepEarlyKit.ForDivided((id, cond, ours, theirs, be) =>
        {
            texts.Add(("Part" + id, And(cond, $"not ({BorderTreaty})"),
                $"\"The armistice line still holds, Your Majesty. We control {ours}, and the Wehzeks retain {theirs}. Both sides " +
                $"fire flares at night to remind the other they are awake.\""));
            texts.Add(("PartB" + id, And(cond, BorderTreaty),
                $"\"The new border holds, Your Majesty. We retain {ours}, and the treaty leaves {theirs} to Wehlen. Both sides " +
                $"still fire flares at night to remind the other they are awake.\""));
        });
        texts.Add(("PartAll", And(Part, AllHeld),
            "\"The new border holds, Your Majesty. The treaty gave us Auremina, and with it the whole of Zille. Both sides still " +
            "fire flares across the strait at night to remind the other they are awake.\""));
        // lost: Zille city is Wehzek, though the army may still hold other cities on its side of the line
        string noneHeld = And(Lost, $"not ({WarFlags.L(ZilleOperation.CapturedVar("Auremina"))})", $"not ({WarFlags.L(ZilleOperation.CapturedVar("Isor"))})",
            $"not ({WarFlags.L(ZilleOperation.CapturedVar("Nanta"))})");
        texts.Add(("Lost", And(noneHeld, EverTaken), lost));
        // no phase ever took a Zille city: nobody there saw our army come
        texts.Add(("LostNever", And(noneHeld, $"not ({EverTaken})"),
            "\"Wehlen still holds Zille city and the whole region, Your Majesty. Our army never took a city there, and Smolak's " +
            "police have spent the months since going door to door for anyone who flew our flag when the war began.\""));
        foreach (List<string> held in Front.Subsets("Auremina", "Isor", "Nanta"))
        {
            var wehzek = Front.Cities.Where(c => !held.Contains(c)).ToList();
            texts.Add(("LostH" + string.Concat(held), And(Lost, Front.LWehzekExactly(wehzek)),
                $"\"Zille city is still Wehzek, Your Majesty, though our men sit on {Front.Join(held)} on this side of the line. " +
                $"Inside the city, Smolak's police have spent months sweeping door to door for anyone who cheered our troops.\""));
        }

        foreach ((string sfx, string state, string text) in texts)
        {
            t.Line("Front_L" + sfx, "Lucita Azaro", text, next, And(CouncilLucita, state));
            t.Line("Front_Ta" + sfx, "Taddeus Azaro", text.Replace("Your Majesty", "Lieutenant"), next, And(CouncilTaddeus, state));
            t.Line("Front_Ti" + sfx, "Titus Gordion", text.Replace("Your Majesty", "sir"), next, And(CouncilTitus, state));
        }

        t.Logic("Front_L", texts.Select(x => "Front_L" + x.sfx).ToArray(), condition: CouncilLucita);
        t.Logic("Front_Ta", texts.Select(x => "Front_Ta" + x.sfx).ToArray(), condition: CouncilTaddeus);
        t.Logic("Front_Ti", texts.Select(x => "Front_Ti" + x.sfx).ToArray(), condition: CouncilTitus);
    }

    // ------------------------------------------------------------------ c423 Alvarez's visit

    private static void RegisterAlvarez()
    {
        var t = new Talk(AlvarezVisit, "ZilleWar.Late.Alvarez.");
        // Lespia's navy at Caleqabiz for the war (SupplyAlvarez): naval rights only, or a fifty-year lease of the island
        string lease = $"{V(SupplyWar.VarLespiaLease)} == true";
        string naval = $"{V(SupplyWar.VarLespiaCaleqabiz)} == true and not ({lease})";

        // the naval rights already exist: the ATO lease becomes an extension of them
        foreach ((string name, int entry, int parent, string[] next) in new[] { ("Lease846", 846, 843, new[] { "#847" }), ("Lease869", 869, 868, new[] { "#870" }) })
        {
            Swap(t, AlvarezVisit, name, entry, new[] { parent }, Alvarez, S.All(
                "\"Those wartime naval rights you granted us: ATO wants them made permanent, or close enough. Lease Caleqabiz " +
                "to ATO through Lespia, until the Valgish threat in the Antacean is finished.\""),
                next, when: naval);
            Swap(t, AlvarezVisit, name + "L", entry, new[] { parent }, Alvarez, S.All(
                "\"We already hold Caleqabiz on your lease. Let ATO put an airfield on it under Lespia's flag, just until the " +
                "Valgish threat in the Antacean is over.\""),
                next, when: lease);
        }

        Swap(t, AlvarezVisit, "Lease941", 941, new[] { 940 }, Alvarez, S.All(
            "\"Unless you upgrade what we already have into something ATO actually wants. Our sailors are already sleeping at " +
            "Caleqabiz, Your Majesty.\""),
            new[] { "#942" }, when: naval);
        // with the lease, there is nothing left to buy
        Swap(t, AlvarezVisit, "Lease941L", 941, new[] { 940 }, Alvarez, S.All(
            "\"Caleqabiz? Please. We already have it locked up for fifty years, and the Arcasians are pouring concrete as we speak. " +
            "Sorry, Your Majesty, Lespia already bought everything off your shelf this year.\""),
            new[] { "#686" }, when: lease);
        Swap(t, AlvarezVisit, "Lease875", 875, new[] { 847, 870 }, R, S.All("\"Done. Turn the naval rights into a lease.\""), new[] { "#877" }, when: naval);
        Swap(t, AlvarezVisit, "Lease875L", 875, new[] { 847, 870 }, R, S.All("\"Done. Let ATO build on Caleqabiz.\""), new[] { "#877" }, when: lease);
        CaleqabizPress();

        // "the Zille agreement" never existed in this war
        string knowsBomb = "(Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement\"] == true or Variable[\"RiziaDLC.Zille_Discovered_LespianInvolvement_Rusty\"] == true)";
        string noBomb = "not " + knowsBomb;
        foreach ((string sfx, string w) in new[] { ("", knowsBomb), ("N", noBomb) })
        {
            bool k = sfx == "";
            Swap(t, AlvarezVisit, "Collapse575" + sfx, 575, new[] { 234 }, R, S.All(k ? "\"That war began with your bomb, Mr. " +
                                                                                        "Alvarez.\"" : "\"My war started with " +
                                                                                                                                       "a bomb in Smolak Square, " +
                                                                                                                                       "Mr. Alvarez.\""), new[] { "#578" }, when: w);
            Swap(t, AlvarezVisit, "Collapse645" + sfx, 645, new[] { 657 }, R, S.All(k ? "\"Your bomb dragged me into that war, " +
                                                                                        "Mr. Alvarez.\"" : "\"A bomb in Smolak Square " +
                                                                                                                                       "dragged me into war, " +
                                                                                                                                       "Mr. Alvarez.\""), new[] { "#648" }, when: w);
            Swap(t, AlvarezVisit, "Collapse495" + sfx, 495, new[] { 497 }, R, S.All(k
                ? "\"Spare me, Mr. Alvarez. Your men planted that bomb, Smolak grabbed his pretext, and my soldiers bled in Zille " +
                  "to pay for both of you.\""
                : "\"Spare me, Mr. Alvarez. Somebody's bomb handed Smolak his pretext, and my soldiers bled for it in Zille.\""), new[] { "#502" }, when: w);
            Swap(t, AlvarezVisit, "Hostage237" + sfx, 237, new[] { 93 }, R, S.All(k
                ? "\"Don't lecture me on enemies. Your bomb handed President Smolak his excuse to hold Zille, and handed me my " +
                  "reason to take it back.\""
                : "\"Don't talk to me about enemies. A bomb in Smolak Square handed President Smolak his excuse to keep Zille, " +
                  "and gave me every reason to take it.\""), new[] { "#244" }, when: w);
        }

        // the war with Wehlen, in the room before business (it is over by now): what Lespia did in it and what it was paid
        string lever = "(Variable[\"ZilleWar.Lever_Lespia\"] or 0) > 0";
        string withdrawn = $"{V(SupplyWar.VarLespiaWithdrawn)} == true";
        string gasAny = $"{V(SupplyWar.VarLespiaGasDeal)} == true";
        string gas = $"{gasAny} and {V(SupplyWar.Extractions)} == true";   // the deal was signed and the field is producing
        string gasWait = $"{gasAny} and {V(SupplyWar.Extractions)} ~= true";
        string money = $"{V(SupplyWar.VarLespiaPaid)} == true";
        t.Line("War1Lib", Alvarez, "\"The king who marched tanks straight back into Zille. My generals still marvel at it, Your " +
                                   "Majesty. Mostly at the price tag.\"",
            new[] { "RF_Back", "WarPaid" }, condition: And(War, $"not ({PalesWar})", Lib), hooks: Talk.From(63));
        t.Line("War1", Alvarez, "\"Your war with Wehlen has stopped, even if nobody calls it finished. The Strait of Kreleck is " +
                                "quiet again, and my admirals are bored stiff.\"",
            new[] { "RF_Back", "WarPaid" }, condition: And(War, $"not ({PalesWar})", $"not ({Lib})"), hooks: Talk.From(63));
        // Lespia keeps books: a broken Meftiem promise or an unanswered Cavette grievance sours every line that praises the deal
        string grievance = $"Variable[\"{SupplyWar.VarLespiaGrievance}\"] == true or Variable[\"RiziaDLC.MITZ_ScrewedOverLespia\"] == true";
        string thin = "Variable[\"ZilleWar.Lespia_StraitThin\"] == true";
        t.Logic("WarPaid", new[] { "WarGrievance", "WarOut", "WarLease", "WarNaval", "WarGas", "WarGasWait", "WarMoney", "WarMitz", "WarThin", "WarFree", "WarFreePub", "WarSpurned", "WarCold", "WarRefused", "WarUnasked", "WarNone", "WarRamiro" });
        t.Line("WarGrievance", Alvarez, "\"You gave my board the Meftiem in writing, Your Majesty, and then you gave Lespia nothing at Cavette. I have written that down too. Lespia will not forget it at the next vote.\"",
            new[] { "WarReply" }, condition: And(lever, $"not ({withdrawn})", grievance));
        t.Line("WarOut", Alvarez, "\"My fleet pulled out of the strait before your war wrapped up. You haven't forgotten, I can " +
                                  "see that. Neither has my parliament.\"",
            new[] { "RF_IslandV", "WarReply" }, condition: And(lever, withdrawn));
        t.Line("WarLease", Alvarez, "\"Fifty years of Caleqabiz in exchange for a few months of my fleet. Half my parliament swears " +
                                    "I took you to the cleaners, Your Majesty. I tell them a king in a hurry pays market rate.\"",
            new[] { "WarReply" }, condition: And(lever, $"not ({withdrawn})", $"not ({grievance})", lease));
        t.Line("WarNaval", Alvarez, "\"My ships still take on fuel at Caleqabiz, you know. The shooting stopped, yet the boys " +
                                    "show zero hurry to pack up. Between us, Your Majesty, neither do I.\"",
            new[] { "WarReply" }, condition: And(lever, $"not ({withdrawn})", $"not ({grievance})", naval));
        t.Line("WarGas", Alvarez, "\"And that Aureus gas keeps rolling in every month, at a price my parliament still blinks at. " +
                                  "Say what you like about Lespia, we remember who keeps our lights on.\"",
            new[] { "WarReply" }, condition: And(lever, $"not ({withdrawn})", $"not ({grievance})", $"not ({lease})", $"not ({naval})", gas));
        t.Line("WarGasWait", Alvarez, "\"Though we still haven't seen a whiff of that Aureus gas, Your Majesty. LesPower is a " +
                                      "patient buyer. My parliament, considerably less so.\"",
            new[] { "WarReply" }, condition: And(lever, $"not ({withdrawn})", $"not ({grievance})", $"not ({lease})", $"not ({naval})", gasWait));
        t.Line("WarMoney", Alvarez, "\"Your guilders covered every shell my fleet fired in the strait. We're a democracy, Your " +
                                    "Majesty, and nothing calms my parliament like a war that pays its own way.\"",
            new[] { "WarReply" }, condition: And(lever, $"not ({withdrawn})", $"not ({lease})", $"not ({naval})", $"not ({grievance})", $"not ({gasAny})", money));
        t.Line("WarMitz", Alvarez, "\"And we hold your Meftiem vote in return for my fleet's work in the strait. I keep a tidy " +
                                   "ledger, Your Majesty, and so does the MITZ board.\"",
            new[] { "WarReply" }, condition: And(lever, $"not ({withdrawn})", $"not ({lease})", $"not ({naval})", $"not ({gasAny})", $"not ({money})",
                $"not ({grievance})", $"not ({thin})", $"{V(SupplyWar.VarLespiaMitz)} == true"));
        t.Line("WarThin", Alvarez, "\"My ships are still running patrols in that strait, Your Majesty, and so far Lespia is footing " +
                                   "the tab.\"",
            new[] { "WarReply" }, condition: And(lever, $"not ({withdrawn})", $"not ({lease})", $"not ({naval})", $"not ({gasAny})", $"not ({money})", $"not ({grievance})", thin));
        // the strait closed for nothing: the King held the Ramiro file over Alvarez (SupplyAlvarez "Free"), and the file is either
        // still unpublished, or the King printed it after all (the security brief's EvPublish)
        string free = And($"not ({withdrawn})", $"not ({grievance})", $"not ({lease})", $"not ({naval})", $"not ({gasAny})", $"not ({money})",
            $"not ({thin})", $"{V(SupplyWar.VarLespiaMitz)} ~= true", "Variable[\"ZilleWar.Ramiro_ConfrontOutcome\"] == \"free\"",
            $"{V(ZilleTreaty.VarRamiroShown)} ~= true");
        string printed = "(Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement\"] == true or Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement_Rusty\"] == true)";
        t.Line("WarFree", Alvarez, "\"My fleet shut the strait for you and never sent an invoice, Your Majesty. We both know why. " +
                                   "I trust Mr. Ramiro's name stays buried where we left it.\"",
            new[] { "WarReply" }, condition: And(lever, free, $"not {printed}"));
        t.Line("WarFreePub", Alvarez, "\"My fleet shut the strait for you free of charge, Your Majesty, in exchange for your silence. " +
                                      "Then you printed Mr. Ramiro's name anyway. Lespia doesn't fall for the same deal twice.\"",
            new[] { "WarReply" }, condition: And(lever, free, printed));
        // nothing bought from Lespia: Perla fuelled Smolak's tankers out of spite, or Alvarez keeps a grievance, or neither
        string fuel = $"{V(SupplyWar.VarLespiaFuel)} == true";
        t.Line("WarSpurned", Alvarez, "\"You brushed off every deal I put on the table, Your Majesty, so Perla sold fuel to whoever " +
                                      "had cash in hand. Smolak paid on the dot, I might add.\"",
            new[] { "WarReply" }, condition: And($"not ({lever})", fuel));
        t.Line("WarCold", Alvarez, "\"Lespia sat your Wehlen war out, Your Majesty. After what you pulled at the Meftiem, you " +
                                   "can't have expected flowers from us. Don't worry, that entry is still in my book too.\"",
            new[] { "WarReply" }, condition: And($"not ({lever})", $"not ({fuel})", grievance, SupplyWar.LuaBrokeFaith));
        // the King turned down the strait on the telephone (SupplyAlvarez Refuse), or was never offered it after the Meftiem
        string refusedStrait = "(Variable[\"ZilleWar.Call_Alvarez_RefusalCount\"] or 0) > 0";
        t.Line("WarRefused", Alvarez, "\"Lespia kept out of your war with Wehlen, Your Majesty. You waved away every offer I brought " +
                                      "you, and my parliament has a thin skin for snubs.\"",
            new[] { "WarReply" }, condition: And($"not ({lever})", $"not ({fuel})", grievance, $"not ({SupplyWar.LuaBrokeFaith})", refusedStrait));
        t.Line("WarUnasked", Alvarez, "\"Lespia sat out your war with Wehlen, Your Majesty. After the Meftiem, my parliament would " +
                                      "have skinned me alive if I'd sent a single ship near your strait, no matter what you and " +
                                      "I had talked over before.\"",
            new[] { "WarReply" }, condition: And($"not ({lever})", $"not ({fuel})", grievance, $"not ({SupplyWar.LuaBrokeFaith})", $"not ({refusedStrait})"));
        t.Line("WarNone", Alvarez, "\"Lespia kept its hands off your Wehlen war, Your Majesty. In this neighborhood, I'd call " +
                                   "that a favor in itself.\"",
            new[] { "WarReply" }, condition: And($"not ({lever})", $"not ({fuel})", $"not ({grievance})"));
        // the consulate in Zille (the security brief earlier this turn)
        t.Line("WarReply", R, "\"We can keep score all afternoon, Mr. Alvarez. Let's talk about what comes next.\"", new[] { "WarRamiro" });
        t.Logic("WarRamiro", new[] { "RamiroShown", "RamiroSeized", "RamiroFreed", "#41" });
        // the King bought Alvarez's silence on Ramiro during the war, then showed Smolak the file at the treaty table (ZilleTreaty)
        t.Line("RamiroShown", Alvarez, "\"You slid my officer's file across the table to Smolak, Your Majesty. We had an understanding. " +
                                       "Lespia honors its deals, and never forgets who breaks them.\"",
            new[] { "RamiroSeized", "RamiroFreed", "#41" }, condition: $"{V(ZilleTreaty.VarRamiroShown)} == true");
        t.Line("RamiroSeized", Alvarez, "\"Your men raided my consulate in Zille and locked a Lespian diplomat in a cell. If my " +
                                        "ministers hadn't twisted my arm, you'd be talking to an empty chair.\"",
            new[] { "#41" }, condition: $"{V(VarRamiro)} == \"seized\"", script: "Variable[\"RiziaDLCIsolated.Lespia_Alvarez_Hostile\"] = true;");
        t.Line("RamiroFreed", Alvarez, "\"Oh, and my thanks for putting Mr. Ramiro back on a ship. He says your soldiers had lovely " +
                                       "manners.\"",
            new[] { "#41" }, condition: $"{V(VarRamiro)} == \"released\"");

        // The Ramiro file was already used on Alvarez in the war (SupplyAlvarez: the free strait, the Pales arms, the
        // confrontation call; EarlyT6: the gas price). It buys nothing twice, so the vanilla threats with the bombing
        // evidence don't come up at his visit, and where a threat stood in for the plain answer, the plain answer comes.
        string spent = "Variable[\"ZilleWar.Ramiro_Confronted\"] == true";
        foreach (int option in new[] { 632, 339, 274, 250, 223, 733, 816, 817, 818 })
            Vanilla.Require(AlvarezVisit, option, $"not ({spent})");
        t.Logic("SpentSanctions", new[] { "#819" }, condition: spent, hooks: Talk.From(813));
        t.Logic("SpentPales", new[] { "#724" }, condition: spent, hooks: Talk.From(730));
        t.Register();
    }

    /// <summary>
    /// Node 877's papers announce the island's lease as news, but Lespia has held Caleqabiz since the war (naval rights, or a
    /// fifty-year lease the papers reported then): the Geopolitico and Voice items say what changes now. Kyrute's and the CSP's
    /// reports still fit.
    /// </summary>
    private static void CaleqabizPress()
    {
        bool Leased() => Variables.GetBool(SupplyWar.VarLespiaLease);
        bool Held(string _) => Variables.GetBool(SupplyWar.VarLespiaLease) || Variables.GetBool(SupplyWar.VarLespiaCaleqabiz);
        string Pales() => Variables.GetBool(WarFlags.PalesWar)
            ? " In exchange, Lespia and ATO are understood to have pulled their backing from Pales."
            : " In exchange, Lespia and ATO have reportedly put seven billion Arcasian Liras on the table.";
        string G() => NewsWire.P(
            Leased()
                ? "Following talks between King Romus and Prime Minister Alvarez, Rizia has cleared the way for ATO to construct " +
                  "an airfield on Caleqabiz. Lespia has administered the island since the Zille conflict under the fifty-year " +
                  "lease Rizia signed for Lespia's naval backing in the Strait of Kreleck."
                : "Following talks between King Romus and Prime Minister Alvarez, the wartime naval rights Lespia secured on Caleqabiz " +
                  "during the Zille conflict have been converted into a lease. Lespia will now take over the island's administration " +
                  "and open it to ATO.",
            "The airfield is to remain \"until the Valgish threat in the Antacean ceases\", a term carrying no expiry date." + Pales(),
            "Valgsland and the CSP met the news with open derision. Chancellor Hegel remarked that Alvarez \"sees ghosts and is " +
            "imagining a threat that does not exist\".");
        string GTitle(string _) => Leased() ? "ATO Comes to Lespian Caleqabiz" : "Lespia's War-Time Foothold on Caleqabiz Becomes a Lease";
        SweepEarlyKit.News("Turn08_G_AlvarezVisit_CaleqabizToLespiaWar", (_, _) => G(), GTitle, Held);
        SweepEarlyKit.News("Turn08_G_AlvarezVisit_CaleqabizToLespia", (_, _) => G(), GTitle, Held);
        SweepEarlyKit.News("Turn08_V_AlvarezVisit_CaleqabizToLespia", (_, _) => NewsWire.P(
                Leased()
                    ? "To rent himself a navy for the Zille war, King Romus signed Caleqabiz over to Lespia for fifty years. Now " +
                      "those Lespian tenants have invited their Arcasian pals in to pour an airfield, turning the island into " +
                      "an Arcasian aircraft carrier in all but name."
                    : "During the war in Zille, the King let Lespian sailors into Caleqabiz as guests. Now the guests have the island on a lease with " +
                      "no end date, and an Arcasian airfield to go with it.",
                "The Zille deal humiliated this country once already. Caleqabiz is fast becoming the encore.",
                "Backroom deals with shady oligarch-run states won't shield you when the revolution arrives, Romus."),
            _ => Leased() ? "Caleqabiz: Fifty Years Were Not Enough" : "Caleqabiz: Zille All Over Again?", Held);
        // the city report: with the war-time lease, Lespian administrators have run the island since the war (naval rights alone:
        // the lease and the handover are new, and vanilla's text stands)
        SweepEarlyKit.Report("Turn08_Qabiz_AlvarezVisit_ATOPersonelArrives", (_, _) => NewsWire.P(
                "The first ATO military personnel have arrived in Qabiz, where Arcasian military engineers will begin constructing " +
                "a military airstrip on the island's north side.",
                "Lespian officials, who have administered the island under the fifty-year lease since the Zille war, have turned " +
                "over a site on the north shore to the engineers."),
            _ => "ATO Personnel Arrives On Lespian-Held Caleqabiz", _ => Leased());
    }

    // ------------------------------------------------------------------ c589 the council: foreign affairs

    private static void RegisterCouncil()
    {
        var t = new Talk(Council, "ZilleWar.Late.Council.");
        Swap(t, Council, "Smolak96", 96, new[] { 44, 82, 83, 84, 95 }, Laurento, new S(
            Ongoing: "\"Sordland's foreign ministry just passed word: Smolak is willing to talk. Hardly a real negotiation yet, " +
                     "Your Majesty, but it gets him on a line. We have not heard his voice since Konstantium.\"",
            Lib: "\"Zille is on the Alliance docket in Konstantium. Smolak will chase a motion against us. If we do our job, the " +
                 "final draft will say nothing at all.\"",
            Part: "\"Smolak is bringing the line to the Alliance, Your Majesty. Observers, violation logs, the whole bureaucratic " +
                  "circus. He wants Zille city back, just not badly enough to beg for it in public.\"",
            Lost: "\"Smolak is dragging Zille before the Alliance in Konstantium, Your Majesty. Do not expect him to show mercy " +
                  "at the podium.\""),
            new[] { "R96a", "R96b", "R96c" });
        t.Choice("R96a", "\"I will hear him out. Whatever show he puts on, the Alliance will hear Rizia's answer.\"", new[] { "#118" });
        t.Choice("R96b", "\"He can talk till he's hoarse. Zille isn't his to trade.\"", new[] { "#118" }, condition: $"not ({Lost})");
        t.Choice("R96c", "\"Let him try. I'll answer him on my feet, not my knees.\"", new[] { "#118" }, condition: Lost);
        t.Register();
    }

    // ------------------------------------------------------------------ c416 Rusty on the train

    private static void RegisterRusty()
    {
        var t = new Talk(Rusty, "ZilleWar.Late.Rusty.");
        var trip = new S(
            Ongoing: "I had a brief stop planned in the border town before heading up to the front, where headquarters ran the " +
                     "Zille campaign from a requisitioned railway hotel.",
            Lib: "My itinerary gave me a brief stop in the border town, then the road straight through Zille to Nanta and the " +
                 "strait beyond.",
            Part: "I was due for a brief stop in the border town, only a few miles south of the armistice line.",
            PartBorder: "I was due for a brief stop in the border town, only a few miles south of the new border slicing through " +
                        "Zille.",
            Lost: "I was due for a brief stop in the border town, its streets still packed with refugees from Zille.");
        Swap(t, Rusty, "Trip4", 4, new[] { 10 }, Narr, trip, new[] { "#5" }, when: MaveOurs);
        Swap(t, Rusty, "Trip11", 11, new[] { 9 }, Narr, trip, new[] { "#5" }, when: MaveOurs);
        // Mave Nortus is on the Wehzek side of the armistice line (11 is the visit to the intelligence hub there)
        var tripHeld = new S(
            Lib: "I was due for a brief stop at the last Rizian station before the old border, on the road running through Zille " +
                 "to Nanta and the strait beyond.",
            Part: "I had a brief stop scheduled at the last Rizian station short of the armistice line, right where the Alliance " +
                  "observers had set up their offices.",
            PartBorder: "I had a brief stop scheduled at the last Rizian station short of the new border, right where the Alliance " +
                        "observers had set up their offices.",
            Lost: "My train was due for a brief stop at the last Rizian station before the armistice line, the one I had been " +
                  "warned not to cross.");
        Swap(t, Rusty, "Trip4H", 4, new[] { 10 }, Narr, tripHeld, new[] { "#5" }, when: MaveHeld);
        Swap(t, Rusty, "Trip11H", 11, new[] { 9 }, Narr, tripHeld, new[] { "#5" }, when: MaveHeld);
        var papers = new S(
            Ongoing: "Sunk into the leather divan of my private salon carriage, I rubbed my eyes and returned to the casualty " +
                     "lists from Zille. The columns of names and numbers blurred together.",
            Lib: "Slumped on the leather divan of my private salon carriage, I flipped back through the Zille garrison rosters " +
                 "until the names and numbers began to blur.",
            Part: "From the leather divan of my private salon carriage, I stared down at the armistice line map again until the " +
                  "names and numbers ran together.",
            PartBorder: "From the leather divan of my private salon carriage, I stared down at the map of the new border again " +
                        "until the names and numbers ran together.");
        string signedLost = $"{V(ZilleTreaty.VarKind)} == \"recognized\" or {V(ZilleTreaty.VarKind)} == \"terms\"";
        var papersSigned = new S(Lost: "Half-reclined on the leather divan of my private salon carriage, I read back over the " +
                                       "terms I had signed in Wraclawitz, the letters and figures blurring in the sway of the " +
                                       "train.");
        var papersRefused = new S(Lost: "On the leather divan of my private salon carriage, I unfolded the terms Smolak had laid " +
                                        "before me in Wraclawitz, the ones I had refused to sign. The letters and numbers blurred " +
                                        "across the page.");
        foreach ((string name, int entry, int parent) in new[] { ("Papers12", 12, 7), ("Papers13", 13, 6) })
        {
            Swap(t, Rusty, name, entry, new[] { parent }, Narr, papers, new[] { "#14" });
            Swap(t, Rusty, name + "S", entry, new[] { parent }, Narr, papersSigned, new[] { "#14" }, when: signedLost);
            Swap(t, Rusty, name + "R", entry, new[] { parent }, Narr, papersRefused, new[] { "#14" }, when: $"not ({signedLost})");
        }

        // Rusty's old mines in Auremina: ours (and maybe already promised to him in the security brief), or behind Wehzek lines
        string aur = Auremina;
        string gold = V(VarGold);
        Swap(t, Rusty, "MinesRrg", 109, new[] { 107 }, "Russello Montoro", new S(
            Lib: "\"Word just reached me on the Auremina concession. I owe you a stiff drink, Your Majesty, maybe the whole bottle. " +
                 "Just tell the army to stop blowing up my shafts.\"",
            Part: "\"Word is the Auremina concession came through. I owe you a drink, Your Majesty, maybe two. Shame about that " +
                  "armistice line, though: half my geologists' maps are stuck on the wrong side.\"",
            PartBorder: "\"Word is the Auremina concession came through. I owe you a drink, Your Majesty, maybe two. Shame about " +
                        "that new border, though: half my geologists' maps are stuck on the wrong side.\""),
            new[] { "#140", "#141", "#149", "#153" }, when: And(aur, $"{gold} == \"rrg\""));
        Swap(t, Rusty, "MinesCrown", 109, new[] { 107 }, "Russello Montoro", S.All(
            "\"So the Crown decided to keep Auremina's mines for itself. That stings, Your Majesty, I won't lie. I'll get over " +
            "it, eventually.\""),
            new[] { "MinesHurt", "#149", "#153" }, when: And(aur, $"{gold} == \"crown\"", $"not ({Pledged})"));
        Swap(t, Rusty, "MinesSazon", 109, new[] { 107 }, "Russello Montoro", S.All(
            "\"So House Sazon walked off with Auremina's mines. Brenas aristocrats trying to run a gold operation? Heck, I give " +
            "them a year before they're ringing my office.\""),
            new[] { "MinesHurt", "#149", "#153" }, when: And(aur, $"{gold} == \"sazon\"", $"not ({Pledged})"));
        // he paid six billion for first claim during the war, and got his money back instead of the mines
        Swap(t, Rusty, "MinesCrownP", 109, new[] { 107 }, "Russello Montoro", S.All(
            "\"So the Crown kept Auremina's mines after all. Sure, the Treasury wired my six billion back, credit where it's due. " +
            "Still, Your Majesty, a man pays for first claim, not a polite refund.\""),
            new[] { "MinesHurt", "#149", "#153" }, when: And(aur, $"{gold} == \"crown\"", Pledged));
        Swap(t, Rusty, "MinesSazonP", 109, new[] { 107 }, "Russello Montoro", S.All(
            "\"I hear House Sazon walked off with the mines I paid for first claim on. Got my money back, at least. Brenas aristocrats " +
            "running a gold mine? I give 'em a year.\""),
            new[] { "MinesHurt", "#149", "#153" }, when: And(aur, $"{gold} == \"sazon\"", Pledged));
        t.Choice("MinesHurt", "\"Our soldiers bought those hills in blood, Rusty.\"", new[] { "MinesHurt2" });
        t.Line("MinesHurt2", "Russello Montoro", "\"And Rizian Royal Gold bought the boots on their feet, but sure, who's keeping " +
                                                 "score?\"", new[] { "#123" });
        Swap(t, Rusty, "Mines", 109, new[] { 107 }, "Russello Montoro", new S(
            Ongoing: "\"Headed up to the front, eh? Bring me back a souvenir, Your Majesty. A gold mine would do.\"",
            Lib: "\"I hear Auremina's back in Rizian hands. Do an old friend a favor and tell the army to stop blowing up my shafts.\"",
            Part: "\"I hear Auremina's back in our hands. Shame about that armistice line, though: half my geologists' maps are " +
                  "stuck on the wrong side.\"",
            PartBorder: "\"I hear Auremina's back in our hands. Shame about that new border, though: half my geologists' maps " +
                        "are stuck on the wrong side.\"",
            // Zille city is Wehzek, but the army kept the gold hills (no one has decided who mines them: the brief's choice needs the city)
            Lost: "\"At least we hung on to Auremina, even with Zille city gone. Somebody better decide who's pumping out my old " +
                  "shafts before Smolak comes asking for them back.\""),
            new[] { "#140", "#141", "#149", "#153" }, when: And(aur, $"{gold} ~= \"rrg\" and {gold} ~= \"crown\" and {gold} ~= \"sazon\""));
        Swap(t, Rusty, "MinesLost", 109, new[] { 107 }, "Russello Montoro", new S(
            Part: "\"So Smolak's still squatting on my old mines behind the line. Put in a good word with him for me, would you? " +
                  "The man isn't even digging.\"",
            Lost: "\"Word is Smolak's boys are still parked on my old mines. Real shame, too. I'd just ordered fresh pumps.\""),
            new[] { "MinesNo", "#149", "#153" }, when: And($"not ({aur})", $"not ({Pledged})"));
        // six billion paid for first claim on hills that stayed Wehzek
        Swap(t, Rusty, "MinesLostP", 109, new[] { 107 }, "Russello Montoro", new S(
            Part: "\"So Smolak's still squatting on my old mines behind the line. Six billion for first claim on hills I can wave " +
                  "at through binoculars. Ask him nicely for me, would you?\"",
            Lost: "\"So Smolak's boys are still parked on my old mines. Six billion guilders for first claim on a Wehzek hillside. " +
                  "Remind me to read the fine print next time.\""),
            new[] { "MinesNo", "#149", "#153" }, when: And($"not ({aur})", Pledged));
        t.Choice("MinesNo", "\"Better write those mines off.\"", new[] { "MinesNo2" });
        t.Line("MinesNo2", "Russello Montoro", "\"Never write off gold. Bad for business.\"", new[] { "#123" });
        Swap(t, Rusty, "Bye", 480, new[] { 478, 892 }, "Russello Montoro", new S(
            Ongoing: "\"Sorry to interrupt. Keep your head down up at the front.\"",
            Lib: "\"Sorry to cut into your ride. Give the Alliance hell in Konstantium.\"",
            Part: "\"Sorry to pull you away. Good luck wrangling the Alliance in Konstantium.\"",
            Lost: "\"Hate to interrupt. Give 'em what you can in Konstantium. You'll need the luck.\""), new[] { "#704" });
        t.Register();
    }

    // ------------------------------------------------------------------ c422 the House of Delegates

    private static void RegisterHod()
    {
        var t = new Talk(Hod, "ZilleWar.Late.Hod.");
        Swap(t, Hod, "Hugo27", 27, new[] { 26 }, Hugo, new S(
            Ongoing: "\"Half the capital is chattering about the war in Zille, Your Majesty, and not all of it is kind.\"",
            Part: "\"The capital still won't stop talking about your Mave Nortus meeting with Smolak, Your Majesty. Half call " +
                  "it statesmanship; the rest are Delegates.\"",
            Lost: "\"Tongues are still wagging over Wraclawitz, Your Majesty. Walk in there with your chin up, and don't let them " +
                  "smell blood.\""),
            new[] { "#87", "#48", "#80", "#53" });

        // openings: Zille welcomed home by the sword, or the war mourned
        t.Line("OpenAdarfo", "Adarfo Sotelato", "\"This session opens by welcoming Zille home. Not by treaty alone, mind you, " +
                                                "but on the backs of the miners and farmhands who actually fought for it.\"",
            new[] { "#141" }, condition: Lib, hooks: Talk.From(137));
        t.Line("OpenManus", "Manus Sazon", "\"Let us open today by welcoming Zille back into Rizia, won home at last by the grit " +
                                           "and courage of our soldiers.\"",
            new[] { "#216" }, condition: Lib, hooks: Talk.From(212));
        t.Line("OpenDaria", "Daria de Rava", "\"Before today's business, let us welcome Zille back to the realm, won not by treaty " +
                                             "alone, but by our soldiers' sacrifice.\"",
            new[] { "#633" }, condition: Lib, hooks: Talk.From(617));
        Swap(t, Hod, "Adarfo136", 136, new[] { 135 }, "Adarfo Sotelato", new S(
            Ongoing: "\"Before we read a single bill, we count our dead in Zille. The roll is already too long, and it grows every " +
                     "day.\"",
            Part: "\"We call this House to order over an armistice that silenced the guns and left Zille hacked in half.\"",
            PartBorder: "\"We call this House to order under a new treaty, one that ended the fighting by carving a border straight " +
                        "through Zille.\"",
            Lost: "\"This House opens in mourning today: for the soldiers buried in Zille, and for the Zille they died trying " +
                  "to bring home.\""), new[] { "#405" },
            when: $"not ({AllHeld})");
        // the treaty's Aure term handed over the last Wehzek city: nothing is cut in two
        Swap(t, Hod, "Adarfo136All", 136, new[] { 135 }, "Adarfo Sotelato", new S(PartBorder:
            "\"This session opens under a treaty that ended the war and put Zille back together, even if our soldiers didn't finish " +
            "the job on their own.\""),
            new[] { "#405" }, when: AllHeld);
        Swap(t, Hod, "Manus488", 488, new[] { 211 }, "Manus Sazon", new S(
            Ongoing: "\"We open this session with a prayer for our soldiers in Zille, and for an end to the fighting.\"",
            Lost: "\"We begin today in grief. Zille is gone from us, and far too many of our sons never came home.\""), new[] { "#489" });
        Swap(t, Hod, "Manus488P", 488, new[] { 211 }, "Manus Sazon", new S(
            Part: "\"We begin this session facing a hard truth: the fighting in Zille is over, yet Rizia holds only a fraction " +
                  "of what was promised.\""),
            new[] { "#489" }, when: $"not ({AllHeld})");
        // the treaty's Aure term handed over the last Wehzek city
        Swap(t, Hod, "Manus488A", 488, new[] { 211 }, "Manus Sazon", new S(
            Part: "\"Let us open today acknowledging that the war in Zille is over, and that a treaty finally finished what our " +
                  "soldiers began.\""),
            new[] { "#489" }, when: AllHeld);
        Swap(t, Hod, "Daria621", 621, new[] { 616 }, "Daria de Rava", new S(
            Ongoing: "\"This House opens today standing squarely behind our soldiers in Zille, and the Crown that sent them.\"",
            Part: "\"We open today recognizing that the war in Zille has halted on the line, with Zille city firmly back under " +
                  "Rizian rule.\"",
            Lost: "\"We open today with deep regret, confronting the plain fact that our war in Zille did not reach its goals.\""), new[] { "#624" });
        t.Register();
    }

    // ------------------------------------------------------------------ smaller Turn 8 scenes

    private static void RegisterSmallScenes()
    {
        var w = new Talk(Wedding, "ZilleWar.Late.Wedding.");
        foreach ((string sfx, string state, string text) in new[]
                 {
                     ("On", Ongoing, "The kingdom cheered itself hoarse, yet black mourning armbands for Zille's fallen kept catching " +
                                     "my eye in the crowds."),
                     ("Lib", Lib, "Joy swept the kingdom, doubled by the liberation of Zille. Along the streets, Zillean flags " +
                                  "snapped from the balconies right beside our own."),
                     ("Part", And(Part, $"not ({BorderTreaty})"), "The crowds cheered and raised their glasses, though the armistice " +
                                                                  "line splitting Zille kept a quiet hush under the revelry."),
                     ("PartB", And(Part, BorderTreaty, $"not ({AllHeld})"), "The crowds cheered and raised their glasses, though " +
                                                                            "the new border splitting Zille kept a quiet hush " +
                                                                            "under the revelry."),
                     ("PartAll", AllHeld, "The streets rang with celebration, Zillean flags snapping beside ours, yet the treaty " +
                                          "that ended the war left a sober note hanging under the music."),
                     ("Lost", And(Lost, $"not ({Ceasefire})"), "The crowds did their best to celebrate, yet the defeat in Zille " +
                                                               "hung over the festivities like lingering smoke."),
                     // a ceasefire without the city is no defeat in the papers: the city is simply still Wehzek
                     ("LostCf", And(Lost, Ceasefire), "The crowds cheered along the route, though Zille city remaining in Wehzek " +
                                                      "hands cast a quiet shadow across the festivities."),
                 })
        {
            w.Line("Mood" + sfx, Narr, text, new[] { "#18" }, condition: state, hooks: Talk.From(13));
        }

        w.Register();

        var h = new Talk(HugoLeaves, "ZilleWar.Late.HugoLeaves.");
        Swap(h, HugoLeaves, "Return3", 3, new[] { 84 }, Narr, S.All("A few weeks after I had last sat across from President Smolak, " +
                                                                    "word reached me that my uncle wanted to talk."), new[] { "#82" });
        h.Register();

        var c = new Talk(HugoConfronts, "ZilleWar.Late.HugoConfronts.");
        string ricoGone = "Variable[\"RiziaDLC.Rico_Extradited\"] == true";
        string ricoCell = "Variable[\"RiziaDLC.Rico_Arrested\"] == true and Variable[\"RiziaDLC.Rico_Extradited\"] ~= true";
        string pubbed = "(Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement\"] == true or Variable[\"RiziaDLC.Zille_Publicized_LespianInvolvement_Rusty\"] == true)";
        Swap(c, HugoConfronts, "Rico36", 36, new[] { 11 }, R, S.All(
            "\"I won't lie to you, Uncle. Rico stays right where he is. After everything Zille has cost this kingdom, I refuse " +
            "to gamble on Su Omina's men.\""), new[] { "#37" },
            when: "not (" + ricoGone + ")");
        Swap(c, HugoConfronts, "Rico36X", 36, new[] { 11 }, R, S.All(
            "\"I won't pretend otherwise, Uncle. Wehlen has Rico because he bought us a treaty. After everything Zille has bled " +
            "out of us, I'd sign that deal again.\""), new[] { "#37" },
            when: ricoGone);
        // "I will order his release", "not sure he's innocent", "freed when I say": not while Wehlen holds him (the treaty's Rico clause)
        foreach (int e in new[] { 12, 13, 14 })
        {
            Vanilla.Require(HugoConfronts, e, $"not ({ricoGone})");
        }

        Swap(c, HugoConfronts, "Proof38", 38, new[] { 37 }, Hugo, S.All(
            "\"The whole world now has proof that Lespia planted that bomb! You dragged Rizia into war over a crime my son never " +
            "committed, and you still leave him rotting in a cell.\""),
            new[] { "#39", "#25", "Affair40" }, when: pubbed + " and (" + ricoCell + ")");
        Swap(c, HugoConfronts, "Proof38B", 38, new[] { 37 }, Hugo, S.All(
            "\"The whole world has seen the proof: Lespia was behind it all along. You marched us to war over a bombing my son " +
            "had nothing to do with.\""),
            new[] { "#39", "#25", "Affair40" }, when: pubbed + " and not (" + ricoCell + ")");
        Swap(c, HugoConfronts, "Proof38C", 38, new[] { 37 }, Hugo, S.All(
            "\"We have hard proof that Lespia was the real culprit, Your Majesty. If you shut your ears to it, the Alliance will " +
            "still hear it.\""),
            new[] { "#39", "#25", "Affair40" }, when: "not " + pubbed);
        c.Choice("Affair40", "\"This war belongs to the Crown, Uncle, not you. Keep your hands out of it.\"", new[] { "#18" });
        c.Register();

        var n = new Talk(NightBefore, "ZilleWar.Late.Night.");
        Swap(n, NightBefore, "Lucita204", 204, new[] { 206 }, "Lucita Azaro", new S(
            Ongoing: "\"The Zille casualty lists came in. Someone has to read them.\"",
            Lib: "\"Just tightening up the Zille garrison rosters before morning.\"",
            Part: "\"Dispatches from the armistice line came in. I wanted a look myself.\"",
            PartBorder: "\"Reports from the new border came in. I wanted a look myself.\"",
            Lost: "\"Just counting what's left of our networks in Zille. Smolak's police have been thorough.\""), new[] { "#213", "#215", "#218", "#220" });
        n.Register();
    }

    // ------------------------------------------------------------------ the Turn 8 meeting with Smolak (replaces c424)

    private static void RegisterSmolak()
    {
        var t = new Talk(SmolakConv, "ZilleWar.Late.Smolak8.");
        t.Logic("Start", new[] { "On1", "Lib1", "Part1", "Part1H", "Lost1" }, hooks: Talk.AtStart(SmolakConv),
            script: Set(VarAsked, "false") + "PlayLoopedMusic(\"R_Negotiations\",\"R_Negotiations_Loop\");");

        // ongoing: a back channel in a railway car
        t.Line("On1", Narr, "The meeting took place in a dining car on a siding outside Mave Nortus, its windows taped against blast. The Sordish foreign ministry had arranged it, and a Sordish attaché sat at the far end of the table pretending to read a newspaper.",
            new[] { "On2" }, condition: Ongoing);
        t.Line("On2", Narr, "Smolak showed up twenty minutes late in a greatcoat far too heavy for the season, dropping into the " +
                            "seat opposite me without once offering his hand.",
            new[] { "On3" }, script: "AddConversant(\"Wiktor Smolak (R)\");");
        t.Line("On3", Smolak, "\"No airship this time, Your Majesty. Your artillery seems to take them rather personally.\"", new[] { "On4" });
        t.Line("On4", Smolak, "\"I won't drag this out. Every hour we waste here, your boys and mine lie side by side in the same " +
                              "mud.\"", new[] { "On5" });
        t.Line("On5", Narr, "He flicked a paper napkin across the table. Scrawled on it in his looping hand were three words: " +
                            "line, observers, prisoners.", new[] { "On6" });
        t.Line("On6", Smolak, "\"Guns quiet tonight, right where our armies stand. Alliance observers watching both sides. Prisoners " +
                              "back home before winter. Nobody wins, nobody loses, and we both ride home boasting to our people " +
                              "about our courage.\"",
            new[] { "OnAgain", "OnTwo", "OnHub" });
        // the same offer he made on the telephone during the war (SupplyVoices), refused then
        t.Line("OnAgain", Smolak, "\"Sound familiar? Same deal I gave you over the phone, the night you puffed up and swore Zille " +
                                  "wasn't for sale. The mud hasn't gotten any drier since. My terms haven't sweetened either, " +
                                  "Your Majesty, and neither has your army.\"",
            new[] { "OnTwo", "OnHub" }, condition: $"{V(SupplyWar.VarSmolakAnswer)} == \"refused\"");
        t.Line("OnTwo", Smolak, "\"Besides, forgive an old friend, but two wars at once? Even I stick to one war at a time, and " +
                                "I'm juggling eight wives.\"", new[] { "OnHub" }, condition: PalesWar);
        t.Logic("OnHub", new[] { "OnCease", "OnRefuse", "OnPrisoners" });
        t.Choice("OnCease", "\"Fine. Freeze the line, and let the Alliance count the shells for a change.\"", new[] { "OnCease2" }, script: Set(WarFlow.VarCeasefire, "true"));
        t.Line("OnCease2", Smolak, "\"Wonderful! I knew you were a man of reason. My people will call your people, and then we will both have something to sign.\"", new[] { "OnBye" });
        t.Choice("OnRefuse", "\"Not a chance. No ceasefire while a single Wehzek boot stands on Rizian soil.\"", new[] { "OnRefuse2" },
            script: Add("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower", -1));
        t.Line("OnRefuse2", Smolak, "\"Rizian soil. You keep saying it, as if saying it makes it so. Very well. More mud, then.\"", new[] { "OnBye" });
        t.Choice("OnPrisoners", "\"Pull your army out of Zille, and you can have every last prisoner back by the weekend.\"", new[] { "OnPrisoners2" },
            condition: $"{V(VarAsked)} ~= true and (Variable[\"{ZilleCampaign.VarOpsDone}\"] or 0) >= 1", script: Set(VarAsked, "true"));
        t.Line("OnPrisoners2", Smolak, "\"Those boys? Half of them have already asked for Rizian citizenship, Your Majesty. They " +
                                       "claim your camp food beats my army's rations. Frankly, I'm not sure I even want them back.\"", new[] { "OnHub" });
        t.Line("OnBye", Narr, "Smolak pulled his hat back on and walked out the way he came. The Sordish attache folded his newspaper, " +
                              "rose, and trailed out behind him without a word.", new[] { "End" });

        // liberated: the Kreleck ferry
        t.Line("Lib1", Narr, "The Wehzek ferry pitched at anchor dead center in the Strait of Kreleck, halfway between Nanta and " +
                             "the Wehzek coast. It had taken three days of bickering just to agree on where the middle was.",
            new[] { "Lib2" }, condition: Lib);
        t.Line("Lib2", Narr, "I found President Smolak waiting in the passenger lounge, seated squarely beneath a portrait of " +
                             "himself nobody had bothered to take down. He did not rise.",
            new[] { "Lib3" }, script: "AddConversant(\"Wiktor Smolak (R)\");");
        t.Line("Lib3", Smolak, "\"Your Majesty. While you're making yourself at home in my Zille villa, kindly send back my khisha " +
                               "pipes. My son gave me those.\"", new[] { "Lib4" });
        t.Line("Lib4", Smolak, "\"Don't mistake this for begging. Wehlen never begs. I came for my soldiers. You've got thousands " +
                               "of them sitting in your camps, eating Rizian bread and picking up your songs.\"", new[] { "Lib5" });
        t.Line("Lib5", Smolak, "\"Send them home. Every last man, officers included. Do that, and Wehlen calls the Zille business " +
                               "settled. At least for this year.\"", new[] { "LibHub" });
        t.Logic("LibHub", new[] { "LibFree", "LibRansom", "LibHold" });
        t.Choice("LibFree", "\"They can all go home. Let this be the one part of the war that ends with some grace.\"", new[] { "LibFree2" },
            script: Set(VarPrisoners, "\"released\""));
        t.Line("LibFree2", Smolak, "\"How awfully regal. Rest easy, I'll tell their mothers it was my doing.\"", new[] { "Lib6" });
        t.Choice("LibRansom", "\"Your officers stay put until Wehlen pays for the damage its garrison left in Zille.\"", new[] { "LibRansom2" }, cost: "+2 Budget",
            script: Set(VarPrisoners, "\"ransomed\"") + Add("RiziaDLC.Resources_Budget", 2) + Add("RiziaDLC.Diplomacy_Valgsland_NegotiatingPower", -1));
        t.Line("LibRansom2", Smolak, "\"A king demanding ransom! Marvelous. Six billion guilders for my officers, and not a coin " +
                                     "over. Call it the back rent your father was too polite to collect.\"", new[] { "Lib6" });
        t.Choice("LibHold", "\"They board a ferry the day Wehlen formally recognizes our border on the strait.\"", new[] { "LibHold2" }, script: Set(VarPrisoners, "\"held\""));
        t.Line("LibHold2", Smolak, "\"Let them turn gray in Rizia, then. Better tell your cooks to buy bigger pots.\"", new[] { "Lib6" });
        t.Line("Lib6", Smolak, "\"Oh, before I forget. In Konstantium, I will ask the Alliance to condemn you. Don't take it to " +
                               "heart, Your Majesty. A man has to look like he tried.\"", new[] { "Lib7" });
        t.Line("Lib7", Smolak, "\"Do tell your mother I minded her garden. Well, most of it.\"", new[] { "Lib8" });
        t.Line("Lib8", Narr, "Two blasts of the ferry's horn rattled the glass. By the time I stepped onto the deck, his launch " +
                             "was already halfway to the Wehzek shore.", new[] { "End" }, script: "PlaySoundEffect(\"BoatWhistle\");");

        // divided: the armistice commission
        t.Line("Part1", Narr, "We met for the armistice commission in a village schoolhouse north of Mave Nortus, beneath an Alliance " +
                              "of Nations flag someone had actually ironed for the occasion. Between the two delegations sat an " +
                              "observer from President Nines' office, a stopwatch waiting in his palm.",
            new[] { "Part2" }, condition: And(Part, MaveOurs));
        t.Line("Part1H", Narr, "We convened the armistice commission in a village schoolhouse on the armistice line, within sight " +
                               "of Wehzek-held Mave Nortus. Over the door hung an Alliance of Nations flag someone had actually " +
                               "ironed for the occasion. Between our two delegations sat an observer from President Nines' office, " +
                               "a stopwatch waiting in his palm.",
            new[] { "Part2" }, condition: And(Part, MaveHeld));
        t.Line("Part2", Narr, "Neither of us had planned to come in person, yet here we were, President Smolak and I, both far " +
                              "too proud to admit it.",
            new[] { "Part3" }, script: "AddConversant(\"Wiktor Smolak (R)\");");
        t.Line("Part3", Smolak, "\"Your Majesty! Two grown men, crammed into a schoolroom. What a sight.\"", new[] { "Part4", "Part4A" });
        t.Line("Part4", Smolak, "\"Now, here is our little headache. You are squatting in Zille city, I hold the hills above you, " +
                                "and my boys watch yours shave every morning. Neither of us can live like this forever.\"",
            new[] { "Part4b", "Part5", "Part5A" }, condition: $"not ({Auremina})");
        t.Line("Part4A", Smolak, "\"Here is our little headache. You are squatting in Zille city and on my gold hills. I hold " +
                                 "Isor and Nanta, and my gunboats watch your boys shave on the beach. We cannot live like this " +
                                 "forever.\"",
            new[] { "Part4b", "Part5", "Part5A" }, condition: Auremina);
        // the King himself floated a vote in the House of Delegates (EarlyT7)
        t.Line("Part4b", Smolak, "\"Better yet, I read it right in your own newspapers: the King of Rizia told his House of Delegates " +
                                 "a vote might be the only way this ends. Look at that! We agree already. You even said it before " +
                                 "I did.\"",
            new[] { "Part5", "Part5A" }, condition: WarFlags.L(EarlyT7.VarReferendumFloated));
        t.Line("Part5", Smolak, "\"So here is my generous offer. You turn Zille city over to the Alliance's observers, I keep " +
                                "the hills and the ports, and in five years the Zilleans vote. Oh, so democratic. So terribly " +
                                "modern.\"",
            new[] { "RicoAsk", "PartHub" }, condition: $"not ({Auremina})");
        t.Line("Part5A", Smolak, "\"So here is my generous offer. You turn Zille city and Auremina over to the Alliance's observers, " +
                                 "I keep Isor and Nanta, and in five years the Zilleans vote. Oh, so democratic. So terribly modern.\"",
            new[] { "RicoAsk", "PartHub" }, condition: Auremina);
        t.Logic("PartHub", new[] { "PartLine", "PartRebuild", "PartSwap" });
        t.Choice("PartLine", "\"Every inch Rizia holds stays Rizian. Draw the line right where it stands.\"", new[] { "PartLine2" }, script: Set(VarTerms, "\"line\""));
        t.Line("PartLine2", Smolak, "\"Fine, a border with no name. You will bleed a fortune guarding that strip of dirt, and " +
                                    "so will I. At least the concrete dealers will be smiling.\"", new[] { "PartBye" });
        t.Choice("PartRebuild", "\"Rizia's money goes to rebuilding the city we took. Wehlen can sit on what it holds, for now.\"", new[] { "PartRebuild2" }, cost: "-2 Budget",
            script: Set(VarTerms, "\"rebuild\"") + Add("RiziaDLC.Resources_Budget", -2) + Add("RiziaDLC.Country_PublicOpinion", 1));
        t.Line("PartRebuild2", Smolak, "\"Ha! 'For now,' he says! Get that in your notes, observer.\"", new[] { "PartBye" });
        t.Choice("PartSwap", "\"Trade the prisoners first, Wiktor. Everything else can wait.\"", new[] { "PartSwap2" }, script: Set(VarPrisoners, "\"exchanged\""));
        t.Line("PartSwap2", Smolak, "\"Done. Everything else can wait. If Zille has ever been good at one thing, Your Majesty, " +
                                    "it is waiting.\"", new[] { "PartBye" });
        t.Line("PartBye", Narr, "The observer clicked his stopwatch shut and jotted down the minute. Through the window, I watched " +
                                "a child hawking apples to soldiers from both armies.", new[] { "End" });

        // the King accepted Smolak's full ceasefire terms on the telephone during the war (SupplyVoices): Ricardus was part of them
        string arrested = "Variable[\"RiziaDLC.Rico_Arrested\"] == true";
        t.Line("RicoAsk", Smolak, "\"Oh, one little loose end. On the telephone, the night the guns finally went quiet, you promised " +
                                  "me your cousin Ricardus to answer for Smolak Square. My police have been waiting at the station " +
                                  "ever since, Your Majesty. The poor men are freezing.\"",
            new[] { "RicoGive", "RicoKeep", "RicoFree" }, condition: $"{V(SupplyWar.VarCeasefireTerms)} == \"full\" and Variable[\"RiziaDLC.Rico_Extradited\"] ~= true");
        t.Choice("RicoGive", "\"I gave you my word, and I keep it. Ricardus goes to Wraclawitz.\"", new[] { "RicoGive2" }, condition: arrested,
            script: Set("RiziaDLC.Rico_Extradited", "true") + Add("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower", 1) +
                    "EnableCodexEntry(\"Characters_Family_RicoToras_Extradited\"); ");
        t.Line("RicoGive2", Smolak, "\"There! A man who keeps his word. My boys at the station will be thrilled. Now, where were " +
                                    "we?\"", new[] { "RicoBack" });
        t.Choice("RicoKeep", "\"Let them freeze. Ricardus stays in Rizia. That promise died with the armistice.\"", new[] { "RicoKeep2" }, condition: arrested,
            script: Add("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower", -1));
        t.Choice("RicoFree", "\"Call your police off. Ricardus walks free in Rizia, and he stays free.\"", new[] { "RicoKeep2" }, condition: $"not ({arrested})",
            script: Add("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower", -1));
        t.Line("RicoKeep2", Smolak, "\"Very well. One more grievance for this armistice. I keep a neat collection of them, Your " +
                                    "Majesty. Just ask anyone in Wraclawitz.\"", new[] { "RicoBack" });
        t.Logic("RicoBack", new[] { "RicoBackPart", "RicoBackLost" });
        t.Logic("RicoBackPart", new[] { "PartHub" }, condition: Part);
        t.Logic("RicoBackLost", new[] { "LostHub" }, condition: Lost);

        // lost: terms in Wraclawitz
        t.Line("Lost1", Narr, "Wraclawitz had dressed its summons up as an invitation. Laurento advised me to play along, treat " +
                              "it like one, and go anyway.", new[] { "Lost2" }, condition: Lost);
        t.Line("Lost2", Narr, "Smolak received me at the presidential palace, in a room plastered with photographs of his army " +
                              "in Zille. He had picked the chairs himself; the moment I sat down, I realized mine was lower.",
            new[] { "Lost3" }, script: "AddConversant(\"Wiktor Smolak (R)\");");
        t.Line("Lost3", Smolak, "\"Your Majesty! Welcome to Wehlen at last. You were once so keen to pay us a visit, I thought " +
                                "you ought to see the place for yourself.\"", new[] { "Lost4", "Lost4H" });
        t.Line("Lost4", Smolak, "\"I will keep this short. The war you started cost Wehlen dearly, and somebody has to settle " +
                                "the tab. Nine billion guilders, in Rizian money, since you prize it so highly. After that, a " +
                                "border at Mave Nortus with not one Rizian gun within twenty kilometers of it.\"", new[] { "Lost5" }, condition: MaveOurs);
        t.Line("Lost4H", Smolak, "\"I won't keep you. The war you started cost Wehlen dearly, and Wehlen expects to be paid. Nine billion guilders, in Rizian money, since you are so fond of it. Until then, Mave Nortus stays where it is. My soldiers have grown fond of the place.\"",
            new[] { "Lost5" }, condition: MaveHeld);
        t.Line("Lost5", Smolak, "\"Oh, and one small keepsake. Your mother's old house in Zille's harbor district. My son has " +
                                "taken quite a shine to the place.\"", new[] { "RicoAsk", "LostHub" });
        t.Logic("LostHub", new[] { "LostPay", "LostRefuse" });
        t.Choice("LostPay", "\"Take your money. Rizia pays not because Wehlen won, but to spare my soldiers' families years of " +
                            "watching this war dragged through the courts.\"", new[] { "LostPay2" },
            cost: "-3 Budget", script: Set(VarTerms, "\"paid\"") + Add("RiziaDLC.Resources_Budget", -3));
        t.Line("LostPay2", Smolak, "\"Now there is a king who learns his lessons. Wehlen is pleased to accept.\"", new[] { "Lost6" });
        t.Choice("LostRefuse", "\"You won't get a single guilder out of me. Take it to the Alliance.\"", new[] { "LostRefuse2" }, script: Set(VarTerms, "\"refused\""));
        t.Line("LostRefuse2", Smolak, "\"Oh, count on it. Konstantium is a treat this time of year.\"", new[] { "Lost6" });
        t.Line("Lost6", Smolak, "\"And the house?\"", new[] { "LostHouse", "LostNoHouse" });
        t.Choice("LostHouse", "\"Have the house, then. Just keep my mother's name out of your speeches.\"", new[] { "LostHouse2" }, script: Set(VarEstelaHome, "true"));
        t.Line("LostHouse2", Smolak, "\"Done! There, you see? Even now, you and I know how to make a deal.\"", new[] { "LostBye" });
        t.Choice("LostNoHouse", "\"Steal it the same way you stole the rest of Zille.\"", new[] { "LostNoHouse2" });
        t.Line("LostNoHouse2", Smolak, "\"Already done, Your Majesty. I was only being polite about the deed.\"", new[] { "LostBye" });
        t.Line("LostBye", Narr, "Wehzek flags lined Wraclawitz all along my drive to the airfield. As we passed the railway station, " +
                                "I caught sight of the wall where someone had chalked the names of the men who never came home " +
                                "from Zille.", new[] { "End" });

        t.End();
        t.Register();
    }
}
