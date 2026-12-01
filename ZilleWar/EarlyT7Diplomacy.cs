using SuzerainModdingKit;
using static ZilleWar.Talk;
using static ZilleWar.EarlyT7;

namespace ZilleWar;

/// <summary>Turn 7 abroad: Queen Beatrice in Thornbourgh, Duke Reinhart in Porte Drazon, Supreme Wiseman Azmal in Derdia.</summary>
internal static class EarlyT7Diplomacy
{
    private const string Beatrice = "Beatrice Livingston (R)";
    private const string Laurento = "Laurento Esquibel";
    private const string Axel = "Axel Reinhart";
    private const string Azmal = "Jorga Azmal";
    private const string Sal = "Sal Ignacius";

    /// <summary>Some phase of the war took Zille city, even if Wehlen took it back (set every step from the phase history).</summary>
    private const string VarCityEverTaken = "ZilleWar.E7_ZilleCityEverTaken";
    /// <summary>Some phase of the war took any Zille city (Zille, Auremina, Isor or Nanta), even if Wehlen took it back.</summary>
    internal const string VarAnyCityEverTaken = "ZilleWar.E7_AnyCityEverTaken";

    public static void Register()
    {
        Variables.Register(VarCityEverTaken);
        Variables.Register(VarAnyCityEverTaken);
        RegisterRumburg();
        RegisterDuke();
        RegisterDerdia();
        RegisterDerdiaSubs();
    }

    public static void OnStep()
    {
        if (Variables.GetBool(WarFlags.Declared))
        {
            bool taken = Front.EverTaken("Zille");
            if (Variables.GetBool(VarCityEverTaken) != taken)
            {
                Variables.Set(VarCityEverTaken, taken);
            }

            bool any = Front.Cities.Any(Front.EverTaken);
            if (Variables.GetBool(VarAnyCityEverTaken) != any)
            {
                Variables.Set(VarAnyCityEverTaken, any);
            }
        }
    }

    // ------------------------------------------------------------------ c389 Rumburg

