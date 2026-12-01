using SuzerainModdingKit;

namespace ZilleWar;

/// <summary>
/// A phase fought by the General Staff under the King's full authority (vanilla's War_Control_Skipped, docs/pales-war-flow.md
/// 2.1 and 2.3): no war map. Once the War Council has given its order and nothing that belongs before the war is pending
/// (the same moment the war table would open, <see cref="WarCouncil"/>.OpenWarTable), the phase is decided here from the real
/// state and booked exactly as a phase played on the map: the front (ZilleCampaign's owners), each unit type's losses
/// (Army_Unit_*_Total and _Dead, as vanilla's auto-resolve), the dead on both sides, and then ZilleCampaign.OnPhaseEnded with
/// the resolved front, which writes the result, the per-phase city lists, the captured flags, the history, the after-action
/// dispatch and the press. The dispatch is filed as a report on the Zille token, since no operation report is shown.
///
/// The formula (deterministic):
///   Our strength   A  = sum of land divisions, weighted: Infantry, Support, House levies (Azaro, Sazon, Toras), Mercenary 1.0;
///                       Mountaineer, Paratrooper 1.2; GoldenGuard 1.3; Tank 1.5; Militia 0.5; Marine 1.0 on a coastal aim with
///                       at least one ship (they go in by sea), otherwise not counted.
///   Plan's fit     F  = 1.0, then by the plan's form for this aim (WarCouncil.Form): Feint 1.10; Armor 1.0 + 0.05 per tank up to
///                       six; Landing 1.15 on a coastal aim; Airborne 1.05 + 0.05 per paratrooper up to three, but 0.95 against
///                       Zille's anti-aircraft guns unless the barrage silenced them; Mountain 1.15 + 0.05 per mountaineer up to
///                       three in the Auremina hills, 1.05 elsewhere; a plan carried on as a plain assault for want of its units
///                       0.95. On a coastal aim the fleet on the coast adds 0.10 (the batteries are silenced), and every Wehzek
///                       warship more than ours (ships, plus half the submarines) takes 0.05 off, at most 0.15.
///   Standing       S  = power projection: Overwhelming 1.15, Strong 1.05, Average 1.0, Weak 0.90.
///   Wehlen         E  = the garrison the map would set (Garrison.Build), weighted like ours: its units are 20 x tier size
///                       (Strong 1.2, Default 1.05, Strained 0.85, Starved 0.65) x the share of Zille it still holds, +1 for a feint
///                       (the time it costs), + what crosses the strait (WarCouncil.Orders.Reinforcements) and, from Phase II, its
///                       replacements (Strong 2, Default 1), -2 for the barrage, never fewer than its tanks + 2; of them the tank
///                       battalions (Garrison.Tanks: 6/5/4/3 by tier, one fewer against a direct assault) count 1.5, the militia
///                       (share 0.2/0.33/0.5/0.65 of the foot) 0.5, the regulars 1.0; at least 1.
///   Ratio          R  = A x F x S / E. "Win" is 1.0 for a one-city aim, 1.15 while both ports are left.
///     R >= win + 0.40  decisive: the aim, the road to it and two rings of districts around both;  losses 1/5 of each type,
///                      enemy dead 50% of E
///     R >= win         won: the aim, the road to it and a ring of districts around both;  losses 1/4, enemy dead 40%
///     R >= 0.80        two-city aim: the nearer city, its road and a ring (partial); one city: half the road to it and a ring
///                      around that stretch;  losses 1/3, enemy dead 25%
///     R >= 0.55        held: nothing changes hands;  losses 1/3, enemy dead 15%
///     R >= 0.40        repulsed: the stretch of our front facing the aim falls back a district;  losses 1/2, enemy dead 10%
///     below            routed: that stretch falls back two districts, and the nearest city we hold on the line is lost;
///                      losses 1/2, enemy dead 5%
///   Losses follow vanilla's table (Total - Total / n per type). The fleet loses a ship when it fought (any standing order, or a
///   landing on a coastal aim) against at least as many Wehzek warships, one more for a landing into unsilenced batteries
///   without a barrage, and one more when the phase ended in a rout.
/// Against a Default garrison holding all of Zille (E about 22, or 18.5 with a barrage and the fleet in the strait) a starting
/// army (about 12 weighted divisions) holds at best; a built-up army (about 19) with a barrage and the fleet in the strait, or a
/// fitting plan, takes Zille; the supply war lowers E for every phase. Districts are counted on the Pales-sized tiles.
/// </summary>
internal static class AutoResolve
{
    private static readonly (string unit, float weight)[] Land =
    {
        ("Infantry", 1f), ("Support", 1f), ("Tank", 1.5f), ("Mountaineer", 1.2f), ("Paratrooper", 1.2f), ("Marine", 1f),
        ("Azaro", 1f), ("Sazon", 1f), ("Toras", 1f), ("GoldenGuard", 1.3f), ("Mercenary", 1f), ("Militia", 0.5f),
    };

