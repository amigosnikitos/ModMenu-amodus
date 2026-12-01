using System;
using UnityEngine;

namespace Amodus;

/// <summary>
/// The player colours of the game: how many there are, what they look like and what they are called, who wears which,
/// and how to give a colour to a player. The Color palette, the Rainbow and the player list all go through here.
/// </summary>
internal static class ColorPalette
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

    private static Color[] _colors;

    /// <summary>How many colours the game has.</summary>
    public static int Count => All.Length;

    private static Color[] All
    {
        get
        {
            if (_colors == null)
                _colors = Load();

            return _colors;
        }
    }

    public static Color ColorOf(int index)
    {
        var all = All;
        return index >= 0 && index < all.Length ? all[index] : new Color(0.5f, 0.5f, 0.5f, 1f);
    }

    public static string NameOf(int index)
    {
        return index >= 0 && index < Names.Length ? Names[index] : "Color " + (index + 1);
    }

    /// <summary>
    /// For every colour: true when another player (not the local one) wears it. Null when the players cannot be read.
    /// </summary>
    public static bool[] TakenByOthers()
    {
        try
        {
            var players = PlayerControl.AllPlayerControls;
            if (players == null)
                return null;

            var taken = new bool[Count];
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
                if (id >= 0 && id < taken.Length)
                    taken[id] = true;
            }

            return taken;
        }
        catch (Exception e)
        {
            ErrorOnce.Log("ColorPalette.TakenByOthers", e);
            return null;
        }
    }

    /// <summary>The colour id the player wears now, or -1 when it cannot be read.</summary>
    public static int ColorIdOf(PlayerControl player)
    {
        try
        {
            var data = player != null ? player.Data : null;
            var outfit = data != null ? data.DefaultOutfit : null;
            return outfit != null ? outfit.ColorId : -1;
        }
        catch (Exception e)
        {
            ErrorOnce.Log("ColorPalette.ColorIdOf", e);
            return -1;
        }
    }

    /// <summary>
    /// Gives the colour to the player. The host just sets it, for anybody, and the game tells everybody; the colour may even be one
    /// that somebody else wears. A player who is not the host can only ask the host for his own colour (the host may give another
    /// one, or none). Returns false when nothing could be sent.
    /// </summary>
    public static bool Apply(PlayerControl player, int colorId)
    {
        if (player == null || colorId < 0 || colorId >= Count)
            return false;

        var client = AmongUsClient.Instance;
        if (client != null && client.AmHost)
        {
            player.RpcSetColor((byte)colorId);
            return true;
        }

        if (player.AmOwner)
        {
            player.CmdCheckColor((byte)colorId);
            return true;
        }

        return false;
    }

    /// <summary>The colours of the game, from its own list. If that cannot be read, the standard colours (same order, same values).</summary>
    private static Color[] Load()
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
}
