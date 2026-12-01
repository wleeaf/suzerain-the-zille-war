using static ZilleWar.LK;

namespace ZilleWar;

/// <summary>
/// Audit of the vanilla story of Turns 9 and 10, the endings and the epilogue against the Zille war (see <see cref="Audit"/>).
/// The war is always over by Turn 9 (liberated, divided or lost), so most fixes live in the files that already own those
/// scenes (LateT9, LateT10, FinishT10, SweepLateTalk, SweepLateSystems); this class holds the edits no earlier pass made:
/// - Turn 9 blackout (c449): the councilors' advice to "keep the culprit vague" stay culprit-neutral (the sabotage has its own culprit flag in vanilla: Rusty, Morella or the revolutionaries), and only add that after Zille the public draws its own conclusions.
/// </summary>
internal static class AuditT910
{
    private const string NatDes = "Rizia/Turn 9/Pipeline_NatDesMeeting";

    public static void Register()
    {
        var t = new Talk(NatDes, "ZilleWar.A910.NatDes.");
        t.Variant("VagueHugo", 1638, new[] { 1636 }, War, "Hugo Toras",
            "\"Keep it vague and spare us a diplomatic uproar. After Zille, our subjects will pick their own culprit without a " +
            "word from us.\"",
            new[] { "#1653" });
        t.Variant("VagueLucita", 1639, new[] { 1634 }, War, "Lucita Azaro",
            "\"No names on the record, and the story stays ours to steer. After Zille, the public won't need us to spell anything " +
            "out.\"",
            new[] { "#1653" });
        t.Variant("VagueTitus", 1640, new[] { 1637 }, War, "Titus Gordion",
            "\"A broad accusation keeps the Alliance quiet, Your Majesty. As for Zille, nobody there will buy the official line " +
            "anyway.\"",
            new[] { "#1653" });
        t.Variant("VagueTaddeus", 1645, new[] { 1635 }, War, "Taddeus Azaro",
            "\"Why invite retaliation from abroad? After Zille, the people aren't blind. They'll make up their own minds without " +
            "being told.\"",
            new[] { "#1653" });
        t.Register();
    }

    public static void OnStep()
    {
    }
}