    private static void RegisterRumburg()
    {
        const string conv = "Rizia/Turn 7/FPnT_RumburgMeeting";
        var t = new Talk(conv, "ZilleWar.E7.Rumburg.");
        string bffUsed = $"({Num(SupplyWar.Count(SupplyWar.Lever.BffRaids))} > 0 or {Num(SupplyWar.Count(SupplyWar.Lever.BffFighters))} > 0)";
        string fundBff = "Variable[\"RiziaDLC.Diplomacy_Wehlen_FundBFF\"] == true";

        // Romus defending "my agreement with Wiktor Smolak": there is no agreement, there is a war.
        Vanilla.Require(conv, 685, Peace);
        Vanilla.Require(conv, 1048, Peace);
        Vanilla.Require(conv, 1099, Peace);   // "If Smolak found out, he'd hold on to Zille forever."

        // Rumburg is only starving Smolak of oil money if it stopped buying Wehzek oil (Turn 3 deal, or the embargo on the telephone).
        // (unless vanilla has cancelled the Turn 3 deal since, for missed gas deliveries)
        const string rumburgEmbargo = "(" + SupplyWar.LuaOilCut + " or " + SupplyWar.LuaOilHalved + ")";
        t.Variant("Pry868", 868, new[] { 867 }, $"({Act}) and {rumburgEmbargo}", Beatrice,
            "\"Have you already forgotten who's squeezing Smolak for you? Whose oil embargo do you suppose is starving his garrison " +
            "in Zille?\"",
            new[] { "#897", "#882", "#885", "#886", "#888" });
        t.Variant("Pry868b", 868, new[] { 867 }, $"({Act}) and not {rumburgEmbargo}", Beatrice,
            "\"Short memory, Romus. Who do you suppose has stood beside Rizia at the Alliance against Smolak while Valgsland howls? " +
            "Rumburg.\"",
            new[] { "#897", "#882", "#885", "#886", "#888" });
        t.Variant("Contacts933", 933, new[] { 886, 934 }, Act, Beatrice,
            "\"Rumburg keeps certain friends inside Wehlen. Say the word, and your little war in Zille gets much shorter.\"", new[] { "#935" });
        t.Variant("Laurento1082", 1082, new[] { 1084 }, Act, Laurento,
            "\"Violence over Zille has never sat well with me, Your Excellency. Yet our boys are already trading fire there; I " +
            "can hardly fuss if the Bluds lend a hand.\"", new[] { "#1098", "#1094", "#1100", "#1351" });

        // After the war. Liberated: Zille is ours, so Rumburg's pitch is that the Bluds keep Smolak too busy to take it back.
        // Divided or lost: "the reclamation of Zille" still reads true (the rest of it, or all of it).
        t.Variant("Pry868Lib", 868, new[] { 867 }, Lib, Beatrice,
            "\"And who, pray tell, stood at your shoulder while you pried Zille from Wehzek hands? Gratitude fades awfully fast, " +
            "dear.\"",
            new[] { "#897", "#882", "#885", "#886", "#888" });
        t.Variant("Pry868Part", 868, new[] { 867 }, Part, Beatrice,
            "\"And how, my dear, do you plan to pry the rest of Zille from Wehzek hands without Rumburg?\"",
            new[] { "#897", "#882", "#885", "#886", "#888" });
        t.Variant("Pry868Lost", 868, new[] { 867 }, Lost, Beatrice,
            "\"You haven't given up on Zille, have you? It can still be reclaimed, Romus, provided you accept the right sort of " +
            "help.\"",
            new[] { "#897", "#882", "#885", "#886", "#888" });
        t.Variant("Contacts933Lost", 933, new[] { 886, 934 }, Lost, Beatrice,
            "\"Rumburg has quiet friends inside Wehlen who could still make Zille a misery for Smolak to hold. Hardly too late " +
            "for that, is it?\"",
            new[] { "#935" });
        t.Variant("Contacts933Lib", 933, new[] { 886, 934 }, Lib, Beatrice,
            "\"We keep certain friends inside Wehlen. Give them a little encouragement, and Smolak will be far too busy at home " +
            "to eye Zille again.\"",
            new[] { "#935" });
        t.Variant("Contacts933Part", 933, new[] { 886, 934 }, Part, Beatrice,
            "\"Rumburg has useful friends inside Wehlen. Set them loose behind Smolak's line in Zille, and he may decide the rest " +
            "of it isn't worth the headache.\"",
            new[] { "#935" });
        t.Variant("Monqiz908Lib", 908, new[] { 907 }, Lib, Laurento,
            "\"Quite right, Your Majesty. Zille has only just come home; bargaining away another piece of Rizia now would be a " +
            "bitter irony.\"", new[] { "#917" });
        t.Variant("Monqiz908Part", 908, new[] { 907 }, Part, Laurento,
            "\"Quite right, Your Majesty. Part of Zille still lies in Wehzek hands; trading away another piece of Rizia now would " +
            "be folly.\"",
            new[] { "#917" });
        const string busy = "\"Buying bloodshed goes against every instinct I have, Your Majesty. Still, if the Bluds keep Smolak's " +
                            "hands full, they stay off Zille.\"";
        t.Variant("Laurento1081Lib", 1081, new[] { 1079 }, Lib, Laurento, busy, new[] { "#1098", "#1099", "#1100", "#1351" });
        t.Variant("Laurento1082Lib", 1082, new[] { 1084 }, Lib, Laurento, busy, new[] { "#1098", "#1094", "#1100", "#1351" });
        // a treaty signed before this meeting (the war ended on T4 or T5) may already have won back Auremina or Mave Nortus at a table
        string gave = $"Variable[\"{ZilleTreaty.VarSigned}\"] == true and (Variable[\"{ZilleTreaty.Term("Aure")}\"] == true or " +
                      $"Variable[\"{ZilleTreaty.Term("MaveBack")}\"] == true or Variable[\"{ZilleTreaty.Term("Mave")}\"] == true)";
        t.Variant("Laurento1082Over", 1082, new[] { 1084 }, $"{Over} and {WarFlags.LNot(WarFlags.Liberated)} and not ({gave})", Laurento,
            "\"I still recoil at bloodshed over Zille, truly. Yet the army has already pushed as far as it can, and Smolak would " +
            "not yield a single village at a table. Backing resistance from within may be our last hand.\"",
            new[] { "#1098", "#1094", "#1100", "#1351" });
        t.Variant("Laurento1082Gave", 1082, new[] { 1084 }, $"{Over} and {WarFlags.LNot(WarFlags.Liberated)} and ({gave})", Laurento,
            "\"I take no pleasure in endorsing violence over Zille. Even so, the army did all it could, and the treaty wrung out " +
            "every inch Smolak was ever going to yield. Resistance from within may be our last card.\"",
            new[] { "#1098", "#1094", "#1100", "#1351" });
        t.Variant("Bff1076Lib", 1076, new[] { 1069 }, Lib, Romus, "\"Hmm. Is that how you help us keep Zille, then?\"", new[] { "#1077" });
        t.Variant("Bff1088Lib", 1088, new[] { 1075 }, Lib, Beatrice,
            "\"Keep Smolak busy putting out fires at home, and he won't have the nerve to reach for Zille again.\"", new[] { "#1090" });
        t.Variant("Bff1089Lib", 1089, new[] { 1087 }, Lib, Beatrice,
            "\"Let Smolak chase his own rebels around Wehlen; it leaves him no soldiers to throw at Zille.\"", new[] { "#1090" });
        t.Variant("Bff1092Lib", 1092, new[] { 1091 }, Lib, Beatrice,
            "\"A messy little struggle that keeps Smolak's eyes glued to home, not Zille.\"", new[] { "#1090" });
        t.Variant("Bff1150Lib", 1150, new[] { 1077 }, Lib, Beatrice,
            "\"So far, Rumburg has been quietly backing the Bluds' fight in northern Wehlen. As long as Smolak is bleeding to " +
            "hold his own north, he has no troops to spare for Zille.\"", new[] { "#1090" });
        t.Variant("Bff1151Lib", 1151, new[] { 1090 }, Lib, Laurento,
            "\"Forgive me, Your Excellency, but Zille is already ours. Why should Rizia foot the bill for a war in northern Wehlen?\"", new[] { "#1152" });
        Vanilla.Require(conv, 1093, WarFlags.LNot(WarFlags.Liberated));   // "our existing resistance plans" in a Zille that is ours
        t.Variant("Bff1097Lib", 1097, new[] { 1353 }, Lib, Romus,
            "\"The Bluds will keep Smolak on edge with or without Rizian gold. We'd merely be tilting the odds.\"", new[] { "#1103" });
        t.Variant("Bff1131Lib", 1131, new[] { 1128 }, Lib, Romus,
            "\"Very well. Rizia will split the cost of the Bludish Freedom Front with Rumburg, so long as Smolak stays clear of " +
            "Zille.\"", new[] { "#1133" },
            cost: "-1 Budget");
        t.Variant("Bff1142Lib", 1142, new[] { 1140 }, Lib, Romus,
            "\"No need to twist my arm, Your Excellency. I'll gladly back the Bludish Freedom Front, provided Smolak stays too " +
            "busy to glance south.\"",
            new[] { "#1133" }, cost: "-1 Budget");

        // --- "I have not yet broached the subject of Zille." (the car, no Pales war)
        int[] zilleParents = { 1473, 1477, 1486, 1492 };
        t.Variant("ZilleAct", 1300, zilleParents, Act, Beatrice, "\"Now. Zille.\"", new[] { "RAct" });
        // Beatrice's verdict on the war, either unprompted in the car (1300, "And Zille. ...") or when the King raises it after
        // making amends (1326 answers "Now let's talk about Zille", which leads into the vanilla BFF offer in peacetime).
        string partCf = $"{Part} and {KingCf}", partArm = $"{Part} and {NoKingCf}";
        string lostCf = $"{Lost} and {KingCf}", lostArm = $"{Lost} and {NoKingCf}";
        // she asked for an end date in her last call and the ceasefire gave it to her (SupplyWar: +1 Rumburg standing, once)
        string thanked = $"Variable[\"{SupplyWar.VarRumburgCeaseThanked}\"] == true";
        // a lost war (Zille city Wehzek) can still leave Rizia holding other cities, or follow a phase that took the city and lost it
        string heldSome = "(" + string.Join(" or ", new[] { "Auremina", "Isor", "Nanta" }.Select(c => $"Variable[\"{ZilleOperation.CapturedVar(c)}\"] == true")) + ")";
        string everCity = $"Variable[\"{VarCityEverTaken}\"] == true";
        string notThanked = $"Variable[\"{SupplyWar.VarRumburgCeaseThanked}\"] ~= true";
        foreach ((string sfx, int entry, int[] parents, string lead) in new[]
                 {
                     ("", 1300, zilleParents, "And Zille. "),
                     ("Ask", 1326, new[] { 1325 }, "Zille. "),
                 })
        {
            t.Variant("ZilleLib" + sfx, entry, parents, Lib, Beatrice,
                $"\"{lead}I'll admit it, I never thought Smolak would buckle that fast. Well played, Romus. Truly.\"", new[] { "RLib" });
            t.Variant("ZillePartArm" + sfx, entry, parents, partArm, Beatrice,
                $"\"{lead}Half a prize, from what I hear. You got the city and its harbor, while Smolak squats behind an armistice " +
                $"line with the rest.\"",
                new[] { "RPart1", "RPart2", "RDef3" });
            t.Variant("ZillePartCfT" + sfx, entry, parents, $"{partCf} and {thanked}", Beatrice,
                $"\"{lead}A ceasefire, with the harbor in your pocket. You gave me my end date, Romus. Rumburg remembers that too.\"",
                new[] { "RCf1", "RCf2", "RPart2" });
            t.Variant("ZilleLostCfT" + sfx, entry, parents, $"{lostCf} and {thanked} and not ({everCity})", Beatrice,
                $"\"{lead}A ceasefire, before your army even reached the city. Still, you gave me my end date, Romus. Rumburg remembers that.\"",
                new[] { "RCf1", "RCf2", "RDef3" });
            t.Variant("ZilleLostCfTBack" + sfx, entry, parents, $"{lostCf} and {thanked} and {everCity}", Beatrice,
                $"\"{lead}A ceasefire, after Smolak took the city back from you. Still, you gave me my end date, Romus. Rumburg remembers that.\"",
                new[] { "RCf1", "RCf2", "RDef3" });
            t.Variant("ZillePartCf" + sfx, entry, parents, $"{partCf} and {notThanked}", Beatrice,
                $"\"{lead}A ceasefire, with the harbor tucked in your pocket and the rest left in Smolak's lap. How terribly polite " +
                $"of you.\"",
                new[] { "RCf1", "RCf2", "RPart2" });
            t.Variant("ZilleLostArm" + sfx, entry, parents, $"{lostArm} and not {heldSome} and not ({everCity})", Beatrice,
                $"\"{lead}I warned my ministers Smolak wouldn't let go easily. I did not expect him to walk away keeping every " +
                $"last inch.\"",
                new[] { "RDef1", "RDef2", "RDef3" });
            t.Variant("ZilleLostArmHeld" + sfx, entry, parents, $"{lostArm} and {heldSome}", Beatrice,
                $"\"{lead}Smolak kept the city and the harbor, I hear. You're left with the scraps around it and an awfully long " +
                $"line to supply.\"",
                new[] { "RDef1", "RDef2", "RDef3" });
            t.Variant("ZilleLostArmBack" + sfx, entry, parents, $"{lostArm} and not {heldSome} and {everCity}", Beatrice,
                $"\"{lead}You had the city, I'm told, and then you didn't. I did not expect Smolak to take every bit of it back.\"",
                new[] { "RDef1", "RDef2", "RDef3" });
            t.Variant("ZilleLostCf" + sfx, entry, parents, $"{lostCf} and {notThanked} and not ({everCity})", Beatrice,
                $"\"{lead}A ceasefire, and your army never even made it to the city. Smolak keeps his spoils and calls it peace; " +
                $"you call it prudence.\"",
                new[] { "RCf1", "RCf2", "RDef3" });
            t.Variant("ZilleLostCfBack" + sfx, entry, parents, $"{lostCf} and {notThanked} and {everCity}", Beatrice,
                $"\"{lead}A ceasefire, right after Smolak pried the city back out of your grip. He keeps his spoils and calls it " +
                $"peace; you call it prudence.\"",
                new[] { "RCf1", "RCf2", "RDef3" });
        }

        t.Variant("Help1324", 1324, new[] { 1319 }, Over, Romus, "\"Very well. Now it's time we talked about Zille.\"", new[] { "#1325" });
        t.Logic("Help1326", new[] { "RAct" }, condition: Act, hooks: From(1326));

        // the war is on: the Bludish Freedom Front, then the bill
        t.Logic("RAct", new[] { "BffDone", "BffUsed", "BffOffer" }, condition: Act);
        t.Line("BffDone", Beatrice,
            "\"I hear our Bludish friends are taking your coin as well as mine. Splendid. That brings us to the rest of your tab.\"",
            new[] { "Fat" }, condition: fundBff);
        t.Line("BffUsed", Beatrice,
            "\"For weeks now, the Bludish Freedom Front has been torching Smolak's ports on your behalf while Rumburg buys the " +
            "matches. Time you helped cover the ledger, Romus. Three billion guilders will do for a start. Hardly worth blinking " +
            "at, between family.\"", new[] { "BffLaurento" }, condition: bffUsed);
        t.Line("BffOffer", Beatrice,
            "\"My advice? Make use of Rumburg's contacts in the Bludish Freedom Front. Your men could do with a few friends working " +
            "behind Smolak's lines.\"", new[] { "BffLaurento" });
        t.Line("BffLaurento", Laurento,
            "\"I have never favored bloodshed over Zille, Your Excellency, as you well know. Yet our men are already under fire " +
            "there. If the Bluds can keep Smolak glancing over his shoulder, I shall hold my tongue.\"", new[] { "Bff1", "Bff2", "Bff3" });
        t.Choice("Bff1", "\"Rizia will split the bill. Tell your friends to hit south, straight toward Zille.\"", new[] { "Bff1r" },
            condition: $"{Num("RiziaDLC.Resources_Budget")} >= 1", cost: "-1 Budget",
            script: Inc("RiziaDLC.Resources_Budget", -1) + Set("RiziaDLC.Diplomacy_Wehlen_FundBFF", "true") +
                    Inc("RiziaDLC.Zille_ViolentResistancePower", 1) + Inc("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", 1) + Weaken(1));
        t.Line("Bff1r", Beatrice,
            "\"Bang-up choice, dear. I'll have my people pass the word. Smolak's garrison in Zille is about to feel terribly lonely.\"", new[] { "Fat" });
        t.Choice("Bff2", "\"The Bluds bleed for their own cause. I won't spend their lives on my war.\"", new[] { "Bff2r" });
        t.Line("Bff2r", Beatrice, "\"A conscience, this deep into the fighting? Suit yourself, dear. It's your war.\"", new[] { "Fat" });
        t.Choice("Bff3", "\"Forgive me, Your Excellency, but you sound awfully eager to see this war drag on.\"", new[] { "Bff3r" });
        t.Line("Bff3r", Beatrice,
            "\"That's the Toras paranoia talking, Romus. Of course I want it won. I just fail to see why Rizia ought to pocket " +
            "all the spoils.\"", new[] { "BffMenu" });
        t.Logic("BffMenu", new[] { "Bff1", "Bff2" });

        t.Logic("Fat", new[] { "FatEmb", "FatPlain" });
        t.Line("FatEmb", Beatrice,
            "\"Let's dispense with the pleasantries, Romus. My oil embargo, my rifles, my Bluds: Rumburg has been subsidizing " +
            "your war in Zille for pennies, and my ministers are grumbling. Even my generosity runs dry.\"",
            new[] { "Fat1", "Fat2", "Fat3" }, condition: rumburgEmbargo, script: Set(VarRumburgWarned, "true"));
        t.Line("FatPlain", Beatrice,
            "\"Let's dispense with the pleasantries, Romus. My voice at the Alliance, my rifles, my Bluds: Rumburg has been subsidizing " +
            "your war in Zille for pennies, and my ministers are grumbling. Even my generosity runs dry.\"",
            new[] { "Fat1", "Fat2", "Fat3" }, script: Set(VarRumburgWarned, "true"));
        t.Choice("Fat1", "\"The next offensive will end it. You'll have your gas and your gold before winter.\"", new[] { "Fat1r" },
            script: Str(VarRumburgPromise, "quick"));
        t.Line("Fat1r", Beatrice, "\"I'll hold you to that, dear. Ask anyone: I never let a promise slip.\"", new[] { "#1370" });
        t.Choice("Fat2", "\"Every crate will be paid back in full. You have my word.\"", new[] { "Fat2r" }, script: Str(VarRumburgPromise, "repay"));
        t.Line("Fat2r", Beatrice, "\"A king's word is charming, Romus. Rumburg runs on gas.\"", new[] { "#1370" });
        t.Choice("Fat3", "\"You want Smolak knocked down a peg as much as I do. Spare me the talk of charity.\"", new[] { "Fat3r" },
            script: Str(VarRumburgPromise, "none") + Inc("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", -1));
        t.Line("Fat3r", Beatrice,
            "\"Charity? Perish the thought. It's a favor, Romus, and favors get remembered. In both directions.\"", new[] { "#1370" });

        // liberated: the gold
        t.Line("RLib", Beatrice,
            "\"Now, down to business. Zille is yours again, but raw gold just gathers dust without a buyer. Rumburg expects first " +
            "refusal on whatever comes out of those mines.\"", new[] { "Gold1", "Gold1P", "Gold2", "Gold3" }, condition: Lib);
        // Rusty paid six billion for first claim on the Auremina concession during the war: Rumburg can only buy what RRG digs up
        string pledged = $"Variable[\"{SweepEarlyT6Home.VarRustyZilleGold}\"] == \"pledged\"";
        t.Choice("Gold1", "\"Agreed. Rumburg gets first pick of Zille's gold.\"", new[] { "Gold1r" }, condition: $"not ({pledged})",
            script: Str(VarZilleGold, "rumburg") + Inc("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", 2));
        t.Choice("Gold1P", "\"Montoro holds the concession, but Rumburg will get first refusal on every ounce his mines pull up.\"", new[] { "Gold1r" },
            condition: pledged, script: Str(VarZilleGold, "rumburg") + Inc("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", 2));
        t.Line("Gold1r", Beatrice, "\"There's the sensible brother-in-law I remember.\"", new[] { "RF_EndDate" });
        t.Choice("Gold2", "\"Zille's gold belongs to whoever pays top guilder.\"", new[] { "Gold2r" },
            script: Str(VarZilleGold, "market") + Inc("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", -1));
        t.Line("Gold2r", Beatrice, "\"Spoken like a vulgar Arcasian. I shall pretend I didn't hear that.\"", new[] { "RF_EndDate" });
        t.Choice("Gold3", "\"Bring it up once the mines are running.\"", new[] { "Gold3r" }, script: Str(VarZilleGold, "later"));
        t.Line("Gold3r", Beatrice, "\"I shall. Frequently.\"", new[] { "RF_EndDate" });

        // divided
        t.Choice("RPart1", "\"That line won't last forever. We mean to finish what we started.\"", new[] { "RPart1r" });
        t.Line("RPart1r", Beatrice,
            "\"See that you do, dear. My ministers despise half-finished wars, and they positively loathe paying the freight for " +
            "them.\"",
            new[] { "RF_EndDate" });
        t.Choice("RPart2", "\"Rizia holds Zille's harbor again. More than my father ever managed.\"", new[] { "RPart2r" });
        t.Line("RPart2r", Beatrice,
            "\"Well, he was the one who lent it out. A slice back is something, I grant you, though my ministers will be asking " +
            "when the rest follows.\"", new[] { "RF_EndDate" });

        // lost
        t.Choice("RDef1", "\"A lost campaign, Beatrice. Not a lost claim.\"", new[] { "RDef1r" });
        t.Line("RDef1r", Beatrice,
            "\"Then do plan the next one properly. Rumburg has no habit of backing a horse that stumbles at every fence.\"", new[] { "RF_EndDate" });
        t.Choice("RDef2", "\"Rumburg's help arrived late and cost a fortune.\"", new[] { "RDef2r" },
            script: Inc("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", -1));
        t.Line("RDef2r", Beatrice,
            "\"Yet it arrived, which is more than any other crown can boast. Keep that fresh in mind when GRACE next sits.\"", new[] { "RF_EndDate" });
        t.Choice("RDef3", "\"I have no wish to rehash it.\"", new[] { "RDef3r" });
        t.Line("RDef3r", Beatrice, "\"Hmph. I can't say I blame you.\"", new[] { "RF_EndDate" });

        // ceasefire
        t.Choice("RCf1", "\"I bought us time, Beatrice. That's what.\"", new[] { "RCf1r" });
        t.Line("RCf1r", Beatrice,
            "\"Time is the one luxury Smolak has in spades, dear. He has no elections to dread, and no heirs to disappoint.\"", new[] { "RF_EndDate" });
        t.Choice("RCf2", "\"Fewer Rizian funerals. That's what I bought.\"", new[] { "RCf2r" });
        t.Line("RCf2r", Beatrice,
            "\"How terribly moving. My ministers will dab their eyes, and then ask what it won us.\"", new[] { "RF_EndDate" });

        // --- two wars: the Pales war path, right after Beatrice promises the KA-74s
        t.Line("Two1", Beatrice,
            "\"Let us be crystal clear, Romus. Every crate we ship south to the Alca is one less bound north for Zille. Rumburg " +
            "has armed your fight with Smolak for months; now you expect us to bankroll a second war on top of it.\"",
            new[] { "Two2" }, condition: $"{Two} and ({V(VarRumburgPriority)} == nil or {V(VarRumburgPriority)} == \"\")", hooks: From(315));
        t.Line("Two2", Beatrice, "\"Pick your battlefield. Zille, or Pales?\"", new[] { "TwoZ", "TwoP", "TwoB" });
        t.Choice("TwoZ", "\"Zille. That land was ours long before anyone ever heard of the Aureus field.\"", new[] { "TwoZr" },
            script: Str(VarRumburgPriority, "zille"));
        t.Line("TwoZr", Beatrice, "\"Then the Alca gets the scraps. For your sake, I hope the Duke is half as soft as your generals " +
                                  "promise.\"", new[] { "TwoEnd" });
        t.Choice("TwoP", "\"Pales. Our line in Zille can make do without your rifles for a few months.\"", new[] { "TwoPr" },
            script: Str(VarRumburgPriority, "pales"));
        t.Line("TwoPr", Beatrice, "\"Daring. I'll inform my quartermasters. Smolak will be overjoyed.\"", new[] { "TwoEnd" });
        t.Choice("TwoB", "\"Both. You need a strong Rizia far more than I need your crates of rifles.\"", new[] { "TwoBr" },
            script: Str(VarRumburgPriority, "both") + Inc("RiziaDLC.Diplomacy_Rumburg_NegotiatingPower", -1));
        t.Line("TwoBr", Beatrice, "\"Do I? How flattering. Both, then. And both will cost you.\"", new[] { "TwoEnd" });
        t.Logic("TwoEnd", new[] { "#316", "#317", "#318" });

        t.Register();
    }

