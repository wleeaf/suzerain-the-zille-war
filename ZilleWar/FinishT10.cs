using static ZilleWar.LK;

namespace ZilleWar;

/// <summary>
/// Turn 10, read line by line (the large conversations: reform talks, the three house conversations, the houses' gathering,
/// the Prime Minister's Zille report, the domestic affairs desk) for what the earlier sweep left:
/// - generic war lines that vanilla only plays in the Pales war also play while the Zille war is still fought
///   (the Azaros' stretched army, "we have a war to win", Valenqiris' patience, Taddeus leaving the front);
/// - Rusty's tobacco farm in Zille follows who got the Auremina mines and which side of the line his land is on;
/// - the new government's Zille report and the domestic desk remember that Zille came back by force, and its gold;
/// - the Prime Minister's election brief tells a ceasefire line or a lost war from a lost negotiation.
/// Manus Sazon's Turn 10 lines are in <see cref="FinishManus"/>.
/// </summary>
internal static class FinishT10
{
    private const string Reform = "Rizia/Turn 10/REFORM TALKS/REFORM TALKS Conversation";
    private const string Toras = "Rizia/Turn 10/DEFAULT GATHERING SCENE/DEFAULT HOUSE TORAS CONVO";
    private const string Azaro = "Rizia/Turn 10/DEFAULT GATHERING SCENE/DEFAULT HOUSE AZARO CONVO";
    private const string Gather = "Rizia/Turn 10/HOUSES GATHER/HOUSES GATHER Conversation";
    private const string ZilleBranch = "Rizia/Turn 10/Zille_Reform_Branch/Zille_Reform_Branch Conversation";
    private const string Domestic = "Rizia/Turn 10/Domestic Affairs/Domestic Affairs Conversation";
    private const string Elections = "Rizia/Turn 10/Election_Issues/Election_Issues Conversation";

    private static string ZilleOnly => EarlyT7.ZilleOnly;

