using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Amodus.Features;

/// <summary>
/// Rainbow: while it is on, the local player gets a new random colour every few seconds (the seconds are set with the row
/// "Rainbow interval", see <see cref="RainbowIntervalFeature"/>). The host just sets the colour, whichever it is. A player who is not
/// the host asks the host for a colour that nobody wears, so the host has nothing to refuse; whether the host agrees to a change
/// in the middle of a round is up to the host. Only a game that is running has a player whose colour can change.
/// </summary>
internal sealed class RainbowFeature : Feature
{
    public const float MinInterval = 0.5f;
    public const float MaxInterval = 10f;
    public const float IntervalStep = 0.5f;

    private const float DefaultInterval = 1f;

    private readonly System.Random _random = new System.Random();
    private readonly List<int> _pool = new List<int>();

    private ConfigEntry<float> _interval;
    private float _next;

    public override string Id => "Rainbow";

    public override string Title => "Rainbow";

    public override string Category => "Look";

    public override string Description => Enabled ? "Random color every " + IntervalText : "Random color every few seconds";

    public override KeyCode DefaultKey => KeyCode.F6;

    /// <summary>Seconds between two colour changes. It is kept in the config file.</summary>
    public float Interval
    {
        get
        {
            return _interval != null ? _interval.Value : DefaultInterval;
        }

        set
        {
            if (_interval == null)
                return;

            float steps = (float)Math.Round(value / IntervalStep);
            _interval.Value = Math.Min(Math.Max(steps * IntervalStep, MinInterval), MaxInterval);
        }
    }

    /// <summary>The interval the way the menu shows it: "1s", "2.5s".</summary>
    public string IntervalText => Interval.ToString("0.#", CultureInfo.InvariantCulture) + "s";

    protected override void OnBindConfig(ConfigFile config)
    {
        _interval = config.Bind(
            "Rainbow",
            "Interval",
            DefaultInterval,
            new ConfigDescription(
                "Seconds between two colour changes while Rainbow is on.",
                new AcceptableValueRange<float>(MinInterval, MaxInterval)));
    }

    protected override void OnEnabled()
    {
        // The first change comes at once.
        _next = 0f;
    }

    public override void OnUpdate()
    {
        if (!Enabled)
            return;

        float now = Time.unscaledTime;
        if (now < _next)
            return;

        _next = now + Interval;
        ChangeColor();
    }

    private void ChangeColor()
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null)
            return;

        int current = ColorPalette.ColorIdOf(me);
        int count = ColorPalette.Count;

        var client = AmongUsClient.Instance;
        bool host = client != null && client.AmHost;

        // The host may give himself any colour. Everybody else asks for one that is free, the host would not give another one.
        bool[] taken = host ? null : ColorPalette.TakenByOthers();

        _pool.Clear();
        for (int i = 0; i < count; i++)
        {
            if (i == current || (taken != null && taken[i]))
                continue;

            _pool.Add(i);
        }

        if (_pool.Count == 0)
            return;

        int pick = _pool[_random.Next(_pool.Count)];
        ColorPalette.Apply(me, pick);
    }
}

/// <summary>The row "Rainbow interval": [-] 1s [+] changes how often <see cref="RainbowFeature"/> changes the colour.</summary>
internal sealed class RainbowIntervalFeature : StepperFeature
{
    private readonly RainbowFeature _rainbow;

    public RainbowIntervalFeature(RainbowFeature rainbow)
    {
        _rainbow = rainbow;
    }

    public override string Id => "RainbowInterval";

    public override string Title => "Rainbow interval";

    public override string Category => "Look";

    public override string Description => "Seconds between two color changes";

    public override string ValueText => _rainbow.IntervalText;

    protected override void OnStep(int direction)
    {
        _rainbow.Interval = _rainbow.Interval + direction * RainbowFeature.IntervalStep;
    }
}