    // ------------------------------------------------------------------ c393 Duke Reinhart in Porte Drazon

    private static void RegisterDuke()
    {
        const string conv = "Rizia/Turn 7/FPnT_DukeVisit";
        var t = new Talk(conv, "ZilleWar.E7.Duke.");

        // A defense pact with a kingdom that is fighting, or has just fought, Wehlen: the Duke's verdict on the Rizian army
        // (vanilla 362 when it is strong, 366 when it is not) speaks of what that army did in Zille.
        t.Line("AllianceAct", Axel,
            "\"Sign a pact with a kingdom currently fighting Wehlen? If Smolak sends his fleet south, Palesian harbors are the " +
            "first thing in his sights.\"",
            new[] { "#351" }, condition: Act, hooks: From(361));
        int[] strong = { 364, 849 };
        t.Variant("Strong362Lib", 362, strong, Lib, Axel,
            "\"Credit where it's due: you wrested Zille from Smolak in a single campaign. Any ruler with half a brain would think " +
            "twice before crossing you.\"",
            new[] { "#398" });
        t.Variant("Strong362Part", 362, strong, Part, Axel,
            "\"You did seize Zille's harbor from Smolak and hold your ground, I'll grant you that. No foreign leader in his right " +
            "mind wants to test your army.\"",
            new[] { "#398" });
        string everTaken = $"{V(VarCityEverTaken)} == true";
        t.Variant("Strong362Lost", 362, strong, $"{Lost} and not ({everTaken})", Axel,
            "\"Zille stayed out of reach, yes, I know. Still, your army remains the strongest in the region, and no world leader " +
            "is in a hurry to tangle with you.\"", new[] { "#398" });
        t.Variant("Strong362Retaken", 362, strong, $"{Lost} and {everTaken}", Axel,
            "\"You took Zille and lost your grip on it, I know. Even so, your army is still the strongest in the region; any other " +
            "world leader would pause before testing you.\"", new[] { "#398" });
        t.Variant("Weak366Lib", 366, new[] { 850 }, Lib, Axel,
            "\"You won Zille, I won't take that away from you. Still, your army looks bled dry, Your Majesty. How can it shield " +
            "Pales when it can scarcely hold Rizia?\"",
            new[] { "#367" });
        t.Variant("Weak366Part", 366, new[] { 850 }, Part, Axel,
            "\"Your troops stalled halfway through Zille, Your Majesty. Tell me honestly: how can they defend Pales when they " +
            "can scarcely defend Rizia?\"",
            new[] { "#367" });
        t.Variant("Weak366Lost", 366, new[] { 850 }, $"{Lost} and not ({everTaken})", Axel,
            "\"Your forces couldn't pry Zille away from Smolak, Your Majesty. How am I to trust them with Pales when they can " +
            "barely guard Rizia?\"",
            new[] { "#367" });
        t.Variant("Weak366Retaken", 366, new[] { 850 }, $"{Lost} and {everTaken}", Axel,
            "\"Your men marched into Zille and got pushed right back out, Your Majesty. How can they keep Pales safe when they " +
            "can barely guard Rizia?\"",
            new[] { "#367" });

        // Intermerkopum: "Morella, Derdia and Wehlen."
        t.Variant("Members699", 699, new[] { 659, 662, 671, 682 }, Declared, Romus,
            "\"Morella and Derdia. Even Wehlen someday, once Smolak is out of the picture.\"", new[] { "Bluff" });
        t.Logic("Bluff", new[] { "BluffAct", "BluffOver" });
        t.Line("BluffAct", Axel,
            "\"Wehlen? Your soldiers are trading fire with Wehlen as we speak, Your Majesty. You'll forgive me if that sounds " +
            "like a bluff.\"", new[] { "#684" },
            condition: Act);
        t.Line("BluffOver", Axel,
            "\"Wehlen? The smoke from your war has barely cleared, Your Majesty. If I didn't know better, I'd think you were testing " +
            "my gullibility.\"", new[] { "#684" });
        t.Register();
    }

