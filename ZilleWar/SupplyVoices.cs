namespace ZilleWar;

/// <summary>
/// The other capitals during the war, each with its own interest:
/// - Valgsland (Chancellor Hegel): first a cable read out by Laurento (the Wehzek miners in Isor, Contanan arms through
///   Valgslandian ports, the fleet in the Markian Sea), then, if Rizia escalated, a call: ground the submarines or lose
///   Valgslandian ports ("Rizia_Budget_Modifier_ZilleWarValgslandPorts").
/// - Wehlen (President Smolak): a ceasefire on the present line, priced in vanilla's own currency (Rico's extradition,
///   the Bludish border ban, full Wehzek rights). Accepting ends the war through WarFlow.VarCeasefire.
/// - Morella (Prime Minister Saltana): unmarked aircraft over the Gulf of Moridia, priced by Rizia's MITZ stance.
/// - The consulate files: found once Zille city is in Rizian hands, they name Héctor Ramiro of the Lespian consulate as
///   the organiser of the Friendship Day bombing. Publish, confront Alvarez, keep it as leverage, or burn it.
/// </summary>
internal static partial class SupplyWar
{
    private const string RicoExtradition = "RiziaDLC.Diplomacy_Wehlen_PromiseRicoExtradition";
    private const string BludishBan = "RiziaDLC.Situation_Order_Wehlen_Terrorism_BludishBan";
    private const string WehzekRights = "RiziaDLC.Situation_Law_WehlenRights_Full";
    private const string ValgslandMitz = "RiziaDLC.Diplomacy_Valgsland_PromiseITZTakeover";
    private const string Discovered = "RiziaDLC.Zille_Discovered_LespianInvolvement";
    private const string Publicized = "RiziaDLC.Zille_Publicized_LespianInvolvement";

    /// <summary>
    /// The Valgslandian and CSP embargo of WorldEmbargo is in force: the same rule as its HUD line (Rizian troops hold some of
    /// Zille, no peace treaty yet) and the same exclusions.
    /// </summary>
    internal static readonly string EmbargoOn =
        $"({Is(AnDeclaration.VarDeclared)} and ({Is(WarFlags.Active)} or {Is(WarFlags.ZilleCityHeld)} or {Is(WarFlags.Liberated)}) " +
        $"and {Not(ZilleTreaty.VarPeace)} and {Not("RiziaDLC.Policy_Diplomacy_Caleqabiz_ValgslandCSP")} and {Not("RiziaDLC.Trait_CommieKing")})";

    // ------------------------------------------------------------------ Valgsland