    public static void Register()
    {
        // Still fighting in Zille: vanilla's Pales-only war lines.
        var rf = new Talk(Reform, "ZilleWar.Fin.Reform10.");
        EarlyT7.Widen(rf, "Frontlines46", 42, 46, And(ZilleOnly, "Variable[\"RiziaDLC.Lucita_Arrested\"] ~= true")); // "I did not leave the frontlines..."
        rf.Register();

        var to = new Talk(Toras, "ZilleWar.Fin.Toras10.");
        EarlyT7.Widen(to, "WarToWin136", 137, 136, ZilleOnly);  // "We have a war to win, after all."
        EarlyT7.Widen(to, "Effort535", 531, 535, ZilleOnly);    // "Of course, we still support the war effort."
        EarlyT7.Widen(to, "Patience594", 590, 594, ZilleOnly);  // "Their patience with the war has begun to wear quite thin."
        to.Register();

        var az = new Talk(Azaro, "ZilleWar.Fin.Azaro10.");
        EarlyT7.Widen(az, "WinWar95", 92, 95, ZilleOnly);       // "I will be once we win the war."
        EarlyT7.Widen(az, "Embroiled131", 132, 131, ZilleOnly); // "with most of our house embroiled in the war"
        EarlyT7.Widen(az, "Embroiled196", 193, 196, ZilleOnly);
        EarlyT7.Widen(az, "Strain399", 396, 399, ZilleOnly);    // "The war continues to strain resources"
        az.Register();

        // Rusty's tobacco farm in Zille (the gift to the Queen Mother).
        var g = new Talk(Gather, "ZilleWar.Fin.Gather10.");
        string gold = $"Variable[\"{LateT8.VarGold}\"]";
        g.Variant("FarmCrown", 694, new[] { 691 }, And(Lib, $"{gold} == \"crown\""), "Russello Montoro",
            "\"Yeah. Once the Crown hung onto the Auremina pits for itself, I snapped up the ground around them instead. Mostly " +
            "mined out, sure, but work that soil a little and it'll farm like a dream.\"",
            new[] { "#700" });
        g.Variant("FarmSazon", 694, new[] { 691 }, And(Lib, $"{gold} == \"sazon\""), "Russello Montoro",
            "\"Yeah. The Sazons walked off with the Auremina pits, so I snapped up the ground around them instead. Mostly mined " +
            "out, sure, but work that soil a little and it'll farm like a dream.\"",
            new[] { "#700" });
        Swap(g, Gather, "Farm", 699, new[] { 698 }, "Russello Montoro", new S(
            Part: "\"Yeah. A patch of RRG's old land wound up on our side of the armistice line. Mined dry, all of it, but it's " +
                  "just the ticket for farming.\"",
            PartBorder: "\"Yeah. A patch of RRG's old land fell on our side of the new border. Mined dry, all of it, but it's " +
                        "just the ticket for farming.\"",
            Lost: "\"Yeah. Turns out the Wehzek colonel running Zille now has the exact same appetite for Rizian money as the " +
                  "last one. Got back a patch of old RRG land: mined dry, all of it, but prime for farming.\""),
            new[] { "#700" });
        g.Register();

        // The new government's report on Zille's elections: Zille came back at the point of a bayonet.
        var z = new Talk(ZilleBranch, "ZilleWar.Fin.ZilleRef10.");
        Swap(z, ZilleBranch, "SayManus", 6, new[] { 5 }, "Manus Sazon", new S(Lib:
            "\"Still, we took Zille back by force of arms, and many there feel their future was settled without them. Placing " +
            "some of the polling stations inside buildings our own artillery shelled during the war does nothing to win their " +
            "trust.\""),
            new[] { "#8" });
        Swap(z, ZilleBranch, "SayDaria", 46, new[] { 42 }, "Daria de Rava", new S(Lib:
            "\"That said, our bayonets brought Zille home, not its voters. Plenty of Zilleans resent having no say in the matter, " +
            "and we are meeting some resistance.\""),
            new[] { "#8" });
        Swap(z, ZilleBranch, "SayAdarfo", 47, new[] { 7 }, "Adarfo Sotelato", new S(Lib:
            "\"Yet nobody bothered asking the people of Zille a single word. First an army marched in, and now we drop a ballot " +
            "in their laps. You can imagine the welcome.\""),
            new[] { "#8" });
        // Vanilla [5], [42] and [7] describe a finished reintegration; before and without a liberation the war's registers are in pieces.
        // ([3] and [4] need the referendum won, which a war game never has.)
        Swap(z, ZilleBranch, "RollsManus", 5, new[] { 40 }, "Manus Sazon", S.NotLib(
            "\"The war tore Zille's registers to shreds, and we are piecing the voter rolls together from whatever survived. Signing " +
            "voters up is slow going, yet those who come forward are casting ballots in strong numbers.\""),
            new[] { "#6" });
        Swap(z, ZilleBranch, "RollsDaria", 42, new[] { 44 }, "Daria de Rava", S.NotLib(
            "\"The war wrecked Zille's registers, leaving the commission to reconstruct the voter rolls from whatever survived. " +
            "Registration moves at a crawl, though the citizens who step forward are turning out in solid numbers.\""),
            new[] { "#46" });
        Swap(z, ZilleBranch, "RollsAdarfo", 7, new[] { 45 }, "Adarfo Sotelato", S.NotLib(
            "\"The war smashed Zille's registers to bits, so the commission is scraping together voter rolls from whatever survived. " +
            "Getting names down is slow work, but the people who step forward are turning out in droves.\""),
            new[] { "#47" });
        z.Register();

        // The Prime Minister's election brief: vanilla's "losing Zille" is a lost negotiation; after a war it is a ceasefire line
        // or a lost war. "also" versions follow the Pales update.
        var e = new Talk(Elections, "ZilleWar.Fin.Election10.");
        // Part may hold Zille city alone or with any of Auremina, Isor and Nanta, so no share of the province is named; after a
        // signed border treaty it is a border, not an armistice line (and the Aure term can leave nothing on the far side of it).
        const string manusPart = "The Zille armistice has {0}given voters a rallying cry. Holding part of a province while the " +
                                 "rest sits behind the line has left many asking if the price was ever worth paying.";
        const string manusBorder = "The Zille border treaty has {0}given voters a rallying cry, and many are asking whether it " +
                                   "was worth what we paid.";
        const string manusLost = "Losing the war for Zille has {0}rallied voters against the status quo. Deepening frustration " +
                                 "and anger with the current leadership have left people hungry for change.";
        const string manusLib = "Zille's return has {0}rallied voters at the polls, with many questioning why the Crown never " +
                                "once asked what they wanted.";
        const string dariaPart = "This unfinished war in Zille has {0}mobilized the electorate. Voters wanted either a victory " +
                                 "or a proper peace. Instead, they were handed a line of trenches.";
        const string dariaBorder = "The border in Zille has {0}mobilized the electorate. Voters hoped for a clean victory or a " +
                                   "settled peace, and received a border with a treaty to hold it in place.";
        const string dariaLost = "Our defeat in Zille has {0}mobilized the electorate, and not in our favor. Frustration with " +
                                 "the current leadership has curdled into open anger, and voters are looking for a change.";
        const string dariaLib = "The return of Zille has {0}stirred the electorate, though pride in the victory is knotted tight " +
                                "with anger over what it cost us.";
        const string adarfoPart = "That armistice in Zille has {0}fired up the voters. Their sons died for part of a province, " +
                                  "and they want to know who sat back and decided that was good enough.";
        const string adarfoBorder = "That border treaty in Zille has {0}fired up the voters. Their sons died for that border, " +
                                    "and they want to know who got to decide where it runs.";
        // lost: Zille city is Wehzek, but the army may still hold Auremina, Isor or Nanta
        const string adarfoLostAll = "That lost war in Zille has {0}brought voters out in fury. Their sons died for nothing, and " +
                                     "nobody in this country is confused about whose war it was.";
        const string adarfoLostSome = "That lost war in Zille has {0}brought voters out in fury. Their sons are in the ground, " +
                                      "the Wehzek flag still hangs over Zille city, and nobody is confused about whose war it " +
                                      "was.";
        const string adarfoLib = "Zille's return has {0}fired up the voters. It was their sons who won it back, and they're wondering " +
                                 "whether the Crown will ever bother to thank them.";
        string noneHeld = And($"not ({WarFlags.L(ZilleOperation.CapturedVar("Auremina"))})", $"not ({WarFlags.L(ZilleOperation.CapturedVar("Isor"))})",
            $"not ({WarFlags.L(ZilleOperation.CapturedVar("Nanta"))})");
        string Q(string text, string a) => "\"" + string.Format(text, a) + "\"";

        // the loss branch ([157], ZilleReturn_Success false): a divided or lost war
        foreach ((string name, int entry, int parent, string speaker, bool also, string part, string border, string lost) in new[]
                 {
                     ("Manus", 156, 171, "Manus Sazon", false, manusPart, manusBorder, manusLost),
                     ("ManusAlso", 172, 170, "Manus Sazon", true, manusPart, manusBorder, manusLost),
                     ("Daria", 163, 175, "Daria de Rava", false, dariaPart, dariaBorder, dariaLost),
                     ("DariaAlso", 176, 174, "Daria de Rava", true, dariaPart, dariaBorder, dariaLost),
                     ("Adarfo", 164, 167, "Adarfo Sotelato", false, adarfoPart, adarfoBorder, null),
                     ("AdarfoAlso", 168, 166, "Adarfo Sotelato", true, adarfoPart, adarfoBorder, null),
                 })
        {
            string a = also ? "also " : string.Empty;
            Swap(e, Elections, name, entry, new[] { parent }, speaker,
                new S(Part: Q(part, a), PartBorder: Q(border, a), Lost: lost == null ? null : Q(lost, a)), new[] { "#177" });
            if (lost == null)
            {
                Swap(e, Elections, name + "N", entry, new[] { parent }, speaker, new S(Lost: Q(adarfoLostAll, a)), new[] { "#177" }, when: noneHeld);
                Swap(e, Elections, name + "S", entry, new[] { parent }, speaker, new S(Lost: Q(adarfoLostSome, a)), new[] { "#177" },
                    when: $"not ({noneHeld})");
            }
        }

        // the return branch ([142], ZilleReturn_Success true, set by a liberation): Zille came back by force
        foreach ((string name, int entry, int parent, string speaker, bool also, string lib) in new[]
                 {
                     ("Manus_Ret", 81, 146, "Manus Sazon", false, manusLib),
                     ("ManusAlso_Ret", 147, 145, "Manus Sazon", true, manusLib),
                     ("Daria_Ret", 88, 150, "Daria de Rava", false, dariaLib),
                     ("DariaAlso_Ret", 151, 149, "Daria de Rava", true, dariaLib),
                     ("Adarfo_Ret", 89, 154, "Adarfo Sotelato", false, adarfoLib),
                     ("AdarfoAlso_Ret", 155, 153, "Adarfo Sotelato", true, adarfoLib),
                 })
        {
            Swap(e, Elections, name, entry, new[] { parent }, speaker, new S(Lib: Q(lib, also ? "also " : string.Empty)), new[] { "#177" });
        }

        e.Register();

        // The domestic desk: Zille's resources are the Auremina gold the Wehzeks flooded before they left.
        var d = new Talk(Domestic, "ZilleWar.Fin.Domestic10.");
        Swap(d, Domestic, "Gold", 631, new[] { 629 }, Talk.Narrator, new S(Lib:
            "\"And none of that counts the gold waiting in the Auremina hills. Before they pulled out, the Wehzeks flooded the " +
            "pits, and the engineers are only just getting the last of them pumped dry.\""),
            new[] { "#190" });
        d.Register();
    }
}
