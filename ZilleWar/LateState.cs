using HarmonyLib;
using Il2Cpp;
using SuzerainModdingKit;
using ConditionalInstruction = Il2Cpp.ConditionalInstructionProperties.ConditionalInstruction;
using GameState = SuzerainModdingKit.GameState;

namespace ZilleWar;

/// <summary>
/// The war's outcome written into vanilla state, once per outcome, plus the standing rules for the rest of the game:
/// - Liberated: RiziaDLC.ZilleReturn_Success = true, Zille under the Crown (ZilleOwnership_RiziaImperii) until the
///   Turn 9 return speech lets the King give it to Brenas, the Reclaimed Territories authority line (+2), the AN
///   protocol and the Zille lease cleared, every referendum flag false, the world map switched (MapChange_Zille).
/// - Lost / ceasefire: ZilleReturn_Success stays false; the handover talks, the referendum and Smolak's "Zille for Pales"
///   call are gated off for every war game (see Register), so the vanilla "Zille lost" lines play with war wording.
/// - After any outcome Wehlen stays Hostile: its negotiating power is held at -6 or lower until a treaty settles Zille, then at -3 (Unfriendly), vanilla's relation rule gets a
///   Hostile row, and relation updates to anything friendlier are turned into Hostile. Wehlen never sits at the
///   Intermerkopum table.
/// - The end summary gets a Zille War line with casualty figures, and the epilogue a war title.
/// </summary>
internal static class LateState
{
    public const string VarOutcomeApplied = "ZilleWar.Late_OutcomeApplied";   // "liberated" | "partial" | "lost"
    public const string VarByForce = "ZilleWar.Outcome_ByForce";              // Zille returned by the sword
    public const string VarZilleLost = "ZilleWar.Outcome_ZilleLost";          // the war ended with Zille city Wehzek
    public const string VarDivided = "ZilleWar.Outcome_ZilleDivided";         // the war ended with Zille city Rizian, the rest Wehzek
    public const string VarTitleRestorer = "ZilleWar.Title_Restorer";
    /// <summary>The Turn 7 answer on who governs a liberated Zille has been written into vanilla's ownership flags.</summary>
    private const string VarAdminSynced = "ZilleWar.Late_AdminSynced";
    /// <summary>The Royal Herald's "Zille Incorporated Into Rizia Imperii" was published after the Turn 9 speech.</summary>
    private const string VarImperiiNews = "ZilleWar.Late_ImperiiNews";

    private const string Wehlen = "Rizia_Country_Wehlen";

    private const string HostileInstruction =
        "UpdateCountryRelationship(\"Rizia_Country_Wehlen\", \"Hostile\");\n" +
        "RiziaDLC.CountryRelation_Wehlen_Allied = false;\n" +
        "RiziaDLC.CountryRelation_Wehlen_Friendly = false;\n" +
        "RiziaDLC.CountryRelation_Wehlen_Neutral = false;\n" +
        "RiziaDLC.CountryRelation_Wehlen_Unfriendly = false;\n" +
        "RiziaDLC.CountryRelation_Wehlen_Hostile = true;";

    private const string UnfriendlyInstruction =
        "UpdateCountryRelationship(\"Rizia_Country_Wehlen\", \"Unfriendly\");\n" +
        "RiziaDLC.CountryRelation_Wehlen_Allied = false;\n" +
        "RiziaDLC.CountryRelation_Wehlen_Friendly = false;\n" +
        "RiziaDLC.CountryRelation_Wehlen_Neutral = false;\n" +
        "RiziaDLC.CountryRelation_Wehlen_Unfriendly = true;\n" +
        "RiziaDLC.CountryRelation_Wehlen_Hostile = false;";

    // After the war Wehlen is Hostile, unless a treaty settled Zille (ZilleTreaty): then Unfriendly.
    private static readonly string OverCondition = $"{WarFlags.X(WarFlags.Over)} && {ZilleTreaty.VarPeace} == false";
    private static readonly string PeaceCondition = $"{WarFlags.X(WarFlags.Over)} && {ZilleTreaty.VarPeace} == true";

    public static bool Declared => Variables.GetBool(WarFlags.Declared);
    public static bool Over => Declared && !WarFlow.AtWar;
    public static bool Liberated => Declared && ZilleCampaign.Liberated;
    public static bool CityHeld => Declared && Variables.GetBool(ZilleOperation.CapturedVar("Zille"));
    public static bool Partial => Over && !ZilleCampaign.Liberated && CityHeld;
    public static bool Lost => Over && !ZilleCampaign.Liberated && !CityHeld;

