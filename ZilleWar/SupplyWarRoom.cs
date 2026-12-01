using SuzerainModdingKit;

namespace ZilleWar;

/// <summary>
/// The naval side of the War Council (no separate war-room meeting any more): built into the council's own
/// conversation by <see cref="WarCouncil"/>, spoken by Lucita Azaro or, when she is not on the council, by General
/// Carlos Robles Azaro.
/// - <see cref="CouncilSurprise"/>: at most one disruption per council, right after the intelligence read-out: the
///   Bludish companies' massacre, the Lespian cameras and their payoff (the Fort Ales raid or the film caught on the
///   Isor banks), a Wehzek captain defecting with his shells.
/// - <see cref="CouncilNavy"/>: the strait (closed by Lespia, thinly watched, or open), the state of our fleet, and the
///   King's naval orders. They are standing orders: the first council sets the opening posture (the fleet into the strait,
///   -1 Battle Ship; off the coast against the batteries; or in port), and every later council hears where the fleet is
///   and keeps or changes it (another week in the strait costs another ship). Then the submarines: sent out, kept out or
///   called home (every second patrol loses a boat, and the option says so) unless Hegel was promised they would stay
///   south. "What good is our fleet if Lespia is already closing the strait?" can be asked once per war.
/// The orders are read by <see cref="WarCouncil.CurrentOrders"/> and shape the map in ZilleOperation.
/// </summary>
internal static partial class SupplyWar
{
    /// <summary>Lua run once per council (before any surprise is chosen): counts the councils that reached the strait.</summary>
    internal static string CouncilMeetingScript => Inc(VarWarRoomMeetings, 1);

    /// <summary>
    /// Extra Wehzek units brought across the Strait of Kreleck before the operation: two while nobody watches the
    /// strait, one while the Lespian patrols are thin or our submarines alone are out, none while Lespia closes it or
    /// our fleet is hunting there.
    /// </summary>
    internal static int StraitReinforcements(string navy, bool subsOut)
    {
        if (navy == "Strait")
        {
            return 0;
        }

        int r = Variables.GetBool(VarLespiaStrait) ? (Variables.GetBool(VarStraitThin) ? 1 : 0) : 2;
        return Math.Max(0, r - (subsOut ? 1 : 0));
    }

    /// <summary>The war room is no longer offered; this keeps an old save that still has its fragment completable.</summary>
    private static void RegisterWarRoom()
    {
        var d = new Dlg(WarRoomConv, "ZilleWar.WarRoom.");
        d.Start(WarRoomConv, null, "Chart");
        d.Scene("Chart",
            "I found the Strait of Kreleck chart still pinned flat to the table. The orders had already gone out from the Council " +
            "Chambers.", "PlaySceneMusic(Security);", null, "End");
        d.Finish();
    }

    /// <summary>A line by Lucita, or by Carlos when she is not on the council; only when cond holds (null: always).</summary>
    private static void Staff(Talk t, string lucitaHere, string name, string cond, string lucita, string carlos, params string[] next)
    {
        t.Logic(name, new[] { name + "_L", name + "_C" }, condition: cond);
        t.Line(name + "_L", Lucita, lucita, next, condition: lucitaHere);
        t.Line(name + "_C", Carlos, carlos ?? lucita, next, condition: $"not ({lucitaHere})");
    }

