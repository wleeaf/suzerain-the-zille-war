namespace ZilleWar;

/// <summary>
/// Queen Beatrice on the blue telephone, once per war turn until she says no. A greeting, then the King's requests, each
/// with a short exchange and a clearly priced answer:
/// - The oil embargo, priced in Rizian gas exactly like her Turn 3 offer; never offered if Turn 3 already cut Wehlen off.
/// - One Rumburgian war credit: +6 Budget now, 8 Budget repaid over the turns left (-2 Budget per turn for 4 turns).
///   Shown through WorldModifiers' repayment line.
/// - Bludish Freedom Front raids and fighters (vanilla Diplomacy_Wehlen_FundBFF, BFF mercenaries).
/// Every favour costs patience (VarRumburgPatience); Wehlen's "Thornbourgh dossier" and a second war cost more.
/// At zero she refuses and asks for an end date.
/// No two calls run alike: the telephone, her opening and the King's answer follow what the front did since the last call
/// (Zille or Auremina taken, an aim missed, more cities than planned, a month held), then she brings up what came of the
/// last call (the favour she granted, the King's promise at the goodbye, the Bluds' massacre), asks again in a different way
/// for what he once refused, and closes and hangs up differently each time.
/// </summary>
internal static partial class SupplyWar
{
    private static void RegisterBeatrice()
    {
        var d = new Dlg(BeatriceConv, "ZilleWar.Beatrice.");
        string calls = N(VarBeatriceCalls);
        string pat = N(VarRumburgPatience);
        string first = $"{calls} == 1";
        string high = Is(HighExport);
        string avg = Is(AverageExport);
        string failed = Is(ExportFailed);
        string dossier = Is(VarDossier);
        string twoWars = Is(PalesWar);
        string credits = N(VarRumburgCredits);
        string raids = N(Count(Lever.BffRaids));
        string fighters = N(Count(Lever.BffFighters));
        string turn = TurnLua;

        // ---- the war since her last call (SupplyWar.PrepareCallState) and what was said on it
        string won = CallKind("won");            // the aim taken, nothing lost
        string missed = CallKind("missed");      // nothing taken, nothing lost
        string held = Is(VarCallHeld);
        string aim(string a) => Eq(VarCallLastAim, a);
        string zille = Is(ZilleOperation.CapturedVar("Zille"));
        string again = $"{N(VarCallFought)} >= 2";
        string gave(string g) => Eq(VarBeaGavePrev, g);
        string promised(string p) => Eq(VarBeaPromisePrev, p);
        string remember = $"{V(VarBeaGavePrev)} = {V(VarBeaGave)} or \"\"; {V(VarBeaGave)} = \"none\"; " +
                          $"{V(VarBeaPromisePrev)} = {V(VarBeaPromise)} or \"\"; {V(VarBeaPromise)} = \"\"; ";

        d.Start(BeatriceConv, ResetAsked + Inc(VarBeatriceCalls, 1) + Music + remember + "PlaySoundEffect(\"PhoneRingPickUp\"); ", "Phone");
        d.Branch("Phone", "Phone1", "Phone2", "Phone3");
        d.SceneIf("Phone1", first,
            "An assistant brought in the blue telephone. The line to Thornbourgh crackled twice, and then the Queen of Rumburg was on it.",
            null, $"AddConversant(\"{Beatrice}\");", "Open");
        d.SceneIf("Phone2", $"{calls} == 2",
            "Thornbourgh beat me to the call. The assistant who set the blue telephone on my desk was flushed and breathless, " +
            "as though he had run the whole corridor.", null, $"AddConversant(\"{Beatrice}\");", "Open");
        d.Scene("Phone3",
            "The blue telephone again. Thornbourgh's operators knew my voice on the first syllable now, and Beatrice knew to the " +
            "second how long to let it ring.", null, $"AddConversant(\"{Beatrice}\");", "Open");

        // ---- openings: the first call, then whatever the front did since the last one
        // Every other outcome of the last phase, naming the city: one port of two, another city than the aim, a city lost.
        var outcomes = new List<string>();
        foreach ((string got, string other) in new[] { ("Nanta", "Isor"), ("Isor", "Nanta") })
        {
            outcomes.Add("HelloPart" + got);
            d.SayIf("HelloPart" + got, $"{CallKind("partial")} and {Eq(VarCallGain, got)}", Beatrice,
                $"\"Well, Romus. {got} is yours, my Exchequer tells me, though {other} remains out of reach. Half a coastline, " +
                $"my dear. Not quite a triumph, though I suppose it is half of one.\"", "GreetWon");
        }

        foreach (string c in CallPlaces)
        {
            string id = c.Replace(" ", "");
            bool city = IsZilleCity(c);
            outcomes.Add("HelloOther" + id);
            d.SayIf("HelloOther" + id, $"{CallKind("other")} and {Eq(VarCallGain, c)}", Beatrice, city
                ? $"\"Honestly, Romus. Your army marches for one city and walks off with {c} instead. My ministers cry luck, though " +
                  $"I call it initiative.\""
                : $"\"So {c} is back in Rizian hands. About time. It is rather undignified for a king to ask twice for his own " +
                  $"towns.\"", "GreetWon");
            outcomes.Add("HelloWonLoss" + id);
            d.SayIf("HelloWonLoss" + id, $"{CallKind("wonLoss")} and {Eq(VarCallLoss, c)}", Beatrice,
                $"\"You take what you set out for and drop {c} the very same week. Honestly, Romus, my ministers barely dare read " +
                $"past the first column anymore.\"", "GreetMissed");
            outcomes.Add("HelloMixed" + id);
            d.SayIf("HelloMixed" + id, $"{CallKind("mixed")} and {Eq(VarCallLoss, c)}", Beatrice,
                $"\"Ground taken on one flank, {c} lost on the other. My Exchequer drew a chart of your campaign this morning, " +
                $"Romus. It looks like a child's seesaw.\"",
                "GreetMissed");
            outcomes.Add("HelloLost" + id);
            d.SayIf("HelloLost" + id, $"{CallKind("lost")} and {Eq(VarCallLoss, c)}", Beatrice, city
                ? $"\"Wehzek radio is crowing that Smolak has {c} back. I do wish you had told me yourself, Romus, though frankly " +
                  $"I would rather not have heard it at all.\""
                : $"\"Wehzek boots in {c}, on Rizian soil. Really, Romus. My ministers are quietly asking whether you can even " +
                  $"keep what was already yours.\"",
                "GreetMissed");
        }

        d.Branch("Open", new[] { "NoMore", "Hello1", "HelloHeld", "HelloExtra", "HelloZilleLate", "HelloZille", "HelloAuremina" }
            .Concat(outcomes)
            .Concat(new[] { "HelloDossier", "HelloMissedZ2", "HelloMissedZ", "HelloMissedA", "HelloMissedP", "HelloMissed", "HelloTwoWars", "HelloLater" })
            .ToArray());
        d.SayIf("Hello1", first, Beatrice,
            "\"Ah, Romus. I had almost thought you'd mislaid my number, until I remembered you were busy starting a war. You are " +
            "forgiven.\"",
            "Greet1", "Greet2", "Greet3");
        d.Opt("Greet1", null, "\"It's good to hear your voice, Beatrice.\"", null, null, "Greet1a");
        d.Say("Greet1a", Beatrice, "\"Flattery already? Then this war must be going worse than the papers claim.\"", "Ask1");
        d.Opt("Greet2", null, "\"I haven't much time, Beatrice.\"", null, null, "Greet2a");
        d.Say("Greet2a", Beatrice, "\"Men at war never do. Very well, I shall keep it short. Brevity is one of my quieter talents.\"", "Ask1");
        d.Opt("Greet3", null, "\"How is Thornbourgh taking the news?\"", null, null, "Greet3a");
        d.Say("Greet3a", Beatrice, "\"Over tea, as Thornbourgh takes everything. My ministers are less serene.\"", "Greet3b");
        d.Say("Greet3b", Beatrice, "\"Already they're muttering about which part of this war Rumburg will pay for.\"", "Ask1");
        d.Branch("Ask1", "Ask1Embargo", "Ask1Plain");
        d.SayIf("Ask1Embargo", high, Beatrice,
            "\"For the record, Rumburg quit buying Wehzek oil months ago. Smolak is paying for his war out of his own pocket, " +
            "thanks to me. You're welcome.\"",
            "Ask1Plain");
        d.Say("Ask1Plain", Beatrice, "\"Now then. Tell me what you want, my dear, and I'll name the price.\"", "Hub");

        d.SayIf("HelloHeld", held, Beatrice,
            "\"Not a single shot fired for a whole month, Romus. Half my ministers dared hope you'd come to your senses, until " +
            "I put a stop to that nonsense.\"", "GreetHeld");
        d.SayIf("HelloExtra", $"{won} and {Is(VarCallExtra)}", Beatrice,
            "\"I hear your army didn't stop at its mark, Romus, and took more cities than you sent it for. Bang-up job, truly. " +
            "Even my Exchequer looked impressed.\"", "GreetWon");
        d.SayIf("HelloZilleLate", $"{won} and {aim("Harbor")} and {again}", Beatrice,
            "\"Zille, on the second try. The Thornbourgh Gazette printed your flag over the harbor this morning, and overnight " +
            "my ministers stopped calling your war a gamble and started calling it an investment. That is as close to an apology " +
            "as they ever manage.\"", "GreetWon");
        d.SayIf("HelloZille", $"{won} and {aim("Harbor")}", Beatrice,
            "\"Well, well, Romus. Zille at last, after Smolak spent years squatting on your father's lease on the harbor. I had " +
            "the Gazette's photograph of your flag clipped for my desk. Do try not to let it go to your head.\"", "GreetWon");
        d.SayIf("HelloAuremina", $"{won} and {aim("Wall")}", Beatrice,
            "\"Auremina, Romus. The gold hills. My Exchequer left a note before breakfast asking if Rizia's credit just improved. " +
            "I wrote back: ask me once he keeps them.\"", "GreetWon");
        d.SayIf("HelloMissedZ2", $"{missed} and {aim("Harbor")} and {again}", Beatrice,
            "\"Twice now, Romus. Twice your men have marched down that river, and Smolak's flag still hangs over Zille. My ministers " +
            "have quit asking when the place falls. Now they only ask whether it ever will.\"", "GreetMissed");
        d.SayIf("HelloMissedZ", $"{missed} and {aim("Harbor")}", Beatrice,
            "\"Zille still flies Smolak's flag, I read. The papers are polite enough to call it a setback. You do not want to " +
            "hear what my ministers call it.\"", "GreetMissed");
        d.SayIf("HelloMissedA", $"{missed} and {aim("Wall")}", Beatrice,
            "\"I hear the hills around Auremina wouldn't budge, Romus. Wehzek radio has crowed over it all week. Tiresome.\"", "GreetMissed");
        d.SayIf("HelloMissedP", $"{missed} and {aim("Ports")}", Beatrice,
            "\"So the ports held, Romus. Smolak's ships are still unloading right under your nose, and Wehzek radio has practically " +
            "set it to music.\"", "GreetMissed");
        d.SayIf("HelloMissed", missed, Beatrice,
            "\"Wehzek radio is positively giddy this week, Romus. I find it personally insulting.\"", "GreetMissed");
        d.SayIfDo("HelloDossier", $"{dossier} and {Not(VarBeaToldDossier)}", Beatrice,
            "\"I trust you've read Wraclawitz's grubby little pamphlet, Romus. Every newspaper in GRACE has, twice over.\"", T(VarBeaToldDossier), "GreetL");
        d.SayIf("HelloTwoWars", twoWars, Beatrice,
            "\"Two wars at once, Romus. Honestly. My ministers keep asking which one you mean to finish first, and they no longer " +
            "seem convinced it is the one you're winning.\"", "GreetL");
        d.Say("HelloLater", Beatrice, "\"Still fighting that war, Romus?\"", "GreetL");

        // The King's answer to whatever she opened with.
        d.Do("GreetWon", null, "GreetW1", "GreetW2");
        d.Opt("GreetW1", null, "\"It was the army's doing, not mine.\"", null, null, "GreetW1a");
        d.Say("GreetW1a", Beatrice, "\"Modesty? You must be worn ragged. Take the credit yourself, Romus, before one of your generals " +
                                    "pockets it.\"", "Recall");
        d.Opt("GreetW2", null, "\"It isn't over yet.\"", null, null, "GreetW2a");
        d.Say("GreetW2a", Beatrice, "\"They never are at this stage. That's the tiresome bit, and the expensive one.\"", "Recall");
        d.Do("GreetMissed", null, "GreetM1", "GreetM2");
        d.Opt("GreetM1", null, "\"A setback. The next phase goes in on the same ground.\"", null, null, "GreetM1a");
        d.Say("GreetM1a", Beatrice,
            "\"Splendid. Repeat that word for word to the press, my dear, only try not to sound quite so exhausted when you do.\"", "Recall");
        d.Opt("GreetM2", null, "\"Smolak's radio is celebrating too early.\"", null, null, "GreetM2a");
        d.Say("GreetM2a", Beatrice, "\"Smolak's radio always does. Empty boasting is all Wraclawitz delivers on time.\"", "Recall");
        d.Do("GreetHeld", null, "GreetH1", "GreetH2");
        d.Opt("GreetH1", null, "\"The men needed the rest.\"", null, null, "GreetH1a");
        d.Say("GreetH1a", Beatrice, "\"So did Smolak's, I'm sure. How very considerate of you.\"", "Recall");
        d.Opt("GreetH2", null, "\"It was a pause, Beatrice. Not a change of heart.\"", null, null, "GreetH2a");
        d.Say("GreetH2a", Beatrice, "\"Oh, I never doubted your heart, my dear. It's your plan that seems to have wandered.\"", "Recall");
        d.Do("GreetL", null, "GreetL1", "GreetL2");
        d.Opt("GreetL1", null, "\"For a little while longer.\"", null, null, "GreetL1a");
        d.Say("GreetL1a", Beatrice, "\"Spare me, Romus. I read the papers myself, even the Wehzek ones for a laugh.\"", "Recall");
        d.Opt("GreetL2", null, "\"How are your ministers?\"", null, null, "GreetL2a");
        d.Say("GreetL2a", Beatrice, "\"Fretting over ledgers, as usual. Lately they count nothing but Rizia.\"", "Recall");

        // What came of the last call: a promise the King made, or the favour she granted.
        d.Branch("Recall", "RecZilleKept", "RecZilleForgiven", "RecZilleBroken", "RecEnd", "RecBludsTrial", "RecBludsKept", "RecBludsHome", "RecEmbargo",
            "RecCredit", "RecRaids", "RecFighters", "RecNone", "AskL");
        d.SayIf("RecZilleKept", $"{promised("zille")} and {zille} and {calls} == 2", Beatrice,
            "\"You promised to ring me yourself the day Zille was yours, yet here I am calling you. Very well, I'll let the breach " +
            "of manners pass this once.\"",
            "AskL");
        d.SayIf("RecZilleForgiven", $"{promised("zille")} and {zille}", Beatrice,
            "\"You gave me your word you'd ring the day Zille was yours, yet I had to read it in the Gazette. I'll excuse it, " +
            "this once.\"",
            "AskL");
        d.SayIf("RecZilleBroken", $"{promised("zille")} and not {zille}", Beatrice,
            "\"You swore you'd ring me the day Zille was yours, Romus. It still isn't, and I'm not letting you off the hook.\"", "AskL");
        d.SayIf("RecEnd", promised("end"), Beatrice,
            "\"And you promised me the end of it last time. This doesn't sound like the end of it. It sounds like the middle.\"", "AskL");
        d.SayIfDo("RecBludsTrial", $"{Eq(VarBludsIncident, "trial")} and {Not(VarBeaToldBluds)}", Beatrice,
            "\"And then you drag my Bluds into court in front of the entire foreign press. I recommended those men, Romus. One " +
            "would think you were trying to embarrass me.\"", T(VarBeaToldBluds), "AskL");
        d.SayIfDo("RecBludsKept", $"{Eq(VarBludsIncident, "kept")} and {Not(VarBeaToldBluds)}", Beatrice,
            "\"I've seen the photographs from that village above Zille, Romus, and so has everyone else. I'd have packed those " +
            "men home immediately, before the papers started asking who sent them.\"", T(VarBeaToldBluds), "AskL");
        d.SayIfDo("RecBludsHome", $"{Eq(VarBludsIncident, "home")} and {Not(VarBeaToldBluds)}", Beatrice,
            "\"A night train home for my Bluds, with the blinds drawn and no fuss. Quite discreet, Romus. You're learning.\"", T(VarBeaToldBluds), "AskL");
        d.SayIf("RecEmbargo", $"{gave("embargo")} and {SupplyWar.LuaOilCut}", Beatrice,
            "\"Oh, and Smolak's tankers are turning back in the Markian Sea. Word is he's rationing petrol in Wraclawitz. It does " +
            "wonders for my sleep.\"", "AskL");
        d.SayIf("RecCredit", gave("credit"), Beatrice,
            "\"Your eighteen billion arrived intact, I'm told. My Exchequer prefers to believe you didn't spend every guilder " +
            "on shells. Such naive creatures.\"", "AskL");
        d.SayIf("RecRaids", gave("raids"), Beatrice,
            "\"The Bluds held up their end, by the way. Half a Wehzek harbor is still smoldering, and Wehzek radio is screaming " +
            "Rizia's name, just as arranged.\"", "AskL");
        d.SayIf("RecFighters", gave("fighters"), Beatrice,
            "\"And how are my Bluds behaving? No, don't answer that. I'd rather read about it in the papers, where at least the " +
            "prose is tidy.\"",
            "AskL");
        d.SayIf("RecNone", gave("none"), Beatrice,
            "\"Not a single request from you last time. I spent the whole week wondering what you were hiding.\"", "AskL");
        d.Branch("AskL", "AskL2", "AskL3");
        d.SayIf("AskL2", $"{calls} <= 2", Beatrice, "\"Come on, then. What does Rizia need this month?\"", "Hub");
        d.Say("AskL3", Beatrice, "\"Go on, then. I can hear the shopping list from here.\"", "Hub");

        // ---- the hub: every request once per call, and only while she still has patience for favours
        d.Branch("Hub", Gate("AskEmbargo"), Gate("AskCredit"), Gate("AskRaids"), Gate("AskFighters"), Gate("ByeZille"), Gate("ByeEnd"), Gate("Bye"),
            "ByeLater");
        // After each favour: if that was the last one she'll grant, she says so once.
        d.Branch("Back", "Spent", "Hub");
        d.SayIfDo("Spent", $"{pat} <= 0 and {Not(Q(9))}", Beatrice,
            "\"And that, Romus, is the last favour you'll pry from Rumburg for a while. Do spend it with sense.\"", T(Q(9)), "Hub");

        // 1. the oil, if the Turn 3 deal did not already cut Wehlen off
        d.Opt("AskEmbargo", $"not {high} and not {failed} and {pat} > 0 and {Not(Q(1))}",
            "\"Stop buying Wehzek oil. Every barrel pays for another convoy to Zille.\"", null, T(Q(1)), "EmbAgain", "EmbAvg", "EmbNone");
        d.SayIf("EmbAgain", Is(VarBeaNoEmbargo), Beatrice,
            "\"Circling back to my oil, are we? The price hasn't budged since you walked away, Romus. My furnaces haven't suddenly " +
            "lost their appetite.\"",
            "EmbMenu");
        d.SayIf("EmbAvg", avg, Beatrice,
            "\"We've already cut him in half. Shut Smolak off completely, and I'll need more Rizian gas to keep the Steelfield " +
            "lit.\"",
            "EmbMenu");
        d.Say("EmbNone", Beatrice,
            "\"That bargain sat in your own stateroom, Romus, and you let it pass. If memory holds, and it always does.\"", "EmbNone2");
        d.Say("EmbNone2", Beatrice,
            "\"The bargain is unchanged. Keep my furnaces fed with your gas, and I cut Smolak off completely.\"", "EmbMenu");
        d.Do("EmbMenu", null, Gate("EmbWhy"), Gate("EmbYes"), Gate("EmbAvgYes"), "EmbNo");
        d.Opt("EmbWhy", Not(VarBeaAskedEmbWhy), "\"Couldn't Rumburg do it for Rizia's sake?\"", null, T(VarBeaAskedEmbWhy), "EmbWhy2");
        d.Say("EmbWhy2", Beatrice,
            "\"Don't be naive, my dear. Rumburg does plenty for Rizia's sake, provided Rumburg's own sake comes first.\"", "EmbMenu");
        d.Opt("EmbYes", $"not {avg}", "\"Done. Rizia's gas for your oil.\"", "-3 Energy, -2 Energy Per Turn, +2 Budget Per Turn",
            Inc(Count(Lever.Embargo), 1) + Talk.Weaken(1) + Inc(Energy, -3) + T("RiziaDLC.Policy_Diplomacy_TradeDeal_Rumburg") +
            Inc("RiziaDLC.Energy_Modifier_RumburgEnergyExport", -2) + Inc("RiziaDLC.Budget_Modifier_RumburgTrade", 2) + T(HighExport) +
            Inc(NpWehlen, -2) + Inc(NpRumburg, 1) + Inc(VarRumburgPatience, -1) + S(VarBeaGave, "embargo"), "Emb2");
        d.Opt("EmbAvgYes", avg, "\"Cut him off completely. Rizia will make up the difference.\"", "-1 Energy, -1 Energy Per Turn, +1 Budget Per Turn",
            Inc(Count(Lever.Embargo), 1) + Talk.Weaken(1) + Inc(Energy, -1) + Inc("RiziaDLC.Energy_Modifier_RumburgEnergyExport", -1) +
            Inc("RiziaDLC.Budget_Modifier_RumburgTrade", 1) + F(AverageExport) + T(HighExport) + Inc(NpWehlen, -1) +
            Inc(VarRumburgPatience, -1) + S(VarBeaGave, "embargo"), "Emb2");
        d.Say("Emb2", Beatrice, "\"Settled, then. Smolak's coffers will feel the pinch by spring.\"", "Emb3");
        d.Say("Emb3", Beatrice, "\"And my ministers will howl. Don't make me regret this.\"", "Back");
        d.Opt("EmbNo", null, "\"Not at that price.\"", null, T(VarBeaNoEmbargo) + Inc(VarBeaNoEmbargoCount, 1), "EmbNo2");
        d.Branch("EmbNo2", "EmbNoAgain", "EmbNoFirst");
        d.SayIf("EmbNoAgain", $"{N(VarBeaNoEmbargoCount)} >= 2", Beatrice, "\"Twice now. Keep refusing, Romus, and I shall stop " +
                                                                           "offering.\"", "Hub");
        d.Say("EmbNoFirst", Beatrice, "\"Prudent. Terribly dull, of course.\"", "Hub");

        // 2. one war credit: +6 Budget now, 8 repaid over the turns that are left
        d.Opt("AskCredit", $"{credits} == 0 and {turn} <= 6 and {pat} > 0 and {Not(Q(2))}",
            "\"The treasury is bleeding, Beatrice. Could Rumburg lend us money?\"", null, T(Q(2)), "CreditAgain", "Credit");
        d.SayIf("CreditAgain", Is(VarBeaNoCredit), Beatrice,
            "\"Come round on the loan, have you? My Exchequer swore you would, and they are insufferable when they're right. Eighteen " +
            "billion guilders, same terms as before.\"", "CreditTerms");
        d.Say("Credit", Beatrice, "\"Lend, he says. How quaint.\"", "Credit2");
        d.Say("Credit2", Beatrice,
            "\"Very well. Rizia gets a war credit: eighteen billion guilders straight out of my Exchequer. Between family, that's " +
            "barely pocket money.\"", "CreditTerms");
        d.Branch("CreditTerms", "TermsMid", "TermsShort");
        d.SayIf("TermsMid", $"{turn} <= 6", Beatrice,
            "\"You'll pay it back over the next few seasons. My Exchequer wants our money home before your reign grows exciting " +
            "in other ways.\"",
            "CreditMenu");
        d.Say("TermsShort", Beatrice,
            "\"On a tight schedule, I'm afraid. Your reign is wearing on, Romus, and my Exchequer has an ugly habit of watching " +
            "the calendar.\"",
            "CreditMenu");
        d.Do("CreditMenu", null, Gate("CreditWhy"), Gate("Credit4"), "CreditNo");
        d.Opt("CreditWhy", Not(VarBeaAskedInterest), "\"And the interest?\"", null, T(VarBeaAskedInterest), "CreditWhy2");
        d.Say("CreditWhy2", Beatrice,
            "\"Strict family rates, Romus. Twenty-four billion back for eighteen lent. Steep enough to sting, yet kinder than " +
            "you deserve.\"", "CreditMenu");
        string creditScript = Inc(Budget, 6) + Inc(VarRumburgCredits, 1) + $"{V(VarRumburgDebt)} = 8; " + Inc(VarRumburgPatience, -1) +
                              S(VarBeaGave, "credit");
        string Repay(int rate, int turns) =>
            creditScript + $"{V(ModRumburgCredit)} = {-rate}; {V(ModRumburgCredit + "_Turns")} = {turns}; ";
        const string drawUp = "\"Draw it up.\"";
        d.Opt("Credit4", $"{turn} <= 6", drawUp, "+6 Budget, -2 Budget Per Turn for 4 Turns", Repay(2, 4), "CreditDone");
        d.Say("CreditDone", Beatrice, "\"Expect the papers in Porte Drazon by Friday.\"", "CreditDone2");
        d.Say("CreditDone2", Beatrice, "\"Mind the fine print, Romus. Rumburg always collects.\"", "Back");
        d.Opt("CreditNo", null, "\"Rizia doesn't borrow to fight.\"", null, T(VarBeaNoCredit), "CreditNo2");
        d.Say("CreditNo2", Beatrice, "\"Then Rizia's vaults are fuller than its ledgers look. Good for Rizia.\"", "Hub");

        // 3. the Bludish Freedom Front on the Wehzek ports
        d.Opt("AskRaids", $"{raids} < 2 and not {dossier} and {pat} > 0 and {Not(Q(3))}",
            "\"Your friends in the Bludish Freedom Front. Can they hit Wehlen's ports?\"", null, T(Q(3)), "RaidRefused", "Raid1", "RaidAgain");
        d.SayIf("RaidRefused", $"{raids} == 0 and {Is(VarBeaNoRaids)}", Beatrice,
            "\"Back to the Bluds already? I thought your tender scruples had settled that. Funny how rarely they survive a real " +
            "war.\"", "RaidMenu");
        d.SayIf("Raid1", $"{raids} == 0", Beatrice,
            "\"'Friends' is pushing it, my dear. They are violent, treacherous, and outlawed in half of Merkopa.\"", "Raid1b");
        d.Say("Raid1b", Beatrice, "\"On the other hand, they do have a gift for arson.\"", "RaidMenu");
        d.Say("RaidAgain", Beatrice,
            "\"Again? Wehzek radio hasn't even stopped screaming your name from last time. Same terms?\"", "RaidMenu");
        d.Do("RaidMenu", null, Gate("RaidWhy"), "RaidYes", "RaidNo");
        d.Opt("RaidWhy", Not(VarBeaAskedRaidWhy), "\"And if it comes out that Rizia asked?\"", null, T(VarBeaAskedRaidWhy), "RaidWhy2");
        d.Say("RaidWhy2", Beatrice, "\"Then Sordland will shriek to the heavens.\"", "RaidWhy3");
        d.Say("RaidWhy3", Beatrice, "\"And I shall act positively scandalized, right alongside everyone else.\"", "RaidMenu");
        d.Opt("RaidYes", null, "\"Have them strike the ports.\"", "-1 Budget",
            Inc(Count(Lever.BffRaids), 1) + Talk.Weaken(1) + Inc(Budget, -1) + T("RiziaDLC.Diplomacy_Wehlen_FundBFF") +
            Inc(NpSordland, -1) + Inc(NpValgsland, -1) + Inc(VarRumburgPatience, -1) +
            $"if {N(VarBffFirstTurn)} == 0 then {SetTurn(VarBffFirstTurn)} end; " + S(VarBeaGave, "raids"), "Raid3");
        d.Branch("Raid3", "Raid3Again", "Raid3First");
        d.SayIf("Raid3Again", $"{raids} >= 2", Beatrice,
            "\"Consider it arranged. Should anyone pry, we were discussing the weather in Thornbourgh. It is always miserable, " +
            "so no one bothers checking.\"", "Back");
        d.Say("Raid3First", Beatrice, "\"Done. If anyone pries, we were chatting about my niece's birthday.\"", "Back");
        d.Opt("RaidNo", null, "\"No. Not like that.\"", null, T(VarBeaNoRaids), "RaidNo2");
        d.Say("RaidNo2", Beatrice, "\"A clean conscience, then. How very Rizian.\"", "Hub");

        // 4. Bludish fighters for the Royal Army
        d.Opt("AskFighters", $"{fighters} < 1 and not {dossier} and {pat} > 0 and {Not(Q(4))}",
            "\"I could use more men. Would the Bluds fight for Rizia?\"", null, T(Q(4)), "FigAgain", "Fig1");
        d.SayIf("FigAgain", Is(VarBeaNoFighters), Beatrice,
            "\"Reconsidering the Bluds, Romus? They're still for hire, as ever. Two companies, gold in advance, and your proud " +
            "officers will still despise the sight of them.\"", "FigMenu");
        d.Say("Fig1", Beatrice, "\"Pay well enough, and they'd fight anyone short of Smolak.\"", "Fig1b");
        d.Say("Fig1b", Beatrice, "\"Two companies of hard men, paid strictly in gold. Your tidy officers will detest them.\"", "FigMenu");
        d.Do("FigMenu", null, Gate("FigWhy"), "FigYes", "FigNo");
        d.Opt("FigWhy", Not(VarBeaAskedFigWhy), "\"Will they take orders?\"", null, T(VarBeaAskedFigWhy), "FigWhy2");
        d.Say("FigWhy2", Beatrice, "\"From whoever holds the purse, provided they're in the mood.\"", "FigWhy3");
        d.Say("FigWhy3", Beatrice, "\"Park a Rizian officer beside them, Romus. Preferably a very large one.\"", "FigMenu");
        d.Opt("FigYes", null, "\"Send them.\"", "-2 Budget",
            Inc(Count(Lever.BffFighters), 1) + Inc(Mercs, 2) + Inc(Budget, -2) + T("RiziaDLC.Resources_Military_RumburgianBFFMercenaries") +
            T("RiziaDLC.Diplomacy_Wehlen_FundBFF") + Inc(NpSordland, -1) + Inc(VarRumburgPatience, -1) +
            $"if {N(VarBffFirstTurn)} == 0 then {SetTurn(VarBffFirstTurn)} end; " + S(VarBeaGave, "fighters"), "Fig2");
        d.Say("Fig2", Beatrice, "\"They'll reach Montaklar inside the week. Keep a tight hand on them. They bite.\"", "Back");
        d.Opt("FigNo", null, "\"Rizia will fight its own war.\"", null, T(VarBeaNoFighters), "FigNo2");
        d.Say("FigNo2", Beatrice, "\"Quite noble. Do let us hope it's enough.\"", "Hub");

        // goodbye: the King may leave her a promise, which she remembers next time
        d.Opt("ByeZille", $"not {zille} and {pat} > 0", "\"I'll ring you myself the day Zille is ours.\"", null, S(VarBeaPromise, "zille"),
            "ByeZille2");
        d.Say("ByeZille2", Beatrice, "\"I shall hold you to that, Romus. I hold everyone to their word. Saves a great deal of " +
                                     "fuss.\"", "Hangup");
        d.Opt("ByeEnd", $"{zille} and {pat} > 0 and {calls} >= 2", "\"The next time I ring, it will be to tell you it's over.\"", null,
            S(VarBeaPromise, "end"), "ByeEnd2");
        d.Say("ByeEnd2", Beatrice, "\"Then I shall take that call personally, my dear.\"", "Hangup");
        d.Opt("Bye", first, "\"That's all for now, Beatrice.\"", null, null, "ByeBranch");
        d.Opt("ByeLater", $"not ({first})", "\"Thank you, Beatrice. That will be all.\"", null, null, "ByeBranch");
        d.Branch("ByeBranch", "ByeLast", "Bye1", "ByeHeld", "ByeMissed", "Bye2", "Bye3");
        d.SayIf("ByeLast", $"{pat} <= 0", Beatrice, "\"Save your next call for the day you can tell me it's over.\"", "Hangup");
        d.SayIf("Bye1", first, Beatrice,
            "\"Off you go, then. Win your war, and do try not to get shot. Rumburg has far too much invested in you.\"", "Hangup");
        d.SayIf("ByeHeld", held, Beatrice,
            "\"Go rouse your army, Romus. One month's holiday I can forgive; don't make it a habit.\"", "Hangup");
        d.SayIf("ByeMissed", missed, Beatrice,
            "\"Then do better this month, Romus. And for heaven's sake, eat something. You sound like a man living on coffee and " +
            "casualty lists.\"",
            "Hangup");
        d.SayIf("Bye2", $"{calls} == 2", Beatrice,
            "\"I'll leave you to your maps, then. Give Vina my love, won't you? She is the only soul in that palace who remembers " +
            "to write.\"", "Hangup");
        d.Say("Bye3", Beatrice,
            "\"Wrap it up, my dear. A war is just like a dinner party: the real art is knowing when to leave.\"", "Hangup");
        d.Branch("Hangup", "Hangup1", "Hangup2", "Hangup3");
        d.SayIfDo("Hangup1", first, Narrator, "A sharp click, and the line went dead. Beatrice never said goodbye on the telephone. " +
                                              "She thought it common.", null, "End");
        d.SayIfDo("Hangup2", $"{calls} == 2", Narrator,
            "She hung up before I could answer. Somewhere in Thornbourgh, I had no doubt, a minister was already finding out what " +
            "my phone call had cost him.", null, "End");
        d.SayDo("Hangup3", Narrator,
            "The receiver clicked hollow against my ear. I did not put it down at once, just sat listening to the flat hum where " +
            "Thornbourgh had been.", null,
            "End");

        // ---- the call where she says no
        d.SayIf("NoMore", $"{pat} <= 0", Beatrice, "\"Save your breath, Romus. The answer is no.\"", "NoAsk");
        d.Opt("NoAsk", null, "\"You haven't heard the question.\"", null, null, "NoAsk2");
        d.Say("NoAsk2", Beatrice, "\"I hardly need to. You've been asking the same thing for months, Romus. Only my answer changed.\"", "NoRecall");
        // What the King promised her in Thornbourgh (EarlyT7Diplomacy) is remembered.
        d.Branch("NoRecall", "NoQuick", "NoRepay", "NoWhy");
        d.SayIf("NoQuick", promised("end"), Beatrice,
            "\"Last time we spoke, you promised me it would be finished. I even penciled the date into my diary.\"",
            "NoQuick2");
        d.Say("NoQuick2", Beatrice, "\"I have turned two whole pages since then.\"", "NoWhy");
        d.SayIf("NoRepay", gave("credit"), Beatrice,
            "\"You've had your eighteen billion, Romus. My Exchequer expects some of it coming back.\"", "NoRepay2");
        d.Say("NoRepay2", Beatrice, "\"And they never lose count, I assure you.\"", "NoWhy");
        d.Branch("NoWhy", "NoPales", "NoDossier", "NoTwoWars", "NoTired");
        d.SayIf("NoPales", gave("raids"), Beatrice,
            "\"I sent rifles for your raids on the ports, and the dossiers landed right back on my desk. There is nothing left " +
            "to spare.\"",
            "NoFavour");
        d.SayIf("NoDossier", dossier, Beatrice,
            "\"Wraclawitz is waving photographs of Rumburgian rifles in Bludish hands, and Rayne has had them framed.\"", "NoDossier2");
        d.Say("NoDossier2", Beatrice, "\"I cannot be caught arming anyone's war this season, Romus. Not even yours.\"", "NoFavour");
        d.SayIf("NoTwoWars", twoWars, Beatrice,
            "\"You've dragged yourself into two wars, and Rumburg is footing a share of both.\"", "NoTwoWars2");
        d.Say("NoTwoWars2", Beatrice, "\"GRACE has asked me to stop. For once, they happen to be right.\"", "NoFavour");
        d.Say("NoTired", Beatrice,
            "\"My ministers added up what your war has cost Rumburg, and for the life of me I can't find a reason to keep saying " +
            "yes.\"", "NoTired2");
        d.Say("NoTired2", Beatrice, "\"Rumburg has troubles enough of its own, Romus, starting with Sordland.\"", "NoFavour");
        d.Say("NoFavour", Beatrice,
            "\"I will keep making the proper noises at the Alliance. Beyond that, Rumburg has done its last favour for now.\"",
            "No1", "No2", "No3");
        d.Opt("No1", null, "\"Then I'll finish it without Rumburg.\"", null, T(VarRumburgSaidNo), "No1a");
        d.Say("No1a", Beatrice, "\"Hmph. I don't doubt you'll try. Always such a stubborn boy.\"", "Hangup");
        d.Opt("No2", null, "\"Lena would never leave me to fight alone.\"", null, T(VarRumburgSaidNo) + T(VarRumburgInsulted) + Inc(NpRumburg, -1), "No2a");
        d.Say("No2a", Beatrice, "\"Don't you dare use my sister against me, Romus. Not over a telephone line.\"", "No2b");
        d.Say("No2b", Narrator, "The line hummed in silence.", "No2c");
        d.Say("No2c", Beatrice, "\"Goodbye, Romus.\"", "No2d");
        d.SayDo("No2d", Narrator, "The receiver clicked dead. In all the years I had known Beatrice, it was the first time she had " +
                                  "ever said goodbye.", null, "End");
        d.Opt("No3", null, "\"What would change your mind?\"", null, T(VarRumburgSaidNo) + T(VarRumburgWantsCeasefire), "No3a");
        d.Say("No3a", Beatrice, "\"An end date.\"", "No3b");
        d.Say("No3b", Beatrice,
            "\"Pocket what you've won, Romus, and sit down with the Wehzeks before winter forces your hand.\"", "Hangup");

        d.Finish();
    }
}
