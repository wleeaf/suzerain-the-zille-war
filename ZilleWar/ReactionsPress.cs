using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.Talk;

namespace ZilleWar;

/// <summary>
/// The papers react to two wartime policies that nothing else ever read back:
/// - RefugeeBoats: the King's Turn 5 answer on the Wehzek boats in the Gulf of Moridia (EarlyT5 B_R1 / B_R3,
///   <see cref="EarlyT5.VarRefugeePolicy"/> "corridor" / "closed"). At the first step of Turn 6 (before Phase III) the Voice of
///   Rizia reports a turned-back boat that capsized ("closed"), or Geopolitico reports the corridor's reception abroad
///   ("corridor"). Lucita pays off her Turn 5 warning on the way into Terador (T6 P_LucitaAzaroUpdate). "screen" is told at the
///   treaty (SmolakInterneesAtTreaty).
/// - VoiceZilleRegime: the Turn 8 occupation policy of a liberated Zille (<see cref="LateT8.VarOccupation"/> martial / amnesty /
///   generals), in the Voice of Rizia and the Royal Herald on the step after the security brief.
/// Perception effects are lasting rows in vanilla's perception recompute, switched by a value this module keeps for a two-turn
/// window (one-off changes would be erased by the recompute). Every item is war-only: both policies exist only in a war game.
/// </summary>
internal static class ReactionsPress
{
    // ---- once-keys (registered: saved with the game, cleared by a new game)
    private const string NewsBoats = "ZilleWar.News_Boats";
    private const string NewsOccupation = "ZilleWar.Late_News_Occupation";

    // ---- perception windows: -1, 0 or +1 while the window is open (exposed to expresso as numbers)
    private const string PerceptionBoats = "ZilleWar.Press_BoatsPerception";
    private const string PerceptionOccupation = "ZilleWar.Press_OccupationPerception";

    /// <summary>The policy turns: the boats are decided on Turn 5, the occupation on Turn 8. Each row lasts until policy turn + 2.</summary>
    private const int BoatsTurn = 5;
    private const int OccupationTurn = 8;

    private const string PerceptionRows = "Diplomacy_GlobalPerceptionMisc";

    private const string Lucita = "Lucita Azaro";

    public static void Register()
    {
        foreach (string v in new[] { NewsBoats, NewsOccupation, PerceptionBoats, PerceptionOccupation })
        {
            Variables.Register(v);
        }

        Vanilla.Expose(PerceptionBoats, isBool: false);
        Vanilla.Expose(PerceptionOccupation, isBool: false);
        foreach (string v in new[] { PerceptionBoats, PerceptionOccupation })
        {
            WarDecrees.AddRow(PerceptionRows, $"{v} <= -1", "RiziaDLC.Country_GlobalPerception -= 1;");
            WarDecrees.AddRow(PerceptionRows, $"{v} >= 1", "RiziaDLC.Country_GlobalPerception += 1;");
        }

        LucitaOnTheBoats();
    }

    public static void OnStep()
    {
        if (!GameState.IsCurrentStoryPack(SuzerainStoryPackInfo.Rizia) || !Variables.GetBool(WarFlags.Declared))
        {
            return;
        }

        int turn = GameState.CurrentTurnNum ?? 0;
        CloseWindow(PerceptionBoats, BoatsTurn, turn);
        CloseWindow(PerceptionOccupation, OccupationTurn, turn);
        // martial law lifted on Smolak's Turn 9 call (ReactionsForeign): the curfew story stops counting against Rizia
        if (Variables.GetBool(ReactionsForeign.VarMartialLifted) && Variables.GetInt(PerceptionOccupation) < 0)
        {
            Variables.Set(PerceptionOccupation, 0);
        }

        Boats(turn);
        Occupation(turn);
    }

    /// <summary>A perception row lasts while the turn is at most the policy turn + 2.</summary>
    private static void CloseWindow(string v, int policyTurn, int turn)
    {
        if (turn > policyTurn + 2 && Variables.GetInt(v) != 0)
        {
            Variables.Set(v, 0);
        }
    }

    private static bool Once(string guard)
    {
        if (Variables.GetBool(guard))
        {
            return false;
        }

        Variables.Set(guard, true);
        return true;
    }

    private static string P(params string[] paragraphs) => string.Join("\n\n", paragraphs);

    // ================================================================== RefugeeBoats

    private static string Policy => Variables.GetString(EarlyT5.VarRefugeePolicy) ?? string.Empty;