    private static readonly string[] Sea = { "Ship", "Submarine", "Flagship" };

    private static string Total(string u) => $"RiziaDLC.Army_Unit_{u}_Total";
    private static string Dead(string u) => $"RiziaDLC.Army_Unit_{u}_Dead";
    private static string Deployed(string u) => $"RiziaDLC.Army_Unit_{u}_Deployed";

    public enum Result { Decisive, Won, Partial, Advance, Held, Repulsed, Routed }

    /// <summary>The numbers behind one decision (logged, and handy for the self-test).</summary>
    public sealed record Battle(float Ours, float Fit, float Standing, float Enemy, float Ratio, Result Result, bool TwoCities);

    /// <summary>Fight this turn's phase off the map. Idempotent per turn: the turn is marked as fought before anything else.</summary>
    public static void Run(int turn)
    {
        if (Variables.GetInt(WarFlow.VarLastOperationTurn) >= turn || ZilleCampaign.Available().Count == 0)
        {
            return;
        }

        Variables.Set(WarFlow.VarLastOperationTurn, turn);
        try
        {
            Resolve(turn);
        }
        catch (Exception ex)
        {
            Core.Log.Error($"The General Staff's phase could not be resolved: {ex}");
        }
        finally
        {
            WarFlow.OnOperationFinished();
        }
    }

    private static void Resolve(int turn)
    {
        int phase = ZilleCampaign.PhaseForTurn(turn);
        int k = ZilleCampaign.OperationsDone + 1;
        Objective objective = ZilleCampaign.NextObjective;
        ObjectiveInfo info = ZilleCampaign.Info(objective);

        // The map the King left at the end of the phase before no longer shows the front: the units deployed on it go back to
        // the reserve, and the next phase he directs is set up fresh from the saved front.
        if (WarSaveSlot.DropZilleSnapshot())
        {
            ReturnDeployed();
        }

        ArmyCarry.Forget();

        // What ZilleOperation.BuildNext and the war fragment's setup record for a phase on the map.
        Variables.Set(ZilleCampaign.VarCurrentOp, $"{k}:{objective}:{phase}");
        Variables.Set(ZilleCampaign.VarPhase, phase);
        ZilleCampaign.MarkOperationStart();
        ZilleCampaign.MarkPhaseStart();
        Variables.Set(ZilleCampaign.StaffVar(k), true);
        WarCouncil.Orders orders = WarCouncil.OrdersFor(objective);

        Dictionary<string, bool> owners = ZilleCampaign.CurrentOwners();
        int refill = phase >= 2 ? ZilleCampaign.Tier switch { "Strong" => 2, "Default" => 1, _ => 0 } : 0;
        Battle b = Assess(owners, info, orders, refill);
        BookLanded(phase, orders, refill, owners, info);

        var after = new Dictionary<string, bool>(owners);
        List<string> moved = Move(after, info, b.Result);
        int ourDead = ApplyLosses(b.Result, orders, info);
        int theirDead = (int)Math.Round(b.Enemy * b.Result switch
        {
            Result.Decisive => 0.5f,
            Result.Won => 0.4f,
            Result.Partial or Result.Advance => 0.25f,
            Result.Held => 0.15f,
            Result.Repulsed => 0.1f,
            _ => 0.05f,
        });
        theirDead = Math.Max(b.Result == Result.Routed ? 0 : 1, theirDead);
        Variables.Set(ZilleCampaign.VarEnemyDeadTotal, Variables.GetInt(ZilleCampaign.VarEnemyDeadTotal) + theirDead);
        Variables.Set(ZilleCampaign.VarPlayerDeadTotal, Variables.GetInt(ZilleCampaign.VarPlayerDeadTotal) + ourDead);

        Core.Log.Msg($"The General Staff fights {ZilleCampaign.PhaseTitle(phase)} (offensive {k}, aim {ZilleCampaign.AimName(info, owners)}): " +
                     $"ours {b.Ours:0.0} x fit {b.Fit:0.00} x standing {b.Standing:0.00} vs Wehlen {b.Enemy:0.0} = {b.Ratio:0.00} -> {b.Result}; " +
                     $"tiles changed [{string.Join(",", moved)}]; dead ours {ourDead}, theirs {theirDead}; orders {orders}");

        ZilleCampaign.OnPhaseEnded(after);
        FileDispatch(k, phase);
    }