    /// <summary>At most one disruption per council, then on to <paramref name="exit"/>.</summary>
    internal static void CouncilSurprise(Talk t, string entry, string exit, string lucitaHere)
    {
        void Say(string name, string cond, string lucita, string carlos, params string[] next) =>
            Staff(t, lucitaHere, name, cond, lucita, carlos, next);

        string s = N(ZilleCampaign.VarStrength);
        string meetings = N(VarWarRoomMeetings);
        string strait = Is(VarLespiaStrait);

        t.Logic(entry, new[] { "WRBluds", "WRRaid", "WRCaught", "WRPhoto", "WRDefectorTwo", "WRDefector", exit });

        // The Bludish companies (Beatrice's "they bite").
        string bluds = $"{N(Count(Lever.BffFighters))} > 0 and {N(VarBffFirstTurn)} > 0 and {N(VarBffFirstTurn)} < {TurnLua} and " +
                       $"{N(ZilleCampaign.VarOpsDone)} >= 1 and ({V(VarBludsIncident)} == nil or {V(VarBludsIncident)} == \"\")";
        string dropMercs = $"if {N(Mercs)} >= 2 then {V(Mercs)} = {N(Mercs)} - 2 else {V(Mercs)} = 0 end; ";
        Say("WRBluds", bluds,
            "\"Hold the briefing a moment, Your Majesty. The Bludish companies have given us a mess. A Wehzek sniper killed two " +
            "of them near a village above Zille, and after dark they went back hunting for him.\"",
            "\"Before we start the briefing, Your Majesty, there is an incident involving the Bludish companies. A Wehzek sniper " +
            "killed two of their men near a village above Zille, and that night they went back after him.\"", "WRBluds2");
        Say("WRBluds2", null,
            "\"They never found the sniper, only the village. Eleven bodies, not a uniform among them. Worse, a Geopolitico stringer " +
            "was working the next valley, and he got photographs.\"",
            "\"They came up empty on the sniper and hit the village instead. Eleven dead, none in uniform. A foreign reporter " +
            "was close enough to get photographs.\"",
            "WRBludsTrial", "WRBludsHome", "WRBludsKeep");
        t.Choice("WRBludsTrial", "\"Put the men who did it on court-martial in Palas Rezna. Open the doors, and seat that reporter " +
                                 "in the front row.\"", new[] { "WRBludsTrial2" },
            cost: "Loses the Bludish Companies",
            script: dropMercs + S(VarBludsIncident, "trial") + Inc(NpRumburg, -1) + Inc(VarRumburgPatience, -1));
        Say("WRBludsTrial2", null,
            "\"The rest of their companies will desert before the gavel falls. Good riddance, if you ask me, though Queen Beatrice " +
            "will take it as a slight. They were her Bluds before they were ours.\"",
            "\"The rest will melt away before any verdict comes down, Your Majesty. And the Queen of Rumburg will take it as a " +
            "personal insult.\"", exit);
        t.Choice("WRBludsHome", "\"Load them onto a border train tonight. Not a word to anyone.\"", new[] { "WRBludsHome2" },
            cost: "Loses the Bludish Companies", script: dropMercs + S(VarBludsIncident, "home"));
        Say("WRBludsHome2", null, "\"Quiet trains, Your Majesty. I can arrange that. Keeping those photographs quiet is another " +
                                  "matter.\"",
            "\"The trains will move unseen, Your Majesty. As for those photographs, I cannot promise silence.\"", exit);
        t.Choice("WRBludsKeep", "\"Leave them at the front. Wehlen has gunned down more Bluds than that in one winter alone.\"", new[] { "WRBludsKeep2" },
            cost: "+1 Authority", script: S(VarBludsIncident, "kept") + Inc(Authority, 1) + Inc(NpValgsland, -2) + Inc(NpSordland, -1));
        Say("WRBludsKeep2", null, "\"Your call. I'll bury them on a sector no reporter can reach. Beyond that, don't expect miracles.\"",
            "\"Understood, Your Majesty. I will keep their companies well clear of any villages. More than that, I cannot guarantee.\"", exit);

        // The photographs of our harbors pay off one council after the Lespian cameras were reported.
        string photoOpen = $"{strait} and {meetings} >= 3 and ({V(VarPhotoPayoff)} == nil or {V(VarPhotoPayoff)} == \"\")";
        Say("WRRaid", $"{photoOpen} and {Eq(VarPhotoBoats, "ignore")}",
            "\"Wehzek planes hit Fort Ales at first light. Six of them, diving straight onto the fuel depot and the shell stores. " +
            "Not a single pass to search the harbor.\"",
            "\"Wehzek planes raided Fort Ales at dawn, Your Majesty. Straight for the fuel depot and shell stores, touching nothing " +
            "else.\"", "WRRaid2");
        Say("WRRaid2", null,
            "\"Someone handed them a chart, Your Majesty. And only one navy has been photographing every berth in that harbor.\"",
            "\"That was no lucky run. Someone fed them the photographs, and only the Lespians have been snapping our harbors.\"", "WRRaidMenu");
        t.Logic("WRRaidMenu", new[] { "WRRaidExpel", "WRRaidSilent" },
            script: S(VarPhotoPayoff, "raid") + $"if {N("RiziaDLC.Resources_Military_Equipment")} >= 1 then " +
                    Inc("RiziaDLC.Resources_Military_Equipment", -1) + "end; ");
        t.Choice("WRRaidExpel", "\"Throw out the Lespian naval attache. Today.\"", new[] { "WRRaidExpel2" }, cost: "+1 Authority",
            script: S(VarPhotoPayoff, "expelled") + Inc(Authority, 1) + Inc(NpLespia, -2) + T(VarStraitThin));
        Say("WRRaidExpel2", null,
            "\"Gladly. Alvarez will thin his patrols to act offended. Let him sulk. Next time his boats want photographs, they " +
            "can take them from farther out.\"",
            "\"At once, Your Majesty. Count on fewer Lespian hulls in the strait after this. Alvarez will make sure we feel his " +
            "displeasure.\"", exit);
        t.Choice("WRRaidSilent", "\"Keep quiet. Let Alvarez believe we are still blind.\"", new[] { "WRRaidSilent2" },
            script: S(VarPhotoPayoff, "silent"));
        Say("WRRaidSilent2", null, "\"Then I'll move our ships every night. His cameras can waste their film on empty water.\"",
            "\"Understood, Your Majesty. We shift berths every night, and their lenses get empty water.\"", exit);

        Say("WRCaught", $"{photoOpen} and {Eq(VarPhotoBoats, "shadow")}",
            "\"As ordered, our destroyers tailed a Lespian patrol boat out to the Isor banks at dawn. Ever so politely. She pulled " +
            "alongside a Wehzek trawler and passed across a canvas bag.\"",
            "\"At dawn, Your Majesty, our destroyers shadowed a Lespian patrol boat out to the Isor banks. They watched her pass " +
            "a canvas bag to a Wehzek trawler.\"", "WRCaught2");
        Say("WRCaught2", null,
            "\"We intercepted the trawler on her way home. Inside the bag: forty rolls of film, every last one of our harbors.\"",
            "\"We caught up with the trawler, Your Majesty. Forty rolls of film aboard, all of our harbors.\"", "WRCaughtReturn", "WRCaughtKeep");
        t.Choice("WRCaughtReturn", "\"Pack the film back to Perla, with my warm regards.\"", new[] { "WRCaughtReturn2" },
            script: S(VarPhotoPayoff, "returned") + Inc(NpLespia, -1));
        Say("WRCaughtReturn2", null, "\"I'll tie a ribbon round the box, if you wish. He won't miss the joke.\"",
            "\"It goes straight to Perla tonight, Your Majesty. He won't need the message spelled out.\"", exit);
        t.Choice("WRCaughtKeep", "\"Hold the film, and keep the trawler's crew. Find out what else they're carrying.\"", new[] { "WRCaughtKeep2" },
            script: S(VarPhotoPayoff, "kept") + Talk.Weaken(1));
        Say("WRCaughtKeep2", null,
            "\"Their skipper barely waited for a chair before talking. He knows every convoy's night rendezvous out of Isor this " +
            "month, and he'd much rather face us than a Wehzek court.\"",
            "\"The skipper broke quickly, Your Majesty. He has already given us this month's convoy rendezvous off Isor.\"", exit);

        Say("WRPhoto", $"{strait} and {meetings} >= 2 and ({V(VarPhotoBoats)} == nil or {V(VarPhotoBoats)} == \"\")",
            "\"One more wrinkle. Those Lespian patrol boats in the strait aren't just eyeing Wehlen: they carry long-lens cameras " +
            "aimed south. Every ship we have at Fort Ales and Sallabes has been caught on film twice.\"",
            "\"One other matter, Your Majesty. The Lespian patrol boats carry long-lens cameras, and they keep them turned south. " +
            "By now they have photographed every ship we moor at Fort Ales and Sallabes.\"", "WRPhotoShadow", "WRPhotoIgnore");
        t.Choice("WRPhotoShadow", "\"Put our destroyers on their heels. Politely.\"", new[] { "WRPhotoShadow2" },
            script: S(VarPhotoBoats, "shadow") + Inc(NpLespia, -1));
        Say("WRPhotoShadow2", null, "\"Ever so politely. I'll remind the captains to smile and wave.\"",
            "\"Understood, Your Majesty. I will order our captains to stay courteous: keep their distance, keep the guns covered.\"", exit);
        t.Choice("WRPhotoIgnore", "\"Let Alvarez keep his snapshots. Right now we need his hulls more.\"", new[] { "WRPhotoIgnore2" },
            script: S(VarPhotoBoats, "ignore"));
        Say("WRPhotoIgnore2", null, "\"Your call. I'll make sure their lenses catch only the ships we choose.\"",
            "\"Very well, Your Majesty. We will be careful about which ships sit in view.\"", exit);

        Say("WRDefectorTwo", $"{s} <= 5 and {meetings} >= 2 and {Not(VarDefector)} and {Is(WorldVoices.VarDefector)}",
            "\"Good news, for once in this war. Right after that artillery major and his maps, we have another deserter: a Wehzek " +
            "transport captain steamed straight into Sallabes last night, deck lights blazing and flag hauled down.\"",
            "\"A welcome change, Your Majesty. Following that artillery major and his maps, another Wehzek has come over. A transport " +
            "captain brought his vessel into Sallabes last night, flag struck.\"", "WRDefector2");
        Say("WRDefector", $"{s} <= 5 and {meetings} >= 2 and {Not(VarDefector)}",
            "\"Good news, for once in this war. A Wehzek transport captain steamed straight into Sallabes last night, lights blazing " +
            "and flag hauled down.\"",
            "\"A welcome change, Your Majesty. Last night a Wehzek transport captain brought his vessel into Sallabes with his " +
            "flag struck.\"", "WRDefector2");
        Say("WRDefector2", null,
            "\"He wants asylum, and to sweeten the deal, he brought eleven hundred tons of artillery shells in his hold.\"",
            "\"He seeks asylum, and his hold carries eleven hundred tons of artillery shells.\"", "WRDefectorYes");
        t.Choice("WRDefectorYes", "\"Grant him asylum. Pin a medal on him too, if he likes.\"", new[] { "WRDefector3" },
            script: T(VarDefector) + Talk.Weaken(1));
        Say("WRDefector3", null, "\"What he asked for is a Rizian passport and a house by the sea. Still, I doubt he'll turn down " +
                                 "the medal.\"",
            "\"He asked for a quiet house by the sea, Your Majesty. Though I suspect he will gladly take the medal.\"", exit);
    }

