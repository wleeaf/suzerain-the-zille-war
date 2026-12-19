using SuzerainModdingKit;
using SuzerainModdingKit.StoryFragments.Conversation;

namespace ZilleWar;

/// <summary>
/// Prime Minister Alvarez on the telephone. He sells two things, separately, and the King may buy either, both or neither,
/// in any order across calls:
/// - the Strait of Kreleck: the Lespian navy closes Wehlen's sea road to its Zille garrison. Priced in Aureus gas if Rizia
///   bought the field from Pales (Diplomacy_Pales_GasField_Buy, not cancelled): six units to LesPower every turn for the price
///   of two once the gas flows (SupplyWar.GasContract). Otherwise a fifty-year lease of Caleqabiz (with a token rent, or
///   none if Lespia holds a grievance or Rizian warships still block the Aureus drillship), or an escort fee paid every turn the
///   war lasts (-3 Budget; -4 with a grievance or the Aureus blockade). A broken Turn 5 MITZ promise adds a surcharge to every price, until the King
///   gives him the final vote. When the reason for a dear price goes away (the fleet recalled from Aureus, the final vote given), he
///   rings to drop it: rent on the lease, the -3 fee (SurchargeLiftDue; after the war, the AlvarezRent call). If Lespia leaves the
///   strait, the lease stands. The Ramiro file can get the strait for nothing.
/// - the Meftiem: Rizia's vote with Lespia on the MITZ board (vanilla Diplomacy_Lespia_PromiseITZSupport, or the _Late promise
///   for the final vote if the Turn 5 board has already voted). In return Lespia votes against sanctions on Rizia at the
///   Alliance, and the King picks a destroyer from the Lespian yards or Lespian naval intelligence on the Wehzek convoys.
/// Once the strait is closed it weakens the garrison every turn (SupplyWar.NewTurn). Later calls are invoices: his shipyards
/// arming Pales in the other war, a free gift, the expelled attaché and, if the consulate files were found, the confrontation
/// over Héctor Ramiro and the Zille bombing.
/// Each call opens, reads the front and closes differently: the telephone, his greeting (or his reminder that the King turned
/// him down last time), one line on the latest phase (Zille or Auremina taken, an aim missed, a quiet month), the bargains
/// "as before" on a second call, a later report from the strait, and a different goodbye and hang-up each time.
/// </summary>
internal static partial class SupplyWar
{
    /// <summary>Lespia promised to vote against sanctions on Rizia at the Alliance (paid for with Rizia's Meftiem vote).</summary>
    public const string VarLespiaAllianceVote = "ZilleWar.Lespia_AllianceVote";
    /// <summary>What Lespia gave for Rizia's Meftiem vote besides its Alliance vote: "destroyer" | "intel".</summary>
    public const string VarLespiaMitzReward = "ZilleWar.Lespia_MitzReward";
    private const string VarAlvarezPhotoSaid = "ZilleWar.Alvarez_PhotoSaid";

    /// <summary>Lua: Lespia already holds Rizia's next Meftiem vote.</summary>
    internal static readonly string LespiaHasVote =
        $"({Is(MitzPromiseLate)} or (({Is(VarLespiaMitz)} or ({Is(MitzPromise)} and not ({Is(VoteNationalization)} or {Is(VoteRenegotiation)} " +
        $"or {Is(VoteStatusQuo)}))) and {Not(MitzScrewed)}))";

    /// <summary>Lua: Alvarez still has the Meftiem bargain to offer (no promise to Lespia or Valgsland, final vote not yet held).</summary>
    internal static readonly string MitzBargainOpen = $"(not {LespiaHasVote} and {Not(ValgslandMitz)} and {TurnLua} <= 8)";

    /// <summary>Lespia holds Caleqabiz on a fifty-year lease (the price of the strait when the gas was refused).</summary>
    public const string VarLespiaLease = "ZilleWar.Lespia_CaleqabizLease";
    /// <summary>Why the strait was sold dear (a rentless lease or the -4 escort fee): "grudge" | "blockade" | "both".</summary>
    public const string VarDearFor = "ZilleWar.Lespia_DearFor";
    /// <summary>Alvarez dropped the surcharge once its reason was gone (the Aureus blockade lifted, the final Meftiem vote given).</summary>
    public const string VarSurchargeLifted = "ZilleWar.Lespia_SurchargeLifted";
    /// <summary>The post-war call in which he drops it was offered (once).</summary>
    private const string VarLiftCallOffered = "ZilleWar.Late_AlvarezRentOffered";
    /// <summary>The turn an Alvarez war-time call was last offered.</summary>
    private const string VarAlvOfferedTurn = "ZilleWar.Call_Alvarez_OfferedTurn";
    private const string AlvarezRentConv = "ZilleWar/Calls/AlvarezRent";
    private const string WehlenHelp = "RiziaDLC.Diplomacy_Lespia_WehlenHelp";
    private const string Gas25 = "RiziaDLC.Diplomacy_Lespia_GasField_25PercentDeal";

    /// <summary>
    /// The strait was sold dear (a rentless Caleqabiz lease, or the -4 escort fee while the war lasts) and what made it dear is
    /// gone: no Rizian warships at the Aureus drillship, no Meftiem grudge. Alvarez said so himself ("Call them home and we'll
    /// talk"; "until the King gives him the final vote"): he rings to drop the surcharge. Not after Lespia has left the strait.
    /// </summary>
    internal static bool SurchargeLiftDue()
    {
        if (!Variables.GetBool(AnDeclaration.VarDeclared) || Variables.GetBool(VarLespiaWithdrawn) || Variables.GetBool(VarSurchargeLifted))
        {
            return false;
        }

        bool rentFree = Variables.GetBool(VarLespiaLease) && Variables.GetInt(WorldModifiers.CaleqabizRent) == 0;
        bool fee4 = Variables.GetInt(WorldModifiers.LespiaEscort) == -4;
        return (rentFree || fee4) && !Betrayed && !Variables.GetBool(BlockDrillship);
    }

