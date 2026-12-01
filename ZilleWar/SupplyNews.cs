using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;

namespace ZilleWar;

/// <summary>
/// News and reports for what happens on the supply calls, published on the step after the call, once each
/// (persistent flags, so a reload never repeats them). Vanilla tone: Geopolitico opens with the place or institution and
/// ends on a measured forecast, the Royal Herald salutes, the Voice of Rizia asks the awkward question; reports are
/// dispatches from our embassies with the quotes woven in.
/// </summary>
internal static class SupplyNews
{
    private static readonly List<string> Keys = new();

    private static string Flag(string key) => $"ZilleWar.SupNews_{key}";

    private static string P(params string[] paragraphs) => string.Join("\n\n", paragraphs);

    private static void Paper(string key, string paper, string title, params string[] paragraphs) =>
        NewsWire.Publish("Sup" + key, paper, title, P(paragraphs));

    private static void Rep(string key, string token, string title, params string[] paragraphs) =>
        NewsWire.Report("Sup" + key, token, title, P(paragraphs));

    private static bool B(string v) => Variables.GetBool(v);
    private static string Str(string v) => SupplyWar.Str(v);

    public static void Register()
    {
        foreach (string k in new[]
                 {
                     "Credit1", "Credit2", "Dossier", "RumburgNo", "LespiaGas", "ValgslandLespia", "LespiaMitz", "PalesArms", "PalesArmsStopped",
                     "RamiroPublish", "RamiroRecalled", "RamiroComp", "LespiaGone", "StraitThin", "Gift", "Aureus", "Defector",
                     "Hegel1", "Hegel2", "SmolakRefused", "SmolakAccepted", "Saltana", "RumburgCease",
                     "Bluds", "PhotoRaid", "PhotoExpelled", "PhotoCaught", "SaltanaDowned", "LespiaFuel", "LespiaLax",
                 })
        {
            Keys.Add(k);
            Variables.Register(Flag(k));
        }

        Variables.Register(VarSaltanaTurn);
    }

    private const string VarSaltanaTurn = "ZilleWar.SupNews_SaltanaTurn";

    private static void Once(string key, bool when, Action publish)
    {
        if (!when || Variables.GetBool(Flag(key)))
        {
            return;
        }

        Variables.Set(Flag(key), true);
        try
        {
            publish();
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Supply news '{key}' failed: {ex}");
        }
    }

    public static void OnStep()
    {
        Rumburg();
        Lespia();
        Navy();
        Others();
        Surprises();
    }

    // ------------------------------------------------------------------ the surprises of the war room, and Saltana's planes

