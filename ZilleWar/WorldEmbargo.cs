using Il2Cpp;
using SuzerainModdingKit;
using SuzerainModdingKit.VanillaData;

namespace ZilleWar;

/// <summary>
/// The Valgslandian and CSP embargo. Vanilla already has the line "-2 per turn from Reduced Trade from the CSP"
/// (Rizia_Budget_Modifier_EastTradeReduced, value RiziaDLC.Budget_Modifier_EastTradeReduced) for a Rizia at odds with
/// Valgsland. A declaration of war on Contana's client brings it on at once, as an embargo: the same line, so the two can
/// never stack, with its condition widened and its wording changed. Vanilla's own exclusions stay (Caleqabiz given to the
/// CSP, a communist-leaning King). Vanilla's Turn 5 notice of the same penalty is replaced by the embargo's news.
/// </summary>
internal static class WorldEmbargo
{
    private const string Line = "Rizia_Budget_Modifier_EastTradeReduced";
    private const string WarCondition =
        "ZilleWar.War_Declared == true && (ZilleWar.War_Active == true || ZilleWar.ZilleCity_Held == true || ZilleWar.War_Zille_Liberated == true) && ZilleWar.Treaty_Peace == false && RiziaDLC.Policy_Diplomacy_Caleqabiz_ValgslandCSP == false && RiziaDLC.Trait_CommieKing == false";
    private const string VarAnnounced = "ZilleWar.World_EmbargoAnnounced";
    private const string VarLifted = "ZilleWar.World_EmbargoLifted";
    /// <summary>The line's value: vanilla's -2, or -1 while Hegel's Turn 5 bargain holds (SupplyWar.HegelEases).</summary>
    private const string Value = "RiziaDLC.Budget_Modifier_EastTradeReduced";
    /// <summary>"eased" once the embargo was eased and announced, "restored" once Hegel took it back.</summary>
    private const string VarEased = "ZilleWar.World_EmbargoEased";
    private static string _originalDescription;

    public static void Register()
    {
        Variables.Register(VarAnnounced);
        Variables.Register(VarLifted);
        Variables.Register(VarEased);
        Vanilla.Gate("Turn05_Decision_EastTradeReduced_Penalty", WarFlags.XPeace);
        LuaLint.RecordExpresso("Embargo line", WarCondition);
    }

    /// <summary>Rizian troops hold some of Zille: the war is on, or Zille city is held, or the province is liberated.</summary>
    private static bool Holding() =>
        Variables.GetBool(WarFlags.Declared) && (WorldSystems.Active || WorldSystems.ZilleCityHeld || WorldSystems.Liberated) &&
        !Variables.GetBool(ZilleTreaty.VarPeace);

    /// <summary>The peace talks have been held (a treaty signed or turned down): the embargo is not lifted before them.</summary>
    private static bool TalksConcluded() =>
        Variables.GetBool(ZilleTreaty.VarPeace) || Variables.GetString(ZilleTreaty.VarKind) is { Length: > 0 } kind && kind != "nil";

    private static bool Applies() => Holding() && Exposed;

    /// <summary>Vanilla's exclusions do not shield Rizia (Caleqabiz not given to the CSP, the King not a communist): a declaration
    /// brings the embargo. For the lines spoken and printed on the day of the declaration, before the war flag is set.</summary>
    internal static bool Exposed =>
        !Variables.GetBool("RiziaDLC.Policy_Diplomacy_Caleqabiz_ValgslandCSP") && !Variables.GetBool("RiziaDLC.Trait_CommieKing");

    /// <summary><see cref="Exposed"/> in Lua, for dialogue conditions.</summary>
    internal const string LuaExposed =
        "(Variable[\"RiziaDLC.Policy_Diplomacy_Caleqabiz_ValgslandCSP\"] ~= true and Variable[\"RiziaDLC.Trait_CommieKing\"] ~= true)";