    private static void RegisterAlvarez()
    {
        SuzerainModdingKit.Variables.Register(VarLespiaLease);
        SuzerainModdingKit.Variables.Register(VarLespiaAllianceVote);
        SuzerainModdingKit.Variables.Register(VarLespiaMitzReward);
        SuzerainModdingKit.Variables.Register(VarAlvarezPhotoSaid);
        foreach (string v in new[] { VarDearFor, VarSurchargeLifted, VarLiftCallOffered, VarAlvOfferedTurn })
        {
            SuzerainModdingKit.Variables.Register(v);
        }

        ConversationRegistry.RegisterConversation(AlvarezRentConv);
        var d = new Dlg(AlvarezConv, "ZilleWar.Alvarez.");
        string calls = N(VarAlvarezCalls);
        string deal = $"({N(Count(Lever.Lespia))} > 0)";
        string noDeal = $"({N(Count(Lever.Lespia))} == 0)";
        string kept = Eq(AnDeclaration.VarLespianNote, "kept");
        string confront = $"({Eq(VarRamiro, "confront")} and {Not(VarRamiroConfronted)})";
        string leverage = Eq(VarRamiro, "leverage");
        string field = $"({Is(GasFieldBuy)} and {Not(GasFieldBuyCancelled)})";
        string voted = $"({Is(VoteNationalization)} or {Is(VoteRenegotiation)} or {Is(VoteStatusQuo)})";
        // A broken Turn 5 promise: the surcharge stays until the King gives him the final vote.
        string broke = LuaBrokeFaith;
        string screwed = Is(MitzScrewed);
        string strait = Is(VarLespiaStrait);
        string grudge = $"({broke} and {Not(MitzPromiseLate)})";
        string friendly = $"(not {grudge})";
        // Rizian warships still blocking LesPower's partner at Aureus: every price for the strait goes up, as with a grievance.
        string blockade = Is(BlockDrillship);
        string dear = $"({grudge} or {blockade})";
        string fair = $"(not {dear})";
        // why a dear price was dear, kept for the day the reason goes away
        string dearWhy = $"if {grudge} and {blockade} then {S(VarDearFor, "both")}elseif {grudge} then {S(VarDearFor, "grudge")}" +
                         $"else {S(VarDearFor, "blockade")}end; ";
        // the surcharge still charged: a lease without rent, or the dear escort fee
        string rentFree = $"({Is(VarLespiaLease)} and {N(WorldModifiers.CaleqabizRent)} == 0)";
        string fee4 = $"({N(WorldModifiers.LespiaEscort)} == -4)";
        string surcharged = $"({rentFree} or {fee4})";
        string liftDue = $"({surcharged} and {Not(VarSurchargeLifted)} and {Not(VarLespiaWithdrawn)} and not {dear})";
        string wasGrudge = $"({Eq(VarDearFor, "grudge")} or (({V(VarDearFor)} == nil or {V(VarDearFor)} == \"\") and {broke}))";
        string helped = Is(WehlenHelp);
        string mitzOpen = MitzBargainOpen;
        string budget = N(Budget);
        // Lespia's rival Valgsland takes every Lespian favour to Rizia badly.
        string dealScript = $"{V(Count(Lever.Lespia))} = 1; " + T(VarLespiaStrait) + Talk.Weaken(2) + Inc(NpLespia, 1) + Inc(NpWehlen, -1) +
                            Inc(NpValgsland, -1) + SetTurn(VarLespiaDealTurn);
        string bindMitz = $"if {voted} then {T(MitzPromiseLate)} else {T(MitzPromise)} end; " + T(VarLespiaMitz) + T(VarLespiaAllianceVote) +
                          Inc(NpLespia, 1) + Inc(NpValgsland, -1);
        string enter = $"AddConversant(\"{Alvarez}\"); AddConversant(\"{Esquibel}\");";

        // The surcharge dropped: who rang and why, then the new terms with the King's answer.
        void LiftOpeners(Dlg dl, string name, string next)
        {
            dl.Branch(name, name + "Both", name + "Vote", name + "Ships");
            dl.SayIf(name + "Both", Eq(VarDearFor, "both"), Alvarez,
                "\"Your Majesty. Your destroyers pulled off my partner's drillship at Aureus, and Rizia's Meftiem vote is with " +
                "Lespia again. I told you we'd talk once you did.\"", next);
            dl.SayIf(name + "Vote", wasGrudge, Alvarez,
                "\"Your Majesty. You've pledged Rizia's Meftiem vote to Lespia again, and for both our sakes I'll assume you mean " +
                "it this time. I promised to drop the surcharge, and my books stay clean.\"", next);
            dl.Say(name + "Ships", Alvarez,
                "\"Your Majesty. Word from Aureus is that my partner's drillship can finally get back to work, now that your destroyers " +
                "have packed up and sailed home. I promised we'd talk when they did.\"", next);
        }

        void LiftTerms(Dlg dl, string p, string exit)
        {
            dl.Branch(p, p + "LF", p + "L", p + "F");
            dl.SayIf(p + "LF", $"{rentFree} and {fee4}", Alvarez,
                "\"Consider the books adjusted. Lespia pays three billion guilders a turn in rent on Caleqabiz after all, and " +
                "my escort fee drops to nine billion.\"", p + "OkLF");
            dl.SayIf(p + "L", rentFree, Alvarez,
                "\"So Lespia pays rent on Caleqabiz after all. Three billion guilders a turn, straight to your treasury. The rate " +
                "a friend gets from day one.\"", p + "OkL");
            dl.Say(p + "F", Alvarez,
                "\"So I'm cutting my escort fee to the friend's rate. Nine billion guilders a turn instead of twelve. Enjoy the " +
                "discount.\"", p + "OkF");
            string lift = T(VarSurchargeLifted) + $"if {rentFree} then {V(WorldModifiers.CaleqabizRent)} = 1 end; " +
                          $"if {fee4} then {V(WorldModifiers.LespiaEscort)} = -3 end; ";
            const string ok = "\"My treasury will be relieved, Prime Minister.\"";
            dl.Opt(p + "OkLF", null, ok, "+2 Budget Per Turn", lift, p + "Thanks");
            dl.Opt(p + "OkL", null, ok, "+1 Budget Per Turn", lift, p + "Thanks");
            dl.Opt(p + "OkF", null, ok, "+1 Budget Per Turn While the War Lasts", lift, p + "Thanks");
            dl.Say(p + "Thanks", Alvarez,
                "\"Save the thanks, Your Majesty. It's just business: good clients get the good rates, simple as that.\"", exit);
        }

        // He reads the front like a market report: one line on the latest phase, then on to business.
        void Front(string name, string exit)
        {
            var branches = new List<string> { name + "Held", name + "Extra", name + "ZilleR", name + "Zille", name + "Aur" };
            string won = CallKind("won");
            d.SayIf(name + "Held", Is(VarCallHeld), Alvarez,
                "\"Awfully quiet month at the front, I hear. Too much calm makes my admirals twitchy. They start asking what exactly " +
                "they're being paid to sit out there for.\"", exit);
            d.SayIf(name + "Extra", $"{won} and {Is(VarCallExtra)}", Alvarez,
                "\"Quite a haul: more cities in one push than your own generals asked for. My admirals have a sweepstake running " +
                "on the day Smolak begs for terms, and I've got money on next month.\"", exit);
            d.SayIf(name + "ZilleR", $"{won} and {Eq(VarCallLastAim, "Harbor")} and {Not(VarRamiroFound)}",
                Alvarez, "\"Congratulations on Zille, by the way. I trust your men were polite to my consulate there. Foreign " +
                         "service types bruise so easily.\"", exit);
            d.SayIf(name + "Zille", $"{won} and {Eq(VarCallLastAim, "Harbor")}", Alvarez,
                "\"Congratulations on Zille, Your Majesty. Fine harbor. Always thought it was a crime leaving it to the Wehzeks.\"", exit);
            d.SayIf(name + "Aur", $"{won} and {Eq(VarCallLastAim, "Wall")}", Alvarez,
                "\"Auremina, eh? Gold country. You'll forgive a Lespian if his ears perk up at the sound of bullion. Gold never " +
                "stays a local affair for long.\"", exit);
            // one port of the two: a gain, and he prices it as one
            foreach ((string got, string other) in new[] { ("Nanta", "Isor"), ("Isor", "Nanta") })
            {
                branches.Add(name + "Part" + got);
                d.SayIf(name + "Part" + got, $"{CallKind("partial")} and {Eq(VarCallGain, got)}", Alvarez,
                    $"\"You took {got}, I hear, and left {other} untouched. Half a coast is no good when Smolak's convoys only " +
                    $"ever needed the other half.\"", exit);
            }

            // the aim missed, another city taken instead
            foreach (string c in CallPlaces)
            {
                branches.Add(name + "Other" + c.Replace(" ", ""));
                d.SayIf(name + "Other" + c.Replace(" ", ""), $"{CallKind("other")} and {Eq(VarCallGain, c)}", Alvarez, IsZilleCity(c)
                    ? $"\"So you took {c} instead. Not where your generals pointed their pins, no, but Lespia never minds a detour " +
                      $"that pays.\""
                    : $"\"I hear you got {c} back. Not the target your generals had circled, maybe, but getting your own house " +
                      $"in order first makes sense to me.\"", exit);
            }

            // a city lost: with the aim taken, with other gains, or with nothing to show for it
            foreach (string c in CallPlaces)
            {
                string id = c.Replace(" ", "");
                string where = IsZilleCity(c) ? c : $"{c}, on your own soil";
                branches.Add(name + "WonLoss" + id);
                d.SayIf(name + "WonLoss" + id, $"{CallKind("wonLoss")} and {Eq(VarCallLoss, c)}", Alvarez,
                    $"\"You got the prize you wanted, and paid for it by losing {where}. My brokers in Perla get seasick on a seesaw, " +
                    $"Your Majesty.\"", exit);
                branches.Add(name + "Mixed" + id);
                d.SayIf(name + "Mixed" + id, $"{CallKind("mixed")} and {Eq(VarCallLoss, c)}", Alvarez,
                    $"\"You grab ground in one corner and lose {where}. Perla's markets hate a seesaw, Your Majesty, and charge " +
                    $"extra for nausea.\"", exit);
                branches.Add(name + "Lost" + id);
                d.SayIf(name + "Lost" + id, $"{CallKind("lost")} and {Eq(VarCallLoss, c)}", Alvarez,
                    $"\"Word is Smolak marched back into {where}. Perla's markets sour on a stalemate, Your Majesty, and panic " +
                    $"at a retreat.\"", exit);
            }

            branches.AddRange(new[] { name + "MissedW", name + "MissedP", name + "Missed", exit });
            string missedNothing = CallKind("missed");
            d.SayIf(name + "MissedW", $"{missedNothing} and {Eq(VarCallLastAim, "Wall")}", Alvarez,
                "\"Those hills held, I hear. Stubborn things, hills. That's why nobody ever built a navy to fight in them.\"", exit);
            d.SayIf(name + "MissedP", $"{missedNothing} and {Eq(VarCallLastAim, "Ports")}", Alvarez,
                "\"So the ports didn't budge. Harbors are my business, Your Majesty, and take my word for it: they're far easier " +
                "to blockade than to storm.\"", exit);
            d.SayIf(name + "Missed", missedNothing, Alvarez,
                "\"Rough go at those river crossings, from what I hear. A shame. Perla's markets hate a stalemate, Your Majesty, " +
                "and so do I. Bogged-down wars are murder on the margins.\"", exit);
            d.Branch(name, branches.ToArray());
        }

        // The war since his last call (SupplyWar.PrepareCallState).
        // a phase that took nothing (he has read the casualty lists); one that gained a city and lost none; a held month
        string missed = CallKind("missed", "lost");
        string gained = CallKind("won", "partial", "other");
        string held = Is(VarCallHeld);
        string invoices = N(VarAlvInvoices);

        d.Start(AlvarezConv, ResetAsked + Inc(VarAlvarezCalls, 1) + Music + "PlaySoundEffect(\"PhoneRingPickUp\"); ", "Phone");
        d.Branch("Phone", "PhoneOut", "PhoneAgainToday", "PhoneFirst", "PhoneMissed", "PhoneLater3", "PhoneLater");
        // the consulate files were published earlier this step, after this call was arranged: he rings off cold
        d.SayIfDo("PhoneOut", Is(VarLespiaWithdrawn), Narrator,
            "Laurento set the blue telephone on my desk with both hands, his mouth tight.", enter, "PhoneOut_s");
        d.Say("PhoneOut_s", Esquibel,
            "\"Prime Minister Alvarez, Your Majesty. He knows about the files. He skipped asking after your health.\"", "Out1");
        // the vanilla Turn 4 call (c314) the same day
        d.SayIfDo("PhoneAgainToday", $"{calls} == 1 and {TurnLua} == 4 and ({helped} or {Is(Gas25)})", Narrator,
            "I had barely cleared my desk before Laurento returned with the blue telephone.", enter, "PhoneAgainToday_s");
        d.Say("PhoneAgainToday_s", Esquibel,
            "\"Prime Minister Alvarez again, Your Majesty. Twice today. This time he says it's ships.\"", "Open");
        d.SayIfDo("PhoneFirst", $"{calls} == 1", Narrator,
            "Laurento was waiting in my study, one hand resting on the blue telephone.", enter, "PhoneFirst_s");
        d.Say("PhoneFirst_s", Esquibel,
            "\"Prime Minister Alvarez, Your Majesty. He wants you to know he's been very patient.\"", "Open");
        d.SayIfDo("PhoneMissed", missed, Narrator,
            "Laurento set the blue telephone by my elbow with a grimace.", enter, "PhoneMissed_s");
        d.Say("PhoneMissed_s", Esquibel,
            "\"Prime Minister Alvarez, Your Majesty. He asked after your health, which tells me he's already read the casualty " +
            "lists.\"", "Open");
        d.SayIfDo("PhoneLater3", $"{calls} >= 3", Narrator,
            "The blue telephone was shrilling in Laurento's arms before he even cleared the doorway.", enter, "PhoneLater3_s");
        d.Say("PhoneLater3_s", Esquibel,
            "\"Perla again, Your Majesty. I don't even bother asking the operator for a name anymore.\"", "Open");
        d.SayDo("PhoneLater", Narrator,
            "Laurento held the blue telephone at arm's length and lowered it onto my blotter like a live crab.", enter, "PhoneLater_s");
        d.Say("PhoneLater_s", Esquibel,
            "\"Prime Minister Alvarez again, Your Majesty. He's in a wonderfully good mood, which means we're about to hate ours.\"",
            "Open");

        d.Branch("Open", "ConfrontOpen", "LiftOpen", "GrievanceOpen", "GrievanceOpenB", "InvExpelled", "HelloHelp25", "HelloHelp",
            "HelloNoHelp", "HelloKept", "HelloBurned", "HelloRefused", "HelloAgain3", "HelloAgain", "InvOpen1",
            "InvOpen2", "InvOpenCold");
        // the vanilla Turn 4 call (c314): Lespia's help with Wehlen, bought with a quarter of Aureus or the Meftiem, was its voice
        // in Konstantium (AnDeclaration's AlvarezBacks). Ships are another purchase.
        d.SayIf("HelloHelp25", $"{calls} == 1 and {noDeal} and {helped} and {Is(Gas25)}", Alvarez,
            "\"Your Majesty. You bought a quarter of Aureus off me, and my backing on Wehlen came with it. You heard me in Konstantium. " +
            "Help comes in tiers.\"", "FrontA");
        d.SayIf("HelloHelp", $"{calls} == 1 and {noDeal} and {helped}", Alvarez,
            "\"Your Majesty. You asked for Lespia's help against Wehlen, and you heard me deliver in Konstantium. Help comes in " +
            "tiers, though, and warships sit a shelf higher.\"", "FrontA");
        d.SayIf("HelloNoHelp", $"{calls} == 1 and {noDeal} and {Is(Gas25)} and not {helped} and not {broke}", Alvarez,
            "\"Your Majesty. When we settled Aureus, you told me Rizia needed no hand with Wehlen. Yet Smolak's convoys are still " +
            "cruising across the strait. Still sure about that?\"", "FrontA");
        d.DoIf("LiftOpen", liftDue, null, "LiftHello");
        LiftOpeners(d, "LiftHello", "Lift");
        LiftTerms(d, "Lift", "FrontI");
        d.SayIf("HelloKept", $"{calls} == 1 and {noDeal} and {kept}", Alvarez,
            "\"Your Majesty. I do hope that little note of mine didn't get mislaid in all the uproar at Konstantium. Now that " +
            "was a lively afternoon.\"", "FrontA");
        d.SayIf("HelloBurned", $"{calls} == 1 and {noDeal} and {Eq(AnDeclaration.VarLespianNote, "burned")}", Alvarez,
            "\"Your Majesty. Word reached me that my note went up in smoke in Konstantium. Ah, water under the bridge. I'm a patient " +
            "man, and Lespia always puts business ahead of pride.\"", "FrontA");
        d.SayIf("HelloAgain", noDeal, Alvarez,
            "\"Your Majesty. Couldn't help noticing Smolak's supply ships are still running the strait unbothered. Figured it " +
            "might be time we chatted again.\"", "FrontA");
        d.SayIfDo("HelloRefused", $"{noDeal} and {Is(VarAlvRefusedStrait)}", Alvarez,
            "\"Your Majesty. Last time we spoke, you stood tall on Rizian pride. I've been leafing through your newspapers since, " +
            "and I couldn't help wondering if you're still stocked up on the stuff.\"", F(VarAlvRefusedStrait), "FrontA");
        d.SayIf("HelloAgain3", $"{noDeal} and {calls} >= 3", Alvarez,
            "\"Your Majesty. Night after night, another Wehzek convoy slips across Kreleck, and every morning my desk tells me " +
            "which dock they unloaded at. Care to give this talk one more spin?\"", "FrontA");
        // ---- Rizia broke faith at the Meftiem since his last call: he says so first, and says what it will cost.
        string grievanceNew = $"({grudge} and {Not(VarAlvGrievanceSaid)})";
        string said = T(VarAlvGrievanceSaid) + T(Q(11));
        d.SayIfDo("GrievanceOpen", $"{grievanceNew} and {screwed}", Alvarez,
            "\"Your Majesty. I just finished reading the Cavette communique. You and Prime Minister Saltana divided up the Meftiem " +
            "like a pair of sharks over a whale, and somehow Lespia didn't even get a scrap.\"", said, "Grievance2");
        d.SayIfDo("GrievanceOpenB", grievanceNew, Alvarez,
            "\"Your Majesty. Last time the Meftiem came up, I had a king's word in my pocket. Then the board called the vote, " +
            "and there was your hand shooting right up alongside the Malenyevists'.\"", said, "Grievance2");
        d.Say("Grievance2", Alvarez,
            "\"Don't get me wrong, I never sulk. I simply adjust the ledger. Lespia runs on cold arithmetic, Your Majesty, and " +
            "slights go down in ink.\"", "GrievanceCost");
        d.Branch("GrievanceCost", "GrievanceStrait", "GrievanceFuel", "GrievanceFueled");
        d.SayIf("GrievanceStrait", strait, Alvarez,
            "\"My ships stay in the Strait of Kreleck. You paid for them, and Lespia honors ink on paper. How closely my captains " +
            "squint at a Wehzek manifest, though, was never written into the fine print.\"", "GrievanceReply");
        d.SayIfDo("GrievanceFuel", Not(VarLespiaFuel), Alvarez,
            "\"And since you and I don't have a contract tying my hands, Perla is open to anyone with a dock fee. Wehzek tankers " +
            "drop anchor there all the time, Your Majesty. They pay in hard cash, and starting today, my harbor masters are done " +
            "asking where they're headed.\"",
            Strengthen(1) + T(VarLespiaFuel), "GrievanceReply");
        d.Say("GrievanceFueled", Alvarez,
            "\"You already know Perla sells bunker fuel to anyone waving cash. For a minute there, I was actually mulling over " +
            "an exception for Wehzek tankers. Funny how fast a man can change his mind.\"", "GrievanceReply");
        d.Do("GrievanceReply", null, "GrR1", Gate("GrR2"), "GrR3", Gate("GrR4"));
        d.Opt("GrR1", null, "\"Rizia voted for Rizia. You'd have done the same in my place.\"", null, null, "GrR1a");
        d.Say("GrR1a", Alvarez, "\"Damn right I would have. Which is why I keep a ledger.\"", "FrontA");
        d.Opt("GrR2", screwed, "\"Lespia took enough out of the Meftiem for thirty years. Somebody had to say so.\"", null, null, "GrR2a");
        d.Say("GrR2a", Alvarez,
            "\"Saltana made the speech, Hegel clapped his hands raw, and you stepped up with the knife. Just keep those cozy new " +
            "allies in mind next time a cable lands from Valgsland.\"", "FrontA");
        d.Opt("GrR3", null, "\"Is that a threat, Prime Minister?\"", null, null, "GrR3a");
        d.Say("GrR3a", Alvarez, "\"Threats are for thugs, Your Majesty. I'm just walking you through the invoice.\"", "FrontA");
        d.Opt("GrR4", strait, "\"Our contract stands. Keep your ships where they are, and your captains awake.\"", null, null, "GrR4a");
        d.Say("GrR4a", Alvarez,
            "\"Keeping hulls on station is easy, Your Majesty. Keeping captains sharp-eyed is another story. Even I can't buy " +
            "that twice.\"",
            "FrontA");

        // The files were burned: the King has a name and nothing to show for it.
        void Named(string name, string exit)
        {
            d.Say(name, Narrator, "The line went quiet for a moment.", name + "2");
            d.Say(name + "2", Alvarez,
                "\"Do you, now? Then I'm sure you have some paper to wave at me. No? Then it's a rumor, Your Majesty, and Perla " +
                "doesn't pay for rumors.\"", name + "3");
            d.Say(name + "3", Narrator, "Laurento glanced at the cold grate where the consulate files had burned.", exit);
        }

        Front("FrontA", "Jab");
        Front("FrontI", "InvFile");

        // His jabs about Aureus are made once, not on every call.
        d.Branch("Jab", "JabBlockade", "JabField", "Table");
        // (while the strait is still for sale, the blockade comes up in his price instead)
        d.SayIfDo("JabBlockade", $"{Is(BlockDrillship)} and {Not(VarAlvJabbed)} and {Is(VarLespiaStrait)}", Alvarez,
            "\"Got to admit, though, it gives me a chuckle. Your warships are still prowling around my partner's drillship at " +
            "Aureus, yet here you are wanting mine parked in Kreleck.\"", T(VarAlvJabbed), "Table");
        d.SayIfDo("JabField", $"{field} and {Not(VarAlvJabbed)}", Alvarez,
            "\"No sore feelings over Aureus, by the way. You beat LesPower's bid fair and square. Well, square enough, anyway.\"", T(VarAlvJabbed), "Table");

        // ---- what he has to sell today
        d.Branch("Table", "TableBothAgain", "TableBoth", "TableHegel", "TableFriend", "TableStraitAgain", "TableStrait");
        d.SayIf("TableBothAgain", $"{mitzOpen} and {calls} >= 2", Alvarez,
            "\"Same two items on the counter as last time, Your Majesty: the strait and the Meftiem. My price tags haven't budged, " +
            "even if your war has.\"", "Hub");
        d.SayIf("TableBoth", mitzOpen, Alvarez,
            "\"Two items on the table today, Your Majesty: the Strait of Kreleck and the Meftiem. Buy one, buy both, walk away " +
            "empty. I don't do package deals.\"", "Hub");
        d.SayIf("TableHegel", Is(ValgslandMitz), Alvarez,
            "\"I would've loved to put the Meftiem on the table too, except word is Chancellor Hegel already pocketed your vote. " +
            "Shame. Leaves us with ships.\"", "Hub");
        d.SayIf("TableFriend", LespiaHasVote, Alvarez,
            "\"Since Rizia is already backing Lespia at the Meftiem, we can skip the haggling there. Friends stay in my head, " +
            "Your Majesty. It's only the people who cross me that go in the book.\"", "Hub");
        d.SayIf("TableStraitAgain", $"{calls} >= 2", Alvarez, "\"Ships again, then. Always been my favorite topic, and lately " +
                                                              "yours.\"", "Hub");
        d.Say("TableStrait", Alvarez, "\"Right, then. Let's talk ships.\"", "Hub");

        d.Branch("Hub", Gate("AskStrait"), Gate("AskMitz"), Gate("Why"), Gate("FileHub"), Gate("NamedHub"), Gate("Bye"), "ByeLater");
        // The consulate files, kept as leverage or burned, can be raised in any call, not only while the strait is for sale.
        string fileOpen = $"({leverage} and {Not(VarRamiroConfronted)})";
        string namedOpen = $"({Eq(VarRamiro, "bury")} and {Not(VarRamiroNamed)})";
        const string fileText = "\"Before we go any further, Prime Minister. Héctor Ramiro.\"";
        const string namedText = "\"Héctor Ramiro, Prime Minister. I know what your man did in Zille.\"";
        d.Opt("FileHub", fileOpen, fileText, null, null, "C1a");
        d.Opt("NamedHub", namedOpen, namedText, null, T(VarRamiroNamed), "NamedH");
        Named("NamedH", "Hub");
        d.Opt("AskStrait", $"{noDeal} and {Not(Q(1))}", "\"Tell me about the strait.\"", null, T(Q(1)), "Strait");
        d.Opt("AskMitz", $"{mitzOpen} and {Not(Q(2))}", "\"What does Lespia want at the Meftiem?\"", null, T(Q(2)), "Mitz");
        d.Opt("Why", $"{noDeal} and {Not(VarAlvAskedWhy)}", "\"Why would Lespia help Rizia at all?\"", null, T(VarAlvAskedWhy), "Why2");
        d.Say("Why2", Alvarez,
            "\"Because President Smolak has jumped on the radio three times this year to call me an Arcasian puppet. Take Zille " +
            "away from him, and he'll have less wind left for speeches about Lespia.\"", "Why3");
        d.Say("Why3", Alvarez,
            "\"And because it puts you in my debt. Pure honesty, Your Majesty. My lying days are well behind me.\"", "Hub");
        d.Opt("Bye", $"{calls} == 1", "\"That will be all, Prime Minister.\"", null, null, "ByeBranch");
        d.Opt("ByeLater", $"{calls} ~= 1", "\"Good day, Prime Minister.\"", null, null, "ByeBranch");
        d.Branch("ByeBranch", "ByeSpurned", "ByeWarn", "ByeNoDealAgain", "ByeNoDeal", "ByeDealAgain", "ByeDeal");
        // He takes "no" twice. The second time he turns to the other customer.
        string refusedAll = $"({noDeal} and not {LespiaHasVote} and {Is(Q(10))})";
        d.SayIfDo("ByeSpurned", $"{refusedAll} and {Is(VarAlvWarned)} and {Not(VarLespiaFuel)}", Alvarez,
            "\"Well, you force my hand, and a businessman has to move inventory. Come Monday, Perla tops off any ship that pays " +
            "cash up front, Your Majesty. And those Wehzek captains never show up short.\"", Strengthen(1) + T(VarLespiaFuel), "Hangup");
        d.SayIfDo("ByeWarn", $"{refusedAll} and {Not(VarAlvWarned)} and {Not(VarLespiaFuel)}", Alvarez,
            "\"Suit yourself. Just a friendly heads-up, though: Wehzek tanker captains keep knocking on my harbor masters' doors " +
            "in Perla looking for fuel. Up to now, they've been turned away. Up to now.\"", T(VarAlvWarned), "Hangup");
        d.SayIf("ByeNoDealAgain", $"{noDeal} and {calls} >= 2", Alvarez,
            "\"I'll leave the terms right on my blotter, Your Majesty, next to the Wehzek shipping logs. Funny how both stacks " +
            "keep growing.\"", "Hangup");
        d.SayIf("ByeDealAgain", $"{deal} and {invoices} >= 2", Alvarez,
            "\"Till next month, Your Majesty. You'll be hearing from my accountants, and lucky you, from me as well.\"", "Hangup");
        d.SayIf("ByeNoDeal", noDeal, Alvarez,
            "\"Fair enough. That strait's going nowhere, Your Majesty. Trouble is, neither are Smolak's convoys.\"", "Hangup");
        d.Say("ByeDeal", Alvarez,
            "\"Always a treat doing business with you, Your Majesty. Next time Mr. Smolak gets on the wireless, send him my best.\"", "Hangup");

        // ================================================================ (a) the Strait of Kreleck
        d.Say("Strait", Alvarez,
            "\"My navy can cork the Strait of Kreleck tight. Every Wehzek convoy gets boarded, inspected down to the last crate, " +
            "and parked in port until the paperwork clears. And nobody drags out paperwork like Lespia.\"", "PriceLine");

        // With the Aureus field bought from Pales, Lespia wants its gas: -6 Energy for +2 Budget every turn, from the turn the gas
        // flows (Policy_Economy_AureusField_Extractions, set at the Turn 6 deal signing). Without it, Caleqabiz or money.
        string flowing = Is(Extractions);
        string pending = $"({field} and not {flowing} and {TurnLua} <= 6)";
        string now = $"({field} and {flowing})";
        d.Branch("PriceLine", "PriceGasNow", "PriceGasLater", "PriceHarbor");
        d.SayIf("PriceGasNow", now, Alvarez,
            "\"Now, what it costs. You snatched the Aureus field right out from under LesPower's nose, and now the taps are open. " +
            "Lespia wants a cut.\"",
            "GasNow2");
        d.Say("GasNow2", Alvarez,
            "\"A steady cut every turn, billed at three Liras per thousand cubic meters. Friendly rate, Your Majesty, locked in " +
            "for as long as you wear that crown.\"", "GrudgeGas");
        d.SayIf("PriceGasLater", pending, Alvarez,
            "\"Now, the bill. Your Aureus pipeline isn't hooked up yet; I employ engineers too. So my navy closes the strait today, " +
            "on your tab.\"", "GasLater2");
        d.Say("GasLater2", Alvarez,
            "\"The minute that gas starts pumping, LesPower takes its cut every turn at three Liras per thousand cubic meters. " +
            "That's how serious nations settle a bill.\"", "GrudgeGas");
        d.Branch("GrudgeGas", "GrudgeGasSay", "BlockadeGasSay", "EsqGas");
        d.SayIf("GrudgeGasSay", grudge, Alvarez,
            "\"Oh, one small wrinkle. After the stunt Rizia pulled on us at the Meftiem, I'll need a little sweetener up front. " +
            "Six billion guilders, cash. Think of it as an apology fee.\"", "EsqGas");
        d.SayIf("BlockadeGasSay", $"{blockade} and not {grudge}", Alvarez,
            "\"Oh, and while your warships are still parked on top of my partner's drillship at Aureus, there's a down payment. " +
            "Six billion guilders in cash. My partners like to call it damages.\"", "EsqGas");
        d.Say("EsqGas", Narrator, "Laurento clapped his palm over the mouthpiece, his face drawn.", "EsqGas_s");
        d.Say("EsqGas_s", Esquibel,
            "\"Three Liras when the market pays ten. Most of the field, every quarter, forever. That's not a price, Your Majesty. " +
            "It's tribute.\"", "EsqGas2");
        d.Say("EsqGas2", Esquibel, "\"Still, he can seal that strait, and no one else can.\"", "MenuGas");

        d.Branch("MenuGas", Gate("Free"), Gate("GasNow"), Gate("GasNowG"), Gate("GasLater"), Gate("GasLaterG"), "RefuseGas");

        // No gas? Then land: a fifty-year lease of Caleqabiz, with a token rent paid to Rizia.
        d.Opt("RefuseGas", null, "\"No gas. Not at that price.\"", null, null, "Lease1");
        d.Say("Lease1", Alvarez,
            "\"Touchy about your gas? Fine, let's talk real estate. Fifty years on Caleqabiz, signed and sealed: our pier, our " +
            "depot, and the Lespian flag snapping over the harbor.\"", "Lease2");
        // the grudge or the blockade raised the gas price; refusing the gas does not escape it: no rent, as on the harbor path
        d.Branch("Lease2", "Lease2Grudge", "Lease2Blockade", "Lease2Fair");
        d.SayIf("Lease2Grudge", grudge, Alvarez,
            "\"And after the cold shoulder you gave us at the Meftiem, don't hold your breath for rent. Consider the island the " +
            "price of bruised feelings.\"", "EsqLease");
        d.SayIf("Lease2Blockade", $"{blockade} and not {grudge}", Alvarez,
            "\"And while your warships crowd my partner's drillship at Aureus, expect no rent. Pull them back, then we'll talk.\"", "EsqLease");
        d.Say("Lease2Fair", Alvarez,
            "\"And because my mother raised a gentleman, we'll even pay rent. Three billion guilders a turn, right on the dot. " +
            "You'll barely even miss the place.\"", "EsqLease");
        d.Say("EsqLease", Narrator, "Laurento covered the mouthpiece, looking straight at me.", "EsqLease_s");
        d.Say("EsqLease_s", Esquibel,
            "\"Fifty years, Your Majesty. Your father signed twenty-five on Zille, and we're bleeding in a war to claw it back.\"",
            "MenuLease");
        d.Branch("MenuLease", Gate("Free"), Gate("Lease"), Gate("LeaseG"), "RefuseLease");
        string leaseDeal = dealScript + Talk.Weaken(1) + T(VarLespiaCaleqabiz) + T(VarLespiaLease) + Inc(Authority, -2);
        d.Opt("Lease", fair, "\"Fifty years. Draw up the lease.\"", "-2 Authority, -1 Authority Per Turn, +1 Budget Per Turn, Caleqabiz Leased to Lespia for 50 Years",
            leaseDeal + $"{V(WorldModifiers.CaleqabizRent)} = 1; ", "DealLease");
        d.Opt("LeaseG", dear, "\"Fifty years. Draw up the lease.\"", "-2 Authority, -1 Authority Per Turn, Caleqabiz Leased to Lespia for 50 Years Without Rent",
            leaseDeal + dearWhy, "DealLease");
        d.Say("DealLease", Alvarez,
            "\"Marvelous. My lawyers have kept that draft warm since Konstantium. You'll have Lespian hulls in the strait by Sunday.\"", "Hub");
        d.Opt("RefuseLease", null, "\"No. Not the island, and not the gas.\"", null, T(VarAlvRefusedStrait) + T(Q(10)) + Inc(VarAlvRefusals, 1), "NoDeal");
        const string gasNowText = "\"Fine. Six for two. Give LesPower the gas.\"";
        const string gasLaterText = "\"Shut the strait now. The day that pipeline opens, LesPower gets its gas.\"";
        string gasDeal = dealScript + Talk.Weaken(1) + T(VarLespiaGasDeal);
        d.Opt("GasNow", $"{now} and {fair}", gasNowText, "-6 Energy Per Turn, +2 Budget Per Turn", gasDeal, "DealGas");
        d.Opt("GasNowG", $"{now} and {dear} and {budget} >= 2", gasNowText, "-2 Budget, -6 Energy Per Turn, +2 Budget Per Turn",
            gasDeal + Inc(Budget, -2), "DealGas");
        d.Opt("GasLater", $"{pending} and {fair}", gasLaterText, "-6 Energy Per Turn, +2 Budget Per Turn Once the Aureus Gas Flows",
            gasDeal, "DealGas");
        d.Opt("GasLaterG", $"{pending} and {dear} and {budget} >= 2", gasLaterText,
            "-2 Budget, -6 Energy Per Turn, +2 Budget Per Turn Once the Aureus Gas Flows", gasDeal + Inc(Budget, -2), "DealGas");
        d.Say("DealGas", Alvarez,
            "\"See? Hardly stung at all, did it? My admirals will have that strait locked down by Sunday.\"", "DealGas2");
        d.Say("DealGas2", Alvarez,
            "\"Send my warmest regards to your treasury. They're about to become our favorite regular.\"", "Hub");

        d.SayIf("PriceHarbor", $"not {pending} and not {now}", Alvarez,
            "\"Now for the bill, and I'll keep it dead simple. My admirals love a deep harbor, and Caleqabiz happens to have a " +
            "beauty.\"", "Harbor2");
        d.Say("Harbor2", Alvarez,
            "\"One pier, a fuel depot, a few hundred sailors. Fifty years, inked and stamped. Naturally the island stays yours; " +
            "we're only asking to be tenants.\"", "Harbor3");
        d.Say("Harbor3", Alvarez, "\"No need to explain tenants to you, of course. You've had plenty in Zille.\"", "GrudgeHarbor");
        d.Branch("GrudgeHarbor", "GrudgeHarborSay", "BlockadeHarborSay", "EsqHarbor");
        d.SayIf("GrudgeHarborSay", grudge, Alvarez,
            "\"One snag, though: the Meftiem. After the hand you dealt Lespia there, whatever we shake on today won't come at " +
            "the friends-and-family rate.\"", "EsqHarbor");
        d.SayIf("BlockadeHarborSay", $"{blockade} and not {grudge}", Alvarez,
            "\"Oh, and one small hitch. Your ships are still boxing in my partner's drillship at Aureus. Expecting Lespia to seal " +
            "your strait while you choke our friends? That runs a surcharge.\"", "EsqHarbor");
        d.Say("EsqHarbor", Narrator, "Laurento muffled the mouthpiece against his sleeve.", "EsqHarbor_s");
        d.Say("EsqHarbor_s", Esquibel,
            "\"Fifty years, Your Majesty. Zille was only twenty-five. He'll settle for cash instead, paid every month this war " +
            "drags on.\"", "MenuHarbor");

        d.Branch("MenuHarbor", Gate("Free"), Gate("Harbor"), Gate("HarborG"), Gate("Money3"), Gate("Money4"), "Refuse");
        const string harborText = "\"Caleqabiz for fifty years, then. Draft the lease.\"";
        string harborDeal = dealScript + Inc(Authority, -2) + T(VarLespiaCaleqabiz) + T(VarLespiaLease);
        d.Opt("Harbor", fair, harborText, "-2 Authority, -1 Authority Per Turn, +1 Budget Per Turn, Caleqabiz Leased to Lespia for 50 Years",
            harborDeal + $"{V(WorldModifiers.CaleqabizRent)} = 1; ", "Deal2");
        d.Opt("HarborG", dear, harborText, "-2 Authority, -1 Authority Per Turn, Caleqabiz Leased to Lespia for 50 Years Without Rent", harborDeal + dearWhy, "Deal2");
        const string money = "\"Keep your hands off Caleqabiz. I'll pay for your fleet.\"";
        string paid = dealScript + T(VarLespiaPaid);
        d.Opt("Money3", fair, money, "-3 Budget Per Turn While the War Lasts", paid + $"{V(WorldModifiers.LespiaEscort)} = -3; ", "Money");
        d.Opt("Money4", dear, money, "-4 Budget Per Turn While the War Lasts", paid + $"{V(WorldModifiers.LespiaEscort)} = -4; " + dearWhy, "Money");
        d.Say("Money", Alvarez,
            "\"Hard cash. Refreshingly direct, Your Majesty. Warships run expensive, and Lespian admirals cost even more.\"", "Money2b");
        d.Say("Money2b", Alvarez,
            "\"Just don't miss a payment. Neither of us enjoys those chilly little follow-up calls.\"", "Deal2");
        d.Say("Deal2", Alvarez,
            "\"Settled, then. The hour the paperwork clears, my admirals weigh anchor.\"", "Hub");

        // the Ramiro file, kept as leverage, buys the strait for nothing
        d.Opt("Free", $"{leverage} and {Not(VarRamiroConfronted)}",
            "\"I think you'll close the strait for nothing, Prime Minister. Ask me about Héctor Ramiro.\"", null, null, "Free2");
        d.Say("Free2", Narrator, "Dead silence answered me, long enough that I could hear the wire hum.", "Free3");
        d.Say("Free3", Alvarez,
            "\"Well now. Looks like your soldiers in Zille have taken to rifling through other people's mail. Terribly modern " +
            "of them.\"", "Free4");
        d.Say("Free4", Alvarez,
            "\"Fine. Call it a neighborly favor. And Mr. Ramiro's name never crosses either of our lips again, on this wire or " +
            "any other.\"", "FreeDeal");
        d.Do("FreeDeal", dealScript + Inc(NpLespia, -2) + T(VarRamiroConfronted) + S(VarRamiroOutcome, "free"), "Deal2");

        d.Opt("Refuse", null, "\"No. Not at that price.\"", null, T(VarAlvRefusedStrait) + T(Q(10)) + Inc(VarAlvRefusals, 1), "NoDeal");
        d.Branch("NoDeal", "NoDealAgain", "NoDeal1");
        d.SayIf("NoDealAgain", $"{N(VarAlvRefusals)} >= 2", Alvarez,
            "\"Still no? Say what you like, Your Majesty, you're stubborn. Shame Smolak's convoys are too.\"", "Hub");
        d.Say("NoDeal1", Alvarez,
            "\"Hah. Pride. Used to have some myself, before I got a navy. My offer stays on the table, Your Majesty. For now.\"", "Hub");

        // ================================================================ (b) the Meftiem
        d.Branch("Mitz", "MitzSaid", "MitzScrewed", "MitzBetrayed", "MitzAgain", "MitzLate", "MitzAsk");
        d.SayIf("MitzSaid", $"{grudge} and {Is(Q(11))}", Alvarez,
            "\"No mystery where we stand on the Meftiem now. Still, there's a final vote ahead, and I forgive easily when the " +
            "numbers add up. Pledge me that vote, and this time don't walk it back.\"", "MitzOffer");
        d.SayIf("MitzScrewed", $"{grudge} and {screwed}", Alvarez,
            "\"You left Lespia holding an empty bag at Cavette. I haven't forgotten, and I've no plans to start now.\"", "MitzBetrayed2");
        d.SayIf("MitzAgain", Is(VarAlvRefusedMitz), Alvarez,
            "\"Last time you told me Rizia's vote wasn't on the market. I'm back with the exact same price, because wars have " +
            "a funny way of softening high principles. Ready to see how soft yours got?\"", "MitzOffer");
        d.SayIf("MitzBetrayed", grudge, Alvarez,
            "\"You looked me in the eye at the Meftiem, and then you voted with the Malenyevists. I haven't forgotten.\"", "MitzBetrayed2");
        d.Say("MitzBetrayed2", Alvarez,
            "\"Still, there's one final vote left, and I can be downright charitable when it pays. Give me your word on that one, " +
            "Your Majesty. This time, I'll collect.\"", "MitzOffer");
        d.SayIf("MitzLate", voted, Alvarez,
            "\"What's done at the board is done. There's a final vote coming, and Saltana and Hegel are already counting noses. " +
            "Put Rizia's vote in Lespia's column. Hegel has never opened his wallet for anything in his life.\"", "MitzOffer");
        d.Say("MitzAsk", Alvarez,
            "\"Saltana and Hegel are eager to nationalize the Meftiem. Lespia wants it left alone. Put Rizia's vote behind ours " +
            "when the board sits, and I'll pay handsomely for it.\"", "MitzOffer");

        d.Say("MitzOffer", Alvarez,
            "\"First, Lespia votes against any sanctions motion aimed at Rizia at the Alliance. Second, take your pick: a destroyer " +
            "out of my Perla yards, or my naval intelligence on the Wehzek convoys.\"", "MitzEsq");
        d.SayIf("MitzForgiveSay", $"{grudge} and {noDeal}", Alvarez,
            "\"Oh, and I'll wipe that extra markup off the strait. Call it a show of good faith, Your Majesty. Mine, for a change.\"",
            "MitzMenu");
        d.Say("MitzEsq", Narrator, "Laurento pressed his palm over the mouthpiece.", "MitzEsq_s");
        d.Say("MitzEsq_s", Esquibel,
            "\"Our vote decides who owns the Meftiem, Your Majesty. Hegel and Saltana will have it on their desks before supper.\"",
            "MitzForgive");
        // a deal already made at the grudge price: the surcharge comes off once the vote is given (unless the blockade still holds)
        d.SayIf("MitzForgiveDeal", $"{grudge} and {surcharged} and not {blockade} and {Not(VarSurchargeLifted)}", Alvarez,
            "\"Give me your word, and I'll strike the surcharge off the strait. Call it a show of trust, since one of us ought " +
            "to try it.\"",
            "MitzMenu");
        // RF_*: ReactionsForeign, a price dear for both the Meftiem and Aureus (the vote forgives only the Meftiem part); first
        d.Branch("MitzForgive", "RF_MitzBothNoDeal", "RF_MitzBothDeal", "MitzForgiveSay", "MitzForgiveDeal", "MitzMenu");

        d.Do("MitzMenu", null, Gate("MitzWhy"), "MitzShip", "MitzIntel", "MitzNo");
        d.Opt("MitzWhy", Not(VarAlvAskedMitzWhy), "\"Why pay so much for one vote?\"", null, T(VarAlvAskedMitzWhy), "MitzWhy2");
        d.Say("MitzWhy2", Alvarez,
            "\"Because the Meftiem pays out far more than one destroyer costs, Your Majesty. You'd see the margin at a glance " +
            "if you sat in my chair.\"", "MitzWhy3");
        d.Say("MitzWhy3", Alvarez, "\"Fortunately for me, you sit on a throne.\"", "MitzMenu");
        d.Opt("MitzShip", null, "\"The destroyer. Rizia will vote with Lespia.\"", "+1 Battle Ship, Binds Rizia's MITZ Vote to Lespia",
            bindMitz + Inc(Ships, 1) + S(VarLespiaMitzReward, "destroyer"), "MitzShip2");
        d.Say("MitzShip2", Alvarez,
            "\"Splendid. She'll drop anchor in Sallabes within the fortnight. Try not to get her sunk, Your Majesty. She cost " +
            "a small fortune.\"", "MitzAfter");
        d.Opt("MitzIntel", null, "\"The convoys. Rizia will vote with Lespia.\"", "Binds Rizia's MITZ Vote to Lespia",
            bindMitz + Talk.Weaken(2) + S(VarLespiaMitzReward, "intel") + T(VarAlvarezGiftDone), "MitzIntel2");
        d.Say("MitzIntel2", Alvarez,
            "\"Sensible man. My embassy will put the sailing schedules on your Admiralty's desk before breakfast. Down to the " +
            "hour, or so my people swear.\"", "MitzAfter");
        d.Branch("MitzAfter", "MitzLift", "Hub");
        d.DoIf("MitzLift", liftDue, null, "LiftM");
        LiftTerms(d, "LiftM", "Hub");
        d.Opt("MitzNo", null, "\"Rizia's vote at the Meftiem isn't for sale.\"", null, T(VarAlvRefusedMitz) + T(Q(10)), "MitzNo2");
        d.Say("MitzNo2", Alvarez,
            "\"Everything carries a price tag, Your Majesty. I simply haven't named the figure that makes you blink.\"", "Hub");

        // ================================================================ invoices: one topic per call once the strait is closed
        string lax = $"({grudge} or {Is(VarStraitThin)})";
        d.SayIfDo("InvOpen1", $"{invoices} == 0 and not {lax}", Alvarez,
            "\"Your Majesty. Warm regards from my admirals in the strait. Wehzek skippers are getting quite an education in Lespian " +
            "customs forms.\"", Inc(VarAlvInvoices, 1), "FrontI");
        d.SayIfDo("InvOpen2", $"not {lax}", Alvarez,
            "\"Your Majesty. A quick tally from Kreleck, since your own admirals are too proud to write. Every Wehzek vessel this " +
            "month was boarded and searched, and most are still bobbing at anchor waiting on stamps.\"", Inc(VarAlvInvoices, 1), "FrontI");
        d.SayDo("InvOpenCold", Alvarez,
            "\"Your Majesty. My fleet is sitting in the strait, as promised. Whether my captains squint at every manifest is another " +
            "matter.\"",
            Inc(VarAlvInvoices, 1), "FrontI");
        // once the strait is bought every call is an invoice: the King may still put the file (or the name) to him first
        d.Branch("InvFile", "InvFileAsk", "InvNamedAsk", "Inv");
        d.DoIf("InvFileAsk", fileOpen, null, "InvFileYes", "InvFileNo");
        d.Opt("InvFileYes", null, fileText, null, null, "C1a");
        d.Opt("InvFileNo", null, "I let him carry on.", null, null, "Inv");
        d.DoIf("InvNamedAsk", namedOpen, null, "InvNamedYes", "InvFileNo");
        d.Opt("InvNamedYes", null, namedText, null, T(VarRamiroNamed), "NamedI");
        Named("NamedI", "Inv");
        d.Branch("Inv", "InvMitz", "InvPales", "InvGift", "InvNothingHeld", "InvNothingMissed", "InvNothingWon", "InvNothing");
        // the attaché expelled over the Fort Ales photographs (SupplyWarRoom): he denies everything, smiling
        d.SayIfDo("InvExpelled", $"{Eq(VarPhotoPayoff, "expelled")} and {Not(VarAlvarezPhotoSaid)}", Alvarez,
            "\"Your Majesty. Word reaches me you showed my naval attache, Captain Olmedo, the door. An avid amateur photographer, " +
            "poor man. Whatever he snapped, he kept to himself. I say that with a straight face.\"", T(VarAlvarezPhotoSaid), "FrontI");

        // the Meftiem bargain, if the strait was bought first
        d.SayIfDo("InvMitz", mitzOpen, Alvarez,
            "\"While I have you on the wire, one other item. The Meftiem. You didn't honestly think I'd let that slip my mind?\"", T(Q(2)), "Mitz");

        // the other war: Lespian shipyards selling to Pales
        d.SayIf("InvPales", $"{Is(PalesWar)} and {N(LespianPalesSupport)} > 0 and {V(VarAlvarezPalesDone)} == \"\"", Alvarez,
            "\"Before you see it in the morning papers: a Lespian yard just handed two destroyers over to Remaz. Strictly business, " +
            "Your Majesty.\"",
            "InvPales2");
        d.Say("InvPales2", Alvarez,
            "\"Our yards build for whoever clears their bills, and the Duke pays on the dot. You're always free to outbid him.\"",
            Gate("PalesPay"), Gate("PalesLeverage"), "PalesIgnore");
        d.Opt("PalesPay", $"{budget} >= 2", "\"Name the figure. Lespia stops arming Pales.\"", "-2 Budget",
            Inc(Budget, -2) + $"{V(LespianPalesSupport)} = 0; " + Inc(NpLespia, 1) + S(VarAlvarezPalesDone, "paid"), "PalesPay2");
        d.Say("PalesPay2", Alvarez,
            "\"Sold. The Duke is about to find our order books packed to the rafters. Terrible bottlenecks in shipbuilding these " +
            "days.\"", "Hangup");
        d.Opt("PalesLeverage", $"{leverage} and {Not(VarRamiroConfronted)}",
            "\"You'll stop arming Pales for nothing. Or the world reads about Héctor Ramiro.\"", null,
            $"{V(LespianPalesSupport)} = 0; " + Inc(NpLespia, -1) + S(VarAlvarezPalesDone, "leverage") + T(VarRamiroConfronted),
            "PalesLeverage2");
        d.Say("PalesLeverage2", Alvarez,
            "\"A fast learner, Your Majesty. I can't say I'm charmed. Still, have it your way: Remaz can go shopping elsewhere " +
            "for its destroyers.\"", "Hangup");
        d.Opt("PalesIgnore", null, "\"Sell Reinhart whatever you like. Just keep the strait shut.\"", null,
            S(VarAlvarezPalesDone, "ignored"), "PalesIgnore2");
        d.Say("PalesIgnore2", Alvarez,
            "\"Then we speak the same language. Refreshing, really. So few crowns know how to read a ledger.\"", "Hangup");

        // a good surprise
        d.SayIf("InvGift", $"{Not(VarAlvarezGiftDone)} and not {grudge}", Alvarez,
            "\"A little courtesy between partners. My hydrographers' charts for the Gulf of Moridia, tide tables and all. Your " +
            "admirals will have them with their morning mail.\"", "InvGift2");
        d.Say("InvGift2", Narrator, "Laurento cupped a hand over the mouthpiece.", "InvGift2_s");
        d.Say("InvGift2_s", Esquibel,
            "\"Charts and tide tables, Your Majesty. No invoice attached, which is the part that worries me.\"",
            "GiftWhy", "GiftThanks");
        d.Opt("GiftWhy", null, "\"Why so generous all of a sudden?\"", null, T(VarAlvarezGiftDone) + Talk.Weaken(1), "GiftWhy2");
        d.Say("GiftWhy2", Alvarez,
            "\"Because a short war burns less money than a long one, Your Majesty. Even mine. Especially mine.\"", "Hangup");
        d.Opt("GiftThanks", null, "\"Thank you, Prime Minister. Rizia won't forget it.\"", null, T(VarAlvarezGiftDone) + Talk.Weaken(1), "GiftThanks2");
        d.Say("GiftThanks2", Alvarez, "\"I'm banking on it.\"", "Hangup");
        d.SayIf("InvNothingHeld", held, Alvarez,
            "\"Just ringing to ask what my fleet is guarding while your army takes a breather. Keeping warships on station costs " +
            "a fortune when nobody's firing.\"", "Hangup");
        d.SayIf("InvNothingMissed", missed, Alvarez,
            "\"Just checking on my investment, Your Majesty. My parliament reads the same papers you do, and the floor is starting " +
            "to ask what exactly it bought.\"", "Hangup");
        d.SayIf("InvNothingWon", gained, Alvarez,
            "\"Merely checking on my investment, Your Majesty, and the ledger looks healthy. Wrap it up soon, though. My parliament " +
            "is already wondering what else it might buy.\"", "Hangup");
        d.Say("InvNothing", Alvarez,
            "\"Just checking the returns on my investment, Your Majesty. Do finish up soon. My parliament won't stop asking what " +
            "it paid for.\"", "Hangup");

        // ================================================================ the Ramiro confrontation
        d.SayIf("ConfrontOpen", confront, Alvarez,
            "\"Your Majesty. Mr. Esquibel insisted you needed me on the line at once, in person. I'm flattered.\"", "C1");
        d.Opt("C1", null, "\"Héctor Ramiro. Your political officer in Zille. Tell me about him.\"", null, null, "C1a");
        d.Say("C1a", Alvarez,
            "\"What a lively little conspiracy. Did Mr. Smolak feed you that? It has his cheap theatrics all over it.\"", "C2");
        d.Opt("C2", null, "\"Smolak's own police tracked him. Their files were still in Zille when my soldiers walked in.\"", null, null, "C2a");
        d.Say("C2a", Narrator, "For once, I heard only static on the wire. When Alvarez spoke again, the smile was gone from his " +
                               "voice.", "C3");
        d.Say("C3", Alvarez,
            "\"Truth is a slippery commodity, Your Majesty. Here is something solid: your enemy is President Smolak and his militarist " +
            "regime, not Lespia.\"", "C3b");
        d.Say("C3b", Alvarez, "\"Enough talk. What do you want?\"", "CDeal", "CNoDeal");
        d.DoIf("CDeal", deal, null, "CRecall", "CPay", "CSendAway", "CSendAwayL");
        d.Do("CNoDeal", null, "CFree", "CPay", "CNever");
        string done = T(VarRamiroConfronted);
        d.Opt("CRecall", null, "\"Recall Ramiro. Send him somewhere I'll never hear his name again.\"", null,
            done + Inc(NpLespia, -1) + S(VarRamiroOutcome, "recalled"), "CRecall2");
        d.Say("CRecall2", Alvarez,
            "\"Poor Mr. Ramiro has been homesick for his family in Perla. He'll be back at his own table by Friday, with his passport " +
            "locked in a drawer for a very long time.\"", "CEnd");
        d.Opt("CPay", null, "\"Compensation. For the families in Smolak Square, and for my war.\"", "+3 Budget",
            done + Inc(Budget, 3) + Inc(NpLespia, -2) + S(VarRamiroOutcome, "compensated"), "CPay2");
        d.Say("CPay2", Alvarez,
            "\"Lespia never hesitates to open its purse for the victims of terror, Your Majesty. Whoever lit the fuse.\"", "CEnd");
        string sendAway = done + F(VarLespiaStrait) + T(VarLespiaWithdrawn) + $"{V(WorldModifiers.LespiaEscort)} = 0; " + Inc(NpLespia, -3) +
                          Strengthen(1) + S(VarRamiroOutcome, "sentaway");
        const string sendAwayText = "\"Get your warships out of the strait. I'll fight this war without Lespia.\"";
        d.Opt("CSendAway", Not(VarLespiaLease), sendAwayText, "Ends the Lespian Blockade", sendAway, "CSendAway2");
        // the island was leased for fifty years, not for the war: the lease (and its -1 Authority per turn) stands
        d.Opt("CSendAwayL", Is(VarLespiaLease), sendAwayText, "Ends the Lespian Blockade, the Caleqabiz Lease Stands", sendAway, "CSendAwayL2");
        d.Say("CSendAwayL2", Alvarez,
            "\"Have it your way. My fleet clears the strait, and my sailors stay right where they are on Caleqabiz. Your signature " +
            "is good for fifty years, Your Majesty, not one war.\"", "RF_IslandCGo");
        d.Say("CSendAway2", Alvarez,
            "\"As you wish. Let's hope your navy carries as much pride as its king, Your Majesty. It'll need it.\"", "CEnd");
        d.Opt("CFree", null, "\"Close the strait. For nothing. Call it the apology Lespia will never have to make.\"", null,
            done + dealScript + Inc(NpLespia, -2) + S(VarRamiroOutcome, "free"), "CFree2");
        d.Say("CFree2", Alvarez,
            "\"An apology. How charmingly old-fashioned. Very well: my admirals sail for the strait, Your Majesty, and Mr. Ramiro " +
            "goes somewhere very far away.\"", "CEnd");
        d.Opt("CNever", null, "\"I want nothing from you, Prime Minister. Ever.\"", null,
            done + F(VarLespiaStrait) + T(VarLespiaWithdrawn) + $"{V(WorldModifiers.LespiaEscort)} = 0; " + Inc(NpLespia, -3) +
            S(VarRamiroOutcome, "sentaway"), "CNever2");
        d.Say("CNever2", Alvarez, "\"A word like 'ever' ages poorly in Merkopa, Your Majesty. Good afternoon.\"", "CEnd");
        d.Say("CEnd", Narrator, "Laurento eased the receiver from my fingers and settled it in the cradle.", "CEnd_s");
        d.Say("CEnd_s", Esquibel,
            "\"Three people died in Smolak Square, Your Majesty. I hate that I can't even remember their names.\"", "Hangup2");
        d.Say("Hangup2", Narrator, "He tucked the telephone under his arm and left in silence.", "End");

        // ---- the files were published after this call was arranged: no business today
        d.Say("Out1", Alvarez,
            "\"Your Majesty. I rang to discuss business, though I gather Rizia prefers chatting with the press.\"", "OutR1", "OutR2");
        d.Opt("OutR1", null, "\"Lespia started this war, Prime Minister. Rizia only said so.\"", null, null, "OutWhy");
        d.Opt("OutR2", null, "I said nothing and waited.", null, null, "OutWhy");
        d.Branch("OutWhy", "OutLease", "OutShips", "OutNone");
        d.SayIf("OutLease", Is(VarLespiaLease), Alvarez,
            "\"My warships pull out of the strait tonight. My sailors aren't budging from Caleqabiz. The lease runs fifty years, " +
            "and I see no clause in it about newspapers.\"", "RF_IslandOGo");
        d.SayIf("OutShips", deal, Alvarez,
            "\"My fleet pulls out of the strait tonight. Let's see if the truth plugs it half as tightly as my hulls did.\"", "OutEnd");
        d.Say("OutNone", Alvarez,
            "\"Keep the strait to yourself, Your Majesty, and Smolak with it. Do tell me how well the truth floats.\"", "OutEnd");
        d.SayDo("OutEnd", Narrator, "The line snapped dead. Laurento eased the receiver back onto its cradle as if it might burn " +
                                    "him.", null, "End");

        d.Branch("Hangup", "Hang1", "Hang2", "Hang3");
        d.SayIf("Hang1", $"{calls} == 1", Narrator, "We traded polite goodbyes, and Laurento took the telephone from my desk.", "End");
        d.SayIfDo("Hang2", $"{calls} == 2", Narrator,
            "Alvarez rang off mid-chuckle at his own wit. Laurento gathered the telephone up without a single word.",
            null, "End");
        d.SayDo("Hang3", Narrator,
            "Once the line went dead, Laurento uncapped his pen and logged the date and hour in his pocket notebook. He had made " +
            "a habit of it after every call from Perla.", null, "End");
        d.Finish();

        // ---- after the war: the reason for the surcharge went away (the T6.2 council's recall, the Meftiem vote at T8)
        var r = new Dlg(AlvarezRentConv, "ZilleWar.AlvarezRent.");
        r.Start(AlvarezRentConv, Music + "PlaySoundEffect(\"PhoneRingPickUp\"); ", "Phone");
        r.SayDo("Phone", Narrator, "Laurento set the blue telephone on my desk.", enter, "Phone_s");
        r.Say("Phone_s", Esquibel,
            "\"Prime Minister Alvarez, Your Majesty. He swears he brings good news, though it sounded like pulling teeth.\"", "Open");
        LiftOpeners(r, "Open", "Terms");
        LiftTerms(r, "Terms", "Hang");
        r.Say("Hang", Narrator, "We exchanged brisk goodbyes, and Laurento carried the blue telephone out.", "End");
        r.Finish();
    }
}
