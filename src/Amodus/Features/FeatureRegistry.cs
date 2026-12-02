using System.Collections.Generic;
using AmongUs.GameOptions;

namespace Amodus.Features;

/// <summary>
/// The list of all features. To add a new one: create a class that derives from <see cref="Feature"/>
/// and put an instance into <see cref="All"/> - the row in the menu, the hotkey and the config entries appear by themselves.
/// A game rule for the Host tab needs no class of its own: add one more <see cref="FloatRule"/>, <see cref="IntRule"/> or
/// <see cref="BoolRule"/> line (a role for the Roles tab: one more <see cref="RoleRule"/>).
/// </summary>
internal static class FeatureRegistry
{
    public static readonly NoClipFeature NoClip = new NoClipFeature();

    public static readonly SeeGhostsFeature SeeGhosts = new SeeGhostsFeature();

    public static readonly ColorFeature PlayerColor = new ColorFeature();

    public static readonly CustomizeFeature Customize = new CustomizeFeature();

    public static readonly RainbowFeature Rainbow = new RainbowFeature();

    public static readonly ChatFeature Chat = new ChatFeature();

    public static readonly GhostChatFeature GhostChat = new GhostChatFeature();

    public static readonly CopyCodeFeature CopyCode = new CopyCodeFeature();

    public static readonly ForceStartFeature ForceStart = new ForceStartFeature();

    public static readonly NoGameEndFeature NoGameEnd = new NoGameEndFeature();

    /// <summary>
    /// The order here is the order of the rows in the menu (inside each tab), and the order of the tabs is the order in which
    /// a tab is met first. The Settings tab comes last.
    /// </summary>
    public static readonly Feature[] All = Build();

    private static Feature[] Build()
    {
        var all = new List<Feature>
        {
            // Game
            NoClip,
            SeeGhosts,
            CopyCode,

            // Look
            PlayerColor,
            Customize,
            Rainbow,
            new RainbowIntervalFeature(Rainbow),

            // Chat
            Chat,
            GhostChat,

            // Host: the rules of the game. Id, title, hint under the title, the game's option, lowest, highest, step, unit.
            // The limits are the ones of the game's own settings screen, except where it is the point to go beyond them.
            ForceStart,
            NoGameEnd,
            new IntRule("RuleImpostors", "Impostors", "How many impostors", Int32OptionNames.NumImpostors, 1, 6, 1, string.Empty),
            new FloatRule("RuleKillCooldown", "Kill cooldown", "Seconds between kills, 0 = no wait", FloatOptionNames.KillCooldown, 0f, 120f, 2.5f, "s", 0.01f),
            new IntRule("RuleKillDistance", "Kill distance", "How close an impostor must be", Int32OptionNames.KillDistance, 0, 2, 1, string.Empty, new[] { "Short", "Medium", "Long" }),
            new FloatRule("RulePlayerSpeed", "Player speed", "How fast everyone walks (the game allows up to 3)", FloatOptionNames.PlayerSpeedMod, 0.25f, 3f, 0.25f, "x"),
            new FloatRule("RuleCrewVision", "Crewmate vision", "How far crewmates see", FloatOptionNames.CrewLightMod, 0.25f, 5f, 0.25f, "x"),
            new FloatRule("RuleImpostorVision", "Impostor vision", "How far impostors see", FloatOptionNames.ImpostorLightMod, 0.25f, 5f, 0.25f, "x"),
            new IntRule("RuleMeetings", "Emergency meetings", "Button uses for each player", Int32OptionNames.NumEmergencyMeetings, 0, 20, 1, string.Empty),
            new IntRule("RuleMeetingCooldown", "Emergency cooldown", "Seconds before the button works", Int32OptionNames.EmergencyCooldown, 0, 60, 5, "s"),
            new IntRule("RuleDiscussionTime", "Discussion time", "Seconds to talk in a meeting", Int32OptionNames.DiscussionTime, 0, 600, 15, "s"),
            new IntRule("RuleVotingTime", "Voting time", "Seconds to vote in a meeting", Int32OptionNames.VotingTime, 0, 600, 15, "s"),
            new IntRule("RuleCommonTasks", "Common tasks", "Tasks that everybody has", Int32OptionNames.NumCommonTasks, 0, 6, 1, string.Empty),
            new IntRule("RuleLongTasks", "Long tasks", "Long tasks for each player", Int32OptionNames.NumLongTasks, 0, 8, 1, string.Empty),
            new IntRule("RuleShortTasks", "Short tasks", "Short tasks for each player", Int32OptionNames.NumShortTasks, 0, 12, 1, string.Empty),
            new IntRule("RuleTaskBar", "Task bar updates", "When the task bar fills", Int32OptionNames.TaskBarMode, 0, 2, 1, string.Empty, new[] { "Always", "Meetings", "Never" }),
            new BoolRule("RuleConfirmEjects", "Confirm ejects", "Say if the ejected one was an impostor", BoolOptionNames.ConfirmImpostor),
            new BoolRule("RuleVisualTasks", "Visual tasks", "Show the animation of tasks", BoolOptionNames.VisualTasks),
            new BoolRule("RuleAnonymousVotes", "Anonymous votes", "Hide who voted for whom", BoolOptionNames.AnonymousVotes),
            new BoolRule("RuleGhostsDoTasks", "Ghosts do tasks", "Dead players still do tasks", BoolOptionNames.GhostsDoTasks),

            // Roles: how many players of a role every game has (a role that the game does not have is not listed).
            new RoleRule("RoleScientist", "Scientist", RoleTypes.Scientist),
            new RoleRule("RoleEngineer", "Engineer", RoleTypes.Engineer),
            new RoleRule("RoleNoisemaker", "Noisemaker", RoleTypes.Noisemaker),
            new RoleRule("RoleTracker", "Tracker", RoleTypes.Tracker),
            new RoleRule("RoleDetective", "Detective", RoleTypes.Detective),
            new RoleRule("RoleGuardianAngel", "Guardian Angel", RoleTypes.GuardianAngel),
            new RoleRule("RoleShapeshifter", "Shapeshifter", RoleTypes.Shapeshifter),
            new RoleRule("RolePhantom", "Phantom", RoleTypes.Phantom),
            new RoleRule("RoleViper", "Viper", RoleTypes.Viper),
            new RoleRule("RoleJudge", "Judge", RoleTypes.Judge),
            new RoleRule("RoleSpiritGuide", "Spirit Guide", RoleTypes.SpiritGuide),
        };

        // Players: one row for each place of the player list (a row is hidden while nobody is in that place).
        for (int i = 0; i < PlayerList.MaxSlots; i++)
            all.Add(new PlayerRowFeature(i));

        // Settings: the menu itself.
        all.Add(new InterfaceSizeFeature());
        all.Add(new MenuKeyFeature());

        return all.ToArray();
    }
}