    private static void Surprises()
    {
        string bluds = Str(SupplyWar.VarBludsIncident);
        Once("Bluds", bluds.Length > 0, () =>
        {
            // the incident can come at the last council, so the papers may print after the war has ended
            bool war = WarFlow.AtWar;
            Paper("Bluds", "G", "Villagers Killed Near Zille; Bludish Fighters in Rizian Service Accused",
                "By the time a correspondent for this newspaper reached the hamlet in the hills above Zille the next morning, " +
                "eleven Wehzek villagers lay dead, among them two women and a fourteen-year-old boy. Survivors of the night raid " +
                "did not hesitate in naming the attackers: Bludish fighters serving with the Royal Army of Rizia.",
                bluds switch
                {
                    "trial" => "The palace has moved to stage a public court-martial in Porte Drazon for the men responsible. " +
                               "Wehzek radio is already jeering at the trial as \"theater,\" though foreign correspondents have " +
                               "been promised seats nonetheless.",
                    "home" => "The Bludish companies have since been pulled back from the front. Pressed about the village, the " +
                              "Rizian General Staff would say only that their contracts had expired, and refused to field another " +
                              "word on the raid.",
                    _ => war
                        ? "The Rizian General Staff maintains the raid is under investigation. For now, the Bludish companies " +
                          "remain at the front."
                        : "The Rizian General Staff insists the raid is under investigation. The fighting is over, yet the Bludish " +
                          "companies have remained with the army.",
                });
            Paper("Bluds", "V", bluds == "trial" ? "A Trial, at Least" : "Blood on Whose Hands?",
                bluds == "trial"
                    ? "Hire Bludish gunmen and you get the war they know how to fight. Give the King his due: for once, he did " +
                      "not try to cover it up. A court-martial will not bring eleven dead back, but it may keep their blood off " +
                      "every Rizian soldier in Zille."
                    : "Eleven villagers lie dead in the hills above Zille, cut down by men on the Crown's payroll, and the palace " +
                      "has gone deaf. The Voice of Rizia wants the answer Porte Drazon refuses to give: who will stand trial for " +
                      "this, and in whose name did they kill?");
            Paper("Bluds", "RH", bluds switch
                {
                    "trial" => "The Crown Orders a Public Court-Martial",
                    "home" => "Bludish Companies Released from Royal Service",
                    _ => "General Staff Examines Wehzek Claims",
                },
                bluds switch
                {
                    "trial" => "His Majesty has moved swiftly, ordering the foreign fighters accused of the killings in the hills " +
                               "above Zille to face a public court-martial in full view of the foreign press. \"The Royal Army " +
                               "has nothing to hide,\" a palace spokesman declared.",
                    "home" => "The Bludish companies hired for the Zille campaign have been dismissed from royal service. From " +
                              "now on, Rizian soldiers will hold their own lines, precisely as the Royal Army always preferred.",
                    _ => "The General Staff is examining Wehzek reports of a night raid on a village above Zille. The Bludish companies " +
                         "who have fought alongside our soldiers in the hills " + (war ? "remain at their posts." : "remain in royal service."),
                },
                bluds == "trial"
                    ? "Not a single Rizian soldier stands in the dock. The Royal Herald trusts justice will be swift, and invites " +
                      "readers to recall how many times Wraclawitz has ever put its own troops on trial before anyone."
                    : "Wehzek radio has been howling over the affair all week. The Royal Herald gently reminds its readers that " +
                      "the very same broadcasts once swore the Royal Army would never reach Zille.");
            if (bluds == "trial")
            {
                Rep("BludsRumburg", SuzerainTokenName.RiziaCountryRumburg, "Thornbourgh Is Not Amused",
                    "The Rumburgian Foreign Office has asked through our ambassador why Rizia found it necessary to try Bludish " +
                    "fighters \"in front of the entire foreign press.\" The Bluds were Rumburg's recommendation, and Thornbourgh " +
                    "views the trial as a reflection on its own judgment.",
                    "Our ambassador expects the Queen to raise it herself, at a time of her choosing.");
            }
        });

        string photo = Str(SupplyWar.VarPhotoPayoff);
        Once("PhotoRaid", photo is "raid" or "expelled" or "silent", () =>
            Paper("PhotoRaid", "RH", "Wehzek Raiders Strike Fort Ales",
                "Wehzek aircraft struck the naval base at Fort Ales at dawn, setting a fuel depot and part of the shell stores " +
                "ablaze before the base's guns beat them off. Through the smoke, sailors and dockworkers fought the fires shoulder " +
                "to shoulder until noon.",
                "The Admiralty has praised the garrison's nerve. What it has not explained is how enemy raiders found those exact " +
                "targets on their very first pass."));
        Once("PhotoExpelled", photo == "expelled", () =>
            Paper("PhotoExpelled", "G", "Rizia Expels Lespian Naval Attaché",
                "Days after a Wehzek air raid hit the Rizian naval base at Fort Ales, the Kingdom of Rizia has declared the Lespian " +
                "naval attaché in Porte Drazon persona non grata, granting him forty-eight hours to leave the country. Neither " +
                "capital will confirm any link between the two.",
                "In Perla, a spokesman for Prime Minister Alvarez expressed regret over \"a misunderstanding between friends.\" " +
                "Within the same week, Lespian patrols in the Strait of Kreleck began thinning out."));
        Once("PhotoCaught", photo is "returned" or "kept", () =>
            Rep("PhotoCaught", SuzerainTokenName.RiziaCitySallabes, "Forty Rolls of Film",
                "Our destroyers stopped a Wehzek trawler off the Isor banks carrying forty rolls of film, all photographs of Rizian " +
                "harbors taken from Lespian patrol boats. Whether Perla sold the film or merely mislaid it, nobody will ever prove.",
                photo == "returned"
                    ? "The film has been returned to Perla by diplomatic bag, with the King's compliments. No reply has been received."
                    : "The film is held in the Admiralty's safe. The trawler's skipper is in Sallabes and is speaking freely about " +
                      "the convoy routes out of Isor."));

        // Saltana's grey fighters: the turn after they arrive, one of them comes down on the wrong side of the line.
        if (B(SupplyWar.VarMorellaAircraft) && Variables.GetInt(VarSaltanaTurn) == 0)
        {
            Variables.Set(VarSaltanaTurn, WorldSystems.Turn);
        }

        int bought = Variables.GetInt(VarSaltanaTurn);
        Once("SaltanaDowned", bought > 0 && WorldSystems.Turn > bought && WarFlow.AtWar, () =>
        {
            Paper("SaltanaDowned", "G", "Grey Fighter Downed Over Zille",
                "One of the unmarked grey fighters that have flown over the Zille front for weeks has been brought down by Wehzek " +
                "anti-aircraft gunners. Wehzek newsreels parade the wreckage and its pilot, a young Rizian lieutenant, alive and " +
                "in handcuffs, alongside engine plates Wehlen claims were stamped in Cavette.",
                "\"Half of Merkopa buys Morellan engines,\" Prime Minister Saltana's spokesman replied, brushing the claim aside. " +
                "\"As for this aircraft, we have never heard of it.\" President Smolak has pressed the Alliance to name the country " +
                "that built it. The Alliance has kept its silence.");
            Rep("SaltanaDowned", SuzerainTokenName.RiziaCountryMorella, "Cavette Keeps Its Word",
                "Prime Minister Saltana has done as she promised: Morella maintains it has never heard of the aircraft. Through " +
                "her ambassador, she has asked that the pilot's family be told nothing that would embarrass anyone, and noted " +
                "that the next squadron, should there be one, will cost more.",
                "The lieutenant remains in custody in Wraclawitz. Wehzek radio interviews him each evening, and each evening he " +
                "gives his name, his rank, and nothing further.");
        });
    }

    // ------------------------------------------------------------------ Rumburg

