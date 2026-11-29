using System;
using AmongUs.Data;
using UnityEngine;

namespace Amodus.Features;

/// <summary>
/// Choose your colour from the menu: one swatch for every colour of the game.
/// In a lobby the choice goes the way it goes in the game's own customization window: the player asks the host for the colour
/// (<c>CmdCheckColor</c>), and the host gives it, or a free one, and tells everybody. The colour is also saved as the colour for
/// the next games, as the game does it. Outside a game only the saving happens. Colours that other players wear are drawn faded,
/// because the host would give you another one. Whether the host accepts a change during a round is up to the host.
/// </summary>
internal sealed class ColorFeature : PaletteFeature
{
    // The standard colours of Among Us, in the order of the game (the position is the colour id). The names are always taken
    // from here; the colours only if the game's own list of colours cannot be read.
    private static readonly string[] Names =
    {
        "Red", "Blue", "Green", "Pink", "Orange", "Yellow", "Black", "White", "Purple",
        "Brown", "Cyan", "Lime", "Maroon", "Rose", "Banana", "Gray", "Tan", "Coral",
    };

    private static readonly int[] Standard =
    {
        0xC51111, 0x132ED1, 0x117F2D, 0xED54BA, 0xEF7D0D, 0xF5F557, 0x3F474E, 0xD6E0F0, 0x6B2FBB,
        0x71491E, 0x38FEDC, 0x50EF39, 0x5F1D2E, 0xECC0D3, 0xFFFEBE, 0x708191, 0x92877D, 0xEC7578,
    };

    private const float ReadEvery = 0.2f;   // seconds between two looks at the game
    private const float CheckAfter = 2f;    // seconds to wait for the host before looking at what it did

    private Color[] _colors;
    private string[] _takenBy;               // for every colour: the name of the player who wears it, or null
    private int _selected = -1;
    private float _nextRead;

    // A way of reading the game that threw once is not used again (it would throw on every frame).
    private bool _mineBroken;
    private bool _takenBroken;
    private bool _savedBroken;

    private string _status = string.Empty;
    private float _statusUntil;

    private int _wanted = -1;                // the colour that was asked for and is waited for
    private int _before = -1;                // the colour the player had at that moment
    private float _checkAt;

    public override string Id => "Color";

    public override string Title => "Color";

    public override string Category => "Look";

    public override string Description
    {
        get
        {
            if (Time.unscaledTime < _statusUntil)
                return _status;

            return _selected >= 0 ? "Now: " + NameOf(_selected) : "Click a color";
        }
    }

    public override int Count => Colors.Length;

    public override int Selected => _selected;

    public override Color ColorOf(int index) => Colors[index];

    public override string NameOf(int index) => index >= 0 && index < Names.Length ? Names[index] : "Color " + (index + 1);

    public override bool IsAvailable(int index)
    {
        return _takenBy == null || index < 0 || index >= _takenBy.Length || _takenBy[index] == null;
    }

    public override string HintFor(int index)
    {
        return IsAvailable(index) ? NameOf(index) : NameOf(index) + " - taken by " + _takenBy[index];
    }

    private Color[] Colors
    {
        get
        {
            if (_colors == null)
                _colors = LoadColors();

            return _colors;
        }
    }

    protected override void OnRefresh()
    {
        if (Time.unscaledTime >= _nextRead)
            Read();
    }

    /// <summary>The hotkey: the next free colour. The state is read again first, the menu may be closed and not keeping it up to date.</summary>
    protected override void OnPressed()
    {
        _nextRead = 0f;
        base.OnPressed();
    }

    protected override void OnChosen(int index)
    {
        Read();

        if (!IsAvailable(index))
        {
            Say(NameOf(index) + " is taken by " + _takenBy[index]);
            return;
        }

        Save(index);

        var me = PlayerControl.LocalPlayer;
        if (me == null)
        {
            // Not in a game: the colour is only saved, the game uses it in the next lobby.
            _selected = index;
            Say(NameOf(index) + " - saved for the next game");
            AmodusPlugin.LogSource.LogInfo("Color: " + NameOf(index) + " saved as the color for the next game (there is no player at the moment).");
            return;
        }

        _before = _selected;
        me.CmdCheckColor((byte)index);

        // Shown at once; the check a moment later shows what the host really did.
        _selected = index;
        _wanted = index;
        _checkAt = Time.unscaledTime + CheckAfter;

        Say("Asked the host for " + NameOf(index));
        AmodusPlugin.LogSource.LogInfo("Color: asked the host for " + NameOf(index) + " (" + index + ").");
    }

