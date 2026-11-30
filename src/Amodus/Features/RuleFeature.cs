using System;
using System.Globalization;
using AmongUs.GameOptions;

namespace Amodus.Features;

/// <summary>
/// A rule of the game that the host can change: a stepper row (see <see cref="StepperFeature"/>) whose number is kept in the
/// options of the game. The change is sent to all players by <see cref="HostRules"/>. A rule may go beyond what the game's own
/// settings screen allows, so the limits are chosen here, one per row.
/// To add a rule, add a <see cref="FloatRule"/> or an <see cref="IntRule"/> to <see cref="FeatureRegistry.All"/>.
/// </summary>
internal abstract class RuleFeature : StepperFeature
{
    private readonly string _id;
    private readonly string _title;
    private readonly string _hint;

    protected RuleFeature(string id, string title, string hint)
    {
        _id = id;
        _title = title;
        _hint = hint;
    }

    public override string Id => _id;

    public override string Title => _title;

    public override string Category => "Rules";

    /// <summary>The hint under the title; while the rule cannot be changed, it says why.</summary>
    public override string Description => IsActive ? _hint : HostRules.Reason;

    public override bool IsActive => HostRules.Available;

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

/// <summary>A rule that is a number with a fraction: seconds of a cooldown, a speed, how far one sees.</summary>
internal sealed class FloatRule : RuleFeature
{
    private readonly FloatOptionNames _option;
    private readonly float _min;
    private readonly float _max;
    private readonly float _step;
    private readonly string _unit;

    public FloatRule(string id, string title, string hint, FloatOptionNames option, float min, float max, float step, string unit)
        : base(id, title, hint)
    {
        _option = option;
        _min = min;
        _max = max;
        _step = step;
        _unit = unit;
    }

    protected override string Read(IGameOptions options) => Format(options.GetFloat(_option));

    protected override void OnStep(int direction)
    {
        var options = HostRules.Options;
        if (options == null)
            return;

        float current = options.GetFloat(_option);

        // The new value is a multiple of the step, so a value like 22.4 goes to 20 or 25 and not to 19.9 or 24.9.
        float next = (float)(Math.Round((current + direction * _step) / _step) * _step);
        next = Math.Min(Math.Max(next, _min), _max);
        if (Math.Abs(next - current) < 0.0001f)
            return;

        options.SetFloat(_option, next);
        HostRules.MarkChanged();
    }

    private string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture) + _unit;
}

/// <summary>A rule that is a whole number: seconds of a meeting, a count.</summary>
internal sealed class IntRule : RuleFeature
{
    private readonly Int32OptionNames _option;
    private readonly int _min;
    private readonly int _max;
    private readonly int _step;
    private readonly string _unit;

    public IntRule(string id, string title, string hint, Int32OptionNames option, int min, int max, int step, string unit)
        : base(id, title, hint)
    {
        _option = option;
        _min = min;
        _max = max;
        _step = step;
        _unit = unit;
    }

    protected override string Read(IGameOptions options) => options.GetInt(_option).ToString(CultureInfo.InvariantCulture) + _unit;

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
        HostRules.MarkChanged();
    }
}
