using SuzerainModdingKit;
using static ZilleWar.Talk;
using static ZilleWar.SweepEarlyKit;

namespace ZilleWar;

/// <summary>
/// Turn 4 (after the AN) and Turn 5 diplomacy, money and the generals, in wartime (EarlyT5 covers the MITZ board, Hegel's
/// call, Cavette and the debrief):
/// - the Morella debrief (c327): Saltana's AN pledge comes with a wartime condition;
/// - decisions whose premise the war changes: energy prices, the RNC's campaign money, the Esqiris field, the Gasom stake,
///   Derdia's AN support, ATO clearance delays;
/// - the press: General Carlos Azaro's visits (Taddeus, the Lespian arms fair) and Valgsland's submarines.
/// </summary>
internal static class SweepEarlyT5Diplomacy
{
    private const string Feedback = "Rizia/Turn 5/EnT_MorellaNegotiationFeedback";
    private const string Esquibel = "Laurento Esquibel";

    public static void Register()
    {
        var t = new Talk(Feedback, "ZilleWar.SE.Dip.");
        // [507] "Ms. Saltana has pledged that she will speak in our favor if Zille is not returned to Rizia by the next AN."
        t.Variant("Pledge", 507, new[] { 505 }, Active, Esquibel,
            "\"Ms. Saltana has pledged to speak in our favor when the AN next convenes. On one condition, she says: that by then the " +
            "war has not spread beyond Zille.\"", new[] { "#630" });
        t.Register();

        Decisions();
        Press();
    }

    public static void OnStep()
    {
    }

    private static void Decisions()
    {
        Decision("Turn04_Decision_XinaConflictEndsEnergyDrops_Penalty", o => !IsActive ? null : o.TrimEnd() +
            " With a war already eating at the treasury, losing export income now hits the Crown's ledgers when every guilder " +
            "counts.");
        Decision("Turn05_Decision_RNCElectionFundRequest", o => !IsActive ? null : o.TrimEnd() +
            " In wartime, Baroness de Rava warns, foreign capitals will read a strong RNC showing as public backing for the war " +
            "itself; if the Crown does not claim the fight as ours, the RPP will gladly build its campaign around it.");
        Decision("Turn05_Decision_EsqirisFieldShutsDown_Penalty", o => !IsActive ? null : BeforeTag(o,
            "The army's fuel orders for the northern front have doubled since war was declared, leaving no slack to absorb a blow " +
            "like this."));
        Decision("Turn05_Decision_GasomInvestOffer", o => !IsActive ? null : o.TrimEnd() +
            " Better still, Sordish fuel would supply our northern army without coming near a single Wehzek port, a detail the " +
            "general staff was remarkably quick to underline.");
        Decision("Turn05_Decision_DerdiaANSupport", o => o.TrimEnd() + (IsActive && !Variables.GetBool(WarFlags.Ceasefire)
            ? " At war with us, Wehlen will lean hard on the committee to sink our claim, and Derdia's voice would carry more " +
              "weight than ever."
            : " The fighting in Zille may have stopped, but a hostile Wehlen will still lean hard on the committee to sink our " +
              "claim, and Derdia's voice would carry more weight than ever."));
        Decision("Turn05_Decision_WestTradeReduced_PenaltyWarning", o => !IsActive ? null : o.TrimEnd() +
            " Off the record, officials in the ATO capitals have dropped a polite hint: a kingdom at war over Zille should expect " +
            "every page of its paperwork to be read with unusual care.");
    }

    private static void Press()
    {
        News("Turn05_RH_CarlosVisitsTaddeus", (_, _) => P(
            "Welcome news from Cardesse-Montaklar: several years after the stroke that forced him from office, General Taddeus " +
            "Azaro has been discharged from the hospital to his family estate. Among those calling on him was General Carlos Robles " +
            "Azaro, who stepped away from the general staff for an afternoon to meet with him in private.",
            "Word has it the old soldier wanted a full briefing on the war in Zille, and the pair spent the afternoon poring over " +
            "a map of the northern front. As a decorated war hero and the sole survivor of the famed Battle of Ziqes, General " +
            "Carlos stands at the head of our army in a trying hour, and his steadying hand puts many Rizian minds at ease over " +
            "the kingdom's future security."),
            when: s => s == StActive);

        Report("Turn05_Montaklar_CarlosHomeVisit", (_, _) => P(
            "General Carlos Robles Azaro briefly left the general staff to visit the Azaro family estate in Cardesse-Montaklar, " +
            "where he met with General Taddeus Azaro, who is still recovering from his stroke.",
            "Sources indicate the two generals spent most of the visit discussing the war in Zille. Despite his fragile health, " +
            "General Taddeus remains influential in military affairs and reportedly offered advice on the Wehzek defenses he once " +
            "studied as King Valero's war councilor."),
            when: s => s == StActive);

        Report("Turn05_Montaklar_ArmsExhibitionInLespia", (_, _) => P(
            "General Carlos Azaro, accompanied by a select delegation, attended the Arms Industry and Equipment Exhibition at " +
            "the Canavi Exhibition Center in Lespia, where the latest advances in military technology were on display.",
            "The visit drew more attention than usual. With Rizia at war in Zille, Lespian manufacturers lined up to meet the " +
            "General, and he is said to have returned with a list of what can be delivered before the next offensive, and at what " +
            "price. His report for His Majesty is expected shortly."),
            when: s => s == StActive);
    }
}
