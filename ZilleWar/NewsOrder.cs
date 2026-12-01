using HarmonyLib;
using Il2Cpp;
using SuzerainModdingKit;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// Orders the stories this mod adds to each paper; the game's own stories are never touched.
///
/// How the game orders a paper (GameAssembly.dll, read from the disassembly): every enabled story has NewsProperties.Index;
/// EnableNews gives a story max(Index of that newspaper's stories) + 1, SortNewsByIndex numbers the turn's fixed-turn stories
/// when the panel opens, and NewsPanel.OnNewsCategoryChanged creates the articles of the turn from EntityDataManager.NewsData,
/// which is sorted by Index, highest first, on every read. So the highest Index is the top story.
///
/// Here, each paper's current-turn stories of ours swap the numbers they already hold among themselves: the war's big events
/// above other war news above minor items (<see cref="Tier"/>), a later "edition" (the stories of one event) above an earlier
/// one, and within an edition the most important story first (<see cref="Priority"/>). Vanilla stories keep their numbers, so
/// they sit wherever the game put them. An edition ends when the game moves to its next step or the player opens the papers.
/// </summary>
internal static class NewsOrder
{
    private const string Ours = "ZilleWar_News_";

    /// <summary>
    /// Our stories: war declaration 100; end of the war and the treaty 90; a phase's result 80; a city's capture 75; other war
    /// news 60; minor items (decree notices, society and color pieces) 20.
    /// </summary>
    public static int Priority(string name)
    {
        if (!IsOurs(name))
        {
            return 40;
        }

        int last = name.LastIndexOf('_');
        string key = last > Ours.Length ? name.Substring(Ours.Length, last - Ours.Length) : name.Substring(Ours.Length);
        if (key == "Declaration")
        {
            return 100;
        }

        if (key is "End" or "Treaty")
        {
            return 90;
        }

        if (key.StartsWith("Operation", StringComparison.Ordinal) && key.Length > 9 && key.Substring(9).All(char.IsDigit))
        {
            return 80;      // the phase's result ("Operation2"); Mark Farus' column on it ("Operation2_Farus") is other war news
        }

        if (key.StartsWith("City_", StringComparison.Ordinal))
        {
            return 75;
        }

        foreach (string minor in new[] { "Decree_", "VDec_", "SE_", "Fin_", "E4_Winery" })
        {
            if (key.StartsWith(minor, StringComparison.Ordinal))
            {
                return 20;
            }
        }

        return 60;
    }

    // ------------------------------------------------------------------ editions

    /// <summary>
    /// This turn's editions, kept with the save (a load mid-turn must not lump the turn's news back together):
    /// {"Turn":5,"Edition":3,"Step":2,"Viewed":false,"Stories":{"name":edition}}.
    /// </summary>
    internal const string VarEditions = "ZilleWar.News_Editions";

    private sealed class Editions
    {
        public int Turn { get; set; }
        public int Edition { get; set; }
        public int Step { get; set; } = -1;
        public bool Viewed { get; set; }
        public Dictionary<string, int> Stories { get; set; } = new(StringComparer.Ordinal);
    }

    internal static void Register() => Variables.Register(VarEditions);

    private static Editions Read(int turn)
    {
        string s = Variables.GetString(VarEditions);
        Editions e = null;
        if (!string.IsNullOrEmpty(s) && s != "nil")
        {
            try
            {
                e = System.Text.Json.JsonSerializer.Deserialize<Editions>(s);
            }
            catch (Exception ex)
            {
                Core.Log.Warning($"News editions unreadable: {ex.Message}");
            }
        }

        if (e == null || e.Turn != turn)
        {
            e = new Editions { Turn = turn };
        }

        e.Stories = new Dictionary<string, int>(e.Stories ?? new Dictionary<string, int>(), StringComparer.Ordinal);
        return e;
    }

    private static void Write(Editions e) => Variables.Set(VarEditions, System.Text.Json.JsonSerializer.Serialize(e));

    /// <summary>File a newly numbered story in the current edition, opening a new one after a step change or a look at the papers.</summary>
    private static bool File(Editions e, string name)
    {
        if (string.IsNullOrEmpty(name) || e.Stories.ContainsKey(name))
        {
            return false;
        }

        int step = GameState.CurrentStepNum ?? 0;
        if (e.Edition == 0 || e.Viewed || e.Step != step)
        {
            e.Edition++;
            e.Step = step;
            e.Viewed = false;
        }

        e.Stories[name] = e.Edition;
        return true;
    }

    /// <summary>The game numbered a story as it was switched on (EnableNews): it comes out in the current edition.</summary>
    internal static void Numbered(NewsData n)
    {
        try
        {
            int turn = GameState.CurrentTurnNum ?? 0;
            if (turn <= 0 || n == null || !IsOurs(n.NameInDatabase))
            {
                return;
            }

            Editions e = Read(turn);     // (EnableNews may set the story's TurnNo after numbering it: being numbered now is enough)
            if (File(e, n.NameInDatabase))
            {
                Write(e);
            }
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Filing a news story failed: {ex.Message}");
        }
    }

