using System;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace Amodus.Features;

/// <summary>
/// A button (not a switch) that opens the game's own "Customize" window - color, hat, skin, visor, pet, nameplate - at any time.
/// The game only offers that window in the lobby, at the laptop. The button uses that laptop itself, from anywhere,
/// so what opens is the very window from the lobby and it works the way it does there.
/// </summary>
internal sealed class CustomizeFeature : Feature
{
    private const string IdleText = "Opens the game's outfit window";

    private string _status = string.Empty;
    private float _statusUntil;
    private int _checkFrame = -1;

    public override string Id => "Customize";

    public override string Title => "Customize";

    public override string Category => "Look";

    public override string Description => Time.unscaledTime < _statusUntil ? _status : IdleText;

    public override KeyCode DefaultKey => KeyCode.F5;

    public override bool IsButton => true;

    protected override void OnPressed()
    {
        // Pressed while the window is open: close it, so one key opens and closes it.
        var open = FindOpenWindow();
        if (open != null)
        {
            open.Close(true);
            return;
        }

        var player = PlayerControl.LocalPlayer;
        var laptop = player != null ? FindLaptop() : null;
        if (laptop == null)
        {
            Say("Not available right now");
            AmodusPlugin.LogSource.LogInfo("Customize: there is no player or no customization laptop loaded at the moment.");
            return;
        }

        AmodusPlugin.LogSource.LogInfo("Customize: using " + Describe(laptop) + ".");

        // The laptop only works for a player who stands next to it, so for this one call it is moved to the player.
        var laptopTransform = laptop.transform;
        var home = laptopTransform.position;
        laptopTransform.position = player.transform.position;

        try
        {
            laptop.Use();
        }
        finally
        {
            laptopTransform.position = home;
        }

        _checkFrame = Time.frameCount + 30;
    }

    public override void OnUpdate()
    {
        if (_checkFrame < 0 || Time.frameCount < _checkFrame)
            return;

        _checkFrame = -1;

        if (FindOpenWindow() != null)
        {
            AmodusPlugin.LogSource.LogInfo("Customize: the window is open.");
            return;
        }

        Say("The game did not open it");
        AmodusPlugin.LogSource.LogWarning("Customize: the laptop was used, but no customization window appeared.");
    }

    /// <summary>The window, if it is open right now.</summary>
    private static PlayerCustomizationMenu FindOpenWindow()
    {
        var instance = PlayerCustomizationMenu.Instance;
        if (instance != null)
            return instance;

        // Only objects that stand in the scene are found here, not prefabs, so this is a window that is really open.
        var found = UnityEngine.Object.FindObjectsOfType<PlayerCustomizationMenu>();
        return found.Length > 0 ? found[0] : null;
    }

    /// <summary>
    /// The laptop that opens the window. It looks at everything that is loaded and not only at what stands in the scene:
    /// the lobby (and its laptop) is gone during a round, but the game may still keep the prefab it was made from.
    /// </summary>
    private static OptionsConsole FindLaptop()
    {
        OptionsConsole best = null;
        int bestScore = -1;

        foreach (var item in Resources.FindObjectsOfTypeAll(Il2CppType.Of<OptionsConsole>()))
        {
            var console = item != null ? item.TryCast<OptionsConsole>() : null;

            // HostOnly is the laptop of the game settings, not the one of the outfits.
            if (console == null || console.HostOnly || console.MenuPrefab == null)
                continue;

            int score = 0;
            if (console.MenuPrefab.GetComponent<PlayerCustomizationMenu>() != null)
                score += 2; // its window really is the customization window

            if (console.gameObject.activeInHierarchy)
                score += 1; // a real laptop in the lobby, not only a prefab

            if (score > bestScore)
            {
                best = console;
                bestScore = score;
            }
        }

        return best;
    }

    private static string Describe(OptionsConsole laptop)
    {
        try
        {
            string where = laptop.gameObject.activeInHierarchy ? "the laptop in the lobby" : "the laptop prefab";
            return where + " \"" + laptop.name + "\" with the window \"" + laptop.MenuPrefab.name + "\"";
        }
        catch (Exception e)
        {
            return "a laptop (" + e.GetType().Name + " while reading its name)";
        }
    }

    private void Say(string text)
    {
        _status = text;
        _statusUntil = Time.unscaledTime + 4f;
    }
}
