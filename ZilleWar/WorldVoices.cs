using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.NewsWire;

namespace ZilleWar;

/// <summary>
/// The world's voice between the operations: the home front every war turn, the papers' editorials, the reactions abroad
/// as the war drags on (Valgsland's threats, Contana's convoys, Arcasia, Agnolia, the markets), good news as well as bad
/// (volunteers, diaspora money, a Wehzek defector, a liberated town's first market day), the two wars at once, and the
/// first turns after the war, whatever its outcome. Every item is published once (keys kept in the save).
/// </summary>
internal static class WorldVoices
{
    private const string VarZilleHeldTurn = "ZilleWar.World_ZilleHeldTurn";
    internal const string VarDefector = "ZilleWar.World_Defector";

    public static void Register()
    {
        Variables.Register(VarZilleHeldTurn);
        Variables.Register(VarDefector);
    }

    public static void OnStep()
    {
        // Reports cannot be filed on the first step of the game; news and reports also read better once a turn is under way.
        if (!WorldSystems.Declared || WorldSystems.Step < 2)
        {
            return;
        }

        int w = WorldSystems.WarTurn;
        if (WorldSystems.Active)
        {
            if (w == 1)
            {
                OnDeclaration();
            }

            HomeFront(w);
            if (WorldSystems.Step >= 3)
            {
                Editorials(w);
                GoodNews(w);
            }

            // later in the turn, so the calls of the supply war have been taken first
            if (WorldSystems.Step >= 5)
            {
                Abroad(w);
            }

            if (WorldSystems.TwoWars)
            {
                TwoWars();
            }
        }
        else if (WorldSystems.WarEnded && WorldSystems.EndTurn > 0)
        {
            AfterWar(WorldSystems.TurnsSinceEnd);
        }
    }

    // ------------------------------------------------------------------ helpers

    private static int Turn => WorldSystems.Turn;

    private static void News(string key, string paper, string title, string text)
    {
        if (WorldSystems.Once($"N_{key}_{paper}"))
        {
            Publish($"W_{key}", paper, title, text);
        }
    }

    private static void Dispatch(string key, string token, string title, string text)
    {
        if (WorldSystems.Once($"R_{key}"))
        {
            Report($"W_{key}", token, title, text);
        }
    }

    private static Front.Phase FirstPhase() => Front.Of(1);

    private static bool Taken(string town) => Variables.GetBool(ZilleOperation.CapturedVar(town));
    private static bool Flag(string f) => Variables.GetBool(CityEvents.Flag(f));
    private static int Lever(SupplyWar.Lever l) => Variables.GetInt(SupplyWar.Count(l));
    private static string Tier => ZilleCampaign.Tier;

    // ------------------------------------------------------------------ the declaration's first consequences

    private static void OnDeclaration()
    {
        bool cooperated = Variables.GetBool("RiziaDLC.Decision_Turn04_WehlenInvestigation_Cooperate");
        Dispatch("Legation", SuzerainTokenName.RiziaCountryWehlen, "Our Legation Leaves Wraclawitz", P(
            "Given twelve hours to clear out by the Wehzek foreign ministry, our Wraclawitz legation staff crossed into Sordland " +
            "under police escort this morning. Porte Drazon answered in kind: the Wehzek embassy stands shut, its flag hauled " +
            "down before a crowd that made not a sound.",
            cooperated
                ? "Worse, the security liaison officers dispatched to Wraclawitz only days ago to help with the bombing investigation " +
                  "were held at the border for questioning before being turned loose. Wehzek radio wasted no time branding them " +
                  "\"the King's spies in borrowed suits.\""
                : "The staff put a match to the legation's archives before locking the doors. Nothing worth keeping stayed behind, " +
                  "or so our ambassador insists."));

        Dispatch("TreasuryCost", SuzerainTokenName.RiziaCityPorteDrazon, "The Treasury Counts the Cost of War", P(
            "Councilor Elena Werner's office has delivered its first ledger of the war to the palace, and the columns make grim " +
            "reading. Pay, fuel, shells, and requisitioned trains on the northern line will eat six billion guilders a quarter, " +
            "rising to nine billion if the fighting goes badly. Shipping across the Strait of Kreleck is already thinning out, " +
            "and insurers have hiked rates on every hull still chancing the water.",
            "One line at the memo's foot is underlined twice, scoring the page: \"The treasury can buy a short war. It cannot " +
            "afford a long one.\""));
    }

    // ------------------------------------------------------------------ the home front, every war turn

