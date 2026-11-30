using AmongUs.GameOptions;

namespace Amodus.Features;

/// <summary>
/// The list of all features. To add a new one: create a class that derives from <see cref="Feature"/>
/// and put an instance into <see cref="All"/> - the row in the menu, the hotkey and the config entries appear by themselves.
/// A game rule for the Rules tab needs no class of its own: add one more <see cref="FloatRule"/> or <see cref="IntRule"/> line.
/// </summary>
internal static class FeatureRegistry
{
    public static readonly NoClipFeature NoClip = new NoClipFeature();

    public static readonly SeeGhostsFeature SeeGhosts = new SeeGhostsFeature();

    public static readonly ColorFeature PlayerColor = new ColorFeature();

    public static readonly CustomizeFeature Customize = new CustomizeFeature();

    public static readonly ChatFeature Chat = new ChatFeature();

    public static readonly GhostChatFeature GhostChat = new GhostChatFeature();

    public static readonly CopyCodeFeature CopyCode = new CopyCodeFeature();

    public static readonly ForceStartFeature ForceStart = new ForceStartFeature();

    /// <summary>The order here is the order of the rows in the menu (inside each tab).</summary>
    public static readonly Feature[] All =
    {
        NoClip,
        SeeGhosts,
        PlayerColor,
        Customize,
        Chat,
        GhostChat,
        CopyCode,
        ForceStart,

        // The Rules tab (host only). Id, title, hint under the title, the game's option, lowest, highest, step, unit.
        new FloatRule("RuleKillCooldown", "Kill cooldown", "Seconds between kills", FloatOptionNames.KillCooldown, 0f, 120f, 2.5f, "s"),
        new FloatRule("RulePlayerSpeed", "Player speed", "How fast everyone walks", FloatOptionNames.PlayerSpeedMod, 0.25f, 5f, 0.25f, "x"),
        new FloatRule("RuleCrewVision", "Crewmate vision", "How far crewmates see", FloatOptionNames.CrewLightMod, 0.25f, 10f, 0.25f, "x"),
        new FloatRule("RuleImpostorVision", "Impostor vision", "How far impostors see", FloatOptionNames.ImpostorLightMod, 0.25f, 10f, 0.25f, "x"),
        new IntRule("RuleDiscussionTime", "Discussion time", "Seconds to talk in a meeting", Int32OptionNames.DiscussionTime, 0, 600, 15, "s"),
        new IntRule("RuleVotingTime", "Voting time", "Seconds to vote in a meeting", Int32OptionNames.VotingTime, 0, 600, 15, "s"),
    };
}
