using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.Talk;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// Vanilla Turn 4 after the declaration at the AN (step 6): the Cantuavo winery and the launch of "Romus the Red"
/// (P_PabelLucitaRomance), the drinking game, the Sordland bond visit, and the papers and reports of the end of the turn.
/// Also the scenes between Konstantium and the winery: the family's welcome after a declaration at the AN (<see cref="AnHomecoming"/>),
/// and, when the King held back there, the decision after Konstantium and the balcony speech (<see cref="DeclarationSpeech"/>).
/// Lines that name where the war was declared follow <see cref="AnDeclaration.VarDeclaredHow"/>.
/// </summary>
internal static class EarlyT4
{
    private const string Winery = "Rizia/Turn 4/P_PabelLucitaRomance";
    private const string Drinking = "Rizia/Turn 4/Drinking Game";
    private const string Sordland = "Rizia/Turn 4/FPnT_SordlandBondPurchase";

    private const string Hugo = "Hugo Toras";
    private const string Vina = "Vina Toras";
    private const string Esquibel = "Laurento Esquibel";
    private const string Lucita = "Lucita Azaro";
    private const string Elena = "Elena Werner";
    private const string Alphonso = "Ewald Alphonso (R)";

    /// <summary>The King raised the first glass of Romus the Red to the soldiers marching on Zille.</summary>
    public const string VarToastSoldiers = "ZilleWar.E4_ToastSoldiers";
    /// <summary>At the drinking game the King confessed he wished for "a big, bloody war" (and the war came).</summary>
    public const string VarConfessedWar = "ZilleWar.E4_ConfessedWantWar";

    private const string VarReportsFiled = "ZilleWar.E4_ReportsFiled";
    private const string VarMartialLaw = "ZilleWar.E4_MartialLawFiled";
    private const string VarSordlandWithdrawn = "ZilleWar.E4_SordlandBondsWithdrawn";
    private const string VarWineryNews = "ZilleWar.E4_WineryNews";

    private static readonly string War = WarFlags.LDeclared;
    // the war was declared from the balcony of Palas Rezna, not from the podium in Konstantium (nil counts as the podium)
    private static readonly string FromBalcony = $"Variable[\"{AnDeclaration.VarDeclaredHow}\"] == \"speech\"";
    private static readonly string AtTheAn = $"({War}) and Variable[\"{AnDeclaration.VarDeclaredHow}\"] ~= \"speech\"";
    private static readonly string AtTheBalcony = $"({War}) and {FromBalcony}";

    public static void Register()
    {
        foreach (string v in new[] { VarToastSoldiers, VarConfessedWar, VarReportsFiled, VarMartialLaw, VarWineryNews,
                                     VarSordlandWithdrawn })
        {
            Variables.Register(v);
        }

        // A royal trip to Holsord to buy Sordish bonds, in the middle of a war: the offer is shelved (the news below says so).
        Vanilla.Gate("Turn04_Decision_SordlandOffersInvestment", WarFlags.XPeace);
        Vanilla.Gate("Turn04_FPnT_SordlandBondPurchase", WarFlags.XPeace);

        RegisterWinery();
        RegisterDrinkingGame();
        AnHomecoming.Register();
        DeclarationSpeech.Register();

        // "Rumburg denounces Wehlen's decision to continue occupying the Zille region": written for an occupation, not a
        // war Rizia started. The declaration news already carries Rumburg's reaction (NewsWire "GRACE Monarchies Close Ranks").
        Vanilla.HideNews("Turn04_G_RumburgDenounceWehlen_Embargo", Declared);
        Vanilla.HideNews("Turn04_G_RumburgDenounceWehlen_NoEmbargo", Declared);
        // Voice of Rizia on the winery speech: "reunite the country after Wehlen's shocking power grab at the AN".
        Vanilla.HideNews("Turn04_V_WinerySpeechDemocratic", Declared);
        Vanilla.HideNews("Turn04_V_WinerySpeechNonDemocratic", Declared);
    }

    private static bool Declared() => Variables.GetBool(WarFlags.Declared);

    private static bool Balcony() => Variables.GetString(AnDeclaration.VarDeclaredHow) == "speech";

    // ------------------------------------------------------------------ the winery