    private static void HomeFront(int w)
    {
        if (w < 2)
        {
            return;
        }

        string key = $"HomeFront_T{Turn}";
        switch (w)
        {
            case 2:
                bool rationed = Variables.GetBool("ZilleWar.Decree_FuelRationing");
                Dispatch(key, SuzerainTokenName.RiziaCityPorteDrazon, rationed ? "Ration Cards and Recruiting Posters" : "Petrol Queues and Recruiting Posters", P(
                    (rationed
                        ? "Porte Drazon handed out its first fuel ration cards this week; taxi drivers were already stamping their " +
                          "feet outside the town hall before dawn."
                        : "With the army buying up every drop of petrol it can lay hands on, pump prices have doubled, and Porte " +
                          "Drazon's drivers now queue in the dark before dawn.") +
                    (Variables.GetBool(ZilleOperation.CapturedVar("Zille"))
                        ? " Down every street, fresh recruiting posters plaster the walls: a soldier hoisting the golden banner " +
                          "over Zille harbor."
                        : " Down every street, fresh recruiting posters plaster the walls: a soldier pointing north, toward Zille."),
                    "Shopkeepers say coffee, sugar, and imported cloth cost twice what they did before strait trade slowed. For " +
                    "now, customers mutter and dig deeper into their purses. \"It is for Zille,\" one woman told a reporter, counting " +
                    "out her coins."));
                Dispatch($"Refugees_T{Turn}", SuzerainTokenName.RiziaCityMaveNortus, "Refugees on the Road to " + SafeTown(), P(
                    $"Rizian and Wehzek families from the Zille border villages have been straggling into {(SafeTown())} on foot " +
                    $"and by cart. The army has cleared the grain warehouses beside the station for relief posts, while the sanctuaries " +
                    $"of Brenas are gathering blankets.",
                    "Relief officials warn that the funds set aside for the refugees will run dry within weeks; their appeal to " +
                    "the Crown for more is already in."));
                break;
            case 3:
                Dispatch(key, SuzerainTokenName.RiziaCityBronaz, "The Long Shifts of Bronaz", P(
                    "Bronaz's factory floors have ground through twelve-hour shifts for months, and night-shift accidents have " +
                    "doubled. Union leaders who agreed to halt strikes \"for a short war\" have stopped whispering; they are asking " +
                    "in public how many months a short war gets.",
                    "Meanwhile, the first women's brigades have taken their places on the shell lines. Even the skeptical foremen " +
                    "admit, grudgingly, that output has climbed."));
                Dispatch($"Mothers_T{Turn}", SuzerainTokenName.RiziaCityPorteDrazon, "Mothers at the Ministry of War", P(
                    "Every morning this week, a few dozen women in black have stood vigil outside the Ministry of War, holding " +
                    "photographs of sons missing in Zille. They hold no banners and raise no chants. Clerks have quietly taken " +
                    "to slipping in by the side door.",
                    "Police have strict orders to leave them be. Still, our informants warn that the Voice of Rizia plans to run " +
                    "one of those photographs on its front page."));
                break;
            default:
                Dispatch(key, SuzerainTokenName.RiziaCityIza, "A Nation Tired of War", P(
                    "Iza greeted the war declaration with ringing sanctuary bells; now its recruiting office locks up at noon " +
                    "with nobody left to sign. Black armbands turn up at every market stall, and one by one the Su Omina banners " +
                    "have vanished from the balconies.",
                    "In the cafes, police informants report, nobody bothers lowering their voice to curse the war anymore. One " +
                    "word keeps coming back over the tables: \"enough.\""));
                break;
        }

        if (WorldSystems.ZilleCityHeld)
        {
            Dispatch($"Occupation_T{Turn}", WorldSystems.ZilleToken, "Under Military Administration", P(
                "Zille's military administrators report that bread, running water, and power are back across most districts of " +
                "the city. Wehzek officials who stayed put are being brought in for questioning and, for the most part, sent home.",
                Flag("Zille_Restraint")
                    ? "Orders to shield Wehzek residents have held. Foreign correspondents have walked the old town without minders, " +
                      "and the dispatches they wired home have been far gentler than anyone in the palace dared expect."
                    : "Down in the harbor district, Wehzek residents have been beaten and at least one house put to the torch. " +
                      "Military police have made arrests, too late to keep Wehzek radio from howling about \"pogroms under the " +
                      "golden banner.\""));
        }
    }

    // ------------------------------------------------------------------ the papers, every war turn