    /// <summary>
    /// Turn 6 only (an older save loaded later does not get a stale story). The policy is set at T5 s4 only while the war is
    /// fought, and nothing ends the war between T5 s4 and Phase III (T6 s1), so the war is normally still on here; the closing
    /// line of the Voice still follows the state, for a save loaded mid-turn.
    /// </summary>
    private static void Boats(int turn)
    {
        string policy = Policy;
        if (turn != 6 || policy is not ("closed" or "corridor") || !Once(NewsBoats))
        {
            return;
        }

        if (policy == "closed")
        {
            Variables.Set(PerceptionBoats, -1);
            NewsWire.Publish("Boats", "V", "The Boat Off Sallabes", P(
                "Nine people drowned in the Gulf of Moridia last week, every last one of them a woman or a child. The next morning, " +
                "fishermen brought their bodies ashore after a fishing boat carrying Wehzek families from the Zille coast capsized. " +
                "Hours earlier, a Rizian navy patrol off Sallabes had turned it back.",
                "Every hour since, Wehzek radio has read out the patrol boat's name. All the Admiralty offers in reply is that " +
                "the crew followed orders. Nobody in Porte Drazon doubts the sailors obeyed. The orders are what stink.",
                "The Palace told the navy to turn those boats away, arguing the fleet had a war to fight. " +
                (WarFlow.AtWar
                    ? "His Majesty still has his war. Apparently, so does the sea."
                    : "In Zille, the guns have finally gone quiet. The sea has not.")));
            return;
        }

        Variables.Set(PerceptionBoats, 1);
        NewsWire.Publish("Boats", "G", "Alliance Relief Officials Praise Rizia's Gulf Corridor", P(
            "PORTE DRAZON: Alliance of Nations relief officials reported this week that several thousand Wehzek civilians from " +
            "the Zille coast have reached Rizia via the Gulf of Moridia corridor opened by the Rizian government for families " +
            "fleeing the fighting.",
            "\"Wartime governments are seldom measured by how they treat an adversary's civilians,\" one official told Geopolitico. " +
            "\"For once, Porte Drazon has handed us a policy we can endorse without caveats.\" The families are being housed in " +
            "reception centers in Brenas, with the Rizian treasury footing the bill.",
            "Wraclawitz, predictably, sees darker motives. Wehzek state radio alleges that Rizian intelligence officers are working " +
            "the reception centers to recruit informers among the refugees, branding the corridor \"a door left open for spies.\" " +
            "The Rizian government brushed the charge aside. Neither side's account could be independently verified."));
    }

    /// <summary>
    /// Terador, Turn 6 s9 (c375): on the way from the airbase into the city, Lucita pays off her Turn 5 warning
    /// ("remember that you gave the order... when the first one doesn't make it home"). Only after the Voice story ran, and only
    /// while she is free (the fragment itself also needs Lucita_Arrested == false).
    /// [778] "On the way back to the motorcade, she asked me to accompany her downtown." -> [8] (Terador's center).
    /// </summary>
    private static void LucitaOnTheBoats()
    {
        var t = new Talk("Rizia/Turn 6/P_LucitaAzaroUpdate", "ZilleWar.RP.Lucita.");
        string cond = $"{WarFlags.LDeclared} and Variable[\"{EarlyT5.VarRefugeePolicy}\"] == \"closed\" and " +
                      $"Variable[\"{NewsBoats}\"] == true and Variable[\"RiziaDLC.Lucita_Arrested\"] ~= true";
        t.Line("Boats", Narrator,
            "As the car pulled away, she drew a folded Voice of Rizia from her coat and set it across my knee, already creased " +
            "open to the story on the boat off Sallabes.",
            new[] { "Boats2" }, condition: cond, hooks: From(778));
        t.Line("Boats2", Lucita,
            "\"When you gave that order, Your Majesty, I asked you to remember it the day the first one didn't make it home. Nine, " +
            "this time.\"",
            new[] { "Boats3" });
        t.Line("Boats3", Narrator, "She turned to the window, silent until the car stopped.", new[] { "#8" });
        t.Register();
    }

    // ================================================================== VoiceZilleRegime

    private static bool Decree(string key) => Variables.GetBool($"ZilleWar.Decree_{key}");

