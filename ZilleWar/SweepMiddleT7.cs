using static ZilleWar.LK;

namespace ZilleWar;

/// <summary>
/// Sweep of the Turn 7 personal scenes, read line by line after EarlyT7Home's first pass:
/// Pabel's morning (c392), the family dinner (c394), Hugo and Manus (c395), Hugo's plea for Rico (c398), Iza University (c399).
/// Only what EarlyT7Home does not already cover: lines that are false in a war game, Pales-only war lines whose text also fits
/// Zille, and a few natural places where the war should be mentioned.
/// </summary>
internal static class SweepMiddleT7
{
    private const string Pabel = "Pabel Adria";
    private const string Estela = "Estela Toras";
    private const string Hugo = "Hugo Toras";
    private const string Rico = "Rico Toras";
    private const string R = Talk.Romus;

    private static string ZilleOnly => EarlyT7.ZilleOnly;
    private static string NoPales => EarlyT7.NoPales;
    /// <summary>Divided, and every Zille city Rizian: the Mave Nortus Treaty handed over the last one (Auremina).</summary>
    private static string AllHeld => And(Part, Front.LWehzekExactly(Array.Empty<string>()));

    public static void Register()
    {
        RegisterPabel();
        RegisterDinner();
        RegisterHugoManus();
        RegisterHugoPlea();
        RegisterIza();
    }

    // ------------------------------------------------------------------ c392 Pabel's morning visit

    private static void RegisterPabel()
    {
        const string conv = "Rizia/Turn 7/P_PabelPrivateTalk";
        var t = new Talk(conv, "ZilleWar.SM.T7.Pabel.");

        // "I won't sleep until we have Zille back." Not once it is back.
        // Sleeping like a baby goes to Pabel's "I'm glad to hear it", not to his remedy for a sleepless king.
        Swap(t, conv, "Sleep365", 365, new[] { 363 }, R, new S(Lib: "\"Best sleep in years. Zille is home.\""), new[] { "#368" });
        // divided: the cities still Wehzek, by name
        SweepEarlyKit.ForDivided((id, cond, _, theirs, be) =>
            Swap(t, conv, "Sleep365b" + id, 365, new[] { 363 }, R, new S(Part: $"\"I'll sleep when {theirs} {be} back in our hands.\""), new[] { "#584" }, when: cond));
        // the Mave Nortus Treaty handed over the last Wehzek city: Zille is whole
        Swap(t, conv, "Sleep365All", 365, new[] { 363 }, R, new S(PartBorder: "\"Soundly. Every inch of Zille is ours.\""), new[] { "#368" }, when: AllHeld);

        // The morning paper: what the household reads first.
        foreach ((string sfx, string state, string text) in new[]
                 {
                     ("On", Ongoing, "\"Zille fills the front page again, I'm afraid. Cook goes straight to the casualty lists " +
                                     "before she even ties her apron. Her nephew's with the infantry up there.\""),
                     ("Lib", Lib, "\"Still Zille on the front page, Your Majesty. Forgive the porridge if it's salty: Cook wept " +
                                  "right into it this morning. Her nephew made it through the whole campaign without a scratch.\""),
                     ("Part", And(Part, $"not ({BorderTreaty})"), "\"The armistice line holds the front page again. Cook's nephew " +
                                                                  "writes that both sides have taken to waving across it now. " +
                                                                  "Poor woman doesn't know whether to laugh.\""),
                     ("PartB", And(Part, BorderTreaty), "\"The new border takes the front page again. Cook's nephew writes that " +
                                                        "both sides have taken to waving across it now. Poor woman doesn't know " +
                                                        "whether to laugh.\""),
                     ("Lost", Lost, "\"Eat first, Your Majesty, then read it. You don't want Zille spoiling your breakfast.\""),
                 })
        {
            // With the Pales war on, the front page is Pales: vanilla's line stands.
            t.Line("Paper" + sfx, Pabel, text, new[] { "#370" }, condition: And(state, NoPales), hooks: Talk.From(366));
        }

        // Derdian mercenaries "for use in Zille", once Zille is already ours.
        Swap(t, conv, "Mercs591", 591, new[] { 396 }, R,
            new S(Lib: "\"Surprisingly well, thank you. I'm hoping to hire their mercenaries to help us keep a tight grip on Zille.\""), new[] { "#403" });
        Swap(t, conv, "Mercs644", 644, new[] { 637 }, R,
            new S(Lib: "\"No disasters yet. With any luck, I'll have their mercenaries under contract to help us hold Zille.\""), new[] { "#642" });
        t.Register();
    }

    // ------------------------------------------------------------------ c394 the Toras family dinner