    private static void RegisterWinery()
    {
        var t = new Talk(Winery, "ZilleWar.E4.Winery.");

        t.Variant("Opening", 20, new[] { 6 }, AtTheAn, Narrator,
            "Only that afternoon, I had stood on the Alliance of Nations floor and declared war on Wehlen. By now, reservists " +
            "were already crowding onto the night trains north, and the country had ears for nothing else.", new[] { "#7" });
        t.Variant("OpeningBalcony", 20, new[] { 6 }, AtTheBalcony, Narrator,
            "Only that morning, I had stood on the balcony of Palas Rezna and declared war on Wehlen. By now, reservists were " +
            "already crowding onto the night trains north, and the country had ears for nothing else.", new[] { "#7" });
        // [57] Vina -> [64] Hugo -> the King's replies. In wartime both lines change, and the King's [66] ("Shouldn't I make it my
        // priority to talk to Smolak?" -> "Mr. Esquibel has already set up the meeting") is replaced by WineWhileWar: Smolak is
        // beyond talking to on the day war is declared.
        t.Variant("Vina", 57, new[] { 55, 56, 61, 62, 63 }, War, Vina,
            "\"Our soldiers are heading north tonight, Father, and we're out here uncorking wine.\"", new[] { "Hugo" });
        t.Line("Hugo", Hugo,
            "\"That is politics, Your Highness. Provinces like this one foot the bill for every war. Tonight we make sure Valenqiris " +
            "pays with a smile.\"",
            new[] { "#68", "#510", "#125", "WineWhileWar", "#65", "#97" });
        t.Choice("WineWhileWar", "\"Honestly, Hugo, have I any business drinking wine while our soldiers head for Zille?\"", new[] { "HugoDrink" });
        t.Line("HugoDrink", Hugo,
            "\"Run from your own vintage, Your Majesty, and you look like a king already losing. Take the glass. Let them see " +
            "you unafraid.\"",
            new[] { "#79" });

        t.Variant("Nobles", 101, new[] { 100 }, War, Hugo,
            "\"That, and the war. Every second one of them has a son in the reserve.\"", new[] { "#102" });
        t.Variant("Pressing", 129, new[] { 128 }, War, Hugo,
            "\"Still, the war weighs heavier. They want to hear it will be brief, and that the bill won't be drained from their " +
            "cellars.\"", new[] { "#95" });
        t.Variant("House", 522, new[] { 519 }, War, Hugo,
            "\"With the realm at war, our house needs your reassurance more than ever. Make plain that victory will not cost them " +
            "their wealth or their standing.\"", new[] { "#95" });
        t.Variant("GoodNight", 420, new[] { 401 }, War, Esquibel,
            "\"Good night, Your Majesty. Rest while you can. The first reports from the north should find us by morning.\"", new[] { "#421" });

        // A toast to the soldiers, on the house-loyalty branch of the speech.
        t.Choice("ToastSoldiers", "\"Tonight, our soldiers march north to bring Zille home. Before we drink to ourselves, the " +
                                  "first glass of this vintage is theirs.\"",
            new[] { "ToastSoldiers2" }, condition: War, script: Set(VarToastSoldiers, "true"), hooks: From(253));
        t.Line("ToastSoldiers2", Narrator,
            "A hush settled over the tent. Then a chair scraped back, and one by one the barons and viscounts stood, raised their " +
            "glasses, and drank to the soldiers.", new[] { "#239" });

        t.Register();
    }

    // ------------------------------------------------------------------ the drinking game

    private static void RegisterDrinkingGame()
    {
        var t = new Talk(Drinking, "ZilleWar.E4.Drinking.");
        Vanilla.AppendScript(Drinking, 716, $"if {War} then " + Set(VarConfessedWar, "true") + " end;");

        t.Variant("WarLie", 342, new[] { 333 }, AtTheAn, Esquibel,
            "\"For my own peace of mind, Your Majesty, I'd love to call the big, bloody war the lie. After Konstantium, I can't " +
            "quite swear to it, yet I'll guess it all the same.\"", new[] { "#352" });
        t.Variant("WarLieBalcony", 342, new[] { 333 }, AtTheBalcony, Esquibel,
            "\"For my own peace of mind, Your Majesty, I'd love to call the big, bloody war the lie. After this morning, I can't " +
            "quite swear to it, yet I'll guess it all the same.\"", new[] { "#352" });

        t.Variant("Knock", 537, new[] { 536 }, War, Lucita,
            "\"Your Majesty? Word just came down from the north. Intelligence traffic out of Wehlen. May I come in?\"", new[] { "#540", "#541", "#542" });
        t.Variant("Pretense", 567, new[] { 619 }, War, Lucita,
            "\"Ah. The front is quiet tonight, Your Majesty. Technically, that was the message.\"", new[] { "#652", "#659", "#571", "#620" });
        t.Register();
    }

    // ------------------------------------------------------------------ steps: reports and the press

