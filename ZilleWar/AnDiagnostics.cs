using Il2CppPixelCrushers.DialogueSystem;
using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;
using DialogueConversation = Il2CppPixelCrushers.DialogueSystem.Conversation;

namespace ZilleWar;

/// <summary>
/// Explains in the log whether the "Declare war on Wehlen." choice can appear at the Turn 4 Alliance session, and afterwards
/// why it did not, so a player's Latest.log answers "the option never showed up". When the session opens: whether the choice
/// is linked in (an injection failure is a warning) and whether this save has already declared. While it plays: the King's
/// reply to Smolak is recorded in <see cref="VarReply"/> (a script appended to the vanilla reply lines; nothing visible
/// changes), and the next step evaluation logs, once, what that reply meant for the choice.
/// The choice follows the King's accusations only ([332] / [357] / [362], see <see cref="AnDeclaration"/>): answering
/// Smolak with understanding, a private dialogue, the benefit of the doubt or praise for Alvarez never reaches them.
/// </summary>
internal static class AnDiagnostics
{
    public const string VarReply = "ZilleWar.AN_Reply";
    private const string Conversation = "Rizia/Turn 4/FPnT_ANSouthMerkopa";
    private const string EscalateNode = "ZilleWar.AN.Escalate";

    // vanilla entry ids in the conversation (the King's replies to Smolak)
    private static readonly (int entry, string reply)[] Replies =
    {
        (334, "understood"), // "His invocation of AN protocol was completely understandable..."
        (356, "private"),    // "...not the appropriate forum. I invite the President of Wehlen to ... a private dialogue with me."
        (358, "benefit"),    // "Still, I would like to give President Smolak the benefit of the doubt."
        (327, "alvarez"),    // "I appreciate Prime Minister Alvarez's boldness in speaking out against Wehlen today."
        (332, "accused"),    // "...chilling implications..."
        (357, "accused"),    // "...financial backing ... from United Contana."
        (362, "accused"),    // "The people of Zille yearn for their home..."
    };

    private const string Hint =
        "The choice comes right after the King accuses Wehlen in his reply to Smolak: answer him with \"I hope you all see Wehlen's " +
        "failure to return Zille...\" or \"The AN Threat Mitigation Protocol can only be invoked under extreme circumstances...\", then " +
        "\"Any intelligent person can see through...\" or \"The bombing was a tragedy...\", then one of the accusations " +
        "(\"...chilling implications...\", \"...United Contana.\" or \"The people of Zille yearn for their home...\").";

    private static string _logged;

    public static void Register()
    {
        Variables.Register(VarReply);
        foreach ((int entry, string reply) in Replies)
        {
            Vanilla.AppendScript(Conversation, entry, $"Variable[\"{VarReply}\"] = \"{reply}\"");
        }

        Events.OnEvaluateStep += (_, _) => OnStep();
    }

    /// <summary>The "Hold back." choice at the podium (the declaration was offered and refused).</summary>
    public static string HeldBackScript => $"Variable[\"{VarReply}\"] = \"heldback\";";

    /// <summary>A conversation panel opened, after the mod's lines were injected (Patch_VanillaDialogue).</summary>
    internal static void OnOpened(DialogueConversation conv)
    {
        if (conv?.dialogueEntries == null || conv.Title != Conversation)
        {
            return;
        }

        int escalate = -1;
        foreach (DialogueEntry e in conv.dialogueEntries)
        {
            if (e != null && Field.LookupValue(e.fields, "SuzerainModdingKit.NodeName") == EscalateNode)
            {
                escalate = e.id;
                break;
            }
        }

        int parents = 0;
        if (escalate >= 0)
        {
            foreach (DialogueEntry e in conv.dialogueEntries)
            {
                if (e?.outgoingLinks == null)
                {
                    continue;
                }

                foreach (Link l in e.outgoingLinks)
                {
                    if (l != null && l.destinationConversationID == conv.id && l.destinationDialogueID == escalate)
                    {
                        parents++;
                    }
                }
            }
        }

        if (parents == 0)
        {
            Core.Log.Warning("AN session: the \"Declare war on Wehlen.\" choice is missing from this session (" +
                             (escalate >= 0 ? "injected but not linked to the King's accusations" : "not injected") +
                             "), so the war cannot be declared here. Please report this with MelonLoader/Latest.log.");
        }
        else if (Variables.GetBool(AnDeclaration.VarDeclared))
        {
            Core.Log.Msg("AN session: this game has already declared war on Wehlen (ZilleWar.War_Declared), so the choice is hidden.");
        }
        else
        {
            Core.Log.Msg($"AN session: the \"Declare war on Wehlen.\" choice is in place after {parents} of the King's accusations. {Hint}");
        }
    }

    private static void OnStep()
    {
        if (!GameState.IsCurrentStoryPack(SuzerainStoryPackInfo.Rizia))
        {
            return;
        }

        string reply = Variables.GetString(VarReply);
        if (string.IsNullOrEmpty(reply) || reply == "nil")
        {
            _logged = null;
            return;
        }

        if (reply == _logged || Variables.GetBool(AnDeclaration.VarDeclared))
        {
            return;
        }

        _logged = reply;
        string what = reply switch
        {
            "understood" => "the King told the assembly that Smolak's invocation of the protocol was understandable, so he never accused Wehlen and the \"Declare war on Wehlen.\" choice was not offered.",
            "private" => "the King invited Smolak to a private dialogue instead of answering him, so he never accused Wehlen and the \"Declare war on Wehlen.\" choice was not offered.",
            "benefit" => "the King gave Smolak the benefit of the doubt, so he never accused Wehlen and the \"Declare war on Wehlen.\" choice was not offered.",
            "alvarez" => "the King praised Prime Minister Alvarez instead of accusing Wehlen, so the \"Declare war on Wehlen.\" choice was not offered.",
            "accused" => "the King accused Wehlen and the \"Declare war on Wehlen.\" choice was offered, but another reply was chosen.",
            "heldback" => "the King chose \"Hold back.\" at the podium, so war was not declared.",
            _ => $"the King's reply was '{reply}'; war was not declared.",
        };
        Core.Log.Msg($"AN session: {what}" + (reply is "accused" or "heldback" ? string.Empty : " " + Hint));
    }
}
