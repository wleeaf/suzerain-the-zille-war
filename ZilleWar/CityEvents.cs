using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;

namespace ZilleWar;

/// <summary>
/// Events fired when a city changes hands during the Zille war. Grounded in vanilla lore:
/// Smolak Square was Fedo Square before the Wehzek administration renamed it; the Queen Mother grew up by Zille's harbor;
/// Auremina's gold mines; the Wehzek border barrier at Mave Nortus.
/// Every option has a consequence: vanilla resources (shown in parentheses, as on vanilla decisions), public opinion,
/// foreign goodwill, the Wehzek garrison's strength, and a story in the papers. The flags are read by the after-action
/// report, the codex and the world's news (CityEvents.Flag).
/// </summary>
internal static class CityEvents
{
    public static string CapturedName(string city) => $"ZW_Decision_War_{Key(city)}_Captured";
    public static string LostName(string city) => $"ZW_Decision_War_{Key(city)}_Lost";
    public static string Flag(string what) => $"ZilleWar.Event_{what}";

    private static string Key(string city) => city.Replace(" ", string.Empty);

    private static readonly string[] Flags =
    {
        "Zille_BannerRaised", "Zille_Restraint", "Nanta_PortSeized", "Nanta_PortSabotaged", "Isor_Fishermen", "Isor_Pilots",
        "Auremina_MinesSecured", "Auremina_MinersFreed", "Reprisals", "Evacuation", "Counterattack", "Withdrawal",
    };

    public static void RegisterVariables()
    {
        foreach (string f in Flags)
        {
            Variables.Register(Flag(f));
        }
    }

    // ------------------------------------------------------------------ consequences

