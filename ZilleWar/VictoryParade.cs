using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.Talk;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// What a won war feels like.
/// - The end of the war moves public opinion: a liberation is a national celebration (+6), a divided Zille a relief (+2), a lost
///   war a grievance (-3, or -1 when the King sought the ceasefire himself). Each phase that wins a city lifts it by one, and each
///   phase that loses one costs one.
/// - The Turn 6 House of Delegates election (vanilla c366, run inside the royal council) counts the war: a liberation gives the
///   Rizian National Coalition three more points, a divided Zille one; a lost war gives the RPP two (one after a ceasefire).
///   The council's results (SweepEarlyT6Home) say so.
/// - After the peace talks that follow a liberation, the King rides into Zille in a victory parade (R_ForThePeople, then R_Fruition), names the
///   square that bore Smolak's name, and speaks to the crowd. After a divided war, a smaller homecoming to Zille city.
/// </summary>
internal static class VictoryParade
{
    private const string Conv = "ZilleWar/Late/VictoryParade";
    private const string Frag = "ZilleWar.Late_VictoryParade";
    public const string VarOffered = "ZilleWar.Victory_ParadeOffered";
    public const string VarEndTurn = "ZilleWar.Victory_EndTurn";
    public const string VarOpinionApplied = "ZilleWar.Victory_OpinionApplied";
    /// <summary>"fedo" | "liberation" | "romus" | "fallen" | "" (the square once called Smolak Square)</summary>
    public const string VarSquare = "ZilleWar.Victory_SquareName";
    /// <summary>The King gave the square back Duke Fedo Sazon's name himself: House Sazon remembers (a House recompute row).</summary>
    private const string VarFedoByKing = "ZilleWar.Victory_FedoByKing";
    public const string VarSpeech = "ZilleWar.Victory_Speech";

    private const string Opinion = "RiziaDLC.Country_PublicOpinion";
    private const string Estela = "Estela Toras";
    private const string Carlos = "Carlos Robles Azaro";

    public static void Register()
    {
        foreach (string v in new[] { VarOffered, VarEndTurn, VarOpinionApplied, VarSquare, VarSpeech, VarFedoByKing })
        {
            Variables.Register(v);
        }

        // vanilla recomputes House standing after every fragment: a one-off +1 in the choice's script would be gone at once
        Vanilla.Expose(VarFedoByKing);
        WarDecrees.AddRow("HouseOpinions_DialoguesTwelve", $"{VarFedoByKing} == true", "RiziaDLC.Country_HouseSazon += 1;");

        Vanilla.Expose(VarSquare, isBool: false);
        ConversationRegistry.RegisterConversation(Conv);

        // The election tally (vanilla c366 node 1 starts it): the war counts.
        Vanilla.AppendScript("Rizia/Turn 6/Calculations", 1,
            $"if {LK.Lib} then Variable[\"RiziaDLCIsolated.Turn06_VotingCalc_RNC\"] = (Variable[\"RiziaDLCIsolated.Turn06_VotingCalc_RNC\"] or 0) + 3 " +
            $"elseif {LK.Part} then Variable[\"RiziaDLCIsolated.Turn06_VotingCalc_RNC\"] = (Variable[\"RiziaDLCIsolated.Turn06_VotingCalc_RNC\"] or 0) + 1 " +
            $"elseif {LK.Lost} and not ({LK.Ceasefire}) then Variable[\"RiziaDLCIsolated.Turn06_VotingCalc_RPP\"] = (Variable[\"RiziaDLCIsolated.Turn06_VotingCalc_RPP\"] or 0) + 2 " +
            $"elseif {LK.Lost} then Variable[\"RiziaDLCIsolated.Turn06_VotingCalc_RPP\"] = (Variable[\"RiziaDLCIsolated.Turn06_VotingCalc_RPP\"] or 0) + 1 end");

        RegisterTalk();
    }

    /// <summary>Called once, when the war ends (WarFlow).</summary>
    public static void OnWarEnded()
    {
        if (Variables.GetBool(VarOpinionApplied))
        {
            return;
        }

        Variables.Set(VarOpinionApplied, true);
        Variables.Set(VarEndTurn, GameState.CurrentTurnNum ?? 0);
        bool lib = ZilleCampaign.Liberated;
        bool city = Variables.GetBool(ZilleOperation.CapturedVar("Zille"));
        bool cease = Variables.GetBool(WarFlow.VarCeasefire);
        int delta = lib ? 6 : city ? 2 : cease ? -1 : -3;
        Variables.Set(Opinion, Variables.GetInt(Opinion) + delta);
        Core.Log.Msg($"The end of the war moves public opinion by {delta:+0;-0}.");
    }

