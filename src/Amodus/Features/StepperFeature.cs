using System;

namespace Amodus.Features;

/// <summary>
/// A row with a number in it: "[-] 2.5s [+]". The player clicks - or + (or holds the button to repeat) to change the number.
/// It has no on / off state and no hotkey. The menu draws the row and reports the clicks; the feature says how the number
/// looks and what a step does. To add another one, derive from this class (or from <see cref="RuleFeature"/>, for a game rule).
/// </summary>
internal abstract class StepperFeature : Feature
{
    public sealed override bool IsButton => true;

    public sealed override bool HasHotkey => false;

    /// <summary>The number as it is shown between the buttons (about 6 characters fit): "2.5s", "1.5x".</summary>
    public abstract string ValueText { get; }

    /// <summary>False while the number cannot be changed (for example the player is not the host): the row is dimmed and the buttons do nothing.</summary>
    public virtual bool IsActive => true;

    /// <summary>The player pressed - (direction -1) or + (direction +1).</summary>
    protected abstract void OnStep(int direction);

    /// <summary>Called by the menu: one click on - or +, or one repeat while the button is held.</summary>
    public void Step(int direction)
    {
        if (!IsActive)
            return;

        try
        {
            OnStep(direction < 0 ? -1 : 1);
        }
        catch (Exception e)
        {
            ErrorOnce.Log(Id, e);
        }
    }
}
