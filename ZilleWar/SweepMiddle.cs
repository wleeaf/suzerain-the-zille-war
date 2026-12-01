using Il2Cpp;
using SuzerainModdingKit;

namespace ZilleWar;

/// <summary>
/// Sweep of Turns 7 and 8: everything the war changes that the first pass missed.
/// - This file: the Turn 7-8 decisions whose premise the war changes (descriptions reworded in memory while the war's
///   state calls for it, the original put back otherwise), the surplus medicine that can now go to the Zille front, and
///   the news, report and journal lines that follow from it.
/// - SweepMiddleT7: the Turn 7 personal scenes (Pabel, the family dinner, Hugo and Manus, Hugo's plea for Rico, Iza University).
/// - SweepMiddleT8: the Turn 8 council (hub, security, economy, garden), Manus's constitution, Hugo's resignation, the wedding.
/// </summary>
internal static class SweepMiddle
{
    private const string VarMedicineFront = "ZilleWar.SM_MedicineFront";   // "zille" | "both": where the surplus medicine went

    private const string Medicine = "Turn08_Decision_SurplusOfMedicine";
    private const string MedicineWarCondition = "RiziaDLC.Pales_War == true";
    private static readonly string MedicineWarConditionWide = $"(RiziaDLC.Pales_War == true || {WarFlags.X(WarFlags.Active)})";

    /// <summary>Called once from OnInitializeMelon: register variables, conversations, injections and vanilla edits.</summary>
    public static void Register()
    {
        Variables.Register(VarMedicineFront);
        RegisterDecisionTexts();
        SweepMiddleT7.Register();
        SweepMiddleT8.Register();
    }