    /// <summary>
    /// The strait and the King's naval orders, then on to <paramref name="exit"/>. Sets the standing orders
    /// <see cref="WarCouncil.VarNavy"/> ("Strait" | "Coast" | "Home") and <see cref="WarCouncil.VarSubsOut"/>; <paramref name="later"/>
    /// (Lua) holds at the progress meetings, where the current orders are heard first and kept or changed. <paramref name="coastal"/>:
    /// the next aim is on the coast; <paramref name="batteries"/>: a coastal battery is still Wehzek (Zille or Nanta; Isor has none).
    /// </summary>
    internal static void CouncilNavy(Talk t, string entry, string exit, string lucitaHere, string coastal, string harbor, string ports,
        string landing, string askedWhy, string later, string batteries)
    {
        void Say(string name, string cond, string lucita, string carlos, params string[] next) =>
            Staff(t, lucitaHere, name, cond, lucita, carlos, next);

        string ships = N(Ships), subs = N(Subs);
        string closed = Is(VarLespiaStrait);
        string open = Not(VarLespiaStrait);
        string navy = WarCouncil.VarNavy;
        string inStrait = Eq(navy, "Strait"), offCoast = Eq(navy, "Coast");
        string inPort = $"not {inStrait} and not {offCoast}";
        string subsOut = Is(WarCouncil.VarSubsOut);

        // ---- where the strait stands
        // A month after the last council, the strait is told as what changed (or didn't), not word for word again.
        string again = $"{N(VarWarRoomMeetings)} >= 3";
        // The convoys land at the first port Wehlen still holds: Nanta, then Isor, then Zille (as PhaseResume.Reinforce lands them);
        // with all three ours, on the coast nearest the aim, which is then Auremina.
        string nantaOurs = Is(ZilleOperation.CapturedVar("Nanta")), isorOurs = Is(ZilleOperation.CapturedVar("Isor"));
        string zilleOurs = Is(ZilleOperation.CapturedVar("Zille"));
        var landings = new[]
        {
            ("Nanta", $"not {nantaOurs}", "to Nanta", "at Nanta"), ("Isor", $"{nantaOurs} and not {isorOurs}", "to Isor", "at Isor"),
            ("Zille", $"{nantaOurs} and {isorOurs} and not {zilleOurs}", "to Zille", "at Zille"),
            ("Auremina", $"{nantaOurs} and {isorOurs} and {zilleOurs}", "to the coast below Auremina", "on the coast below Auremina"),
        };
        string[] Each(string name) => landings.Select(l => name + l.Item1).ToArray();
        t.Logic(entry, new[] { "WRGone", "WRThin", "WRClosedAgain", "WRClosed" }.Concat(Each("WROpenFleet")).Concat(Each("WROpenAgain"))
            .Concat(Each("WROpen")).ToArray());
        Say("WRClosedAgain", $"{closed} and {again}",
            "\"The strait, then. Another month of Lespian inspections. Their captains get slower every week, and the Wehzek night runners " +
            "bolder.\"",
            "\"The strait again, Your Majesty. Another month of Lespian inspections dragging slower by the week, while Wehlen's " +
            "night runners grow bolder.\"",
            "WRState");
        foreach ((string port, string lands, string to, string at) in landings)
        {
            Say("WROpenFleet" + port, $"{open} and {inStrait} and {lands}",
                $"\"As for the strait, we hold it alone, Your Majesty. Anything sailing {to} tonight passes under our guns, and " +
                $"pays dearly for it.\"",
                $"\"Now the strait, Your Majesty. No Lespian ships out there, only ours. Any transport heading {to} tonight has " +
                $"to run past our guns.\"",
                "WRState");
            Say("WROpenAgain" + port, $"{open} and not {inStrait} and {again} and {lands}",
                $"\"The strait stays wide open, Your Majesty. Each night we leave those waters uncontested, Wehlen unloads another " +
                $"trainload of troops {at}.\"",
                $"\"The strait remains open, Your Majesty. Every night we let them cross unchallenged, another battalion steps " +
                $"ashore {at}.\"", "WROpen2");
            Say("WROpen" + port, $"not {inStrait} and {lands}",
                $"\"The strait lies wide open, Your Majesty. Neither Lespia nor our fleet is blocking it. Every night, Wehlen ferries " +
                $"men and shells {to}.\"",
                $"\"Now the strait, Your Majesty. No one is blocking it. Every night, Wehlen pushes fresh men and shells across " +
                $"{to}.\"", "WROpen2");
        }

        Say("WRGone", $"{open} and not {inStrait} and {Is(VarLespiaWithdrawn)} and {N(Count(Lever.Lespia))} > 0",
            // the withdrawal may be hours old (files published, or Alvarez's call, earlier in this step): no "within the week"
            "\"On the strait: Lespia has pulled every ship out. Nothing sits between the Wehzek convoys and Zille anymore, and " +
            "I'd wager Smolak had the telegram on his desk before we did.\"",
            "\"Now the strait, Your Majesty. Lespia has recalled its ships. Nothing sits between Wehlen's convoys and Zille now.\"", "WROpen2");
        Say("WRThin", $"{closed} and {Is(VarStraitThin)}",
            "\"As for the strait, Lespia's flag is still out there, just thinner since Perla got its feelings hurt. More slips " +
            "through every week.\"",
            "\"The strait, Your Majesty. Lespia has thinned its patrols, and more Wehzek shipping slips through with every week.\"", "WRState");
        Say("WRClosed", closed,
            "\"As for the strait, the Lespians stop and search most of the traffic. Most, mind you. The rest hugs the Wehzek coast " +
            "after dark with a destroyer guarding its flank.\"",
            "\"Now the strait, Your Majesty. Lespian patrols halt most crossings, but whatever evades them runs the Wehzek coastline " +
            "by night under armed escort.\"", "WRState");
        Say("WROpen2", null,
            "\"Leave our hulls tied up in port, and we'll meet far more Wehzeks in Zille than the map shows today.\"",
            "\"Keep our fleet in port, Your Majesty, and our troops will face more men in Zille than we counted today.\"", "WRState");

        // ---- what we have at sea
        t.Logic("WRState", new[] { "WRNone", "WRSubsOnly", "WRLast", "WRFew", "WRGoodAgain", "WRGoodLater", "WRGood" });
        Say("WRGoodAgain", $"{later} and {again}",
            "\"The fleet weathered another month in solid shape. If you ask the crews, they're itching to go out and finish this.\"",
            "\"Another month at war, Your Majesty, and the fleet is still in fighting shape.\"", "WROrders");
        Say("WRNone", $"{ships} + {subs} <= 0",
            "\"Not that we have a hull left fit to contest it. From here on, whatever happens in the strait is up to Lespia or " +
            "the weather.\"",
            "\"As for us, Your Majesty, we have not a single hull left fit to contest it.\"", exit);
        Say("WRSubsOnly", $"{ships} <= 0",
            "\"The surface fleet is finished. All we have left now sails below the waves.\"",
            "\"Our surface fleet is lost, Your Majesty. Everything we have left operates beneath the surface.\"", "WRSubs");
        Say("WRLast", $"{ships} <= 1",
            "\"One fighting ship left. Lose her, and the Royal Navy is nothing but portraits on a wall.\"",
            "\"We are down to a single fighting ship, Your Majesty. If the sea takes her, Rizia has no navy left.\"", "WROrders");
        Say("WRFew", $"{ships} + {subs} <= 2",
            "\"What remains of our fleet is worn thin and scraping for spare parts. One more sortie is in them, two at a stretch.\"",
            "\"The surviving ships are ragged, Your Majesty. We can send them out once more, twice at most.\"", "WROrders");
        Say("WRGoodLater", later, "\"The fleet is sharp and ready, and the crews are spoiling for another round.\"",
            "\"Our ships are in fighting trim, Your Majesty, and morale on deck is high.\"", "WROrders");
        Say("WRGood", null,
            "\"The fleet is sharp and ready, and the crews are spoiling for a fight. Where shall I point them?\"",
            "\"Our ships are in fighting trim, Your Majesty, and the crews are eager. What are your orders for them?\"", "WROrders");

        // ---- later councils: the standing orders, to keep or change
        t.Logic("WROrders", new[] { "WROrdStraitAgain", "WROrdStrait", "WROrdCoastInlandNanta", "WROrdCoastInlandIsor", "WROrdCoastInland", "WROrdCoastNoGuns",
            "WROrdCoastAgain", "WROrdCoast", "WROrdHomeAgain", "WROrdHome", "WRMenu" });
        Say("WROrdStraitAgain", $"{later} and {inStrait} and {again}",
            "\"Two months our fleet has been prowling that strait. It's cost us steel, though their convoys have bled harder. " +
            "Do we keep them hunting another month, or pull them home?\"",
            "\"Two months in the strait now, Your Majesty. Our line is thinner for the work, and so are Wehlen's convoys. Do they " +
            "stay another month?\"",
            "WRMenu");
        Say("WROrdCoastNoGuns", $"{later} and {offCoast} and ({coastal}) and not ({batteries})",
            "\"Our destroyers are still prowling off the coast, with not a single coastal battery left to shell. They can bottle " +
            "up the quays at Isor, or head back to port.\"",
            "\"The destroyers remain off the coast, Your Majesty, though Wehlen's coastal guns are all silenced. They can watch " +
            "Isor's quays, or come home.\"",
            "WRMenu");
        Say("WROrdCoastAgain", $"{later} and {offCoast} and ({coastal}) and {again}",
            "\"Our destroyers are still off the coast. Wehlen's batteries caught on: one salvo, then they pack up and run. Keep " +
            "them there?\"",
            "\"The destroyers remain off the coast, Your Majesty. Enemy guns fire once and relocate now. Do they hold station?\"", "WRMenu");
        Say("WROrdHomeAgain", $"{later} and {again}",
            "\"The fleet is still sitting idle in Sallabes. The sailors have begun repainting bulkheads that were already dry. " +
            "Ready to put them to sea?\"",
            "\"Our ships are still tied up at Sallabes, Your Majesty. Do we put them to sea this month?\"", "WRMenu");
        Say("WROrdStrait", $"{later} and {inStrait}",
            "\"The fleet is still in the strait as ordered, tearing into their convoys. Every month on that beat costs us a hull. " +
            "Keep them at it?\"",
            "\"The fleet holds the strait under your orders, Your Majesty. Each month out there costs us a ship. Do you want them " +
            "kept on station?\"", "WRMenu");
        foreach ((string port, string waits) in new[] { ("Nanta", $"not {nantaOurs}"), ("Isor", $"{nantaOurs} and not {isorOurs}") })
        {
            Say("WROrdCoastInland" + port, $"{later} and {offCoast} and not ({coastal}) and {waits}",
                $"\"Our destroyers are still patrolling the coast, though Auremina sits well beyond their guns. They can loiter " +
                $"there waiting for {port}, or we can put them to real work.\"",
                $"\"The destroyers are still off the coast, Your Majesty, and Auremina lies well beyond their range. They can stand " +
                $"by for {port}, or we can reassign them.\"",
                "WRMenu");
        }

        Say("WROrdCoastInland", $"{later} and {offCoast} and not ({coastal})",
            "\"The destroyers are still sitting off the coast, and Auremina is miles past their guns. They are wasted out there.\"",
            "\"Our destroyers remain off the coast, Your Majesty, though Auremina lies out of their range. They would serve us " +
            "better elsewhere.\"",
            "WRMenu");
        Say("WROrdCoast", $"{later} and {offCoast}",
            "\"The destroyers are still working the coast as ordered. By now, Wehlen's gun crews know better than to poke their " +
            "heads out.\"",
            "\"Our destroyers hold the coast on your orders, Your Majesty. Enemy batteries have stayed dug in and quiet.\"", "WRMenu");
        Say("WROrdHome", later,
            "\"The fleet is still tied up at Sallabes on your orders. Ready to let them loose?\"",
            "\"The ships are still moored at Sallabes, Your Majesty. Shall I give them sailing orders?\"", "WRMenu");

        // ---- the King's naval order
        t.Logic("WRMenu", new[] { "WRWhy", "WRKeepStrait", "WRSendOpen", "WRSendClosed", "WRKeepCoast", "WRCoast", "WRKeepHome", "WRBringHome", "WRHome" });
        t.Choice("WRWhy", "\"If Lespia already has the strait corked, what use is sending our own ships up there?\"", new[] { "WRWhy1" },
            condition: $"{closed} and {Not(askedWhy)}", script: T(askedWhy));
        Say("WRWhy1", null,
            "\"Lespians board and inspect, Your Majesty, they never open fire. Wehlen saw through that fast: their transports " +
            "hug home waters after dark with a destroyer alongside, and Perla's captains look the other way.\"",
            "\"Lespian patrols conduct inspections, Your Majesty, not combat. Wehlen exploits that: their transports hug home " +
            "waters at night under armed escort, and Lespian captains stand clear rather than risk a fight.\"", "WRWhy2");
        Say("WRWhy2", null, "\"Our captains won't blink. We can hunt down those escorts and everything they are shepherding.\"",
            "\"Our captains will not stand clear. We can hunt those escorts, and whatever they guard.\"", "WRWhy3");
        t.Logic("WRWhy3", new[] { "WRWhyHarbor", "WRWhyPortsIsor", "WRWhyPorts", "WRWhyHome" });
        Say("WRWhyHarbor", harbor,
            "\"Or we park the fleet off Zille to hammer their coastal batteries, saving our infantry from charging them with bayonets.\"",
            null, "WRWhyHome");
        // Isor has no coastal battery: with Nanta ours, the fleet can only keep the transports off its quays.
        Say("WRWhyPortsIsor", $"({ports}) and {nantaOurs}",
            "\"Or the ships hold off Isor and drive every transport from the quays, forcing the garrison to fight on whatever " +
            "stores it has left.\"",
            null, "WRWhyHome");
        Say("WRWhyPorts", ports,
            "\"Or we anchor the fleet off Nanta and pound their coastal batteries, so our infantry won't have to take them at " +
            "bayonet point.\"",
            null, "WRWhyHome");
        Say("WRWhyHome", null,
            "\"Or we leave the fleet docked and let Alvarez do the heavy lifting. Don't worry, he'll still hand us the bill.\"",
            "\"Or we hold the ships in port and leave the policing to Prime Minister Alvarez. Either way, he will expect payment.\"", "WRMenu");

        string sendScript = S(navy, "Strait") + Inc(Count(Lever.RoyalNavy), 1) + Inc(Ships, -1) + Talk.Weaken(1);
        t.Choice("WRKeepStrait", "\"Keep hunting the strait.\"", new[] { "WRKept" },
            condition: $"{later} and {inStrait} and {ships} >= 1", cost: "-1 Battle Ship", script: sendScript);
        Say("WRKept", null, "\"Then they hold the strait. We keep sending their ships down, and keep paying the toll.\"",
            "\"Understood, Your Majesty. They stay on station, sinking what crosses and taking the losses.\"", "WRSentLanding");
        t.Choice("WRSendOpen", "\"Put the fleet into the strait. Send their convoys down.\"", new[] { "WRSent" },
            condition: $"{open} and {ships} >= 1 and not {inStrait}", cost: "-1 Battle Ship", script: sendScript);
        t.Choice("WRSendClosed", "\"Unleash the fleet on their escorts.\"", new[] { "WRSent" },
            condition: $"{closed} and {ships} >= 1 and not {inStrait}", cost: "-1 Battle Ship", script: sendScript);
        Say("WRSent", null,
            "\"Sallabes gets the signal tonight. We'll send down transports, maybe an escort too, and it'll cost us a ship of " +
            "our own. Their coastal gunners are sharp.\"",
            "\"Orders reach Sallabes tonight, Your Majesty. We will sink transports, and we will lose a ship doing it. Their coastal " +
            "gunners shoot straight.\"",
            "WRSentLanding");
        t.Logic("WRSentLanding", new[] { "WRSentLanding2", "WRSubs" });
        Say("WRSentLanding2", landing,
            "\"That leaves the landing bare, without the fleet at its back. Their batteries will still be firing.\"",
            "\"Bear in mind, Your Majesty: the landing goes in without the fleet behind it. Their batteries will still be firing.\"", "WRSubs");

        t.Choice("WRKeepCoast", "\"The destroyers stay posted off the coast.\"", new[] { "WRCoastKept" },
            condition: $"{later} and {offCoast} and {ships} >= 2", script: S(navy, "Coast"));
        t.Logic("WRCoastKept", new[] { "WRCoastKeptGuns", "WRCoastKeptQuays", "WRCoastKeptPlain" });
        Say("WRCoastKeptGuns", batteries, "\"They hold station. Their batteries won't get a moment's peace.\"",
            "\"I'll keep them on station, Your Majesty.\"", "WRCoast3");
        Say("WRCoastKeptQuays", $"not {isorOurs}", "\"They hold station off Isor. Nothing puts a line ashore at those quays while " +
                                                   "our ships are there.\"",
            "\"I'll keep them on watch off Isor, Your Majesty.\"", "WRCoast3");
        Say("WRCoastKeptPlain", null, "\"They hold station, then.\"", "\"As ordered, Your Majesty. They hold station.\"", "WRCoast3");
        t.Choice("WRCoast", "\"Move the fleet off the coast. I want those batteries silenced.\"", new[] { "WRCoast2" },
            condition: $"{coastal} and ({batteries}) and {ships} >= 2 and not {offCoast}", script: S(navy, "Coast"));
        Say("WRCoast2", null,
            "\"Our destroyers take station by dawn. Once they shut those guns up, our boats have a clear run into the bay.\"",
            "\"I'll have the destroyers on station by dawn, Your Majesty. Once those guns fall silent, the bay is ours.\"", "WRCoast3");
        t.Logic("WRCoast3", new[] { "WRCoastOpen", "WRSubs" });
        Say("WRCoastOpen", open, "\"Of course, their convoys get the run of the strait while we're at it.\"",
            "\"That leaves the strait wide open to their convoys in the meantime, Your Majesty.\"", "WRSubs");

        t.Choice("WRKeepHome", "\"It stays in port.\"", new[] { "WRHome2" }, condition: $"{later} and {inPort}", script: S(navy, "Home"));
        t.Choice("WRBringHome", "\"Order the fleet home to Sallabes.\"", new[] { "WRHome2" }, condition: $"{later} and not ({inPort})",
            script: S(navy, "Home"));
        t.Choice("WRHome", "\"Hold the fleet in port. We may need it yet.\"", new[] { "WRHome2" }, condition: $"not ({later})", script: S(navy, "Home"));
        t.Logic("WRHome2", new[] { "WRHomeOpen", "WRHomeClosed" });
        Say("WRHomeOpen", open, "\"As you wish. Fresh Wehzek battalions will be waiting to greet us at the front when we arrive.\"",
            "\"Understood, Your Majesty. We should plan for fresh Wehzek battalions at the front, then.\"", "WRSubs");
        Say("WRHomeClosed", null, "\"Then we leave the strait in Perla's hands. Let's hope he bothers to watch it.\"",
            "\"Then the strait is in Lespian hands, Your Majesty. Let's hope they hold up their end.\"", "WRSubs");

        // ---- the submarines (not while Hegel has their word that they stay south)
        string patrol = T(WarCouncil.VarSubsOut) + Inc(Count(Lever.Submarines), 1) + Inc(VarSubPatrols, 1) + Talk.Weaken(1);
        string patrolLoss = T(WarCouncil.VarSubsOut) + Inc(Count(Lever.Submarines), 1) + Inc(Subs, -1) + $"{V(VarSubPatrols)} = 0; " + Talk.Weaken(1);
        t.Logic("WRSubs", new[] { "WRSubsOutLucky", "WRSubsOut", "WRSubsLucky", "WRSubsFresh", exit });
        Say("WRSubsOutLucky", $"{subsOut} and {subs} > 0 and {Not(VarSubsGrounded)} and {N(VarSubPatrols)} >= 1",
            "\"Our submarines are still out, and their luck is running thin. Wehlen has put escorts on the convoys now. Leave " +
            "them out another month and we lose a boat.\"",
            "\"Our submarines are still at sea, Your Majesty. Those convoys have escorts now. Keep them out another month, and " +
            "we lose a boat.\"",
            "WRSubsKeepLoss", "WRSubsRecall");
        Say("WRSubsOut", $"{subsOut} and {subs} > 0 and {Not(VarSubsGrounded)}",
            "\"Our submarines are still working the strait, and the Wehzek captains have learned to dread nightfall.\"",
            "\"Our submarines are still running the strait, Your Majesty. Wehzek captains don't sleep easy after dark anymore.\"",
            "WRSubsKeep", "WRSubsRecall");
        t.Choice("WRSubsKeep", "\"Keep them out.\"", new[] { "WRSubsKept" }, script: patrol);
        t.Choice("WRSubsKeepLoss", "\"Keep them out. So be it.\"", new[] { "WRSubsKept" }, cost: "-1 Submarine", script: patrolLoss);
        Say("WRSubsKept", null, "\"They stay on patrol, then. I'll signal the depot ship to go out and meet them.\"",
            "\"I'll signal them to hold patrol, Your Majesty.\"", exit);
        t.Choice("WRSubsRecall", "\"Bring them home.\"", new[] { "WRSubsRecalled" }, script: $"{V(WarCouncil.VarSubsOut)} = false; ");
        Say("WRSubsRecalled", null, "\"They'll be back in Sallabes by the end of the week.\"",
            "\"They'll be back in Sallabes by the end of the week, Your Majesty.\"", exit);
        Say("WRSubsLucky", $"{subs} > 0 and {Not(VarSubsGrounded)} and {N(VarSubPatrols)} >= 1",
            "\"Our submarines got lucky last time. Wehlen has put destroyers on those convoys since, and luck doesn't hold twice. " +
            "Send them back out, and we lose a boat.\"",
            "\"The submarines had luck on their side last time, Your Majesty. The convoys carry escorts now. Send them out again, " +
            "and one won't come back.\"",
            "WRSubsYesLoss", "WRSubsNo");
        Say("WRSubsFresh", $"{subs} > 0 and {Not(VarSubsGrounded)}",
            "\"Now for the submarines. Quieter than the fleet, and cheaper in lives. Send them out, and every Wehzek captain on " +
            "the crossing spends the night watching dark water.\"",
            "\"Now for the submarines, Your Majesty. Send them out, and no Wehzek captain making that crossing will take his eyes " +
            "off the water.\"",
            "WRSubsYes", "WRSubsNo");
        t.Choice("WRSubsYes", "\"Send the submarines.\"", new[] { "WRSubs2" }, script: patrol);
        t.Choice("WRSubsYesLoss", "\"Send them anyway.\"", new[] { "WRSubs2" }, cost: "-1 Submarine", script: patrolLoss);
        Say("WRSubs2", null, "\"They slip out on the evening tide.\"", "\"I'll have them out on the evening tide, Your Majesty.\"", exit);
        t.Choice("WRSubsNo", "\"Not yet. Keep them in port.\"", new[] { exit });
    }
}
