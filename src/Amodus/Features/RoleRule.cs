using System;
using System.Globalization;
using AmongUs.GameOptions;

namespace Amodus.Features;

/// <summary>
/// How many players of a role every game has (the host). The number is the most players with this role; when it is above 0 the role
/// always comes up (its chance is set to 100), at 0 the role is off. The role's own settings (cooldowns and so on) are not here,
/// they stay as they are. A role that the game does not have is not listed (see <see cref="GameRoles.Exists"/>).
/// </summary>
internal sealed class RoleRule : RuleFeature
{
    private const int MaxCount = 15;

    private readonly RoleTypes _role;

    public RoleRule(string id, string title, RoleTypes role)
        : base(id, title, "How many in every game, 0 = off", "Roles")
    {
        _role = role;
    }

    public override bool IsShown => GameRoles.Exists(_role);

    protected override string Read(IGameOptions options)
    {
        var roles = options.RoleOptions;
        if (roles == null)
            return "-";

        int count = roles.GetNumPerGame(_role);
        int chance = roles.GetChancePerGame(_role);
        if (count <= 0 || chance <= 0)
            return "Off";

        string text = count.ToString(CultureInfo.InvariantCulture);
        return chance >= 100 ? text : text + "/" + chance.ToString(CultureInfo.InvariantCulture) + "%";
    }

    protected override void OnStep(int direction)
    {
        var options = HostRules.Options;
        var roles = options != null ? options.RoleOptions : null;
        if (roles == null)
            return;

        int count = roles.GetNumPerGame(_role);
        int chance = roles.GetChancePerGame(_role);

        int current = chance > 0 ? count : 0;
        int next = Math.Min(Math.Max(current + direction, 0), MaxCount);

        // Nothing to do when the number stays and the role already always comes up (or is off).
        if (next == current && (next == 0 || chance >= 100))
            return;

        roles.SetRoleRate(_role, next, next > 0 ? 100 : 0);
        HostRules.MarkChanged();
    }
}