    private static void Editorials(int w)
    {
        if (w < 2)
        {
            return;
        }

        string key = $"Editorial_T{Turn}";
        bool strained = Tier is "Strained" or "Starved";
        if (w == 2)
        {
            News(key, "RH", "Rizia Answers the Call", P(
                "From Montaklar's mountain hamlets to the fishing ports of Valenqiris, Rizia's sons have surged forward at their " +
                "King's call. Quartermasters cannot keep uniforms and rifles in stock for the rush of volunteers, and in Iza the " +
                "line coiled twice around the Grandsanctuary.",
                strained
                    ? "Better still is the word from the front. Captured Wehzeks tell of half rations and scraped-bare magazines, " +
                      "and our officers see a garrison already cracking."
                    : "Across the line stands an obstinate foe, propped up across the strait by Wraclawitz and its patrons in " +
                      "Kyow. Our boys meet them head-on, steel-backed and cheered on by a united realm.",
                "Axa Victoria!"));
            News(key, "V", "The Bill Arrives", P(
                "The Voice of Rizia promised to tally what His Majesty's war costs ordinary folk. Here is the first instalment. " +
                (Variables.GetBool("ZilleWar.Decree_FuelRationing") ? "Fuel is rationed. " : "Fuel costs twice what it did, and " +
                                                                                             "the pumps suck air by noon. ") +
                (Variables.GetBool("ZilleWar.Decree_PriceControls")
                    ? "Bread still holds its old price only because the Treasury pays the bakers the difference. "
                    : "Even a loaf of bread costs more than last month. ") + "And because the northern line hauls troops instead of freight, " +
                                                                      "the farmers of Brenas are watching their harvest rot at " +
                                                                      "the sidings.",
                Variables.GetBool("ZilleWar.Decree_WarCensorship")
                    ? "As for the front, the censors still decide which figures Rizia may read, and so far they have cleared none. " +
                      "We would gladly print the cost of the war beside the bill for the shells. We suspect the censors would " +
                      "like to see both themselves."
                    : FirstPhase() is { Won: true }
                        ? "The palace splashes its Zille victory across the front page while pinning the casualty lists to its " +
                          "railings. Put both on the same sheet, Your Majesty, right beside the price of bread."
                        : FirstPhase() is { CitiesGained.Count: > 0 } first
                            ? $"The palace trumpets the capture of {Front.Join(first.CitiesGained)} on the front page while saying " +
                              $"next to nothing about Zille city, the prize this first phase was sent to take. Print the casualty " +
                              $"lists on the same page, and let the public judge."
                            : "Now the palace insists the first phase was never supposed to take Zille in one blow. Very well: " +
                              "show the nation the plan it was meant to follow, pinned right next to the bill."));
        }
        else if (w == 3)
        {
            News(key, "RH", "Steadfast", P(
                "No war worth winning ends in a single season, and no true Rizian ever expected this one to. The Royal Herald " +
                "salutes the families who have given their sons, the Bronaz factory hands forging their shells, and the women " +
                "of Porte Drazon knitting their socks.",
                "As for the defeatists muttering in corners that the fighting has dragged on long enough, let them ask whose cause " +
                "their whispering serves. The answer sits in Wraclawitz."));
            News(key, "V", "How Long?", P(
                "The war promised to be over by the harvest is still bleeding us. Several sheets of casualty lists now hang along " +
                "the palace railings, and nobody in government will dare say when the final one goes up.",
                "The Voice of Rizia is not asking the King to surrender Zille. We ask him to tell the nation how this ends and " +
                "what more it will cost. A monarch without an answer had no business lighting the match in Konstantium."));
        }
        else
        {
            News(key, "V", "Enough", P(
                "Week after week, another Brenas village turns fresh earth for a son. Week after week, the palace swears the next " +
                "operation will finish the job.",
                "The Voice of Rizia demands that the King seek an honorable peace through the Alliance of Nations, before this " +
                "war burns through whatever credit he has left at home and abroad."));
        }
    }

    // ------------------------------------------------------------------ abroad, as the war goes on