    private static void Rumburg()
    {
        int credits = Variables.GetInt(SupplyWar.VarRumburgCredits);
        Once("Credit1", credits >= 1, () =>
        {
            Paper("Credit1", "G", "Rumburg Opens a War Credit for Rizia",
                "Thornbourgh confirmed yesterday that the Exchequer of Rumburg has opened an eighteen-billion-guilder credit line " +
                "for the Kingdom of Rizia, to be paid back in quarterly installments. Queen Beatrice's government styled the loan " +
                "\"a family arrangement between members of GRACE.\"",
                "In Konstantium, economists reckon the credit will keep Rizia's war in Zille afloat through the season while tying " +
                "its treasury to Thornbourgh for far longer. What else the arrangement might entail is not yet clear.");
            Rep("Credit1", SuzerainTokenName.RiziaCountryRumburg, "The Exchequer's Terms",
                "Eighteen billion guilders in Rumburgian war credit have reached the Royal Treasury. Twenty-four billion must " +
                "be repaid in quarterly installments, starting immediately.",
                "Councilor Werner reviewed the fine print twice. She reports that the terms are generous, and that Rumburg will " +
                "be in a position to remind us of that generosity for years to come.");
        });
        Once("Credit2", credits >= 2, () =>
            Rep("Credit2", SuzerainTokenName.RiziaCountryRumburg, "A Second Loan from Thornbourgh",
                "Thornbourgh has extended a second war credit to the Crown for another eighteen billion guilders. Our embassy " +
                "notes that the Rumburgian Exchequer drafted the papers in a single afternoon and left the interest rate for last.",
                "Our repayments to Rumburg have doubled. A senior official at the Rumburgian Foreign Office remarked to our ambassador " +
                "that \"Rizia now owes Thornbourgh more than gratitude,\" and appeared to mean it as a compliment."));

        Once("Dossier", B(SupplyWar.VarDossier), () =>
        {
            Paper("Dossier", "G", "Wehlen Publishes \"Thornbourgh Dossier\" on Bludish Arms",
                "The Wehzek government has released a report of more than two hundred pages, titled the Thornbourgh Dossier, charging " +
                "the Kingdom of Rumburg with funneling rifles, explosives and money to the Bludish Freedom Front. Photographs " +
                "inside show crates stamped with Rumburgian army markings at a BFF camp in northern Wehlen.",
                "President Smolak declared that Rizia's war in Zille is \"fought with Thornbourgh's guns and Bludish hands.\" " +
                "Rumburg's Foreign Office waved the report away as a forgery. Sordland has asked the Alliance of Nations to investigate, " +
                "while several GRACE governments have quietly approached Thornbourgh for reassurance.");
            Paper("Dossier", "V", "The Queen's Rifles",
                (Variables.GetInt(SupplyWar.Count(SupplyWar.Lever.BffRaids)) > 0
                    ? "If Wehlen's dossier is even half true, the Bluds blowing up Wehzek harbors in our name are armed by Rumburg and paid, "
                    : "If Wehlen's dossier is even half true, the Bludish fighters serving under Rizian officers in Montaklar are armed by Rumburg and paid, ") +
                "at least in part, by us. The palace has not said a word.",
                "The Voice of Rizia wants two plain answers: who signed off on this, and when were the people of Rizia going to " +
                "be told?");
            Paper("Dossier", "RH", "Wraclawitz Turns to Forgery",
                (new[] { "Zille", "Auremina", "Isor", "Nanta" }.Any(c => Variables.GetBool(ZilleOperation.CapturedVar(c)))
                    ? "With its troops yielding ground in Zille, the Smolak regime has taken refuge in paper. "
                    : "Short of an honest argument, the Smolak regime has taken refuge in ink and paper. ") +
                "Its grandly named Thornbourgh Dossier, two hundred pages of photographs of crates, has been flatly dismissed " +
                "by Rumburg as a forgery, and the Royal Herald will take the word of Her Majesty Queen Beatrice over Wraclawitz " +
                "every time.",
                "A crate proves only that Wehzek propagandists own crates. The soldiers of the Royal Army need no help from anyone to " +
                "beat Mr. Smolak's" + (new[] { "Zille", "Auremina", "Isor", "Nanta" }.Any(c => Variables.GetBool(ZilleOperation.CapturedVar(c)))
                    ? ", and they are proving it every day." : ", and they will prove it."));
            Rep("Dossier", SuzerainTokenName.RiziaCountryRumburg, "Thornbourgh Embarrassed",
                "The dossier has drawn a sharp reaction in Thornbourgh. Opposition members are pressing ministers on how much " +
                "Exchequer money went to the Bludish Freedom Front, and the Sordish ambassador was seen leaving the Foreign Office " +
                "twice in a day.",
                "Our embassy expects Queen Beatrice to keep her distance from our war for a while. She does not take public embarrassment " +
                "lightly, and she remembers who caused it.");
        });

        Once("RumburgNo", B(SupplyWar.VarRumburgSaidNo), () =>
        {
            Paper("RumburgNo", "G", "Rumburg Signals Limits to Its Support for Rizia",
                "Thornbourgh has called a halt to further military aid for Rizia \"for the time being,\" a spokesman for Queen " +
                "Beatrice told reporters, insisting the Kingdom \"remains a loyal friend of the Rizian Crown and a firm believer " +
                "in a negotiated peace.\"",
                SupplyWar.RumburgOilCut
                    ? "Envoys reading between the lines believe Thornbourgh was addressing Porte Drazon quite as sharply as Wraclawitz. " +
                      "Rumburg's existing commitments, including its embargo on Wehzek oil, are still expected to hold."
                    : SupplyWar.RumburgOilHalved
                    ? "Envoys reading between the lines see a warning meant as much for Porte Drazon as for Wraclawitz. Rumburgian " +
                      "tankers, after all, still load Wehzek oil, even if half as often as before the spring."
                    : "Envoys read the statement as a warning aimed squarely at Porte Drazon no less than Wraclawitz. Rumburgian " +
                      "tankers, as several pointedly noted, have never stopped loading Wehzek oil.");
            Rep("RumburgNo", SuzerainTokenName.RiziaCountryRumburg, "Thornbourgh Closes Its Purse",
                "Queen Beatrice has told the King herself that Rumburg's help with the war in Zille has reached its end. Her ministers " +
                "have added up the cost, and Sordland's restlessness on Rumburg's own border has done the rest.",
                B(SupplyWar.VarRumburgWantsCeasefire)
                    ? "Her Majesty has let it be known that a swift peace would find Thornbourgh \"very generous.\" Our ambassador " +
                      "believes she means it."
                    : "Our ambassador advises patience: the Queen's moods pass, though her ledgers do not.");
        });

        // she asked for an end date, and the ceasefire gave her one (SupplyWar adds Thornbourgh's goodwill)
        Once("RumburgCease", B(SupplyWar.VarRumburgCeaseThanked), () =>
            Rep("RumburgCease", SuzerainTokenName.RiziaCountryRumburg, "Thornbourgh Welcomes the Quiet",
                "Queen Beatrice has sent the King a short note on the ceasefire in Zille, in her own hand. It thanks him for \"giving a " +
                "tired old Queen the end date she asked for.\"",
                "Her ministers have since been noticeably more cordial to our ambassador. Rumburg appears to keep account of favors " +
                "as well as debts."));
    }

    // ------------------------------------------------------------------ Lespia