    private static void RegisterHegel()
    {
        var d = new Dlg(HegelConv, "ZilleWar.Hegel.");
        string stage = N(VarValgslandStage);
        string stageDone = SetTurn(VarValgslandStageTurn);

        d.Start(HegelConv, ResetAsked, "Which");
        d.Branch("Which", "CableIn", "CallIn");

        // ---- stage 1: the cable
        d.SceneIf("CableIn", $"{stage} == 0",
            "Laurento walked straight in without knocking, which I had never seen him do. He carried a cable slip by one corner, " +
            "well clear of his coat.",
            "PlaySceneMusic(Diplomacy);", $"AddConversant(\"{Esquibel}\");", "Cable1");
        d.Say("Cable1", Esquibel,
            "\"From Chancellor Hegel, Your Majesty. His ambassador came in person to hand it over. Three points, and whatever " +
            "we write back, expect to hear it read aloud somewhere.\"", "Cable2");
        // The Valgslandian and CSP embargo (WorldEmbargo) has been in force since the declaration; the cable builds on it.
        d.Branch("Cable2", "Cable2E", "Cable2P");
        d.SayIf("Cable2E", EmbargoOn, Esquibel,
            "\"First, his embargo, as though Ms. Werner lets us forget it for an hour. Second, the miners of Isor: harm them, " +
            "and Valgsland goes straight to the Alliance.\"", "Cable3");
        d.Say("Cable2P", Esquibel,
            "\"First, the miners of Isor, whom Valgsland's unions insist on calling their brothers. Harm them, and Valgsland marches " +
            "straight to the Alliance.\"", "Cable3");
        d.Say("Cable3", Esquibel,
            "\"Next, Contanan freighters keep calling at Valgslandian ports. 'Lawful commerce,' he writes, which is his polite " +
            "word for rifles. Meanwhile, his fleet keeps drilling in the Markian Sea.\"",
            "Guarantee", "Defy", Gate("OfferMitz"), "Stall");
        d.Opt("Guarantee", null,
            "\"Give him his guarantees. The miners of Isor will be safe, and his observers may come and see it for themselves.\"",
            "-1 Authority", Inc(Authority, -1) + Talk.Weaken(1) + S(VarValgslandCable, "guarantee") +
                            $"{V(VarValgslandStage)} = 1; " + stageDone, "Guarantee2");
        d.Say("Guarantee2", Esquibel,
            "\"He'll pocket that without a word of thanks, and keep a few Contanan freighters held in port just so you remember " +
            "who is watching. At least Valgsland will have less reason to prop up Smolak.\"", "CableEnd");
        d.Opt("Defy", null, "\"Rizia takes no lectures from Valgsland. Tell him so.\"", "+1 Authority",
            Inc(Authority, 1) + Inc(NpValgsland, -2) + Strengthen(1) + S(VarValgslandCable, "defied") + $"{V(VarValgslandStage)} = 1; " +
            stageDone, "Defy2");
        d.Say("Defy2", Esquibel,
            "\"Allow me to sand the corners off before I send it. Hegel will read between the lines all the same, and Smolak will " +
            "sleep better tonight. Expect those Contanan freighters to run like clockwork.\"", "CableEnd");
        d.Opt("OfferMitz", $"{Not(VarLespiaMitz)} and {Not(MitzPromise)} and {Not(MitzPromiseLate)} and {Not(ValgslandMitz)}",
            "\"Tell him Rizia might see the Meftiem his way, if Valgsland's ports see this war ours.\"",
            "Promises Rizia's MITZ Vote to Valgsland",
            T(ValgslandMitz) + Inc(NpLespia, -1) + Talk.Weaken(1) + S(VarValgslandCable, "mitz") +
            $"{V(VarValgslandStage)} = 1; " + stageDone, "Mitz2");
        d.Say("Mitz2", Esquibel,
            "\"That is a dangerous pledge, Your Majesty. Alvarez will have it on his desk before dinner. Still, Smolak's friends " +
            "in Valgsland will lose their hurry, and those Contanan freighters will find its harbors remarkably crowded.\"", "CableEnd");
        d.Opt("Stall", null, "\"Thank the Chancellor for his concern, and say nothing else.\"", null,
            S(VarValgslandCable, "stalled") + $"{V(VarValgslandStage)} = 1; " + stageDone, "Stall2");
        d.Say("Stall2", Esquibel, "\"A polite evasion. Hegel knows that language by heart. He'll write again, or he'll ring.\"", "CableEnd");
        d.Say("CableEnd", Narrator, "Laurento refolded the cable along its creases, slipped it into his jacket, and exhaled slowly.", "End");

        // ---- stage 2: Hegel rings himself
        d.Scene("CallIn",
            "An aide set the blue telephone before me. The operator named Valgsland, the switch clicked over, and the line fell " +
            "so still I could hear the Chancellor breathing before he spoke.", null,
            Music + "PlaySoundEffect(\"PhonePickUp\"); " + $"AddConversant(\"{Hegel}\");", "Front");
        d.Say("Call1", Hegel, "\"Mr. Toras. You are busy killing Wehzeks, so I will keep this short.\"", "Why");
        d.Branch("Front", "FrontZilleLost", "FrontPortNanta", "FrontPortIsor", "FrontAur", "FrontZille", "Call1");
        d.SayIf("FrontZilleLost", $"{CallKind("lost", "mixed", "wonLoss")} and {Eq(VarCallLoss, "Zille")}", Hegel,
            "\"Mr. Toras. I hear President Smolak has Zille back in his hands. Perhaps that has sharpened your hearing.\"", "Why");
        foreach (string port in new[] { "Nanta", "Isor" })
        {
            d.SayIf("FrontPort" + port, Is(ZilleOperation.CapturedVar(port)), Hegel,
                $"\"Mr. Toras. Your troops are standing in {port}. Valgslandian vessels have anchored there for a hundred years, " +
                $"and our captains still know the channel by heart.\"", "Why");
        }

        d.SayIf("FrontAur", Is(ZilleOperation.CapturedVar("Auremina")), Hegel,
            "\"Mr. Toras. Your army is up in the Auremina hills. The miners of Isor can hear your guns rolling down to their pitheads.\"", "Why");
        d.SayIf("FrontZille", Is(WarFlags.ZilleCityHeld), Hegel,
            "\"Mr. Toras. You have Zille, and you have the Wehzeks inside it. Understand that Valgsland is counting every last " +
            "one.\"", "Why");
        d.Branch("Why", "RF_Guar", "WhyVillage", "WhyCaleqabiz", "WhyLespia", "WhyBff", "WhySubs", "WhyCable", "WhyPlain");
        d.SayIf("WhyVillage", Eq(VarBludsIncident, "kept"), Hegel,
            "\"Your Bludish mercenaries gunned down eleven villagers above Zille, and you kept them on the line. I have the photographs " +
            "pinned right on my cabinet room wall.\"", "Demand");
        d.SayIf("WhyCaleqabiz", Is(VarLespiaCaleqabiz), Hegel,
            "\"Lespian warships are taking on fuel at Caleqabiz. You have opened the Antacean's door to ATO, Mr. Toras, and the " +
            "Contanan Security Pact does not leave that unanswered.\"", "Demand");
        d.SayIf("WhyLespia", Is(VarLespiaStrait), Hegel,
            "\"Lespian warships are halting ships in the Strait of Kreleck on your say-so. Alvarez has spent years itching to " +
            "get one hand on that strait, and you just gave him both.\"", "Demand");
        d.SayIf("WhyBff", $"{N(Count(Lever.BffRaids))} > 0", Hegel,
            "\"You are paying the Bludish Freedom Front to blow up harbors full of dockworkers. Valgsland has a plain word for " +
            "that, and soon enough the Alliance will too.\"", "Demand");
        d.SayIf("WhySubs", $"{N(Count(Lever.Submarines))} >= 2", Hegel,
            "\"We have caught your submarines twice skirting our patrol lines in the Markian approaches. Once is sloppy work. " +
            "Twice is deliberate.\"", "Demand");
        d.SayIf("WhyCable", Eq(VarValgslandCable, "stalled"), Hegel,
            "\"My ambassador's cable drew a polite evasion. I know that language by heart, Mr. Toras, and I have a long memory.\"", "Demand");
        d.Say("WhyPlain", Hegel, "\"I have watched this squalid little war of yours long enough, Mr. Toras. Time you heard " +
                                 "where Valgsland stands: beside Wehlen, and against you.\"", "Demand");
        // Rizia sold its Meftiem vote to Lespia for Lespia's vote at the Alliance (SupplyAlvarez): Hegel knows.
        const string veto = "\"And do not hide behind Mr. Alvarez's vote in Konstantium. He can kill a motion on the floor. He " +
                            "cannot pry open a Valgslandian port.\"";
        d.Branch("Demand", "DemandE", "DemandPlain");
        d.SayIf("DemandE", EmbargoOn, Hegel,
            "\"Valgslandian destroyers are patrolling the Markian Sea, and they are not leaving. Keep your submarines south of " +
            "the strait, or we push for sanctions at the Alliance and lock the last gap your cargo has been slipping through our " +
            "embargo.\"", "DemandE2");
        d.Say("DemandE2", Hegel,
            "\"Any hull that calls at a Rizian port gets turned back from ours. No exceptions.\"", "VetoE");
        d.Branch("VetoE", "VetoESay", "MenuE");
        d.SayIf("VetoESay", Is(VarLespiaAllianceVote), Hegel, veto, "MenuE");
        d.Do("MenuE", null, "Yield", "RefuseE");
        d.Say("DemandPlain", Hegel,
            "\"Valgslandian destroyers are patrolling the Markian Sea, and they are not leaving. If you want this settled quietly, " +
            "keep your submarines south of the strait. Push me, and Valgsland calls for sanctions at the Alliance while our ports " +
            "shut their gates to Rizian cargo.\"", "Veto");
        d.Branch("Veto", "VetoSay", "Menu");
        d.SayIf("VetoSay", Is(VarLespiaAllianceVote), Hegel, veto, "Menu");
        d.Do("Menu", null, "Yield", "Refuse");
        d.Opt("Yield", null, "\"Very well. The submarines stay south.\"",
            "No More Submarine Patrols", T(VarSubsGrounded) + S(VarValgslandCall, "yielded") +
            $"{V(VarValgslandStage)} = 2; " + stageDone, "Yield2");
        d.Say("Yield2", Hegel,
            "\"Sensible. You see, Mr. Toras, a socialist and a king can still find one piece of common ground: fewer funerals. " +
            "Do not make me ring a second time.\"", "CallEnd");
        string refuse = T(VarValgslandPorts) + $"{V(ModValgsland)} = -1; " + Inc(NpValgsland, -2) + S(VarValgslandCall, "defied") +
                        $"{V(VarValgslandStage)} = 2; " + stageDone;
        d.Opt("Refuse", null, "\"Close your ports, then. Rizia will manage without Valgslandian cargo.\"", "-1 Budget Per Turn", refuse, "Refuse2");
        d.Opt("RefuseE", null, "\"Tighten your embargo, then. Rizia has managed so far.\"", "-1 Budget Per Turn", refuse, "Refuse2");
        d.Say("Refuse2", Hegel, "\"Then you will manage alone, Mr. Toras, and Wehlen will not be alone for a single day. " +
                                "Good day.\"", "CallEnd");
        d.SayDo("CallEnd", Narrator, "The line snapped dead in my ear. Not once in the entire call had Hegel called me Your Majesty.",
            null, "End");
        d.Finish();
    }