    private static void Abroad(int w)
    {
        if (w == 2)
        {
            bool turnedBack = WorldSystems.StraitClosedNow;
            News("ContanaConvoys", "G", turnedBack ? "Contanan Freighters Turned Back in the Strait" : "Contanan Aid Reaches Wehlen", P(
                "Three freighters chartered by United Contana have steamed for Wehlen under Valgish colors, carrying what Kyow's " +
                "Central Committee terms \"humanitarian and fraternal assistance.\" Western intelligence officials note a heavier " +
                "manifest: the holds also carry artillery shells and aircraft parts.",
                turnedBack
                    ? "Lespian warships halted the convoy in the Strait of Kreleck and escorted all three vessels to a Lespian " +
                      "port for inspection, where they remain. Kyow promptly denounced the stop as \"piracy in the service of " +
                      "a king.\""
                    : "Reports indicate the ships have already unloaded at Wehzek ports along the Strait of Kreleck. Military " +
                      "analysts expect a share of those crates to reach the Zille garrison within days."));
            Dispatch("ContanaConvoys", "Rizia_Faction_Event_CSP", "Contana Arms Wehlen", P(
                "Intelligence now confirms that United Contana is running arms to Wehlen behind Valgish flags. More troubling, " +
                "Contanan advisers have turned up in Wraclawitz for the first time since the peacekeeping brigade pulled out in " +
                "1943.",
                "Chairman Malenyev will not risk a single Contanan soldier. He has no need to, so long as the ships keep getting " +
                "through."));

            Dispatch("ValgslandFleet", SuzerainTokenName.RiziaCountryValgsland, "Valgsland Rattles Its Sabres", P(
                "Chancellor Emmerich Hegel has declared Markian Sea naval exercises \"for as long as aggression continues in South " +
                "Merkopa.\" Our naval attache counts two cruiser squadrons already at sea, with the Valgish submarine flotilla " +
                "placed on alert.",
                "Our embassy suspects the Chancellor means to rattle us, not shoot at us. Still, nobody there can swear to it, " +
                "and they have urged the Navy to keep its hulls out of the Markian Sea."));
            News("ValgslandFleet", "G", "Valgish Fleet Exercises as Zille War Continues", P(
                "Valgsland's fleet has steamed into the Markian Sea in force for maneuvers widely read as a pointed warning to " +
                "Rizia. Addressing the People's Congress, Chancellor Hegel dismissed the Zille war as \"the oldest kind of crime, " +
                "committed by the oldest kind of government.\"",
                "Lespian and Rumburgian naval officials say they are tracking every move. Nobody in Konstantium expects Valgish " +
                "guns to open fire, yet nobody is quite willing to rule it out either."));

            Dispatch("Agnolia", "Rizia_Country_Agnolia", "Agnolia Offers Its Good Offices", P(
                "Prime Minister Maartin Van Hoorten has offered to host Rizian and Wehzek envoys \"at any time, on any terms the " +
                "parties can agree.\" Agnolia, he pointed out, knows better than most what it means to share a coastline with " +
                "a larger neighbor.",
                "Our ambassador judges the invitation genuine enough, while noting that Agnolian shipyards have an equally genuine " +
                "appetite for Rizian contracts."));
        }

        if (w == 3)
        {
            Dispatch("Arcasia", SuzerainTokenName.RiziaFactionEventATO, "Arcasia Weighs In", P(
                "President Dwight Walker's special envoy has finished a tour of Konstantium and Thornbourgh, calling for \"a negotiated " +
                "settlement that respects the lawful expiry of the Zille lease.\" Our embassy notes that Wraclawitz somehow stayed " +
                "off his itinerary.",
                "No Arcasian soldier will bleed for Zille. Still, word out of Ventrie City is that Arcasian banks would welcome " +
                "a Rizian loan request, just as soon as the war ends and Zille's gold starts moving again."));

            bool yielded = Variables.GetString("ZilleWar.Valgsland_CallAnswer") == "yielded";
            bool softCable = Variables.GetString("ZilleWar.Valgsland_CableAnswer") is "guarantee" or "mitz";
            if (WorldSystems.LespiaCaleqabiz && !yielded && !Variables.GetBool(SupplyWar.VarLespiaWithdrawn))
            {
                Dispatch("ValgslandQabiz", SuzerainTokenName.RiziaCountryValgsland, "Valgish Destroyers Off Qabiz", P(
                    "Two Valgish destroyers have dropped anchor just past our territorial waters off Caleqabiz, sitting in plain " +
                    "view of the Lespian warships berthed at the refueling center. Chancellor Hegel terms it \"a courtesy visit " +
                    "to international waters.\"",
                    "Our naval commander at Qabiz had earthier words for the visit. He has requested clear orders, and begged " +
                    "patience of the Lespian captains, who have almost none to spare."));
                News("ValgslandQabiz", "V", "Caleqabiz: Zille All Over Again?", P(
                    "First the Crown invites one foreign fleet to berth in a Rizian harbor; now a second foreign navy lurks offshore " +
                    "to watch it. Twenty-five years ago, Zille was signed away to save a throne. The Voice of Rizia can only hope " +
                    "this King reads his history more closely than his advisers do."));
            }
            else if (!yielded && !softCable)
            {
                Dispatch("ValgslandArms", SuzerainTokenName.RiziaCountryValgsland, "Valgish Ports Serve Wehlen", P(
                    "Valgsland has dropped the pretense: its ports are now openly handling Contanan cargoes bound for Wehlen, " +
                    "with Valgish crews reportedly sailing several of the freighters. Chancellor Hegel calls it \"solidarity with " +
                    "a people under attack.\"",
                    "Our embassy thinks Valgsland will stop here. It adds, without much comfort, that Valgsland has stepped past " +
                    "every limit it promised to keep so far."));
            }

            if (WorldSystems.RumburgFavors >= 2 && !Variables.GetBool("ZilleWar.Rumburg_SaidNo"))
            {
                Dispatch("RumburgFatigue", SuzerainTokenName.RiziaCountryRumburg, "Grumbling in Thornbourgh", P(
                    "Questions have been asked in the Rumburgian parliament about the cost of the Rizian war to Rumburg's own treasury, " +
                    (SupplyWar.RumburgOilCut ? "and about the price of the gas that replaced Wehzek oil. " : SupplyWar.RumburgOilHalved ? "and about the price of the gas that half-replaced Wehzek oil. " : "and about the price of the credits and the rifles. ") +
                    "The Queen's ministers answered, curt and to the point.",
                    "Over dinner, a minister with just enough drink in him leaned across to tell our ambassador that Her Majesty's " +
                    "patience is \"a renewable resource, but not an infinite one.\""));
            }
        }
    }

    // ------------------------------------------------------------------ good news

