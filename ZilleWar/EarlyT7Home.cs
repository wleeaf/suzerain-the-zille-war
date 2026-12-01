using SuzerainModdingKit;
using static ZilleWar.Talk;
using static ZilleWar.EarlyT7;

namespace ZilleWar;

/// <summary>Turn 7 at home: the new security councilor, Rico's fate, Iza University, Hugo and Manus, the family dinner, Pabel.</summary>
internal static class EarlyT7Home
{
    private const string Hugo = "Hugo Toras";
    private const string Rumburg = LateT9.LuaRumburgHelped;

    public static void Register()
    {
        RegisterCouncilor();
        RegisterRico();
        RegisterIza();
        RegisterHugoManus();
        RegisterDinner();
        RegisterPabel();
    }

    public static void OnStep()
    {
    }

    // ------------------------------------------------------------------ c396 New Security Councilor Talk

    private static void RegisterCouncilor()
    {
        var t = new Talk("Rizia/Turn 7/New Security Councilor Talk", "ZilleWar.E7.Councilor.");
        // "Lord willing, we will not be entering another war." / "But then again, we are not at war."
        t.Variant("NoHead9", 9, new[] { 8 }, Act, Hugo,
            "\"We spared ourselves a second Pales war, at least. Yet the fighting in Zille goes on, and since the Duchess's arrest, " +
            "the campaign has had no head.\"",
            new[] { "#13" });
        t.Variant("Silent9", 9, new[] { 8 }, Over, Hugo,
            "\"We spared ourselves a second Pales war, and at last the guns in Zille have gone quiet. Lord willing, we will not " +
            "find ourselves in another.\"",
            new[] { "#13" });
        t.Variant("Titus108", 108, new[] { 101 }, Act, Hugo,
            "\"Admittedly, he has never managed military operations. Asking him to start in the middle of the Zille campaign is " +
            "no small gamble.\"",
            new[] { "#111" });
        // "But then again, we are not at war": the Zille war has only just ended.
        t.Variant("Titus108Over", 108, new[] { 101 }, Over, Hugo,
            "\"Admittedly, he has never managed military operations. Still, the fighting in Zille is behind us, and Lord willing, " +
            "it will stay there.\"",
            new[] { "#111" });
        t.Register();
    }

    // ------------------------------------------------------------------ c398 Hugo confronts the King about Rico

    private static void RegisterRico()
    {
        var t = new Talk("Rizia/Turn 7/P_HugoConfronts", "ZilleWar.E7.HugoRico.");
        t.Variant("Plea133", 133, new[] { 132 }, Declared, Hugo,
            "\"Exile him, lock him away, whatever you must. Only spare his life, and whatever Smolak demands, do not throw my " +
            "son to the Wehzeks.\"",
            new[] { "#135" });
        string signed = $"Variable[\"{ZilleTreaty.VarSigned}\"] == true";
        t.Variant("Price138", 138, new[] { 134 }, $"{Declared} and {WarFlags.LNot(WarFlags.Liberated)} and not ({signed})", Romus,
            "\"I can't tie my own hands, Uncle. Smolak has named Rico's head as the price of any peace.\"", new[] { "#140" });
        // a war that ended on Turn 5 had its treaty signed on Turn 6, without Rico (he could not be handed over before his arrest)
        t.Variant("Price138Signed", 138, new[] { 134 }, $"{Declared} and {WarFlags.LNot(WarFlags.Liberated)} and {signed}", Romus,
            "\"I can't tie my own hands, Uncle. The treaty is signed, yes, but Smolak still wants Rico's head for the bombing, " +
            "and I may need something from Wehlen yet.\"",
            new[] { "#140" });
        // Liberated: Wehlen conceded Zille, there is no peace left to buy with Rico.
        t.Variant("Price138Lib", 138, new[] { 134 }, Lib, Romus,
            "\"I can't tie my own hands, Uncle. Even after losing Zille, Smolak still wants Rico's head for the bombing, and one " +
            "day I may need something from Wehlen.\"",
            new[] { "#140" });
        t.Variant("Court139", 139, new[] { 134 }, Declared, Romus,
            "\"No Wehzek court will ever lay a hand on him. A Rizian court will, though, and I won't step in to shield him.\"", new[] { "#140" });
        t.Register();
    }

    // ------------------------------------------------------------------ c399 Iza University