    public static void Register()
    {
        foreach (string v in new[] { VarOutcomeApplied, VarByForce, VarZilleLost, VarDivided, VarTitleRestorer, VarAdminSynced, VarImperiiNews }.Concat(SumVars))
        {
            Variables.Register(v);
        }

        foreach (string v in SumVars)
        {
            Vanilla.Expose(v);
        }

        foreach (string v in new[] { VarByForce, VarZilleLost, VarDivided, VarTitleRestorer })
        {
            Vanilla.Expose(v);
        }

        // The vanilla handover pipeline never runs in a war game: no airship talks, no referendum, no Wehzek
        // co-belligerence in Pales, no mediation between Smolak and Derdia.
        Vanilla.Gate("Turn08_FPnT_ZilleNegotiations", WarFlags.XPeace);
        Vanilla.Gate("Turn9_FPnT_ZilleReferendum", WarFlags.XPeace);
        Vanilla.Gate("Turn9_FPnT_ZilleReferendumInterference", WarFlags.XPeace);
        Vanilla.Gate("Turn9_FPnT_CallWithSmolak", WarFlags.XPeace);
        Vanilla.Gate("Turn08_Decision_MediateDerdiaWehlen", WarFlags.XPeace);
        Vanilla.Gate("Turn10_Decision_PalesReconstruction_Annex_NoReform_Wehlen", WarFlags.XPeace);

        // A king who declared war is never "the Peaceful".
        foreach (string ci in new[] { "LateTraits_Turn08_Step08", "LateTraits_Turn09_Step015", "LateTraits_Turn10_Step018" })
        {
            Vanilla.GateInstruction(ci, "Trait_PacifistKing = true", WarFlags.XPeace);
        }

        RegisterNews();
    }

    // ------------------------------------------------------------------ every step

    public static void OnStep()
    {
        bool declared = Declared;
        OverrideTexts(declared);
        if (!declared)
        {
            return;
        }

        PatchRelationsInstruction();
        // War_WehlenJoined is never touched (house rule): only the gated Turn 9 Smolak call sets it.
        Lua("Variable[\"RiziaDLC.Trait_PacifistKing\"] = false; " +
            "Variable[\"RiziaDLC.Turn08_Wehlen_SmolakInvitedToWedding\"] = false; " +
            "Variable[\"RiziaDLC.Diplomacy_Wehlen_IntermerkopumPotential\"] = false; " +
            "Variable[\"RiziaDLC.Diplomacy_Wehlen_IntermerkopumApproved\"] = false; " +
            "Variable[\"RiziaDLC.Policy_Diplomacy_TradeDeal_Wehlen\"] = false; " +
            "Variable[\"RiziaDLC.Situation_Diplomacy_Wehlen_ImportTobacco\"] = false; " +
            "Variable[\"RiziaDLC.Situation_Diplomacy_Wehlen_ExportGas\"] = false; " +
            "Variable[\"RiziaDLC.Policy_Economy_WehlenPipeline_Project\"] = false; " +
            "Variable[\"RiziaDLC.ZilleReferendum_Approved\"] = false; " +
            "Variable[\"RiziaDLC.ZilleReferendum_Disapproved\"] = false; " +
            "Variable[\"RiziaDLC.ZilleReferendum_NotStoppedByAN\"] = false; " +
            "Variable[\"RiziaDLC.ZilleReferendum_SmolakOffer_Accepted\"] = false; " +
            "Variable[\"RiziaDLCText.IntermerkopumCountries\"] = \"Pales, Derdia and Morella\"; " +
            $"if Variable[\"{VarTitleRestorer}\"] == nil then Variable[\"{VarTitleRestorer}\"] = false end; " +
            $"if Variable[\"{VarByForce}\"] == nil then Variable[\"{VarByForce}\"] = false end; " +
            $"if Variable[\"{VarZilleLost}\"] == nil then Variable[\"{VarZilleLost}\"] = false end; " +
            $"if Variable[\"{VarDivided}\"] == nil then Variable[\"{VarDivided}\"] = false end;");

        if (Over)
        {
            KeepWehlenHostile();
            ApplyOutcome();
        }

        PublishImperii();
        UpdateSummary();
        AddWarTitle();
    }

    /// <summary>The Turn 9 speech's Crown choice (c440) sets a flag no vanilla item reads; the Royal Herald story is published from it.</summary>
    private static void PublishImperii()
    {
        if (!Liberated || Variables.GetBool(VarImperiiNews) || !Variables.GetBool("RiziaDLCSupport.News_Turn09_RH_ZilleReturn_GiveToRiziaImperii"))
        {
            return;
        }

        Variables.Set(VarImperiiNews, true);
        NewsWire.Publish("L9_ZilleImperii", "RH", "Zille Incorporated Into Rizia Imperii",
            "The Palace has made its decision clear: Zille, back under the Rizian flag, will not rejoin its historical province " +
            "of Brenas. Administration of the region goes directly to Rizia Imperii instead.\n\nKing Romus has played a shrewd " +
            "hand. Folding Zille straight into the Kingdom's central capital region anchors it firmly inside Rizia proper, settling " +
            "its status beyond any further question.");
    }