    private static void Lespia()
    {
        Once("LespiaGas", B(SupplyWar.VarLespiaGasDeal), () =>
        {
            Paper("LespiaGas", "G", "Rizia Signs Away Aureus Gas for Lespian Gunboats",
                "Documents seen by this newspaper show that LesPower, Lespia's state energy company, will take the bulk of the " +
                "Aureus field's gas for three Arcasian Liras per thousand cubic meters, less than half what any other buyer pays. " +
                "The open-ended contract begins the day the field's pipeline opens, and is widely understood as the price of Lespian " +
                "naval patrols in the Strait of Kreleck.",
                "Prime Minister Alvarez smoothly called the arrangement \"a sensible exchange between neighbors.\" Analysts are " +
                "blunter: having lost the Aureus field to Rizia, Lespia has secured its gas anyway, and on better terms than it " +
                "ever offered Pales.");
            Paper("LespiaGas", "V", "Our Gas, Their Price",
                "We were told the Aureus field would keep Rizian homes lit. Instead, most of its gas is bound for Lespia at a " +
                "giveaway rate no Rizian family will ever be offered, year after year, with no end in sight. Courtiers can call " +
                "it a wartime cost all they like; the Voice of Rizia knows tribute when it sees it.");
            Paper("LespiaGas", "RH", "A Shrewd Bargain at Sea",
                "Lespian warships now bar the sea between Wehlen and its Zille garrison, and every Wehzek convoy they turn back " +
                "is a fight our soldiers will never have to wage. The bill is met in Aureus gas, a prize Rizia has to sell solely " +
                "because His Majesty had the foresight to buy the field.",
                "Let the critics squabble over cubic meters of gas. The Royal Herald would rather count the Rizian sons coming " +
                "home alive because of it.");
        });

        // Valgsland and Lespia are rivals (the Meftiem, the Antacean): any Lespian help in the strait draws a reaction.
        Once("ValgslandLespia", B(SupplyWar.VarLespiaStrait), () =>
        {
            Paper("ValgslandLespia", "G", "Valgsland Denounces \"Lespian Piracy\" in the Strait of Kreleck",
                "Chancellor Emmerich Hegel's government has lashed out at Lespian stop-and-search patrols in the Strait of Kreleck, " +
                "denouncing them as \"piracy under a royal flag\" and warning that Valgslandian merchant ships will refuse to " +
                "submit to Lespian inspections.",
                "In Konstantium, diplomats doubt Wehlen's convoys trouble Valgsland half as much as seeing Lespian warships work " +
                "for Rizia. Valgsland and Lespia have faced off for years across the Meftiem dispute, and Hegel's ministers now " +
                "speak openly of a Lespian-Rizian bloc in the Antacean. \"Mr. Toras could not starve Wehlen on his own, so he hired " +
                "pirates to help him,\" the Chancellor told reporters.");
            Rep("ValgslandLespia", SuzerainTokenName.RiziaCountryValgsland, "Valgsland Reacts to the Lespian Patrols",
                "Chancellor Hegel's government has summoned our ambassador to protest what it calls Rizia's \"invitation to Lespian " +
                "piracy\" in the Strait of Kreleck. A Valgslandian destroyer flotilla has been ordered to escort its merchant " +
                "vessels through the strait, and reports indicate Valgslandian ports are offering Wehzek convoys repairs at cost.",
                "Our embassy reads the protest as aimed more at Lespia than at us. Still, every Lespian favor now carries a Valgslandian " +
                "cost, and Hegel has a long memory for both.");
        });

        // Lespia's grievance: fuel for the Wehzek convoys in Perla, or lax patrols in the strait it was paid to close.
        Once("LespiaFuel", B(SupplyWar.VarLespiaFuel), () =>
        {
            bool betrayed = B("RiziaDLC.MITZ_ScrewedOverLespia") || B(EarlyT5.VarLespiaBetrayed);
            // The fuel is promised on a call before a council, so this prints after that council: the war may have ended.
            bool war = WarFlow.AtWar;
            // the Wehzek landing port the convoys still run to (Nanta first, as the war room's landings do)
            string port = new[] { "Nanta", "Isor", "Zille" }.FirstOrDefault(c => !Variables.GetBool(ZilleOperation.CapturedVar(c)));
            string toPort = port != null ? $"to {port}" : "across the strait";
            Paper("LespiaFuel", "G", "Wehzek Tankers Refuel in Perla",
                "Port records in Perla show Wehzek tankers bound for the Strait of Kreleck taking on fuel without hindrance, while " +
                "Lespian harbor officials pointedly stop asking where they are sailing. Prime Minister Alvarez's office waves " +
                "the trade off as \"ordinary commerce with a neighbor.\"",
                betrayed
                    ? "In Konstantium, diplomats trace the shift straight back to the Meftiem, where Rizia left Lespia empty-handed. " +
                      "\"Perla does not get angry,\" one remarked. \"It sends an invoice.\""
                    : "Konstantium diplomats note that Perla offered Rizia its navy more than once in this war and met refusal " +
                      "every time. \"Lespia sells to whoever buys,\" one shrugged. \"Rizia declined to be a customer.\"");
            Paper("LespiaFuel", "V", "Our Enemies Fill Up in Perla",
                war
                    ? $"Wehzek reinforcements moving {toPort} are now burning fuel drawn, in part, from Lespian depots. Nobody " +
                      $"at this paper ever mistook Patricio Alvarez for a friend, yet we have every right to ask how the palace " +
                      $"turned a merchant into our enemy's supplier."
                    : "Wehzek tankers are filling up at Lespian depots in Perla. Nobody at this paper ever mistook Patricio Alvarez " +
                      "for a friend, yet we have every right to ask what the palace did to turn a merchant into our enemy's supplier.",
                war
                    ? "Out in Zille, a Rizian soldier is about to face a Wehzek battalion brought across the strait on Lespian " +
                      "fuel, and nobody in the palace will explain to him why."
                    : "Zille's guns are quiet now, so Perla's fuel may have arrived too late to cost a Rizian life. That excuses " +
                      "nothing; the palace still owes this country an answer.");
            Rep("LespiaFuel", SuzerainTokenName.RiziaCountryLespia, "Lespian Ports Serve Wehzek Convoys",
                "Our naval attaché in Perla reports Wehzek tankers taking on fuel at the commercial docks in daylight, without " +
                "hindrance.",
                war
                    ? $"Admiralty staff estimate the extra fuel will let convoys {toPort} run more often, and the garrison in Zille " +
                      $"will feel the difference before the month is out."
                    : "The fighting in Zille is over. Admiralty staff note for the record that Perla chose its customer while it was still " +
                      "going on" + (ZilleCampaign.Liberated ? ", and that no Wehzek tanker now has anywhere in Zille to go." : "."));
        });
        Once("LespiaLax", WarFlow.AtWar && B(SupplyWar.VarLespiaGrievance) && B("ZilleWar.Call_Alvarez_GrievanceSaid") && B(SupplyWar.VarLespiaStrait), () =>
            Rep("LespiaLax", SuzerainTokenName.RiziaCountryLespia, "Lespian Patrols Grow Lax",
                "Lespian warships remain on station in the Strait of Kreleck, but their inspections have grown noticeably brief. " +
                "Our attaché observed a Wehzek freighter pass a Lespian destroyer at noon without being boarded.",
                "Perla maintains that its navy honors every agreement with Rizia, and to the letter, it does. The Admiralty notes " +
                "that the terms never specified how closely to look."));

        Once("LespiaMitz", B(SupplyWar.VarLespiaMitz), () =>
        {
            bool destroyer = Str(SupplyWar.VarLespiaMitzReward) == "destroyer";
            Paper("LespiaMitz", "G", "Rizia to Side with Lespia on the Meftiem",
                "The Kingdom of Rizia will vote with Lespia against any change to the ownership of the Meftiem International Trade " +
                "Zone, diplomats in Konstantium say. In return, Lespia is said to have promised to vote down any motion to sanction " +
                "Rizia at the Alliance of Nations" +
                (destroyer
                    ? ", and a destroyer has left the yards of Perla under the Rizian flag."
                    : ", and to share what its navy knows about Wehzek shipping."),
                "Cavette took the news coldly, with Prime Minister Saltana's office dismissing the reported deal as \"gold traded " +
                "for gunboats.\" Chancellor Hegel of Valgsland was blunter still: \"A king who sells his vote to Lespia has told us " +
                "exactly what his word is worth.\"");
            if (destroyer)
            {
                Rep("LespiaMitzShip", SuzerainTokenName.RiziaCitySallabes, "A Lespian Destroyer at Sallabes",
                    "The destroyer promised by Prime Minister Alvarez has arrived in Sallabes. Her Lespian crew transferred the " +
                    "ship at the quayside and returned on the next boat to Perla.",
                    "The Admiralty reports that the ship is fast, well armed, and somewhat short on spare parts, which can only " +
                    "be bought in Perla.");
            }
        });

        string pales = Str("ZilleWar.Alvarez_PalesTopic");
        Once("PalesArms", pales == "ignored", () =>
            Paper("PalesArms", "G", "Lespian Shipyards Deliver Destroyers to Pales",
                "At Remaz this week, the Palesian navy took delivery of two destroyers fresh from Lespian yards, showing no slowdown " +
                "in Perla's warship sales to the Grand Duchy.",
                "Pressed on whether Lespia was arming both sides of Rizia's wars, a spokesman for Prime Minister Alvarez offered " +
                "a single line: \"Lespian shipyards honor their contracts.\" Porte Drazon chose silence."));
        Once("PalesArmsStopped", pales is "paid" or "leverage", () =>
            Rep("PalesArmsStopped", SuzerainTokenName.RiziaCountryLespia, "Remaz Order Books Closed",
                "Lespian shipyards have quietly stopped accepting Palesian naval orders, citing a backlog of work. Our embassy " +
                "in Perla notes that the backlog appeared the same week His Majesty spoke with Prime Minister Alvarez.",
                "The Duke's admirals will have to look elsewhere for ships. Arcasia is the obvious alternative, and Arcasia is " +
                "in no hurry."));

        bool lespiaPatrolled = Variables.GetInt(SupplyWar.Count(SupplyWar.Lever.Lespia)) > 0;
        Once("RamiroPublish", Str(SupplyWar.VarRamiro) == "publish", () =>
        {
            Paper("RamiroPublish", "RH", "The Truth About Smolak Square",
                "The truth is finally out, recovered from Zille by the Royal Army itself: the Friendship Day bombing in Smolak " +
                "Square was the handiwork of Héctor Ramiro, a Lespian intelligence agent hiding under diplomatic cover at Perla's " +
                "Zille consulate. The bomb's components were routed through CircuitRise Systems, a Palesian firm.",
                "For over a year, Wehlen brandished that outrage to slander innocent Rizians and keep its grip on Zille. The Royal " +
                "Herald demands an apology from Perla, and no less from Wraclawitz, which knew the truth all along and buried " +
                "it.");
            Paper("RamiroPublish", "G", "Rizia Accuses Lespian Diplomat over Zille Bombing",
                "Porte Drazon has put on public record a cache of files, reportedly taken from Zille's Wehzek police headquarters, " +
                "identifying Héctor Ramiro of the Lespian consulate as the architect of the Smolak Square bombing. Protected by " +
                "diplomatic immunity, Mr. Ramiro could not be reached for comment.",
                (lespiaPatrolled
                    ? "Dismissing the charge as \"an interesting conspiracy theory,\" Prime Minister Alvarez immediately announced " +
                      "the withdrawal of Lespian patrol ships from the Strait of Kreleck. "
                    : "Dismissing the charge as \"an interesting conspiracy theory,\" Prime Minister Alvarez immediately recalled " +
                      "his ambassador for consultations. ") +
                "From Wraclawitz, President Smolak merely remarked that he had \"told the Alliance it was not Rizian peasants " +
                "who did this,\" leaving unexplained why he kept silent until now.");
            Paper("RamiroPublish", "V", "A War Built on a Lie?",
                "So Smolak's pretext had a Lespian fuse all along. Wraclawitz knew. Perla knew. Was our own King the last man " +
                "told? And if no Rizian ever planted that bomb, what exactly are our sons dying for in Zille?");
            Rep("RamiroPublishLespia", SuzerainTokenName.RiziaCountryLespia,
                lespiaPatrolled ? "Alvarez Recalls His Ships" : "Perla Recalls Its Ambassador",
                lespiaPatrolled
                    ? "Lespian warships have withdrawn from the Strait of Kreleck. Recall orders were issued within hours of the " +
                      "publication, and the first Wehzek convoy crossed unchallenged the same night."
                    : "Prime Minister Alvarez has recalled Lespia's ambassador from Porte Drazon for consultations. Whatever Lespia " +
                      "was considering for the strait is no longer on the table.",
                "Our embassy in Perla is being watched. The Lespian press still calls the files a Wehzek forgery, but Lespian " +
                "ministers have stopped repeating that claim, which our ambassador considers telling.");
            Rep("RamiroPublishWehlen", SuzerainTokenName.RiziaCountryWehlen, "Smolak Claims He \"Told the Alliance\"",
                "Wehzek radio has spent two days telling its listeners that President Smolak never blamed the Rizian Crown directly. " +
                "This claim is false, though Wraclawitz broadcasts it frequently.",
                "More usefully, several Wehzek officers captured in Zille have told our interrogators they were sent to defend " +
                "the city against \"Rizian bombers.\" Some are now asking what they were actually sent to do.");
        });

        string outcome = Str("ZilleWar.Ramiro_ConfrontOutcome");
        Once("RamiroRecalled", outcome == "recalled", () =>
            Paper("RamiroRecalled", "G", "Lespian Diplomat Recalled from Zille",
                "Citing \"family reasons,\" Lespia's Foreign Ministry has abruptly recalled Héctor Ramiro from his post as political " +
                "officer at the Zille consulate. No replacement has been named.",
                "His hasty exit comes after weeks of fighting in Zille. Diplomats in Konstantium mention, without elaboration, " +
                "that Prime Minister Alvarez and the King of Rizia spoke by telephone the day before."));
        Once("RamiroComp", outcome == "compensated", () =>
            Rep("RamiroComp", SuzerainTokenName.RiziaCountryLespia, "A Quiet Payment from Perla",
                "Nine billion guilders have reached the Royal Treasury from an account in Perla, described in the transfer papers " +
                "as aid for \"the victims of terrorism in Zille.\"",
                "No one in Perla will say who authorized the transfer. No one in Porte Drazon has asked."));
        Once("LespiaGone", B(SupplyWar.VarLespiaWithdrawn) && lespiaPatrolled && Str(SupplyWar.VarRamiro) != "publish", () =>
            Paper("LespiaGone", "G", "Lespia Ends Its Patrols in the Strait of Kreleck",
                "Lespia has pulled its warships out of the Strait of Kreleck, abruptly ending the patrols that kept Wehzek shipping " +
                "away from Zille's ports. Both Perla and Porte Drazon have offered no explanation.",
                "Word traveled fast: shipping agents in Wraclawitz report Wehzek convoys were already loading for Zille within " +
                "hours."));
        Once("StraitThin", Str(EarlyT6.VarAlvarezGasPrice) == "refused" && B(SupplyWar.VarLespiaStrait) &&
                           !B(SupplyWar.VarLespiaWithdrawn), () =>
            Rep("StraitThin", SuzerainTokenName.RiziaCountryLespia, "Thinner Patrols in the Strait",
                "Perla states it withdrew several patrol boats from the Strait of Kreleck \"for refueling.\" Our naval attaché " +
                "counts fewer Lespian ships on station than at any time since the closure began.",
                "Wehzek convoys have noticed the gap. Two crossed this week without being stopped."));
        Once("Gift", B("ZilleWar.Alvarez_GiftDone"), () =>
            Rep("Gift", SuzerainTokenName.RiziaCitySallabes, "Convoy Schedules from Perla",
                "An envelope from the Lespian " + (Str(SupplyWar.VarPhotoPayoff) == "expelled" ? "embassy" : "naval attaché") +
                " reached the Admiralty in Sallabes this week. Inside were the sailing times " +
                "of every Wehzek convoy leaving for Zille this month, accurate to the hour.",
                "Our captains used the schedules well: two convoys were intercepted in open water, and the rest turned back. The " +
                "Admiralty would like to know how Lespia obtained them, though nobody expects to find out."));
    }