    private static void RegisterIza()
    {
        var t = new Talk("Rizia/Turn 7/A_IzaUniversity", "ZilleWar.E7.Iza.");
        // Rico cannot be extradited to a country Rizia is at war with.
        t.Variant("Trial545", 545, new[] { 530, 570, 617 }, Declared, Romus,
            "\"The Royal Tribunal will have him. He will stand trial for the blood he spilled in Zille.\"", new[] { "#539" });
        t.Variant("NoWar617", 617, new[] { 554 }, Declared, Romus,
            "\"Here is the truth, plain and ugly: Rico Toras is a criminal and a conspirator. Had it not been for him, we would " +
            "have brought Zille home without a war.\"",
            new[] { "Trial545", "#543", "#537", "#555" });
        // The students protest the Zille war.
        t.Line("Shouts", Narrator, "Shouts hit me from the rows: \"Rights for all!\" and \"Bring them home from Zille!\"", new[] { "#134" },
            condition: ZilleOnly, hooks: From(175), script: "PlaySoundEffect(\"ProtestorsAngry\");");
        t.Logic("Blood", new[] { "#740" }, condition: ZilleOnly, hooks: From(741));
        t.Line("Chant", Narrator,
            "They took up the chant, \"Bring them home from Zille!\", and streamed out of the auditorium. Row by row, the other " +
            "students and teachers rose and followed.",
            new[] { "#768", "#745", "#751" }, condition: ZilleOnly, hooks: From(754));
        t.Variant("Enemy705", 705, new[] { 708 }, Act, Romus,
            "\"You hurl all your anger at me and my cousin and look right past the real enemy: the Wehzek army sitting in Zille.\"", new[] { "#710" });
        t.Variant("Enemy728", 728, new[] { 726 }, Act, Romus,
            "\"Whatever grievances you hold against me or my cousin, set them aside for now. Our real enemy is the Wehzek army " +
            "sitting in Zille.\"",
            new[] { "#710" });
        t.Register();

        // The Crown already published the consulate files naming Héctor Ramiro as the bomb's organiser (SupplyVoices): the Royal
        // Herald cannot then call the arrested Duke the man "behind" the bombing.
        foreach (string news in new[]
                 {
                     "Turn07_RH_IzaUniversity_RicoArrested_BrenasCouncil", "Turn07_RH_IzaUniversity_RicoArrested_PoliceState",
                     "Turn07_RH_IzaUniversity_RicoArrested_RiziaImperii", "Turn07_RH_IzaUniversity_RicoArrested_Angelica",
                 })
        {
            SweepEarlyKit.News(news, (_, o) => (o ?? string.Empty)
                    .Replace("was behind the notorious Friendship Day bombing in Zille",
                        "had a hand in the notorious Friendship Day bombing in Zille, the attack the consulate files show was planned by Héctor Ramiro of the Lespian consulate")
                    .Replace("was implicated in the Friendship Day bombing in Zille",
                        "was implicated in the Friendship Day bombing in Zille, the attack the consulate files show was planned by Héctor Ramiro of the Lespian consulate")
                    .Replace("has finally seen a perpetrator brought to light", "has now seen a Rizian accomplice brought to light")
                    .Replace("has brought its perpetrator to light", "has now brought a Rizian accomplice to light"),
                null, _ => Variables.GetString(SupplyWar.VarRamiro) == "publish");
        }

        // The Voice: the Palace pinned the bombing on a Lespian officer months ago, and now on the King's cousin.
        foreach (string news in new[]
                 {
                     "Turn07_V_IzaUniversity_RicoArrested_Angelica", "Turn07_V_IzaUniversity_RicoArrested_Brenas",
                     "Turn07_V_IzaUniversity_RicoArrested_Police", "Turn07_V_IzaUniversity_RicoArrested_RiziaImperii",
                 })
        {
            SweepEarlyKit.News(news, (_, o) => (o ?? string.Empty)
                    .Replace("was at least partially involved in the notorious Friendship Day incident, an attack that left several Wehzek " +
                             "civilians dead and caused Wehlen president Wiktor Smolak to delay the return of the Zille region.",
                        "had a hand in the notorious Friendship Day incident, the very attack the Palace itself pinned on Héctor Ramiro " +
                        "of the Lespian consulate only months ago. So which is it, Your Majesty?"),
                null, _ => Variables.GetString(SupplyWar.VarRamiro) == "publish");
        }
    }

    // ------------------------------------------------------------------ c395 Hugo and Manus

