using SuzerainModdingKit;
using static ZilleWar.LK;

namespace ZilleWar;

/// <summary>
/// Rizian Royal Gold in the Turn 8 economy talk (c591). Vanilla only raises a wartime nationalization when the Pales war is
/// on, and argues it with Pales (ATO on Pales' side, Lespia supporting the Palesians). In a Zille war without the Pales war
/// Hugo raises it too, and the case is made with what the Zille war actually changed: the Auremina gold
/// (LateT8 "ZilleWar.Late_AureminaGold", Rusty's Turn 6 pledge), the war's bill, Arcasia's indifference to Smolak and what
/// Lespia did or did not do in the Strait of Kreleck. With both wars, the King's money lines count two wars.
/// A Herald piece follows a nationalization ordered in a Zille war.
/// </summary>
internal static class FinishGold
{
    private const string Conv = "Rizia/Turn 8/ECONOMY/ECONOMY Conversation";
    private const string Hugo = "Hugo Toras";
    private const string Laurento = "Laurento Esquibel";
    private const string R = Talk.Romus;
    private const string VarNews = "ZilleWar.Fin_RrgWarNews";

    private static readonly string NoPales = "Variable[\"RiziaDLC.Pales_War\"] ~= true";
    private static readonly string Zille = And(War, NoPales);
    private static readonly string ZilleOver = And(Zille, WarFlags.L(WarFlags.Over));
    private static readonly string ZilleOn = And(Zille, Ongoing);
    private static readonly string Two = WarFlags.L(WarFlags.TwoWars);
    private static string Gold(string v) => $"Variable[\"{LateT8.VarGold}\"] == \"{v}\"";
    private static readonly string NoGold = $"(Variable[\"{LateT8.VarGold}\"] == nil or Variable[\"{LateT8.VarGold}\"] == \"\")";
    private static readonly string Pledged = $"Variable[\"{SweepEarlyT6Home.VarRustyZilleGold}\"] == \"pledged\"";
    private static readonly string LespiaHelped = "((Variable[\"ZilleWar.Lever_Lespia\"] or 0) > 0 or Variable[\"ZilleWar.Lespia_StraitClosed\"] == true)";
    /// <summary>The strait was closed for nothing, on the strength of the Ramiro file (SupplyAlvarez FreeDeal / CFree): no bill was sent.</summary>
    private static readonly string LespiaFree = "(Variable[\"ZilleWar.Ramiro_ConfrontOutcome\"] == \"free\" and " +
        $"Variable[\"{SupplyWar.VarLespiaGasDeal}\"] ~= true and Variable[\"{SupplyWar.VarLespiaLease}\"] ~= true)";