    /// <summary>
    /// Turn 8, on the first step after the security brief set the policy (it is set at T8 s1, which the step evaluation at s1
    /// precedes). Liberated games only: the choice is offered only there.
    /// </summary>
    private static void Occupation(int turn)
    {
        string occ = Variables.GetString(LateT8.VarOccupation) ?? string.Empty;
        if (turn != 8 || occ is not ("martial" or "amnesty" or "generals") || !ZilleCampaign.Liberated || !Once(NewsOccupation))
        {
            return;
        }

        bool schools = Decree("WehzekSchools"), oath = Decree("LoyaltyOath");
        NewsWire.Batch(() =>
        {
            switch (occ)
            {
                case "martial":
                    Variables.Set(PerceptionOccupation, -1);
                    NewsWire.Publish("Occupation", "V", "Zille Under Curfew", P(
                        "Along the Wehzek streets of Zille's harbor district, curfew falls at eight. By half past seven the shutters " +
                        "are pulled tight, leaving empty lanes to army patrols with orders to detain anyone still caught outdoors.",
                        (schools
                            ? "His Majesty's own decree supposedly guarantees Wehzek schools in Zille. That did not stop the army " +
                              "from arresting a Wehzek schoolteacher on Tuesday for teaching his pupils a Wehzek song."
                            : oath
                            ? "The loyalty oath was meant to turn Zille's teachers into the Crown's own men. Much good it did " +
                              "one of them on Tuesday, when the army arrested him for teaching his class a Wehzek song."
                            : "On Tuesday, the army arrested a schoolteacher. According to his neighbors, the man's great crime " +
                              "was teaching his class a Wehzek song.") +
                        " Under the emergency decrees, he sits in custody without charge.",
                        "The Palace insists martial law stays until the last Wehzek rifle is turned in. The Voice of Rizia has " +
                        "only one question: just how many songs does that take?"));
                    NewsWire.Publish("Occupation", "RH", "Order in the North", P(
                        "The Palace confirmed this week that martial law will stand in Zille until the last Wehzek rifle is turned " +
                        "in. Army commanders report calm, orderly streets across our liberated city after dark, with weapons hidden " +
                        "during the war surrendered daily.",
                        "\"Zille has suffered more than its share of chaos,\" one garrison officer told the Herald. \"Ordinary " +
                        "citizens only ask to sleep soundly in their beds. Thanks to His Majesty, they finally can.\""));
                    break;

                case "amnesty":
                    Variables.Set(PerceptionOccupation, 1);
                    NewsWire.Publish("Occupation", "RH", "An Amnesty for Zille", P(
                        "In an act of royal clemency, His Majesty has extended amnesty to every Wehzek conscript in Zille who " +
                        "lays down his arms. Any man who turns in his rifle will face no prosecution for having served under the " +
                        "Wehzek flag.",
                        "\"His Majesty entered Zille as a liberator, never a jailer,\" a palace spokesman declared. \"Anyone prepared " +
                        "to live in peace beneath the Crown of Rizia will find a welcome here.\""));
                    NewsWire.Publish("Occupation", "V", "A Kinder Peace", P(
                        "Few readers look to the Voice of Rizia for applause directed at the Palace, least of all over Zille. " +
                        "This week, credit is due. Extending amnesty to Wehzek conscripts was the right call, and no easy one " +
                        "when the generals were clamoring for martial law.",
                        (Policy == "closed"
                            ? "The same Crown that turned Wehzek boats away in the Gulf during the war has found a measure of " +
                              "mercy since, and we welcome it. "
                            : "") +
                        (oath
                            ? "Such clemency sits awkwardly beside the oath now demanded of every teacher and clerk in Zille. " +
                              "Even so, a kinder peace is still worth having."
                            : "A kinder peace is worth having, however late it comes. One only hopes it outlives the Palace's " +
                              "patience.")));
                    break;

                default:
                    string admin = Variables.GetString(EarlyT7.VarZilleAdmin) ?? string.Empty;
                    NewsWire.Publish("Occupation", "V", "Who Governs Zille?", P(
                        admin switch
                        {
                            "brenas" => "King Romus assured the House of Delegates that Zille would return to the province of " +
                                        "Brenas. Fine words, yet the army still runs the place, and the Palace has now announced " +
                                        "it will leave the city in the generals' hands for the time being.",
                            "imperii" => "King Romus told the House of Delegates that Porte Drazon itself would govern Zille. " +
                                         "Yet the capital has not sent a single official to do the job, and the Palace now admits " +
                                         "it will leave the city in the generals' hands for the time being.",
                            "undecided" => "When the House of Delegates squabbled over who should govern Zille, King Romus ruled " +
                                           "that the matter could wait. Wait it has. Now the Palace says it will leave the city " +
                                           "in the generals' hands for the time being.",
                            _ => "Months after Zille's liberation, not one civilian official governs the city. The Palace seems " +
                                 "content to leave the place in the generals' hands for the time being.",
                        },
                        "That leaves colonels deciding which shops may open, which schools may teach, and whose house is billeted. " +
                        "The officers never asked for the job, and the people of Zille were never asked at all.",
                        "A province is not a barracks. The Voice of Rizia has one plain question for the Palace: who actually " +
                        "governs Zille, and when does he mean to show up?"));
                    break;
            }
        });
    }
}
