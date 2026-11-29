using System;
using UnityEngine;

namespace Amodus.Features;

/// <summary>
/// A row with a grid of colour swatches under it: the player clicks a swatch to choose that colour.
/// It is a button row (see <see cref="Feature.IsButton"/>): its hotkey, or a click on its title line, picks the next free swatch.
/// The menu draws the swatches and reports the clicks; the feature says how many swatches there are, what they look like
/// and what a click does. To add another palette, derive from this class and fill in the abstract members.
/// </summary>
internal abstract class PaletteFeature : Feature
{
    public sealed override bool IsButton => true;

    /// <summary>How many swatches there are. It must not change while the game runs (the menu sizes its window by it).</summary>
    public abstract int Count { get; }

    /// <summary>The colour of a swatch.</summary>
    public abstract Color ColorOf(int index);

    /// <summary>The name of a swatch.</summary>
    public abstract string NameOf(int index);

    /// <summary>The swatch that is chosen now, or -1 if it is not known.</summary>
    public abstract int Selected { get; }

    /// <summary>False for a swatch that cannot be chosen right now. The menu draws it faded and ignores clicks on it.</summary>
    public virtual bool IsAvailable(int index) => true;

    /// <summary>The line shown in the row while the mouse is over a swatch.</summary>
    public virtual string HintFor(int index) => NameOf(index);

    /// <summary>A swatch was chosen (clicked, or picked by the hotkey).</summary>
    protected abstract void OnChosen(int index);

    /// <summary>
    /// Read the game's state (what is chosen now, what is not available) and keep it for the menu to draw.
    /// The menu calls this every frame while it is open, so the feature has to limit itself.
    /// </summary>
    protected virtual void OnRefresh()
    {
    }

    /// <summary>Called by the menu: the player clicked a swatch.</summary>
    public void Pick(int index)
    {
        if (index < 0 || index >= Count)
            return;

        try
        {
            OnChosen(index);
        }
        catch (Exception e)
        {
            ErrorOnce.Log(Id, e);
        }
    }

    /// <summary>Called by the menu every frame while it is open.</summary>
    public void Refresh()
    {
        try
        {
            OnRefresh();
        }
        catch (Exception e)
        {
            ErrorOnce.Log(Id + ".Refresh", e);
        }
    }

    /// <summary>The hotkey, or a click on the title line: the next swatch that is available.</summary>
    protected override void OnPressed()
    {
        int count = Count;
        if (count <= 0)
            return;

        OnRefresh();

        int start = Selected;

        // From the swatch after the chosen one round the whole palette, the chosen one itself last.
        for (int step = 1; step <= count; step++)
        {
            int index = (start + step) % count;
            if (index == start || !IsAvailable(index))
                continue;

            Pick(index);
            return;
        }
    }
}