    /// <summary>The decision: our weighted divisions and the plan's fit against the garrison the map would have set.</summary>
    public static Battle Assess(Dictionary<string, bool> owners, ObjectiveInfo info, WarCouncil.Orders orders, int refill)
    {
        static int U(string u) => Math.Max(0, Variables.GetInt(Total(u)));
        bool coastal = info.Id != Objective.Wall;
        int ships = U("Ship"), subs = U("Submarine");
        bool marinesIn = coastal && ships >= 1;
        float ours = Land.Where(x => x.unit != "Marine" || marinesIn).Sum(x => x.weight * U(x.unit));

        float fit = orders.Approach switch
        {
            WarCouncil.Approach.Feint => 1.10f,
            WarCouncil.Approach.Armor => 1f + 0.05f * Math.Min(U("Tank"), 6),
            WarCouncil.Approach.Landing => coastal ? 1.15f : 1f,
            WarCouncil.Approach.Airborne => info.Id == Objective.Harbor && !orders.Bombard ? 0.95f : 1.05f + 0.05f * Math.Min(U("Paratrooper"), 3),
            WarCouncil.Approach.Mountain => info.Id == Objective.Wall ? 1.15f + 0.05f * Math.Min(U("Mountaineer"), 3) : 1.05f,
            _ => orders.Adapt == "units" ? 0.95f : 1f,
        };
        if (coastal)
        {
            bool coast = orders.Navy == "Coast";
            fit += coast ? 0.10f : 0f;
            float gap = Math.Max(0, ZilleCampaign.EnemyShips - (coast ? 1 : 0)) - (ships + subs / 2f);
            fit -= gap > 0 ? Math.Min(0.15f, 0.05f * gap) : 0f;
        }

        float standing = Variables.GetBool("RiziaDLC.Situation_Diplomacy_PowerProjection_Overwhelming") ? 1.15f
            : Variables.GetBool("RiziaDLC.Situation_Diplomacy_PowerProjection_Strong") ? 1.05f
            : Variables.GetBool("RiziaDLC.Situation_Diplomacy_PowerProjection_Weak") ? 0.90f
            : 1f;

        // Wehlen's garrison as Garrison.Build sizes it (ZilleOperation.cs), weighted like our divisions.
        (float size, float militiaShare) = ZilleCampaign.Tier switch
        {
            "Strong" => (1.2f, 0.2f),
            "Default" => (1.05f, 0.33f),
            "Strained" => (0.85f, 0.5f),
            _ => (0.65f, 0.65f),
        };
        int zilleTotal = Math.Max(1, ZilleData.Tiles.Count(t => t.Region == "zille" && t.Type == "Land"));
        int enemyLand = owners.Count(kv => !kv.Value);
        int tanks = Garrison.Tanks(ZilleCampaign.Tier, orders.Approach);
        int units = (int)Math.Round(20f * size * Math.Min(1f, enemyLand / (float)zilleTotal))
                    + (orders.Approach == WarCouncil.Approach.Feint ? 1 : 0)
                    + orders.Reinforcements + refill
                    - (orders.Bombard ? 2 : 0);
        units = Math.Max(units, tanks + 2);
        tanks = Math.Min(tanks, Math.Max(0, units - 1));
        int foot = units - tanks;
        int militia = (int)Math.Round(foot * militiaShare);
        float enemy = Math.Max(1f, (foot - militia) + 0.5f * militia + 1.5f * tanks);

        float ratio = ours * fit * standing / enemy;
        bool two = ZilleCampaign.TownsLeft(info, owners).Count >= 2;
        float win = two ? 1.15f : 1.0f;
        Result r = ratio >= win + 0.40f ? Result.Decisive
            : ratio >= win ? Result.Won
            : ratio >= 0.80f ? (two ? Result.Partial : Result.Advance)
            : ratio >= 0.55f ? Result.Held
            : ratio >= 0.40f ? Result.Repulsed
            : Result.Routed;
        return new Battle(ours, fit, standing, enemy, ratio, r, two);
    }