    /// <summary>Called at the start of every Rizia story step, after WarFlags.Sync and Vanilla.Apply.</summary>
    public static void OnStep()
    {
        try
        {
            ApplyDecisionTexts();
            ApplyMedicine();
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"SweepMiddle step failed: {ex.Message}");
        }
    }

    // ------------------------------------------------------------------ war state, read in C#

    private static bool Declared => Variables.GetBool(WarFlags.Declared);
    private static bool Active => Variables.GetBool(WarFlags.Active);
    private static bool PalesWar => Variables.GetBool(WarFlags.PalesWar);
    private static bool Two => Active && PalesWar;
    private static bool Liberated => Variables.GetBool(WarFlags.Liberated);
    private static bool YachtHospital => Variables.GetBool(SweepEarlyT5Family.VarYachtHospital);
    private static bool Over => Variables.GetBool(WarFlags.Over);
    private static bool Lost => Over && !Liberated && !Variables.GetBool(WarFlags.ZilleCityHeld);

    // ------------------------------------------------------------------ decision descriptions

    private sealed record DecisionText(string Name, Func<bool> When, Func<string, string> Rewrite);

    private static readonly List<DecisionText> Texts = new();
    private static readonly Dictionary<string, string> OriginalDescriptions = new(StringComparer.Ordinal);

    /// <summary>First matching rule wins, so list the most specific state first.</summary>
    private static void Text(string name, Func<bool> when, Func<string, string> rewrite) => Texts.Add(new DecisionText(name, when, rewrite));

    /// <summary>Adds a sentence (or a paragraph) before vanilla's trailing cost tag, e.g. "[-2 Budget]", if there is one.</summary>
    private static Func<string, string> Append(string sentence, bool paragraph = false) => original =>
    {
        string body = original.TrimEnd();
        string tag = string.Empty;
        int open = body.LastIndexOf(" [", StringComparison.Ordinal);
        if (body.EndsWith("]", StringComparison.Ordinal) && open > 0)
        {
            tag = body.Substring(open);
            body = body.Substring(0, open).TrimEnd();
        }

        return body + (paragraph ? "\n\n" : " ") + sentence + tag;
    };

    /// <summary>Replaces a phrase of the vanilla description; if vanilla's wording changed, appends instead.</summary>
    private static Func<string, string> Replace(string from, string to, string orAppend) => original =>
        original.Contains(from, StringComparison.Ordinal) ? original.Replace(from, to) : Append(orAppend)(original);

    private static void RegisterDecisionTexts()
    {
        // ---- Turn 7

        // Derdia: Azmal's Golcondists and Smolak's Wehlen.
        Text("Turn07_Decision_DerdiaVisit", () => Active, Append(
            "Derdia's Golcondists despise President Smolak, and the Supreme Wiseman will not have missed that our army is fighting " +
            "the Wehzeks in Zille. Having a friend at Wehlen's back is worth courting, provided we can stomach his asking price."));
        Text("Turn07_Decision_DerdiaVisit", () => Over, Append(
            "Derdia's Golcondists despise President Smolak. With the fighting in Zille behind us, the Supreme Wiseman may weigh " +
            "Rizia as a handy neighbor for his own feud with Wehlen, or as a dangerous power best kept at bay."));

        // The Morellan aircraft arrive in the middle of a war.
        Text("Turn07_Decision_NameRoyalJet", () => Active, Append(
            "While our soldiers fight in Zille, the Air Staff is already pressing for every last one of the new aircraft to be " +
            "sent north instead."));

        // The Pales war decisions, when the Zille war is still being fought (or has just been).
        Text("Turn07_Decision_OP1_MilitiaJoinsWar", () => Active, Append(
            "With much of the regular army still committed in Zille, the reserves have been scraped down to the bone."));
        Text("Turn07_Decision_War_Both_EconomicTurmoil", () => Two, Replace(
            "The invasion of Pales has triggered",
            "The invasion of Pales, coming while the war in Zille is still being fought, has triggered",
            "Coming on top of the war in Zille, the strain on ordinary households has doubled."));
        Text("Turn07_Decision_War_Both_RefugeeStory", () => Declared && !Liberated && Variables.GetBool(WarFlags.Occupied("Mave Nortus")), Append(
            "Shelters across Brenas are already packed with families driven out of Zille and Wehzek-held Mave Nortus, and the " +
            "relief services are running on empty."));
        Text("Turn07_Decision_War_Both_RefugeeStory", () => Declared && !Liberated, Append(
            "Shelters in Mave Nortus are already packed with families who fled the guns in Zille, and the relief services have " +
            "little left to give."));
        Text("Turn07_Decision_War_Both_IndependentJournalism", () => Two, Replace(
            "the war-torn areas of Pales", "the war-torn areas of Pales and Zille",
            "Some of them are also asking to be let into Zille."));

        // A second foreign war while the first is fought.
        Text("Turn07_Decision_VendonesamCivilWarEscalates", () => Two, Append(
            "The General Staff has made its displeasure plain: every unit shipped to Vendonesam is one missing from the fronts " +
            "in Zille and Pales.", true));
        Text("Turn07_Decision_VendonesamCivilWarEscalates", () => Active, Append(
            "The General Staff has put it plainly: every unit shipped to Vendonesam is one missing from the Zille front.", true));

        // Brenas carries the war on its doorstep (Mave Nortus lies on the Zille border).
        Text("Turn07_Decision_ProvincialTaxSubsidyTwo", () => Active, Replace(
            "and Brenas highlights rising unemployment.",
            "and Brenas, its roads full of soldiers bound for Zille and families fleeing it, highlights rising unemployment and the " +
            "cost of a war on its doorstep.",
            "Brenas adds that it is carrying the cost of the Zille war on its doorstep."));
        Text("Turn07_Decision_ProvincialTaxSubsidyTwo", () => Over, Replace(
            "and Brenas highlights rising unemployment.",
            "and Brenas highlights rising unemployment and the burden the Zille war has left on its border towns.",
            "Brenas adds that its border towns are still paying for the Zille war."));

        Text("Turn07_Decision_Protest_LivingStandards", () => Active, Append(
            "Many in the crowd brandish ration cards, and a few hold aloft photographs of sons serving in Zille."));

        // A royal party on the water while soldiers die, or after a defeat.
        Text("Turn07_Decision_RoyalYachtRestorationFinal", () => Active && !YachtHospital, Append(
            "Throwing a celebration on the water while our soldiers fight in Zille will not pass quietly. The Royal Herald will " +
            "hail it as a show of confidence. The Voice of Rizia will have a much uglier name for it.", true));
        Text("Turn07_Decision_RoyalYachtRestorationFinal", () => Lost && !YachtHospital, Append(
            "With the sting of defeat in Zille still raw, a celebration out on the water will not sit well with the public, least " +
            "of all the families of the fallen.", true));
        // divided: Zille city is ours, the rest of the province behind an armistice line
        // (a treaty may have turned the line into a border, or handed over the last Wehzek city: Auremina by the Aure term)
        Text("Turn07_Decision_RoyalYachtRestorationFinal", () => Over && !Liberated && !Lost && !YachtHospital, original =>
        {
            string line = Variables.GetString(ZilleTreaty.VarKind) == "border" ? "the new border" : "the armistice line";
            string lead = Front.Wehzek.Count == 0 ? "With the war in Zille only just settled" : $"With {Front.WehzekWords} still behind {line}";
            return Append($"{lead}, and ink barely dry on the casualty lists in every parish, a celebration out on the water will " +
                          $"draw bitter stares, above all from the families of the fallen.", true)(original);
        });

        // the Rizania went to the Monqiz yards as a hospital ship at Turn 5: nobody is celebrating on her deck
        Text("Turn07_Decision_RoyalYachtRestorationFinal", () => Declared && YachtHospital, Append(
            "With wounded men still lying aboard the Rizania in the Monqiz yards, throwing a celebration on the water would look " +
            "grotesque, and the Voice of Rizia would make sure nobody missed it.", true));

        // ---- Turn 8

        Text("Turn08_Decision_OP2_MilitiaJoinsWar", () => Active, Append(
            "Not one division still fighting in Zille can be spared for Pales."));
        // From Turn 6 on the Zille war is over, but the army that fought it is the army now fighting Pales.
        Text("Turn08_Decision_OP2_MilitiaJoinsWar", () => Over, Append(
            "Many of the regular divisions remain battered and unrecovered from the fighting in Zille."));
        Text("Turn08_Decision_War_Both_ConscriptionLaborShortages", () => Two, Append(
            "Trying to man both Zille and Pales at once has made the shortage bite twice as hard."));
        Text("Turn08_Decision_War_Both_ConscriptionLaborShortages", () => Over, Append(
            "Many of the men drafted for Zille are still in uniform, never released back to their fields and factory floors."));
        Text("Turn08_Decision_War_Both_MothersWarProtest", () => Declared && PalesWar, Replace(
            "as their children are sent to war.",
            "as their children are sent to war, first to Zille and now to Pales.",
            "Many of them have already buried sons who fell in Zille."));
        Text("Turn08_Decision_War_Both_RemembranceCeremony", () => Declared, Append(
            "Families who lost sons in Zille have asked that their boys be honored alongside him."));

        Text("Turn08_Decision_War_UpgradeProductionLinesThree", () => Active, Replace(
            "either by preparing for potential conflicts",
            "either by supplying the war in Zille",
            "The General Staff would like the new output sent to the Zille front."));
        Text("Turn08_Decision_War_UpgradeProductionLinesThree", () => Over && !Liberated, Replace(
            "either by preparing for potential conflicts",
            "either by rearming the divisions that face Wehlen across the armistice line in Zille",
            "The General Staff would like the new output sent to the divisions facing Wehlen across the armistice line."));

        // The army offered to the House of Delegates is the army fighting in Zille.
        Text("Turn08_Decision_HODMilitaryIntervention", () => Active, Append(
            "With most of the army tied up in Zille, the General Staff bristles at the thought of sparing troops to play sentry " +
            "in the House."));

        Text("Turn08_Decision_Vendonesam_TroopsReturn", () => Active, Append(
            "No rest awaits them; the General Staff means to ship them north to Zille within weeks of returning."));

        // The reform rallies take up the war.
        foreach (string rally in new[] { "Turn08_Decision_ReformMovement_Rally", "Turn08_Decision_ReformMovement_Rally_Radical" })
        {
            Text(rally, () => Active, Append("Among the banners are new ones calling for an end to the war in Zille."));
            Text(rally, () => Lost, Append("Many in the crowd are also shouting to know who will answer for the defeat in Zille."));
            Text(rally, () => Over && !Liberated, Append("Several banners raised in the crowd ask plainly what the war in Zille " +
                                                         "was for."));
        }

        // The Auremina concession granted to RRG in the Turn 8 security brief comes with the company.
        foreach (string rrg in new[] { "Turn08_Decision_RRGNationalization", "Turn08_Decision_RRGNationalization_RustyFled" })
        {
            Text(rrg, () => Declared && Variables.GetString(LateT8.VarGold) == "rrg", Append(
                "Nationalizing the company would also sweep the Auremina gold mine concession in Zille, granted to it after the " +
                "fighting, straight into Crown hands."));
        }

        // South Merkopa's new alliance, founded without Wehlen.
        Text("Turn08_Decision_IntermerkopumFounding", () => Declared, Append(
            "Whatever shape the alliance takes, Wehlen will have no seat at the table. From Wraclawitz, President Smolak is already " +
            "sneering at it as a club for Rizia's accomplices."));

        // The wedding committee, in a country at war (or just out of one).
        Text("Turn08_Decision_WeddingCommittee", () => Active, Append(
            "Voices at court have muttered that a lavish wedding sits poorly while blood is still being shed in Zille. Others " +
            "counter that a weary kingdom needs a reason to celebrate now more than ever.", true));
        Text("Turn08_Decision_WeddingCommittee", () => Liberated, Append(
            "With Zille liberated, spirits at court are higher still, and the committee will be expected to find proud seats among " +
            "the guests for a delegation from Zille.", true));
        Text("Turn08_Decision_WeddingCommittee", () => Lost, Append(
            "With the shadow of Zille's defeat still hanging over every conversation, the committee will have to walk a tightrope " +
            "between royal celebration and national mourning.", true));
    }

    private static void ApplyDecisionTexts()
    {
        foreach (var list in new[] { EntityDataManager.decisionsData, EntityDataManager.DecisionsData, EntityDataManager.AllDecisionsData })
        {
            if (list == null)
            {
                continue;
            }

            foreach (DecisionData d in list)
            {
                string name = d?.NameInDatabase;
                DecisionProperties p = d?.DecisionProperties;
                if (name == null || p == null)
                {
                    continue;
                }

                if (name == Medicine)
                {
                    WidenMedicineOption(p);
                }

                DecisionText rule = null;
                bool known = false;
                foreach (DecisionText t in Texts)
                {
                    if (t.Name != name)
                    {
                        continue;
                    }

                    known = true;
                    if (rule == null && t.When())
                    {
                        rule = t;
                    }
                }

                if (!known)
                {
                    continue;
                }

                if (!OriginalDescriptions.TryGetValue(name, out string original))
                {
                    OriginalDescriptions[name] = original = p.Description ?? string.Empty;
                }

                string wanted = rule != null ? rule.Rewrite(original) : original;
                if (p.Description != wanted)
                {
                    p.Description = wanted;
                }
            }
        }
    }

    // ------------------------------------------------------------------ the surplus medicine goes to Zille

    /// <summary>Vanilla's "Send to the war effort" option only exists in the Pales war; it also opens while the Zille war is fought.</summary>
    private static void WidenMedicineOption(DecisionProperties p)
    {
        if (p.Options == null)
        {
            return;
        }

        foreach (var o in p.Options)
        {
            if (o?.Condition != null && o.Condition.Trim() == MedicineWarCondition)
            {
                o.Condition = MedicineWarConditionWide;
            }
        }
    }

    private static void ApplyMedicine()
    {
        // Record where the medicine went on the step after the choice (the war cannot change in between).
        string front = ZilleCampaign.Str(VarMedicineFront); // an unset variable reads "nil"
        if (string.IsNullOrEmpty(front) && Variables.GetBool("RiziaDLC.Decision_Turn08_SurplusOfMedicine_SendToWarEffort") && Active)
        {
            front = PalesWar ? "both" : "zille";
            Variables.Set(VarMedicineFront, front);
        }

        // Before the choice, the texts follow the current state; after it, the recorded front.
        if (string.IsNullOrEmpty(front) && !Variables.GetBool("RiziaDLC.Decision_Turn08_SurplusOfMedicine_SendToWarEffort"))
        {
            front = Active ? (PalesWar ? "both" : "zille") : null;
        }

        if (front == "zille")
        {
            WorldText.News("Turn08_Decision_RH_SurplusOfMedicine_SendToWar", null,
                "In a decisive show of support for our armed forces, the Crown has sent surplus medical stocks straight to the " +
                "Zille front. The shipment draws on earlier healthcare investments that expanded output in Bronaz and Valenqir, " +
                "putting vital treatments right into our soldiers' hands.\n\nSurgeons in the field hospitals behind Mave Nortus " +
                "report remarkable results: wounded men who once would have been invalided home are recovering and rejoining their " +
                "units within weeks. With casualty rates falling, the Crown's devotion to its brave defenders stands beyond question.\n\nHis " +
                "Majesty has turned surplus into strength, proving Rizia's resolve not only to bring Zille home, but to bring " +
                "our soldiers home with it.");
            WorldText.News("Turn08_Decision_V_SurplusOfMedicine_SendToWar", null,
                "Shipping surplus medicine to the troops in Zille may bolster military morale, yet it leaves citizens asking why " +
                "civilian care once again came second. With clinics in Porte Drazon still grappling with shortages, one has to " +
                "wonder how much further the Palace will tilt toward its war.\n\nNobody begrudges a wounded soldier his bandages. " +
                "Still, the war in Zille was the King's choice, while the patients waiting in our public hospital corridors never " +
                "got one.\n\nKeeping an army patched up for battle cannot be the Crown's sole concern. When will ordinary Rizians " +
                "finally receive the healthcare they deserve?");
            WorldText.Report("Turn08_PorteDrazon_Decision_SurplusOfMedicine_SendToWar", null,
                "Sending surplus medical supplies to the Zille campaign has significantly improved care for Rizian soldiers. Field " +
                "hospitals behind Mave Nortus report fewer deaths among the wounded and shorter recovery times, returning troops " +
                "to duty more quickly.\n\nSenior commanders have welcomed the Crown's decision, noting that improved medical support " +
                "has strengthened morale along the front lines.");
            Journal("Turn08_Decision_SurplusOfMedicine_SendToWar", "I ordered our surplus medicine sent straight to Zille to support " +
                                                                   "our troops at the front.");
        }
        else if (front == "both")
        {
            WorldText.News("Turn08_Decision_RH_SurplusOfMedicine_SendToWar", null,
                "The Crown has dispatched surplus medical stocks straight to the front lines in Pales and Zille to back our armed " +
                "forces in the field. Earlier healthcare investments boosted production in Bronaz and Valenqir, ensuring troops " +
                "on both fronts have the vital treatments they need.\n\nCommanders have been quick to praise the swift order, " +
                "crediting the fresh supplies with saving lives and lifting spirits across the ranks. With casualty rates dropping, " +
                "no Rizian can doubt the Kingdom's devotion to its brave defenders.\n\nHis Majesty has put surplus to noble use, " +
                "displaying both foresight and firm dedication to securing Rizia's interests on the battlefield.");
            WorldText.News("Turn08_Decision_V_SurplusOfMedicine_SendToWar", null,
                "Diverting surplus medicine to the troops in Pales and Zille may lift military morale, yet it leaves citizens " +
                "wondering why local healthcare took a back seat again. While clinics in Porte Drazon still struggle with shortages, " +
                "it is fair to ask whether a kingdom fighting two wars at once has any medicine left for anyone else.\n\nKeeping " +
                "troops combat-ready matters, certainly, but must it always come out of public health back home? The move may " +
                "look strategic from the Palace, yet plenty of Rizians are questioning the balance between military demands and " +
                "civilian care.\n\nCombat strength cannot be the Crown's sole concern. When will ordinary citizens finally get " +
                "the healthcare they deserve?");
            WorldText.Report("Turn08_PorteDrazon_Decision_SurplusOfMedicine_SendToWar", null,
                "Surplus medical supplies dispatched to Pales and Zille have markedly improved care for Rizian soldiers on both " +
                "fronts. Field hospitals report fewer casualties and faster recoveries, allowing troops to return to duty more " +
                "quickly.\n\nSenior commanders have commended the Crown's decision, noting that improved medical support has strengthened " +
                "morale along the front lines.");
            Journal("Turn08_Decision_SurplusOfMedicine_SendToWar", "I ordered our surplus medicine sent to support our troops " +
                                                                   "fighting in Pales and Zille.");
        }
        else
        {
            WorldText.RestoreNews("Turn08_Decision_RH_SurplusOfMedicine_SendToWar");
            WorldText.RestoreNews("Turn08_Decision_V_SurplusOfMedicine_SendToWar");
            WorldText.RestoreReport("Turn08_PorteDrazon_Decision_SurplusOfMedicine_SendToWar");
            Journal("Turn08_Decision_SurplusOfMedicine_SendToWar", null);
        }
    }

    // ------------------------------------------------------------------ journal entries

    private static readonly Dictionary<string, string> OriginalJournal = new(StringComparer.Ordinal);

    /// <summary>Rewrites a vanilla journal entry, or puts the original back when <paramref name="text"/> is null.</summary>
    private static void Journal(string name, string text)
    {
        foreach (var list in new[] { EntityDataManager.journalEntriesData, EntityDataManager.JournalEntriesData })
        {
            if (list == null)
            {
                continue;
            }

            foreach (JournalEntryData j in list)
            {
                JournalEntryProperties p = j?.JournalEntryProperties;
                if (p == null || j.NameInDatabase != name)
                {
                    continue;
                }

                if (!OriginalJournal.ContainsKey(name))
                {
                    OriginalJournal[name] = p.Description;
                }

                string wanted = text ?? OriginalJournal[name];
                if (p.Description != wanted)
                {
                    p.Description = wanted;
                }
            }
        }
    }
}