    private static void RegisterDinner()
    {
        const string conv = "Rizia/Turn 7/P_TorasDinner";
        var t = new Talk(conv, "ZilleWar.SM.T7.Dinner.");

        // Pabel serves a Cantuavo bottled "days prior to the uprising". The Uprising is why Wehlen got Zille, and Estela is from Zille.
        var parts = new List<string>();
        // divided: the cities on each side, by name
        SweepEarlyKit.ForDivided((id, cond, _, theirs, be) =>
        {
            parts.Add("WinePart" + id);
            t.Line("WinePart" + id, Estela,
                $"\"Partly paid, then. Zille's harbor is ours, and {theirs} {be} still his. Twenty-five years, and my homeland still can't be in one piece.\"",
                new[] { "#94" }, condition: cond);
        });
        // the treaty handed over the last Wehzek city
        t.Line("WinePartAll", Estela,
            "\"Cleared in full, darling, though it took both a war and a treaty to manage it. Pabel, tuck a bottle aside for me. " +
            "I intend to drink it in Zille.\"",
            new[] { "#94" }, condition: AllHeld);
        t.Choice("Wine1926", "\"1926. A bitter vintage. Wehlen rescued us from our own ruin, and Zille paid the tab.\"",
            Cat("WineOn", "WineLib", parts.ToArray(), "WinePartAll", "WineLost"), condition: War, hooks: Talk.From(64));
        t.Line("WineOn", Estela,
            "\"And the tab's still running, isn't it? Sip it slowly, dears. When this war is finally over, I want something left " +
            "in the bottle to toast with.\"",
            new[] { "#94" }, condition: Ongoing);
        t.Line("WineLib", Estela,
            "\"Settled in full at last, darling. Years overdue, but settled. Pabel, tuck a bottle aside for me. I intend to drink " +
            "it in Zille.\"",
            new[] { "#94" }, condition: Lib);
        t.Line("WineLost", Estela,
            "\"And now we've paid twice over. Make mine a heavy pour, Pabel. I have no heart to think about my homeland tonight.\"",
            new[] { "#94" }, condition: Lost);
        t.Register();
    }

    // ------------------------------------------------------------------ c395 Hugo and Manus

    private static void RegisterHugoManus()
    {
        const string conv = "Rizia/Turn 7/A_HugoManusPrivateTalk";
        var t = new Talk(conv, "ZilleWar.SM.T7.HugoManus.");

        // EarlyT7Home widens Hugo's "once Rizia wins the war" dinner invitation to the Zille war; the King's answer named Pales.
        t.Variant("Dinner705", 705, new[] { 700 }, ZilleOnly, R, "\"Then I'm buying dinner. In Zille.\"", new[] { "#503" });

        // "What does the favor of House Toras matter when we're at war?"
        EarlyT7.Widen(t, "Favor328", 322, 325, ZilleOnly);
        t.Register();
    }

    // ------------------------------------------------------------------ c398 Hugo's plea for Rico (the bombing branch)

    private static void RegisterHugoPlea()
    {
        const string conv = "Rizia/Turn 7/P_HugoConfronts";
        var t = new Talk(conv, "ZilleWar.SM.T7.HugoPlea.");
        t.Variant("Stain108", 108, new[] { 105 }, War, Hugo,
            "\"My own son. I still cannot understand what drove Rico to such malice. First the bombing, and now a war over Zille. " +
            "It is a stain on our House that shames us all.\"",
            new[] { "#173" });
        t.Variant("Mercy127", 127, new[] { 126 }, War, R,
            "\"He showed no mercy when he planted that bomb. It cost lives, it cost us Zille's peaceful return, and in the end it cost us a war. I'm sorry.\"",
            new[] { "#132" });
        t.Register();
    }

    // ------------------------------------------------------------------ c399 Iza University

    private static void RegisterIza()
    {
        const string conv = "Rizia/Turn 7/A_IzaUniversity";
        var t = new Talk(conv, "ZilleWar.SM.T7.Iza.");

        // Rico's speech and the King's: generic war lines also fit the Zille war.
        EarlyT7.Widen(t, "Youths298", 299, 298, ZilleOnly);     // "the harsh reality of war"
        EarlyT7.Widen(t, "Battlefield378", 416, 378, ZilleOnly); // "on the battlefield or in the lecture hall"
        EarlyT7.Widen(t, "Treason579", 567, 579, ZilleOnly);    // "In times of war, displaying insubordination..."
        EarlyT7.Widen(t, "AtWar718", 715, 718, ZilleOnly);      // "But we are a kingdom at war."
        EarlyT7.Widen(t, "Structures1120", 1117, 1120, ZilleOnly);

        // The Pales-only lines that name Pales, in their Zille form.
        t.Line("Rico376", Rico, "\"We are fighting a war in Zille! We cannot afford to let dissent and division poison the minds " +
                                "of our youth.\"",
            new[] { "#406" }, condition: ZilleOnly, hooks: Talk.From(373));
        t.Choice("Rally818", "\"Your King needs your support, every one of you, to bring Zille home.\"", new[] { "#821", "#825", "#828", "#830" },
            condition: ZilleOnly, hooks: Talk.From(814));
        t.Choice("Iza1032", "\"First, we win back Zille. The moment it is ours, I will turn to restructuring Iza's government.\"", new[] { "#1052" },
            condition: ZilleOnly, hooks: Talk.From(1033));
        t.Register();
    }
}