    private static void ApplyOutcome()
    {
        string applied = Variables.GetString(VarOutcomeApplied) ?? string.Empty;
        if (Liberated && applied != "liberated")
        {
            Variables.Set(VarOutcomeApplied, "liberated");
            Variables.Set(VarByForce, true);
            Variables.Set(VarZilleLost, false);
            Variables.Set(VarDivided, false);
            // The Crown governs Zille (military government) until the Turn 9 return speech, where the King may hand
            // it to Brenas. The speech's own scripts are adjusted so the authority line is not counted twice.
            Lua("Variable[\"RiziaDLC.ZilleReturn_Success\"] = true; " +
                // the Turn 7 war debate (EarlyT7) may already have decided who administers Zille
                "if Variable[\"ZilleWar.E7_ZilleAdmin\"] == \"brenas\" then Variable[\"RiziaDLC.ZilleOwnership_Brenas\"] = true; Variable[\"RiziaDLC.ZilleOwnership_RiziaImperii\"] = false " +
                "elseif Variable[\"RiziaDLC.ZilleOwnership_Brenas\"] ~= true then Variable[\"RiziaDLC.ZilleOwnership_RiziaImperii\"] = true end; " +
                "if (Variable[\"RiziaDLC.Authority_Modifier_TerritorialReclaimation\"] or 0) < 1 then " +
                "  if Variable[\"RiziaDLC.ZilleOwnership_Brenas\"] == true then Variable[\"RiziaDLC.Authority_Modifier_TerritorialReclaimation\"] = 1 " +
                "  else Variable[\"RiziaDLC.Authority_Modifier_TerritorialReclaimation\"] = 2 end end; " +
                "Variable[\"RiziaDLC.Situation_Diplomacy_AN_ThreatMitigationProtocol\"] = false; " +
                "Variable[\"RiziaDLC.Policy_Diplomacy_ZLLAActive\"] = false; " +
                "Variable[\"RiziaDLC.ZilleReferendum_StoppedByAN\"] = false; " +
                "Variable[\"RiziaDLC.ZilleReferendum_Won\"] = false; " +
                "Variable[\"RiziaDLC.ZilleReferendum_Lost\"] = false; " +
                "Variable[\"RiziaDLC.Turn08_ZilleNeg_GiveSmolakEstelasHome\"] = false; " +
                "Variable[\"RiziaDLC.Situation_Law_WehlenRights_Full\"] = false; " +
                "Variable[\"RiziaDLC.Situation_Law_WehlenRights_WorkersOnly\"] = false; " +
                "EvaluateConditionalInstruction(\"MapChange_Zille\");");
            Core.Log.Msg("Zille liberated: ZilleReturn_Success set, Zille under the Crown, map switched.");
        }

        // The liberation comes before the Turn 7 House debate, so the debate's answer (EarlyT7) is written into vanilla's
        // ownership flags when it is given: Brenas (+House Sazon, the +1 Reclaimed Territories line) or the Crown (+2). Once,
        // and only before the Turn 9 return speech, which decides it again on its own.
        string admin = Variables.GetString(EarlyT7.VarZilleAdmin) ?? string.Empty;
        if (Liberated && admin is "brenas" or "imperii" && !Variables.GetBool(VarAdminSynced) && Turn < 9)
        {
            Variables.Set(VarAdminSynced, true);
            bool brenas = admin == "brenas";
            Lua($"Variable[\"RiziaDLC.ZilleOwnership_Brenas\"] = {(brenas ? "true" : "false")}; " +
                $"Variable[\"RiziaDLC.ZilleOwnership_RiziaImperii\"] = {(brenas ? "false" : "true")}; " +
                $"Variable[\"RiziaDLC.Authority_Modifier_TerritorialReclaimation\"] = {(brenas ? 1 : 2)};");
            Core.Log.Msg($"Zille is governed by {(brenas ? "Brenas" : "the Crown")}, as the King told the House on Turn 7.");
        }
        else if (!ZilleCampaign.Liberated && CityHeld && applied != "partial" && applied != "liberated")
        {
            Variables.Set(VarOutcomeApplied, "partial");
            Variables.Set(VarDivided, true);
            Variables.Set(VarZilleLost, false);
            Lua("Variable[\"RiziaDLC.ZilleReturn_Success\"] = false;");
            Core.Log.Msg("Zille war over with Zille city held: the region is divided.");
        }
        else if (!ZilleCampaign.Liberated && !CityHeld && applied != "lost" && applied != "liberated")
        {
            Variables.Set(VarOutcomeApplied, "lost");
            Variables.Set(VarZilleLost, true);
            Variables.Set(VarDivided, false);
            Lua("Variable[\"RiziaDLC.ZilleReturn_Success\"] = false;");
            Core.Log.Msg("Zille war lost: Zille stays Wehzek.");
        }
    }

    // ------------------------------------------------------------------ Wehlen stays hostile