    // ------------------------------------------------------------------ Wehlen

    private static void RegisterSmolak()
    {
        var d = new Dlg(SmolakConv, "ZilleWar.Smolak.");
        string s = N(ZilleCampaign.VarStrength);
        string held = Is(WarFlags.ZilleCityHeld);
        string calls = N(VarSmolakCalls);
        string reduced = $"{s} <= 4";
        string full = $"{s} > 4";
        string ceasefire = T(WarFlow.VarCeasefire) + Inc(NpWehlen, 2);

        d.Start(SmolakConv, ResetAsked + Inc(VarSmolakCalls, 1) + SetTurn(VarSmolakTurn) + Music + "PlaySoundEffect(\"PhoneRingPickUp\"); ", "Phone");
        d.SayDo("Phone", Esquibel,
            "\"President Smolak, Your Majesty. Through the Kyrutian embassy. He asked for you by name, and then by several other names.\"",
            $"AddConversant(\"{Esquibel}\"); AddConversant(\"{Smolak}\");", "Open");
        // The last phase, as Smolak tells it: one port of two, a city taken off the aim, a city of his taken back.
        var news = new List<string>();
        foreach ((string got, string other) in new[] { ("Nanta", "Isor"), ("Isor", "Nanta") })
        {
            news.Add("OpenPart" + got);
            d.SayIf("OpenPart" + got, $"{CallKind("partial")} and {Eq(VarCallGain, got)}", Smolak,
                $"\"Your Majesty. So you took {got}. Enjoy the sea breeze. {other} is still mine, and so is every inch of the strait " +
                $"it looks out on.\"", "Offer");
        }

        foreach (string c in CallPlaces)
        {
            string id = c.Replace(" ", "");
            bool city = IsZilleCity(c);
            news.Add("OpenOther" + id);
            d.SayIf("OpenOther" + id, $"{CallKind("other")} and {Eq(VarCallGain, c)}", Smolak, city
                ? $"\"Your Majesty. Your generals swung wide of their target and stumbled into {c} instead. My staff tells me the " +
                  $"polite word for that is flexibility.\""
                : $"\"Your Majesty. You clawed {c} back. I do hope the prize matches the butcher's bill. Shall we talk like sensible " +
                  $"men now?\"", "Offer");
            news.Add("OpenTraded" + id);
            d.SayIf("OpenTraded" + id, $"{CallKind("wonLoss", "mixed")} and {Eq(VarCallLoss, c)}", Smolak,
                $"\"Your Majesty. You nibble off a piece of my ground, I walk into {c}. Keep this up and we will have swapped the " +
                $"whole region before winter. I say we stop playing musical chairs.\"", "Offer");
            news.Add("OpenRetook" + id);
            d.SayIf("OpenRetook" + id, $"{CallKind("lost")} and {Eq(VarCallLoss, c)}", Smolak, city
                ? $"\"Your Majesty. My boys are back home in {c}. I thought I'd ring while your clerks are still tallying what " +
                  $"that little excursion cost you.\""
                : $"\"Your Majesty. My boys are parked in {c}, well over your side of the old border. Strikes me as a fine moment " +
                  $"for a neighborly chat.\"",
                "Offer");
        }

        d.Branch("Open", new[] { "OpenAgain", "OpenQuiet" }.Concat(news)
            .Concat(new[] { "OpenAuremina", "OpenHeldFedo", "OpenHeld", "OpenMissed", "OpenStrong", "OpenPlain" }).ToArray());
        d.SayIf("OpenQuiet", Is(VarCallHeld), Smolak,
            "\"Your Majesty. A whole month without a peep from your guns. Either your arm is sore or your head is clearing, and " +
            "I rang on the off chance it's the second.\"", "Offer");
        d.SayIf("OpenAuremina", Is(ZilleOperation.CapturedVar("Auremina")), Smolak,
            "\"Your Majesty. So you have my gold hills, and the miners up in Auremina are humming your anthem in a thick Wehzek " +
            "accent. Have your fun. Gold gets awfully heavy on the walk home.\"", "Offer");
        d.SayIf("OpenMissed", $"not {held} and {CallKind("missed")} and {Eq(VarCallLastAim, "Harbor")}", Smolak,
            "\"Your Majesty. Your army marched down the river, took a long look at Zille, and turned right back upstream. While " +
            "you're still counting heads, I thought you might lend an ear.\"", "Offer");
        d.SayIf("OpenHeldFedo", $"{held} and {Is(CityEvents.Flag("Zille_BannerRaised"))}", Smolak,
            "\"Your Majesty. Your troops are sprawled across my harbor, my hotels, and the square that wore my name until they " +
            "unscrewed it. Fedo Square, of all things. How charmingly dusty.\"", "Offer");
        d.SayIf("OpenAgain", $"{calls} >= 2", Smolak,
            "\"Your Majesty. Last month you told me Zille was not for sale. I will keep it brief this time. My terms got sweeter, " +
            "seeing as my hand got worse.\"", "Offer");
        d.SayIf("OpenHeld", held, Smolak,
            "\"Your Majesty. Your boys have their boots up in my harbor and my hotels. Do tell me if the beds aren't soft enough.\"", "Offer");
        d.SayIf("OpenStrong", $"{s} >= 7", Smolak,
            "\"Your Majesty. My generals report that your army is terribly brave and terribly unlucky. I figured I'd ring before " +
            "they have to add terribly dead.\"", "Offer");
        d.Say("OpenPlain", Smolak,
            "\"Your Majesty. You have had your say, and the papers in Wraclawitz have shouted theirs right back. What do you say " +
            "we let the grown-ups talk now?\"",
            "Offer");
        d.Branch("Offer", "OfferAgain", "Offer1");
        d.SayIf("OfferAgain", $"{calls} >= 2", Smolak,
            "\"The same offer, then, at a better price. A ceasefire on the line where our armies stand tonight, and in return...\"", "Terms");
        d.Say("Offer1", Smolak,
            "\"So here is my deal. A ceasefire tonight, right on the line where our armies stand, and in return...\"", "Terms");
        // Each demand is voiced only while it is still open: Ricardus until he is handed over or promised (he is still at large
        // during the war: Smolak wants him the day the Rizian police find him), the border ban and the Wehzek rights until the King
        // has already granted them.
        string rico = $"(Variable[\"RiziaDLC.Rico_Extradited\"] ~= true and Variable[\"{RicoExtradition}\"] ~= true)";
        string ricoHeld = "(Variable[\"RiziaDLC.Rico_Arrested\"] == true)";
        string ban = $"(Variable[\"{BludishBan}\"] ~= true)";
        string rights = $"(Variable[\"{WehzekRights}\"] ~= true)";
        d.Branch("Terms", "TermsNone", "TRico", "TRicoFree", "TBan");
        d.SayIf("TermsNone", $"not {ban} and not {rights} and ({reduced} or not {rico})", Smolak,
            "\"...nothing you haven't already handed over, Your Majesty. Funny how a hard season takes the edge off a man's appetite.\"", "Aside");
        d.SayIf("TRico", $"{full} and {rico} and {ricoHeld}", Smolak,
            "\"...your cousin Ricardus takes a trip to Wraclawitz to answer for Smolak Square.\"", "TBan");
        d.SayIf("TRicoFree", $"{full} and {rico}", Smolak,
            "\"...your cousin Ricardus, the minute your police finally sniff him out, takes a trip to Wraclawitz to answer for " +
            "Smolak Square.\"", "TBan");
        d.Branch("TBan", "TBanSay", "TRights");
        d.SayIf("TBanSay", ban, Smolak,
            "\"You bolt your border shut against the Bludish bandits Thornbourgh keeps arming.\"", "TRights");
        d.Branch("TRights", "TRightsSay", "TEnd");
        d.SayIf("TRightsSay", rights, Smolak,
            "\"And every Wehzek living in Rizia stands equal before your law, same as any Rizian.\"", "TEnd");
        d.Branch("TEnd", "TEndFull", "TEndReduced");
        d.SayIf("TEndFull", full, Smolak,
            "\"The exact terms my ministers had on the table before you decided shooting was faster.\"", "Aside");
        d.Say("TEndReduced", Smolak,
            "\"You can keep your cousin. Turns out my appetite isn't what it was.\"", "Aside");
        d.Branch("Aside", "AsideFiles", "AsideBeatrice", "AsideAgain", "AsidePlain");
        // the King has published the consulate files (Smolak's own investigators traced the bomb to Lespia, and he sat on it)
        d.SayIf("AsideFiles", $"{Eq(VarRamiro, "publish")} and {full} and {rico}", Narrator,
            "Laurento leaned close to my ear.", "AsideFiles_s");
        d.Say("AsideFiles_s", Esquibel,
            "\"He is still demanding Ricardus for Smolak Square, Your Majesty, after we laid bare whose bomb it was. The man knew " +
            "the truth and has the nerve to ask anyway.\"", "Answer");
        d.SayIf("AsideAgain", $"{calls} >= 2", Narrator, "Laurento leaned close, keeping his voice low.", "AsideAgain_s");
        d.Say("AsideAgain_s", Esquibel,
            "\"His price dropped since last month, Your Majesty. That is the sound of a garrison chewing on half rations.\"", "Answer");
        d.SayIf("AsideBeatrice", Is(VarRumburgWantsCeasefire), Narrator, "Laurento leaned in.", "AsideBeatrice_s");
        d.Say("AsideBeatrice_s", Esquibel,
            "\"A ceasefire on the present line means we keep what we hold, and it gives Queen Beatrice the end date she asked " +
            "for.\"", "Answer");
        d.Say("AsidePlain", Narrator, "Laurento cupped a hand by the mouthpiece and murmured to me.", "AsidePlain_s");
        d.Say("AsidePlain_s", Esquibel,
            "\"A ceasefire on the current line leaves us with what we hold, Your Majesty. Only you can say if that is enough.\"",
            "Answer");

        // The full price includes Ricardus only when Smolak asked for him (TRico); otherwise it is the reduced one.
        string withRico = $"({full} and {rico})";
        d.Branch("Answer", Gate("AcceptFull"), Gate("AcceptReduced"), Gate("Counter"), "Refuse");
        d.Opt("AcceptFull", withRico, "\"Rizia accepts. The guns go quiet at midnight.\"", "-2 Authority, Promises Ricardus to Wehlen",
            ceasefire + Inc(Authority, -2) + T(RicoExtradition) + T(BludishBan) + T(WehzekRights) + S(VarSmolakAnswer, "accepted") +
            S(VarCeasefireTerms, "full"), "Accepted");
        d.Opt("AcceptReduced", $"not {withRico}", "\"Rizia accepts. The guns go quiet at midnight.\"", "-1 Authority",
            ceasefire + Inc(Authority, -1) + T(BludishBan) + T(WehzekRights) + S(VarSmolakAnswer, "accepted") +
            S(VarCeasefireTerms, "reduced"), "Accepted");
        d.Say("Accepted", Smolak,
            "\"Midnight, then. I will tell my generals. You may tell your cousin.\"", "Close");
        d.Opt("Counter", $"{full} and {Not(Q(1))}", "\"Rights for your Wehzeks, and nothing else. That is my only offer.\"", null, T(Q(1)),
            "CounterYes", "CounterNo");
        d.SayIf("CounterYes", $"{s} <= 6", Smolak,
            "\"Big talk for a king with mud halfway up his boots.\"", "CounterYes_n");
        d.Say("CounterYes_n", Narrator, "A ragged exhale hissed through the earpiece.", "CounterYes_s");
        d.Say("CounterYes_s", Smolak, "\"Have it your way. Rights for my Wehzeks. Midnight.\"", "CounterSeal");
        d.Opt("CounterSeal", null, "\"Midnight.\"", "-1 Authority",
            ceasefire + Inc(Authority, -1) + T(WehzekRights) + S(VarSmolakAnswer, "countered") + S(VarCeasefireTerms, "rights"), "Close");
        d.Say("CounterNo", Smolak,
            "\"No. You haven't won nearly enough to bargain, Your Majesty. My terms, or nothing.\"", "Answer");
        d.Opt("Refuse", null, "\"Zille isn't for sale, Mr. President. Not even for peace.\"", "+1 Authority, +1 Power Projection",
            Inc(Authority, 1) + Inc(NpWehlen, -1) + S(VarSmolakAnswer, "refused") + T(VarSmolakRefused) + $"if {s} >= 5 then {Strengthen(1)} end; ",
            "Refused");
        d.Branch("Refused", "RefusedReserves", "RefusedStarving");
        d.SayIf("RefusedReserves", $"{s} >= 6", Smolak,
            "\"Then we keep shoveling dirt over boys. I called up the reserves from the eastern provinces this morning, Your Majesty. " +
            "You'll be shaking hands with them soon enough.\"", "Close");
        d.Say("RefusedStarving", Smolak,
            "\"Then we keep digging graves for boys. Mine go to bed hungry and yours don't wake up at all. I hope the historians " +
            "go easier on you than they ever will on me.\"", "Close");
        d.Branch("Close", "CloseAgain", "Close1");
        d.SayIfDo("CloseAgain", $"{calls} >= 2", Narrator,
            "This time Smolak didn't stick around to hear my breathing. The line cut off while the receiver was still pressed " +
            "to my ear.", null, "End");
        d.SayDo("Close1", Narrator, "The line clicked dead before Laurento could even reach for the receiver.",
            null, "End");
        d.Finish();
    }

