using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;
using static ZilleWar.SweepEarlyKit;

namespace ZilleWar;

/// <summary>
/// Sweep of Turns 4 to 6: everything the Zille war changes that the first pass (EarlyT4/T5/T6) left out.
/// Conversations are split by scene into SweepEarly*.cs; shared helpers live in <see cref="SweepEarlyKit"/>. This file keeps
/// what belongs to no single scene:
/// - the Turn 4 newspaper, printed after the declaration at the AN, whose Pales and welfare stories still speak of peace;
/// - the Turn 5 election campaign (endorsements, closing rallies) held while the war is fought, and a campaign report.
/// </summary>
internal static class SweepEarly
{
    private const string ReportCampaign = "ZilleWar.SE_Report_WarCampaign";

    /// <summary>Called once from OnInitializeMelon: register variables, conversations, injections and vanilla edits.</summary>
    public static void Register()
    {
        Variables.Register(ReportCampaign);

        Run("religion", SweepEarlyReligion.Register);
        Run("t5 family", SweepEarlyT5Family.Register);
        Run("t5 security", SweepEarlyT5Security.Register);
        Run("t5 diplomacy", SweepEarlyT5Diplomacy.Register);
        Run("t6 council", SweepEarlyT6Council.Register);
        Run("t6 home", SweepEarlyT6Home.Register);
        Run("t6 personal", SweepEarlyT6Personal.Register);
        Run("t6 war", SweepEarlyT6War.Register);

        TurnFourPaper();
        ElectionPaper();
    }

    /// <summary>Called at the start of every Rizia story step, after WarFlags.Sync and Vanilla.Apply.</summary>
    public static void OnStep()
    {
        if (!GameState.IsCurrentStoryPack(SuzerainStoryPackInfo.Rizia))
        {
            return;
        }

        Run("religion step", SweepEarlyReligion.OnStep);
        Run("t5 family step", SweepEarlyT5Family.OnStep);
        Run("t5 security step", SweepEarlyT5Security.OnStep);
        Run("t5 diplomacy step", SweepEarlyT5Diplomacy.OnStep);
        Run("t6 council step", SweepEarlyT6Council.OnStep);
        Run("t6 home step", SweepEarlyT6Home.OnStep);
        Run("t6 personal step", SweepEarlyT6Personal.OnStep);
        Run("t6 war step", SweepEarlyT6War.OnStep);
        Run("press", ApplyPress);
        Run("decisions", ApplyDecisions);
        Run("campaign report", CampaignReport);
    }

    private static void Run(string what, Action a)
    {
        try
        {
            a();
        }
        catch (Exception ex)
        {
            Core.Log.Error($"SweepEarly {what} failed: {ex}");
        }
    }

    // ------------------------------------------------------------------ the Turn 4 newspaper