    private static void GoodNews(int w)
    {
        if (w == 2)
        {
            // The Turn 5 council may or may not have issued war bonds (EarlyT5.VarWarBonds).
            bool bonds = Variables.GetBool(EarlyT5.VarWarBonds);
            Dispatch("WarBonds", SuzerainTokenName.RiziaCityPorteDrazon, "The Diaspora Sends Its Savings", P(
                bonds
                    ? "Families who left Zille during the lease and the Wehlen Civil War, now settled in Thornbourgh, Ventrie " +
                      "City, and Agnolia's ports, have been buying Rizian war bonds at a clip that caught the treasury off guard. " +
                      "More than a few remittances arrive with letters addressed simply to \"the King, for Zille.\""
                    : "Families who left Zille during the lease and the Wehlen Civil War, now settled in Thornbourgh, Ventrie " +
                      "City, and Agnolia's ports, have been mailing money to the palace in plain envelopes marked simply \"the " +
                      "King, for Zille.\" With no war bonds issued by the Crown, the treasury has had to open a special account " +
                      "just for gifts.",
                bonds
                    ? "Councilor Werner's office expects the bonds to pull in three billion guilders a quarter for as long as " +
                      "the fighting lasts. Her clerks have not forgotten the catch: every single note comes due one day."
                    : "Councilor Werner's office calls the totals modest, yet swears those letters are the finest news to cross " +
                      "its desks since war was declared."));
            News("Volunteers", "RH", "They Came Home to Fight", P(
                $"Standing in line at the {(SafeTown())} depot this week were forty young men who had never once set foot in Rizia. " +
                $"Born in Thornbourgh and Perla to families who fled Zille, every one of them paid his own passage just to enlist.",
                "\"My grandmother held on to the key to her house in Zille for twenty-five years,\" one recruit told the Royal " +
                "Herald. \"I gave her my word I would be the one to turn the lock.\""));
        }

        // A Wehzek officer crosses the lines with the garrison's maps: a real blow to the garrison.
        if (w >= 2 && !Variables.GetBool(VarDefector) && (w >= 3 || ZilleCampaign.Strength >= 6))
        {
            Variables.Set(VarDefector, true);
            if (ZilleCampaign.Strength > 3)
            {
                ZilleCampaign.Strength -= 1;
            }

            Dispatch("Defector", SuzerainTokenName.RiziaCityMontaklar, "A Wehzek Officer Crosses the Lines", P(
                $"Two nights ago, a Wehzek coastal artillery major stepped across our lines at {(SafeTown())} waving a white handkerchief, " +
                $"a briefcase stuffed with maps under his arm. A Bludish Golcondist by his own account, he claims he had his fill " +
                $"of watching his men starve on half rations while Wraclawitz officers peddled the garrison's fuel on the black " +
                $"market.",
                "After two days hunched over his maps, the General Staff judges them genuine. Every gun position along the Zille " +
                "coast is marked, along with the night convoy timetable. \"That man just bought us a month,\" one staff officer " +
                "muttered."));
            News("Defector", "G", "Wehzek Officer Defects to Rizia", P(
                "A Wehzek artillery officer has defected to Rizia carrying detailed plans of Zille's defenses, if the Rizian General " +
                "Staff is to be believed. Wehzek state radio certainly took him seriously, branding the man \"a traitor and a " +
                "drunk\" before its announcer had even finished reading his name.",
                "If the claim checks out, Wraclawitz will have uncomfortable questions to face over morale inside the Zille garrison."));
        }

        int heldTurn = Variables.GetInt(VarZilleHeldTurn);
        if (WorldSystems.ZilleCityHeld && heldTurn == 0)
        {
            Variables.Set(VarZilleHeldTurn, Turn);
            // Foreshadows the consulate files (SupplyVoices "The Consulate Files", or the Turn 8 security brief).
            Dispatch("DiplomaticQuarter", WorldSystems.ZilleToken, "The Diplomatic Quarter", P(
                "Along Zille's harbor front, the foreign consulates survived the fighting with little worse than shattered glass. " +
                "Nearly every delegation caught the last ferries out before our columns reached the city. Only the Lespians stayed " +
                "put, shutters latched tight, feeding paper into a courtyard fire for two straight days.",
                "Next door, the departing Wehzek police set their own headquarters ablaze, only for the rain to drown the fire " +
                "short of the basement archives. Our engineers have orders to crate whatever survived and ship the lot to Porte " +
                "Drazon unread."));
        }
        else if (WorldSystems.ZilleCityHeld && Turn > heldTurn)
        {
            Dispatch("MarketDay", WorldSystems.ZilleToken, "Market Day in Zille", P(
                "Zille's waterfront fish market opened for business this week, the first time since the fighting started. Rizian " +
                "and Wehzek fishermen stood shoulder to shoulder hawking their catch just as they did before the war, watched " +
                "over by a few bored military policemen.",
                "Since the morning our troops marched in, a Rizian flag has hung from one old woman's window without coming down " +
                "once. She told our officers she had kept it folded away in her linen chest since 1927."));
            // Not under Mark Farus' byline: his column follows the phases of the operation, and one runs this turn as well.
            News("MarketDay", "RH", "Zille Remembers", P(
                "Zille's children have picked up the Rizian anthem faster than our soldiers have learned the city's streets. Every " +
                "evening, as the fishing boats glide in, their voices carry across the harbor, a little out of tune and unmistakable.",
                "Shutters stay drawn in the Wehzek quarter, and fear lingers behind more than a few of them. Even so, Zille has " +
                "its pulse back, and it beats once more under our flag."));
        }
    }