    public static void OnStep()
    {
        bool declared = Holding();
        foreach (var list in new[] { EntityDataManager.hudPeriodicStatModifierData, EntityDataManager.HUDPeriodicStatModifierData })
        {
            if (list == null)
            {
                continue;
            }

            foreach (HUDPeriodicStatModifierData m in list)
            {
                HUDPeriodicStatModifierProperties p = m?.HUDPeriodicStatModifierProperties;
                if (m?.NameInDatabase != Line || p == null)
                {
                    continue;
                }

                _originalDescription ??= p.Description;
                string marked = $"({WarCondition})";
                if (p.Condition != null && !p.Condition.Contains(marked, StringComparison.Ordinal))
                {
                    p.Condition = $"({p.Condition}) || {marked}";
                }

                p.Description = !declared ? _originalDescription
                    : Eased() ? "{0} per turn from the Valgslandian and CSP Embargo, Eased by Chancellor Hegel"
                    : "{0} per turn from the Valgslandian and CSP Embargo";
            }
        }

        if (Applies() && !Variables.GetBool(VarAnnounced))
        {
            Variables.Set(VarAnnounced, true);
            NewsWire.Publish("Embargo", "G", "Hegel Slams the Door: Valgsland and the CSP Embargo Rizia", NewsWire.P(
                "\"A king who takes a city by the sword will not buy so much as a nail from the free peoples of Contana.\" With " +
                "those words Chancellor Emmerich Hegel announced that Valgsland and its partners in the Contanan Security Pact have " +
                "cut off all trade with the Kingdom of Rizia until \"the last Rizian soldier has left Zille.\" Contanan freighters " +
                "have been ordered away from Rizian ports, and Valgslandian banks have frozen every new line of credit to Rizian firms.",
                "Hegel made no attempt to dress the measure up as anything but punishment. \"Mr. Toras wanted a war,\" he told " +
                "reporters. \"Let him pay for it alone. Wehlen will want for nothing, and Rizia will want for everything.\"",
                "It is no blockade, and goods still reach Rizia by way of third countries, late and at a steep markup. Economists in " +
                "Porte Drazon put the cost to the Rizian treasury at roughly six billion guilders a quarter."));
            NewsWire.Report("Embargo", SuzerainTokenName.RiziaCountryValgsland, "Hegel's Embargo", NewsWire.P(
                "Chancellor Hegel has announced, in the name of the Contanan Security Pact, that all trade with Rizia is suspended " +
                "until our troops leave Zille. There is no grace period: cargoes already at sea are being turned back, and every " +
                "open contract is frozen. His statement called Your Majesty \"a bandit in an ermine collar\" and promised that " +
                "Wehlen \"will not stand alone for a single day.\"",
                "Councilor Werner puts the damage at six billion guilders a quarter for as long as the embargo lasts. Our embassy " +
                "reports that the order was drafted before the declaration had finished going out over the wireless. Valgsland " +
                "was not surprised by this war. It was waiting for it."));
        }

        Ease();

        if (Variables.GetBool(VarAnnounced) && !Variables.GetBool(VarLifted) && WorldSystems.WarEnded && !Holding() && TalksConcluded())
        {
            Variables.Set(VarLifted, true);
            Variables.Set(Value, -2);     // vanilla's own line (a Rizia at odds with Valgsland) is -2
            bool treaty = Variables.GetBool(ZilleTreaty.VarPeace);
            bool terms = !treaty && Variables.GetBool(ZilleTreaty.VarSigned);
            if (treaty)
            {
                NewsWire.Publish("EmbargoLifted", "G", "Contana Ends Its Embargo after the Zille Treaty", NewsWire.P(
                    "Now that Wehlen has put its signature on a treaty settling Zille, Valgsland and its Contanan Security Pact " +
                    "partners have let their embargo on Rizia expire. A Contanan spokesman did not mince words: \"Wraclawitz has " +
                    "spoken for itself. We will not be more Wehzek than the Wehzeks.\"",
                    "Chancellor Hegel allowed himself a single sentence: \"The Wehzeks have chosen to make peace with a thief, and " +
                    "that is their right.\" Bankers in Konstantium reckon credit to Rizian firms will return at a crawl, and " +
                    "Valgslandian credit will not come back at all."));
                return;
            }

            // a lost war may still hold Auremina, Isor or Nanta: Kyow counts the city, not the hills
            string lead = Front.Held.Count == 0
                ? (terms ? "With the Wraclawitz treaty signed and no Rizian soldier left in Zille," : "With no Rizian soldier left in Zille,") +
                  " Valgsland and its Contanan Security Pact partners have seen no further use for the trade embargo on Rizia " +
                  "and let it expire."
                : (terms ? "With the Wraclawitz treaty signed and Zille city in Wehzek hands," : "With Zille city still in Wehzek hands,") +
                  $" Valgsland and its Contanan Security Pact partners have let their Rizia trade embargo expire, never mind that " +
                  $"Rizian forces still hold {Front.HeldWords}. For Kyow, evidently, the city alone is what counts.";
            NewsWire.Publish("EmbargoLifted", "G", "Contana Lifts the Embargo on Rizia", NewsWire.P(
                lead + " Contanan freighters are due back in Rizian ports before the week is out.",
                "\"The thief has let go of the city,\" Chancellor Hegel told reporters. \"He has not been forgiven for grabbing " +
                "it.\" Bankers in Konstantium warned that credit to Rizian firms would trickle back slowly, if at all."));
        }
    }