    /// <summary>
    /// The Turn 4 paper comes out after the AN session, in the same edition as the declaration of war. The stories filed
    /// before Konstantium (the Aureus arbitration, the Pales deal, the blockade, the welfare promise) learn what happened at
    /// the end of the turn.
    /// </summary>
    private static void TurnFourPaper()
    {
        News("Turn04_RH_Arbitration", (_, _) => P(
            "Rizia has shown the world what respect for international law looks like. The Kingdom has officially entered AN arbitration " +
            "over the contested Aureus gas field, where the Crown shares a claim with the Grand Duchy of Pales.",
            "Both nations will lay out their cases over the coming months, and the Crown looks ahead with firm confidence. Strong " +
            "historical, geographical, and legal evidence stands squarely behind Rizia's position. Analysts already note that " +
            "a ruling in our favor could bring fresh economic prosperity and reliable energy stability across the Kingdom.",
            "Foreign critics eager to accuse His Majesty of choosing the sword over the courtroom ought to study the record. When " +
            "Aureus offered a fair hearing, the Crown sent its lawyers to Konstantium. When the Zille lease ran out and Wehlen " +
            "stood before the whole Alliance and refused to return it, the Crown had no courtroom left. May wisdom, fairness, " +
            "and justice carry the day in both."));

        News("Turn04_RH_PalesDeal", (_, _) => P(
            "Statesmanship has won the day. Following private talks between His Majesty King Romus and Duke Axel Reinhart, the " +
            "royal government announced today that Rizia and the Grand Duchy of Pales have struck an agreement over the disputed " +
            "Aureus gas field, a decisive triumph for diplomacy and regional stability.",
            "The exact terms remain under wraps for now. What matters is plain enough: a quarrel between our two nations that " +
            "might have turned ugly has been settled with unmistakable Toras grace. Better still, the Kingdom's southern border " +
            "now lies quiet at the exact hour our soldiers are needed in the north."));

        News("Turn04_G_RiziaPales_GasDeal", (_, _) => P(
            "Rizia and Pales have narrowly sidestepped a gas dispute that looked ready to boil over, sources tell Geopolitico.",
            "Political analysts braced for a clash once Rizia contested the Grand Duchy's claim to Aureus, a newly discovered " +
            "undersea gas field. Yet behind closed doors, King Romus Toras and Palesian leader Duke Axel Reinhart appear to have " +
            "hammered out an agreement on their own, bypassing third-party arbitration altogether.",
            "Bad blood has lingered between the Kingdom of Rizia and the Grand Duchy of Pales since Rizia's failed military campaign " +
            "to retake its neighbor 30 years ago. At first, the accord looked like a welcome turn toward peace. In Konstantium, " +
            "the timing now reads far more coldly: days after sealing the deal, King Romus declared war on Wehlen, and a quiet " +
            "southern border was precisely what he needed."));

        News("Turn04_G_RiziaPales_NavalBlockade", (_, _) => P(
            "A gas standoff between Rizia and Pales is threatening to spill into open violence.",
            "Once the Grand Duchy staked a claim to Aureus, a major undersea natural gas field sitting roughly between the two " +
            "countries, the Rizian government answered with warships. Naval reinforcements moved to seal off the field before " +
            "the Palesians could begin exploratory drilling.",
            "Scant goodwill has survived between the Kingdom of Rizia and the Grand Duchy of Pales since Rizia's failed military " +
            "bid to retake its neighbor 30 years ago. One spark could easily reignite those old hostilities, especially now that " +
            "the same Rizian navy is fighting Wehlen in the north. Naval observers in Konstantium doubt King Romus can keep ships " +
            "pinned at Aureus and off the Zille coast for long. Expect further updates as the crisis unfolds."));

        News("Turn04_V_Decision_WelfareProtest_PromisesMade", (_, _) => P(
            "Faced with tens of thousands shouting outside the Monqiz Palace gates, King Romus finally bent. He pledged higher " +
            "spending on healthcare and education, promising swift improvements to our welfare system.",
            "Barely days later, that same King declared war on Wehlen. Wars always raid hospital budgets first, and the protest " +
            "leaders who left the palace gates hopeful are already asking whether his promise made it back from Konstantium.",
            "The Voice of Rizia intends to hold His Majesty to his word. We will watch every guilder and report plainly whether " +
            "it buys clinics and classrooms or shells for the guns in Zille."));
    }

    // ------------------------------------------------------------------ the Turn 5 election in wartime