    // ------------------------------------------------------------------ Morella

    private static void RegisterSaltana()
    {
        var d = new Dlg(SaltanaConv, "ZilleWar.Saltana.");
        string budget = N(Budget);
        // At Cavette (Turn 5) Rizia and Morella carved Lespia out of the Meftiem together: Saltana prices that as a friend's deal.
        string cavette = Is(MitzScrewed);
        string cheap = $"({Is(VoteNationalization)} or {Is(ValgslandMitz)} or {cavette})";
        string dear = $"(not {cheap} and ({Is(VarLespiaMitz)} or {Is(MitzPromise)} or {Is(MitzPromiseLate)} or {Is(VoteStatusQuo)}))";
        string fair = $"(not {cheap} and not {dear})";
        string buy = T(VarMorellaAircraft) + Inc(Fighters, 1) + Talk.Weaken(1) + Inc(NpMorella, 1);

        d.Start(SaltanaConv, ResetAsked + T(VarSaltanaCalled) + Music, "Phone");
        d.Scene("Phone",
            "The blue telephone rang a little after nine. The operator announced Cavette, and then Prime Minister Saltana was on the " +
            "line, brisk as a ledger.", null, "PlaySoundEffect(\"PhoneRingPickUp\"); " + $"AddConversant(\"{Saltana}\");", "S2");
                d.Branch("S2", "S2Road", "S2Zille");
        d.SayIf("S2Road", Not(WarFlags.ZilleCityHeld), Saltana,
            "\"Your Majesty, let's skip the pleasantries. Wehzek fighters keep cutting across the Gulf of Moridia to strafe your " +
            "columns on the Zille road. Morella doesn't want them rattling over our gulf.\"", "S3");
        d.Say("S2Zille", Saltana,
            "\"Your Majesty, let's skip the pleasantries. Wehzek fighters keep cutting across the Gulf of Moridia to strafe your " +
            "positions in Zille. Morella doesn't want them rattling over our gulf.\"", "S3");
        d.Branch("S3", "S3More", "S3First");
        d.SayIf("S3More", Is("RiziaDLCSupport.Reports_Turn05_Terador_AirplaneDeal"), Saltana,
            "\"Our factories have more planes ready, the same Morellan make as the two dozen sitting at Terador. A clean squadron: " +
            "no insignia, no Morellan pilots, and not a scrap of paper anyone in Konstantium could trace.\"", "Price");
        d.Say("S3First", Saltana,
            "\"Morella builds its own aircraft, and I can sell you a squadron. Stripped of markings, no Morellan pilots, and not " +
            "a scrap of paper anyone in Konstantium could trace.\"", "Price");
        d.Branch("Price", "PriceCavette", "PriceCheap", "PriceDear", "PriceFair");
        d.SayIf("PriceCavette", $"{cavette} and not {Is(VoteNationalization)} and not {Is(ValgslandMitz)}", Saltana,
            "\"We split the Meftiem together at Cavette, so I'm quoting you a partner's rate. Three billion guilders takes the " +
            "squadron.\"", "Menu");
        d.SayIf("PriceCheap", cheap, Saltana,
            "\"Rizia backed the workers on the Meftiem when it counted, so you get a friend's rate. Three billion guilders for " +
            "the squadron.\"", "Menu");
        d.SayIf("PriceDear", dear, Saltana,
            "\"Word is you threw in with Mr. Alvarez on the Meftiem, or at least turned your back on us. Fine: then you pay Alvarez's " +
            "markup. Nine billion guilders for the squadron.\"", "Menu");
        d.Say("PriceFair", Saltana, "\"Six billion guilders for the squadron. No favors, no gouging. Ask anyone who has bought " +
                                    "from us before.\"", "Menu");

        d.Branch("Menu", Gate("Buy1"), Gate("Buy2"), Gate("Buy3"), Gate("Gulf"), "Decline");
        const string send = "\"Send the planes.\"";
        d.Opt("Buy1", $"{cheap} and {budget} >= 1", send, "-1 Budget, +1 Fighter Jet", buy + Inc(Budget, -1), "Bought");
        d.Opt("Buy2", $"{fair} and {budget} >= 2", send, "-2 Budget, +1 Fighter Jet", buy + Inc(Budget, -2), "Bought");
        d.Opt("Buy3", $"{dear} and {budget} >= 3", send, "-3 Budget, +1 Fighter Jet", buy + Inc(Budget, -3), "Bought");
        d.Say("Bought", Saltana,
            "\"They'll touch down after dark in plain grey paint, at whatever airfield your General Staff picks. If one goes down, " +
            "Morella has never heard of it. Good evening, Your Majesty, and keep your war on your side of the gulf.\"", "Hangup");
        d.Opt("Gulf", Not(Q(1)), "\"Could Morella close the gulf to Wehzek shipping instead?\"", null,
            T(Q(1)) + $"if {Not(VarSaltanaGulf)} then {Talk.Weaken(1)} end; " + T(VarSaltanaGulf), "Gulf2");
        d.Say("Gulf2", Saltana,
            "\"Seal the gulf? With what, Your Majesty, my coast guard's rowboats? No. Though between us, our coast guard can be " +
            "remarkably slow to answer a Wehzek distress call.\"", "Menu");
        d.Opt("Decline", null, "\"Rizia's pilots will manage.\"", null, null, "Decline2");
        d.Say("Decline2", Saltana, "\"Then they have my prayers, such as they are. Good evening, Your Majesty.\"", "Hangup");
        d.SayDo("Hangup", Narrator, "Saltana cut the line before I could say goodbye.", null, "End");
        d.Finish();
    }