    public static void OnStep()
    {
        // the scenes between Konstantium and the winery (each checks its own turn and route)
        DeclarationSpeech.OnStep();
        AnHomecoming.OnStep();

        if (GameState.CurrentTurnNum != 4 || !Declared())
        {
            return;
        }

        int step = GameState.CurrentStepNum ?? 0;
        if (!Variables.GetBool(VarReportsFiled))
        {
            Variables.Set(VarReportsFiled, true);
            FileResistanceReports();
        }

        if (step >= 8 && !Variables.GetBool(VarSordlandWithdrawn))
        {
            Variables.Set(VarSordlandWithdrawn, true);
            NewsWire.Report("E4_SordlandBonds", SuzerainTokenName.RiziaCountrySordland, "Sordland Puts Its Bond Sale on Hold", P(
                "Sordland had been seeking to sell government bonds to Rizia, with talks planned in Holsord this month. Through " +
                "diplomatic channels, the Sordish finance ministry told our embassy that the talks will not proceed while the " +
                "Kingdom is engaged in hostilities. The offer, the note added, \"will be revisited when the region is calmer.\"",
                "Our ambassador reads the note as Holsord keeping its distance. Sordland is calling for talks between Rizia and " +
                "Wehlen, and its government does not want photographs of the King in Holsord while Wehzek towns are being shelled. " +
                "Sordish bankers, he adds, remain very interested in Rizian money, though not this month."));
        }

        if (step >= 8 && !Variables.GetBool(VarMartialLaw))
        {
            Variables.Set(VarMartialLaw, true);
            // Phase I is fought at the war table after this step runs, so the report speaks of the whole region, true either way.
            // The mobilization batch ("Inside Zille: Martial Law") announced it; this is the follow-up, not a second announcement.
            NewsWire.Report("E4_MartialLaw", SuzerainTokenName.RiziaEventZille, "Zille Under Martial Law", P(
                "The Wehzek military governor of Zille has tightened the martial law declared on the day of the King's speech. " +
                "Public gatherings are now banned outright in every town Wehlen holds, and Rizian-language newspapers have been " +
                "closed \"for the duration of hostilities.\"",
                "Residents report armored cars at the harbor gates and long queues outside bakeries before curfew. Wehzek radio " +
                "has told the population that the measures are temporary and that \"the aggressor will be driven back into the " +
                "sea.\""));
        }

        // Right after the winery evening (Turn04_P_PabelLucitaRomance), not a step later.
        if ((Vanilla.Done("Turn04_P_PabelLucitaRomance") || step >= 8) && !Variables.GetBool(VarWineryNews))
        {
            Variables.Set(VarWineryNews, true);
            bool toastedSoldiers = Variables.GetBool(VarToastSoldiers);
            NewsWire.Publish("E4_Winery", "V", "Romus the Red: The King Uncorks His Vintage as the Trains Roll North", P(
                "While reservists from Brenas said goodbye to their families on the platforms of Porte Drazon, His Majesty passed " +
                "a far pleasanter evening at the Cantuavo vineyards in Qalus. Before a roomful of barons, viscounts and company " +
                "directors, the King launched a wine bearing his own name.",
                toastedSoldiers
                    ? "Word reaches us that His Majesty dedicated the first glass to the soldiers bound for Zille. How generous. " +
                      "The soldiers, we suspect, would have much preferred the wine."
                    : "To hear the palace tell it, the evening was necessary to keep Valenqiris loyal. A revealing excuse: whose " +
                      "loyalty does the Crown think it is losing, and since when is wine the cure?",
                "It comes down to one plain question the palace refuses to touch. When the nation goes to war, why is its King " +
                "off at a party?"));
        }
    }

    /// <summary>The ATA and Su Omina in Zille on the day war broke out (replaces vanilla's protest reports of the AN).</summary>
    private static void FileResistanceReports()
    {
        if (Variables.GetBool("RiziaDLC.Situation_Diplomacy_Zille_ATAActive"))
        {
            NewsWire.Report("E4_ATAWar", SuzerainTokenName.RiziaEventZille, "Ariana Toras Association Tells Zille: Stay Indoors", P(
                (Balcony() ? "Hours after the King's declaration from the balcony of Palas Rezna" : "Hours after the King's declaration in Konstantium") +
                ", the Zille branch of the Ariana Toras Association called on Rizian " +
                "families in the region to stay off the roads and keep their cellars stocked. Association volunteers are going door to " +
                "door in the old harbor district with lists of shelters and first aid posts.",
                "Wehzek police raided the Association's offices in Zille city the same night. Several staff members have been " +
                "detained, and its spokesperson said from an undisclosed location that the Association \"will not be silenced " +
                "by a curfew.\""));
        }

        if (Variables.GetBool("RiziaDLC.Situation_Diplomacy_Zille_SuOminaActive"))
        {
            NewsWire.Report("E4_SOWar", SuzerainTokenName.RiziaEventZille, "Su Omina Cells Attack Wehzek Police Posts", P(
                "Within hours of the war declaration, armed men believed to belong to Su Omina's Zille branch attacked two Wehzek " +
                "police posts on the road between Zille city and Nanta. At least three officers were killed. A Rizian flag was " +
                "left nailed to the door of one post.",
                "Wehzek authorities have responded with mass arrests in Rizian-majority neighborhoods. Wehzek state radio has " +
                "cited the attacks as proof that the Rizian Crown \"armed terrorists long before it declared its war.\""));
        }
    }

    private static string P(params string[] paragraphs) => string.Join("\n\n", paragraphs);
}