    /// <summary>
    /// A phase moves the country by what it did: a city won (the whole aim, part of it, or a city off the plan, Rizian towns
    /// taken back included) lifts it by one, a city lost costs one, and a phase that won one and lost another leaves it where it was.
    /// </summary>
    public static void OnPhaseResult(bool won, int gains, int losses)
    {
        int delta = (won || gains > 0 ? 1 : 0) - (losses > 0 ? 1 : 0);
        Variables.Set(Opinion, Variables.GetInt(Opinion) + delta);
        Core.Log.Msg($"The phase moves public opinion by {delta:+0;-0;0} (aim reached={won}, cities won {gains}, lost {losses}).");
    }

    /// <summary>Every step: offer the parade on the turn after a liberation (or the homecoming after a divided war).</summary>
    public static void OnStep()
    {
        if (!Variables.GetBool(WarFlags.Declared) || WarFlow.AtWar || Variables.GetBool(VarOffered))
        {
            return;
        }

        int turn = GameState.CurrentTurnNum ?? 0, step = GameState.CurrentStepNum ?? 0;
        // A save whose war ended under an older build never recorded it: book it now, as if it ended last turn.
        if (!Variables.GetBool(VarOpinionApplied) && turn > 0)
        {
            OnWarEnded();
            Variables.Set(VarEndTurn, Math.Max(1, turn - 1));
        }

        int end = Variables.GetInt(VarEndTurn);
        bool lib = ZilleCampaign.Liberated;
        bool part = !lib && Variables.GetBool(ZilleOperation.CapturedVar("Zille"));
        string kind = Variables.GetString(ZilleTreaty.VarKind);
        if ((!lib && !part) || end <= 0 || turn <= end || turn > 9 || string.IsNullOrEmpty(kind) || kind == "nil")
        {
            return;
        }

        try
        {
            GameState.AddCustomConversation(Conv);
            if (GameState.AddCustomStoryFragment(new CustomConversationFragment(Frag, SuzerainStoryPackInfo.Rizia, "Rizia_City_Zille",
                    lib ? "Victory Parade in Zille" : "Homecoming in Zille City", lib ? "Fedo Square, Zille" : "Zille City",
                    Il2Cpp.ConversationData.ConversationType.Personal, Conv)))
            {
                Variables.Set(VarOffered, true);
            }
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Adding the victory parade failed: {ex}");
        }
    }