    // ------------------------------------------------------------------ two wars at once

    /// <summary>
    /// The first of Mave Nortus, Dapalle and Balle that Wehlen does not hold (a front town that is in Rizian hands), else Iza
    /// (which Wehlen never reaches), as <see cref="AfterAction.RearTown"/>. It once fell back to Mave Nortus, an occupied town.
    /// </summary>
    private static string SafeTown()
    {
        foreach (string t in new[] { "Mave Nortus", "Dapalle", "Balle" })
        {
            if (!Variables.GetBool(WarFlags.Occupied(t)))
            {
                return t;
            }
        }

        return "Iza";
    }

    private static void TwoWars()
    {
        int first = Variables.GetInt(WorldSystems.VarTwoWarsTurn);
        bool lespia = WorldSystems.LespiaHelps;
        News("TwoFronts", "G", "The Golden Kingdom on Two Fronts", P(
            "Already locked in combat with Wehlen in Zille, the Kingdom of Rizia has now opened war against the Grand Duchy of " +
            "Pales. Fighting two neighbors at once is a gamble few Merkopan states have dared try, and military analysts doubt " +
            "Rizia holds the divisions, fuel or ships to sustain it for long.",
            "In Konstantium, the diplomats who liked to brush off the Zille war as \"a local dispute\" have quietly dropped the " +
            "phrase. " +
            (lespia && Variables.GetInt("RiziaDLC.War_Pales_LespianSupport") > 0
                ? "Lespia, currently patrolling the Strait of Kreleck for Rizia with one hand while arming Pales with the other, " +
                  "has declined to say which war it actually backs."
                : lespia
                    ? "Lespia, whose navy still patrols the Strait of Kreleck for Rizia, has offered not a syllable on the second " +
                      "war."
                    : "The Alliance's Security Committee is widely expected to call an emergency session.")));
        News("TwoFronts", "RH", "Axa Victoria, North and South", P(
            "Twice in a single year, Rizia's enemies have refused to yield what is ours, and twice His Majesty has answered them " +
            "in full. South toward Pales and north into Zille, our regiments march beneath one golden banner.",
            "Let the chancelleries of Merkopa tally our divisions on their little ledgers. The Royal Herald counts Rizian hearts " +
            "instead, and we have more than enough for every front."));
        News("TwoFronts", "V", "Two Wars, One Treasury", P(
            "First the King declared war on Wehlen from a foreign capital. Now he has dragged us into Pales as well. The same " +
            "farm boys packed onto night trains heading north are being shipped south, while a treasury already gasping under " +
            "one war is told to foot the bill for two.",
            "\"Butcher Romus.\" That is what the crowds in Bronaz have started calling him, and we wish we could say they were " +
            "wrong."));

        Dispatch("TwoFronts_Staff", SuzerainTokenName.RiziaCityMontaklar, "Two Fronts, One Army", P(
            "In Montaklar, the General Staff has split its maps across two tables, one for Pales and one for Zille, and the tempers " +
            "between them are wearing thin. Every division, fuel train and ship assigned to one front now sparks an argument from " +
            "the officers of the other.",
            "The staff's first verdict pulls no punches: Rizia can press one front while holding the other, not run two offensives " +
            "for long."));
        // Beatrice may already have told him on the telephone that Rumburg is done paying for Zille (SupplyBeatrice).
        bool saidNo = Variables.GetBool(SupplyWar.VarRumburgSaidNo);
        Dispatch("TwoFronts_Rumburg", SuzerainTokenName.RiziaCountryRumburg, "A Letter from Queen Beatrice", P(
            "\"Romus,",
            "Two wars, my dear. Really. My ministers asked this morning whether my brother-in-law actually has a plan, and for " +
            "once I had nothing clever to give them.",
            saidNo
                ? "When I told you on the telephone that Rumburg could do no more for Zille, I scarcely imagined you would read " +
                  "that as an invitation to start a second war. You will have what Rumburg owes GRACE in Pales, and not one crate " +
                  "beyond it. Finish one of them. Soon."
                : "Rumburg will stand by you in Pales, just as we have in Zille. Whatever Wraclawitz likes to whisper, however, " +
                  "my treasury is not bottomless, and I have no intention of paying twice over for both of your adventures. Finish " +
                  "one of them. Soon.",
            "Beatrice\""));
        Dispatch("TwoFronts_Wehlen", SuzerainTokenName.RiziaCountryWehlen, "Smolak Salutes Pales", P(
            "President Smolak has wasted no time sending a public note of solidarity to Grand Duke Axel Reinhart, saluting Pales " +
            "and Wehlen as \"two small nations who have learned the hard way what a Rizian king's friendship is worth.\"",
            "Our agents see no Wehzek troops moving toward Pales; Wehlen has not a man to spare. Still, Palesian radio had Smolak's " +
            "words on the air within the hour."));

        if (Turn > first)
        {
            News($"TwoFronts_T{Turn}", "V", "Two Wars, Which Son?", P(
                "In Dapalle, a mother told our reporter her elder son is in Zille and her younger in Pales. She no longer reads " +
                "the communiques, she said: she cannot tell which of the two to dread.",
                "It should not take a newspaper to remind the palace that a kingdom can only bleed so many sons."));
        }
    }

