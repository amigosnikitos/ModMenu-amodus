using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Amodus.Features;

/// <summary>Base class for everything that gets a row in the menu.</summary>
internal abstract class Feature
{
    /// <summary>Short stable name, used as the key in the config file. Don't rename it after a release (players would lose their hotkey).</summary>
    public abstract string Id { get; }

    /// <summary>Name of the row in the menu.</summary>
    public abstract string Title { get; }

    /// <summary>The menu tab the row is shown in. Features with the same category share a tab.</summary>
    public virtual string Category => "Game";

    /// <summary>One short line under the title (about 40 characters fit). It may change while the game runs.</summary>
    public virtual string Description => string.Empty;

    /// <summary>Hotkey used until the player picks another one. KeyCode.None = no hotkey.</summary>
    public virtual KeyCode DefaultKey => KeyCode.None;

    /// <summary>True if the feature is already switched on when the game starts. The player can change it in the config file.</summary>
    public virtual bool EnabledByDefault => false;

    /// <summary>
    /// True for a row that is a button, not a switch: it has no on/off state and does something every time it is used
    /// (see <see cref="OnPressed"/>). It still has a hotkey, but no entry in the Startup section of the config.
    /// </summary>
    public virtual bool IsButton => false;

    /// <summary>
    /// False for a row that has no hotkey at all (a stepper row has only its - and + buttons).
    /// Such a row has no entry in the Hotkeys section of the config and no key chip in the menu.
    /// </summary>
    public virtual bool HasHotkey => true;

    /// <summary>
    /// False while the row is not listed at all (the row of a player who has left, a role the game does not have).
    /// The menu asks every frame, so the answer may change while the menu is open.
    /// </summary>
    public virtual bool IsShown => true;

    /// <summary>False while the row cannot be used (the player is not the host, say): the menu draws it dimmed.</summary>
    public virtual bool IsActive => true;

    /// <summary>
    /// True when the row has a switch at its left end. That is the normal case for a row that is not a button; a button that stands
    /// for an on / off game rule has a switch too (see <see cref="IsOn"/>).
    /// </summary>
    public virtual bool ShowsSwitch => !IsButton;

    /// <summary>The state the switch shows. A normal feature shows its own state; a game rule reads it from the game.</summary>
    public virtual bool IsOn => Enabled;

    /// <summary>A line for the footer of the menu while the tab of this row is open. The first row of a tab that has one decides.</summary>
    public virtual string TabHint => null;

    /// <summary>The hotkey, stored in the config file. The menu changes it when the player picks a new key. Null when <see cref="HasHotkey"/> is false.</summary>
    public ConfigEntry<KeyCode> Hotkey { get; private set; }

    /// <summary>The key that is set now, or KeyCode.None when there is none (also for a row without a hotkey).</summary>
    public KeyCode Key => Hotkey != null ? Hotkey.Value : KeyCode.None;

    public bool Enabled { get; private set; }

    public void BindConfig(ConfigFile config)
    {
        if (HasHotkey)
            Hotkey = config.Bind("Hotkeys", Id, DefaultKey, $"Hotkey for \"{Title}\". Set to None to have no hotkey.");

        OnBindConfig(config);

        // A button has nothing to switch on at the start.
        if (IsButton)
            return;

        // The game is not running yet at this point, so the starting state is set directly (OnEnabled is not called).
        var startEnabled = config.Bind("Startup", Id, EnabledByDefault, $"Switch \"{Title}\" on when the game starts.");
        Enabled = startEnabled.Value;
    }

    /// <summary>Called once at the start, after the hotkey is bound: a feature with settings of its own binds them here.</summary>
    protected virtual void OnBindConfig(ConfigFile config)
    {
    }

    /// <summary>
    /// What a hotkey press or a click on the row does: a switch flips, a button is pressed.
    /// Everything that reacts to the player (hotkeys, the menu) calls this and not <see cref="Toggle"/>.
    /// </summary>
    public void Use()
    {
        if (!IsButton)
        {
            Toggle();
            return;
        }

        try
        {
            OnPressed();
        }
        catch (Exception e)
        {
            ErrorOnce.Log(Id, e);
        }
    }

    public void Toggle() => SetEnabled(!Enabled);

    public void SetEnabled(bool value)
    {
        if (Enabled == value)
            return;

        Enabled = value;

        try
        {
            if (value)
                OnEnabled();
            else
                OnDisabled();
        }
        catch (Exception e)
        {
            ErrorOnce.Log(Id, e);
        }
    }

    /// <summary>Called every frame, also while the feature is off - check <see cref="Enabled"/> yourself.</summary>
    public virtual void OnUpdate()
    {
    }

    /// <summary>Called every frame after all Update calls, also while the feature is off.</summary>
    public virtual void OnLateUpdate()
    {
    }

    /// <summary>Called on every physics step, also while the feature is off.</summary>
    public virtual void OnFixedUpdate()
    {
    }

    /// <summary>The button was pressed (hotkey or click on the row). Only used by features with <see cref="IsButton"/>.</summary>
    protected virtual void OnPressed()
    {
    }

    /// <summary>The feature was just switched on.</summary>
    protected virtual void OnEnabled()
    {
    }

    /// <summary>The feature was just switched off. Undo what it did to the game here.</summary>
    protected virtual void OnDisabled()
    {
    }
}
