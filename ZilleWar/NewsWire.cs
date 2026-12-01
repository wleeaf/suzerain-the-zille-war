using Il2Cpp;
using SuzerainModdingKit;
using SuzerainModdingKit.Report;
using SuzerainModdingKit.VanillaData;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// The war in the papers and in the reports on the map. News items are "floating" items like vanilla's war
/// news (no fixed turn) and are switched on with the game's own EnableNews(), which files them into the
/// current newspaper and raises the notification. RH: the Crown's paper. G: Geopolitico, international.
/// V: Voice of Rizia, domestic and critical. Reports go on Rizian city tokens and foreign country tokens.
/// </summary>
internal static class NewsWire
{
    private static readonly Dictionary<string, NewsData> Templates = new();
    private static bool _logged;

    /// <summary>
    /// Every war item published in this playthrough (name, paper, title, text, and the turn and place EnableNews gave it), as JSON.
    /// The game's own save keeps only its own variables and entities: without this, the war's news would vanish from the papers on
    /// every load, and an item's enable variable (not registered) could outlive its game in the Lua state. Registered, so the
    /// modding kit saves it with each save and a new game clears it (NewGameReset).
    /// </summary>
    internal const string VarArchive = "ZilleWar.News_Archive";

    private sealed class Filed
    {
        public string Name { get; set; }
        public string Paper { get; set; }
        public string Title { get; set; }
        public string Text { get; set; }
        public int Turn { get; set; }
        public int Index { get; set; }
    }

    private static bool _reinstall;

    internal static void Register() => Variables.Register(VarArchive);

    /// <summary>The game rebuilt its entity lists (a save was loaded): put the loaded game's published items back on the next step.</summary>
    internal static void ResetAdded()
    {
        _reinstall = true;
        Templates.Clear();
    }