    /// <summary>From Phase II Wehlen lands men between the phases, as PhaseResume does on the map: booked for the reports.</summary>
    private static void BookLanded(int phase, WarCouncil.Orders orders, int refill, Dictionary<string, bool> owners, ObjectiveInfo info)
    {
        if (phase < 2)
        {
            return;
        }

        string anchor = new[] { "Nanta", "Isor", "Zille" }.Select(ZilleCampaign.TownTile)
                            .FirstOrDefault(t => t != null && ZilleCampaign.IsEnemy(owners, t))
                        ?? ZilleCampaign.FocusTile(info, owners);
        int n = Math.Max(0, orders.Reinforcements + refill);
        Variables.Set(PhaseResume.VarLanded, n);
        Variables.Set(PhaseResume.VarLandedAt, n > 0 ? ZilleData.Towns.FirstOrDefault(t => t.Tile == anchor)?.Name ?? string.Empty : string.Empty);
    }

    // ------------------------------------------------------------------ the front

    private static HashSet<string> CityTiles() =>
        ZilleData.Towns.Where(t => t.Role == "city" && t.Tile != null).Select(t => t.Tile).ToHashSet();

    /// <summary>
    /// The road from our nearest district to the target: the Wehzek-held land districts in order, ours first, the target last
    /// (other cities are gone around when the ground allows). <paramref name="front"/> is our district it starts from.
    /// </summary>
    private static List<string> Road(Dictionary<string, bool> owners, string target, out string front)
    {
        front = null;
        List<string> road = Bfs(owners, target, CityTiles(), out front) ?? Bfs(owners, target, new HashSet<string>(), out front);
        return road ?? new List<string>();
    }

    private static List<string> Bfs(Dictionary<string, bool> owners, string target, HashSet<string> avoid, out string front)
    {
        front = null;
        if (target == null || !owners.ContainsKey(target))
        {
            return null;
        }

        var prev = new Dictionary<string, string> { [target] = null };
        var q = new Queue<string>();
        q.Enqueue(target);
        while (q.Count > 0)
        {
            string cur = q.Dequeue();
            if (cur != target && owners[cur])
            {
                front = cur;
                var road = new List<string>();
                for (string c = prev[cur]; c != null; c = prev[c])
                {
                    road.Add(c);
                }

                return road;     // from our side to the target
            }

            foreach (string nb in ZilleData.ByName[cur].Neighbors)
            {
                if (prev.ContainsKey(nb) || !owners.ContainsKey(nb) || (avoid.Contains(nb) && !owners[nb]))
                {
                    continue;
                }

                prev[nb] = cur;
                q.Enqueue(nb);
            }
        }

        return null;
    }

    /// <summary>
    /// Wehzek-held Zille districts within <paramref name="rings"/> steps of these, cities excepted (a city changes hands only as an
    /// aim): the band an advance clears on either side of its road.
    /// </summary>
    private static List<string> Band(Dictionary<string, bool> owners, IEnumerable<string> tiles, int rings, HashSet<string> cities)
    {
        var seen = new HashSet<string>(tiles);
        var edge = seen.ToList();
        var band = new List<string>();
        for (int r = 0; r < rings; r++)
        {
            edge = edge.SelectMany(t => ZilleData.ByName[t].Neighbors)
                .Where(n => !seen.Contains(n) && owners.TryGetValue(n, out bool ours) && !ours && !cities.Contains(n) &&
                            ZilleData.ByName[n].Region == "zille")
                .Distinct().ToList();
            seen.UnionWith(edge);
            band.AddRange(edge);
        }

        return band;
    }