    /// <summary>The player has seen the papers: anything that comes out from now on is the next edition.</summary>
    internal static void Viewed()
    {
        try
        {
            int turn = GameState.CurrentTurnNum ?? 0;
            if (turn <= 0)
            {
                return;
            }

            Editions e = Read(turn);
            if (!e.Viewed && e.Edition > 0)
            {
                e.Viewed = true;
                Write(e);
            }
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Marking the papers seen failed: {ex.Message}");
        }
    }

    /// <summary>
    /// 3: the war's big events (the declaration, its end and the treaty, a phase's result, a city taken or lost and what the King
    /// did there); 2: the rest of the war news; 0: minor items. A newer story of ours never climbs over a bigger one of ours.
    /// </summary>
    public static int Tier(string name) => Priority(name) switch
    {
        >= 75 => 3,
        >= 60 => 2,
        >= 40 => 1,
        _ => 0,
    };

    /// <summary>
    /// Order our stories in this turn's papers. Only our own stories are touched: each paper's current-turn stories of ours swap
    /// the numbers they already hold among themselves, so every vanilla story keeps its number and its place, and no story the
    /// game has not numbered is given one. Safe to call at any time.
    /// </summary>
    public static void Apply()
    {
        try
        {
            int turn = GameState.CurrentTurnNum ?? 0;
            var list = EntityDataManager.NewsData;
            if (turn <= 0 || list == null)
            {
                return;
            }

            Editions editions = Read(turn);
            bool filed = false;
            var papers = new Dictionary<string, List<NewsData>>(StringComparer.Ordinal);
            foreach (NewsData n in list)
            {
                NewsProperties p = n?.NewsProperties;
                if (p == null || p.TurnNo != turn || p.Index < 0 || string.IsNullOrEmpty(p.Newspaper) || !IsOurs(n.NameInDatabase))
                {
                    continue;      // vanilla, another turn's, or not out yet
                }

                if (!papers.TryGetValue(p.Newspaper, out List<NewsData> paper))
                {
                    papers[p.Newspaper] = paper = new List<NewsData>();
                }

                paper.Add(n);
                filed |= File(editions, n.NameInDatabase);     // numbered without EnableNews (or before this build): out now
            }

            if (filed)
            {
                Write(editions);
            }

            var ours = new Dictionary<string, int>(StringComparer.Ordinal);
            int moved = 0;
            foreach (List<NewsData> paper in papers.Values)
            {
                // The numbers our stories already hold, handed out again lowest to highest: by tier, then edition (oldest first),
                // then priority. Ties keep the game's order (the later-enabled story above).
                var pool = paper.Select(n => n.NewsProperties.Index).OrderBy(i => i).ToList();
                var ranked = paper.OrderBy(n => Tier(n.NameInDatabase))
                    .ThenBy(n => editions.Stories.TryGetValue(n.NameInDatabase, out int ed) ? ed : int.MaxValue)
                    .ThenBy(n => Priority(n.NameInDatabase)).ThenBy(n => n.NewsProperties.Index).ToList();
                for (int i = 0; i < ranked.Count; i++)
                {
                    NewsData n = ranked[i];
                    if (n.NewsProperties.Index != pool[i])
                    {
                        n.Index = pool[i];     // the property setter records it in the save, as the game's own EnableNews does
                        moved++;
                    }

                    ours[n.NameInDatabase] = pool[i];
                }
            }

            NewsWire.SetArchivedIndexes(ours);
            if (moved > 0)
            {
                Core.Log.Msg($"News order: {moved} of our stor{(moved == 1 ? "y" : "ies")} reordered among themselves (vanilla untouched; {editions.Edition} edition(s) this turn).");
            }
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Ordering our news failed: {ex.Message}");
        }
    }

    private static bool IsOurs(string name) => name?.StartsWith(Ours, StringComparison.Ordinal) == true;
}

/// <summary>
/// A paper's tab is being shown: SortNewsByIndex has just numbered this turn's fixed-turn stories; put our stories in order
/// among themselves before the articles are created. The player has now seen this edition: later news starts the next.
/// </summary>
[HarmonyPatch(typeof(NewsPanel), nameof(NewsPanel.SortNewsByIndex))]
internal static class Patch_NewsPanel_SortNewsByIndex
{
    private static void Postfix()
    {
        NewsOrder.Apply();
        NewsOrder.Viewed();
    }
}

/// <summary>A story was just switched on and numbered (EnableNews): note the edition it came out in.</summary>
[HarmonyPatch(typeof(NewsPanel), nameof(NewsPanel.AssignNewsArticleIndex))]
internal static class Patch_NewsPanel_AssignNewsArticleIndex
{
    private static void Postfix(NewsData newsData) => NewsOrder.Numbered(newsData);
}
