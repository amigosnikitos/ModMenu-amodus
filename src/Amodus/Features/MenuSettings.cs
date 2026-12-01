using System;
using System.Globalization;

namespace Amodus.Features;

/// <summary>
/// The row "Interface size" of the Settings tab: [-] 100% [+] makes the whole menu smaller or bigger (the setting is kept in the config file).
/// </summary>
internal sealed class InterfaceSizeFeature : StepperFeature
{
    private const float ScaleStep = 0.1f;
    private const float Min = 0.6f;
    private const float Max = 2f;

    public override string Id => "InterfaceSize";

    public override string Title => "Interface size";

    public override string Category => "Settings";

    public override string Description => "Size of this menu";

    public override string ValueText => Math.Round(AmodusPlugin.UiScale.Value * 100f).ToString(CultureInfo.InvariantCulture) + "%";

    protected override void OnStep(int direction)
    {
        float value = (float)Math.Round((AmodusPlugin.UiScale.Value + direction * ScaleStep) * 10f) / 10f;
        AmodusPlugin.UiScale.Value = Math.Min(Math.Max(value, Min), Max);
    }
}

/// <summary>
/// The row "Menu key" of the Settings tab: it shows the key that opens the menu, and a click on it waits for a new key.
/// The menu window draws this row itself (the key is not one of the feature hotkeys, it is kept by the plugin).
/// </summary>
internal sealed class MenuKeyFeature : Feature
{
    public override string Id => "MenuKey";

    public override string Title => "Menu key";

    public override string Category => "Settings";

    public override string Description => "Shows and hides this menu";

    public override bool IsButton => true;

    public override bool HasHotkey => false;
}
