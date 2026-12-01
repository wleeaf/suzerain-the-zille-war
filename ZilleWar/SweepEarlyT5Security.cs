using SuzerainModdingKit;
using static ZilleWar.Talk;
using static ZilleWar.SweepEarlyKit;

namespace ZilleWar;

/// <summary>
/// Turn 5 security scenes in wartime (EarlyT5 already covers the casus belli, Hugo's "escalation", the boats and Su Omina):
/// - the late-night security council (c324): Lucita opens with the front; the Su Omina investigation is argued as a matter
///   of standing in Konstantium, not of "future Zille negotiations"; Hugo knows the army is already undoing the occupation;
///   Reinhart's motive is read in the light of the war it helped start; "peace" and "peaceful exterior" become wartime words;
/// - the night briefing on the balcony (c328): the King thinks of the north, Lucita brings the front before the murder case;
/// - the Iza welfare decision and the migrant boat tragedy learn about the war.
/// </summary>
internal static class SweepEarlyT5Security
{
    private const string Security = "Rizia/Turn 5/SnO_InternalSecurity";
    private const string Briefing = "Rizia/Turn 5/SnO_TitusLucitaBriefing";

    private const string Lucita = "Lucita Azaro";
    private const string Hugo = "Hugo Toras";
    private const string Titus = "Titus Gordion";

    public static void Register()
    {
        SecurityCouncil();
        Balcony();

        Decision("Turn05_Decision_IzaSocialWelfareFunding", o => !IsActive ? null : o.TrimEnd() +
            " Now that the fighting has started, Little Wraclawitz is bearing the brunt of the unrest: Wehzek shopkeepers report " +
            "shattered windows every night, while Su Omina talks openly of a fifth column.");

        AppendNews("Turn05_G_SecurityMigrantBoatTragedy", s =>
        {
            string policy = Variables.GetString(EarlyT5.VarRefugeePolicy) ?? string.Empty;
            string tail = policy switch
            {
                "corridor" => " Rizia has since opened a corridor for families escaping the fighting, a move Wraclawitz has already " +
                              "branded \"a recruiting office for traitors.\"",
                "screen" => " Rizia now stops and screens every boat, interning men of fighting age in camps near Sallabes for " +
                            "the duration of the war.",
                "closed" => " The Rizian navy now sails under orders to turn the boats back. The Admiralty's terse explanation: " +
                            "its ships have a war to fight.",
                _ => string.Empty,
            };
            return "Since the war for Zille began, traffic across the Gulf has thickened further still: Wehzek families from the " +
                   "Zille coast are now crowding onto the same boats as the Bluds." + tail;
        }, s => s == StActive);
    }

    public static void OnStep()
    {
    }

    // ------------------------------------------------------------------ c324 the late-night security council