    private static List<Filed> ReadArchive()
    {
        string s = Variables.GetString(VarArchive);
        if (string.IsNullOrEmpty(s) || s == "nil")
        {
            return new List<Filed>();
        }

        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<List<Filed>>(s) ?? new List<Filed>();
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"News archive unreadable: {ex.Message}");
            return new List<Filed>();
        }
    }

    /// <summary>
    /// <see cref="NewsOrder"/> moved our items within their paper: keep the new places in the archive, which is what puts them back
    /// in the papers after a load (the game's own entity updates are applied before our items exist again).
    /// </summary>
    internal static void SetArchivedIndexes(IReadOnlyDictionary<string, int> indexes)
    {
        if (indexes.Count == 0)
        {
            return;
        }

        List<Filed> all = ReadArchive();
        bool changed = false;
        foreach (Filed f in all)
        {
            if (indexes.TryGetValue(f.Name, out int i) && f.Index != i)
            {
                f.Index = i;
                changed = true;
            }
        }

        if (changed)
        {
            Variables.Set(VarArchive, System.Text.Json.JsonSerializer.Serialize(all));
        }
    }

    private static void Archive(Filed f)
    {
        List<Filed> all = ReadArchive();
        all.RemoveAll(x => x.Name == f.Name);
        all.Add(f);
        Variables.Set(VarArchive, System.Text.Json.JsonSerializer.Serialize(all));
    }

    private static NewsData Build(string name, string paper, string title, string text, NewsData template) => new()
    {
        Id = $"0x5A11{StableHash.Of(name):X8}",
        NameInDatabase = name,
        Path = "Rizia/News/WarFragment",
        AppBundleProperties = template.AppBundleProperties,
        TagsProperties = template.TagsProperties,
        NewsProperties = new NewsProperties
        {
            TurnNo = -1,
            Index = -1,
            IsNotificationActive = false,
            IsRead = false,
            IsEnabledVariable = EnableVar(name),
            Title = title,
            Description = text,
            Newspaper = template.NewsProperties?.Newspaper,
        },
    };

    /// <summary>"ZilleWar_News_Key_P" -> "ZilleWar.News_Key_P".</summary>
    private static string EnableVar(string name) => "ZilleWar.News_" + name.Substring("ZilleWar_News_".Length);

    /// <summary>
    /// After the game rebuilt its news lists (a save loaded, a new game begun), the items filed in the loaded game's archive are put
    /// back in their newspapers and turns, already read, without a new notification. Items published after the loaded save point
    /// are not in its archive, and a new game's archive is empty. Runs on every step; works only after a rebuild.
    /// </summary>
    public static void Reinstall()
    {
        if (!_reinstall || EntityDataManager.NewsData == null)
        {
            return;
        }

        List<Filed> all = ReadArchive();
        var present = new HashSet<string>(StringComparer.Ordinal);
        if (all.Count > 0)
        {
            foreach (NewsData x in EntityDataManager.NewsData)
            {
                string nm = x?.NameInDatabase;
                if (nm != null && nm.StartsWith("ZilleWar_News_", StringComparison.Ordinal))
                {
                    present.Add(nm);
                }
            }
        }

        int n = 0, missing = 0;
        foreach (Filed f in all)
        {
            try
            {
                Variables.Set(EnableVar(f.Name), true);
                if (present.Contains(f.Name))
                {
                    continue;
                }

                NewsData template = Template(f.Paper);
                if (template == null)
                {
                    missing++;
                    continue;
                }

                NewsData data = Build(f.Name, f.Paper, f.Title, f.Text, template);
                data.NewsProperties.TurnNo = f.Turn;
                data.NewsProperties.Index = f.Index;
                data.NewsProperties.IsRead = f.Turn < (GameState.CurrentTurnNum ?? 0);
                ZilleOperation.AddByName(EntityDataManager.newsData, data, d => d.NameInDatabase);
                ZilleOperation.AddByName(EntityDataManager.NewsData, data, d => d.NameInDatabase);
                n++;
            }
            catch (Exception ex)
            {
                Core.Log.Warning($"Re-adding news '{f.Name}' failed: {ex.Message}");
            }
        }

        // the newspapers' templates may not be loaded yet on the first step after the rebuild: try again on the next one
        _reinstall = missing > 0;
        if (n > 0)
        {
            Core.Log.Msg($"Re-added {n} published war news items after the entity reload.");
        }
    }

    // ------------------------------------------------------------------ plumbing

    /// <summary>Publish one item in a newspaper now. Safe to call more than once per key.</summary>
    private static List<Action> _batch;
    private static int _batchDepth;

    /// <summary>
    /// The newspapers show the most recently enabled story on top. Inside a batch, stories are written headline first (as
    /// everywhere in this mod) and enabled in reverse when the batch ends, so each paper's headline leads.
    /// </summary>
    public static void Batch(Action write)
    {
        if (_batchDepth++ == 0)
        {
            _batch = new List<Action>();
        }

        try
        {
            write();
        }
        finally
        {
            if (--_batchDepth == 0)
            {
                List<Action> list = _batch;
                _batch = null;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    list[i]();
                }
            }
        }
    }

    public static void Publish(string key, string paper, string title, string text)
    {
        if (_batchDepth > 0)
        {
            _batch.Add(() => PublishNow(key, paper, title, text));
            return;
        }

        PublishNow(key, paper, title, text);
    }

    private static void PublishNow(string key, string paper, string title, string text)
    {
        try
        {
            NewsData template = Template(paper);
            if (template == null)
            {
                Core.Log.Warning($"No vanilla '{paper}' newspaper item to clone; skipping news '{key}'.");
                return;
            }

            string name = $"ZilleWar_News_{key}_{paper}";
            NewsData data = Build(name, paper, title, text, template);
            ZilleOperation.AddByName(EntityDataManager.newsData, data, n => n.NameInDatabase);
            ZilleOperation.AddByName(EntityDataManager.NewsData, data, n => n.NameInDatabase);
            Variables.Set(EnableVar(name), true);
            Il2CppPixelCrushers.DialogueSystem.Lua.Run($"EnableNews(\"{name}\")");
            int turn = data.NewsProperties.TurnNo > 0 ? data.NewsProperties.TurnNo : GameState.CurrentTurnNum ?? 0;
            Archive(new Filed { Name = name, Paper = paper, Title = title, Text = text, Turn = turn, Index = data.NewsProperties.Index });
            Core.Log.Msg($"News [{data.NewsProperties.Newspaper}] turn {GameState.CurrentTurnNum}: {title}");
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Publishing news '{key}' failed: {ex}");
        }
    }

    /// <summary>A report filed on a map token (a Rizian city or a foreign country).</summary>
    public static void Report(string key, string token, string title, string text)
    {
        try
        {
            string name = $"ZilleWar.Report_{key}";
            if (GameState.ReportExistsInCurrentTurn(name))
            {
                return;
            }

            // Once Zille is returned, vanilla swaps the Zille event token for the city token.
            if (token == ZilleOperation.TokenName && Variables.GetBool("RiziaDLC.ZilleReturn_Success"))
            {
                token = "Rizia_City_Zille";
            }

            GameState.AddCustomReport(new CustomReportData(name, SuzerainStoryPackInfo.Rizia, token, title, text));
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Report '{key}' failed: {ex}");
        }
    }

    private static NewsData Template(string paper)
    {
        if (Templates.TryGetValue(paper, out NewsData t) && t != null)
        {
            return t;
        }

        string expected = paper switch
        {
            "RH" => "Newspaper_RoyalHerald",
            "G" => "SharedNewspaper_Geopolitico",
            "V" => "Newspaper_VoiceOfRizia",
            _ => null,
        };
        foreach (NewsData n in EntityDataManager.NewsData)
        {
            string nm = n?.NameInDatabase ?? string.Empty;
            if (nm.Contains($"_{paper}_") && !nm.StartsWith("ZilleWar") &&
                (expected == null || string.Equals(n.NewsProperties?.Newspaper?.ToString(), expected, StringComparison.Ordinal)))
            {
                Templates[paper] = n;
                if (!_logged)
                {
                    Core.Log.Msg($"  news template {paper}: '{nm}' paper='{n.NewsProperties?.Newspaper}'");
                }

                return n;
            }
        }

        return null;
    }

    public static string P(params string[] paragraphs) => string.Join("\n\n", paragraphs);

    private static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

    private static string Join(List<string> l) =>
        l.Count <= 1 ? string.Join("", l) : string.Join(", ", l.Take(l.Count - 1)) + " and " + l[^1];

    // ------------------------------------------------------------------ the declaration

    public static void PublishDeclaration()
    {
        string press = Variables.GetString(AnDeclaration.VarPressStatement);
        string kingQuote = press switch
        {
            "occupier" => "\"Our war is with Wehlen's army, and with nobody else,\" His Majesty told reporters crowded outside " +
                          "the hall.",
            "assurance" => "Outside the hall, His Majesty gave waiting reporters a firm pledge: \"Every Wehzek family in Zille " +
                           "will be safe under the Rizian crown.\"",
            "silent" => "Jaw tight, His Majesty strode straight through the waiting press without a word and was whisked off to " +
                        "the airfield.",
            _ => "A palace spokesman offered reporters one brisk line: \"Rizia is reclaiming what belongs to her. Nothing more, " +
                 "nothing less.\"",
        };

        // The second route: the King held back in Konstantium and declared war the next morning from the balcony of Palas Rezna
        // (DeclarationSpeech). The press statements and Alvarez's words in the hall belong to the podium; this route has its own.
        bool balcony = AnDeclaration.FromBalcony;
        bool patience = balcony && DeclarationSpeech.OfferedPatience();
        if (balcony)
        {
            kingQuote = Variables.GetString(DeclarationSpeech.VarDeclaredLine) switch
            {
                "heavy" => "\"With a heavy heart, I tell you this,\" His Majesty began. Across the gardens, not a soul stirred, " +
                           "and his low voice carried clear to the gates: \"As of this hour, Rizia is at war with Wehlen.\"",
                "father" => "\"I speak as my father's son, and as your King,\" His Majesty proclaimed over the crowd. \"I declare " +
                            "war on Wehlen. Zille is coming home.\"",
                _ => "\"We have talked long enough,\" His Majesty told the crowd below. \"As of this hour, Rizia stands at war " +
                     "with Wehlen, and we will not stop until Zille is home.\"",
            };
        }

        // --- Royal Herald ---
        if (balcony)
        {
            Publish("Declaration", "RH", "War Declared: King Romus Vows \"Zille Is Coming Home!\"", P(
                "Yesterday morning, His Majesty King Romus Toras stepped onto the balcony of Palas Rezna to face a throng packing " +
                "the palace gardens and spilling into the avenues beyond. There he declared war upon the Republic of Wehlen.",
                "The declaration came a day after President Wiktor Smolak invoked an obscure Alliance protocol in Konstantium to keep " +
                "Zille beyond the term of the 1927 lease, a lease he was bound by treaty to end. " +
                (patience
                    ? "In that hall, His Majesty answered Smolak's defiance with patience. Yesterday he told his people the plain " +
                      "truth: Wehlen took it for weakness."
                    : "His Majesty warned the Alliance then that Rizia's patience had limits. Yesterday, he showed where they lay."),
                kingQuote,
                "All night long, crowds pressed outside the Royal Palace, singing the old anthem under a wave of the Kingdom's golden " +
                "colors. Before sunrise, reservists across Brenas were already filing into their depots. The Royal Herald stands squarely " +
                "with His Majesty, with the Royal Army, and with every Rizian family in Zille that has waited twenty-five long years " +
                "for this day."));
        }
        else
        Publish("Declaration", "RH", "King Romus Declares War: \"Zille Shall Be Rizian Again!\"", P(
            "From Konstantium yesterday, with the assembled nations of South Merkopa watching, His Majesty King Romus Toras declared " +
            "war upon the Republic of Wehlen. His pledge rang clear across the chamber: Rizia \"will not lay down its arms until " +
            "Zille is home.\"",
            "The declaration came moments after President Wiktor Smolak invoked an obscure Alliance protocol to keep Zille beyond the " +
            "term of the 1927 lease, a lease he was bound by treaty to end. Witnesses describe a hall stunned into silence, then uproar, " +
            "as the Wehzek delegation rose and walked out behind their president.",
            kingQuote,
            "All night long, crowds pressed outside the Royal Palace, singing the old anthem under a wave of the Kingdom's golden " +
            "colors. Before sunrise, reservists across Brenas were already filing into their depots. The Royal Herald stands squarely " +
            "with His Majesty, with the Royal Army, and with every Rizian family in Zille that has waited twenty-five long years " +
            "for this day."));

        bool embargo = SupplyWar.RumburgOilCut, halved = SupplyWar.RumburgOilHalved;
        Publish("Rumburg", "RH", "Our Friends in Thornbourgh: Rumburg Stands With Rizia", P(
            (balcony ? "Hardly had the King's words carried from the palace balcony" : "Hardly had the King's words echoed from Konstantium") +
            " before Thornbourgh answered. Within hours, Her Majesty Queen " +
            "Beatrice let it be known that the Kingdom of Rumburg \"stands with its Rizian family, today and for as long as this " +
            "takes.\" Officials in Rumburg moved just as briskly, pledging to rush the arms and equipment already contracted for " +
            "the Royal Army.",
            embargo
                ? "Months ago, Thornbourgh cut off Wehzek oil altogether, and a palace source tells us Queen Beatrice has zero " +
                  "appetite for reopening the tap. \"Smolak will pay for his convoys with money he no longer has,\" the source " +
                  "remarked."
                : halved
                    ? "Earlier this year, at His Majesty's request, Rumburg sliced its Wehzek oil purchases in half. According " +
                      "to a palace source, the remaining half is now \"under discussion\" between the two crowns."
                    : "Wehzek state radio was quick to gloat last night that Rumburg still buys Wehzek oil, a taunt that may not " +
                      "hold up for long. Palace sources tell us the matter is now \"under discussion\" between the two crowns.",
            "Kinship bound our two crowns in quieter times. Today, steel binds them tighter still."));

        Publish("Frontline", "RH", "Mark Farus' From The Frontlines: The Night Trains North", P(
            (balcony ? "Since the King spoke from the palace balcony" : "Since word broke from Konstantium") +
            ", the northern rail line out of Porte Drazon has not slept a minute. Every hour " +
            "another train groans away from the platform, packed with young men in stiff new uniforms while mothers jog beside " +
            "the carriages until the concrete runs out.",
            "Up at Mave Nortus, where the rails end within sight of Wehlen's border wall, the officers are sparing with words, " +
            "though none lack nerve. \"Twenty-five years they've sat snug behind that wall,\" one Royal Army captain told me, " +
            "checking his watch. \"They've clean forgotten what it is to be afraid.\"",
            "Wherever our boys march next, this correspondent means to keep pace. Rizia deserves to hear the truth of this war " +
            "straight from the men fighting it."));

        // What Alvarez said in the hall: he had already called Zille an occupation ("backs"), or he asked for restraint.
        // On the balcony route there was no reply from Alvarez in the hall: what counts is whether he called it an occupation at the session.
        bool alvarezBacks = balcony
            ? Variables.GetBool("RiziaDLC.Diplomacy_Lespia_WehlenHelp")
            : Variables.GetString(AnDeclaration.VarAlvarezStance) == "backs";

        // --- Geopolitico ---
        if (balcony)
        {
            Publish("Declaration", "G", "Rizia Declares War on Wehlen", P(
                "King Romus Toras of Rizia has declared war on Wehlen. Speaking from his palace balcony in Porte Drazon before " +
                "a crowd packing the gardens and the avenues beyond, the monarch acted just one day after Wehzek President Wiktor " +
                "Smolak told the Alliance of Nations that Zille would remain under Wehzek administration indefinitely." +
                (patience
                    ? " In Konstantium, the King had answered Smolak with measured talk of patience. Scarcely a delegation expected " +
                      "an about-face before the session's papers were even filed."
                    : " In Konstantium, the King had warned Rizia might settle the matter itself. Almost no delegation took him " +
                      "to mean within the day."),
                "AN President Ephraim Nines has convened the Security Committee in emergency session, and the Wehzek embassy in Porte " +
                "Drazon had closed its doors by evening. " + HegelOnTheDeclaration(true) +
                (alvarezBacks
                    ? " Lespia struck a very different note. Prime Minister Patricio Alvarez, having already labeled Wehlen's grip " +
                      "on Zille an occupation at the session, told reporters plainly that whatever Rizia chose to do next was " +
                      "\"Rizia's business.\""
                    : " Lespia's Prime Minister Patricio Alvarez stuck to safer ground, urging restraint on both sides."),
                "Geography may carry more weight than speeches. Military analysts point out that the Strait of Kreleck separates Zille " +
                "from Wehlen's mainland, leaving the Wehzek garrison reliant on sea-borne supply. \"Whoever controls that strait,\" " +
                "one specialist told Geopolitico, \"decides how this war ends.\""));
        }
        else
        Publish("Declaration", "G", "Rizia Declares War on Wehlen at Alliance Session", P(
            "Diplomats in Konstantium can recall no precedent for what unfolded in the Alliance of Nations hall. From the speaker's " +
            "podium itself, King Romus Toras of Rizia declared war on Wehlen mere minutes after Wehzek President Wiktor Smolak " +
            "announced that Zille would stay under Wehlen's administration indefinitely.",
            "AN President Ephraim Nines suspended the session and convened the Security Committee in emergency session. The Wehzek " +
            "delegation walked out of the hall. " + HegelOnTheDeclaration(false) +
            (alvarezBacks
                ? " Lespia's Prime Minister Patricio Alvarez offered no such fury: having earlier branded Wehlen's hold on Zille an " +
                  "occupation, he told delegates that whatever Rizia chose to do about it was \"Rizia's business.\""
                : " Lespia's Prime Minister Patricio Alvarez stuck to safer ground, urging restraint on both sides."),
            "Geography may carry more weight than speeches. Military analysts point out that the Strait of Kreleck separates Zille " +
            "from Wehlen's mainland, leaving the Wehzek garrison reliant on sea-borne supply. \"Whoever controls that strait,\" " +
            "one specialist told Geopolitico, \"decides how this war ends.\""));

        Publish("Grace", "G", "GRACE Monarchies Close Ranks Behind Rizia", P(
            "Thornbourgh moved fast to back its ally. Announcing the Kingdom of Rumburg's full support for Rizia's war over Zille, " +
            "officials dismissed Wehlen's refusal to honor the 1927 lease as \"an act of bad faith that no sovereign nation could " +
            "be expected to tolerate.\" " +
            (embargo
                ? "With hindsight, the Wehzek oil embargo Rumburg struck with Rizia earlier this year reads less like commercial " +
                  "policy than a prelude to war."
                : halved
                    ? "In that light, Rumburg's move earlier this year to halve its Wehzek oil purchases looks less like trade " +
                      "policy than quiet preparation."
                    : "For all that solidarity, Rumburg still imports Wehzek oil, leaving analysts in Konstantium to ask how long " +
                      "the contradiction can hold."),
            "Envoys in Konstantium expect the rest of GRACE to fall in behind Thornbourgh. United Contana, Wehlen's chief backer, " +
            "has stayed conspicuously quiet so far, though its ambassador was spotted leaving the Wehzek embassy late into the " +
            "night.",
            "The rift deepens a fault line that has split South Merkopa for a generation. Observers worry that a local fight over " +
            "one small coastal region could yet drag in powers far larger than either combatant."));

        Publish("Markets", "G", "Markets Tumble as Shipping Halts in the Strait of Kreleck", P(
            (balcony ? "News from Porte Drazon" : "News from Konstantium") + " hit trading floors in Lespia and Valgsland like cold water, sending both exchanges tumbling. " +
            "Underwriters in three countries have pulled cover for ships crossing the Strait of Kreleck and the Gulf of Moridia, " +
            "and at least eleven merchantmen have already turned back to port rather than risk the run.",
            "Regional grain and oil prices jumped at once. Morella, whose merchants rely on gulf traffic, has halted all sailings " +
            "until further notice. \"Nobody wants to be the first hull sunk in someone else's war,\" remarked a Lespian shipping " +
            "agent."));

        // --- Voice of Rizia ---
        Publish("Declaration", "V", "War by Declaration: King Takes Rizia to War Without a Vote", P(
            (balcony
                ? "Not a ballot cast. Not a delegate asked. With one speech from a palace balcony, the King has dragged Rizia "
                : "Not a ballot cast. Not a delegate asked. With one sentence spoken in a foreign capital, the King has dragged Rizia ") +
            "into war with Wehlen, and quite possibly with Wehlen's friends in United Contana.",
            "Palace flatterers call this Rizian honor restored. Fine words come cheap, so let us ask plainly: who pays the bill, " +
            "and who bleeds for it? " + (balcony ? "Hardly the crowds cheering beneath the palace balcony." : "Hardly the men cheering in Konstantium.") +
            " No, that falls to the farm boys of Brenas, crammed onto the night trains north.",
            "Rizian and Wehzek neighbors have shared Zille's streets for a generation. Tonight those households huddle round their " +
            "wireless sets, waiting to find out which army rolls down their block first."));

        Publish("Cost", "V", "Who Foots the King's War Bill?", P(
            "Economists consulted by the Voice of Rizia lay out the arithmetic plainly: a single month of fighting in Zille will " +
            "swallow more of the treasury than the entire national education budget for a year. Inside the palace, a war tax is " +
            "already under discussion. In Montaklar, conscription notices are rolling off the presses as this edition goes to " +
            "print.",
            "Let the Royal Herald sell glory. The Voice of Rizia will tally every guilder of the cost, line by line, and print " +
            "it. Somebody has to."));

        Publish("Wehzeks", "V", "Fear in Little Wraclawitz", P(
            "Scarcely a shutter went up this morning along Little Wraclawitz, Iza's Wehzek quarter. Shopkeepers who have lived " +
            "in Rizia for thirty years admitted to our reporter that they were too scared to unbolt their doors.",
            "\"We pay Rizian taxes,\" one baker told our reporter. \"My sons were born here. Now people stare at us like we wear " +
            "Smolak's uniform.\" Police have doubled patrols through the quarter. The Voice of Rizia urges the King to remember " +
            "that his war is with an army, not with his own citizens."));

        // --- reports at home ---
        Report("Mobilization_Proclamation", SuzerainTokenName.RiziaCityPorteDrazon, "General Mobilization Proclaimed", P(
            "A royal proclamation read from the palace steps this morning declares the Kingdom of Rizia, \"from this day,\" in " +
            "a state of war with the Republic of Wehlen. It cites Wehlen's refusal to honor the 1927 lease and its continued armed " +
            "occupation of Zille.",
            "All Royal Army reservists have been ordered to report to their depots within forty-eight hours. The Brenas railways " +
            "have been placed under military authority, and ports, airfields, and telegraph offices now operate under General " +
            "Staff direction. The crowd answered the reading with \"Long live the King.\""));

        Report("Mobilization_Nation", SuzerainTokenName.RiziaCityPorteDrazon, "The Nation Mobilizes", P(
            "News of the King's declaration reached Porte Drazon before his plane did. By nightfall, crowds had filled the square " +
            "outside the Royal Palace, and recruiting offices across the capital had to turn volunteers away.",
            "Trains are being requisitioned for the northern line, schools in Brenas are being converted into barracks, and the " +
            "Ministry of the Interior has imposed a curfew in border districts. The General Staff awaits the King's orders."));

        Report("Mobilization_Montaklar", SuzerainTokenName.RiziaCityMontaklar, "General Staff Activates the Zille Plans", P(
            "At Royal Army headquarters in Montaklar, the plans for a Zille campaign, drawn up and shelved by three successive " +
            "chiefs of staff, have been removed from the safe. Staff officers have been sleeping at their desks.",
            "The General Staff's initial assessment is sober. The Wehzek garrison in Zille is entrenched behind a fortified border " +
            "wall running along the river line from Mave Nortus to the Gulf of Moridia and is supplied by sea from the Wehzek " +
            "mainland. Each week it is allowed to resupply will make it harder to break.",
            "The Staff will present its options for the first operation to His Majesty at the earliest opportunity."));

        Report("Mobilization_MaveNortus", SuzerainTokenName.RiziaCityMaveNortus, "Mave Nortus: The Border Goes Dark", P(
            "The Wehzek border posts facing Mave Nortus went dark shortly after midnight. Our sentries report the sound of engines " +
            "behind the wall and floodlights sweeping the river line.",
            "Families in the eastern quarter have begun loading carts and leaving for Dapalle. Royal Army troops have taken over " +
            "the railway station, and sandbags are being placed around the post office. Mave Nortus will be the first Rizian town " +
            "the enemy sees, and the town knows it."));

        Report("Mobilization_Sallabes", SuzerainTokenName.RiziaCitySallabes, "The Fleet Puts to Sea from Sallabes", P(
            "Before dawn, the Royal Navy squadron at Sallabes departed with lights darkened into the Gulf of Moridia. Dockworkers " +
            "gathered along the harbor wall in silence to watch the ships leave.",
            "Naval officers say the squadron's task is to monitor the approaches to Zille harbor and report every Wehzek convoy " +
            "attempting the crossing from the mainland. The harbor has been closed to all foreign shipping."));

        Report("Mobilization_Jales", SuzerainTokenName.RiziaCityJales, "Blackout on the Sudis Coast", P(
            "Jales is under a full blackout from sunset. The Royal Navy has requisitioned fishing boats to patrol the Sudis Sea " +
            "coast, and last century's coastal batteries are being cleared of brambles and re-armed.",
            "Older residents remember the Wehzek ships that approached this coast during the 1926 troubles. \"They will not land " +
            "here again,\" the harbormaster told the town council."));

        Report("Mobilization_Monqiz", SuzerainTokenName.RiziaCityMonqiz, "Wehzek Cargo Impounded at Monqiz", P(
            "Customs officers and royal marines boarded four Wehzek-flagged merchant vessels in Monqiz harbor this morning. Their " +
            "cargoes, including machine parts and more than two hundred tons of fuel, have been impounded for the duration of " +
            "the war.",
            "The crews will be repatriated through a neutral port. Port authorities expect trade to collapse in the short term, " +
            "and several Monqiz trading houses with Wehzek partners have closed their doors."));

        // Iza: the city of the 1926 Uprising, democratic and wary of the Crown, where Su Omina is strong. Its welcome for a
        // king's war depends on where Su Omina stands.
        bool suAllied = Variables.GetBool("RiziaDLC.Situation_Order_SuOmina_AlliedToCrown");
        bool suHostile = Variables.GetBool("RiziaDLC.Situation_Order_SuOmina_Destabilizing") || Variables.GetBool("RiziaDLC.Iza_Outcome_SuOminaAgainstCrown");
        string wehzekQuarter =
            "Over in Little Wraclawitz, the Wehzek quarter kept every shutter bolted. Police now stand watch at its entrances " +
            "after rocks were hurled at a Wehzek bakery.";
        if (suAllied)
        {
            Report("Mobilization_Iza", SuzerainTokenName.RiziaCityIza, "Su Omina Rallies in Iza; the Democrats Stay Silent", P(
                "Su Omina gathered in force on Iza's main square with banners, and its young men lined up outside the recruiting " +
                "office before it opened. The organization's leaders called the war \"the debt of 1926 finally paid.\"",
                "The rest of Iza was quieter. Democratic clubs and the dockworkers' union held a silent vigil outside the town " +
                "hall under a single placard reading: \"A war declared without a vote.\"",
                wehzekQuarter));
        }
        else if (suHostile)
        {
            Report("Mobilization_Iza", SuzerainTokenName.RiziaCityIza, "Iza Divided Over the King's War", P(
                "Su Omina banners went up in Iza within the hour, but for Zille, not for the King. \"We will free Zille,\" one of its " +
                "speakers told the square, \"and then we will see about Porte Drazon.\"",
                "University students and the dockworkers' union marched in the opposite direction, protesting a war declared in " +
                "a foreign capital without consulting the House. Police cordons kept the two crowds apart until nightfall.",
                wehzekQuarter));
        }
        else
        {
            Report("Mobilization_Iza", SuzerainTokenName.RiziaCityIza, "A Cool Welcome in Iza", P(
                "Iza, which has never forgiven the Crown for 1926, met the news from Konstantium without bells. A few hundred " +
                "volunteers came forward, many from families with relatives in Zille, while cafes on the main square argued late " +
                "into the night.",
                "The city's democratic clubs issued a short statement: Zille belongs to Rizia, and a war belongs to the people " +
                "who will fight it. They have called for the House of Delegates to vote on the matter.",
                wehzekQuarter));
        }

        Report("Mobilization_Bronaz", SuzerainTokenName.RiziaCityBronaz, "Bronaz Factories Switch to War Production", P(
            "The workshops of Bronaz have been placed on a war footing by royal decree. Shifts have been extended to twelve hours, " +
            "and factories that built tractors last week are retooling to repair trucks and armored cars for the Royal Army.",
            "Union leaders have agreed to suspend strikes for the duration of the war, \"so long as the war lasts weeks, not years.\""));

        Report("Mobilization_Zille", ZilleOperation.TokenName, "Inside Zille: Martial Law", P(
            "Our sources inside the Zille region report that Wehzek authorities declared martial law within an hour of the King's " +
            "speech. A dusk-to-dawn curfew is in force, radios are being confiscated, and men of military age with Rizian surnames " +
            "are being rounded up for questioning.",
            "Wehzek troops are entrenching along the border wall and around Zille harbor. Supply ships from the Wehzek mainland " +
            "were observed unloading at Nanta through the night. Smolak Square, once the square of Duke Fedo Sazon, is ringed " +
            "with sandbags and machine-gun posts."));

        // --- reports from abroad: what each government said, in report tone, then our embassy's reading ---
        Report("Declaration_Rumburg", SuzerainTokenName.RiziaCountryRumburg, "A Letter from Queen Beatrice", P(
            "\"Dear Romus,",
            balcony
                ? "A late note from your ambassador the night before hardly counts as proper notice. Still, it is better than " +
                  "Konstantium, where you very nearly did it in front of everyone. My ministers are convinced I knew for weeks. " +
                  "Kindly do not disabuse them."
                : "A word of warning would not have killed you, my dear. Learning from a wireless operator that my brother-in-law had " +
                  "gone to war, then bluffing my own ministers that I knew all along, is rather poor form.",
            embargo
                ? "Rumburg is not buying a drop of Wehzek oil, and I see no reason to start again. Smolak can sell it to Contana, " +
                  "if Contana can be bothered to come and fetch it."
                : halved
                    ? "We buy half the oil from Smolak that we used to, as you know, since you asked so nicely in the spring. " +
                      "The other half I am prepared to discuss, though not by letter. Ring me."
                    : "We are, as you know perfectly well, still buying Smolak's oil. I am prepared to discuss that. I am not " +
                      "prepared to discuss it by letter. Ring me.",
            "Your generals' arms will sail ahead of everyone else's. Win it quickly. GRACE has a long memory for kings who lose " +
            "wars, and a very short one for those who win them.",
            "Beatrice\""));

        Report("Declaration_Grace", "Rizia_Faction_Event_GRACE", "The Guild of Royal Allies Speaks", P(
            "The Council of the Guild of Royal Allies met in emergency session in Thornbourgh last night and declared firm support " +
            "for Rizia. Its members condemned Wehlen's refusal to return Zille on the date agreed in the 1927 lease, stating that " +
            "\"a treaty that binds only one of its signatories is no treaty at all.\"",
            "The Guild affirmed the right of the Kingdom of Rizia, one of its founding members, \"to recover territory that is " +
            "lawfully its own,\" and called on all member states to withhold trade or assistance that would prolong the Wehzek " +
            "occupation.",
            "Our delegation in Thornbourgh reports that the statement was drafted in Queen Beatrice's office and adopted without " +
            "debate. Two smaller members asked to soften the word \"recover\" and were overruled within the hour."));

        Report("Declaration_Wehlen", SuzerainTokenName.RiziaCountryWehlen, "Wehlen Mobilizes", P(
            "President Wiktor Smolak has declared general mobilization and placed the Zille region under martial law. In a radio " +
            "address from Wraclawitz hours after the King's speech, he told the Wehzek public that a king had declared war on " +
            "a free republic without consulting his people, \"because his people are not consulted on anything,\" and had consulted " +
            "\"only his pride, and the bankers of Thornbourgh who pay for it.\"",
            "\"Zille has been Wehzek for a quarter of a century,\" Smolak said. \"Our sons were born there. Our dead are buried " +
            "there. Zille will never kneel.\"",
            "Our intelligence reports troopships and supply convoys gathering in the Wehzek ports facing the Strait of Kreleck. " +
            "If they cross unhindered, the Zille garrison will grow stronger each week."));

        Report("Declaration_Valgsland", SuzerainTokenName.RiziaCountryValgsland, "Hegel Sides with Smolak", P(
            "Chancellor Emmerich Hegel did not trouble himself with diplomatic language. He called the King's declaration \"an act " +
            "of banditry by a family that has never earned a single thing it owns,\" and demanded that the Security Committee " +
            "\"put the Toras crown in the dock before it sets the whole coast on fire.\"",
            (WorldEmbargo.Exposed
                ? "Then he went further than any leader in Merkopa. Valgsland and the Contanan Security Pact will trade nothing with " +
                  "Rizia while our troops stand in Zille, and Valgsland, he said, "
                : "Then he went further than any leader in Merkopa. Valgsland, he said, ") +
            "\"will stand beside President Smolak and the Wehzek people until the last Rizian soldier has gone home or gone into " +
            "the ground.\"",
            "Crowds have been burning our flag at the embassy gates while the Valgslandian police look on. Diplomatic sources say " +
            "United Contana is preparing emergency aid for Wehlen, and Hegel has all but promised that Valgslandian ports will " +
            "load it."));

        string lespiaNote = Variables.GetString(AnDeclaration.VarLespianNote) == "kept"
            ? " Prime Minister Alvarez's private note hinting at \"practical arrangements\" still rests with the King; twice this " +
              "week the Lespian ambassador has fished to learn whether it has been read."
            : string.Empty;
        Report("Declaration_Lespia", SuzerainTokenName.RiziaCountryLespia, alvarezBacks ? "Lespia Says Its Piece on Zille" : "Lespia Urges Restraint", P(
            alvarezBacks
                ? (balcony
                      ? "Not a word of condemnation has come from Prime Minister Patricio Alvarez. He reminded reporters that Lespia "
                      : "Not a word of condemnation has come from Prime Minister Patricio Alvarez. On the assembly floor he reminded " +
                        "delegates that Lespia ") + "had already spoken its mind on Wehlen's hold over Zille, shrugging off Rizia's response " +
                  "as \"Rizia's business.\" Since then his office has made a single request: keep the Sudis Sea and the Strait " +
                  "of Kreleck open to neutral shipping."
                : (balcony ? "Prime Minister Patricio Alvarez claims Lespia watched the events in Porte Drazon"
                           : "Prime Minister Patricio Alvarez claims Lespia watched the drama in Konstantium") +
                  " \"with deep concern.\" His office issued the standard appeal for both Rizia and Wehlen to exercise restraint " +
                  "and protect civilians, with its primary request being that the Sudis Sea and the Strait of Kreleck remain open " +
                  "to neutral shipping.",
            "Behind the polite words, the Lespian navy is on alert, and Lespian traders are buying up grain contracts across the " +
            "region. Lespia has not forgiven President Smolak for his speeches against it, and will help whichever side profits " +
            "it most." + lespiaNote));

        bool palesFriendly =
            (Variables.GetBool("RiziaDLC.Diplomacy_Pales_GasField_Buy") && !Variables.GetBool("RiziaDLC.Diplomacy_Pales_GasField_BuyCancelled")) ||
            (Variables.GetBool("RiziaDLC.Diplomacy_Pales_GasField_Cede") && !Variables.GetBool("RiziaDLC.Diplomacy_Pales_GasField_CedeCancelled")) ||
            Variables.GetBool("RiziaDLC.Diplomacy_Lespia_GasField_25PercentDeal") ||
            Variables.GetBool("RiziaDLC.CountryRelation_Pales_Friendly") || Variables.GetBool("RiziaDLC.CountryRelation_Pales_Allied");
        Report("Declaration_Pales", SuzerainTokenName.RiziaCountryPales, palesFriendly ? "Pales Stays Calm" : "Pales Mans Its Border", palesFriendly
            ? P("Grand Duke Axel Reinhart has told the Palesian parliament that Pales will stay out of the war in Zille. \"Pales " +
                "has an agreement with the Kingdom of Rizia, and Pales honors its agreements,\" the Duke said. \"The war in Zille " +
                "is not our war.\"",
                "He added that Pales would not allow the fighting to reach Palesian soil or Palesian waters, and that he had \"every " +
                "confidence that King Romus understands this as well as I do.\"",
                "A few extra companies have been sent to the border, and Palesian officials have taken care to call the move routine. " +
                "Our consul in Pales describes the mood as nervous, but not hostile.")
            : P("Grand Duke Axel Reinhart has rushed Palesian troops up to the Pales Administrative District frontier. Facing " +
                "his parliament, he warned that Pales had just watched \"a neighbor declare war on a neighbor " +
                (!balcony ? "from the Alliance of Nations podium,\""
                    : patience ? "from a palace balcony, the day after promising the Alliance it would wait,\""
                    : "from a palace balcony, the day after warning the Alliance it might,\"") +
                " and would be blind not to wonder if it was next on the list.",
                "The Duke called the deployment a precaution and said the troops would stay on the border \"for as long as Rizian " +
                "armies are on the march.\"",
                "Palesian newspapers are openly asking whether the King will turn south once Zille is taken. Our consul advises " +
                "that any movement of Rizian troops near the border will be treated in Pales as a threat."));

        Report("Declaration_Derdia", SuzerainTokenName.RiziaCountryDerdia, "Derdia's Quiet Approval", P(
            "The Supreme Wiseman's office has issued a brief, carefully worded response. Derdia, it states, \"has long held that " +
            "the occupation of Zille was a wound that would not close on its own,\" and prays for a swift return to peace and " +
            "the protection of the faithful of every creed in the region.",
            "There was no condemnation and no sympathy for Wehlen. Our consulate reads this as quiet approval. It also reports " +
            "that Derdian mercenaries contracted by Wehlen in Zille are now demanding pay in advance, suggesting they too have " +
            "read the message."));

        Report("Declaration_Morella", SuzerainTokenName.RiziaCountryMorella, "Morella Hesitates", P(
            "Prime Minister Alma Saltana has announced that Morella will stay out of the war and suspended all Morellan merchant " +
            "shipping in the Gulf of Moridia \"for the safety of its crews.\" Speaking to the press in Cavette, she said Morella " +
            "is \"a friend of the peoples of both Rizia and Wehlen\" and will not lend its ports, ships or voice to the fighting.",
            "Speaking for the Morellan Unified Front government, the Prime Minister called for an immediate ceasefire and for " +
            "the Zille dispute to be returned to the Alliance of Nations, \"where it belongs.\"",
            "Our embassy in Cavette reports that the cabinet is divided. The Prime Minister's Malenyevist allies favor supporting " +
            "Wehlen, while the coastal trading houses do not want to lose Rizian business. For now, Morella has chosen to do nothing " +
            "loudly."));

        Report("Declaration_Sordland", SuzerainTokenName.RiziaCountrySordland, "Sordland Calls for Calm", P(
            "President Anton Rayne has called on Rizia and Wehlen to cease hostilities and offered to host peace talks in Holsord " +
            "\"at their earliest convenience.\" His government offered its good offices to both parties and expressed hope for " +
            "a peaceful settlement.",
            "The President's office ended on a sharper note, warning that Sordland \"will not tolerate the use of terrorist organizations " +
            "active on its own soil, whatever their target.\"",
            "That closing remark is aimed at Rumburg's contacts in the Bludish Freedom Front, and at anyone who might call on " +
            "them. Sordish trade with Wehlen continues, and Sordish newspapers are divided on whether the King is bold or reckless."));

        Report("Declaration_Kyrute", SuzerainTokenName.RiziaCountryKyrute, "Kyrute Watches", P(
            (balcony
                ? "Kyrute, ever protective of its role as Alliance of Nations host, expressed sharp regret that a dispute already " +
                  "before the Alliance was taken out of its hands \"by proclamation rather than procedure,\" urging every delegation"
                : "Kyrute, ever protective of its role as Alliance of Nations host, expressed sharp regret that the assembly floor was " +
                  "turned into a stage for declaring war, urging every delegation") +
            " to uphold \"the dignity of the Alliance and its procedures.\" " +
            "Konstantium has pledged full protection for every mission in the city, warring parties included.",
            "Kyrute's embassy in Porte Drazon has separately requested an urgent briefing on the safety of Kyrutean nationals " +
            "in Zille. Our ambassador expects Kyrute to vote for any ceasefire resolution put before the Security Committee."));

        Report("Declaration_Agnolia", "Rizia_Country_Agnolia", "Agnolia Reserves Judgment", P(
            "Prime Minister Maartin Van Hoorten has called for restraint, but stopped short of condemning Rizia. \"Agnolia believes in " +
            "treaties, because a small country has nothing else to rely on,\" he told reporters. \"We note that the lease of 1927 " +
            "has expired. We also note that wars, once begun, rarely end where they were meant to.\"",
            "Agnolia, he said, reserves judgment. Our embassy reads his remarks as cautiously sympathetic. Agnolian shipyards " +
            "have quietly inquired whether Rizia will be in the market for new ships."));

        Report("Declaration_Galmland", "Rizia_Country_Galmland", "Galmland Takes Wehlen's Side", P(
            "The government of Galmland has declared support for Wehlen, calling the Kingdom of Rizia \"a feudal remnant propped " +
            "up by the crowned houses of the north.\" It stated its solidarity with \"the workers of Wehlen and of Zille\" and " +
            "called on progressive nations everywhere to deny the King the means to wage his war.",
            "The declaration changes little in practice. Galmland has no ships in the region and little trade with us. It does, " +
            "however, indicate where the Contanan bloc is likely to stand."));

        Report("Declaration_Arcasia", "Rizia_Faction_Event_ATO", "Arcasia Voices \"Grave Concern\"", P(
            "President Dwight Walker's office has expressed \"grave concern\" at the outbreak of hostilities between Rizia and " +
            "Wehlen, calling for an immediate ceasefire and for the Zille dispute to be settled under the Alliance of Nations.",
            "Ventrie City closed by warning \"all outside powers\" against using the conflict to extend their influence in South " +
            "Merkopa. Our embassy reads this as a warning to United Contana, not to us. President Walker, whose family is Rumburgian, " +
            "reportedly told his cabinet that \"a Contanan client losing a seaport is not the worst news of the week.\" The Arcasian " +
            "Treaty Organization will not intervene, nor will it stand in our way."));

        Report("Declaration_Contana", "Rizia_Faction_Event_CSP", "United Contana Condemns \"Royal Aggression\"", P(
            "The Central Committee in Kyow has condemned \"the unprovoked aggression of the Rizian monarchy\" against Wehlen. " +
            "Contana claims the war is not a lease dispute, but an effort by the crowned houses of Merkopa, \"financed from Thornbourgh,\" " +
            "to roll back the gains of free peoples.",
            "Chairman Malenyev's government has promised that United Contana and its partners in the Contanan Security Pact \"will " +
            "not stand idly by while a fraternal republic is attacked.\"",
            "Our intelligence interprets \"will not stand idly by\" to mean money, arms and advisers rather than troops. United " +
            "Contana has financed Wehlen for years, and any aid sent to Zille will have to cross by sea through the Strait of " +
            "Kreleck."));
        _logged = true;
    }

    // ------------------------------------------------------------------ operations: the coverage of each phase

    /// <summary>
    /// One phase of Operation Northern Crown as the papers see it: which phase, what it aimed at and what it really did (the whole
    /// aim, part of it, other cities instead, or nothing; and what it lost), what came before it, and the state of the war around
    /// it. Every piece branches on the phase first, then on that outcome: a phase that won a city is never told as a setback, and
    /// one that lost a city is never told as a clean success.
    /// </summary>
    private sealed class PhaseNews
    {
        public int K, P, Cost, Landed, PrevPhase, Tries;
        public bool Final, Liberated, Divided, Lost, PrevExists, PrevGain, Held, Censored, StraitShut, ZilleHeld, WonBack;
        public string Target = string.Empty, Tier = string.Empty, Next;
        public ObjectiveInfo Info;
        public AfterAction A;
        public WarCouncil.Orders O;

        public int HarborTries;         // phases fought against the city of Zille, this one included
        public bool HarborEverWon;      // the city of Zille was Rizian at some point

        public static bool Decree(string key) => Variables.GetBool($"ZilleWar.Decree_{key}");
        public bool Early => Liberated && P < ZilleCampaign.LastPhase;
        public bool Won => A.Won;                       // the aim, as it stood when the phase began, fully taken
        public bool Partial => A.Partial;               // part of a two-city aim taken
        public bool Short => A.Partial && A.AimMissed.Count > 0;   // ... and the rest of it still Wehzek (not lost back in the same phase)
        public bool Gain => A.Gain;                     // any city won, in the aim or not (Rizian towns won back too)
        public bool Loss => A.Loss;                     // any city lost
        public bool Taken => A.CitiesTaken.Count > 0;   // a Zille city taken
        public bool Carried => Tries > 1;               // the same objective as the phase before
        public List<string> Extra => A.Extra;
        public List<string> OwnLost => A.OwnLost;
        public List<string> BackLost => A.BackLost;
        public bool Plural => A.AimStart.Count > 1;
        public bool ZilleAim => Info.Id == Objective.Harbor;   // the phase fought for the city of Zille itself
        public string Is => Plural ? "are" : "is";
        public string Has => Plural ? "have" : "has";
        public string It => Plural ? "them" : "it";
        public string Toll => A.PlayerDeadMen;
        public string AimPlaces => AfterAction.Places(A.AimStart);
        /// <summary>"The final phase of Operation Northern Crown", or the phase's own name when the war ended before Phase III.</summary>
        public string LastName => P >= ZilleCampaign.LastPhase ? $"The closing phase of {ZilleCampaign.OperationCodename}" : ZilleCampaign.PhaseName(P);
    }

    private static PhaseNews ReadPhase(int k, ObjectiveInfo info, bool won, AfterAction a)
    {
        int p = Variables.GetInt(ZilleCampaign.PhaseOfVar(k));
        if (p <= 0)
        {
            p = ZilleCampaign.CurrentOperation().phase;
        }

        p = Math.Clamp(p <= 0 ? k : p, 1, ZilleCampaign.LastPhase);
        a.Classify(info);
        bool zilleHeld = Variables.GetBool(ZilleOperation.CapturedVar("Zille"));
        var x = new PhaseNews
        {
            K = k, P = p, Info = info, A = a, O = WarCouncil.CurrentOrders(),
            Target = a.AimName.Length > 0 ? a.AimName : info.Target ?? "the last Wehzek positions", Tier = ZilleCampaign.Tier,
            Liberated = ZilleCampaign.Liberated, ZilleHeld = zilleHeld,
        };
        x.Final = x.Liberated || ZilleCampaign.Defeated;
        x.Divided = ZilleCampaign.Defeated && zilleHeld;
        x.Lost = ZilleCampaign.Defeated && !zilleHeld;
        x.Cost = a.Cost;
        x.Tries = AfterAction.Tries(k, info.Id);
        x.WonBack = a.AimStart.Any(t => AfterAction.HeldBefore(t, k));
        if (k >= 2 && AfterAction.HistoryEntry(k - 1) is { } prev)
        {
            x.PrevExists = true;
            x.PrevGain = AfterAction.PhaseGained(k - 1);
            int pp = Variables.GetInt(ZilleCampaign.PhaseOfVar(k - 1));
            x.PrevPhase = pp > 0 ? pp : k - 1;
            x.Held = p - x.PrevPhase > 1;
        }

        string[] hist = ZilleCampaign.Str(ZilleCampaign.VarHistory).Split(';', StringSplitOptions.RemoveEmptyEntries);
        x.HarborTries = Math.Max(1, hist.Count(h => h.StartsWith("Harbor:", StringComparison.Ordinal)));
        x.HarborEverWon = zilleHeld || hist.Contains("Harbor:won") || AfterAction.HeldBefore("Zille", k + 1);
        x.Landed = p >= 2 ? Variables.GetInt(PhaseResume.VarLanded) : 0;
        x.Censored = PhaseNews.Decree("WarCensorship");
        x.StraitShut = WorldSystems.StraitClosedNow || x.O.Navy == "Strait";
        x.Next = !x.Final && ZilleCampaign.Available().Count > 0 ? ZilleCampaign.AimName(ZilleCampaign.Info(ZilleCampaign.NextObjective)) : null;
        return x;
    }

    // The places in the region that Wehlen still holds after an armistice, as prose: "the ports of Isor and Nanta", "the port of Nanta and the hills around Auremina".
    private static string HeldByWehlen()
    {
        var ports = new List<string>();
        if (!Variables.GetBool(ZilleOperation.CapturedVar("Isor"))) ports.Add("Isor");
        if (!Variables.GetBool(ZilleOperation.CapturedVar("Nanta"))) ports.Add("Nanta");
        var parts = new List<string>();
        if (!Variables.GetBool(ZilleOperation.CapturedVar("Zille"))) parts.Add("the city of Zille");
        if (ports.Count == 2) parts.Add("the northern ports of Isor and Nanta");
        else if (ports.Count == 1) parts.Add($"the northern port of {ports[0]}");
        if (!Variables.GetBool(ZilleOperation.CapturedVar("Auremina"))) parts.Add("the hills around Auremina");
        return parts.Count == 0 ? "the rest of the region" : Join(parts);
    }

    /// <summary>What Rizia holds in the region, as prose: "the city of Zille, its harbor and the port of Nanta".</summary>
    private static string HeldByRizia()
    {
        List<string> held = AfterAction.HeldNow();
        var parts = new List<string>();
        if (held.Contains("Zille"))
        {
            parts.Add("the city of Zille");
            parts.Add("its harbor");
        }

        if (held.Contains("Auremina")) parts.Add("the gold hills of Auremina");
        var ports = held.Where(c => c is "Isor" or "Nanta").ToList();
        if (ports.Count > 0) parts.Add(AfterAction.Places(ports));
        return Join(parts);
    }

    /// <summary>" Wehzek troops also remain in Mave Nortus, on the Rizian side of the old border.", or nothing.</summary>
    private static string OccupiedLine()
    {
        List<string> occ = RizianOccupied();
        return occ.Count > 0 ? $" Wehzek forces still occupy {Join(occ)}, across the old border on Rizian soil." : string.Empty;
    }

    /// <summary>The Rizian towns Wehzek troops hold now.</summary>
    private static List<string> RizianOccupied()
    {
        Dictionary<string, bool> owners = ZilleCampaign.CurrentOwners();
        return ZilleData.Towns.Where(t => t.Side != "zille" && t.Role == "city" && ZilleCampaign.IsEnemy(owners, t.Tile)).Select(t => t.Name).ToList();
    }

    private static string Words(int n) => n switch { <= 1 => "one", 2 => "two", 3 => "three", 4 => "four", _ => n.ToString() };

    /// <summary>"a month", "two months", "three months": the war's length by the last phase fought (a destroyed army can end it early).</summary>
    private static string MonthsOfWar(int phase) => phase <= 1 ? "a month" : $"{Words(Math.Min(phase, ZilleCampaign.LastPhase))} months";
    private static string Times(int n) => n switch { <= 1 => "once", 2 => "twice", 3 => "three times", _ => $"{n} times" };
    private static string Nth(int n) => AfterAction.Nth(n);
    private static string Places(List<string> l) => AfterAction.Places(l);
    private static string Place(string c) => AfterAction.Place(c);

    private static string Was(List<string> l) => l.Count > 1 ? "have" : "has";
    private static string IsAre(List<string> l) => l.Count > 1 ? "are" : "is";
    private static string WasWere(List<string> l) => l.Count > 1 ? "were" : "was";
    private static string ItThem(List<string> l) => l.Count > 1 ? "them" : "it";

    /// <summary>A soldier's home town for the Voice's letters: Dapalle, else Balle, else Iza, skipping towns the Wehzeks hold.</summary>
    private static string HomeTown(PhaseNews x) => AfterAction.RearTown(x.OwnLost.Concat(RizianOccupied()).ToList());

    public static void PublishOperationResult(int k, ObjectiveInfo info, bool won, AfterAction a)
    {
        PhaseNews x = ReadPhase(k, info, won, a);
        string key = $"Operation{k}";
        (string title, string text) rh = HeraldPiece(x);
        Publish(key, "RH", rh.title, rh.text);
        (string title, string text) farus = FarusColumn(x);
        Publish(key + "_Farus", "RH", farus.title, farus.text);
        (string title, string text) g = GeopoliticoPiece(x);
        Publish(key, "G", g.title, g.text);
        (string title, string text) v = VoicePiece(x);
        Publish(key, "V", v.title, v.text);
    }

    // ---- the Royal Herald: royalist, triumphant in victory and stoic in a setback

    private static (string, string) HeraldPiece(PhaseNews x)
    {
        AfterAction a = x.A;
        // After the last phase (or an early end) nothing more is fought: the losses stand.
        bool ended = x.Final && !x.Liberated;
        string own = x.OwnLost.Count == 0 ? string.Empty
            : ended
            ? $" Bitterly, on our side of the old border, {Join(x.OwnLost)} {Was(x.OwnLost)} fallen to a Wehzek counterattack in " +
              $"the final days of fighting and {(x.OwnLost.Count > 1 ? "remain" : "remains")} in Wehzek hands as the guns go quiet."
            : $" On our own side of the old border, {Join(x.OwnLost)} {Was(x.OwnLost)} fallen to a Wehzek counterattack; reserves " +
              $"are already on the march to reclaim {ItThem(x.OwnLost)}.";
        string back = x.BackLost.Count == 0 ? string.Empty
            : ended
            ? $" {Cap(Places(x.BackLost))} {Was(x.BackLost)} been lost to a Wehzek counterattack before the end."
            : $" {Cap(Places(x.BackLost))} {Was(x.BackLost)} slipped away to a Wehzek counterattack, yet our men swear they will " +
              $"tear {ItThem(x.BackLost)} back.";
        string lost = back + own;
        string retaken = a.CitiesRetaken.Count > 0 ? $" {Join(a.CitiesRetaken)} {IsAre(a.CitiesRetaken)} free again." : string.Empty;
        string extra = x.Extra.Count > 0 ? $" For good measure, our men seized {Places(x.Extra)}." : string.Empty;
        string next = x.Next != null
            ? $"Only one phase remains, aimed straight at {x.Next}. The Royal Herald does not give {(x.Next.Contains(" and ") ? "them" : "it")} " +
              $"long."
            : "The General Staff is already hammering out its next orders.";

        if (x.Early)
        {
            return (x.P == 1 ? "The Wehzek Line Breaks in a Single Month" : "The Wehzek Line Breaks Before the Final Phase", P(
                $"Even the planners in Montaklar never expected victory this fast. {ZilleCampaign.PhaseName(x.P)} did not merely " +
                $"seize {Places(a.CitiesTaken)}; it shattered the Wehzek garrison behind {ItThem(a.CitiesTaken)}, with the General " +
                $"Staff counting {a.EnemyDeadMen} enemy soldiers killed, wounded, or captured." + retaken,
                "Wehzek officers are stepping across the lines under white flags to seek terms. His Majesty has commanded that " +
                "they be met with every chivalrous courtesy due to brave men who have fought and lost."));
        }

        if (x.Final)
        {
            if (x.Liberated)
            {
                bool ports = a.CitiesTaken.Any(c => c is "Isor" or "Nanta");
                return (x.Info.Id switch { Objective.Ports => "The Ports Are Ours", Objective.Wall => "The Gold Hills Are Ours", _ => "Zille City Is Ours" }, P(
                    $"The last phase of {ZilleCampaign.OperationCodename} has closed with the Golden Banner snapping over {Places(a.CitiesTaken)}." +
                    (ports ? " Rizian forces stormed the ports from land and sea alike." : string.Empty) +
                    $" By the General Staff's count, the campaign's closing battles cost Wehlen {a.EnemyDeadMen} troops killed, " +
                    $"wounded, or captured." + retaken,
                    "The Royal Herald has printed many dispatches from the front these past months. Never have we set one in type " +
                    "with greater pride. Axa Victoria!"));
            }

            if (x.Divided)
            {
                if (x.Won && x.ZilleAim)
                {
                    return x.WonBack
                        ? ("Zille Is Ours Again", P(
                            $"Torn from us by a Wehzek counterattack, the city of Zille stands under the Crown once more. The closing " +
                            $"drive of {ZilleCampaign.OperationCodename} swept our troops back into the harbor, with the General " +
                            $"Staff confirming that the old town was cleared street by street." + extra + retaken + lost,
                            "His Majesty's soldiers did not claim every mile they marched for. They wrenched back the prize that " +
                            "mattered most."))
                        : ("Zille Taken in the Last Hour", P(
                            $"{(x.HarborTries > 1 ? $"It took {Words(x.HarborTries)} attempts" : "It took until the last phase")}, " +
                            $"yet the city of Zille belongs to Rizia at last. The closing drive of {ZilleCampaign.OperationCodename} " +
                            $"swept our troops straight into the harbor{(x.HarborTries > 1 ? $" that had defied them {Times(x.HarborTries - 1)}" : string.Empty)}, " +
                            $"and the General Staff reports the old town cleared street by street." + extra + retaken + lost,
                            "His Majesty's soldiers did not carry every objective on the map. They seized the one that mattered " +
                            "most."));
                }

                if (x.Won || x.Partial)
                {
                    List<string> took = x.Won ? a.AimStart : a.AimTaken;
                    return ($"The Last Phase {(x.WonBack ? "Wins Back" : "Takes")} {Join(took)}", P(
                        $"With the city of Zille already in our hands, the final drive of {ZilleCampaign.OperationCodename} claimed " +
                        $"{Places(took)}" +
                        (x.Short ? $", though {Place(a.AimMissed[0])} held out to the end" : string.Empty) +
                        $". The General Staff reports {a.EnemyDeadMen} Wehzek soldiers killed, wounded or captured." + extra + retaken + lost,
                        "His Majesty's army did not claim every town it marched for. Still, it won a great deal."));
                }

                if (x.Gain)
                {
                    return (a.CitiesTaken.Count > 0 ? $"{Join(a.CitiesTaken)} Taken in the Last Phase" : $"{Join(a.CitiesRetaken)} Won Back in the Last Phase", P(
                        $"The closing phase of {ZilleCampaign.OperationCodename} stopped short of {x.AimPlaces}, yet not before " +
                        $"our troops won {(a.CitiesTaken.Count > 0 ? Places(a.CitiesTaken) : $"back {Join(a.CitiesRetaken)}")}.{((a.CitiesTaken.Count > 0 ? retaken : string.Empty))} " +
                        $"Over the city of Zille and its harbor, the Golden Banner flies unbroken." + lost,
                        "The Royal Herald dips its banner to the soldiers of that final push: men who knew it was the last throw, " +
                        "and fought regardless."));
                }

                return (x.Loss ? $"Final Push Stops Short of {x.Target}" : "Our Soldiers Hold What They Won", P(
                    $"The closing drive of {ZilleCampaign.OperationCodename} has halted short of {x.AimPlaces}" +
                    (!x.Loss && a.TilesLost == 0
                        ? ", but not one yard of what the Royal Army took in the earlier phases has been given up."
                        : ".") +
                    " Above the city of Zille and its harbor, the Golden Banner still snaps in the wind." + lost,
                    "The Royal Herald salutes the soldiers of that closing push, who knew the war's final hour had come and fought " +
                    "on anyway."));
            }

            string gainsLost = x.Gain
                ? $" In the final clashes, our men {a.TookWords(true)} and still {(a.Gained.Count > 1 ? "hold them" : "hold it")}."
                : string.Empty;
            return ("The Last Phase Ends Before Zille", P(
                $"{x.LastName} is over, leaving the city of Zille {(x.BackLost.Contains("Zille") ? "in Wehzek hands again" : "still in Wehzek hands")}. " +
                (x.HarborEverWon
                    ? "Rizian troops fought their way in once, only to be forced out when the counterattack hit."
                    : $"Our men stormed the approaches a {Nth(x.HarborTries)} time, and a {Nth(x.HarborTries)} time the garrison " +
                      $"stood firm.") + gainsLost +
                (x.BackLost.Any(c => c != "Zille")
                    ? $" {Cap(Places(x.BackLost.Where(c => c != "Zille").ToList()))} {Was(x.BackLost.Where(c => c != "Zille").ToList())} " +
                      $"slipped from us too."
                    : string.Empty) + own,
                "The Royal Herald will not sugarcoat this bitter hour. We say only this: the men who marched north gave everything " +
                "asked of them, and Rizia's claim to Zille has grown no fainter for having been paid in blood."));
        }

        if (x.P == 1)
        {
            // Phase I always goes for the city of Zille.
            if (x.Won)
            {
                return (x.Extra.Count > 0 ? $"{Join(new List<string> { "Zille" }.Concat(x.Extra).ToList())} in One Stroke" : "The Golden Banner Returns to Zille", P(
                    "Twenty-five years after the lease, the Royal Army has entered the city of Zille. The opening phase of " +
                    $"{ZilleCampaign.OperationCodename} ended this week with the harbor, the river forts and the old town in Rizian hands" +
                    (x.Extra.Count > 0 ? $", and {Places(x.Extra)} taken besides" : string.Empty) +
                    $". The General Staff reports {a.EnemyDeadMen} Wehzek soldiers killed, wounded or captured." + own,
                    x.O.Bombard
                        ? "Royal artillery tore the defenses wide open, and our infantry marched straight through. Shaken Wehzek " +
                          "prisoners call the barrage the worst hour of their lives."
                        : "Our troops charged in without waiting on the artillery, catching the Wehzek garrison flat-footed before " +
                          "it ever had a chance to recover.",
                    "At noon, by His Majesty's command, every sanctuary bell in Brenas will ring out across the province. Axa " +
                    "Victoria!"));
            }

            return (x.Gain ? $"The Golden Banner Flies Over {Join(a.Gained)}" : "Before the Walls of Zille", P(
                x.Gain
                    ? $"The opening push of {ZilleCampaign.OperationCodename} halted short of the city of Zille, yet our brave " +
                      $"troops seized {Places(a.Gained)} along the way. {a.Headline}" + own
                    : $"His Majesty's opening push in {ZilleCampaign.OperationCodename} stalled short of Zille city. {a.Headline}" + own,
                (x.Gain ? string.Empty : "The Royal Herald deals in truth, not easy boasts: not every clash ends in triumph. ") +
                "Smolak's garrison spent twenty-five years digging into Zille's approaches, and every trench showed it. Even now, " +
                "the General Staff is preparing the second phase to strike the city again.",
                "A quarter of a century Zille has kept faith with the Crown. A few weeks more will not break that vigil, and our " +
                "army will answer it."));
        }

        // Phase II
        if (x.Carried && !x.Gain)
        {
            // The aim the last phase missed has held again, and nothing else was won.
            string held = !x.Loss && a.TilesLost == 0
                ? "They have not yielded an inch."
                : "They yielded some ground under fire, and they mean to win back every yard.";
            return (x.ZilleAim ? "The Army Holds Its Ground Before Zille" : $"Royal Army Stands Fast Before {x.Target}", P(
                $"His Majesty's troops struck at {x.AimPlaces} for a {Nth(x.Tries)} time, and for a {Nth(x.Tries)} time the enemy " +
                $"garrison clung on. {held} " +
                (x.ZilleAim
                    ? "Dug in within view of Zille's harbor cranes, our men refuse to budge a single pace."
                    : $"Dug in within plain sight of {x.Target}, our troops refuse to budge a single pace.") + lost,
                "Plans for the final phase are already underway. Along the line, every soldier repeats the same stubborn motto, " +
                "and the Royal Herald echoes it: third time lucky."));
        }

        if (x.Carried && x.Won && x.ZilleAim)
        {
            return ("Zille Is Ours at the Second Attempt", P(
                "The city of Zille withstood our opening push, yet it could not survive the second. His Majesty's soldiers marched " +
                "straight back up the river road they had been driven from, broke the line, and reached the harbor." + extra + retaken + lost,
                $"According to the General Staff, {a.EnemyDeadMen} Wehzek soldiers were killed, wounded or taken prisoner. Only " +
                $"one phase remains, and after this day, the Royal Herald sees nothing ahead but final victory."));
        }

        if (x.Info.Id == Objective.Wall && x.Won)
        {
            return (x.Extra.Count > 0 ? $"Auremina, and {Join(x.Extra)} Besides" : "The Gold Hills Under the Golden Banner", P(
                $"The gold hills of Auremina, worked for twenty-five years for Wehzek masters, are Rizian again. The second phase of " +
                $"{ZilleCampaign.OperationCodename} broke into the hills from the valley road and took the town and its mines" +
                (x.Extra.Count > 0 ? $", and went on to take {Places(x.Extra)} as well" : string.Empty) + "." + retaken + lost,
                x.Next == "Isor and Nanta"
                    ? "One last phase remains. Wehlen clings only to the ports of Isor and Nanta, and from the ridges our troops " +
                      "already look down on the sea."
                    : next));
        }

        if (x.Info.Id == Objective.Wall && !x.Gain)
        {
            return ("Hard Fighting in the Gold Hills", P(
                $"After the fiercest combat of the campaign, the second phase of {ZilleCampaign.OperationCodename} halted in the " +
                $"hills short of Auremina. {a.Headline}" + lost,
                x.ZilleHeld
                    ? "Zille city and its harbor, seized in the opening phase, remain fast in Rizian hands. The hills' turn will " +
                      "come, and the Royal Herald trusts the same brave soldiers who stormed the waterfront to carry those heights " +
                      "as well."
                    : "Those hills will fall in their turn, and the city of Zille alongside them. Of that, the Royal Herald entertains " +
                      "not a shadow of doubt."));
        }

        if (x.Won || x.Partial)
        {
            List<string> took = x.Won ? a.AimStart : a.AimTaken;
            return ($"The Golden Banner Rises Over {Join(took)}", P(
                $"{Cap(Places(took))} {IsAre(took)} back under the Crown. In its second phase, {ZilleCampaign.OperationCodename} " +
                $"wrested {ItThem(took)} from the Wehzek garrison, with the General Staff counting {a.EnemyDeadMen} enemy soldiers " +
                $"killed, wounded or captured." + (x.Short ? $" {Cap(Place(a.AimMissed[0]))} still resists, for now." : string.Empty) + extra + retaken + lost,
                next));
        }

        if (x.Gain)
        {
            return ($"Golden Banner Raised Over {Join(a.Gained)}", P(
                $"Though the second phase of {ZilleCampaign.OperationCodename} fell short of {x.AimPlaces}, His Majesty's troops " +
                $"brought home real prizes: {Places(a.Gained)} {IsAre(a.Gained)} Rizian{(a.CitiesTaken.Count == 0 ? " again" : string.Empty)}. " +
                $"{a.Headline}" + lost,
                next));
        }

        List<string> heldNow = AfterAction.HeldNow();
        return ($"Hard Fighting Before {x.Target}", P(
            $"After the bloodiest fighting of the war so far, the second phase of {ZilleCampaign.OperationCodename} stalled short " +
            $"of {x.AimPlaces}. " +
            a.Headline + lost,
            heldNow.Count > 0
                ? $"{Cap(Places(heldNow))}, seized earlier in the campaign, {(heldNow.Count > 1 ? "remain" : "remains")} firmly " +
                  $"in Rizian hands. {x.Target} will yield in due course, and the Royal Herald stands sure of it."
                : "Already the General Staff is laying out the final phase, and the Royal Herald faces it with full confidence " +
                  "in our arms."));
    }

    // ---- Mark Farus' column: one series, each piece following on from the last

    private static (string, string) FarusColumn(PhaseNews x)
    {
        const string By = "Mark Farus, From the Frontlines: ";
        string bastos = "Captain Ilario Bastos of the Royal Army";
        AfterAction a = x.A;
        string fate = x.Cost switch
        {
            2 => "Two days ago, stretcher-bearers carried Bastos out of the line with a shell splinter in his shoulder. Through " +
                 "clenched teeth he told me to write that he would be back. The field surgeons shake their heads; for once, I " +
                 "am taking the captain's word over theirs.",
            1 => "Bastos lost his sergeant in the last week, a man who had served with him since they were boys in Sallabes. He told me so " +
                 "in one sentence, and then talked about the weather.",
            _ => "Bastos has been promoted. He took the dispatch with one curt nod, tucked it into his coat, and went straight " +
                 "back to his maps.",
        };
        string reservists = PhaseNews.Decree("BrenasReserves")
            ? " Fresh reservists from Brenas have filled out his company, weather-beaten miners and farmers in their thirties " +
              "who grouse about the boots, the rations and the mud, and never utter a word against the fighting."
            : string.Empty;
        // Cities won elsewhere on the line while Bastos' company was held up.
        string elsewhere = x.Gain && !x.Won && !x.Partial
            ? $" Down the line, other companies {a.TookWords(true)}, and the men stuck in these trenches chew over that news far " +
              $"more than does them any good."
            : string.Empty;
        string lostLine = x.Loss
            ? $" When the field telephone crackled with word that {Join(a.CitiesLost)} {Was(a.CitiesLost)} fallen, the dugout went " +
              $"dead quiet and stayed that way for a long spell."
            : string.Empty;

        if (x.Early)
        {
            return (By + "Faster Than Anyone Planned", P(
                $"The officers I mess with had sketched {(x.P == 1 ? "two more phases" : "a third phase")} across their maps in " +
                $"thick red pencil. At dawn they rolled those sheets tight and stowed them. Across the field, the Wehzek rifles " +
                $"fell silent, and their officers stepped out waving a white tablecloth lashed to a broom handle.",
                $"{bastos}, whom I first met on the Mave Nortus platform the night war broke out, watched them come with his hands " +
                $"shoved deep in his pockets. \"I told you they had forgotten how to be afraid,\" he said quietly. \"Well. They " +
                $"remembered.\""));
        }

        // An early end (the army destroyed) makes Phase I or II the last: it goes to the final-phase texts below.
        if (x.P == 1 && !x.Final)
        {
            return x.Won
                ? (By + "The Harbor at Dawn", P(
                    "My last dispatch went out from the Mave Nortus platform, where a Royal Army captain glanced at his watch " +
                    "and told me the Wehzeks had forgotten fear. That captain is Ilario Bastos. This morning I walked beside him " +
                    "down to Zille's harbor while he carried his helmet loose in one hand, breathing in the sea air.",
                    "Smoke still hangs low in the old town's alleys. An elderly woman pressed a loaf of bread into the first soldier's " +
                    "arms and clung to his sleeve, refusing to let go. Across the lane, behind the bolted shutters of the Wehzek " +
                    "houses, not a shadow stirred." + lostLine,
                    "Bastos reckons his men earned a full night's sleep and will get half of one. Soon the army moves on, and " +
                    "I go with it."))
                : (By + "Within Sight of the Harbor", P(
                    $"From the ridge where I am scribbling this dispatch, the iron cranes of Zille harbor rise above the mist. " +
                    $"I have stared at them for a solid week. {bastos}, the same officer I met on the Mave Nortus platform the " +
                    $"night war began, insists they sit closer than they look. He tells me that every single morning.",
                    (x.Cost >= 1
                        ? "The river forts refused to yield. Twice his company charged into them, and twice it came back thinner " +
                          "in the ranks. Nobody around the campfires brings it up, and nobody thinks of anything else."
                        : "The river forts held fast, and the Staff called off the push before it turned into slaughter. The enlisted " +
                          "men grumble that they were pulled back too soon. Their officers, who looked down those gun slits up " +
                          "close, say nothing of the kind.") + elsewhere + lostLine,
                    "Not a man on this hill speaks of going home. Every word is of the next try."));
        }

        if (x.P == 2 && !x.Final)
        {
            if (x.Carried && x.ZilleAim)
            {
                return x.Won
                    ? (By + "Zille, at Last", P(
                        "The cranes I watched for a month from the hill above the river are behind me now. I walked under them this " +
                        $"morning with {bastos}, who said nothing at all for the length of the quay and then laughed out loud.",
                        "Two rounds of shellfire have torn up the old town, and the splintered roofs show it. Along the waterfront, " +
                        "a boy trailed our column, asking every soldier he passed for word of his father, who joined the Rizian " +
                        "volunteers in the spring." + reservists,
                        "Regular readers may recall that I promised them a dispatch from Zille. Better to make good on that vow " +
                        "late than break it altogether."))
                    : (By + "The Same Hill", P(
                        "I am filing again from last month's hill, above the same river, staring down at those same harbor cranes. " +
                        "The men have christened this ridge the balcony: the finest view of the war, and not a single comfort " +
                        "to go with it." + elsewhere,
                        fate + reservists + lostLine,
                        "A third push is coming. Our men know it, the Wehzeks across the water know it, and through the dark hours " +
                        "both sides lie awake listening to the scrape of each other's shovels."));
            }

            if (x.Info.Id == Objective.Wall)
            {
                return x.Won
                    ? (By + "The Miners Come Up", P(
                        $"Back on the Zille docks, {bastos} warned me the high ground would break our backs. He was half right: " +
                        $"the climb up the valley road nearly tore the lungs out of us, yet once we crested the ridge, Auremina " +
                        $"simply swung wide its gates.",
                        Variables.GetBool(CityEvents.Flag("Auremina_MinersFreed"))
                            ? "Still in their helmets and soot-streaked lamps, the miners climbed from the shafts, squinting hard " +
                              "at the daylight. More than a few asked for rifles before they asked for bread."
                            : "Rizian sentries now stand posted at the refinery gate. From the pit heads, the miners stare back " +
                              "in silence, taking the measure of what sort of masters we mean to be.",
                        fate + reservists + lostLine,
                        x.Next != null && x.Next.Contains("Nanta")
                            ? "Tucked inside Bastos's helmet liner sits a fresh map, creased hard along the coast road to Nanta."
                            : "Inside Bastos's helmet liner sits a fresh map. So far, he is keeping it to himself."))
                    : (By + "Mud in the Gold Hills", P(
                        $"The valley road to Auremina has churned into a knee-deep ditch of mud, and we have lived in it for three " +
                        $"weeks straight. {bastos}, who walked into Zille harbor beside me last month, has not worn a dry sock " +
                        $"since." + elsewhere,
                        fate + reservists + lostLine,
                        "From our highest ridge, a thin ribbon of smoke rises off the refinery chimneys of Auremina. Bleak as " +
                        "it looks, that distant smudge is the nearest thing to a promise this column can spare."));
            }

            // The ports (or any other aim): the coast road.
            if (x.Won || x.Partial)
            {
                List<string> took = x.Won ? a.AimStart : a.AimTaken;
                return (By + "The Coast Road", P(
                    $"Leaving the hills, {bastos} swore the coast would be gentler going. It was not. Wehzek shore guns pounded " +
                    $"us down the coast road into {Places(took)}, and we stumbled onto the quays at dusk." +
                    (x.Short ? $" Across the dark bay, {Place(a.AimMissed[0])} remains Wehzek; after nightfall we can still see " +
                               $"its lights." : string.Empty),
                    fate + reservists + lostLine,
                    "Bastos claims the salt air will revive the men. He has not closed his own eyes in three days."));
            }

            return (By + "Salt Wind on the Coast Road", P(
                $"Pinned tight between the surf and sheer cliffs, the coast road to {x.Target} sits zeroed in by Wehzek batteries " +
                $"from both ends. {bastos} spent this entire phase flattened in a drainage ditch beside the gravel." + elsewhere,
                fate + reservists + lostLine,
                $"From our furthest headland, through the salt spray, the harbor of {(x.A.AimMissed.Count > 0 ? x.A.AimMissed[0] : x.Target)} " +
                $"looms into view. It is the closest promise this column can offer."));
        }

        // the final phase (Phase III, or an earlier phase after which the army could fight no more)
        bool lastPhase = x.P >= ZilleCampaign.LastPhase;
        string lull = x.Held
            ? "For a whole quiet month, while His Majesty held the army on the leash, the guns slept and Bastos wore down pencils " +
              "writing letters home. "
            : string.Empty;
        if (x.Liberated)
        {
            string port = a.CitiesTaken.Contains("Nanta") ? "Nanta" : a.CitiesTaken.Contains("Isor") ? "Isor" : null;
            return port != null
                ? (By + $"The Last Ferry Out of {port}", P(
                    lull + $"This afternoon I watched the last Wehzek ferry pull out of {port}, riding low in the swell, her decks " +
                           $"crowded with soldiers who never looked back. Along the quay our men stood silent, and nobody cheered " +
                           $"until her stern cleared the harbor mouth.",
                    fate,
                    $"I began this column on a railway platform at Mave Nortus. I end it on a quay at {port}. In between, {bastos} and his men " +
                    "walked the length of Zille, and I followed them as I promised I would."))
                : (By + "The Last Garrison", P(
                    lull + $"This afternoon I watched the final Wehzek garrison file out of {Places(a.CitiesTaken)}, rifles slung " +
                           $"muzzle-down, toward the trucks bound for the ports. Our soldiers lined the road in quiet rows, and " +
                           $"not a single cheer went up until the last truck turned the bend.",
                    fate,
                    $"I began this column on a railway platform at Mave Nortus. I end it in {Join(a.CitiesTaken)}. In between, {bastos} and his " +
                    "men walked the length of Zille, and I followed them as I promised I would."));
        }

        if (x.Divided)
        {
            if (x.Won && x.ZilleAim)
            {
                return (By + "Zille, in the Last Hour", P(
                    lull + (x.WonBack
                        ? "Once before we held the city of Zille, only to lose it again. In the dark hours the final assault went " +
                          "in to reclaim it, and by dawn Rizian colors snapped once more from the harbor cranes."
                        : x.HarborTries > 1 || lastPhase
                        ? $"It took {Words(Math.Max(2, x.HarborTries))} assaults to carry the city of Zille, and I stood witness " +
                          $"to every one. The final push went in under dark, and by first light Rizian flags flew from the harbor " +
                          $"cranes."
                        : "Under cover of night the assault on the city of Zille went in, and by dawn Rizian flags snapped from " +
                          "the harbor cranes.") +
                    " Too spent to cheer, most of the men simply slumped asleep where they sat.",
                    fate,
                    $"{Cap(Places(a.EnemyCitiesLeft))} {IsAre(a.EnemyCitiesLeft)} still beyond the wire, in Wehzek hands. That " +
                    $"tale belongs to another column, and likely a younger writer."));
            }

            if (x.Won || x.Partial)
            {
                List<string> took = x.Won ? a.AimStart : a.AimTaken;
                return (By + "The Last Push", P(
                    lull + (lastPhase
                        ? $"Zille already flew our flag before the final push began. That last drive carried {Places(took)}"
                        : $"Zille was already ours when {ZilleCampaign.PhaseWords(x.P)} opened. It seized {Places(took)}") + ", and I watched it from the road " +
                    "behind the lines. The men were too tired to celebrate. Most of them slept where they sat." + lostLine,
                    fate,
                    $"{Cap(Places(a.EnemyCitiesLeft))} {IsAre(a.EnemyCitiesLeft)} still across the line, out of reach. That chapter " +
                    $"waits for another column, and perhaps another correspondent to walk it."));
            }

            return (By + "Where the Line Runs", P(
                lull + $"{(lastPhase ? "The last phase is over" : "The fighting is over")}. {bastos} walked me to the stopping " +
                       $"place: a low stone wall cutting across a field outside {a.EnemyCitiesLeft.FirstOrDefault(x.Info.Towns.Contains) ?? a.EnemyCitiesLeft.FirstOrDefault() ?? x.Info.Towns[0]}, " +
                       $"our riflemen slumped on this side and Wehzeks on the other, close enough to hear the clink of each other's " +
                       $"cooking pots." + elsewhere,
                fate + lostLine,
                $"At our backs {IsAre(AfterAction.HeldNow())} {Places(AfterAction.HeldNow())}, which {(AfterAction.HeldNow().Count > 1 ? "are" : "is")} " +
                $"Rizian now. Across the wire {IsAre(a.EnemyCitiesLeft)} {Places(a.EnemyCitiesLeft)}, which {(a.EnemyCitiesLeft.Count > 1 ? "are" : "is")} " +
                $"not. By the fires, the men speak freely of the first and leave the second unsaid."));
        }

        return (By + (x.HarborTries > 1 ? "The River Again" : "Above the River"), P(
            lull + (x.HarborTries > 1
                ? "Once more I stand on the hill above the river where I watched the first attack on Zille unfold. "
                : "I am standing on the hill above the river where I watched our attack on Zille go in. ") +
            "Below, the harbor cranes still stand, and still in Wehzek hands. " + (x.HarborEverWon
                ? "Our troops walked beneath them once, only to be forced back out."
                : x.HarborTries > 1
                ? $"Our {Nth(x.HarborTries)} push broke apart in the very same streets as the {(x.HarborTries >= 3 ? "first two" : "first")}."
                : "The assault broke apart in the streets beneath them.") +
            elsewhere,
            fate,
            "At the start, I vowed to bring home the honest truth from the men doing the fighting. Here it is, plain and bitter: " +
            "no soldier could have given more, and still it was not enough."));
    }

    // ---- Geopolitico: foreign and dry; the front, then the markets, then the sea lanes

    private static (string, string) GeopoliticoPiece(PhaseNews x)
    {
        AfterAction a = x.A;
        string censor = x.Censored
            ? " Under its wartime censorship decree, Porte Drazon has declined to publish any casualty counts of its own."
            : string.Empty;
        string deserters = PhaseNews.Decree("DeserterSafeConduct")
            ? " Rizian wireless broadcasts dangling gold and safe passage before weary Wehzek conscripts appear to be finding " +
              "takers."
            : string.Empty;
        string losses = (x.BackLost.Count > 0 ? $" Counterattacking Wehzek units have reclaimed {Join(x.BackLost)}." : string.Empty) +
                        (x.OwnLost.Count > 0 ? $" Wehzek forces have crossed into Rizia to seize {Join(x.OwnLost)}." : string.Empty);
        string retaken = a.CitiesRetaken.Count > 0 ? $" Rizian units have likewise recaptured {Join(a.CitiesRetaken)}." : string.Empty;
        var portsLeft = new[] { "Isor", "Nanta" }.Where(c => !Variables.GetBool(ZilleOperation.CapturedVar(c))).ToList();
        string seaLanes = portsLeft.Count == 0
            ? "Agnolian shipping brokers note that Wehlen's supply ferries have run out of friendly harbors anywhere along the " +
              "Zille coast."
            : portsLeft.Count == 1
                ? $"According to Agnolian shipping brokers, Wehlen's supply ferries are now funneled into a lone surviving harbor " +
                  $"in the region, at {portsLeft[0]}."
                : "Agnolian shipping brokers report that Wehzek supply ferries continue to slip across the Strait of Kreleck under " +
                  "cover of dark.";

        if (x.Early)
        {
            return ("Wehzek Garrison in Zille Collapses", P(
                $"Both Rizian dispatches and neutral observers confirm that Wehzek troops in Zille have ceased fighting after a " +
                $"Rizian offensive took {Places(a.CitiesTaken)}. Field officers from the remaining Wehzek garrisons are reportedly " +
                $"already negotiating their surrender." + deserters,
                "The suddenness of the rout caught military analysts in Konstantium off guard; nearly all had penciled the campaign " +
                "in to drag on into the summer."));
        }

        if (x.Final)
        {
            if (x.Liberated)
            {
                var ports = a.CitiesTaken.Where(c => c is "Isor" or "Nanta").ToList();
                return ports.Count > 0
                    ? ("Strait Crossings Halted as Wehzek Ports Fall", P(
                        $"Rizian troops have captured {Places(ports)}, severing the final {(ports.Count > 1 ? "ports" : "port")} " +
                        $"keeping Wehlen's Zille garrison fed and armed. Agnolian shipping brokers confirm that for two days running, " +
                        $"not a single Wehzek hull has cleared the northern shore of the Strait of Kreleck." + censor,
                        "In Thornbourgh, marine underwriters have suspended all cover for vessels bound for the strait until further " +
                        "notice. Whether those sea lanes reopen under Rizian control or as contested waters now passes to the " +
                        "diplomats."))
                    : ("Last Wehzek Garrison in Zille Surrenders", P(
                        $"With the fall of {Places(a.CitiesTaken)} to Rizian troops, Wehlen's last organized garrison in the territory " +
                        $"has laid down its arms. Wraclawitz has already petitioned the Alliance of Nations to oversee the ferrying " +
                        $"of its soldiers back across the Strait of Kreleck." + censor,
                        "Marine underwriters in Thornbourgh have pulled all coverage for ships bound for the strait until further " +
                        "notice. Whether the shipping lanes reopen as Rizian or remain contested waters is now a question only " +
                        "diplomats can settle."));
            }

            if (x.Divided)
            {
                const string Stop = "Military analysts expect the front to freeze along its present lines. Neither army is thought " +
                                    "to have the strength left for another offensive before winter.";
                if (x.Won && x.ZilleAim)
                {
                    return ("Zille City Taken in Final Rizian Push", P(
                        $"Rizian forces have taken the city of Zille in the last phase of their offensive, " +
                        (x.WonBack
                            ? "weeks after losing it to a counterattack"
                            : x.HarborTries > 2 ? "after two failed attempts" : x.HarborTries == 2 ? "after a failed attempt" : "at the first attempt") +
                        $". {a.Headline}{retaken}{losses} Wehlen keeps {HeldByWehlen()}." + censor,
                        Stop));
                }

                if (x.Won || x.Partial)
                {
                    List<string> took = x.Won ? a.AimStart : a.AimTaken;
                    return ($"Rizia Ends Offensive With Gains {(x.Info.Id == Objective.Wall ? "in the Hills" : "on the Coast")}", P(
                        $"Rizian forces have taken {Places(took)} in the last phase of their offensive" +
                        (x.Short ? $", but not {Place(a.AimMissed[0])}" : string.Empty) +
                        $", while holding the city of Zille. {a.Headline}{retaken}{losses} Wehlen keeps {HeldByWehlen()}." + censor,
                        Stop));
                }

                return ($"Rizian Campaign Halts Short of {x.Target}", P(
                    $"Rizia's {(x.P <= 1 ? "month-long" : $"{Words(Math.Min(x.P, ZilleCampaign.LastPhase))}-month")} campaign in " +
                    $"Zille has ground to a halt short of {x.AimPlaces}" +
                    (x.Gain ? $", though its forces {a.TookWords(true)} in the last phase" : string.Empty) +
                    $". Wehzek forces still hold {HeldByWehlen()}, while Rizia keeps {HeldByRizia()}.{losses}" + censor,
                    portsLeft.Count > 0
                        ? "Agnolian shipping brokers note that Wehzek ferries still slip across the strait after dark, a clear " +
                          "signal that Wraclawitz has no intention of yielding what ground it kept."
                        : Stop));
            }

            string held = AfterAction.HeldNow().Count > 0 ? $" Rizia holds {HeldByRizia()}." : string.Empty;
            return ("Rizian Offensive Ends Without Zille City", P(
                (x.HarborEverWon
                    ? $"Rizia's final drive in Zille has closed short of its prize: the city of Zille, seized earlier in the war " +
                      $"only to be lost to a Wehzek counterattack. {a.Headline}"
                    : $"Rizia's closing offensive in Zille has failed to crack Zille city, whose defenders have now thrown back " +
                      $"{Words(x.HarborTries)} Rizian {(x.HarborTries > 1 ? "attacks" : "attack")}. {a.Headline}") + held + losses + censor,
                "Among diplomats in Konstantium, talk has already moved past victory in Zille to a blunter calculation: which " +
                "capital blinks first and calls the war finished."));
        }

        if (x.P == 1)
        {
            if (x.Won)
            {
                return (x.Extra.Count > 0 ? $"Zille City and {Join(x.Extra)} Fall to Rizian Forces" : "Rizian Army Takes Zille City", P(
                    "Rizian forces have captured the city of Zille and its harbor" +
                    (x.Extra.Count > 0 ? $", and {Places(x.Extra)} with it," : string.Empty) +
                    $" in the opening phase of what the Rizian General Staff calls {ZilleCampaign.OperationCodename}. {a.Headline}{losses} " +
                    "Wehzek state radio has acknowledged \"tactical readjustments\" in the region." + censor,
                    "In Konstantium, the Alliance Security Committee convened for the second time in a month to pass another ceasefire " +
                    "appeal. Few delegates bothered to pretend they had the teeth to enforce it."));
            }

            return (x.Gain ? $"Rizia Seizes {Join(a.Gained)}, but Zille City Holds" : "Wehzek Garrison Holds Zille City", P(
                "The opening phase of Rizia's offensive in Zille has failed to take the city of Zille" +
                (x.Gain ? $", though Rizian forces took {Places(a.Gained)}" : string.Empty) +
                $". {a.Headline}{losses} Wehzek state radio calls it \"the beginning of the end of the King's adventure.\"" + censor,
                "Porte Drazon insists the campaign runs in several phases, with the next weeks away. In Konstantium's corridors, " +
                "however, diplomats are already floating the idea of freezing the front where it sits."));
        }

        if (x.Carried && !x.Gain)
        {
            return (x.ZilleAim ? $"Zille City Holds a {Cap(Nth(x.Tries))} Time" : $"{x.Target} Holds a {Cap(Nth(x.Tries))} Time", P(
                $"Rizia's {Nth(x.Tries)} drive against {x.AimPlaces} has broken down. {a.Headline}{losses}" + censor,
                $"With its sea lifeline across the Strait of Kreleck still uncut, Wehlen's garrison has now turned back {Words(x.Tries)} " +
                $"Rizian offensives, military observers note. Gold traders took the hint, bidding prices up for a fifth straight " +
                $"week."));
        }

        if (x.Carried && x.Won && x.ZilleAim)
        {
            return ("Zille City Falls at the Second Attempt", P(
                $"One month after their opening assault was thrown back, Rizian troops have entered the city of Zille. {a.Headline}{retaken}{losses}" + censor + deserters,
                (portsLeft.Count == 2
                    ? "With Zille's docks lost, Wraclawitz is down to the northern coastal ports to keep its garrison fed and " +
                      "armed. How long Wehlen can keep those quays open is now an open bet."
                    : portsLeft.Count == 1
                        ? $"With Zille's docks lost, Wehlen's entire lifeline in the region narrows to the single port of {portsLeft[0]}. " +
                          $"Few analysts are betting heavily on Wraclawitz holding it."
                        : "Losing Zille's harbor strips Wehlen of its last port in the region. What remains of its garrison in " +
                          "the hills now fights cut off.")));
        }

        if (x.Info.Id == Objective.Wall && x.Won)
        {
            return ("Auremina Mines Change Hands", P(
                "Rizian forces have taken Auremina and the gold mines around it, among the richest in South Merkopa" +
                (x.Extra.Count > 0 ? $", along with {Places(x.Extra)}" : string.Empty) +
                $". The price of gold fell in Thornbourgh and Ventrie City on the news, as traders bet that the mines will soon be working again.{losses}" + deserters,
                "Rizian Royal Gold, whose hill concessions predate the lease, offered no comment. Investors did not wait for one, " +
                "bidding its shares up a fifth before the afternoon closed." + censor));
        }

        if (x.Info.Id == Objective.Wall && !x.Gain)
        {
            return ("Gold Climbs as Rizian Advance Stalls", P(
                $"Rizian columns bound for the gold town of Auremina have bogged down in the hills. {a.Headline}{losses} With the " +
                $"shafts still idle behind Wehzek lines, bullion climbed in Thornbourgh for a third straight week." + censor,
                "Shares in Rizian Royal Gold, whose old concessions remain locked behind Wehzek lines, took a steep hit. Most " +
                "analysts still expect Porte Drazon to try again before the season turns."));
        }

        if (x.Won || x.Partial)
        {
            List<string> took = x.Won ? a.AimStart : a.AimTaken;
            return (x.Short ? $"Rizian Forces Take {Join(took)}; {Join(a.AimMissed)} Holds" : $"Rizian Forces Take {Join(took)}", P(
                $"Rizian forces have taken {Places(took)} in the second phase of their offensive in Zille" +
                (x.Short ? $", but Wehzek troops still hold {Place(a.AimMissed[0])}" : string.Empty) +
                $". {a.Headline}{retaken}{losses}" + censor + deserters,
                seaLanes + " In Konstantium, diplomats are openly asking whether Wraclawitz can keep hold of what remains."));
        }

        if (x.Gain)
        {
            return ($"Rizia Short of {x.Target}, Captures {Join(a.Gained)}", P(
                $"Rizia's second Zille drive fell short of {x.AimPlaces}, though its troops managed to seize {Places(a.Gained)}. " +
                $"{a.Headline}{losses}" + censor,
                seaLanes));
        }

        return ($"Rizian Advance on {x.Target} Stalls", P(
            $"The Rizian drive on {x.AimPlaces} has ground to a halt. {a.Headline}{losses}" + censor,
            "Porte Drazon maintains that one final phase is still to come. Behind closed doors in Konstantium, however, envoys " +
            "are already sketching a truce line along the current front."));
    }

    // ---- the Voice of Rizia: critical and humane; the cost, a soldier's letter, the families

    private static (string, string) VoicePiece(PhaseNews x)
    {
        AfterAction a = x.A;
        string toll = x.Censored
            ? "Royal censors blacked out the casualty count before we went to press. They left us one line: the hospital trains " +
              "are packed."
            : $"{Cap(x.Toll)} of our soldiers now sit on the rolls of the dead, wounded or missing.";
        bool intern = PhaseNews.Decree("InternWehzeks"), protect = PhaseNews.Decree("ProtectWehzeks"), pensions = PhaseNews.Decree("VeteransPensions");
        string town = HomeTown(x);
        string lostLine = x.OwnLost.Count > 0
            ? $" Worse still, {Join(x.OwnLost)}, on our own side of the border, {(x.OwnLost.Count > 1 ? "have" : "has")} Wehzek " +
              $"soldiers patrolling {(x.OwnLost.Count > 1 ? "their" : "its")} streets."
            : x.BackLost.Count > 0
                ? $" Worse, {Join(x.BackLost)}, already toasted as won by the palace, {Was(x.BackLost)} been lost all over again."
                : string.Empty;

        if (x.Early)
        {
            return ("Over Sooner Than Feared", P(
                $"The Wehzek garrison in Zille has broken, and the war may end sooner than anyone dared hope. {toll} The Voice of Rizia is " +
                "glad, and will say so plainly.",
                "Still, a quick war buries its dead all the same. A telegram delivered in a month of victory weighs no less in " +
                "a grieving family's hands."));
        }

        if (x.Final)
        {
            string pension = pensions
                ? "At least the Crown put pensions for the wounded and the widows on paper. We will be watching to see whether " +
                  "the money actually reaches them."
                : "Still no law feeds the widows or the wounded who will never work again. The Voice of Rizia asks how long the " +
                  "palace means to make them wait.";
            if (x.Liberated)
            {
                return ("The Boys Who Will Not See It", P(
                    $"Wehlen's final garrison in Zille has laid down its arms. {toll}",
                    "Some fell among the very last casualties of the campaign, leaving their families to read of the triumph and " +
                    "of their sons' deaths on the exact same morning.",
                    pension));
            }

            if (x.Divided)
            {
                return ("The Last Lists", P(
                    $"The closing act of the King's campaign has run its course. {toll} Yesterday the Ministry of War pinned the " +
                    $"final casualty sheets to the palace railings, leaving a lone clerk beside them all afternoon to field questions. " +
                    $"He had very few to give." + lostLine,
                    pension));
            }

            bool heldAny = AfterAction.HeldNow().Count > 0;
            return (x.K <= 1 ? "One Phase, No Zille" : $"{Cap(Words(x.K))} Phases, No Zille", P(
                (heldAny
                    ? "The King's grand offensive is finished, and the city he marched for never fell. "
                    : "The King's war ends right where it started, stalled outside the walls of Zille. ") + toll + lostLine,
                x.HarborEverWon
                    ? "Our troops took Zille once, only to lose it to a counterattack the palace never saw coming. The men who " +
                      "held those streets for weeks would like to know who was asleep at the map table."
                    : $"The men lost in this closing push died in a {Nth(x.HarborTries)} assault on a city that earlier failures " +
                      $"had already proved could not be taken like this.",
                pension));
        }

        if (x.P == 1)
        {
            return x.Won
                ? ("The Lists on the Railings", P(
                    $"The Crown has got its harbor. {toll} This morning the war's first casualty sheets were hung along the palace " +
                    $"railings, and not one face pressed against the iron looked like a citizen celebrating a triumph." + lostLine,
                    "For every banner hoisted over Zille, a family back in Brenas sits waiting on a telegram."))
                : ("Zille Was Supposed to Be the Easy Part", P(
                    $"Palace spokesmen promised Zille city would drop in the opening weeks. It is still standing. {toll} " +
                    (x.Gain ? $"Our troops took {Places(a.Gained)} instead, and the palace is already dressing it up as triumph. " : string.Empty) +
                    "The Crown calls it an opening phase. The families burying their sons call it the first funerals." + lostLine,
                    "How many more phases sit on the palace drawing board, and how many Rizian sons have the ministers budgeted " +
                    "for each one?"));
        }

        if (x.P == 2)
        {
            string home = intern
                ? "In his final letter, he wrote of the Wehzek neighbors who had lived in his village for thirty years, hauled " +
                  "off to the internment camp the week he left. \"Tell Mrs. Kowal I am sorry,\" he wrote. \"Make sure she knows " +
                  "it wasn't my doing.\""
                : protect
                    ? "In that last letter, he asked his mother to drop bread by the Wehzek family next door, where royal police " +
                      "now stand guard at the gate against Su Omina boys. \"Those people are not the enemy,\" he wrote. \"The " +
                      "enemy is up here with me, and he is just as cold.\""
                    : "In his final letter, he asks his mother to leave his room untouched, and to warn his little brother not " +
                      "to trust a word on the recruiting posters.";
            if (x.Carried && x.ZilleAim && (x.Won || !x.Gain))
            {
                return x.Won
                    ? ("Zille, at Twice the Price", P(
                        $"On the second try, His Majesty finally got his city. {toll} Keep in mind that bill covers this month's " +
                        $"assault alone. The Voice of Rizia has not forgotten the first butcher's bill, and neither have the households " +
                        $"still paying it." + lostLine,
                        $"The night before he died on the river road, a Royal Army corporal posted a letter home to his mother " +
                        $"in {town}. " + home))
                    : ("The Same River, the Same Graves", P(
                        $"A {Nth(x.Tries)} straight month of sending Rizian soldiers up the river road to Zille, and a {Nth(x.Tries)} " +
                        $"straight month of watching them halted cold. {toll}" + lostLine,
                        $"One corporal who never walked back down that road wrote to his mother in {town} the night before. " + home));
            }

            if (x.Info.Id == Objective.Wall && (x.Won || !x.Gain))
            {
                return x.Won
                    ? ("A Letter from the Gold Hills", P(
                        $"On the eve of the Auremina push, a Royal Army corporal sat down to write to his mother in {town}. By " +
                        $"sunrise he was dead, a single mile short of the town his regiment claimed. " + home,
                        $"Auremina belongs to the Crown now, mines and all. {toll} You can wager the gold reaches Porte Drazon " +
                        $"ahead of the coffins." + lostLine))
                    : ("A Letter from the Valley Road", P(
                        $"From the stalled line along the valley road beneath Auremina, a Royal Army corporal wrote home to his " +
                        $"mother in {town}. " + home,
                        $"{toll} Auremina still flies the Wehzek flag. Palace clerks file this away as a phase; we should like " +
                        $"to hear their word for the next one." + lostLine));
            }

            if (x.Gain)
            {
                List<string> got = x.Won ? a.AimStart : x.Partial ? a.AimTaken : a.Gained;
                string still = x.Won || (x.Partial && !x.Short) ? string.Empty : $"{Cap(Places(x.Partial ? a.AimMissed : a.AimStart))} {(x.Partial ? IsAre(a.AimMissed) : x.Is)} still Wehzek. ";
                return ($"The Price of {Join(got)}", P(
                    $"A Royal Army corporal wrote home to his mother in {town} on the eve of the drive against {Places(got)}. Morning " +
                    $"found him dead a mile outside the {(got.Count > 1 ? "towns" : "town")} his regiment won. " + home,
                    $"{Cap(Places(got))} {IsAre(got)} ours now. {toll} {still}Palace ministers call this progress. The families " +
                    $"paying for it would like to see the rate of exchange." + lostLine));
            }

            return ("A Letter from the Coast Road", P(
                $"A Royal Army corporal wrote to his mother in {town} from the stalled front along the road beneath {x.Target}. " + home,
                $"{toll} {Cap(x.AimPlaces)} {x.Is} still flying Wehzek colors. The Crown shrugs and calls it a phase; Rizia is " +
                $"waiting to hear its name for the next." + lostLine));
        }

        return ("The Last Phase", P(toll, "Once the guns fall silent, the Voice of Rizia will tally the bill."));
    }

    // ------------------------------------------------------------------ operations: reports from home and abroad

    /// <summary>
    /// Reports filed after each phase on the map tokens. Each country speaks only when it has something new to say: the first
    /// phase brings the first reactions, the second a different concern, and the final phase is left to the war-end coverage
    /// (<see cref="PublishWarEnd"/>), apart from what only that phase brings.
    /// </summary>
    public static void OperationReports(int k, ObjectiveInfo info, bool won, AfterAction a)
    {
        PhaseNews x = ReadPhase(k, info, won, a);
        string key = $"Operation{k}";
        HomeFrontReport(x, key);
        StaffReport(x, key);
        BorderReports(x, key);
        TakenCityReports(x, key);
        if (x.Final)
        {
            return;     // the war-end coverage speaks for Wehlen, Rumburg, Arcasia and Contana
        }

        WehlenReport(x, key);
        RumburgReport(x, key);
        ValgslandReport(x, key);
        ArcasiaReport(x, key);
        ContanaReport(x, key);
        LespiaReport(x, key);
    }

    private static void HomeFrontReport(PhaseNews x, string key)
    {
        string toll = x.A.PlayerDeadMen;
        switch (x.P)
        {
            case 1:
                Report(key + "_HomeFront", SuzerainTokenName.RiziaCityPorteDrazon,
                    x.Censored ? "Casualty Lists Delayed" : "Casualty Lists Posted in Porte Drazon", P(
                    x.Censored
                        ? "The Ministry of War announced that casualty lists from the opening phase will be posted \"once the " +
                          "General Staff has reviewed them.\" Families who gathered at the palace railings to read them were sent " +
                          "home."
                        : $"The Ministry of War has posted the war's first casualty lists on the railings of the Royal Palace. " +
                          $"They name {toll} men of the Royal Army killed, wounded or missing.",
                    x.Gain
                        ? $"Crowds read the lists in silence, then cheered when news of {Join(x.A.Gained)} was read aloud from the palace steps." +
                          (x.OwnLost.Count > 0 ? $" They fell silent again at the news from {Join(x.OwnLost)}." : string.Empty)
                        : "The crowd outside was quiet and angry. Police intervened after a mother threw a stone at the palace " +
                          "gates.",
                    "Hospitals in Brenas have issued a call for blood donors and volunteers."));
                break;
            case 2:
                Report(key + "_HomeFront", SuzerainTokenName.RiziaCityPorteDrazon, "The Telegram Boys", P(
                    "The central post office in Porte Drazon has hired twenty additional telegram boys this month. Their bicycles " +
                    "are recognized on every street in the capital, and residents stop talking when one turns a corner.",
                    PhaseNews.Decree("FuelRationing")
                        ? "With private motoring restricted by fuel rationing, bicycles are nearly the only traffic on some streets. " +
                          "Local children have learned to distinguish the telegram boys from bakers' boys by the color of their " +
                          "caps."
                        : x.Gain && !x.Loss
                            ? "Shopkeepers report that the news from the front has loosened purses: the cafes are full again, and " +
                              (Variables.GetBool(EarlyT5.VarWarBonds)
                                  ? "the war bonds counter at the central bank had its busiest morning since the declaration."
                                  : "the collection boxes for the soldiers' families filled twice in one morning.")
                            : "Shopkeepers report that the cafes empty early now, with few patrons willing to remain out when " +
                              "the evening editions arrive."));
                break;
            default:
                Report(key + "_HomeFront", SuzerainTokenName.RiziaCityPorteDrazon, "The Capital Waits", P(
                    "News that the final phase of the operation had ended reached Porte Drazon during the night. In the morning, " +
                    "residents gathered on their own outside the Ministry of War, waiting for word of what the fighting had achieved.",
                    "In the sanctuaries, the evening prayers for the soldiers in Zille were read as usual. Several priests added a prayer " +
                    "for the end of the war, and nobody asked them to take it out."));
                break;
        }
    }

    private static void StaffReport(PhaseNews x, string key)
    {
        if (x.Final)
        {
            return;     // the General Staff's own dispatch sums the operation up
        }

        if (x.P == 1)
        {
            Report(key + "_Montaklar", SuzerainTokenName.RiziaCityMontaklar, "Prisoners Talk at " + CageTown(x), P(
                x.A.EnemyDead > 0
                    ? $"Intelligence officers at the prisoner cages in {(CageTown(x))} have spent the week questioning Wehzek soldiers " +
                      $"captured in phase one."
                    : $"Officers at {(CageTown(x))} have questioned the handful of Wehzek prisoners taken in phase one.",
                x.Tier switch
                {
                    "Strong" => "They are well fed, well shod and confident. Most crossed the strait in the past two months, and " +
                                "they say more reinforcements are coming.",
                    "Default" => "They report that convoys still get through, though less often than before, and that the newest " +
                                 "arrivals are reservists who have not held a rifle in years.",
                    "Strained" => "They complain of short rations and artillery shells issued by the dozen. Several asked whether " +
                                  "it is true that Rizian prisoners receive meat on Sundays.",
                    _ => "The prisoners are thin, and several arrived barefoot. One asked our interrogator for a cigarette, smoked " +
                         "half of it, and kept the remainder in his pocket for later.",
                }));
            return;
        }

        string convoys = x.Landed > 0
            ? $"Between phases, coastwatchers counted {x.Landed} Wehzek formation{(x.Landed > 1 ? "s" : string.Empty)} landing " +
              $"{(ZilleCampaign.Str(PhaseResume.VarLandedAt) is { Length: > 0 } at ? $"at {at}" : "near the ports")}. The Staff " +
              $"has marked them in red on the map and expects to encounter them in the final phase."
            : x.StraitShut
                ? "No reinforcements crossed the strait to the Wehzek garrison between phases. Staff maps of the northern ports " +
                  "show the same units as last month, with fewer men in each."
                : "Wehzek convoys crossed the strait at night between the phases. The Staff was unable to count them all.";
        Report(key + "_Montaklar", SuzerainTokenName.RiziaCityMontaklar, "The Staff Counts the Convoys", P(
            convoys,
            x.Next != null ? $"Plans for the final phase, against {x.Next}, are now on the General Staff's table." : "The General Staff awaits " +
                                                                                                                               "the King's orders."));
    }

    private static void BorderReports(PhaseNews x, string key)
    {
        if (x.OwnLost.Contains("Mave Nortus") && WorldSystems.Once("R_OpMaveNortusLost"))
        {
            Report(key + "_MaveNortus", SuzerainTokenName.RiziaCityMaveNortus, "Mave Nortus in Enemy Hands", P(
                "Mave Nortus has fallen to Wehzek forces. Residents unable to evacuate are sheltering in cellars, and refugees " +
                "on the road to Dapalle report enemy patrols searching houses for Rizian soldiers."));
        }
        // a town Wehzek troops took in an earlier phase and still hold: no hospital trains, no wall coming down
        else if (!x.OwnLost.Contains("Mave Nortus") && !x.Final && !Variables.GetBool(WarFlags.Occupied("Mave Nortus")))
        {
            if (x.P == 1)
            {
                Report(key + "_MaveNortus", SuzerainTokenName.RiziaCityMaveNortus, "The Wounded Come Home Through Mave Nortus", P(
                    $"Hospital trains from the {x.Target} front pass through Mave Nortus day and night. Local townswomen meet each " +
                    $"train with water, bread and clean bandages.",
                    "The schoolhouse is operating as a field hospital, and the sanctuary as a mortuary."));
            }
            else if (x.ZilleHeld && WorldSystems.Once("R_OpBorderWall"))
            {
                Report(key + "_MaveNortus", SuzerainTokenName.RiziaCityMaveNortus, "The Wall Comes Down at Mave Nortus", P(
                    "With the city of Zille back in Rizian hands, townspeople in Mave Nortus have begun dismantling the Wehzek " +
                    "border barrier by hand, stone by stone. An army unit has lent them a truck, and no permit has been requested.",
                    "Some of the stones are being set aside. A local schoolteacher is collecting them for a museum that does not " +
                    "yet have a building."));
            }
        }

        if (x.OwnLost.Contains("Jales") && WorldSystems.Once("R_OpJalesLost"))
        {
            Report(key + "_Jales", SuzerainTokenName.RiziaCityJales, "Jales Falls", P(
                "Jales has fallen to Wehzek troops, giving an enemy army its first Sudis Sea port on Rizian soil in a generation."));
        }
    }

    /// <summary>The first military government of each city taken: every city's own story, told once in the war.</summary>
    private static void TakenCityReports(PhaseNews x, string key)
    {
        foreach (string city in x.A.CitiesTaken)
        {
            if (!WorldSystems.Once($"R_OpTaken_{city}"))
            {
                continue;
            }

            (string title, string text) = city switch
            {
                "Zille" => ("Under the Golden Banner: Zille", P(
                    "Rizian military administration has been established in Zille city. Food is being distributed from army stores, " +
                    "and the old street signs, hidden in cellars for twenty-five years, are being restored.",
                    "Not all residents welcome the change. Wehzek families are packing what they can carry and heading toward " +
                    "the northern ports in hopes of passage across the strait. Military police have orders to prevent looting " +
                    "and reprisals.")),
                "Auremina" => ("The Pits of Auremina", P(
                    "Army administrators in Auremina report that local miners kept the pumps running through the fighting, preventing " +
                    "the deep galleries from flooding. Production could resume within weeks once engineers check the shafts for " +
                    "charges.",
                    "The families of the Wehzek overseers departed by the north road before our vanguard arrived. Their houses " +
                    "on the hill above the refinery stand empty, and the miners' children have already gained entry.")),
                "Isor" => ("Isor Goes Back to Sea", P(
                    "Under the escort of a Rizian patrol boat, Isor's fishing fleet put to sea this week for the first time since " +
                    "the war began. The cannery on the quay has reopened and is shipping its first tins south to supply the army.",
                    "Isor's Wehzek harbormaster stayed at his post and offered to keep the tide tables. For now, our officers " +
                    "have let him.")),
                "Nanta" => ("The Quays of Nanta", P(
                    "Rizian military administration has been established in Nanta, the port through which Wehlen supplied its " +
                    "Zille garrison nightly. Wehzek dockers who remained have been put to work clearing the quays for army pay.",
                    "The large seaside villas along the road out of town stand shuttered. In one of them, our officers report, " +
                    "a gramophone was still playing when they entered.")),
                _ => (null, null),
            };
            if (title != null)
            {
                Report($"{key}_Taken_{city}", WorldSystems.ZilleToken, title, text);
            }
        }
    }

    private static void WehlenReport(PhaseNews x, string key)
    {
        AfterAction a = x.A;
        string taken = Join(a.CitiesTaken);
        string held = a.AimMissed.FirstOrDefault() ?? a.EnemyCitiesLeft.FirstOrDefault() ?? x.Target;
        string onOurSoil = x.OwnLost.Count > 0
            ? $" Wehzek troops now hold {Join(x.OwnLost)}, on Rizian soil, and Smolak has vowed they will remain there."
            : string.Empty;
        if (x.P == 1)
        {
            Report(key + "_Wehlen", SuzerainTokenName.RiziaCountryWehlen, x.Taken ? "Smolak Vows Revenge" : "Smolak Claims Victory", x.Taken
                ? P($"In a radio address from Wraclawitz, President Wiktor Smolak vowed to retake {taken}. He said {(a.CitiesTaken.Count > 1 ? "their" : "its")} " +
                    $"defenders had fought \"with a courage the King's army will remember for a long time,\" and blamed the defeat " +
                    $"on \"the crowned bankers of Thornbourgh who arm Rizia.\"" + onOurSoil,
                    "\"Wehlen does not forget, and Wehlen does not forgive,\" Smolak said. Wehlen has since called up two more " +
                    "classes of reservists, and our agents report that Wehzek ports facing the Strait of Kreleck are operating " +
                    "around the clock.")
                : P($"President Wiktor Smolak has claimed victory at {x.Target}. In a radio address from Wraclawitz, he said the " +
                    $"King had promised his people {x.Target} \"and has given them coffins instead.\"" + onOurSoil,
                    "Smolak has toured the garrison and decorated the officers who held the line. Wehzek state radio is broadcasting " +
                    "the speech every hour."));
            return;
        }

        int heldCities = AfterAction.HeldNow().Count;
        Report(key + "_Wehlen", SuzerainTokenName.RiziaCountryWehlen, x.Taken ? "Smolak Dismisses His Generals" : "Smolak Visits the Front", x.Taken
            ? P($"Following the loss of {taken}, President Smolak has dismissed the commander of the Zille garrison and two of " +
                $"his staff. Wehzek radio announced their retirement \"for reasons of health,\" which our embassy in Sordland reads " +
                $"as a warning to the rest." + onOurSoil,
                x.Tier is "Strained" or "Starved"
                    ? "The new commander takes over a garrison short of every supply. Our agents report that his first order was " +
                      "to halve rations for the units furthest from the ports."
                    : "The new commander is a younger man from the coastal artillery, and our agents report that the ports are " +
                      "being fortified day and night.")
            : P($"President Smolak has crossed the strait to visit the Zille front, the first time he has done so since the war " +
                $"began. He was photographed in a trench outside {held}, sharing soup with the men who held it." + onOurSoil,
                (heldCities > 0
                    ? $"\"The King has bought {(heldCities == 1 ? "one city" : $"{Words(heldCities)} cities")} with his soldiers,\" " +
                      $"Smolak told them. \"He cannot afford another.\" "
                    : "\"The King has sent his army twice, and twice it has gone home lighter,\" Smolak told them. ") +
                "Wehzek radio has played the remark so often that it is now being sung, to a folk tune, in the beer halls of Wraclawitz."));
    }

    private static void RumburgReport(PhaseNews x, string key)
    {
        AfterAction a = x.A;
        if (x.P == 1)
        {
            if (x.Taken && !x.Won)
            {
                // Zille missed, another city taken.
                Report(key + "_Rumburg", SuzerainTokenName.RiziaCountryRumburg, "A Note from Thornbourgh", P("\"Romus,",
                    $"{Join(a.CitiesTaken)} but not Zille. My generals say that is the wrong way round, and I have told them that " +
                    $"a king who takes anything at all in his first month is doing better than most of theirs did.",
                    "Go back for the harbor. GRACE does not admire kings who stop halfway.",
                    "Beatrice\""));
                return;
            }

            Report(key + "_Rumburg", SuzerainTokenName.RiziaCountryRumburg, x.Won ? "A Note from Thornbourgh" : "Beatrice Writes After the Setback", x.Won
                ? P("\"Romus,",
                    "Thornbourgh is insufferable today. Everyone at court has suddenly become an expert on Zille harbor, including " +
                    "people who couldn't find it on a map last week. Well done. Truly.",
                    "Don't let it go to your head. A frightened Smolak will be twice as dangerous, and Contana will want to prove " +
                    "it hasn't backed a loser.",
                    "Beatrice\"")
                : P("\"Romus,",
                    "I've read the reports. It happens, even to better generals than yours, and I have told my ministers that " +
                    "anyone who says 'I told you so' within my hearing will be appointed ambassador to Galmland.",
                    "Catch your breath, then go back in. GRACE has no use for kings who stop halfway.",
                    "Beatrice\""));
            return;
        }

        bool embargo = SupplyWar.RumburgOilCut, halved = SupplyWar.RumburgOilHalved;
        bool saidNo = Variables.GetBool(SupplyWar.VarRumburgSaidNo);
        Report(key + "_Rumburg", SuzerainTokenName.RiziaCountryRumburg, x.Gain ? "Thornbourgh Takes Credit" : "Thornbourgh Counts Its Money", P(
            x.Gain
                ? $"The Rumburgian papers have covered {(x.Taken ? $"the fall of {Places(a.CitiesTaken)}" : $"the recapture of {Join(a.CitiesRetaken)}")} " +
                  $"as though Rumburgian soldiers had done it. One of them printed a map of the Zille front with a small Rumburgian " +
                  $"flag on every Rizian position."
                : $"The Rumburgian papers have covered our setback before {x.Target} on their inside pages, under headlines about " +
                  $"the price of coal.",
            saidNo
                ? "Our ambassador notes that Her Majesty's government has kept to what the Queen told the King: Rumburg is sending " +
                  "nothing more for Zille, and its ministers have stopped returning his calls on the subject."
                : embargo
                    ? "The Rumburgian embargo on Wehzek oil holds, and our ambassador hears that the Exchequer has begun to grumble " +
                      "about what it costs. \"A month more is a favor,\" one official told him. \"Two months is a policy.\""
                    : halved
                        ? "Rumburg still buys half the Wehzek oil it did before the spring. Our ambassador has asked about the " +
                          "other half, and was told the matter is \"under discussion between the two crowns.\""
                        : "Rumburg still buys Wehzek oil. Our ambassador has raised it again, and was told again that the matter " +
                          "is \"under discussion between the two crowns.\""));
    }

    private static string CageTown(PhaseNews x) => AfterAction.RearTown(x.OwnLost);

    /// <summary>Hegel on the day of the declaration, for Geopolitico: he announces the embargo (WorldEmbargo) unless vanilla's
    /// exclusions shield Rizia from it, and stands with Smolak either way. On the podium route he walked out behind the Wehzeks.</summary>
    private static string HegelOnTheDeclaration(bool balcony)
    {
        string where = balcony
            ? "told reporters in Konstantium"
            : "followed the Wehzek delegation out of the hall and told reporters on the steps";
        return WorldEmbargo.Exposed
            ? "Valgsland's Chancellor Emmerich Hegel answered within the hour. Valgsland and its partners in the Contanan Security " +
              "Pact, he announced, will cut off all trade with Rizia \"until the last Rizian soldier has left Zille.\" He called the " +
              $"King \"a thief with a crown on,\" then {where}: \"Wehlen does not stand alone. Mr. Toras will learn what that means.\""
            : "Valgsland's Chancellor Emmerich Hegel called the King \"a thief with a crown on\" and " + where +
              ": \"Wehlen does not stand alone. Mr. Toras will learn what that means.\"";
    }

    private static void ValgslandReport(PhaseNews x, string key)
    {
        bool soft = Variables.GetString(SupplyWar.VarValgslandCable) is "guarantee" or "mitz";
        bool softP1 = soft || Variables.GetString(SupplyWar.VarValgslandCall) == "yielded";
        if (x.P == 1)
        {
            Report(key + "_Valgsland", SuzerainTokenName.RiziaCountryValgsland, x.Taken ? "Valgsland Demands a Ceasefire" : "Valgsland Steps Up Aid", x.Taken
                ? P("Chancellor Emmerich Hegel demanded an immediate ceasefire and accused Rizia of \"butchering its way into a " +
                    "city it could never have won at the table.\" Valgsland, he declared, will ask the Security Committee for " +
                    "Alliance sanctions that bite for as long as a single Rizian soldier stands in Zille.",
                    softP1
                        ? "Our embassy notes that the Chancellor's statement was far shorter than usual, and the sanctions motion " +
                          "has not yet been tabled."
                        : "Valgslandian newspapers have begun calling the King \"the butcher of Zille.\" Our embassy expects the " +
                          "sanctions motion to fail, but narrowly.")
                : P("Chancellor Emmerich Hegel greeted our failed first attack with open delight. \"Aggression deserves to fail, " +
                    "and this one did,\" he told the press. \"The next one will fail harder.\" Valgsland, he pledged, will keep " +
                    "standing behind the people of Wehlen \"in their right to self-defense.\"",
                    softP1
                        ? "In private, our embassy hears, he has told his ministers to keep that support within the limits agreed " +
                          "with Porte Drazon."
                        : "In practice, Valgslandian ports are now openly handling Contanan arms shipments bound for Wehlen."));
            return;
        }

        Report(key + "_Valgsland", SuzerainTokenName.RiziaCountryValgsland, x.Gain ? "Hegel Offers to Mediate" : "Hegel Waits", P(
            x.Gain
                ? "Chancellor Hegel has offered Valgsland's good offices for talks between Rizia and Wehlen \"before the King " +
                  "runs out of provinces to conquer.\" Our embassy reads the offer as a sign that Wraclawitz has asked him for " +
                  "one."
                : $"Not a word has come out of Valgsland over our {(x.PrevGain ? "latest" : "second")} setback, and our embassy " +
                  $"has learned why. The Chancellor is waiting for the King to ask for a ceasefire, so that the whole Alliance " +
                  $"can watch Rizia ask. \"Let him bleed a little longer,\" one of his ministers was overheard saying.",
            soft
                ? "The arrangement reached with Valgsland earlier in the war is holding. Its ships are not carrying Contanan cargo."
                : "Valgish freighters are still carrying Contanan cargo to the Wehzek ports."));
    }

    private static void ArcasiaReport(PhaseNews x, string key)
    {
        if (x.P == 1)
        {
            Report(key + "_Arcasia", "Rizia_Faction_Event_ATO", x.Taken ? "Arcasia Watches the Gulf" : "Arcasia Calls for Talks", P(
                x.Taken
                    ? "The Arcasian Department of State has noted \"the change in the military situation in Zille\" and urged " +
                      "all parties to keep the Gulf of Moridia open to neutral shipping. Arcasian insurers have already raised " +
                      "rates for cargo bound for the region."
                    : "The Arcasian Department of State says events in Zille show \"the futility of a military solution,\" and " +
                      "called on Rizia and Wehlen to open negotiations under the Alliance of Nations without delay.",
                x.Taken
                    ? "Privately, our embassy hears that President Walker was pleased. A Contanan client has lost ground, and " +
                      "no Arcasian soldier had to fire a shot."
                    : "Our embassy hears that Arcasia is in no hurry to help either side, and is content to watch Contana spend " +
                      "money in Zille."));
            return;
        }

        bool protect = PhaseNews.Decree("ProtectWehzeks"), intern = PhaseNews.Decree("InternWehzeks");
        Report(key + "_Arcasia", "Rizia_Faction_Event_ATO", "Arcasia Asks About Civilians", P(
            "The Arcasian Department of State has asked Porte Drazon for assurances on the treatment of civilians in parts of " +
            "Zille now under Rizian military government, citing \"reports from the region that we take seriously.\"",
            intern
                ? "Our embassy says the internment of Wehzeks in Rizia has been noticed in Ventrie City, and that President Walker's " +
                  "advisers have begun to use the word \"camps\" in their briefings."
                : protect
                    ? "Our embassy has answered with the King's decree protecting Wehzek residents, and reports that the answer " +
                      "was well received. Ventrie City likes a government that can show its paperwork."
                    : "Our embassy has promised a full answer. It would like to know, from the palace, what that answer is."));
    }

    private static void ContanaReport(PhaseNews x, string key)
    {
        if (x.P == 1)
        {
            Report(key + "_Contana", "Rizia_Faction_Event_CSP", x.Taken ? "Contana Promises More Aid to Wehlen" : "Contana Celebrates", P(
                x.Taken
                    ? "In Kyow, the Central Committee says \"the temporary successes of the Rizian monarchy will not decide this " +
                      "war,\" and has promised more \"fraternal assistance\" to Wehlen until the aggressor is driven from Wehzek " +
                      "soil."
                    : "United Contana has hailed the defenders of Zille, who in the words of the Central Committee \"have shown " +
                      "the world that the age of kings is over.\"",
                "Our intelligence expects Contanan aid to Wehlen to grow. All of it must cross the Strait of Kreleck."));
            return;
        }

        Report(key + "_Contana", "Rizia_Faction_Event_CSP", x.StraitShut ? "Contanan Cargo Waits in Port" : "Contanan Advisers in Zille", P(
            x.StraitShut
                ? "Our intelligence reports that Contanan cargo bound for Wehlen is piling up in Valgish and Wehzek warehouses " +
                  "because it cannot be moved across the Strait of Kreleck. Kyow has begun to ask Wraclawitz, not very politely, " +
                  "what happened to the last shipment."
                : $"Contanan military advisers have been seen in {new[] { "Nanta", "Isor", "Auremina", "Zille" }.FirstOrDefault(c => !Variables.GetBool(ZilleOperation.CapturedVar(c))) ?? "Wraclawitz"}, " +
                  $"in Wehzek uniforms without insignia. Our intelligence believes they are artillery specialists, sent to help " +
                  $"the garrison make the most of what Kyow ships it.",
            x.Gain
                ? "Chairman Malenyev has said nothing in public about the latest Rizian advance. Our analysts read the silence " +
                  "as a decision not to send good money after bad."
                : "Contanan radio calls the latest Rizian setback \"a lesson for every throne in Merkopa.\""));
    }

    private static void LespiaReport(PhaseNews x, string key)
    {
        bool helps = WorldSystems.LespiaHelps;
        bool kept = Variables.GetString(AnDeclaration.VarLespianNote) == "kept";
        bool grievance = Variables.GetBool(SupplyWar.VarLespiaGrievance) || Variables.GetBool("RiziaDLC.MITZ_ScrewedOverLespia");
        bool withdrawn = Variables.GetBool(SupplyWar.VarLespiaWithdrawn);
        bool onStation = Variables.GetBool(SupplyWar.VarLespiaStrait) && !withdrawn;
        if (x.P == 1)
        {
            if (kept && !helps && !grievance && !withdrawn)
            {
                Report(key + "_Lespia", SuzerainTokenName.RiziaCountryLespia, "Lespia's Offer Stands", P(
                    "A Lespian diplomat has let our embassy know, very quietly, that Prime Minister Alvarez's offer of \"practical " +
                    "arrangements\" remains open. Lespian warships have been seen shadowing Wehzek convoys in the Sudis Sea."));
            }

            return;
        }

        if (grievance)
        {
            Report(key + "_Lespia", SuzerainTokenName.RiziaCountryLespia, "Lespia Counts Its Losses", P(
                "Lespian officials say Rizia has not kept its word, and that Prime Minister Alvarez keeps his own books. Lespian " +
                (onStation
                    ? "patrols in the Strait of Kreleck are described as routine, which our naval attaché takes to mean slow."
                    : "harbor officials are described as unhelpful to Wehzek tankers and to us alike."),
                "Our embassy has been told, politely, that sanctions against Rizia in the Security Committee are \"under consideration.\""));
        }
        else if (helps && !Variables.GetBool(SupplyWar.VarLespiaWithdrawn))
        {
            Report(key + "_Lespia", SuzerainTokenName.RiziaCountryLespia, "The Lespian Patrols Report", P(
                "The Lespian navy has sent our naval attache its log of the month in the Strait of Kreleck: convoys turned back, " +
                "cargoes \"held for inspection,\" and one Wehzek ferry escorted into Perla with its holds full of artillery shells.",
                "Prime Minister Alvarez has had the log delivered with his compliments. Our embassy expects the bill to follow."));
        }
        else if (kept && !helps && !withdrawn)
        {
            Report(key + "_Lespia", SuzerainTokenName.RiziaCountryLespia, "Perla Raises Its Price", P(
                "Lespian officials have let our embassy understand that Prime Minister Alvarez's offer still stands, but that " +
                "\"the situation has changed since it was made.\" Our ambassador takes this to mean that the price has gone up."));
        }
    }

    // ------------------------------------------------------------------ the supply war

    /// <summary>News for the <paramref name="n"/>th time a supply lever was pulled.</summary>
    public static void LeverNews(SupplyWar.Lever l, int n)
    {
        string k = $"{l}{n}";
        switch (l)
        {
            case SupplyWar.Lever.Embargo:
                Publish(k, "G", "Rumburg Cuts Off Wehzek Oil", P(
                    "Queen Beatrice's government announced that the Kingdom of Rumburg will cease buying Wehzek oil under an arrangement " +
                    "worked out with Rizia. Rizian gas and electricity will plug the shortfall, reportedly on terms Rizia's own " +
                    "treasury is bound to feel.",
                    "The blow lands at a perilous hour for Wehlen, which depended on Rumburg for a substantial share of its oil " +
                    "revenue. Economists in Konstantium reckon the Zille campaign is already draining Smolak's treasury faster " +
                    "than the state can refill it."));
                Report(k, SuzerainTokenName.RiziaCountryRumburg, "Rumburg Closes the Tap", P(
                    "Rumburg's Ministry of Trade has outlawed the purchase, landing and refining of Wehzek oil, effective immediately " +
                    "and without an end date. Every existing contract is frozen, and Thornbourgh assures its public that energy " +
                    "demand will be covered \"by our partners in the Guild of Royal Allies,\" meaning, of course, us.",
                    "Our embassy adds that the Queen's ministers grumbled about the price of Rizian gas for a full afternoon, " +
                    "until someone pointed out who would otherwise be paying for Smolak's convoys."));
                break;
            case SupplyWar.Lever.BffRaids:
                Publish(k, "RH", n == 1 ? "Wehzek Ports Ablaze: Smolak's Supply Lines Falter" : "Fresh Blows to Wehlen's Supply Ports", P(
                    "Blazes have broken out across Wehzek harbors on the Strait of Kreleck, stalling the convoys meant for Smolak's " +
                    "garrison in Zille. Predictably, Wehzek radio is blaming everyone except itself.",
                    "The Royal Herald will only observe that regimes which steal their neighbors' land rarely enjoy quiet nights " +
                    "in their own harbors."));
                Publish(k, "G", n == 1 ? "Explosions Rock Wehzek Ports; Bludish Freedom Front Claims Attacks" : "Bludish Freedom Front Strikes Again",
                    P(n == 1
                        ? "A string of explosions has battered piers and fuel depots in two Wehzek ports facing the Strait of " +
                          "Kreleck. Responsibility has been claimed by the Bludish Freedom Front, a militant organization outlawed " +
                          "in both Wehlen and Sordland."
                        : (n == 2 ? "For the second time since the war began" : $"After {Words(n - 1)} earlier raids") + ", Bludish Freedom Front fighters have struck a Wehzek port on the Strait " +
                          "of Kreleck, setting fire to a fuel depot and sinking a transport at its moorings.",
                      "Wehlen blames Rumburg for the weapons and Rizia for the orders, drawing a sharp rebuke from Sordland against " +
                      "\"any government that makes common cause with terrorists.\" Meanwhile, supply convoys for Zille have reportedly " +
                      "fallen behind schedule."));
                Publish(k, "V", n == 1 ? "Is the King Bankrolling Terrorists?" : "Bombs in the Harbors, Again", P(
                    "The Bludish Freedom Front bombs ports and kills dockworkers. It is outlawed in two countries. Yet Wehzek " +
                    "radio and several foreign papers now tell the world it is doing Rizia's dirty work in this war.",
                    "Not a word of denial has come from the palace. The Voice of Rizia asks plainly: what kind of victory is bought " +
                    "with bombs in civilian harbors?"));
                Report(k, SuzerainTokenName.RiziaCountryWehlen, "Fires in the Wehzek Ports", P(
                    $"Our agents confirm that the Bludish Freedom Front struck the Wehzek ports facing the strait{(n > 1 ? " once more" : string.Empty)}. " +
                    $"Supply ships burned at the quay, and the next convoys for Zille have been held back while the harbors are " +
                    $"searched.",
                    "Wehlen now accuses us openly. Sordland and Valgsland have joined in, and the Wehzek ambassador in Konstantium " +
                    "has asked the Security Committee to designate Rizia \"a sponsor of terror.\""));
                break;
            case SupplyWar.Lever.BffFighters:
                Report(k, SuzerainTokenName.RiziaCityMontaklar, n == 1 ? "Bludish Fighters Arrive in Montaklar" : "More Bludish Fighters in Montaklar", P(
                    "Two companies of Bludish Freedom Front fighters, brought in through Rumburg's contacts, arrived in Montaklar " +
                    "at night in covered trucks. They are hard men who know Wehzek tactics well, and they will fight under Rizian " +
                    "officers for Rizian pay.",
                    "Some of our officers are uneasy. One of them has asked the General Staff, in writing, who will answer for " +
                    "what these men do once they are in Zille."));
                Publish(k, "RH", n == 1 ? "Volunteers From the North Join the Fight for Zille" : "More Volunteers Answer Zille's Call", P(
                    n == 1
                        ? "Montaklar has welcomed two companies of seasoned foreign volunteers, men with bitter firsthand knowledge " +
                          "of Wehzek methods, who have signed on beneath Rizian officers. They march with us, the General Staff " +
                          "says, because our cause is theirs."
                        : "A second contingent of foreign volunteers has marched into Montaklar, and their officers report the " +
                          "men itching to reach the front.",
                    "The Royal Herald will not sully its pages with the slurs Wraclawitz radio hurls at them. Once they set foot " +
                    "in Zille, only one word matters: allies."));
                Publish(k, "V", n == 1 ? "Strange Allies in Montaklar" : "The King's Foreign Legion Grows", P(
                    "Locals in Montaklar report seeing foreign fighters in unmarked uniforms inside the army barracks, speaking " +
                    "Bludish. If they are what they plainly look to be, the King has welcomed a terrorist organization straight " +
                    "into the Royal Army."));
                break;
            case SupplyWar.Lever.RoyalNavy:
                Publish(k, "RH", n == 1 ? "Royal Navy Strikes in the Strait of Kreleck" : "The Navy Returns to the Strait", P(
                    "Under cover of darkness in the Strait of Kreleck, vessels of the Royal Navy fell upon a Wehzek convoy bound " +
                    "for Zille. Enemy transports went to the bottom and a Wehzek warship was left ablaze, though glory came dear: " +
                    "one of our own ships went down with many of her crew.",
                    "The Royal Herald bows to the sailors who gave their lives. Because of what they paid, fewer Wehzek guns will " +
                    "reach the front."));
                Report(k, SuzerainTokenName.RiziaCitySallabes, "The Fleet Returns to Sallabes", P(
                    "The squadron sent to the strait has returned to Sallabes one ship short. The town turned out to meet it in " +
                    "silence, and the harbor sanctuary rang its bell once for every man lost.",
                    "The Admiralty reports that Wehzek convoys now cross only on moonless nights, and fewer of them reach Zille."));
                break;
            case SupplyWar.Lever.Submarines:
                Report(k, SuzerainTokenName.RiziaCitySallabes, "Submarines on Patrol", P(
                    "Our submarines have returned from patrol in the Strait of Kreleck. Two Wehzek transports were torpedoed; " +
                    "the remaining vessels scattered and turned back. The Admiralty believes Wehzek captains now refuse to sail " +
                    "without destroyer escort, of which Wehlen has too few."));
                if (n % 2 == 0)
                {
                    Publish(k, "RH", "A Submarine Fails to Return", P(
                        "With profound sorrow, the Admiralty reports that one of His Majesty's submarines has failed to return " +
                        "from the Strait of Kreleck and must be given up as lost with all hands. In every sanctuary across Sallabes, " +
                        "the names of her crew will be read aloud."));
                }

                break;
            case SupplyWar.Lever.Lespia:
                Publish(k, "G", "Lespian Navy Closes the Strait of Kreleck", P(
                    "Lespian warships have started halting and searching Wehzek vessels in the Strait of Kreleck, citing \"security " +
                    "of navigation.\" Whatever the diplomats call it, the strait is now closed to Wehlen.",
                    Variables.GetBool(SupplyWar.VarLespiaLease)
                        ? "Diplomats say the price is the Rizian island of Caleqabiz, leased to Lespia for fifty years" +
                          (Variables.GetInt(WorldModifiers.CaleqabizRent) > 0 ? " for a modest rent" : ", rent-free") + ". Prime " +
                          "Minister Alvarez, asked whether fifty years was not rather long, said that \"Zille managed twenty-five.\""
                        : Variables.GetBool("ZilleWar.Lespia_Caleqabiz")
                        ? "In return, diplomats say, Lespia has secured naval rights on the Rizian island of Caleqabiz. Pressed " +
                          "about the bargain, Prime Minister Alvarez offered an easy smile and declined to comment."
                        : Variables.GetBool(SupplyWar.VarLespiaGasDeal)
                            ? "Diplomats say the bill was settled in gas: the bulk of the Aureus field's output pledged to LesPower " +
                              "at three Arcasian Liras per thousand cubic meters for as long as the field produces. Pressed on " +
                              "the deal, Prime Minister Alvarez remarked only that \"Lespia believes in free navigation, and in " +
                              "cheap energy.\""
                            : Variables.GetBool(SupplyWar.VarLespiaPaid)
                                ? "Diplomats put the bill at several billion guilders paid by Rizia for the service. Pressed on " +
                                  "the deal, Prime Minister Alvarez would say only that \"Lespia believes in free navigation, " +
                                  "and in being paid for it.\""
                                : "Nobody in the diplomatic corps can work out what Rizia traded in return. Asked about the deal, " +
                                  "Prime Minister Alvarez brushed it off as \"a gesture of friendship\" and steered the talk elsewhere."));
                if (Variables.GetBool("ZilleWar.Lespia_Caleqabiz"))
                {
                    bool lease = Variables.GetBool(SupplyWar.VarLespiaLease);
                    Publish(k, "V", "Caleqabiz: The Price of Lespian Friendship", P(
                        lease
                            ? "To pry Zille loose from one foreign power, the King has leased a Rizian island to another foreign " +
                              "navy for fifty years. We know how royal leases end. Twenty-five years ago it was Zille; this bargain " +
                              "runs twice as long."
                            : "To pry Zille loose from one foreign power, the King has thrown open a Rizian island to another " +
                              "foreign navy. We know how these favors end: twenty-five years ago, it was Zille."));
                    if (lease)
                    {
                        bool rent = Variables.GetInt(WorldModifiers.CaleqabizRent) > 0;
                        Publish(k, "RH", "Caleqabiz Lease Seals the Strait", P(
                            "Under a lease signed this week, the Lespian navy will maintain a pier and fuel depot at Caleqabiz" +
                            (rent ? ", and Lespia will pay the Crown a modest rent for the privilege" : "") +
                            ". In return, not a single Wehzek convoy will reach Zille unseen.",
                            "The Royal Herald notes that the island remains Rizian" +
                            (rent ? ", that its flag still flies over the governor's house, and that the rent will be paid in guilders."
                                : ", and that its flag still flies over the governor's house.")));
                    }
                }

                Report(k, SuzerainTokenName.RiziaCountryLespia, "Alvarez Delivers", P(
                    "The Lespian fleet is in the strait. Wehzek convoys are being turned back, or escorted into Lespian ports where their " +
                    "cargoes are \"inspected\" for weeks on end. Smolak has called it piracy on the radio. Alvarez has called it paperwork."));
                break;
        }
    }

    // ------------------------------------------------------------------ the end of the war

    private static void EndStatements(string kind)
    {
        bool won = kind == "victory";
        Report("End_Rumburg", SuzerainTokenName.RiziaCountryRumburg, "A Letter from Queen Beatrice", won
            ? P("\"Romus,",
                "You've done it. I'm told the crowds in Porte Drazon have been singing for two days, which seems excessive, but " +
                "I suppose you've earned it. GRACE will be sending its congratulations through the proper channels. These are " +
                "mine.",
                "Now comes the difficult part. Winning Zille was a war. Keeping it will be politics, and you have never been as " +
                "good at politics as you think. Come to Thornbourgh when it's over and I'll teach you.",
                "Beatrice\"")
            : kind == "divided"
                ? P("\"Romus,",
                    "Zille city and its harbor, and an armistice line drawn by tired generals. It is not what you promised the " +
                    "crowds, but it is a great deal more than your father ever got back, and nobody in Thornbourgh thought you " +
                    "would get this much.",
                    "Now hold on to it. An armistice is a promise to keep fighting later, made by people who hope they won't have " +
                    "to. Make sure Smolak is one of them.",
                    "Beatrice\"")
            : kind == "defeat"
                ? P("\"Romus,",
                    "I'm sorry. I mean that, which you'll know is rare. Rumburg will say all the proper things at the Alliance, " +
                    "and I will say some improper things in private about the generals who lost it for you.",
                    "Do nothing rash for a while. Thrones survive lost wars; they rarely survive a second one.",
                    "Beatrice\"")
                : Variables.GetBool(SupplyWar.VarRumburgWantsCeasefire)
                    ? P("\"Romus,",
                        "An end date. You did listen, after all. My ministers have stopped adding things up, which is the nearest they " +
                        "come to applause.",
                        AfterAction.HeldNow().Count > 0
                            ? $"{ZilleWar.Front.HeldWords} {(AfterAction.HeldNow().Count > 1 ? "are" : "is")} not what you promised " +
                              $"the crowds in Porte Drazon. {(AfterAction.HeldNow().Count > 1 ? "They are" : "It is")}, however, " +
                              $"more than your father managed. I would stop here if I were you, and I am very glad I am not."
                            : "Nothing is a long way from what you promised the crowds in Porte Drazon. I would still stop here " +
                              "if I were you, and I am very glad I am not.",
                        "Beatrice\"")
                    : P("\"Romus,",
                        "A ceasefire, then. Not a defeat, though scarcely a triumph either. Rumburg will call it statesmanship " +
                        "at the Alliance, and I shall keep a straight face when I say it.",
                        "Do nothing rash for a while. One can live with a line on a map; one rarely survives a second war over " +
                        "it.",
                        "Beatrice\""));

        Report("End_Arcasia", "Rizia_Faction_Event_ATO", won ? "Arcasia Accepts the New Map" : kind == "divided" ? "Arcasia Welcomes the Armistice" : "Arcasia Welcomes the Ceasefire", P(
            won
                ? "President Walker's office has taken note of the end of hostilities in Zille. Arcasia expects the Kingdom of Rizia to " +
                  "guarantee the rights and safety of the region's Wehzek population, and says it \"stands ready to help rebuild\" the " +
                  "region's economy."
                : kind == "divided"
                    ? "Arcasia has welcomed the armistice in Zille and described the new line as \"a basis for a lasting settlement,\" " +
                      "without stating on which side of it Zille city belongs."
                    : "Arcasia has welcomed the ceasefire in Zille and commended the Alliance of Nations for its part in bringing the " +
                      "fighting to an end.",
            won
                ? "\"Ready to help rebuild\" means Arcasian banks and Arcasian contracts. Our embassy expects the first offers " +
                  "within the month."
                : "Our embassy notes that Arcasia has not said a word about Zille's future, and does not intend to."));

        Report("End_Contana", "Rizia_Faction_Event_CSP", won ? "Contana Refuses to Recognize the Annexation" : kind == "divided" ? "Contana Rejects the Armistice Line" : "Contana Hails a Victory", P(
            won
                ? "United Contana has stated that it will never recognize the Rizian monarchy's annexation of Zille. The Contanan " +
                  "Security Pact has pledged to raise the issue at every session of the Alliance of Nations \"until justice is " +
                  "done.\""
                : kind == "divided"
                    ? "The Central Committee in Kyow has stated it will never recognize \"the occupation of Zille city\" and has " +
                      "promised Wehlen new guns for the line. The Contanan Security Pact describes the armistice as \"a pause " +
                      "imposed on a victim.\""
                : kind == "defeat"
                    ? "The Central Committee in Kyow has described our defeat in Zille as \"a victory for every free people,\" " +
                      "and pledged that the Contanan Security Pact will continue to stand with Wehlen."
                    : "The Central Committee in Kyow has called the ceasefire \"the first retreat of a crowned head in South Merkopa " +
                      "in a generation,\" and pledged that the Contanan Security Pact will back Wehlen until the line is removed.",
            won
                ? "Words, for now. Contana has lost its investment in Zille and is unlikely to commit further funds."
                : "Contanan advisers are now openly visible in Zille. Wehlen's patron has been repaid in prestige."));
    }

    public static void PublishWarEnd(string kind)
    {
        EndStatements(kind);
        switch (kind)
        {
            case "victory":
                // Zille is liberated, but a counterattack may have left Wehzek troops in a town on our side of the old border
                List<string> stillHeld = RizianOccupied();
                string stillLine = stillHeld.Count > 0
                    ? $" Only in {Join(stillHeld)}, on our side of the old border, do Wehzek troops still linger, and the army " +
                      $"already has orders to show them the door."
                    : string.Empty;
                Publish("End", "RH", "Zille Is Free!", P(
                    "Twenty-five years under a foreign flag are over at last. This morning the last Wehzek garrisons in Zille " +
                    "laid down their arms to the Royal Army, returning the region to the Kingdom of Rizia, and Wehzek ships are " +
                    "already ferrying them home across the strait." + stillLine,
                    "In every town across Brenas, the sanctuary bells are ringing out. His Majesty is expected in Zille within " +
                    "days."));
                Publish("End", "G", "Wehlen Concedes Zille as Garrison Surrenders", P(
                    "Wehlen's forces in Zille have capitulated to the Rizian army. President Smolak dismissed the loss as \"a " +
                    "temporary injustice,\" yet his government has already petitioned the Alliance of Nations to oversee the evacuation " +
                    "of Wehzek civilians.",
                    "The borders of South Merkopa have been redrawn at gunpoint, and more than one capital will be losing sleep " +
                    "over the precedent."));
                Publish("End", "V", "Victory, and the Bill", P(
                    "Zille is Rizian once more, and the Voice of Rizia will not pretend we are sorry to see it home. Yet the bill " +
                    "still waits: thousands of lives spent, a fortune the kingdom never had, and Zille's Wehzeks now citizens " +
                    "of ours as well. How we treat them next will settle whether we liberated Zille or merely conquered it."));
                Report("End_Victory", SuzerainTokenName.RiziaCityPorteDrazon, "The War Is Won", P(
                    (stillHeld.Count > 0
                        ? $"The General Staff reports that no Wehzek soldiers remain under arms in Zille. Wehzek troops still hold " +
                          $"{Join(stillHeld)} on the Rizian side of the old border. "
                        : "The General Staff reports that no Wehzek soldiers remain under arms on the Rizian mainland. ") +
                    "Military administration has been established in Zille until the Crown determines how the region is to be " +
                    "governed.",
                    "In Porte Drazon, crowds have remained in the palace square since the news broke."));
                break;
            case "divided":
                // The last phase of Northern Crown is over with Zille city Rizian and part of the region still Wehzek: the front
                // stops where the armies stand, and Alliance observers watch the line.
                Publish("End", "RH", "The Golden Banner Stays Over Zille", P(
                    $"Operation Northern Crown has reached its end. After {MonthsOfWar(ZilleCampaign.Phase)} of fierce combat, " +
                    $"the Royal Army firmly holds {HeldByRizia()}, and the artillery has gone silent along the ground our men won. " +
                    $"Alliance observers have taken up their posts, and peace talks with Wraclawitz lie ahead.",
                    $"\"What was taken back will not be given back,\" declared the palace. For its part, the Royal Herald has forgotten " +
                    $"neither {HeldByWehlen()} nor the brave men who fell for Zille."));
                Publish("End", "G", "Armistice Divides Zille", P(
                    $"After {MonthsOfWar(ZilleCampaign.Phase)} of war, fighting in Zille has frozen along the line of contact. " +
                    $"Rizian troops retain {HeldByRizia()}, while Wehlen holds {HeldByWehlen()}.{OccupiedLine()} Alliance observers " +
                    $"will patrol the divide until the two governments sit down to negotiate a treaty.",
                    "Naturally, both capitals are claiming the day. President Smolak insists the city is merely \"occupied, not " +
                    "lost,\" and at the Security Committee, Rizia's conduct is expected to be weighed well before any new line " +
                    "on the map."));
                Publish("End", "V", "Part of a Province, Full Price", P(
                    "The King got Zille city; he did not get Zille. The war he declared single-handed " +
                    (AnDeclaration.FromBalcony ? "from his palace balcony" : "in Konstantium") + " ends in an " +
                    "armistice, a ribbon of barbed wire cutting across the region, and casualty lists the Ministry of War is still " +
                    "tallying.",
                    "The palace will call this a triumph, and down on the harbor front it may almost pass for one. In the villages " +
                    "left on the wrong side of the wire, it looks like a border that moved a few miles and stayed put."));
                Report("End_Divided", SuzerainTokenName.RiziaCityPorteDrazon, "Armistice in Zille", P(
                    (ZilleCampaign.Phase >= ZilleCampaign.LastPhase
                        ? "With the last phase of Operation Northern Crown fought, the General Staff has advised that the army has reached the "
                        : "With the army too worn down to fight another phase of Operation Northern Crown, the General Staff has advised that it has reached the ") +
                    "limit of what it can take. The army holds the line of contact under Alliance supervision until a treaty is negotiated.",
                    $"Our troops hold {HeldByRizia()} and are digging in. Military administration remains in force in Zille city, " +
                    $"and army engineers have begun fortifying the new line."));
                Report("End_Wehlen", SuzerainTokenName.RiziaCountryWehlen, "Smolak Swears to Return", P(
                    "President Smolak has toured the new front outside Zille city and assured the garrison that the city \"will " +
                    "be Wehzek again before the next harvest.\" Wehzek reinforcements continue to cross the strait to man the " +
                    "line."));
                break;
            case "defeat":
                bool heldSome = AfterAction.HeldNow().Count > 0;
                Publish("End", "RH", "The Army Regroups", P(
                    heldSome
                        ? $"After punishing fighting in Zille, the General Staff has ordered our forces onto the defensive where " +
                          $"they stand. Our soldiers still hold {HeldByRizia()}, though the city of Zille remains out of reach. " +
                          $"The Royal Herald reminds its readers that Rizia's claim to Zille is no less just today than it was " +
                          $"yesterday."
                        : "After punishing fighting in Zille, the General Staff has pulled our forces back to defensive positions " +
                          "along the border. Even so, the Royal Herald reminds its readers that Rizia's claim to Zille stands " +
                          "just as firm today as it did yesterday."));
                Publish("End", "G", "Rizia's War in Zille Ends in Failure", P(
                    $"Rizia's campaign in Zille has collapsed, and fighting has stopped along the line of contact under the gaze " +
                    $"of Alliance observers. Wehlen retains the city of Zille{(heldSome ? $", while Rizian troops hold {HeldByRizia()}" : string.Empty)}.{(OccupiedLine())} " +
                    $"President Smolak has lost no time declaring victory, while the Security Committee prepares to weigh sanctions " +
                    $"against Rizia."));
                Publish("End", "V", "Who Answers for the Dead?", P(
                    "His Majesty declared this war alone, in a foreign capital, and it has ended in ruin. Thousands of our soldiers " +
                    "are dead, Zille is further from our reach than ever, and the world views Rizia as an aggressor too weak to " +
                    "win its own fight. Someone inside the palace must answer for it."));
                Report("End_Defeat", SuzerainTokenName.RiziaCityPorteDrazon, "The Guns Fall Silent", P(
                    "After our final operation failed, the General Staff advised that the war cannot continue. Fighting has ceased " +
                    "along the line of contact, and Alliance observers are on their way to monitor it. " +
                    (heldSome
                        ? $"Our troops are digging in around {HeldByRizia()}, while Wehlen retains the city of Zille."
                        : "Our troops are withdrawing to the border, while Wehlen retains Zille."),
                    "Angry crowds have gathered outside the Ministry of War."));
                Report("End_Wehlen", SuzerainTokenName.RiziaCountryWehlen, "Smolak Triumphant", P(
                    "President Smolak has toured Zille, appearing for photographs in Smolak Square with the garrison and stating " +
                    "that \"no Rizian soldier will ever set foot here again.\" Wehzek reinforcements continue to cross the strait."));
                break;
            default:
                // A ceasefire agreed on Smolak's telephone call (SupplyVoices) has its terms covered by SupplyNews ("The Price of
                // Quiet in Zille", "What Did the King Give Away?"): here only the Herald's version and the report.
                string smolakAnswer = Variables.GetString(SupplyWar.VarSmolakAnswer);
                bool byPhone = smolakAnswer is "accepted" or "countered";
                // A telephone ceasefire: SupplyNews publishes the Herald's piece under the same headline, so only the report follows.
                if (!byPhone)
                Publish("End", "RH", "The Guns Fall Silent in Zille", P(
                    "Acting on His Majesty's initiative, the Alliance of Nations has secured a ceasefire in Zille. Our soldiers " +
                    "stand fast on every inch of ground they won, and not a single post will be traded away at the peace table.",
                    WorldSystems.ZilleCityHeld
                        ? "The Golden Banner flies proud over the city of Zille today, and the Royal Herald trusts the rest of " +
                          "the region will follow it home, if not by the sword, then by the pen."
                        : "The Royal Herald trusts that His Majesty's steady patience will finish what our soldiers began."));
                // no Zille city in Rizian hands: the line runs along the old border, not through the region
                bool noneHeld = AfterAction.HeldNow().Count == 0;
                if (byPhone)
                {
                    Report("End_Ceasefire", SuzerainTokenName.RiziaCityPorteDrazon, noneHeld ? "Ceasefire on the Border" : "A Divided Zille", P(
                        noneHeld
                            ? $"Fighting in Zille ceased at midnight, as agreed by the King and President Smolak. The ceasefire " +
                              $"line runs close to the old border, with Wehlen holding every city in Zille.{(OccupiedLine())} Alliance " +
                              $"observers are on their way to monitor the line."
                            : "Fighting in Zille ceased at midnight, as agreed by the King and President Smolak. The ceasefire " +
                              "line runs through the region, and Alliance observers are on their way to monitor it. Families on " +
                              "either side are unable to cross.",
                        "Neither government calls this peace."));
                    break;
                }

                Publish("End", "V", "A Line on a Map", P(
                    "The war is over, or at any rate the shooting has stopped. The King asked for a ceasefire, and the very Alliance " +
                    "he declared war before was kind enough to oblige him.",
                    "Somewhere in Zille tonight, a line cuts between a family's house and its fields, watched day and night by " +
                    "soldiers of two armies. The palace calls this a pause. The families of our dead may have a blunter name for " +
                    "it."));
                Publish("End", "G", "Ceasefire in Zille", P(
                    "Rizia and Wehlen have agreed to a ceasefire under the supervision of the Alliance of Nations. The front lines are " +
                    (AfterAction.HeldNow().Count > 0
                        ? $"frozen where they stand, leaving Zille divided between the two armies: Rizia holds {HeldByRizia()}, and Wehlen keeps {HeldByWehlen()}."
                        : "frozen where they stand, and every city in the region is still in Wehzek hands.") + OccupiedLine()));
                Report("End_Ceasefire", SuzerainTokenName.RiziaCityPorteDrazon, noneHeld ? "Ceasefire on the Border" : "A Divided Zille", P(
                    noneHeld
                        ? $"Fighting has ceased along the Zille front. The ceasefire line runs close to the old border, with Wehlen " +
                          $"holding every city in Zille.{(OccupiedLine())} Neither government calls this peace."
                        : "Fighting has ceased along the Zille front. The ceasefire line runs through the region, and families " +
                          "on either side are unable to cross. Neither government calls this peace."));
                break;
        }
    }
}