    private static void RegisterHugoManus()
    {
        var t = new Talk("Rizia/Turn 7/A_HugoManusPrivateTalk", "ZilleWar.E7.HugoManus.");
        // Titus apologises that "our investigation into the Wehlen bombing is taking such a long time" ([1071]): the consulate files
        // from Zille already named the man behind it.
        t.Variant("Files1071", 1071, new[] { 1073 }, $"{WarFlags.LDeclared} and Variable[\"{SupplyWar.VarRamiroFound}\"] == true",
            "Titus Gordion",
            "\"I'm well, Your Majesty. And the Guard can stop chasing Su Omina over the Wehlen bombing, now that the files from Zille " +
            "have named the man behind it.\"", new[] { "#1076" });
        Widen(t, "Attention13", 14, 13, ZilleOnly);       // "Of course the war deserves your full attention."
        t.Variant("Both13", 13, new[] { 15 }, Two, Hugo,
            "\"Naturally, the wars demand your undivided attention. Both of them. I will not keep you long.\"", new[] { "#26" });
        Widen(t, "Battlefield123", 120, 123, ZilleOnly);  // "they will not support you on the battlefield"
        Widen(t, "Harping475", 476, 475, ZilleOnly);
        Widen(t, "Harping487", 488, 487, ZilleOnly);
        Widen(t, "Dinner700", 701, 700, ZilleOnly);       // "once Rizia wins the war"
        Widen(t, "Execute755", 756, 755, ZilleOnly);      // "Especially while we're at war."
        Widen(t, "TitusWar1075", 1076, 1075, ZilleOnly);  // "The war has been weighing on my mind"
        Widen(t, "TitusWar990", 991, 990, $"{ZilleOnly} and {Num("RiziaDLC.Army_Unit_GoldenGuard_Total")} > 0");
        // Rico's Su Omina "sowing chaos in Zille" and Titus' "the fate of Zille", once the war has settled it.
        t.Variant("Chaos722Lib", 722, new[] { 720 }, Lib, "Rico Toras",
            "\"They're already busy in Zille, dragging Smolak's collaborators out of the woodwork. What else do you want?\"",
            new[] { "#723", "#724", "#725" });
        t.Variant("Chaos722Part", 722, new[] { 720 }, Part, "Rico Toras",
            "\"They're already busy enough behind the line in Zille. What more do you want?\"", new[] { "#723", "#724", "#725" });
        t.Variant("Fate1079Lib", 1079, new[] { 1078 }, Lib, "Titus Gordion",
            "\"Keeping hold of Zille has been on my mind a great deal, as I expect it has on yours. Smolak is not a man who forgets.\"",
            new[] { "#1080", "#1085", "#1082", "#1370" });
        t.Variant("Fate1079Part", 1079, new[] { 1078 }, Part, "Titus Gordion",
            "\"That line in Zille hasn't left my thoughts, and I expect it hasn't left yours either.\"", new[] { "#1080", "#1085", "#1082", "#1370" });
        t.Register();
    }

    // ------------------------------------------------------------------ c394 the Toras family dinner

    private static void RegisterDinner()
    {
        var t = new Talk("Rizia/Turn 7/P_TorasDinner", "ZilleWar.E7.Dinner.");
        Widen(t, "Demands13", 14, 13, ZilleOnly);                     // "Even among the myriad demands of war..."
        Widen(t, "Rumburg112", 113, 112, $"{ZilleOnly} and {Rumburg}"); // "They're giving us sorely needed aid."
        Widen(t, "AtWar327", 324, 327, ZilleOnly);                    // "We are at war. Every action we take as the Royal Family..."
        t.Variant("TwoWars327", 327, new[] { 325 }, Two, Romus,
            "\"We have war on two borders. Nothing the Royal Family does is merely personal right now: every choice we make has " +
            "to put the kingdom's stability first.\"",
            new[] { "#328" });
        Widen(t, "Peace368", 369, 368, ZilleOnly);                    // "once peace has been restored"
        Widen(t, "Sazon765", 766, 765, ZilleOnly);                    // "House Sazon's support in the war"
        t.Register();
    }

    // ------------------------------------------------------------------ c392 Pabel

    private static void RegisterPabel()
    {
        var t = new Talk("Rizia/Turn 7/P_PabelPrivateTalk", "ZilleWar.E7.Pabel.");
        Widen(t, "Middle220", 217, 220, ZilleOnly);   // "we're in the middle of a war"
        Widen(t, "Priority296", 297, 296, ZilleOnly); // "I know the war is your highest priority right now."
        Widen(t, "Middle501", 495, 501, ZilleOnly);
        Widen(t, "Image602", 603, 602, ZilleOnly);    // "It could greatly improve our image in the war."
        t.Register();
    }
}