    // ------------------------------------------------------------------ the navy

    private static void Navy()
    {
        Once("Aureus", B(SupplyWar.VarAureusRecalled), () =>
        {
            Paper("Aureus", "G", "Rizian Navy Leaves the Aureus Field",
                "Palesian officials confirmed that Rizian warships have lifted their blockade of the Aureus gas field and steamed " +
                "north, almost certainly to reinforce the Rizian fleet in the Strait of Kreleck.",
                "The Grand Duchy celebrated the pullback as \"a victory for international law,\" while Prime Minister Alvarez " +
                "in Perla praised \"a sign of good sense.\" Both tactfully ignored the simpler truth: Rizia has found a war it " +
                "wants more.");
            Rep("Aureus", SuzerainTokenName.RiziaCountryPales, "Reinhart Claims a Victory",
                "The Duke's ministers are celebrating the departure of our squadron as a triumph of Palesian diplomacy. Palesian " +
                "drillships are already moving back toward the field.",
                "Our embassy advises that the Grand Duchy has been publicly reminded that the Royal Navy cannot be in two places " +
                "at once.");
        });

        Once("Defector", B("ZilleWar.WarRoom_Defector"), () =>
            Paper("Defector", "RH", "Wehzek Captain Brings His Ship to Sallabes",
                "Under cover of night, the captain of a Wehzek supply ship bound for Zille broke course and steered straight into " +
                "Sallabes harbor, flag lowered and lights blazing, to ask the Rizian Crown for protection. Every artillery shell " +
                "in his hold, meant to feed the Wehzek garrison's guns, now belongs to the Royal Army.",
                "\"Twenty years I sailed for Wehlen,\" the captain told our correspondent. \"I will not haul shells to rain down " +
                "on the city my grandmother was born in.\" His Majesty has granted him royal asylum."));
    }