    private static void ElectionPaper()
    {
        News("Turn05_RH_ElectionEndorsement", (s, _) => P(
            "Dear Royal Herald readers,",
            "Rizia faces a testing hour. " +
            By(s, "As this edition goes to press, our sons are fighting in Zille.",
                "Our sons have brought Zille home, and paid a steep price for it.",
                "Our sons marched into Zille, and not all of them returned.") +
            " Only the grace of our blessed Rizian monarchy keeps this realm upright in times like these. That is why this year, " +
            "more than any before it, the Rizian National Coalition must take the helm in your provincial councils and the House " +
            "of Delegates.",
            "No other party can be trusted to defend the customs and values that built this kingdom, to back our soldiers without " +
            "flinching, and to protect both hardworking landowners and the commoners whose livelihoods rest with them. The RNC " +
            "stands squarely in the tradition of the Rubaz dynasty, keeping the pillars of Rizian life unbroken when reckless " +
            "voices clamor for upheaval.",
            By(s, "A House that bickers in wartime hands Wraclawitz a gift.",
                "Zille is ours again. Now it takes steady hands to govern it.",
                "A House that bickers in hard days hands Wraclawitz a gift.") +
            " With full conviction, The Royal Herald endorses the Rizian National Coalition for this year's provincial elections " +
            "and the House of Delegates. Cast your ballot for them, for our soldiers, and for the Kingdom."));

        News("Turn05_V_ElectionEndorsement", (s, _) => P(
            "At long last, the Voice of Rizia gets to put its name behind a party in the Rizian provincial council elections. " +
            "Nobody reading these pages will fall out of their chair at our pick: cast your vote for the Rizian People's Party.",
            "Credit where it is due: King Romus has passed a few progressive measures in recent years, including letting this " +
            "very paper go to print. Do not mistake that for palace charity. It happened because the RPP stood in Porte Drazon " +
            "and forced the Crown to hear the ordinary Rizian. This election is our chance to turn that murmur into a roar no " +
            "palace wall can drown out.",
            By(s,
                "Yes, we are at war. That is no excuse to stay home; it is the sharpest reason to vote. The House of Delegates " +
                "may be the last room in Rizia where anyone dares ask how long the war in Zille will drag on, how many more trains " +
                "roll north, and whose pockets pay for them. The RNC will stay quiet. The RPP will ask.",
                "The guns in Zille are quiet, and the Palace wants to treat that victory as a blank ballot for the King. It is " +
                "nothing of the kind. Someone must still ask what it cost and who pays the bill. The RNC will not ask. The RPP " +
                "will.",
                "The war in Zille is finished, and we did not win it. Someone has to ask how a war declared " +
                AnDeclaration.Route("from a podium in Konstantium", "from a palace balcony") +
                " came to this, and who gets stuck paying for it. The RNC will keep quiet. The RPP will ask.",
                "The guns in Zille fell quiet along a line drawn across the region. The Palace will parade the city of Zille as " +
                "a triumph; the families left on the wrong side of the wire have another name for it. Someone has to ask what " +
                "a piece of a province cost, and who pays the tab. The RNC will stay silent. The RPP will ask."),
            "If every reader holding this paper walks into a polling booth, we could even win a House of Delegates majority for " +
            "the first time in history.",
            "Make it count: vote RPP in '55!"));

        News("Turn05_RH_ElectionCampaignEnd", (s, _) => P(
            "The campaign trail has reached its final curtain as millions of Rizians prepare to do their democratic duty at the " +
            "polls. Both the RNC and the RPP staged mass closing rallies, yet nothing rivaled the RNC's traditional pre-election " +
            "gathering in Monqiz, where hundreds of thousands of supporters packed the city.",
            By(s,
                "Many in the crowd arrived with the names of sons and brothers fighting in Zille pinned to their coats. Before " +
                "RNC leader Daria de Rava took the stage, the entire square stood hushed for a full minute in honor of the fallen.",
                "The gathering swiftly turned into a victory celebration for Zille. Wounded veterans of the campaign sat in the " +
                "front rows, drawing a roaring standing ovation that outlasted every speech.",
                "Before RNC leader Daria de Rava climbed to the stage, a solemn silence held the entire square for a full minute " +
                "in memory of the soldiers who never came home from Zille."),
            "The Royal Herald stands firmly behind the King's party, and we have every confidence that the people of Rizia will " +
            "choose wisely at the ballot box."));

        News("Turn05_V_ElectionCampaignEnd", (s, _) => P(
            "The banners are coming down and the speeches are over. Both the RNC and the RPP have closed their campaigns as Rizia " +
            "heads to the polls.",
            By(s,
                "The whole race played out beneath the shadow of the war in Zille. RNC speakers draped themselves in the flag, " +
                "while RPP candidates who dared ask what this war is costing were shouted down as defeatists at their own rallies.",
                "Victory in Zille bathed the campaign in triumph, and the RNC milked every drop of it, strutting as though our " +
                "soldiers had marched north for a party badge rather than for Rizia.",
                "The shadow of what happened in Zille hung over every stump speech, and RNC candidates bent over backwards to " +
                "change the subject."),
            "We at the Voice of Rizia would like to congratulate the RPP on a successful campaign that brought inspiration and hope " +
            "for change to millions across the country, whatever the end result may be. We also hope the election will be held " +
            "fairly, that the Crown will respect the democratic result, and that nobody will be called a traitor for the way they voted."));

        // Election day, Turn 6: the papers go to print with the soldiers' ballots in mind.
        AppendNews("Turn06_RH_ElectionDay", s => By(s,
            "Even near the gunfire in Zille, duty calls at the ballot box. Special polling stations behind the lines let soldiers " +
            "of the northern army vote between front-line shifts, with their ballots due to be flown to Porte Drazon in sealed " +
            "sacks, the Herald is told.",
            "In Porte Drazon, veterans of the Zille campaign, many still wearing their uniforms, stood among the very first in " +
            "line, greeted by cheers along the queue as they stepped to the front.",
            "Across Brenas, polling stations reserved places of honor for the grieving families of soldiers who gave their lives " +
            "in Zille."));
        AppendNews("Turn06_V_ElectionDay", s => By(s,
            "Do not forget the men stuck in a trench outside Zille who cannot stand in a polling queue today. Cast your ballot " +
            "for them too.",
            "Ignore the Palace line that backing the King's party honors the men who took Zille. Do not buy it. Those soldiers " +
            "fought for Rizia, never for the RNC.",
            "Think too of the men who never came back from Zille. Ask who sent them there, and mark your ballot accordingly."));
    }