    /// <summary>The embargo is on and eased: Hegel's Turn 5 bargain was kept.</summary>
    private static bool Eased() => Applies() && !Variables.GetBool(VarLifted) && SupplyWar.HegelEases;

    /// <summary>
    /// Hegel's price at Turn 5 (c322): Lespia empty-handed at Cavette, and he lets half the trade back (the line's -2 becomes -1).
    /// If the King later gives Lespia the final Meftiem vote, the embargo is tightened again. Only in a war game; the value is
    /// put back to vanilla's -2 when the embargo is lifted.
    /// </summary>
    private static void Ease()
    {
        if (!Variables.GetBool(WarFlags.Declared) || Variables.GetBool(VarLifted))
        {
            return;
        }

        bool eased = Eased();
        int want = eased ? -1 : -2;
        if (Variables.GetInt(Value) != want)
        {
            Variables.Set(Value, want);
        }

        string state = Variables.GetString(VarEased);
        if (eased && state != "eased")
        {
            Variables.Set(VarEased, "eased");
            NewsWire.Publish("EmbargoEased", "G", "Valgsland Eases Its Embargo on Rizia", NewsWire.P(
                "Contanan freighters are once again putting in at Rizian ports, though not many of them. Chancellor Emmerich Hegel " +
                "has relaxed the Contanan Security Pact's embargo on the Kingdom of Rizia, allowing roughly half of the former trade " +
                "to resume, days after Rizia helped shut Lespia out of the Meftiem Industrial Trade Zone at Cavette.",
                "Hegel denied any connection. \"The embargo stands for as long as Rizian soldiers stand in Zille,\" he told " +
                "reporters in Kyow. \"Its finer points are a matter for Valgsland alone.\" Few in Konstantium believed him."));
            NewsWire.Report("EmbargoEased", SuzerainTokenName.RiziaCountryValgsland, "Hegel Keeps His Word", NewsWire.P(
                "Chancellor Hegel has kept his side of the Meftiem bargain. Half of the Contanan trade is cleared to resume, " +
                "and the embargo now costs us about three billion guilders a quarter instead of six.",
                "The rest stays shut until our troops leave Zille. Our embassy in Kyow warns that he will tighten it again the " +
                "moment Lespia gets so much as a seat at the Meftiem table."));
        }
        else if (!eased && state == "eased" && Applies())
        {
            Variables.Set(VarEased, "restored");
            NewsWire.Publish("EmbargoTightened", "G", "Hegel Tightens the Embargo Again", NewsWire.P(
                "Valgsland has withdrawn the trade it let back into Rizian ports only weeks ago. Chancellor Hegel accused King " +
                "Romus of \"selling the same Meftiem vote twice\" after Rizia pledged its final Meftiem vote to Lespia, and the " +
                "Contanan Security Pact's embargo is once more in full force."));
        }
    }
}