    // ------------------------------------------------------------------ Valgsland, Wehlen, Morella

    private static void Others()
    {
        string cable = Str(SupplyWar.VarValgslandCable);
        Once("Hegel1", cable.Length > 0, () =>
        {
            string answer = cable switch
            {
                "guarantee" => "Porte Drazon is understood to have replied with firm assurances for the miners and an open door " +
                               "for Valgslandian observers. Curiously, Valgslandian harbor officials have since found endless " +
                               "reasons to hold up Contanan freighters with lengthy inspections.",
                "defied" => "Diplomats say Porte Drazon's answer was brief and went down badly. Contanan freighters bound for " +
                            "Wehlen continue docking at Valgslandian ports right on schedule.",
                "mitz" => "Diplomats report that Rizia's reply pointedly raised the Meftiem International Trade Zone, where Valgsland " +
                          "has long courted Porte Drazon's vote. Contanan freighters have since found Valgslandian harbors remarkably " +
                          "crowded.",
                _ => "Porte Drazon confirmed receipt and volunteered nothing further. Valgslandian officials coolly describe the " +
                     "silence as \"noted.\"",
            };
            Paper("Hegel1", "G", "Hegel Threatens Rizia over Wehzek Miners",
                "Valgsland's Chancellor Hegel has sent Porte Drazon a note that reads less like diplomacy than an indictment: harm " +
                "one Wehzek miner in Zille, and Valgsland will drag the Kingdom before the Alliance of Nations. In the same breath, " +
                "the note defends the right of Contanan vessels to call at Valgslandian ports on their way to Wehlen, \"today, " +
                "tomorrow, and for as long as Wehlen needs them.\"",
                answer);
            if (cable == "defied")
            {
                Rep("Hegel1", "Rizia_Faction_Event_CSP", "Contana Thanks Valgsland",
                    "The Central Committee in Kyow has publicly thanked Valgsland for \"keeping the sea lanes open to a fraternal " +
                    "people under attack.\" Contanan freighters are reportedly carrying more than food.",
                    "Our embassy views this as the Contanan Security Pact taking a closer interest in Zille than it has so far " +
                    "admitted.");
            }
        });

        string call = Str(SupplyWar.VarValgslandCall);
        Once("Hegel2", call.Length > 0, () =>
        {
            bool embargo = Variables.GetBool(AnDeclaration.VarDeclared) && !Variables.GetBool("RiziaDLC.Policy_Diplomacy_Caleqabiz_ValgslandCSP") &&
                           !Variables.GetBool("RiziaDLC.Trait_CommieKing");
            if (call == "defied" && embargo)
            {
                Paper("Hegel2", "G", "Valgsland Tightens Its Embargo on Rizia",
                    "Chancellor Hegel has barred any ship that has touched a Rizian harbor from entering Valgslandian ports, slamming " +
                    "shut the Agnolian and Sordish back door that kept Rizian trade moving since the embargo began. \"Every guilder " +
                    "that reaches Porte Drazon pays for a shell that lands in Zille,\" he declared. \"We will see that fewer of them " +
                    "arrive.\" Out in the Markian Sea, Valgslandian destroyers keep running drills.",
                    "Porte Drazon's shipping brokers already warn of another climb in freight rates before the month is out. In " +
                    "Konstantium, Valgsland's envoys are shopping a draft sanctions motion, though few diplomats expect a majority " +
                    "while Rumburg and Lespia block the way.");
            }
            else if (call == "defied")
            {
                Paper("Hegel2", "G", "Valgsland Closes Its Ports to Rizian Cargo",
                    "No vessel carrying Rizian cargo will enter a Valgslandian harbor \"until the Toras crown takes its soldiers " +
                    "out of Zille,\" Chancellor Hegel declared, adding that Rizia \"has chosen to be a pariah and will be treated " +
                    "as one.\" In the Markian Sea, Valgslandian destroyers continue their exercises.",
                    "Rizian exporters are bracing for losses before the month is out. In Konstantium, Valgsland's envoys have " +
                    "begun passing around a draft sanctions motion, though diplomats doubt it will clear a vote with Rumburg and " +
                    "Lespia opposed.");
            }
            else
            {
                Rep("Hegel2", SuzerainTokenName.RiziaCountryValgsland, "Hegel Satisfied, for Now",
                    "Our submarines have withdrawn south of the Strait of Kreleck, as His Majesty promised Chancellor Hegel. Valgslandian " +
                    "destroyers in the Markian Sea have since moved their exercises further north.",
                    "Valgslandian officials now term relations with Rizia \"correct,\" which from Hegel's ministers is as warm as " +
                    "it will ever get. The Chancellor himself made sure nobody mistook it for a thaw: Valgsland's support for " +
                    "Wehlen, he told the press, \"is not on the table and never was.\"");
            }
        });

        string smolak = Str(SupplyWar.VarSmolakAnswer);
        Once("SmolakRefused", smolak == "refused", () =>
            Paper("SmolakRefused", "G", "Smolak's Ceasefire Offer Rejected",
                "Wehzek radio announced that President Smolak offered Rizia a ceasefire along the present front line and was turned " +
                "down flat. \"The King of Rizia prefers funerals,\" Mr. Smolak told a crowd in Wraclawitz.",
                // printed the step after the call: the war may have ended at the council that followed it
                WarFlow.AtWar
                    ? ZilleCampaign.Strength >= 6
                        ? "Wraclawitz has answered by calling up reservists from its eastern provinces, whom military analysts " +
                          "expect in Zille within weeks."
                        : "Analysts point out that Wehlen's Zille garrison is running dangerously short on food and ammunition, " +
                          "and doubt the same terms will be offered twice."
                    : ZilleCampaign.Liberated
                    ? "Events settled the argument within days: Wehlen's garrison in Zille has surrendered, burying Mr. Smolak's " +
                      "offer along with it."
                    : B(WarFlow.VarCeasefire)
                    ? "Barely hours later, Porte Drazon declared a ceasefire of its own along the exact same line. Diplomats in " +
                      "Konstantium are still baffled by what changed."
                    : "The Rizian push that followed broke down, leaving the front quiet without the ceasefire Porte Drazon had " +
                      "just waved away."));

        Once("SmolakAccepted", smolak is "accepted" or "countered", () =>
        {
            var heldTowns = new[] { "Zille", "Auremina", "Isor", "Nanta" }
                .Where(c => Variables.GetBool(ZilleOperation.CapturedVar(c))).ToList();
            Dictionary<string, bool> owners = ZilleCampaign.CurrentOwners();
            var occupied = ZilleData.Towns.Where(t => t.Side != "zille" && t.Role == "city" && ZilleCampaign.IsEnemy(owners, t.Tile))
                .Select(t => t.Name).ToList();
            // only the demands Smolak actually made: each is voiced on the telephone only while it is still open (SupplyVoices)
            string kind = Str(SupplyWar.VarCeasefireTerms);
            bool snapped = B(SupplyWar.VarPreSnapped);
            var asked = new List<string>();
            if (kind == "full" && snapped && B(SupplyWar.VarPreRico))
            {
                asked.Add("the extradition of Ricardus Toras to Wehlen to answer for the Smolak Square bombing");
            }

            if (kind is "full" or "reduced" && !(snapped && B(SupplyWar.VarPreBan)))
            {
                asked.Add("the closure of Rizia's border to Bludish migrants");
            }

            if (kind == "rights" || !(snapped && B(SupplyWar.VarPreRights)))
            {
                asked.Add("full civil rights for Wehzeks living in Rizia");
            }

            bool nothing = asked.Count == 0;
            string terms = nothing ? "nothing Rizia had not already conceded"
                : asked.Count == 1 ? asked[0]
                : string.Join(", ", asked.Take(asked.Count - 1)) + (asked.Count > 2 ? ", and " : " and ") + asked[^1];
            Paper("SmolakAccepted", "G", "The Price of Quiet in Zille",
                $"The ceasefire between Rizia and Wehlen was agreed by telephone, both governments confirmed. Each army keeps the ground " +
                (smolak == "countered"
                    ? $"it holds. Rizia offered {terms} in return, and Wraclawitz agreed, though nothing has been signed."
                    : nothing
                    ? "it holds. Wraclawitz asked for nothing Rizia had not already conceded, which diplomats read as a sign of how badly it wanted the quiet."
                    : $"it holds. In return, Wraclawitz has demanded {terms}, and the Royal Army has not confirmed what it agreed to."),
                "President Smolak hailed it as \"a peace that Wehlen can live with.\" Whether Rizia can stomach it is another " +
                "question.");
            Paper("SmolakAccepted", "V", "What Did the King Trade Away?",
                nothing
                    ? "The guns have fallen quiet, and the Voice of Rizia will not apologize for cheering it. Any truce struck " +
                      "by telephone belongs in daylight, yet for once the fine print is short: Smolak got nothing the Crown had " +
                      "not already handed him."
                    : $"The guns have fallen quiet, and the Voice of Rizia welcomes the peace. Still, a truce cut by telephone " +
                      $"belongs out in the open, so read the bill in full: {terms}. Nobody bothered to ask the people of Rizia.");
            Paper("SmolakAccepted", "RH", "The Guns Fall Silent in Zille",
                heldTowns.Count == 0
                    ? "By His Majesty's command, the Royal Army has silenced its guns in Zille. No city fell to the offensive, " +
                      "and the Royal Herald asks only that the terms be laid out in full."
                    : "At His Majesty's word, the Royal Army has ceased fire in Zille. It holds every inch of the ground it won, and Rizian " +
                      "flags fly over " + (heldTowns.Count == 1 ? heldTowns[0] : string.Join(", ", heldTowns.Take(heldTowns.Count - 1)) +
                      " and " + heldTowns[^1]) + ", which had not seen one in a generation." +
                      (occupied.Count > 0 ? $" Wehzek forces still hold {string.Join(" and ", occupied)}, though the Herald doubts " +
                                            $"they will linger long." : string.Empty),
                nothing
                    ? heldTowns.Count > 0
                        ? "Wraclawitz demanded no fresh price for the peace. As the Royal Herald observes, a beaten garrison rarely " +
                          "haggles."
                        : "Wraclawitz demanded no fresh concessions for the peace. Plainly, the Royal Herald notes, Wehlen wanted " +
                          "the truce at least as badly as we did."
                    : (smolak == "countered" ? $"His Majesty set the price of peace: {terms}. Wraclawitz accepted. " : $"Wraclawitz set its price " +
                                                                                                                            $"for peace: {terms}. ") +
                      "The Royal Herald will not pretend that toll is light, only far lighter than the lives it spares.");
        });

        Once("Saltana", B(SupplyWar.VarMorellaAircraft), () =>
        {
            Paper("Saltana", "G", "Unmarked Aircraft Over the Gulf of Moridia",
                "At dawn over the Gulf of Moridia, fishermen watched unmarked grey fighters streak north toward Zille. Wehzek " +
                "officials point straight at Morella as the supplier; Cavette professes complete ignorance.",
                "\"Morella has no aircraft over the gulf that it is aware of,\" a spokesman for Prime Minister Saltana told reporters. " +
                "Several military attachés in Konstantium noted the phrasing with dry appreciation.");
            Rep("Saltana", SuzerainTokenName.RiziaCountryMorella, "Planes Without Flags",
                "The Morellan aircraft arrived at night as promised, painted grey and without a single marking. Our pilots report " +
                "that they fly well, and note that every Morellan word in the manuals has been cut out with scissors.",
                "Prime Minister Saltana keeps her word while maintaining her distance. Our embassy expects her to remember the " +
                "favor when the Meftiem votes.");
        });
    }
}