    private static void KeepWehlenHostile()
    {
        if (Variables.GetBool(ZilleTreaty.VarPeace))
        {
            float np = Variables.GetFloat("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower");
            if (np > -1f || np < -4f)
            {
                Variables.Set("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower", -3);
            }

            Lua("Variable[\"RiziaDLC.CountryRelation_Wehlen_Allied\"] = false; Variable[\"RiziaDLC.CountryRelation_Wehlen_Friendly\"] = false; " +
                "Variable[\"RiziaDLC.CountryRelation_Wehlen_Neutral\"] = false; Variable[\"RiziaDLC.CountryRelation_Wehlen_Unfriendly\"] = true; " +
                "Variable[\"RiziaDLC.CountryRelation_Wehlen_Hostile\"] = false; " +
                "UpdateCountryRelationship(\"Rizia_Country_Wehlen\", \"Unfriendly\");");
            return;
        }

        if (Variables.GetFloat("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower") > -6f)
        {
            Variables.Set("RiziaDLC.Diplomacy_Wehlen_NegotiatingPower", -6);
        }

        Lua("Variable[\"RiziaDLC.CountryRelation_Wehlen_Allied\"] = false; Variable[\"RiziaDLC.CountryRelation_Wehlen_Friendly\"] = false; " +
            "Variable[\"RiziaDLC.CountryRelation_Wehlen_Neutral\"] = false; Variable[\"RiziaDLC.CountryRelation_Wehlen_Unfriendly\"] = false; " +
            "Variable[\"RiziaDLC.CountryRelation_Wehlen_Hostile\"] = true; " +
            "UpdateCountryRelationship(\"Rizia_Country_Wehlen\", \"Hostile\");");
    }

    /// <summary>Vanilla recomputes Wehlen's relation after every fragment; after the war the Hostile row wins.</summary>
    private static void PatchRelationsInstruction()
    {
        foreach (var list in new[] { EntityDataManager.conditionalInstructionData, EntityDataManager.ConditionalInstructionData })
        {
            if (list == null)
            {
                continue;
            }

            foreach (ConditionalInstructionData c in list)
            {
                var rows = c?.NameInDatabase == "Relations_Wehlen" ? c.ConditionalInstructionProperties?.ConditionalInstructions : null;
                if (rows == null)
                {
                    continue;
                }

                bool patched = false;
                foreach (ConditionalInstruction r in rows)
                {
                    patched |= r?.Condition == OverCondition;
                }

                if (!patched)
                {
                    rows.Insert(0, new ConditionalInstruction { Condition = OverCondition, Instruction = HostileInstruction });
                    rows.Insert(0, new ConditionalInstruction { Condition = PeaceCondition, Instruction = UnfriendlyInstruction });
                    rows.Add(new ConditionalInstruction { Condition = OverCondition, Instruction = HostileInstruction });
                    rows.Add(new ConditionalInstruction { Condition = PeaceCondition, Instruction = UnfriendlyInstruction });
                }
            }
        }
    }

    // ------------------------------------------------------------------ news and reports

    private static void RegisterNews()
    {
        Func<bool> war = () => Declared;
        Func<bool> cityOurs = () => Declared && (ZilleCampaign.Liberated || CityHeld);

        // peacetime Zille-under-Wehlen flavor that a war makes false
        foreach (string n in new[]
                 {
                     "RD_G_BuildMaveNortusIntelligenceHub", "RD_V_BuildMaveNortusIntelligenceHub",
                     "Turn08_RH_ZilleSupportBoycott", "Turn08_V_DerdianMercenariesRevealed",
                     "Turn09_G_DerdiaWehlenOil", "Turn09_G_PrayerCorridorBoth", "Turn09_G_PrayerCorridorDerdia", "Turn09_G_PrayerSeaRoute",
                 })
        {
            Vanilla.HideNews(n, war);
        }

        Vanilla.HideNews("Turn08_G_ZilleTensionsRise", cityOurs);
        // Vanilla wires this item to the Pales unification refusal, not to the Turn 9 speech's Crown choice: hidden in every war
        // game, and the speech's own flag publishes it (PublishImperii) after a liberation.
        Vanilla.HideNews("Turn09_RH_ZilleReturn_GiveToRiziaImperii", war);

        foreach (string r in new[]
                 {
                     "Turn08_PorteDrazon_InovitzConcertCancelled", "Turn08_Zille_ATAOrganiseBoycott",
                     "Turn09_Nanta_DiscardedBallotsDiscovered", "Turn09_Wehlen_Decision_LeaveAllianceOfNations_Leave",
                     "Turn09_Wehlen_Decision_NationalDestabilization_Violence", "Turn09_Wehlen_IntermerkopumAccept",
                     "Turn09_Wehlen_IntermerkopumRefusal_NoZille", "Turn09_Wehlen_IntermerkopumRefusal_Zille",
                     "Construction_Wehlen_PipelineCompleted", "Turn09_MaveNortus_SmolakCall_WehlenJoinsWar", "Turn10_Wehlen_ZilleTransferred",
                 })
        {
            Vanilla.HideReport(r, war);
        }

        // Vanilla city reports filed from a Rizian town that Wehzek troops still hold: no rally, hub or coast guard works there.
        foreach ((string town, string[] reports) in new[]
                 {
                     ("Mave Nortus", new[]
                     {
                         "Turn06_MaveNortus_IntelligenceTrainingOperations", "Turn07_MaveNortus_IntelligenceInsertion",
                         "Turn08_MaveNortus_IntelligenceServiceSearchesVina", "Turn09_ReformDeclaration_SuOminaGathering",
                         // works ordered before the town fell that finish while it is Wehzek
                         "Survey_MaveNortus_Mining", "Construction_MaveNortus_IntelligenceHubCompleted",
                     }),
                     ("Jales", new[]
                     {
                         "Turn06_Jales_CoastGuardIncreasesPresence", "Turn09_Unrest_WruhecistsAttackReformRally",
                         "Construction_Jales_BomberPlaneFactoryCompleted", "Construction_Jales_FighterPlaneFactoryCompleted",
                         "Construction_Jales_BorderPostUpgraded", "RD_Jales_JalesGolcondistSanctuary_Completed",
                         "RD_Jales_JalesWruhecistSanctuary_Completed", "Survey_Jales_Mining",
                     }),
                 })
        {
            string occupied = WarFlags.Occupied(town);
            foreach (string r in reports)
            {
                Vanilla.HideReport(r, () => Declared && Variables.GetBool(occupied));
            }
        }

        Vanilla.HideReport("Turn08_Zille_SOOfficialAssassination", cityOurs);
        Vanilla.HideReport("Turn08_Zille_IntelligenceHubActivated", cityOurs);
    }

