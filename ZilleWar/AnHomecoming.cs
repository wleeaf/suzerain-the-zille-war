using Il2Cpp;
using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.Talk;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// Turn 4, the evening the King declared war from the podium in Konstantium: back at Palas Rezna, Hugo, Vina and Lucita are
/// waiting, and none of them heard it from him. They question the way it was done (no council, no warning, no word to his own
/// people, from a podium in front of the whole world, his father's way of announcing things), and the King answers. The scene
/// is added in step 6 right after the AN session (before the step is evaluated, so it plays before the winery of step 7), and
/// before the Turn 4 War Council (its fragment name carries the Scheduler's tier 0 prefix "ZilleWar.Pre_EarlyCouncil_", so the
/// council and the calls wait for it), and only in AN-declared games.
/// </summary>
internal static class AnHomecoming
{
    public const string Conv = "ZilleWar/Early/HomeFromKonstantium";
    private const string Fragment = "ZilleWar.Pre_EarlyCouncil_T4_Homecoming";
    private const string WineryFragment = "Turn04_P_PabelLucitaRomance";

    /// <summary>How the King answered his family: "stage" | "sorry" | "king" (nil if the scene never played).</summary>
    public const string VarAnswer = "ZilleWar.E4_HomecomingAnswer";
    private const string VarOffered = "ZilleWar.E4_HomecomingOffered";

    private const string Hugo = "Hugo Toras";
    private const string Vina = "Vina Toras";
    private const string Lucita = "Lucita Azaro";

    private const string LucitaHere = "Variable[\"RiziaDLC.Council_Security_Lucita\"] ~= false and Variable[\"RiziaDLC.Lucita_Arrested\"] ~= true " +
                                      "and Variable[\"RiziaDLC.Lucita_Executed\"] ~= true";
    private const string VinaOnCouncil = "Variable[\"RiziaDLC.Vina_OnCouncil\"] == true";

    public static void Register()
    {
        Variables.Register(VarAnswer);
        Variables.Register(VarOffered);
        ConversationRegistry.RegisterConversation(Conv);
        RegisterScene();
    }

    /// <summary>From <see cref="EarlyT4.OnStep"/>: offer the scene once, on Turn 4, after a declaration at the AN.</summary>
    public static void OnStep()
    {
        if (!GameState.IsCurrentStoryPack(SuzerainStoryPackInfo.Rizia) || GameState.CurrentTurnNum != 4 ||
            !Variables.GetBool(AnDeclaration.VarDeclared) || Variables.GetBool(VarOffered) || !WarFlow.AtWar)
        {
            return;
        }

        string how = Variables.GetString(AnDeclaration.VarDeclaredHow);
        // a game saved past the evening (or before this scene existed and already at the winery) does not get it out of place
        if (how == "speech" || Vanilla.Done(WineryFragment) || GameState.StoryFragmentExistsInCurrentStep(Fragment))
        {
            return;
        }

        try
        {
            GameState.AddCustomConversation(Conv);
            if (GameState.AddCustomStoryFragment(new CustomConversationFragment(Fragment, SuzerainStoryPackInfo.Rizia,
                    SuzerainTokenName.RiziaCityPorteDrazon, "Home from Konstantium", "East Gallery, Palas Rezna",
                    ConversationData.ConversationType.Personal, Conv)))
            {
                Variables.Set(VarOffered, true);
                Core.Log.Msg("Turn 4: the family's welcome after the declaration at the AN is offered.");
            }
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Adding the homecoming after Konstantium failed: {ex}");
        }
    }

    private static void RegisterScene()
    {
        var t = new Talk(Conv, "ZilleWar.E4.Home.");
        t.Logic("Start", new[] { "Open" }, hooks: AtStart(Conv),
            script: "SetRichPresence(\"Facing the family\",\"Palace Rezna\",\"Porte Drazon\"); " +
                    "PlayLoopedMusic(\"R_UpInTheAir\",\"R_UpInTheAir_Loop\");");
        t.Line("Open", Narrator,
            "Low sun slanted across Palas Rezna as we arrived. My family stood waiting in the east gallery, eyes on the door and " +
            "not a chair touched.",
            new[] { "Hugo1" });
        t.Line("Hugo1", Hugo,
            "\"Welcome home, Your Majesty. Do forgive us for not meeting you at the airfield. We were rather occupied listening " +
            "to the radio.\"",
            new[] { "VinaCouncil", "Vina" }, conversant: true);
        t.Line("VinaCouncil", Vina,
            "\"I sit at your council table, Father, and I still heard it from a newsreader in Konstantium, right alongside every " +
            "fishmonger in Brenas.\"",
            new[] { "Hugo2" }, conversant: true, condition: VinaOnCouncil);
        t.Line("Vina", Vina,
            "\"The cook had to tell me, Father. She caught it on the radio. Is that really how this family finds things out now?\"",
            new[] { "Hugo2" }, conversant: true, condition: $"not ({VinaOnCouncil})");
        t.Line("Hugo2", Hugo,
            "\"Your father had a taste for that too. Tell the newspapers first, let the council hear it secondhand. 'Being decisive,' " +
            "he liked to call it.\"",
            new[] { "Hugo3" });
        t.Line("Hugo3", Hugo,
            "\"You called no council, Romus, and gave the General Staff no warning. You said nothing at all to your own people. " +
            "They found out their sons were going to war from some man in Konstantium reading your words aloud.\"", new[] { "Lucita", "Vina2" });
        t.Line("Lucita", Lucita,
            "\"Our border posts at Mave Nortus heard the news over the radio, Your Majesty. Right across the road, the Wehzek " +
            "posts were listening to the exact same broadcast. For about an hour, they knew just as much as we did.\"", new[] { "Vina2" }, conversant: true, condition: LucitaHere);
        t.Line("Vina2", Vina,
            "\"From a podium, with the whole world watching. Smolak couldn't have painted a clearer portrait of a tyrant king " +
            "if you'd posed for him.\"", new[] { "A1", "A2", "A3" });

        t.Choice("A1", "\"Smolak set the stage, not me. I wasn't about to let him stroll off it with Zille.\"", new[] { "A1a" },
            script: Set(VarAnswer, "\"stage\""));
        t.Line("A1a", Hugo,
            "\"Perhaps not. Still, a king who steps onto his enemy's stage has no business acting surprised by the audience.\"", new[] { "Close" });
        t.Choice("A2", "\"You're right. My family deserved to hear it from me directly, not over the radio.\"", new[] { "A2a" },
            script: Set(VarAnswer, "\"sorry\""));
        t.Line("A2a", Vina, "\"Then tell us now, Father. Every last word, before the papers print it.\"", new[] { "Close" });
        t.Choice("A3", "\"A king does not beg his family's permission to defend his own realm.\"", new[] { "A3a" },
            script: Set(VarAnswer, "\"king\"") + Add("RiziaDLC.PersonalValue_Tyrant", 1));
        t.Line("A3a", Hugo, "\"No, Your Majesty. Only their help. Which, I suspect, you'll be needing very soon.\"", new[] { "Close" });

        t.Line("Close", Hugo,
            "\"By morning, the General Staff will lay its plans on the table. Whatever you chose to say in Konstantium, this war " +
            "belongs to all of us now. Let us at least plan it together.\"", new[] { "End" });
        t.End();
        t.Register();
    }
}
