using SuzerainModdingKit;
using static ZilleWar.Talk;
using static ZilleWar.SweepEarlyKit;

namespace ZilleWar;

/// <summary>
/// Turn 6 council and the world's reaction (EarlyT6 covers Wehlen's arbitration vote and the two-front warnings):
/// - the council meeting (c361): the King's opening quip, "the path of peace", Vina's "you decided to start a war" and the
///   "generous neighbor" image all know there is already a war in Zille;
/// - decisions: the Vendonesam expeditionary force, Su Omina's patrols and the superpower trade war windfall;
/// - the press: Geopolitico's "first armed conflict since Pales" is no longer true, the Herald's recruitment drive, Taddeus on
///   two wars, ATO and CSP on a second war in one year, and the Queen of Rumburg's congratulations.
/// </summary>
internal static class SweepEarlyT6Council
{
    private const string Council = "Rizia/Turn 6/A_CouncilMeeting";
    private const string Vina = "Vina Toras";

    public static void Register()
    {
        CouncilMeeting();
        Decisions();
        Press();
    }

    public static void OnStep()
    {
    }

    // ------------------------------------------------------------------ c361

    private static void CouncilMeeting()
    {
        var t = new Talk(Council, "ZilleWar.SE.Council.");

        // [59] "Good day everybody. I hope there's nothing too crazy to worry about today."
        t.Variant("Quip", 59, new[] { 18 }, Active, Romus,
            "\"Good day, everyone. Unless it comes off the front, please tell me nobody brought fresh madness to this table today.\"", new[] { "#243" });

        // [143] "Thank you, Mr. Esquibel, for helping us stay on the path of peace."
        t.Variant("OneWar", 143, new[] { 137 }, Active, Romus,
            "\"My thanks, Mr. Esquibel. One war at a time is about all this kingdom can stomach.\"", new[] { "#848" });

        // [690] Vina: "And I also know it was you who singlehandedly decided to start a war, Father."
        t.Variant("SecondWar", 690, new[] { 689 }, Active, Vina,
            "\"And I know you chose to start a second war all by yourself, Father. They haven't even finished burying the dead " +
            "in Brenas from the first.\"", new[] { "#698" });

        // [873] "Rizia is a generous neighbor that negotiates peaceful compromises. That's the image I want to project to the world."
        t.Variant("Image", 873, new[] { 871, 872 }, Declared, Romus,
            "\"A kingdom that draws the sword when it must, and makes peace wherever it can. That's the Rizia I want the world " +
            "to see.\"", new[] { "#875" });
        t.Register();
    }

    // ------------------------------------------------------------------ decisions

    private static void Decisions()
    {
        Decision("Turn06_Decision_VendonesamTroopRequest", o => !IsActive ? null : o.TrimEnd() +
            "\n\nThe general staff has lodged a written objection. With the northern army committed in Zille, the brief is blunt: " +
            "every division shipped to Vendonesam comes straight off the front.");
        Decision("Turn06_Decision_SuOminaDestabilization_PenaltyWarning", o => !IsActive ? null : o.TrimEnd() +
            " Since the war began, the patrols insist they are sweeping for Wehzek spies. Several of the men they have hauled " +
            "in turned out to be Rizian citizens who merely speak Wehzek.");
        Decision("Turn06_Decision_SuperpowerTradeWar_Penalty", o => !IsActive ? null : BeforeTag(o,
            "With a war in Zille draining the treasury, the windfall could hardly have landed at a better moment."));
    }

    // ------------------------------------------------------------------ press