    private sealed record TextSwap(bool IsNews, string Name, Func<bool> When, string Title, string Text);

    private static readonly List<TextSwap> Swaps = new()
    {
        // Turn08_G_LespiaEvidenceReleased is rewritten by WorldPress (one owner, so the text never flips).
        new(true, "Turn09_RH_ZilleReturnSpeech_Negociations", () => Liberated, "Zille Reunites with Rizia: A Triumph of Arms",
            "A quarter of a century under a foreign flag is over, and Zille has formally rejoined the Kingdom. In the city's main " +
            "square, its Wehzek name already pried off the street signs, today's ceremony set the royal seal on what the Royal " +
            "Army won in battle.\n\nHis Majesty paid tribute to the soldiers who fell between the river and the sea, while thousands " +
            "of Zilleans roared for the King who refused to wait on Wehlen's leave to bring them home."),
        new(false, "Turn09_Nanta_StreetFestival", () => Liberated, "Nanta Holds Its First Festival Since The Shelling",
            "For two days, music carried across Nanta in a street festival pulled together on short notice, the first since the " +
            "fighting reached the city. Rizian and Wehzek families sat side by side at the same tables, even when they did not " +
            "sing the same songs, and down in the harbor district, lanterns swung from window frames still missing their glass."),
        new(false, "Turn10_Report_NewGov_SmolakReef", () => Liberated, "Smolak Reef Initiative",
            "Hauling down dozens of Smolak's statues and sinking them in the Gulf of Moridia as artificial reefs has gone over " +
            "warmly across Zille. Nanta's Wehzek minority sees it differently, condemning the move as a victor's vandalism, though " +
            "that has not stopped Zillean fishermen from christening the site Wiktor's Rest."),
        // Turn 10 Foreign Affairs epic choice (Part or Lost games): no Rizian camp in a town Wehzek troops hold
        new(false, "Turn10_Report_NewGov_Epic_OperationSanctuary", () => Declared && Variables.GetBool(WarFlags.Occupied("Mave Nortus")),
            "Operation Sanctuary",
            "Thousands of families have crossed the border under Rizia's drive to aid Zillean refugees and resistance members. " +
            "Because Wehzek forces still occupy Mave Nortus, temporary camps have been pitched in Sallabes and Elle Nors instead."),
        new(false, "Turn10_Report_NewGov_Epic_OperationSanctuary", () => Declared && !Variables.GetBool(WarFlags.Occupied("Mave Nortus")),
            "Operation Sanctuary",
            "Thousands of families have crossed the border under Rizia's drive to aid Zillean refugees and resistance members, " +
            "filling newly pitched temporary camps in Sallabes and Mave Nortus."),
    };

    private static readonly Dictionary<string, (string title, string text)> Originals = new(StringComparer.Ordinal);

    private static void OverrideTexts(bool declared)
    {
        if (!declared && Originals.Count == 0)
        {
            return;     // nothing swapped in this session, so nothing to put back (peace games: no scan of the news and report lists)
        }

        foreach (TextSwap s in Swaps)
        {
            bool on = declared && Safe(s.When);
            if (s.IsNews)
            {
                foreach (var list in new[] { EntityDataManager.newsData, EntityDataManager.NewsData })
                {
                    if (list == null)
                    {
                        continue;
                    }

                    foreach (NewsData n in list)
                    {
                        if (n?.NameInDatabase == s.Name && n.NewsProperties != null)
                        {
                            Apply("n:" + s.Name, on, s, () => (n.NewsProperties.Title, n.NewsProperties.Description),
                                (t, d) => { n.NewsProperties.Title = t; n.NewsProperties.Description = d; });
                        }
                    }
                }
            }
            else
            {
                foreach (var list in new[] { EntityDataManager.reportsData, EntityDataManager.ReportsData })
                {
                    if (list == null)
                    {
                        continue;
                    }

                    foreach (ReportData r in list)
                    {
                        if (r?.NameInDatabase == s.Name && r.ReportProperties != null)
                        {
                            Apply("r:" + s.Name, on, s, () => (r.ReportProperties.Title, r.ReportProperties.Description),
                                (t, d) => { r.ReportProperties.Title = t; r.ReportProperties.Description = d; });
                        }
                    }
                }
            }
        }
    }