    // ------------------------------------------------------------------ c377 Derdia

    private static void RegisterDerdia()
    {
        const string conv = "Rizia/Turn 7/FPnT_DerdiaNegotiations";
        var t = new Talk(conv, "ZilleWar.E7.Derdia.");
        Widen(t, "Battle44", 40, 44, ZilleOnly);         // "We must always be prepared for battle."
        Widen(t, "Prosperity426", 427, 426, ZilleOnly);  // "Prosperity? Your kingdom is at war."
        Widen(t, "Peace654", 655, 654, ZilleOnly);       // "once my country is again at peace"
        t.Variant("Strife447", 447, new[] { 446 }, Act, Romus,
            "\"No trial ahead of us is beyond Rizia's strength, Supreme Wiseman. Once Zille returns to the Crown, my kingdom will " +
            "stand richer and stronger than ever.\"",
            new[] { "#451" });
        t.Variant("Strife447Lib", 447, new[] { 446 }, Lib, Romus,
            "\"Rizia has weathered worse, Supreme Wiseman. Zille is back where it belongs, and my kingdom is poised to grow stronger " +
            "and wealthier than ever.\"",
            new[] { "#451" });
        t.Variant("Strife447Part", 447, new[] { 446 }, Part, Romus,
            "\"Our trials won't break us, Supreme Wiseman. Once we reclaim the rest of Zille, Rizia will emerge richer and stronger " +
            "than it has ever been.\"",
            new[] { "#451" });
        t.Variant("Strife447Lost", 447, new[] { 446 }, Lost, Romus,
            "\"This setback won't define us, Supreme Wiseman. Zille will be Rizian again one day, and this kingdom will stand " +
            "stronger and richer than ever.\"",
            new[] { "#451" });
        // "You are placating Wiktor Smolak": the King has just fought him.
        t.Variant("Placate368", 368, new[] { 358 }, Declared, Azmal,
            "\"That makes it uglier still. You marched to war against Wiktor Smolak, yet you still enforce the ban he demanded " +
            "of you. A man who denies Golcondists the very right to exist.\"",
            new[] { "#383" });
        // "The ban is only in place as part of an agreement I made with Wehlen."
        Vanilla.Require(conv, 238, Peace);
        // "...worth the potential loss of Zille": the war is already paid for
        t.Variant("Cost970", 970, new[] { 237 }, Declared, Romus,
            "\"I won't shut the door on this. Just make sure what you put on the table is worth the price Zille has already bled " +
            "from us.\"",
            new[] { "#971" });
        t.Variant("Sal249", 249, new[] { 244 }, Declared, Sal,
            "\"Hear me, Supreme Wiseman. Good souls live in Zille, Wruhecists and Wehzeks alike, and it is they who will suffer " +
            "for every oath this war shatters.\"", new[] { "#250" });
        t.Register();
    }