    // ------------------------------------------------------------------ after the war

    private static void AfterWar(int since)
    {
        if (since < 1)
        {
            return;     // the war's end itself is in the papers already
        }

        if (WorldSystems.Liberated)
        {
            if (since == 1)
            {
                Dispatch("Reconstruction", SuzerainTokenName.RiziaCityPorteDrazon, "Rebuilding Zille", P(
                    "Councilor Werner's office has sent over the bill for putting Zille back together: the harbor piers, the rail " +
                    "line to Nanta, and the power stations that keep the mines running. The treasury will feel the strain for " +
                    "some time to come.",
                    "You have to read past the halfway mark of her memorandum for the good news. Engineers expect the Auremina " +
                    "mines back in operation within months, and Zille's docks are already working the first Rizian cargoes in " +
                    "a generation."));
                News("GoldReturns", "G", "Zille Gold Returns to Rizian Hands", P(
                    "Now that Zille sits back under Rizian sovereignty, analysts expect the region's gold mines to resume output " +
                    "within the year. Rizian Royal Gold is wasting no time, announcing plans to return its headquarters to the " +
                    "city of Zille.",
                    "Wehlen has not recognized the change, and nobody has asked the AN to bless it. The markets, unsentimental " +
                    "as ever, already treat the matter as settled."));
                Dispatch("HegelPrecedent", SuzerainTokenName.RiziaCountryValgsland, "Hegel Calls Our Victory a Precedent", P(
                    "Chancellor Emmerich Hegel did not mince words over our victory in Zille, calling it \"a precedent Valgsland " +
                    "will not allow to be repeated.\" He has now proposed that the Contanan Security Pact guarantee the borders " +
                    "of its partners in South Merkopa.",
                    "Our embassy reads the proposal as a signal to Pales and Morella quite as much as to Porte Drazon."));
                if (Taken("Nanta"))
                {
                    News("Inovitz", "RH", "Inovitz Stays in Nanta", P(
                        "The Wehzek singer Marzcel Inovitz has no plans to abandon the seaside mansion outside Nanta he has called " +
                        "home for twenty years, nor will he be packing for Wehlen. \"My house is in Nanta, my audience is in Nanta, " +
                        "and my mother is buried in Nanta,\" he told reporters. \"Which flag flies over the town hall is a matter " +
                        "for kings.\"",
                        "Next month he steps onto a Porte Drazon stage for his first concert as a resident of the Kingdom. Every " +
                        "ticket vanished in an hour."));
                    News("Inovitz", "V", "A Song for Both Sides", P(
                        "Mark the date: for once, the Voice of Rizia and the Royal Herald agree on something. Marzcel Inovitz " +
                        "should stay. If Zille's Wehzeks are ever to become Rizians, they will need more welcomes like the one " +
                        "his concert is sure to draw, and far fewer like what some of them met in the harbor district."));
                }
            }
            else if (since == 2)
            {
                Dispatch("WehzekResidents", WorldSystems.ZilleToken, "The Wehzeks Who Stayed", P(
                    "Wehzek delegates from Zille and Nanta, most of them born in the region during the lease, have come to the " +
                    "military administration asking for written guarantees: their property, their schools, their right to worship.",
                    "The administration promised an answer from Porte Drazon. Su Omina has promised one of its own, and nobody " +
                    "watching doubted which of the two promises the delegation believed."));
            }

            return;
        }

        // Elena Werner's warning at the Turn 5 council: patriotism is the cheapest money there is, until the war goes badly.
        if ((WorldSystems.Defeated || WorldSystems.Ceasefire) && since == 1 && Variables.GetBool(EarlyT5.VarWarBonds) &&
            WorldSystems.Once("R_WarBondsDue"))
        {
            Il2CppPixelCrushers.DialogueSystem.Lua.Run(
                "Variable[\"RiziaDLC.Resources_Budget\"] = (Variable[\"RiziaDLC.Resources_Budget\"] or 0) - 1");
            Report("W_WarBondsDue", SuzerainTokenName.RiziaCityPorteDrazon, "The War Bonds Fall Due", P(
                // a divided end (Zille city held) is not the rout a lost war is
                WorldSystems.Defeated && WorldSystems.ZilleCityHeld
                    ? "The war bonds issued after Konstantium were sold on the promise of a Rizian Zille. With an armistice line " +
                      "dividing the province, they now trade at half their face value, and small holders have begun queuing at " +
                      "the Royal Treasury."
                    : WorldSystems.Defeated
                    ? "The war bonds issued after Konstantium now trade on the Porte Drazon exchange at a third of their face " +
                      "value. Since the news from Zille, small holders have queued outside the Royal Treasury every morning to " +
                      "sell them back."
                    : "The war bonds issued after Konstantium were sold on the promise of a Rizian Zille. With a ceasefire line " +
                      "dividing the province, they now trade at half their face value, and small holders have begun queuing at " +
                      "the Royal Treasury.",
                "Councilor Werner has bought back the first of these bonds to stop the panic, at a cost of three billion guilders. " +
                "Her covering note to the palace is a single line: \"I said patriotism would become the most expensive money there " +
                "is. I take no pleasure in being right.\""));
        }

        // A lost war that still holds Zille city (the "divided" outcome): the army falls back on the city, not across the river.
        if (WorldSystems.Defeated && WorldSystems.ZilleCityHeld)
        {
            if (since == 1)
            {
                bool hills = Taken("Auremina");
                Dispatch("ArmyHolds", WorldSystems.ZilleToken, "Digging In on the Armistice Line", P(
                    hills
                        ? $"What began as a stopping line is already hardening into a frontier. The Royal Army is cutting trenches " +
                          $"into the ridges north of Auremina, stringing wire across the coast road, and building observation posts " +
                          $"close enough to watch Wehzek sentries change the guard outside {Front.WehzekWords}."
                        : "What began as a stopping line is already hardening into a frontier. The Royal Army is digging a ring " +
                          "of trenches past Zille city's last tram stop, stringing wire across the valley road, and setting up " +
                          "observation posts aimed straight at the Wehzek positions in the hills.",
                    "Down on the waterfront, the warehouses are packed with refugees from the villages beyond the line, the same " +
                    "people who cheered our columns a few weeks back. Most say they dare not go home."));
                Dispatch("ReprisalsHills", WorldSystems.ZilleToken, "Reprisals in the Hills", P(
                    "Word filtering back from behind Wehzek lines is grim: arrests in every village that welcomed our troops. " +
                    "Former organizers of the Ariana Toras Association are being hunted by name, and the families of Su Omina " +
                    "members have been ordered to leave.",
                    "Inside Zille city itself, residents have started pulling our officers aside to ask, in low voices, what becomes " +
                    "of them if the army pulls out."));
                News("DefeatHeld", "V", "Half a Victory, Whole Graves", P(
                    "The King still holds Zille city, and the palace expects us to call that a triumph. In truth, he holds a city " +
                    "kept alive by sea, with a Wehzek army camped a few miles up the road and a president who has vowed to come " +
                    "back for it.",
                    "His Majesty owes this nation an accounting. And to the hill villagers who hung out our flag and are paying " +
                    "the price for it now, he owes something better than silence."));
            }

            return;
        }

        if (WorldSystems.Defeated)
        {
            if (since == 1)
            {
                Dispatch("ArmyHome", SuzerainTokenName.RiziaCityMaveNortus, "The Reservists Come Home", P(
                    $"The first battalions stood down from Zille rolled back across the river at {(SafeTown())} this week, handing " +
                    $"the armistice line over to the regulars. Nobody brought out a band or lined the road to cheer. Townspeople " +
                    $"simply carried water to the trucks and kept their questions to themselves.",
                    "Refugees from the Zille villages who trailed the army south now pack the warehouses by the station. Most " +
                    "say they dare not go back."));
                Dispatch("Reprisals", WorldSystems.ZilleToken, "Reprisals in Zille", P(
                    "Our sources inside Zille report arrests sweeping through every district that welcomed our troops. Former " +
                    "organizers of the Ariana Toras Association are being hunted by name, and the families of Su Omina members " +
                    "have been ordered out of the region.",
                    "Smolak Square has been scrubbed down and freshly painted, and the President's portrait looks out over it " +
                    "once more."));
                News("Defeat", "V", "The Price of Pride", P(
                    (Front.Held.Count > 0
                        ? $"Our soldiers hold {Front.HeldWords}, but Zille city, the prize the King promised, is further away today than it " +
                          "was before the war. Wehlen calls the lease void, the Alliance calls us aggressors, "
                        : "Zille is further away today than it was before the war. Wehlen calls the lease void, the Alliance calls us aggressors, ") +
                    "and the families of Zille who hung out our flag are paying for it in Wehzek prisons.",
                    "The King owes this country an accounting. He owes the people of Zille something harder still: never to forget " +
                    "them."));
            }

            return;
        }

        if (WorldSystems.Ceasefire && since == 1)
        {
            Dispatch("ArmisticeLine", WorldSystems.ZilleToken, "Life on the Armistice Line", P(
                "AN observers in blue armbands now walk the Zille ceasefire line. Farmers on either side must carry a pass just " +
                "to work their own fields, and in one border village a wedding had to be held in two halves, separated by the " +
                "wire.",
                "Neither army has climbed out of its trenches, and neither capital calls this peace."));
            Dispatch("SmolakLine", SuzerainTokenName.RiziaCountryWehlen, "Smolak Calls the Line a Wound", P(
                "Addressing the Wehzek parliament, President Smolak called the Zille ceasefire line \"a wound, not a border,\" " +
                "vowing that Wehlen will put the question back on the table at every session of the Alliance of Nations until " +
                "it is closed.",
                "Word from our embassy in Sordland is plainer: Wehlen is buying artillery from anyone willing to sell."));
        }
    }
}