    private static void Apply(string key, bool on, TextSwap s, Func<(string, string)> get, Action<string, string> set)
    {
        (string title, string text) = get();
        if (on)
        {
            if (text != s.Text)
            {
                Originals.TryAdd(key, (title, text));
                set(s.Title, s.Text);
            }
        }
        else if (text == s.Text && Originals.TryGetValue(key, out var o))
        {
            set(o.title, o.text);
        }
    }

    // ------------------------------------------------------------------ end summary and epilogue title

    private const string SummaryLib = "ZilleWar.War_Zille_Liberated == true";
    private static readonly string SummaryPart = $"{WarFlags.X(WarFlags.Over)} && {WarFlags.X(WarFlags.Liberated, false)} && {WarFlags.X(WarFlags.ZilleCityHeld)}";
    private static readonly string SummaryLost = $"{WarFlags.X(WarFlags.Over)} && {WarFlags.X(WarFlags.Liberated, false)} && {WarFlags.X(WarFlags.ZilleCityHeld, false)}";

    /// <summary>Estimated men killed, wounded or missing over all operations (same estimate as the after-action reports).</summary>
    public static (int ours, int theirs) Casualties()
    {
        int ours = 0, theirs = 0;
        for (int k = 1; k <= ZilleCampaign.MaxOperations; k++)
        {
            int p = Variables.GetInt(ZilleCampaign.PlayerDeadVar(k)), e = Variables.GetInt(ZilleCampaign.EnemyDeadVar(k));
            ours += p <= 0 ? 0 : p * 850 + (p * 137 + 7 * 31) % 300;
            theirs += e <= 0 ? 0 : e * 850 + (e * 137 + 13 * 31) % 300;
        }

        return (ours, theirs);
    }

    private static readonly string[] SumVars = Enumerable.Range(1, 8).Select(i => $"ZilleWar.Sum_Row{i}").ToArray();

    private static string Cities(int n) => n switch { 0 => "none", 1 => "one", 2 => "two", 3 => "three", _ => "all four" };

    /// <summary>The ending screen's Zille statistics: one sentence per fact, each with its own boolean row condition, written at runtime
    /// from the real numbers (casualties scaled like the after-action reports). Only in a war game that has ended.</summary>
    private static void UpdateSummary()
    {
        bool over = Over;
        (int ours, int theirs) = Casualties();
        // vanilla writes "1,325" whatever the player's locale
        string o = ours.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), t = theirs.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        string casualties = null;
        if (ours > 0 && theirs > 0)
        {
            casualties = $"By the end of the Zille War, {o} Rizian and {t} Wehzek soldiers were dead, wounded, or missing.";
        }
        else if (ours > 0)
        {
            casualties = $"By the end of the Zille War, {o} Rizian soldiers were dead, wounded, or missing.";
        }

        // offensives actually fought (a T5 hold leaves two offensives under a Phase III number)
        int phases = ZilleCampaign.OperationsDone;
        bool paused = phases == 2 && Variables.GetInt(WarCouncil.VarHeldTurn) > 0;
        // Cities the phases took (a city handed over by a treaty was not taken by Rizian forces), and those Wehzek
        // counterattacks won back and kept.
        var fought = Front.All.ToList();
        var everTaken = Front.Cities.Where(c => fought.Any(p => p.Gained.Contains(c))).ToList();
        var wonBack = everTaken.Where(c => !Variables.GetBool(ZilleOperation.CapturedVar(c)) && fought.Any(p => p.Lost.Contains(c))).ToList();
        string operation = phases <= 0 ? null
            : $"Rizia waged Operation Northern Crown over {(phases == 1 ? "one offensive" : phases == 2 ? "two offensives" : "three offensives")}" +
              (paused ? ", with a month's pause between them" : string.Empty) + ", and Rizian forces took " +
              $"{Cities(everTaken.Count)} of the four cities of the Zille province" +
              (wonBack.Count > 0 ? $", though Wehzek counterattacks won back {Front.Join(wonBack)}." : ".");

        // the King's own ceasefire, or Smolak's offer accepted on the telephone on Smolak's terms
        bool smolakCease = Variables.GetString(SupplyWar.VarCeasefireTerms) is "full" or "reduced" or "rights";
        string ceasefire = !Variables.GetBool(WarFlags.Ceasefire) ? null
            : smolakCease ? "President Smolak put a ceasefire on the table, the King accepted, and the firing died out along the " +
                            "line of contact."
            : "At the King's initiative, a ceasefire took hold and the guns fell quiet on the line of contact.";