    // ------------------------------------------------------------------ the consulate files

    private static void RegisterConsulate()
    {
        var d = new Dlg(ConsulateConv, "ZilleWar.Consulate.");
        string strait = Is(VarLespiaStrait);
        string found = T(VarRamiroFound);

        d.Start(ConsulateConv, ResetAsked, "Room");
        d.Branch("Room", "RoomL", "RoomC");
        d.SceneIf("RoomL", LucitaHere,
            "Laurento and Lucita were waiting in my study, a cardboard box set between them on my desk. The sour smell of smoke " +
            "and wet paper hit me at the door.",
            "PlaySceneMusic(Suspense);", $"AddConversant(\"{Esquibel}\"); AddConversant(\"{Lucita}\");", "F1");
        d.Scene("RoomC",
            "Laurento and General Robles Azaro were waiting in my study, a cardboard box set between them on my desk. The sour " +
            "smell of smoke and wet paper hit me at the door.", "PlaySceneMusic(Suspense);", $"AddConversant(\"{Esquibel}\"); AddConversant(\"{Carlos}\");", "F1");
        d.Staff("F1",
            "\"Pulled from the Wehzek police headquarters in Zille. They burned everything they had time for before our men arrived. " +
            "Lucky for us, they didn't finish.\"",
            "\"Our men pulled these from the Wehzek police headquarters in Zille, Your Majesty. They burned what they could before " +
            "we got there, but they missed this.\"", "F2");
        d.Staff("F2",
            "\"Smolak's own investigators tracked the Friendship Day bomb, and it never pointed to Su Omina. The components passed " +
            "through a firm in Pales, CircuitRise Systems, straight into the hands of one Héctor Ramiro.\"",
            "\"Smolak's own investigators traced the Friendship Day bomb, Your Majesty, and it did not lead to Su Omina. The parts " +
            "moved through a Palesian firm, CircuitRise Systems, and ended up with a man named Héctor Ramiro.\"", "F3");
        d.Say("F3", Esquibel,
            "\"Ramiro sits at the Lespian consulate in Zille as a 'political officer,' Your Majesty. Every clerk in the diplomatic " +
            "quarter knows what that hides, and it comes with immunity.\"", "F3b");
        d.Branch("F3b", "F3Kept", "F3Burned", "F4");
        d.SayIf("F3Kept", Eq(AnDeclaration.VarLespianNote, "kept"), Narrator,
            "Laurento tapped his breast pocket, where Alvarez's note still rested.", "F3Kept_s");
        d.Say("F3Kept_s", Esquibel,
            "\"'Practical arrangements. Discreetly.' The man had the ink dry before you even rose to speak, Your Majesty.\"", "F4");
        d.SayIf("F3Burned", Eq(AnDeclaration.VarLespianNote, "burned"), Esquibel,
            "\"You put a match to his note in Konstantium to keep Lespia's fingerprints off this war, Your Majesty. It appears " +
            "they were already all over it before the first shot.\"", "F4");
        d.Branch("F4", "F4Deal", "F4NoDeal");
        d.SayIf("F4Deal", $"{N(Count(Lever.Lespia))} > 0", Esquibel,
            "\"If these pages hold up, Prime Minister Alvarez struck the match that started this war, and now he's charging us " +
            "by the bucket to put it out.\"", "F5");
        d.Say("F4NoDeal", Esquibel,
            "\"If these pages hold up, Prime Minister Alvarez struck the match that started this war, and he's been peddling us " +
            "water buckets ever since.\"", "F5");
        d.Staff("F5",
            "\"And Smolak buried it. Catching a Lespian bought him nothing. Blaming Rizia kept Zille in his pocket.\"",
            "\"Smolak locked the file away, Your Majesty. A Lespian bomber gave him no excuse to stay. A Rizian one handed him " +
            "Zille.\"", "Choose");

        d.Branch("Choose", Gate("Who"), Gate("PublishStrait"), Gate("PublishStraitL"), Gate("PublishFree"), "Confront", "Leverage", "Bury");
        d.Opt("Who", Not(Q(1)), "\"Who else has seen these?\"", null, T(Q(1)), "Who2");
        d.Staff("Who2",
            "\"Whoever in Wraclawitz read the report and decided it belonged in the dark. Outside of them, just the three of us.\"",
            "\"Only whoever in Wraclawitz had the sense to hide them, Your Majesty. And the three of us in this room.\"", "Choose");
        // The +1 global perception is a row keyed on Zille_Publicized_LespianInvolvement (WorldModifiers): vanilla recomputes
        // perception every step. The Lespian ships leave the strait, and with them any escort fee.
        string publish = found + T(Discovered) + T(Publicized) + S(VarRamiro, "publish") + Inc(NpLespia, -3) +
                         $"{V(WorldModifiers.LespiaEscort)} = 0; ";
        const string publishText = "\"Publish the lot. Let the world see who really started this war.\"";
        string lease = Is(VarLespiaLease);
        string publishStrait = publish + F(VarLespiaStrait) + T(VarLespiaWithdrawn) + Strengthen(1);
        d.Opt("PublishStrait", $"{strait} and not {lease}", publishText, "Ends the Lespian Blockade", publishStrait, "Published");
        // the island was leased for fifty years, not for the war: Lespia keeps it, and its -1 Authority per turn
        d.Opt("PublishStraitL", $"{strait} and {lease}", publishText, "Ends the Lespian Blockade, the Caleqabiz Lease Stands", publishStrait,
            "Published");
        d.Opt("PublishFree", $"not {strait}", publishText, null, publish + T(VarLespiaWithdrawn), "Published");
        d.Staff("Published",
            "\"Smolak will say he knew all along. He did. His people will cheer him for a week, and then everyone else will know it too.\"",
            "\"Smolak will say he knew all along, Your Majesty. He did. His people will cheer him for a week, and then everyone else will know.\"", "PubAfter");
        d.Branch("PubAfter", "PubLease", "Close");
        d.SayIf("PubLease", $"{lease} and {Is(VarLespiaWithdrawn)}", Esquibel,
            "\"Alvarez will pull his ships out of the strait, Your Majesty, not his sailors out of Caleqabiz. That lease runs " +
            "fifty years, and he will cling to every day of it out of pure spite.\"", "Close");
        d.Opt("Confront", null, "\"I'll put it to Alvarez myself. On the telephone, where he can't smile at me.\"", null,
            found + T(Discovered) + S(VarRamiro, "confront"), "Confront2");
        d.Say("Confront2", Esquibel,
            "\"I will put the call through, Your Majesty. And if you don't mind, I'll lock a second set in my own safe, just in " +
            "case.\"", "Close");
        d.Opt("Leverage", null, "\"Lock it in the safe. Alvarez will want it to stay there, and he'll pay to keep it there.\"", null,
            found + T(Discovered) + S(VarRamiro, "leverage"), "Leverage2");
        d.Say("Leverage2", Esquibel,
            "\"Blackmail is such a coarse word, Your Majesty. In my trade we call it diplomacy. Usually, it is.\"", "Close");
        d.Opt("Bury", null, "\"Burn it. We need Lespia's ships more than we need the truth.\"", null, found + S(VarRamiro, "bury"), "Bury2");
        d.Say("Bury2", Esquibel,
            "\"Three people died in Smolak Square, Your Majesty. I only hope Lespia's ships are worth their lives.\"", "Close");
        d.Say("Close", Narrator, "None of us touched the box again. Long after dark, it was still on my desk.", "End");
        d.Finish();
    }
}