    private static void RegisterDerdiaSubs()
    {
        // Fighting Assistance (Friendly)
        var f = new Talk("Rizia/Turn 7/Fighting Assistance Friendly", "ZilleWar.E7.FightF.");
        f.Variant("Ask7", 7, new[] { 178 }, Act, Romus,
            "\"My kingdom is locked in war with Wehlen over Zille, Supreme Wiseman. I come humbly seeking the aid of your renowned " +
            "warrior culture.\"",
            new[] { "#103" });
        f.Variant("Prayed77", 77, new[] { 76 }, Act, Azmal,
            "\"Rizia taking up arms against Wiktor Smolak. I have prayed to witness this hour, Your Majesty. By custom, Derdia " +
            "demands payment for its aid, yet my Disciples burn to help you wrench your land back from those anti-Golcondist Wehzeks.\"",
            new[] { "#79", "#82", "#85" });
        f.Variant("Why119", 119, new[] { 118 }, Act, Azmal,
            "\"Still, I wonder what Rizia wants with technology like ours. You are at war with Wehlen, after all. Do you mean " +
            "to point it at Wraclawitz?\"",
            new[] { "Aim", "#125", "#126" });
        // After the war: what the King asks Derdia for, and why Rizia wants missiles.
        S7 ask = new(
            "\"Zille flies our banner again, Supreme Wiseman, yet Smolak is not a man to forgive. I humbly ask your great warrior " +
            "culture to help us keep it.\"",
            "\"Smolak still clings to part of Zille behind an armistice line, Supreme Wiseman. I come humbly seeking the aid of " +
            "your great warrior culture.\"",
            "\"Our forces failed to pry Zille from Smolak's grip, Supreme Wiseman. I humbly appeal to your great warrior culture " +
            "for aid.\"",
            "\"Our soldiers seized Zille, Supreme Wiseman, only to lose it back to Smolak. I humbly appeal to your great warrior " +
            "culture for aid.\"");
        ask.Apply(f, "Ask7", 7, new[] { 178 }, Romus, new[] { "#103" });
        f.Variant("Prayed77Lib", 77, new[] { 76 }, Lib, Azmal,
            "\"Ordinarily, Derdia would ask a fee for their service. Yet my Disciples are eager to help Rizia guard its soil against " +
            "the anti-Golcondist Wehzeks.\"",
            new[] { "#79", "#82", "#85" });
        const string notAtWar = "\"Still, I wonder what Rizia wants with technology like ours. Your war with Wehlen is finished, " +
                                "after all. Or is it?\"";
        f.Variant("Why119Over", 119, new[] { 118 }, $"{Over} and {NoPales}", Azmal, notAtWar, new[] { "#120", "#125", "#121", "#126" });
        f.Choice("Aim", "\"Wraclawitz can rest easy. Only the Wehzek batteries above Zille's harbor.\"", new[] { "AimR" });
        f.Line("AimR", Azmal, "\"Restraint in war. Derdia respects limits, Your Majesty; rulers so seldom keep them.\"", new[] { "#144" });
        f.Register();

        // Fighting Assistance (Unfriendly)
        var u = new Talk("Rizia/Turn 7/Fighting Assistance Unfriendly", "ZilleWar.E7.FightU.");
        u.Variant("Ask42", 42, new[] { 155 }, Act, Romus,
            "\"We are locked in war with Wehlen over Zille, Supreme Wiseman. I come in humility to ask the aid of your great warrior " +
            "culture.\"",
            new[] { "#104" });
        u.Variant("Why113", 113, new[] { 112 }, Act, Azmal,
            "\"Tell me, though: what does Rizia want with technology like ours? You are fighting Wehlen, after all. Do you mean " +
            "to aim it at Wraclawitz?\"",
            new[] { "Aim", "#128", "#115", "#119" });
        ask.Apply(u, "Ask42", 42, new[] { 155 }, Romus, new[] { "#104" });
        u.Variant("Why113Over", 113, new[] { 112 }, $"{Over} and {NoPales}", Azmal, notAtWar, new[] { "#114", "#128", "#115", "#119" });
        u.Variant("Free38Lib", 38, new[] { 49 }, Lib, Romus, "\"Side by side, we'll make certain Smolak never dares set foot in " +
                                                             "Zille again.\"", new[] { "#41" });
        u.Variant("Free38Part", 38, new[] { 49 }, Part, Romus, "\"Together, we'll tear the rest of Zille free and leave Wehlen " +
                                                               "humiliated.\"", new[] { "#41" });
        u.Variant("Never70Lib", 70, new[] { 41, 71, 95 }, Lib, Romus,
            "\"I withdraw my request. Zille has bled enough. What it needs now is peace, not more soldiers.\"", new[] { "Appease52" });
        // "You would rather continue to appease Smolak?" after a war with him.
        u.Variant("Appease52", 52, new[] { 70 }, Declared, Azmal,
            "\"Leave Smolak alone, and hope he returns the favor? 'It is easier to calm a storm with whispers than satisfy the " +
            "whims of a madman.'\"",
            new[] { "#96" });
        u.Choice("Aim", "\"Strictly at the Wehzek batteries overlooking Zille's harbor. Nowhere else.\"", new[] { "AimR" });
        u.Line("AimR", Azmal, "\"Restraint, from a king. Let us see if it lasts.\"", new[] { "#140" });
        u.Register();

        // Energy partnership: the Gulf of Moridia is a war zone, and Wehzek oil is out of the question.
        const string gulf = "\"Your Gulf belongs to the war now, Your Majesty. My tankers do not sail into crossfire unescorted, " +
                            "and I doubt your navy has ships to spare.\"";
        const string harbor = "\"Zille's harbor is rid of that madman at last. Between your docks and mine, the crossing is next " +
                              "to nothing.\"";
        var ef = new Talk("Rizia/Turn 7/Energy Partnership Friendly", "ZilleWar.E7.EnergyF.");
        Vanilla.Require("Rizia/Turn 7/Energy Partnership Friendly", 58, Peace);
        Widen(ef, "AtWar12", 9, 12, ZilleOnly);
        ef.Variant("Gulf60", 60, new[] { 12 }, Act, Azmal, gulf, new[] { "#89" });
        ef.Variant("Harbor90", 90, new[] { 85 }, Lib, Azmal, harbor, new[] { "#52", "#53" });
        // "Once your Zille harbor is recovered": it is, when the city is ours (liberated or divided).
        const string harborOurs = "\"Consider it, Your Majesty. Zille's harbor is rid of that madman at last, and the crossing " +
                                  "between our ports is next to nothing.\"";
        string cityOurs = $"({Lib}) or ({Part})";
        ef.Variant("Harbor89", 89, new[] { 60, 77 }, cityOurs, Azmal, harborOurs, new[] { "#52", "#53" });
        ef.Register();
        var eu = new Talk("Rizia/Turn 7/Energy Partnership Unfriendly", "ZilleWar.E7.EnergyU.");
        Vanilla.Require("Rizia/Turn 7/Energy Partnership Unfriendly", 62, Peace);
        Widen(eu, "AtWar15", 12, 15, ZilleOnly);
        eu.Variant("Gulf64", 64, new[] { 15 }, Act, Azmal, gulf, new[] { "#103" });
        eu.Variant("Harbor104", 104, new[] { 99 }, Lib, Azmal, harbor, new[] { "#56", "#57" });
        eu.Variant("Harbor103", 103, new[] { 64, 90 }, cityOurs, Azmal, harborOurs, new[] { "#56", "#57" });
        eu.Register();

        // Morella discussion: "My country's fighting a war, Supreme Wiseman."
        var mf = new Talk("Rizia/Turn 7/Morella Discussion Friendly", "ZilleWar.E7.MorellaF.");
        WidenByParent(mf, 378, "War41", 41);
        WidenByParent(mf, 378, "War53", 53);
        mf.Register();
        var mu = new Talk("Rizia/Turn 7/Morella Discussion Unfriendly", "ZilleWar.E7.MorellaU.");
        WidenByParent(mu, 379, "War32", 32);
        WidenByParent(mu, 379, "War79", 79);
        mu.Register();
    }