        string kind = Variables.GetString(ZilleTreaty.VarKind) ?? string.Empty;
        bool signed = Variables.GetBool(ZilleTreaty.VarSigned);
        bool wehlenPays = Variables.GetInt(ZilleTreaty.ModReparations) > 0;
        bool riziaPays = Variables.GetString(LateT8.VarTerms) == "paid";
        // the King's decree suspending the installments (WarDecrees, "Suspend Reparation Payments to Wehlen")
        bool suspended = Variables.GetBool("ZilleWar.Decree_SuspendReparations");
        string treaty;
        if (!signed || kind is "" or "none")
        {
            treaty = "The Zille War ended without a peace treaty.";
        }
        else
        {
            treaty = kind switch
            {
                "renounced" => "At the Treaty of Kreleck, Wehlen renounced every claim to Zille" + (wehlenPays ? " and agreed to pay reparations." : "."),
                "border" when ZilleCampaign.Liberated => "At the Treaty of Kreleck, Wehlen recognized the Strait of Kreleck as the border" + (wehlenPays ? " and agreed to pay reparations." : "."),
                "border" => "The Mave Nortus Treaty turned the armistice line into the border" + (wehlenPays ? ", and Wehlen agreed to pay reparations." : "."),
                "accord" => "At Mave Nortus, the armistice commission settled prisoners and damages while leaving Rizia's claim " +
                            "to all of Zille intact.",
                "recognized" => "At Wraclawitz, Rizia recognized Wehzek sovereignty over Zille" +
                                (suspended ? " and agreed to pay reparations, until the King suspended them." : riziaPays ? " and paid reparations." : "."),
                "terms" => "At Wraclawitz, Rizia signed Wehzek terms" +
                           (suspended ? ", agreed to pay reparations until the King suspended them," : riziaPays ? ", paid reparations" : "") +
                           " and kept its claim to Zille on paper.",
                _ => "The Zille War ended without a peace treaty.",
            };
        }

        // after a lost war the treaty's "held" and "released" speak of Rizian soldiers in Wehzek camps
        string pow = Lost ? Variables.GetString(LateT8.VarPrisoners) switch
        {
            _ when Variables.GetBool("ZilleWar.Decree_RansomSoldiers") => "Rizia paid ransom to bring home its soldiers captured " +
                                                                          "in Zille.",
            "released" => "Wehlen freed the Rizian soldiers captured in Zille and sent them home.",
            "held" => "Rizian soldiers captured in Zille remained in Wehzek captivity.",
            _ => null,
        } : Variables.GetString(LateT8.VarPrisoners) switch
        {
            "released" => "Wehzek troops captured in the Zille War were freed and sent back home.",
            "ransomed" => "Captured Wehzek officers from Zille were released for ransom, while the rest went home free.",
            "exchanged" => "Both sides traded their Zille War prisoners man for man.",
            "held" => "Wehzek prisoners of war remained in Rizian custody.",
            _ => null,
        };

        string embargo = Variables.GetBool(LateT9.VarEmbargoLifted) ? "With the war over, Rumburg dropped its embargo on Wehzek " +
                                                                      "oil at Queen Beatrice's request."
            : SupplyWar.RumburgOilCut ? "Throughout the war, Rumburg refused to buy a drop of Wehzek oil."
            : SupplyWar.RumburgOilHalved ? "Throughout the war, Rumburg cut its Wehzek oil orders in half."
            : null;

        string square = Variables.GetString(VictoryParade.VarSquare) switch
        {
            "fedo" => "In Zille city, the square Wehlen had dedicated to Smolak shed his name and took back its old one: Fedo " +
                      "Square.",
            "liberation" => "In Zille city, the square Wehlen had dedicated to Smolak shed his name to become Liberation Square.",
            "romus" => "In Zille city, the square Wehlen had dedicated to Smolak shed his name to become Romus Square.",
            "fallen" => "In Zille city, the square Wehlen had dedicated to Smolak shed his name to become the Square of the Fallen.",
            _ => null,
        };

        // Lespia's price for closing the Strait of Kreleck outlasts the war: an island for fifty years, or the Aureus gas for the reign
        bool lease = Variables.GetBool(SupplyWar.VarLespiaLease);
        bool gas = Variables.GetBool(SupplyWar.VarLespiaGasDeal) && !Variables.GetBool(SupplyWar.VarLespiaWithdrawn);
        string strait = lease && gas
            ? "As the price for closing the Strait of Kreleck, the King leased Caleqabiz to Lespia for fifty years and sold it " +
              "discounted Aureus gas for the rest of his reign."
            : lease ? "As the price for closing the Strait of Kreleck, the King leased the island of Caleqabiz to Lespia for fifty " +
                      "years."
            : gas ? "As the price for closing the Strait of Kreleck, the King sold Lespia discounted Aureus gas for the rest of " +
                    "his reign."
            : null;