    /// <summary>A Porte Drazon report once the campaign reaches its last week (vanilla's HouseElection_Turn05_Step05).</summary>
    private static void CampaignReport()
    {
        if (!IsDeclared || Turn != 5 || Step < 5 || Variables.GetBool(ReportCampaign))
        {
            return;
        }

        Variables.Set(ReportCampaign, true);
        string s = State();
        string title = By(s, "The War Comes to the Campaign", "Zille Dominates the Campaign", "Zille Haunts the Campaign", "A Divided Zille Divides the Campaign");
        NewsWire.Report("SE_WarCampaign", SuzerainTokenName.RiziaCityPorteDrazon, title, P(
            By(s,
                "With the army still fighting in Zille, the election campaign has become a contest over the war. RNC candidates " +
                "now close their rallies with the royal anthem and a minute of silence for the fallen; in Valenqir, one candidate " +
                "took the stage in his reserve officer's uniform.",
                "Victory in Zille has turned the final weeks of the campaign into a procession for the RNC. Candidates now share " +
                "their platforms with returning soldiers, and in Valenqir one candidate took the stage in his reserve officer's " +
                "uniform.",
                "The outcome in Zille overshadows the final weeks of the campaign. RNC candidates speak of honor and sacrifice " +
                "while saying very little of the war itself, and widows' black is a common sight in the front rows of every rally.",
                $"The armistice in Zille overshadows the final weeks of the campaign. RNC candidates promise that {Front.HeldWords} " +
                $"will never be given back while saying little about {Front.WehzekWords}, and widows' black is a common sight in " +
                $"the front rows of every rally."),
            By(s,
                "The RPP has taken a more cautious approach. Manus Sazon told a crowd in Iza that his party \"stands with every " +
                "soldier in Zille, and with every mother who wants him home,\" though RPP canvassers in Porte Drazon report having " +
                "doors shut in their faces.",
                "The RPP has sought to turn the discussion to the cost of the war. Manus Sazon told a crowd in Iza that \"victory " +
                "has a price, and the Palace means to send it to your door,\" drawing applause that was polite rather than warm.",
                "The RPP sees an opening. Manus Sazon told a crowd in Iza that \"a war declared without a single vote was lost " +
                "without a single vote,\" and RPP canvassers report receiving a hearing in neighborhoods that would not open their " +
                "doors a month ago.",
                "The RPP has settled on its campaign line. Manus Sazon told a crowd in Iza that \"the King went to war for all " +
                "of Zille and came back with half of it, and nobody voted for either,\" and RPP canvassers report receiving a " +
                "hearing in neighborhoods that would not open their doors a month ago."),
            "Electoral commission officials have urged both parties to keep the war out of the polling stations, though few expect " +
            "either side to comply."));
    }
}