    /// <summary>One line in three post-war versions (liberated, divided, lost) replacing a vanilla line or choice.</summary>
    /// <summary>LostBack, when given, is the lost version for a Zille city taken and then lost again.</summary>
    private sealed record S7(string Lib, string Part, string Lost, string LostBack = null)
    {
        public void Apply(Talk t, string name, int entry, int[] parents, string speaker, string[] next)
        {
            t.Variant(name + "Lib", entry, parents, EarlyT7.Lib, speaker, Lib, next);
            t.Variant(name + "Part", entry, parents, EarlyT7.Part, speaker, Part, next);
            if (LostBack == null)
            {
                t.Variant(name + "Lost", entry, parents, EarlyT7.Lost, speaker, Lost, next);
                return;
            }

            string everTaken = $"Variable[\"{VarCityEverTaken}\"] == true";
            t.Variant(name + "Lost", entry, parents, $"({EarlyT7.Lost}) and not ({everTaken})", speaker, Lost, next);
            t.Variant(name + "LostBack", entry, parents, $"({EarlyT7.Lost}) and ({everTaken})", speaker, LostBack, next);
        }
    }

    // Hubs of the Morella discussion's Pales_War branches (checked with node.py: target <- condition <- hub).
    private static readonly Dictionary<(int conv, int target), int> MorellaHubs = new()
    {
        [(378, 41)] = 38, [(378, 53)] = 50, [(379, 32)] = 25, [(379, 79)] = 76,
    };

    private static void WidenByParent(Talk t, int conv, string name, int target) =>
        Widen(t, name, MorellaHubs[(conv, target)], target, ZilleOnly);
}