    private static void Lua(string code)
    {
        try
        {
            Il2CppPixelCrushers.DialogueSystem.Lua.Run(LuaFix.Rewrite(code));
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"City event script failed: {ex.Message}");
        }
    }

    /// <summary>Add to a vanilla number without rounding it (vanilla resources can hold fractions).</summary>
    private static void Add(string variable, int delta) =>
        Lua($"Variable[\"{variable}\"] = (Variable[\"{variable}\"] or 0) + ({delta})");

    private const string Budget = "RiziaDLC.Resources_Budget";
    private const string Authority = "RiziaDLC.Resources_Authority";
    private const string Manpower = "RiziaDLC.Resources_Military_Manpower";
    private const string Equipment = "RiziaDLC.Resources_Military_Equipment";
    private const string Opinion = "RiziaDLC.Country_PublicOpinion";
    private const string Valgsland = "RiziaDLC.Diplomacy_Valgsland_NegotiatingPower";
    private const string Rumburg = "RiziaDLC.Diplomacy_Rumburg_NegotiatingPower";

    private static void Weaken()
    {
        if (ZilleCampaign.Strength > 3)
        {
            ZilleCampaign.Strength -= 1;
        }
    }

    private static Action Do(string flag, Action more) => () =>
    {
        if (flag != null)
        {
            Variables.Set(Flag(flag), true);
        }

        more?.Invoke();
    };

    // A city can change hands more than once: every story is told once per playthrough.
    private static void News(string key, string paper, string title, params string[] paragraphs)
    {
        if (WorldSystems.Once($"CityNews_{key}_{paper}"))
        {
            NewsWire.Publish($"City_{key}", paper, title, NewsWire.P(paragraphs));
        }
    }

    private static void Dispatch(string key, string token, string title, params string[] paragraphs)
    {
        if (WorldSystems.Once($"CityReport_{key}"))
        {
            NewsWire.Report($"City_{key}", token, title, NewsWire.P(paragraphs));
        }
    }

    // ------------------------------------------------------------------ the events

    /// <summary>The city was Rizian in an earlier phase (lost since): its capture event tells a return, not a first entry.</summary>
    private static bool Again(string city) => AfterAction.HeldBefore(city, Math.Max(1, ZilleCampaign.CurrentOperation().k));

    public static IEnumerable<WarEvent> All()
    {
        // --- Wehlen-held cities taken by Rizia ---
        yield return new WarEvent(CapturedName("Zille"), "The Golden Banner over Zille",
            Again("Zille")
                ? "Our columns have pushed back into the old town. The Wehzek garrison that drove us out has pulled off the harbor, " +
                  "and crowds are filling the main square again, Fedo Square before the lease. Plenty of faces, fewer cheers this " +
                  "time. Foreign correspondents already have their cameras up, ready to show the world what Rizia makes of Zille " +
                  "now."
                : "Our columns hold the old town. With the Wehzek garrison pulled back from the harbor, crowds are spilling into " +
                  "Smolak Square, Fedo Square before the lease. Some cheer as the troops pass. Many more watch in silence from " +
                  "behind shuttered windows. Foreign correspondents already have their cameras up, waiting to show the world what " +
                  "Rizia does next in Zille.",
            new[]
            {
                new EventOption("Raise the Golden Banner over the square and give it back its old name (+1 Authority, +2 Public Opinion, -1 Valgsland Negotiating Power).", Do("Zille_BannerRaised", () =>
                {
                    Add(Authority, 1);
                    Add(Opinion, 2);
                    Add(Valgsland, -1);
                    News("ZilleBanner", "RH", "The Golden Banner Flies Over Fedo Square",
                        "At high noon yesterday, soldiers of the Royal Army sent the Golden Banner flying over Zille's main square. " +
                        "Out from a cellar where it had lain hidden since 1927 came the city council's old enamel sign, screwed " +
                        "right back into the wall: Fedo Square.",
                        "The square sang the anthem through twice, louder on the second round. Axa Victoria!");
                    News("ZilleBanner", "G", "Rizia Celebrates in Zille as Wehzek Residents Stay Indoors",
                        "Rizian forces marked their capture of Zille with a flag-raising in the main square, promptly restoring " +
                        "its pre-war name. Most of the city's Wehzek residents chose to keep off the streets and remain indoors.",
                        "In Valgsland, the foreign ministry was quick to condemn the ceremony as \"a victory parade over a civilian " +
                        "population.\"");
                })),
                new EventOption("No celebrations yet. Order the troops to protect the Wehzek residents (-1 Authority, +1 Rumburg Negotiating Power).", Do("Zille_Restraint", () =>
                {
                    Add(Authority, -1);
                    Add(Rumburg, 1);
                    News("ZilleRestraint", "G", "Rizian Troops Guard Wehzek Quarter in Zille",
                        "Acting on the King's orders, Rizian troops have taken up guard outside Wehzek homes and sanctuaries across " +
                        "Zille's harbor district, foreign correspondents report. Incidents of looting have stayed rare, and military " +
                        "police have not hesitated to arrest Rizian civilians as well.",
                        "Even Valgish radio, having promised its listeners a massacre, was forced to concede that Zille remained " +
                        "calm.");
                    News("ZilleRestraint", "V", "No Parade in Zille, and the Nationalists Are Furious",
                        "Su Omina's street bosses are howling betrayal. Let them. The Voice of Rizia calls this the first sensible " +
                        "order of the war: soldiers who guard an enemy's grandmothers win more than streets.");
                })),
            });

        yield return new WarEvent(CapturedName("Nanta"), "The Port of Nanta",
            Again("Nanta")
                ? "We have Nanta's harbor back. The Wehzek supply ships that followed their counterattack still lie along the " +
                  "quays, half unloaded. The harbormaster, who stayed put through both changes of flag, tells our officers the " +
                  "convoys never once stopped coming."
                : "Nanta's harbor has fallen to us, with Wehzek supply ships still moored at the piers, half unloaded. According " +
                  "to the harbormaster, Wehlen's convoys were crossing the Strait of Kreleck into these berths every single night.",
            new[]
            {
                new EventOption("Seize the ships and the stores. They will feed our own men (+1 Budget, +250 Military Equipment).", Do("Nanta_PortSeized", () =>
                {
                    Add(Budget, 1);
                    Add(Equipment, 250);
                    Dispatch("NantaPrizes", SuzerainTokenName.RiziaCityMontaklar, "Prizes of Nanta",
                        "Rizian crews have brought the captured Wehzek ships south from Nanta. Their holds turned up fuel, flour, " +
                        "boots, and enough artillery shells to keep a division supplied for a week.",
                        "The quartermasters are grinning over the haul. Naval officers stay cool: Wehzek convoys, they warn, will " +
                        "simply find another harbor.");
                    News("NantaPrizes", "RH", "Wehzek Supply Ships Taken as Prizes at Nanta",
                        "The harbor of Nanta is Rizian, and so is everything Wehlen left tied up at its piers. Royal Navy crews have " +
                        "taken the Wehzek supply ships as prizes, holds still full of fuel, flour and shells meant for the garrison " +
                        "in the hills. Smolak's convoys crossed the strait to feed his army. They have fed ours instead.");
                })),
                new EventOption("Blow up the piers. Nothing will land here again until this war is over (weakens the Wehzek garrison).", Do("Nanta_PortSabotaged", () =>
                {
                    Weaken();
                    Dispatch("NantaPiers", SuzerainTokenName.RiziaCityMontaklar, "The Piers of Nanta Are Down",
                        "Army engineers have blown Nanta's piers and brought the harbor cranes crashing down. With no Wehzek convoy " +
                        "able to unload there now, the garrison's last supply line across the strait has been cut in half.",
                        "The harbormaster watched the cranes collapse without a word. Years, he told our officers: it will take " +
                        "years to rebuild them.");
                    News("NantaPiers", "G", "Rizian Engineers Wreck the Port of Nanta",
                        "Rizian army engineers have demolished the piers and cranes of Nanta, the northern port through which " +
                        "Wehlen supplied its garrison in Zille. Shipping agents in Kratsna say no Wehzek convoy can unload there " +
                        "for the rest of the war. Port workers in Nanta, who lose their living with the cranes, were not asked.");
                })),
            });

        yield return new WarEvent(CapturedName("Isor"), "Isor Taken",
            (Again("Isor")
                ? "We have Isor back. Down along the west coast, the fishing families who stashed their flags when Wehlen returned " +
                  "have run the old colors back up on their boats. "
                : "Isor gave way with barely a fight. The west coast fishing families, Rizian before the lease and never anything " +
                  "else in their own heads, have already run the old colors up on their boats. ") +
            "Their skippers know every shoal and channel in the strait by heart, and they are already asking what use they can " +
            "be.",
            new[]
            {
                new EventOption("Let them be seen. Word will travel up the coast (+1 Public Opinion).", Do("Isor_Fishermen", () =>
                {
                    Add(Opinion, 1);
                    News("IsorColors", "RH", "The Old Colors of Isor",
                        "Not a fishing boat in Isor went without the Rizian colors this morning, and some of those flags are older " +
                        "than the men who hoisted them. The Royal Herald salutes the people of Isor, who never once forgot whose " +
                        "shore they call home.");
                })),
                new EventOption("Hire the skippers as pilots for the Royal Navy (-1 Budget, weakens the Wehzek garrison).", Do("Isor_Pilots", () =>
                {
                    Add(Budget, -1);
                    Weaken();
                    Dispatch("IsorPilots", WorldSystems.ZilleToken, "The Pilots of Isor",
                        "Isor fishermen are now piloting our patrol boats through the western strait's shoals, right into the " +
                        "waters where Wehzek convoys hid after dark. On the first night out, they caught two transports sitting " +
                        "at anchor.",
                        "The skippers take their pay in silver, and asked for it up front. Wehzek radio has already promised to " +
                        "hang every last one of them.");
                    News("IsorPilots", "G", "Isor Fishermen Guide Rizian Patrols Into the Strait",
                        "Fishermen from Isor, on the west coast of Zille, are piloting Rizian patrol boats through the shoals of the " +
                        "Strait of Kreleck, where Wehzek transports used to wait out the daylight. Two transports were caught at " +
                        "anchor on the first night. Wehzek state radio calls the skippers traitors and has promised them the rope.");
                })),
            });

        yield return new WarEvent(CapturedName("Auremina"), "The Gold Hills of Auremina",
            (Again("Auremina")
                ? "Auremina and its mines are back in our hands. The Wehzek overseers who rode in behind their army have run off " +
                  "a second time, bolting the refinery strongroom on their way out. "
                : "Auremina has fallen to us, along with the gold mines that first drew Rizian Royal Gold north decades ago. The " +
                  "Wehzek overseers bolted before our vanguard reached the town, leaving the refinery strongroom locked tight " +
                  "behind them. ") +
            "At the pit heads, the miners, many of them Rizian, stand watching to see what sort of masters we mean to be.",
            new[]
            {
                new EventOption("Secure the mines and open the strongroom for the treasury (+1 Budget, -1 Public Opinion).", Do("Auremina_MinesSecured", () =>
                {
                    Add(Budget, 1);
                    Add(Opinion, -1);
                    News("AureminaGold", "V", "The Army Finds the Gold First",
                        "Ask the miners of Auremina what the Royal Army rushed to secure first. Not the hospital. Not the school. " +
                        "The refinery strongroom. Some three billion guilders in gold bars are already bound for Porte Drazon, " +
                        "while the men who worked the pits are still waiting to be paid for their last month under the Wehzeks.");
                })),
                new EventOption("Open the gates. Tell the miners they are free men of Rizia (+250 Manpower, +1 Public Opinion).", Do("Auremina_MinersFreed", () =>
                {
                    Add(Manpower, 250);
                    Add(Opinion, 1);
                    News("AureminaMiners", "RH", "The Miners of Auremina Take Up Arms",
                        "Barely a day after Auremina's liberation, over two hundred of its miners marched straight down to the " +
                        "army depot and asked for rifles. \"Twenty-five years we spent digging Wehlen's gold,\" their foreman " +
                        "said. \"Now we will dig its trenches.\"");
                })),
            });

        // --- Wehlen retakes a Zille city ---
        foreach ((string city, string title, string text) in new[]
                 {
                     ("Zille", "Zille Lost",
                      "A Wehzek counterattack from the hills has driven our forces out of Zille. The harbor district fell first, then the old " +
                      "town, and the Wehzek flag is back over the main square. People who hung our colors from their windows " +
                      "are taking them down in a hurry. Our officers ask for orders."),
                     ("Nanta", "Nanta Lost",
                      "Wehzek troops came ashore from the strait under cover of night and took Nanta back. Our garrison was forced " +
                      "down the coast road, leaving the dockers who worked for us to be rounded up on the quays. The garrison " +
                      "commander is waiting on orders."),
                     ("Isor", "Isor Lost",
                      "A Wehzek column swept down the coast and took Isor back. Every fishing boat that flew our colors is being " +
                      "searched one by one, and the skippers have run for open sea. Our officers want to know whether they are " +
                      "to turn around and go back in."),
                     ("Auremina", "Auremina Lost",
                      "A Wehzek counterattack has pushed our troops out of Auremina. The miners who cheered our arrival have vanished " +
                      "back underground, saying nobody can find them down there. Back along the valley road, our battalion commanders " +
                      "wait on orders."),
                 })
        {
            string c = city;
            yield return new WarEvent(LostName(c), title, text,
                new[]
                {
                    new EventOption("Regroup and retake it. We do not abandon those who stood with us (-250 Military Equipment, +1 Public Opinion).", Do("Counterattack", () =>
                    {
                        Add(Equipment, -250);
                        Add(Opinion, 1);
                        News($"{Key(c)}Regroup", "RH", $"The Army Turns Back for {c}",
                            $"A Wehzek counterattack has forced our troops out of {c}, but not for long, the General Staff promises. " +
                            $"Fresh shells are already moving up the line, and the battalions that pulled out are regrouping to go " +
                            $"back in. \"We gave our word to the people of {c},\" one officer said. \"We mean to keep it.\"");
                    })),
                    new EventOption("Pull back to a defensible line. We will return (-1 Public Opinion, and Wehzek reprisals on those left behind).", Do("Withdrawal", () =>
                    {
                        Variables.Set(Flag("Reprisals"), true);
                        Add(Opinion, -1);
                        Dispatch($"Reprisals_{Key(c)}", WorldSystems.ZilleToken, $"Arrests in {c}",
                            $"Wehzek military police are back in {c} with lists of names in hand. Households that hung Rizian flags " +
                            $"when our troops marched in have been hauled away for questioning. Some have not come back.");
                        News($"{Key(c)}LeftBehind", "V", $"Left Behind in {c}",
                            $"When the army marched into {c}, the people who welcomed it were told they would never be abandoned. " +
                            $"Now the army has pulled back to \"a defensible line\", and the Wehzek police have come back with lists. " +
                            $"Those who flew our flag are paying for it, and the palace has nothing to say to them.");
                    })),
                });
        }

        // --- Rizian cities taken by Wehlen ---
        yield return new WarEvent(LostName("Mave Nortus"), "Mave Nortus Falls",
            "Wehzek armor has punched through the gap in the border wall and poured into Mave Nortus. The royal railway station " +
            "where the King's own train once stopped is on fire. Along the roads south, refugees are streaming toward Brenas.",
            new[]
            {
                new EventOption("Organize the evacuation. Get the civilians out first (-1 Budget, +1 Public Opinion).", Do("Evacuation", () =>
                {
                    Add(Budget, -1);
                    Add(Opinion, 1);
                    News("MaveNortusEvacuation", "RH", "The Last Train from Mave Nortus",
                        "Through a night of Wehzek shellfire, the railwaymen of Mave Nortus kept trains running south until the " +
                        "last civilian who wished to leave was aboard and gone. The Royal Herald means to print their names, every " +
                        "single one of them.");
                })),
                new EventOption("No retreat. Every man to the line (-250 Manpower, -2 Public Opinion).", Do("Counterattack", () =>
                {
                    Add(Manpower, -250);
                    Add(Opinion, -2);
                    News("MaveNortusHold", "V", "Mave Nortus: At Whose Cost?",
                        "Hold Mave Nortus at any cost, came the order from the palace. It is the townspeople paying that price, " +
                        "told to stay down in their cellars while the army fought from street to street above them.");
                })),
            });

        foreach ((string city, string flavour) in new[]
                 {
                     ("Dapalle", "Wehlen has seized the river crossing at Dapalle, opening the road into the heart of Brenas. " +
                                 "During the night, the prisoner cages outside town were emptied, and the Wehzek captives walked " +
                                 "right out to meet their own army."),
                     ("Balle", "Balle is gone. Wehzek patrols have reached the shores of Lake Jardim, deep in Brenas, where local " +
                               "fishermen have already dragged their boats high onto the beach. Nobody in Porte Drazon ever imagined " +
                               "this war reaching so far south."),
                     // Jales can only fall overland (Wehlen has no marines on the war table); it lies on the Sudis Sea
                     ("Jales", "Jales has given way. Wehzek columns have punched through to the Sudis coast, putting its harbor " +
                               "in enemy hands. Before Wehlen can make use of the port, the General Staff wants a decision."),
                 })
        {
            string c = city;
            yield return new WarEvent(LostName(c), $"{c} Falls", flavour,
                new[]
                {
                    new EventOption("Rally the reserves and counterattack (-250 Manpower, -250 Military Equipment).", Do("Counterattack", () =>
                    {
                        Add(Manpower, -250);
                        Add(Equipment, -250);
                        News($"{Key(c)}Reserves", "RH", $"Reserves Thrown Into the Fight for {c}",
                            $"Wehzek troops stand in {c}, on Rizian soil, and the Crown will not leave them there. Reserve battalions " +
                            $"have been rushed to the town by every road and railway still open, with orders to counterattack at " +
                            $"once. \"Not one more Rizian town,\" the General Staff said.");
                    })),
                    new EventOption("Order a fighting withdrawal. Save the army (-1 Authority, -1 Public Opinion).", Do("Withdrawal", () =>
                    {
                        Add(Authority, -1);
                        Add(Opinion, -1);
                        News($"{Key(c)}Withdrawal", "V", $"The Army Leaves {c}",
                            $"Yesterday, the people of {c} stood by as the Royal Army marched out of town, and watched the Wehzek " +
                            $"army march in a few hours later. The palace insists on calling it a fighting withdrawal. In the streets " +
                            $"left behind, people have another name for it.");
                    })),
                });
        }

        foreach ((string city, string text) in new[]
                 {
                     ("Mave Nortus", "Our troops have cleared the Wehzeks out of Mave Nortus. Nothing is left of the railway station " +
                                     "but a gutted shell, yet the stationmaster walked onto the platform before the smoke had " +
                                     "even lifted, chalking up timetables for trains that do not yet run."),
                     ("Dapalle", "We have the river crossing at Dapalle back in our hands. Up from their cellars come the townspeople, " +
                                 "and the first ones out are already hauling rubble off the bridge approach."),
                     ("Balle", "Our troops have pushed the Wehzek patrols off Lake Jardim and cleared them out of Balle. Already " +
                               "the fishermen are shoving their boats back into the shallows, and at noon the sanctuary bell rang " +
                               "out for the first time in weeks."),
                     ("Jales", "Jales and its harbor are back in Rizian hands. The Wehzek columns that broke through to the Sudis " +
                               "coast have retreated north, leaving the quays stacked high with crates nobody has dared pry open " +
                               "yet."),
                 })
        {
            string c = city;
            yield return new WarEvent(CapturedName(c), $"{c} Liberated", text,
                new[]
                {
                    new EventOption("Restore order and press on (+1 Public Opinion).", () =>
                    {
                        Add(Opinion, 1);
                        News($"{Key(c)}Free", "RH", $"{c} Is Rizian Again",
                            $"The Wehzek occupation of {c} is over. Our troops have cleared the town, military police keep order on " +
                            $"its streets, and the army is already moving on toward the front. The townspeople came out to watch " +
                            $"them pass.");
                    }),
                    new EventOption("Send army engineers and supplies to rebuild the town (-1 Budget, +2 Public Opinion).", () =>
                    {
                        Add(Budget, -1);
                        Add(Opinion, 2);
                        News($"{Key(c)}Rebuilt", "RH", $"{c} Rises Again",
                            $"Only days after the liberation of {c}, army engineers and relief trains have rolled into town. Roofs " +
                            $"are already going back on, the bakery has opened its doors again, and the town's schoolchildren have " +
                            $"been promised their classrooms back before the month is out.");
                    }),
                });
        }
    }
}