    private static void RegisterTalk()
    {
        var t = new Talk(Conv, "ZilleWar.Victory.");
        string lib = LK.Lib, part = LK.Part;
        string fedoUp = WarFlags.L(CityEvents.Flag("Zille_BannerRaised"));
        const string march = "PlayLoopedMusic(\"R_ForThePeople\",\"R_ForThePeople_Loop\"); ";
        const string climax = "PlayLoopedMusic(\"R_Fruition\",\"R_Fruition_Loop\"); ";
        t.Logic("Start", new[] { "Lib1", "Part1" }, hooks: AtStart(Conv));

        // ---------------------------------------------------------------- the parade
        t.Line("Lib1", Narr, "Zille smelled of wet paint and salt, the harbor shutters brushed over in Crown colors overnight. " +
                             "Not a Wehzek street sign remained. All the way from the station, balconies flew creased flags that " +
                             "had waited years at the bottom of a drawer.",
            new[] { "Lib2" }, condition: lib, script: march);
        t.Line("Lib2", Narr, "I took the head of the column, General Carlos a length behind me. On my orders, the men who had " +
                             "won the city marched behind us in their field uniforms, creased and faded, still wearing the battered " +
                             "boots of the Zille front.",
            new[] { "Lib2C" });
        t.Line("Lib2C", Carlos, "\"Your Majesty, the men are wondering if they have your leave to finally get out of those boots.\"", new[] { "Lib3" });
        t.Line("Lib3", Narr, "The crowd's roar swallowed the band whole. Old women lifted faded photographs of pre-lease Zille " +
                             "as high as they could reach. High on his father's shoulders, a boy saluted company after company " +
                             "until his arm finally gave out.",
            new[] { "Lib4E", "Lib4" }, script: "PlaySoundEffect(\"CheerCrowd\");");
        t.Line("Lib4E", Narr, "Behind the guard of honor, my mother sat still in the open car. She did not wave. Her eyes traveled " +
                              "from window to window along the harbor district, unhurried, as if counting every one.",
            new[] { "Lib4M" }, condition: $"{Not(LateT8.VarEstelaHome)}");
        t.Line("Lib4M", Estela, "\"Twenty-five years, Romus. I'd nearly made my peace with only ever seeing it again in my dreams.\"", new[] { "Lib4" });
        t.Line("Lib4", Narr, "At the end of the harbor road the column turned into the great square, the one Wehlen had named after its president. The Wehzek plaque had been pried off the wall the week our soldiers arrived. The square was waiting for a name.",
            new[] { "NameFedo", "NameMenu" });
        t.Line("NameFedo", Narr, "Someone had beaten us to it. The old enamel sign was already screwed back onto the wall, hanging " +
                                 "a little crooked: Fedo Square. The crowd roared for it as we passed, as if the plate itself " +
                                 "had marched in with us.",
            new[] { "Speech" }, condition: fedoUp, script: Set(VarSquare, "\"fedo\""));
        t.Logic("NameMenu", new[] { "Name1", "Name2", "Name3", "Name4" }, condition: $"not ({fedoUp})");
        t.Choice("Name1", "\"Put its old name back where it belongs. Fedo Square, as it was before the lease.\"", new[] { "Named" }, script: Set(VarSquare, "\"fedo\"") + Set(VarFedoByKing, "true"));
        t.Choice("Name2", "\"Liberation Square. Every Wehzek who crosses it can live with the reminder.\"", new[] { "Named" }, condition: lib, script: Set(VarSquare, "\"liberation\"") + Add(Opinion, 1));
        t.Choice("Name3", "\"Romus Square. No need for false modesty when a king actually delivers.\"", new[] { "NamedRomus" }, cost: "+1 Authority",
            script: Set(VarSquare, "\"romus\"") + Add("RiziaDLC.Resources_Authority", 1) + Add("RiziaDLC.LeaningValue_Democratic", -1));
        t.Choice("Name4", "\"The Square of the Fallen. It belongs to the men who paid for it and couldn't march in today.\"", new[] { "Named" }, script: Set(VarSquare, "\"fallen\""));
        t.Line("Named", Narr, "An aide scribbled it down on the spot. Before nightfall the local sign painters had the letters " +
                              "fresh on the wall, and by morning half of Zille was already using it.", new[] { "Speech", "PartEnd" });
        t.Line("NamedRomus", Narr, "An aide jotted it down without blinking. By dusk the sign painters had my name across the " +
                                   "wall in letters a touch larger than I had asked for. Not a soul in the crowd seemed to mind.", new[] { "Speech", "PartEnd" });

        t.Line("Speech", Narr, "A wooden stand had been thrown up at the foot of the old customs house. The planks gave under " +
                               "my boots as I climbed, the band fell silent, and the whole square hushed at once, solemn as a " +
                               "sanctuary.",
            new[] { "S1", "S2", "S3" }, condition: lib, script: climax);
        t.Choice("S1", "\"This victory belongs to the soldiers who won it. Every one standing in these ranks today, and every " +
                       "one who could not march in beside them.\"", new[] { "S1a" },
            script: Set(VarSpeech, "\"soldiers\"") + Add(Opinion, 1));
        t.Line("S1a", Narr, "The soldiers in the square stood straighter. Somewhere in the crowd, a woman started to cry, and then she started to cheer, and then the whole square was cheering with her.", new[] { "Close" },
            script: "PlaySoundEffect(\"CheerCrowd2\");");
        t.Choice("S2", "\"People of Zille, you are home. You always were. It just took the rest of us twenty-five years to find " +
                       "our way back and fetch you.\"", new[] { "S2a" },
            script: Set(VarSpeech, "\"home\"") + Add(Opinion, 2));
        t.Line("S2a", Narr, "The roar hit me in the chest like a wave of heat. Down by the water, the harbor sanctuary's bells " +
                            "broke into a wild peal; nobody ever did find out who had scrambled up the tower.", new[] { "Close" },
            script: "PlaySoundEffect(\"Jubilee\");");
        t.Choice("S3", "\"Let the world remember this day: what this Crown swears to do, this Crown delivers.\"", new[] { "S3a" }, cost: "+1 Authority",
            script: Set(VarSpeech, "\"crown\"") + Add("RiziaDLC.Resources_Authority", 1));
        t.Line("S3a", Narr, "The cheering came a beat late, and then it came all at once. From the stand I could see the strait beyond the harbor, and beyond it, very faint, the Wehzek shore.", new[] { "Close" },
            script: "PlaySoundEffect(\"CheerCrowd2\");");
        t.Line("Close", Narr, "The parade ran till dusk, and the celebrating lasted till morning. When I left Zille, street sweepers " +
                              "were still raking trampled paper flags into carts.",
            new[] { "CloseE", "End" });
        t.Line("CloseE", Estela, "\"One promise kept, darling. Now get back to Porte Drazon and see to the rest of them.\"", new[] { "End" }, condition: $"{Not(LateT8.VarEstelaHome)}");

        // ---------------------------------------------------------------- the homecoming (divided)
        // Where the line runs: on the hills above the harbor, or far to the north when Auremina and its gold hills are Rizian.
        // After a Mave Nortus border treaty it is a border, not an armistice line.
        string aure = LK.Auremina, noAure = $"not ({LK.Auremina})", border = LK.BorderTreaty, noBorder = $"not ({LK.BorderTreaty})";
        const string sunrise = "PlayLoopedMusic(\"R_Sunrise\",\"R_Sunrise_Loop\"); ";
        t.Logic("Part1", new[] { "Part1H", "Part1HB", "Part1N", "Part1NB" }, condition: part);
        t.Line("Part1H", Narr, "There was no parade. Zille city barely had enough intact streets left to hold one, and the armistice " +
                               "line still cut along the hills right above the harbor.",
            new[] { "Part2" }, condition: LK.And(noAure, noBorder), script: sunrise);
        t.Line("Part1HB", Narr, "There was no parade. Zille city barely had enough intact streets left to hold one, and the new " +
                                "border now cut along the hills right above the harbor.",
            new[] { "Part2" }, condition: LK.And(noAure, border), script: sunrise);
        t.Line("Part1N", Narr, "There was no parade. Zille city barely had enough intact streets left to hold one, even with the " +
                               "armistice line pushed far to the north now, beyond the gold hills of Auremina.",
            new[] { "Part2" }, condition: LK.And(aure, noBorder), script: sunrise);
        t.Line("Part1NB", Narr, "There was no parade. Zille city barely had enough intact streets left to hold one, even with " +
                                "the new border drawn far to the north now, beyond the gold hills of Auremina.",
            new[] { "Part2" }, condition: LK.And(aure, border), script: sunrise);
        t.Line("Part2", Narr, "I went on foot from the station to the harbor, the Golden Guard and a handful of officers at my " +
                              "side. The crowd barely cheered; they closed in around us instead, reaching out to brush a sleeve " +
                              "or lift a child into view.",
            new[] { "Part2C", "Part2CN" }, script: "PlaySoundEffect(\"Murmuring\");");
        t.Line("Part2C", Carlos, "\"Their field glasses can look right down this street, Your Majesty. I'd rather we didn't linger.\"", new[] { "Part3" }, condition: noAure);
        t.Line("Part2CN", Carlos, "\"The Wehzeks are beyond the hills now, Your Majesty. Frankly, a crowd this thick worries me " +
                                  "more than they do. I wouldn't linger.\"",
            new[] { "Part3" }, condition: aure);
        t.Line("Part3", Narr, "In the great square, only a bare patch showed where the Wehzek plaque had been pried off the wall. " +
                              "It waited for a name.", new[] { "NameFedoP", "NameMenu" });
        t.Line("NameFedoP", Narr, "Someone had already screwed the old enamel sign back onto the wall: Fedo Square. Beneath it " +
                                  "stood an old man holding his hat in both hands, head bowed as if at a grave.",
            new[] { "PartEnd" }, condition: fedoUp, script: Set(VarSquare, "\"fedo\""));
        t.Logic("PartEnd", new[] { "PartEndH", "PartEndHB", "PartEndN" }, condition: part);
        t.Line("PartEndH", Narr, "I stayed until dark anyway. Up on the ridge across the line, someone kept their field glasses " +
                                 "trained on us and never once looked away.",
            new[] { "End" }, condition: LK.And(noAure, noBorder));
        t.Line("PartEndHB", Narr, "I stayed until dark anyway. Up on the ridge across the border, someone kept their field glasses " +
                                  "trained on us and never once looked away.",
            new[] { "End" }, condition: LK.And(noAure, border));
        t.Line("PartEndN", Narr, "I stayed until dark anyway. From the harbor wall I watched dusk settle over the gold hills of " +
                                 "Auremina, and one by one, the lights of our own garrison came on along the ridge.",
            new[] { "End" }, condition: aure);
        t.End();
        t.Register();
    }

    private static string Narr => Narrator;

    private static string Not(string v) => $"Variable[\"{v}\"] ~= true";
}