    public override void OnUpdate()
    {
        if (_wanted < 0 || Time.unscaledTime < _checkAt)
            return;

        int wanted = _wanted;
        _wanted = -1;
        Read();

        if (_selected == wanted)
        {
            Say("You are " + NameOf(wanted) + " now");
            AmodusPlugin.LogSource.LogInfo("Color: the host accepted " + NameOf(wanted) + ".");
        }
        else if (_selected == _before)
        {
            Say("The host did not change it");
            AmodusPlugin.LogSource.LogWarning("Color: asked for " + NameOf(wanted) + ", but the game still says " + NameOf(_selected) + ".");
        }
        else
        {
            Say("The host gave you " + NameOf(_selected));
            AmodusPlugin.LogSource.LogInfo("Color: asked for " + NameOf(wanted) + ", the host gave " + NameOf(_selected) + ".");
        }
    }

    // ------------------------------------------------------------------ reading the game

    private void Read()
    {
        _nextRead = Time.unscaledTime + ReadEvery;

        var me = PlayerControl.LocalPlayer;
        int selected = me != null ? ReadMine(me) : -1;
        ReadTaken(me);

        // Outside a game (or when the player cannot be read) the colour that is saved for the next game is the chosen one.
        if (selected < 0)
            selected = ReadSaved();

        _selected = selected;
    }

    private int ReadMine(PlayerControl me)
    {
        if (_mineBroken)
            return -1;

        try
        {
            var data = me.Data;
            var outfit = data != null ? data.DefaultOutfit : null;
            return outfit != null ? outfit.ColorId : -1;
        }
        catch (Exception e)
        {
            _mineBroken = true;
            ErrorOnce.Log("Color.mine", e);
            return -1;
        }
    }

    private void ReadTaken(PlayerControl me)
    {
        int count = Count;
        if (_takenBy == null || _takenBy.Length != count)
            _takenBy = new string[count];
        else
            Array.Clear(_takenBy, 0, count);

        if (me == null || _takenBroken)
            return;

        try
        {
            var players = PlayerControl.AllPlayerControls;
            if (players == null)
                return;

            for (int i = 0; i < players.Count; i++)
            {
                var other = players[i];
                if (other == null || other.AmOwner)
                    continue;

                var data = other.Data;
                if (data == null || data.Disconnected)
                    continue;

                var outfit = data.DefaultOutfit;
                if (outfit == null)
                    continue;

                int id = outfit.ColorId;
                if (id >= 0 && id < count)
                {
                    string name = data.PlayerName;
                    _takenBy[id] = string.IsNullOrEmpty(name) ? "another player" : name;
                }
            }
        }
        catch (Exception e)
        {
            _takenBroken = true;
            ErrorOnce.Log("Color.taken", e);
            Array.Clear(_takenBy, 0, count);
        }
    }

    private int ReadSaved()
    {
        if (_savedBroken)
            return -1;

        try
        {
            var player = DataManager.Player;
            var customization = player != null ? player.Customization : null;
            return customization != null ? customization.Color : -1;
        }
        catch (Exception e)
        {
            _savedBroken = true;
            ErrorOnce.Log("Color.saved", e);
            return -1;
        }
    }

    /// <summary>Saves the colour as the player's own choice, so the next lobby starts with it (what the game's window does too).</summary>
    private void Save(int index)
    {
        if (_savedBroken)
            return;

        try
        {
            var player = DataManager.Player;
            var customization = player != null ? player.Customization : null;
            if (customization != null)
                customization.Color = (byte)index;
        }
        catch (Exception e)
        {
            _savedBroken = true;
            ErrorOnce.Log("Color.save", e);
        }
    }

    // ------------------------------------------------------------------ colours

    /// <summary>The colours of the game, from its own list. If that cannot be read, the standard colours (same order, same values).</summary>
    private static Color[] LoadColors()
    {
        try
        {
            var palette = Palette.PlayerColors;
            if (palette != null && palette.Length > 0)
            {
                var result = new Color[palette.Length];
                for (int i = 0; i < result.Length; i++)
                {
                    var c = palette[i];
                    result[i] = new Color(c.r / 255f, c.g / 255f, c.b / 255f, 1f);
                }

                return result;
            }
        }
        catch (Exception e)
        {
            AmodusPlugin.LogSource.LogInfo("Color: the game's list of colors could not be read (" + e.GetType().Name + "), the standard colors are used.");
        }

        var standard = new Color[Standard.Length];
        for (int i = 0; i < standard.Length; i++)
        {
            int v = Standard[i];
            standard[i] = new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        }

        return standard;
    }

    private void Say(string text)
    {
        _status = text;
        _statusUntil = Time.unscaledTime + 4f;
    }
}