    public static void Register()
    {
        Variables.Register(VarNews);

        var t = new Talk(Conv, "ZilleWar.Fin.Gold.");

        // Hugo raises it in a Zille war too (vanilla 279: Pales_War only).
        t.Logic("Open", new[] { "#281" }, condition: Zille, hooks: Talk.From(278));
        t.Variant("Powers", 283, new[] { 282 }, ZilleOver, Hugo,
            "\"Conveniently, the emergency powers claimed for the war in Zille have yet to be lifted. While they stand, the Crown " +
            "may nationalize any corporation we deem essential to the realm's defense and security.\"", new[] { "#286" });

        // The gold of Auremina.
        string[] menu = { "Ties", "#289", "#294" };
        t.Line("GoldRrg", Hugo,
            "\"All the more so now that we have handed his firm the Auremina concession. Our soldiers paid for that gold; Mr. " +
            "Montoro would happily dig it up and auction it to the highest bidder.\"",
            menu, condition: And(Zille, Gold("rrg")), hooks: Talk.From(286));
        t.Line("GoldCrown", Hugo,
            "\"The Crown already holds the Auremina mines, yet we lack the means to work them. The engineers, the pumps, the refinery " +
            "in Bronaz: Mr. Montoro holds all three.\"",
            menu, condition: And(Zille, Gold("crown")), hooks: Talk.From(286));
        t.Line("GoldSazon", Hugo,
            "\"House Sazon already holds the Auremina mines, while Mr. Montoro controls the pumps, the engineers, and the only " +
            "refinery in Rizia that can take Zille ore. Surely one of the two ought to answer to the Crown.\"",
            menu, condition: And(Zille, Gold("sazon")), hooks: Talk.From(286));
        t.Line("GoldPledge", Hugo,
            "\"Mr. Montoro wrote a check to the war chest and fancied he had bought first claim on the Auremina mines. If his " +
            "company belongs to the Crown, then so does that claim.\"",
            menu, condition: And(Zille, NoGold, Pledged), hooks: Talk.From(286));
        t.Line("GoldWar", Hugo,
            "\"Our soldiers fight for Zille, and every week Mr. Montoro ships his gold out of Bronaz, straight into vaults in " +
            "Arcasia. Not a single ounce has touched our war chest.\"",
            menu, condition: And(ZilleOn, NoGold, $"not ({Pledged})"), hooks: Talk.From(286));
        t.Line("GoldBill", Hugo,
            "\"The rest of us are still paying for Zille. Mr. Montoro, curiously, has escaped the bill.\"",
            menu, condition: And(ZilleOver, NoGold, $"not ({Pledged})"), hooks: Talk.From(286));

        // The case against Montoro: Arcasia has no quarrel with us over Zille; Lespia is the question.
        t.Variant("Ties", 287, new[] { 286 }, Zille, R,
            "\"Rusty's ties to Arcasia are no secret. And not one of you at this table can tell me where his gold went while we " +
            "were footing the bill for Zille.\"",
            new[] { "Laurento" });
        t.Line("Laurento", Laurento,
            "\"In fairness, Your Majesty, Arcasia wastes no love on President Smolak. If anything, Walker would applaud seeing " +
            "Wehlen humbled. Mr. Montoro's Arcasian friends are bankers, not spies.\"",
            Cat(C("Lespia"), C("LespiaFree"), C("Quiet")));
        Councilor(t, "Lespia",
            "\"Bankers or not, Lespia is Arcasia's lapdog, and everyone here knows it. They shut the Strait of Kreleck for us, " +
            "then charged us for the privilege. I'd rather lock Montoro's gold in our vaults than see Mr. Alvarez come asking " +
            "for it next.\"",
            new[] { "#310" }, condition: And(LespiaHelped, $"not {LespiaFree}"));
        Councilor(t, "LespiaFree",
            "\"Bankers or not, Lespia is Arcasia's lapdog, and everyone here knows it. They only shut the Strait of Kreleck for " +
            "us because we held Mr. Ramiro's file over them. I'd rather lock Montoro's gold in our vaults than see Mr. Alvarez " +
            "come asking for it next.\"",
            new[] { "#310" }, condition: And(LespiaHelped, LespiaFree));
        Councilor(t, "Quiet",
            "\"Bankers or not, Lespia is Arcasia's lapdog, and they haven't lifted a finger for us in Zille. Montoro has friends " +
            "in both capitals. I'd rather see his gold locked tight in our vaults.\"",
            new[] { "#310" }, condition: $"not ({LespiaHelped}) and (Variable[\"ZilleWar.Lever_Lespia\"] or 0) == 0");

        // Paying for the war: after it, or for two of them.
        t.Variant("PayOver", 288, new[] { 290 }, ZilleOver, R, "\"The war in Zille has to be paid for. Rusty Montoro might as " +
                                                               "well pick up the tab.\"", C("Funds"));
        t.Variant("PayTwo", 288, new[] { 290 }, Two, R, "\"Two wars bleed a treasury dry. To keep funding both, we may have no " +
                                                        "choice.\"", new[] { "#307" });
        Councilor(t, "Funds",
            "\"I'm glad you raised this, Your Grace. The war in Zille stripped our arsenals bare, and the funds from nationalization " +
            "would help refill them.\"",
            new[] { "#308" });
        t.Variant("CanOver", 292, new[] { 291 }, ZilleOver, R, "\"The Crown can pay for Zille without going to such lengths.\"", new[] { "#299" });
        t.Variant("CanTwo", 292, new[] { 291 }, Two, R, "\"The Crown can fund both wars without going to such extremes.\"", new[] { "#299" });

        // "We can't afford to pull people from the front lines" once the guns in Zille are quiet.
        Swap(t, Conv, "Manpower", 342, new[] { 330, 333 }, R, new S(
            Lib: "\"That takes manpower I cannot spare. We need every soldier we have to hold Zille.\"",
            Part: "\"That takes manpower I cannot spare. We need every man we have holding the line in Zille.\"",
            Lost: "\"And pull the manpower from where? The army still hasn't recovered from Zille.\""),
            new[] { "#346" }, when: NoPales);
        t.Register();
    }

    public static void OnStep()
    {
        if (!Variables.GetBool(WarFlags.Declared) || Variables.GetBool(VarNews) || Variables.GetBool("RiziaDLC.Pales_War") ||
            !Variables.GetBool("RiziaDLC.NationalizeRRG_War") ||
            !(Variables.GetBool("RiziaDLC.Decision_Turn08_RRGNationalization_ByForce") || Variables.GetBool("RiziaDLC.Decision_Turn08_RRGNationalization_ByCash")))
        {
            return;
        }

        Variables.Set(VarNews, true);
        bool active = WarFlow.AtWar;
        string gold = Variables.GetString(LateT8.VarGold);
        string mines = gold switch
        {
            "rrg" => "With the takeover, the Auremina concession granted to the company only weeks ago now returns straight to " +
                     "the Crown.",
            "crown" => "Since the Auremina mines already rest in royal hands, the Crown now commands the whole chain, from the " +
                       "pits of Zille to the refinery in Bronaz.",
            "sazon" => "House Sazon, which operates the Auremina mines, is said to be watching the takeover closely: the company's " +
                       "Bronaz refinery remains the only one in the realm able to handle Zille ore.",
            _ => active
                ? "According to Treasury officials, the company's proceeds will go first to sustain the war effort in Zille."
                : "According to Treasury officials, the company's proceeds will go first toward settling the bills left by the " +
                  "war in Zille.",
        };
        NewsWire.Publish("Fin_RrgWar", "RH", active ? "Royal Gold Goes to War" : "Royal Gold to Pay the War's Bills", NewsWire.P(
            "In a decisive stroke, the Crown has brought Rizian Royal Gold fully under state control, the Palace confirmed, invoking " +
            "the emergency powers assumed when the war in Zille began. " + mines,
            "\"Gold dug from Rizian soil will pay for Rizian soldiers,\" a Palace spokesman told the Herald. Bankers in Thornbourgh and in Arcasia " +
            "were less enthusiastic, and RRG bonds lost a third of their value by the end of the day."));
    }
}
