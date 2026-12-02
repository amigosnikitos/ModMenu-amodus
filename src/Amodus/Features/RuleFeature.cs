using System;
using System.Globalization;
using AmongUs.GameOptions;

namespace Amodus.Features;

/// <summary>
/// A rule of the game that the host can change: a stepper row (see <see cref="StepperFeature"/>) whose number is kept in the
/// options of the game. The change is sent to all players by <see cref="HostRules"/>. A rule may go beyond what the game's own
/// settings screen allows, so the limits are chosen here, one per row. After each change the game is asked whether it still accepts
/// the options (<see cref="HostRules.IsInvalid"/>); if it does not, the change is taken back.
/// To add a rule, add a <see cref="FloatRule"/>, an <see cref="IntRule"/> or a <see cref="BoolRule"/> to <see cref="FeatureRegistry.All"/>
/// (the roles of the Roles tab are <see cref="RoleRule"/> rows).
/// </summary>
internal abstract class RuleFeature : StepperFeature
{
    /// <summary>The footer line of the tabs that are made of rules.</summary>
    public const string RulesHint = "Click - or + to change a rule (hold to repeat)     Only the host can change rules";

    private readonly string _id;
    private readonly string _title;
    private readonly string _hint;
    private readonly string _category;

    protected RuleFeature(string id, string title, string hint, string category)
    {
        _id = id;
        _title = title;
        _hint = hint;
        _category = category;
    }

    public override string Id => _id;

    public override string Title => _title;

    public override string Category => _category;

    /// <summary>The hint under the title; while the rule cannot be changed, it says why.</summary>
    public override string Description => IsActive ? _hint : HostRules.Reason;

    public override bool IsActive => HostRules.Available;

    public override string TabHint => RulesHint;

    public override string ValueText
    {
        get
        {
            if (!HostRules.Readable)
                return "-";

            var options = HostRules.Options;
            if (options == null)
                return "-";

            try
            {
                return Read(options);
            }
            catch (Exception e)
            {
                ErrorOnce.Log(Id, e);
                return "?";
            }
        }
    }

    // The rules that were changed are sent from here; every rule row has an OnUpdate, and sending is done once however many there are.
    public override void OnUpdate() => HostRules.Tick();

    /// <summary>The value in the options, written the way the row shows it.</summary>
    protected abstract string Read(IGameOptions options);
}

/// <summary>
/// A rule that is a number with a fraction: seconds of a cooldown, a speed, how far one sees.
/// With a <c>floor</c> the row can show 0 while the game gets a very small number instead (the game's kill button does not work
/// when the kill cooldown is exactly 0, and 0.01 s is as good as no cooldown).
/// </summary>
internal sealed class FloatRule : RuleFeature
{
    private readonly FloatOptionNames _option;
    private readonly float _min;
    private readonly float _max;
    private readonly float _step;
    private readonly string _unit;
    private readonly float _floor;

    public FloatRule(string id, string title, string hint, FloatOptionNames option, float min, float max, float step, string unit, float floor = 0f)
        : base(id, title, hint, "Host")
    {
        _option = option;
        _min = min;
        _max = max;
        _step = step;
        _unit = unit;
        _floor = floor;
    }

    protected override string Read(IGameOptions options) => Format(Shown(options.GetFloat(_option)));

    // The value as the row shows it: the floor counts as 0.
    private float Shown(float raw) => _floor > 0f && raw <= _floor + 0.0001f ? 0f : raw;

    // The value that goes to the game: a 0 is replaced by the floor.
    private float Written(float shown) => _floor > 0f && shown <= 0f ? _floor : shown;

    protected override void OnStep(int direction)
    {
        var options = HostRules.Options;
        if (options == null)
            return;

        float raw = options.GetFloat(_option);
        float current = Shown(raw);

        // The new value is a multiple of the step, so a value like 22.4 goes to 20 or 25 and not to 19.9 or 24.9.
        float next = (float)(Math.Round((current + direction * _step) / _step) * _step);
        next = Math.Min(Math.Max(next, _min), _max);

        // (Compared with what the options hold, so a 0 that is really there gets put right too.)
        float written = Written(next);
        if (Math.Abs(written - raw) < 0.0001f)
            return;

        options.SetFloat(_option, written);

        if (HostRules.IsInvalid(options))
        {
            options.SetFloat(_option, raw);
            HostRules.Warn(Title, Format(next));
            return;
        }

        HostRules.MarkChanged();
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        if (_floor > 0f)
            KeepAboveZero();
    }

    /// <summary>
    /// With a floor, a value of exactly 0 in the options is put right. It can be there from version 0.6.0 of Amodus, and the game keeps
    /// the host's options for the next lobby.
    /// </summary>
    private void KeepAboveZero()
    {
        if (!HostRules.Available)
            return;

        var options = HostRules.Options;
        if (options == null)
            return;

        if (options.GetFloat(_option) > 0f)
            return;

        options.SetFloat(_option, _floor);
        HostRules.MarkChanged();
    }

    private string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture) + _unit;
}

/// <summary>
/// A rule that is a whole number: seconds of a meeting, a count. With <c>names</c> it is a choice instead: the number is the
/// position in the list (0 = the first name), and the row shows the name.
/// </summary>
internal sealed class IntRule : RuleFeature
{
    private readonly Int32OptionNames _option;
    private readonly int _min;
    private readonly int _max;
    private readonly int _step;
    private readonly string _unit;
    private readonly string[] _names;

    public IntRule(string id, string title, string hint, Int32OptionNames option, int min, int max, int step, string unit, string[] names = null)
        : base(id, title, hint, "Host")
    {
        _option = option;
        _min = min;
        _max = max;
        _step = step;
        _unit = unit;
        _names = names;
    }

    protected override string Read(IGameOptions options) => Format(options.GetInt(_option));

    protected override void OnStep(int direction)
    {
        var options = HostRules.Options;
        if (options == null)
            return;

        int current = options.GetInt(_option);

        int next = (int)(Math.Round((double)(current + direction * _step) / _step) * _step);
        next = Math.Min(Math.Max(next, _min), _max);
        if (next == current)
            return;

        options.SetInt(_option, next);

        if (HostRules.IsInvalid(options))
        {
            options.SetInt(_option, current);
            HostRules.Warn(Title, Format(next));
            return;
        }

        HostRules.MarkChanged();
    }

    private string Format(int value)
    {
        if (_names != null && value >= 0 && value < _names.Length)
            return _names[value];

        return value.ToString(CultureInfo.InvariantCulture) + _unit;
    }
}