    /// <summary>
    /// Our districts on the front facing the aim: the one the road starts from and those beside it that touch Wehzek ground,
    /// <paramref name="depth"/> deep (each step, our districts behind it that then face the enemy). Cities are left out.
    /// </summary>
    private static List<string> FrontStretch(Dictionary<string, bool> owners, string front, int depth, HashSet<string> cities)
    {
        bool Ours(string n) => owners.TryGetValue(n, out bool o) && o;
        var lost = new HashSet<string>();
        var stretch = new List<string> { front };
        stretch.AddRange(ZilleData.ByName[front].Neighbors.Where(n => Ours(n) &&
            ZilleData.ByName[n].Neighbors.Any(m => owners.TryGetValue(m, out bool o) && !o)));
        var edge = stretch.Where(n => !cities.Contains(n)).Distinct().ToList();
        for (int d = 0; d < depth && edge.Count > 0; d++)
        {
            lost.UnionWith(edge);
            edge = edge.SelectMany(t => ZilleData.ByName[t].Neighbors)
                .Where(n => Ours(n) && !lost.Contains(n) && !cities.Contains(n)).Distinct().ToList();
        }

        return lost.ToList();
    }

    /// <summary>Move the front as the result says; returns the districts that changed hands.</summary>
    private static List<string> Move(Dictionary<string, bool> owners, ObjectiveInfo info, Result result)
    {
        var changed = new List<string>();
        var cities = CityTiles();
        void Set(IEnumerable<string> tiles, bool ours)
        {
            foreach (string t in tiles.ToList())
            {
                if (owners.TryGetValue(t, out bool was) && was != ours)
                {
                    owners[t] = ours;
                    changed.Add(t);
                }
            }
        }

        List<string> left = ZilleCampaign.TownsLeft(info, owners).Select(ZilleCampaign.TownTile).Where(t => t != null).ToList();
        // The nearest of the aim's cities first: the one a partial success takes, and the one a failure is measured against.
        left = left.OrderBy(t => Road(owners, t, out _).Count).ToList();
        string focus = left.FirstOrDefault();
        switch (result)
        {
            case Result.Decisive:
            case Result.Won:
                foreach (string target in left)
                {
                    List<string> road = Road(owners, target, out _);
                    Set(road, true);
                    Set(Band(owners, road, result == Result.Decisive ? 2 : 1, cities), true);
                }

                break;
            case Result.Partial when focus != null:
            {
                List<string> road = Road(owners, focus, out _);
                Set(road, true);
                Set(Band(owners, road, 1, cities), true);
                break;
            }
            case Result.Advance when focus != null:
            {
                // Half the road, never the city itself, and the ground on either side of that stretch.
                List<string> road = Road(owners, focus, out _);
                int n = road.Count <= 1 ? 0 : Math.Min(road.Count - 1, Math.Max(1, road.Count / 2));
                List<string> gained = road.Take(n).Where(t => !cities.Contains(t)).ToList();
                Set(gained, true);
                Set(Band(owners, gained, 1, cities), true);
                break;
            }
            case Result.Repulsed when focus != null:
            case Result.Routed when focus != null:
            {
                Road(owners, focus, out string front);
                if (front == null)
                {
                    break;
                }

                Set(FrontStretch(owners, front, result == Result.Routed ? 2 : 1, cities), false);
                if (result == Result.Routed)
                {
                    bool EnemyNext(string t) => ZilleData.ByName[t].Neighbors.Any(n => owners.TryGetValue(n, out bool o) && !o);
                    string city = ZilleData.Towns
                        .Where(t => t.Role == "city" && t.Tile != null && owners.TryGetValue(t.Tile, out bool o) && o && EnemyNext(t.Tile))
                        .OrderBy(t => Plan.Dist(t.Tile, front)).FirstOrDefault()?.Tile;
                    if (city != null)
                    {
                        Set(new[] { city }, false);
                    }
                }

                break;
            }
        }

        return changed;
    }

    // ------------------------------------------------------------------ the army