        string[] sums = { casualties, operation, ceasefire, treaty, pow, embargo, square, strait };
        for (int i = 0; i < sums.Length; i++)
        {
            Variables.Set(SumVars[i], over && sums[i] != null);
        }

        var lines = new List<(string cond, string text)>
        {
            (SummaryLib, "After a quarter of a century under Wehzek rule, Rizia took Zille back by force of arms."),
            // the treaty's Auremina term can leave no city Wehzek; a border treaty replaces the armistice line
            (SummaryPart, Front.Wehzek.Count == 0
                ? "By the close of the Zille War, every city in the province was back in Rizian hands, the last of them returned " +
                  "under the Mave Nortus Treaty."
                : $"The Zille War divided the province along {(Variables.GetString(ZilleTreaty.VarKind) == "border" ? "a new border" : "the armistice line")}, " +
                  $"leaving {Front.HeldWords} in Rizian hands and {Front.WehzekWords} still Wehzek."),
            (SummaryLost, Front.Held.Count > 0
                ? $"Rizia lost the war for Zille: Zille city remained under Wehzek control, even though {Front.HeldWords} stayed " +
                  $"behind Rizian lines."
                : "Rizia lost the war for Zille, leaving Wehlen with a tighter grip on the region."),
        };
        for (int i = 0; i < sums.Length; i++)
        {
            lines.Add((WarFlags.X(SumVars[i]), sums[i] ?? string.Empty));
        }

        foreach (var list in new[] { EntityDataManager.summarySegmentData, EntityDataManager.SummarySegmentData })
        {
            if (list == null)
            {
                continue;
            }

            foreach (SummarySegmentData d in list)
            {
                var rows = d?.NameInDatabase == "Rizia_SummarySegment_2" ? d.SummarySegmentProperties?.SegmentConditions : null;
                if (rows == null)
                {
                    continue;
                }

                for (int i = lines.Count - 1; i >= 0; i--)
                {
                    SummarySegmentProperties.SummarySegmentCondition row = null;
                    foreach (SummarySegmentProperties.SummarySegmentCondition r in rows)
                    {
                        if (r?.Condition == lines[i].cond)
                        {
                            row = r;
                        }
                    }

                    if (row == null)
                    {
                        row = new SummarySegmentProperties.SummarySegmentCondition { Condition = lines[i].cond };
                        rows.Insert(0, row);
                    }

                    row.Text = lines[i].text;
                }
            }
        }
    }

    private static readonly string TitleCondition = WarFlags.X(VarTitleRestorer);

    private static void AddWarTitle()
    {
        foreach (var list in new[] { EntityDataManager.compassTitleData, EntityDataManager.CompassTitleData })
        {
            if (list == null)
            {
                continue;
            }

            foreach (CompassTitleData d in list)
            {
                var rows = d?.NameInDatabase == "Rizia_Compass_Title" ? d.CompassTitleProperties?.TitleConditions : null;
                if (rows == null)
                {
                    continue;
                }

                bool has = false;
                foreach (CompassTitleProperties.CompassTitleCondition r in rows)
                {
                    has |= r?.Condition == TitleCondition;
                }

                if (!has)
                {
                    rows.Insert(Math.Min(3, rows.Count), new CompassTitleProperties.CompassTitleCondition { Text = "the Restorer", Condition = TitleCondition });
                }
            }
        }
    }

    // ------------------------------------------------------------------ helpers

    public static void Lua(string code)
    {
        try
        {
            Il2CppPixelCrushers.DialogueSystem.Lua.Run(LuaFix.Rewrite(code));
        }
        catch (Exception ex)
        {
            Core.Log.Warning($"Late Lua failed: {ex.Message}");
        }
    }

    private static bool Safe(Func<bool> f)
    {
        try
        {
            return f();
        }
        catch
        {
            return false;
        }
    }

    public static int Turn => GameState.CurrentTurnNum ?? 0;
    public static int Step => GameState.CurrentStepNum ?? 0;
}

/// <summary>After the war, any friendlier relation with Wehlen that a script asks for becomes Hostile.</summary>
[HarmonyPatch(typeof(TokenInformationPanel), nameof(TokenInformationPanel.UpdateCountryRelationship))]
internal static class Patch_WehlenStaysHostile
{
    private static void Prefix(string countryNameInDatabase, ref string relationship)
    {
        if (countryNameInDatabase == "Rizia_Country_Wehlen" && relationship is "Allied" or "Friendly" or "Neutral" or "Unfriendly"
            && Variables.GetBool(WarFlags.Declared) && !WarState.Active && !Variables.GetBool(WarState.VarActive))
        {
            // a treaty that settled Zille (ZilleTreaty.VarPeace) leaves Wehlen Unfriendly, not Hostile
            relationship = Variables.GetBool(ZilleTreaty.VarPeace) ? "Unfriendly" : "Hostile";
        }
    }
}