    private static void Press()
    {
        News("Turn06_G_Decision_VendonesamTroopRequest_Troops", (s, _) => P(
            "By committing troops to fight on the side of Vendonesam's besieged Prince Consort, Rizia has thrown itself into its second " +
            "armed conflict this year, " + By(s,
                "while its northern army is still at war with Wehlen over Zille.",
                "only weeks after taking Zille from Wehlen by force.",
                "only weeks after its war with Wehlen over Zille ended without victory.",
                "only weeks after a war that left Zille divided along the line of contact."),
            "Whether Rizian troops can still salvage the situation for Rizia's traditional ally remains an open question, with " +
            "the Confederacy's position growing grimmer. At minimum, the deployment signals Rizia's commitment to GRACE, and, " +
            "as observers in Konstantium dryly note, a kingdom that has rediscovered its appetite for sending soldiers abroad."));

        AppendNews("Turn06_V_Decision_VendonesamTroopRequest_Troops", s => By(s,
            "All this while our sons are still dying in Zille. Tell us, Your Majesty: how many wars does one King need?",
            "Zille did not satisfy the Palace, it seems. The King has already lined up a fresh war for our sons.",
            "Zille taught the King nothing at all. Already he is packing our sons off to another war.",
            $"{Front.WehzekWords} {Front.Is(Front.Wehzek)} still trapped behind Smolak's line, and the King already wants a second " +
            $"war. Our sons never got to finish the first."));

        News("Turn06_RH_RecruitementDrive", (s, _) => P(
            "Citizens! Patriots!",
            By(s,
                "As you read this page, our gallant soldiers are fighting in Zille, yet more and more voices dare to question " +
                "Rizia's sovereignty.",
                "Our gallant troops have brought Zille home at last, yet ever more voices dare to question Rizia's sovereignty.",
                "Our brave men gave everything they had in Zille, yet ever more voices dare to question Rizia's sovereignty.") +
            " We at the Royal Herald urge every able-bodied man ready to stand for King and country to enlist at his local recruitment " +
            "bureau! Now is the hour to do our duty and ensure the realm can defend itself, wherever it is challenged.",
            "Service under the royal banner brings both honor and handsome pay. Veterans enjoy generous pensions, and anyone who " +
            "signs up within the next week will receive a substantial sign-up bonus calculated by age.",
            "Glovurius Axa Rizia!"));

        AppendNews("Turn06_RH_GeneralAzaroOnWar", _ =>
            "Asked about the war in Zille, the General was blunter still. \"Zille must be finished before Pales is begun,\" he told the " +
            "Herald. \"I served a king who tried to do too much at once. I would not see his son make the same mistake.\"",
            s => s == StActive);

        AppendReport("Turn06_ATO_CondemnsWar", s => AuditT6.ByP(s,
            "The statement notes that the Kingdom has started a second war this year while its army is still fighting Wehlen over " +
            "Zille. Several member states, it adds, are reviewing their arms sales to Rizia.",
            "The statement notes that Rizia has started a second war this year following its seizure of Zille from Wehlen. Several " +
            "member states, it adds, are reviewing their arms sales to the Kingdom.",
            "The statement notes that Rizia has started a second war this year following a conflict with Wehlen that left Zille " +
            "divided along an armistice line. Several member states, it adds, are reviewing their arms sales to the Kingdom.",
            "The statement notes that Rizia has started a second war this year after its failed campaign against Wehlen over Zille. " +
            "Several member states, it adds, are reviewing their arms sales to the Kingdom."));

        AppendReport("Turn06_CSP_CondemnsWar", s => By(s,
            "The CSP also renewed its demand that Rizia withdraw its forces from Zille, calling the Kingdom \"a danger to every " +
            "one of its neighbors.\"",
            "The CSP also reiterated that it does not recognize Rizian rule over Zille, calling the Kingdom \"a danger to every " +
            "one of its neighbors.\"",
            "The CSP called the Kingdom, which has now attacked two of its neighbors in a single year, \"a danger to every one " +
            "of them.\""));

        Report("Turn06_Rumburg_CongratulateRNCWin", (s, _) => P(
            "“Dear Romus,",
            "On behalf of the Kingdom of Rumburg, I would like to extend my official congratulations on the RNC's victory in your " +
            "elections. It warms my heart to see how much your people support you.",
            AuditT6.ByP(s,
                "Now do try to win the other matter as well. Rumburg's patience is considerable, but its oil is not free, and " +
                "neither, I am afraid, am I.",
                "And congratulations on Zille, of course. An election and a war in one season. Some would call that showing off. " +
                "I call it a good year.",
                "As for Zille, part of a province is better than none, I suppose. Do hold on to the part you have, my dear. Maps " +
                "are so tiresome to redraw.",
                "As for Zille, I am told it was not your fault. I am told a great many things.") + "”"));
    }
}
