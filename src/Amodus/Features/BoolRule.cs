using System;
using AmongUs.GameOptions;

namespace Amodus.Features;

/// <summary>
/// A rule of the game that is on or off (see <see cref="RuleFeature"/> for the numbers): a switch row for the host.
/// Its state is not kept here but read from the options of the game, so the switch always shows what the game has.
/// </summary>
internal sealed class BoolRule : Feature
{
    private readonly string _id;
    private readonly string _title;
    private readonly string _hint;
    private readonly BoolOptionNames _option;

    public BoolRule(string id, string title, string hint, BoolOptionNames option)
    {
        _id = id;
        _title = title;
        _hint = hint;
        _option = option;
    }

    public override string Id => _id;

    public override string Title => _title;

    public override string Category => "Host";

    /// <summary>The hint under the title; while the rule cannot be changed, it says why.</summary>
    public override string Description => IsActive ? _hint : HostRules.Reason;

    // A click does something (flips the rule); it is not a switch of the mod itself, so it is a button with a switch drawn on it.
    public override bool IsButton => true;

    public override bool HasHotkey => false;

    public override bool ShowsSwitch => true;

    public override bool IsActive => HostRules.Available;

    public override bool IsOn
    {
        get
        {
            if (!HostRules.Readable)
                return false;

            var options = HostRules.Options;
            if (options == null)
                return false;

            try
            {
                return options.GetBool(_option);
            }
            catch (Exception e)
            {
                ErrorOnce.Log(Id, e);
                return false;
            }
        }
    }

    // The rules that were changed are sent from here (see RuleFeature).
    public override void OnUpdate() => HostRules.Tick();

    protected override void OnPressed()
    {
        if (!IsActive)
        {
            Notice.Say(Description);
            return;
        }

        var options = HostRules.Options;
        if (options == null)
            return;

        bool current = options.GetBool(_option);
        options.SetBool(_option, !current);

        if (HostRules.IsInvalid(options))
        {
            options.SetBool(_option, current);
            HostRules.Warn(Title, current ? "off" : "on");
            return;
        }

        HostRules.MarkChanged();
    }
}