    /// <summary>The units still deployed on a cleared map go back to the reserve (they are counted apart from the totals).</summary>
    private static void ReturnDeployed()
    {
        int back = 0;
        foreach (string u in Land.Select(x => x.unit).Concat(Sea))
        {
            int d = Variables.GetInt(Deployed(u));
            if (d > 0)
            {
                Variables.Set(Total(u), Math.Max(0, Variables.GetInt(Total(u))) + d);
                Variables.Set(Deployed(u), 0);
                back += d;
            }
        }

        int g = Variables.GetInt(Deployed("GrandTotal"));
        if (g > 0)
        {
            Variables.Set(Total("GrandTotal"), Math.Max(0, Variables.GetInt(Total("GrandTotal"))) + g);
            Variables.Set(Deployed("GrandTotal"), 0);
        }

        Core.Log.Msg($"  {back} unit(s) deployed on the old map went back to the reserve.");
    }

    /// <summary>Vanilla's auto-resolve losses (Total - Total / n per type), plus the fleet's; returns the formations lost.</summary>
    private static int ApplyLosses(Result result, WarCouncil.Orders orders, ObjectiveInfo info)
    {
        int divisor = result switch
        {
            Result.Decisive => 5,
            Result.Won => 4,
            Result.Partial or Result.Advance or Result.Held => 3,
            _ => 2,
        };
        bool coastal = info.Id != Objective.Wall;
        int ships = Math.Max(0, Variables.GetInt(Total("Ship")));
        bool marinesIn = coastal && ships >= 1;
        var lost = new Dictionary<string, int>();
        foreach ((string u, _) in Land)
        {
            int t = Math.Max(0, Variables.GetInt(Total(u)));
            if ((u != "Marine" || marinesIn) && t / divisor > 0)
            {
                lost[u] = t / divisor;
            }
        }

        // Every phase short of a decisive one costs at least a formation, as on the map.
        if (lost.Count == 0 && result != Result.Decisive)
        {
            string biggest = Land.Select(x => x.unit).Where(u => u != "Marine" || marinesIn)
                .OrderByDescending(u => Variables.GetInt(Total(u))).FirstOrDefault(u => Variables.GetInt(Total(u)) > 0);
            if (biggest != null)
            {
                lost[biggest] = 1;
            }
        }

        // The fleet: it fought if it had a standing order, or carried a landing to a coastal aim.
        bool landing = coastal && orders.Approach == WarCouncil.Approach.Landing;
        if (ships > 0 && (orders.Navy != "Home" || landing))
        {
            int enemyShips = Math.Max(0, ZilleCampaign.EnemyShips - (orders.Navy == "Coast" ? 1 : 0));
            int n = (enemyShips > 0 && enemyShips >= ships ? 1 : 0)
                    + (landing && orders.Navy != "Coast" && !orders.Bombard ? 1 : 0)
                    + (result == Result.Routed ? 1 : 0);
            if (Math.Min(n, ships) > 0)
            {
                lost["Ship"] = Math.Min(n, ships);
            }
        }

        int dead = 0;
        foreach ((string u, int n) in lost)
        {
            Variables.Set(Total(u), Math.Max(0, Variables.GetInt(Total(u)) - n));
            Variables.Set(Dead(u), Math.Max(0, Variables.GetInt(Dead(u))) + n);
            dead += n;
        }

        Variables.Set(Total("GrandTotal"), Math.Max(0, Variables.GetInt(Total("GrandTotal")) - dead));
        Core.Log.Msg($"  losses (1/{divisor} of each type): {string.Join(", ", lost.Select(kv => $"{kv.Value} {kv.Key}"))}");
        return dead;
    }

    // ------------------------------------------------------------------ the report

    /// <summary>No operation report is shown for a phase fought off the map: file the Staff's dispatch as a report instead.</summary>
    private static void FileDispatch(int k, int phase)
    {
        string text = ZilleCampaign.Str(ZilleCampaign.ReportTextVar(k));
        if (text.Length == 0)
        {
            return;
        }

        bool over = ZilleCampaign.Liberated || ZilleCampaign.Defeated;
        string title = !over ? $"{ZilleCampaign.PhaseTitle(phase)}: After-Action Report"
            : ZilleCampaign.Liberated ? $"{ZilleCampaign.OperationTitle} Successful"
            : $"{ZilleCampaign.OperationTitle} Ends Short of Its Objectives";
        NewsWire.Report($"Operation{k}_StaffDispatch", ZilleOperation.TokenName, title, text);
    }
}