    private static void SecurityCouncil()
    {
        var t = new Talk(Security, "ZilleWar.SE.Sec.");

        // The seating ([278] with Titus, [956] without) -> [1288]: the war council's folder comes first.
        // The security council is Turn 5 step 4, after the War Council (which briefs Phase II): by now Phase II has been fought,
        // held or stopped (AuditT45's front states). FrontFree cannot occur on Turn 5 (Zille is liberated only in Phase III); it is a guard.
        const string first = "\"We take the front first, Your Majesty. Everything else in this room hangs on it. ";
        var front = new List<string>();
        string fought = $"{AuditT45.Fighting} and {AuditT45.PhaseTwoFought}";
        void Read(string name, string cond, string text)
        {
            front.Add(name);
            t.Line(name, Lucita, first + text + "\"", new[] { "FrontHugo" }, condition: $"{fought} and {cond}");
        }

        string Kind(Front.Kind k) => Front.LastKind(k);
        string Aim(string aim) => Front.Last(k => Front.LAim(k, aim));

        // Phase II took its aim.
        Read("FrontCitySecond", $"{Kind(Front.Kind.Won)} and {Aim("Zille")}",
            "Zille city fell on the second try. The price ran higher than our first assault, but our flag is flying over the harbor.");
        Read("FrontAuremina", $"{Kind(Front.Kind.Won)} and {Aim("Auremina")} and not {Front.LHeld("Isor")} and not {Front.LHeld("Nanta")}",
            "Auremina is in our hands, gold hills and all. The Wehzeks have pulled back to Isor and Nanta to hold onto their ports.");
        foreach ((string port, string ours) in new[] { ("Isor", "Nanta"), ("Nanta", "Isor") })
        {
            Read("FrontAuremina" + port, $"{Kind(Front.Kind.Won)} and {Aim("Auremina")} and not {Front.LHeld(port)} and {Front.LHeld(ours)}",
                $"We hold Auremina and its gold hills now. With {ours} already ours, the Wehzeks are packed back into {port}, the " +
                $"last port left to them.");
        }

        foreach (string aim in new[] { "Isor and Nanta", "Isor", "Nanta" })
        {
            Read("FrontPorts" + aim.Replace(" ", ""), $"{Kind(Front.Kind.Won)} and {Aim(aim)}",
                $"{aim} {(aim.Contains(" and ") ? "are" : "is")} taken. Smolak's convoys have nowhere left to put ashore.");
        }

        // One port of the two: a gain, not a failure.
        foreach ((string got, string other) in new[] { ("Nanta", "Isor"), ("Isor", "Nanta") })
        {
            Read("FrontPart" + got, $"{Kind(Front.Kind.Partial)} and {Front.LHeld(got)} and not {Front.LHeld(other)}",
                $"We have {got}, which leaves Smolak's convoys one port fewer. {other} held, and the Wehzeks are throwing everything " +
                $"they have left into it.");
        }

        // The aim missed, another city taken.
        string[] aims = { "Zille", "Auremina", "Isor and Nanta", "Isor", "Nanta" };
        foreach (string aim in aims)
        {
            foreach (string c in Front.Cities.Concat(WarFlags.RizianTowns).Where(c => !aim.Contains(c)))
            {
                Read("FrontOther" + aim.Replace(" ", "") + c.Replace(" ", ""),
                    $"{Kind(Front.Kind.Other)} and {Aim(aim)} and {Front.Last(k => Front.LGainedOnly(k, c))}",
                    Array.IndexOf(Front.Cities, c) >= 0
                        ? $"We came up short at {aim}, but {c} is in our hands. The Wehzeks were watching the wrong road."
                        : $"We missed {aim}, but {c} is back in our hands. The Wehzeks won't spend this winter warming themselves " +
                          $"in Rizian houses.");
            }

            Read("FrontOther" + aim.Replace(" ", ""), $"{Kind(Front.Kind.Other)} and {Aim(aim)}",
                $"We came up short at {aim}, but the army swept up ground and towns elsewhere while the Wehzeks guarded the wrong " +
                $"road.");
        }

        // A city lost: with the aim taken, with other gains, or with nothing gained.
        foreach (string c in Front.Cities.Concat(WarFlags.RizianTowns))
        {
            string id = c.Replace(" ", "");
            string lost = Front.Last(k => Front.LLostOnly(k, c));
            string where = Array.IndexOf(Front.Cities, c) >= 0 ? c : $"{c}, on our side of the border";
            Read("FrontWonLoss" + id, $"{Kind(Front.Kind.WonLoss)} and {lost}",
                $"We got what we marched for, only for a Wehzek counterattack to snatch {where}. Wraclawitz will spin it as a draw.");
            Read("FrontMixed" + id, $"{Kind(Front.Kind.Mixed)} and {lost}",
                $"We took ground in one sector, then lost {where}. Wherever our line runs thin, the Wehzeks hit back with a counterattack.");
            Read("FrontLost" + id, $"{Kind(Front.Kind.Lost)} and {lost}",
                $"A Wehzek counterattack cost us {where}. Every flare-up at home will be read in Wraclawitz as proof we are running " +
                $"out of breath.");
        }

        Read("FrontLossMany", Front.LastKind(Front.Kind.WonLoss, Front.Kind.Mixed, Front.Kind.Lost),
            "The Wehzeks counterattacked and pried back ground we had already won. Every disturbance at home will be read in Wraclawitz " +
            "as proof our strength is fading.");

        // Phase II took nothing and lost nothing.
        Read("FrontCityTwice", $"{Kind(Front.Kind.Missed)} and {Aim("Zille")}",
            "The Wehzek garrison held Zille city for a second time. Any trouble at home will be read in Wraclawitz as proof we " +
            "are losing our nerve.");
        Read("FrontHills", $"{Kind(Front.Kind.Missed)} and {Aim("Auremina")}",
            "We still hold Zille city, but the hills would not break. Our push on Auremina has stalled, and the Wehzeks are entrenching " +
            "above the mines.");
        foreach (string aim in new[] { "Isor and Nanta", "Isor", "Nanta" })
        {
            Read("FrontPortsHeld" + aim.Replace(" ", ""), $"{Kind(Front.Kind.Missed)} and {Aim(aim)}",
                $"We still hold Zille city and Auremina, but {aim} would not yield. The Wehzeks are digging themselves in along " +
                $"the coast.");
        }

        Read("FrontStill", Kind(Front.Kind.Missed),
            "The line has scarcely budged since the last attack. Both sides are digging deeper.");

        t.Line("Front", Narrator,
            "Before she sat, Lucita placed one last folder on the table, the seal of the war council facing up.",
            front.Concat(new[] { "FrontHold", "FrontHeld", "FrontNot", "FrontFree", "FrontStopped" }).ToArray(),
            condition: Declared, hooks: From(278, 956));
        t.Line("FrontHold", Lucita, first +
            "All quiet since you ordered the army to hold. Neither side is wasting the lull: both are digging in.\"",
            new[] { "FrontHugo" }, condition: AuditT45.FrontHolding);
        t.Line("FrontHeld", Lucita, first +
            "Our flag still flies over Zille city, and the Wehzeks haven't made a single move to take it back since the first " +
            "attack.\"",
            new[] { "FrontHugo" }, condition: AuditT45.FrontBeforeCity);
        t.Line("FrontNot", Lucita, first +
            "Zille city is still in the Wehzek garrison's grip. Every bout of unrest at home will be read in Wraclawitz as proof " +
            "our stamina is failing.\"", new[] { "FrontHugo" }, condition: AuditT45.FrontBeforeNoCity);
        t.Line("FrontFree", Lucita, first +
            "There is no front left to report. The last Wehzek garrisons have laid down their arms, and our flag flies over every " +
            "town in Zille.\"",
            new[] { "FrontHugo" }, condition: $"{AuditT45.Stopped} and {WarFlags.L(WarFlags.Liberated)}");
        t.Line("FrontStopped", Lucita, first +
            "The guns have held quiet since the fighting stopped. The Wehzeks are fortifying their side of the line, and we are " +
            "matching them shovel for shovel.\"",
            new[] { "FrontHugo" }, condition: $"{AuditT45.Stopped} and {WarFlags.LNot(WarFlags.Liberated)}");
        t.Line("FrontHugo", Hugo, "\"Then let us leave Wraclawitz nothing worth reading.\"", new[] { "#1288" });

        // [490] Titus: "...confirming Wehlen's suspicions, we would no doubt have an edge in securing the return of Zille."
        t.Variant("TitusEdge", 490, new[] { 1362 }, Declared, Titus,
            "\"Prove the organization guilty ourselves, Your Majesty, and we take the bombing clean out of Smolak's hands. His " +
            "envoys in Konstantium have been hammering on nothing else.\"", new[] { "#486" });

        // [520]/[526] "...granting us leverage in future Zille negotiations." There are no negotiations left, only the Alliance.
        t.Variant("Leverage520Stopped", 520, new[] { 519 }, AuditT45.Stopped, Romus,
            "\"Keep the investigation into Su Omina open. Konstantium needs to see we police our own house, whatever Smolak claims. " +
            "With Zille still unsettled, we need that credibility more than ever.\"", new[] { "#1184" });
        t.Variant("Leverage520", 520, new[] { 519 }, Active, Romus,
            "\"Keep the investigation into Su Omina open. Konstantium needs to see we police our own house, whatever Smolak claims. " +
            "With our army in Zille, we need that credibility more than ever.\"", new[] { "#1184" });
        t.Variant("Leverage526", 526, new[] { 529 }, Declared, Romus,
            "\"Pushing the Su Omina inquiry further makes one thing plain to the Alliance: this war is about Zille, not shielding " +
            "bombers.\"",
            new[] { "#533" });

        // [1251]/[1420] Hugo: "Our primary concern should be Wehlen's de-occupation of Zille..."
        const string hugoActive = "\"The army is already seeing Wehlen out of Zille. Prove Wehzek involvement in that bombing, " +
                                  "however, and we win the Alliance over into the bargain.\"";
        const string hugoOver = "\"No matter how Zille ended, Smolak still goes about telling the world we went to war to shelter " +
                                "bombers. Prove Wehzek hands were in that bombing, and we silence him for good.\"";
        t.Variant("Hugo1251", 1251, new[] { 469, 470, 1413 }, Active, Hugo, hugoActive, new[] { "#1421" });
        t.Variant("Hugo1251Over", 1251, new[] { 469, 470, 1413 }, Over, Hugo, hugoOver, new[] { "#1421" });
        t.Variant("Hugo1420", 1420, new[] { 468 }, Active, Hugo, hugoActive, new[] { "#1421" });
        t.Variant("Hugo1420Over", 1420, new[] { 468 }, Over, Hugo, hugoOver, new[] { "#1421" });

        // [583] Hugo on the Bludish/Derdian ban: "maintain amicable relations with Wehlen if our ultimate goal is to regain Zille",
        // then [775] "why we signed the agreement with Wiktor Smolak" and [579] "we must stay the course". Not after a declaration.
        t.Variant("BanCourse", 583, new[] { 782 }, Declared, Hugo,
            "\"Let us not lose our footing over this. Lift the ban while Zille is still unsettled, and Wraclawitz will run straight " +
            "to the Alliance crying that we flung our borders open to its enemies.\"", new[] { "#577", "#578", "BanCourse579", "#580" });
        t.Choice("BanCourse579", "\"Sound counsel, Uncle. We hold steady until Zille is settled.\"", new[] { "#606" });

        // [199] the resistance topic ("our preparations are well underway", "regain control of Zille from Wehlen's grasp"): after a
        // liberation every Zille city is ours, and the Turn 5 funding decision is hidden too
        Vanilla.Require(Security, 199, $"not ({WarFlags.LDeclared} and {WarFlags.L(WarFlags.Liberated)})");

        // [1306] Lucita on Reinhart's motive: "Sowing discord between Rizia and Wehlen..."
        t.Variant("Discord", 1306, new[] { 409, 413, 1305, 1308 }, Declared, Lucita,
            "\"Driving a wedge between Rizia and Wehlen. If that was the game, whoever played it has cost us a war in the north.\"",
            new[] { "#1310", "#1328", "#1330" });

        // [867] Hugo on the protesters: "...the peace and prosperity we've built for our people."
        t.Variant("Order", 867, new[] { 866, 961 }, Active, Hugo,
            "\"A pity they have so little gratitude for the order and prosperity we've built for our people. And to carry on like " +
            "this with our soldiers at the front.\"", new[] { "#898" });

        // [1540] "...beneath Rizia's peaceful exterior?"
        t.Variant("FlagWaving", 1540, new[] { 1523 }, Active, Romus,
            "\"Tell me plainly: are you really sure no resentment is festering under all this wartime flag-waving?\"", new[] { "#1541" });
        t.Register();
    }

    // ------------------------------------------------------------------ c328 the balcony at night

    private static void Balcony()
    {
        var t = new Talk(Briefing, "ZilleWar.SE.Brief.");

        // [664] "Amid this tranquil backdrop, I found a brief respite..." -> [666]
        // Neutral about the front (Lucita may say a moment later that it is quiet tonight).
        t.Line("North", "Player_Romus_Italic",
            "Far to the north, my soldiers were hunkering down for another night in the trenches. Out here on the balcony, nothing " +
            "broke the dark except the crickets.", new[] { "#666" }, condition: Active, hooks: From(664));

        // [680] Lucita: "Good evening, Your Majesty." -> the King's replies.
        t.Line("Quiet", Lucita,
            "\"Before you ask: the front is quiet tonight. I checked on my way up.\"",
            new[] { "#407", "#408", "#409" }, condition: $"{Active} and {AuditT45.HeldThisTurn}", hooks: From(680));
        t.Line("QuietFought", Lucita,
            "\"Before you ask: no fresh word from the front since this afternoon. I checked on my way up.\"",
            new[] { "#407", "#408", "#409" }, condition: $"{Active} and not ({AuditT45.HeldThisTurn})", hooks: From(680));
        t.Register();
    }
}
