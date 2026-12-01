using Amodus.Features;
using UnityEngine;

namespace Amodus.Ui;

/// <summary>
/// The rows of the Players tab: a mark in the colour of the player, his name, a line about him (role, "dead", "you", "host")
/// and the buttons Color, Role, Kick and Ban. Color and Role open a grid under the row; a click on a cell of the grid gives the player
/// that colour or role. Kick and Ban have to be pressed twice (the button says "Sure?" in between).
/// What the buttons do to the game is in <see cref="PlayerList"/> and <see cref="PlayerRowFeature"/>; the rest of the window is in MenuWindow.cs.
/// </summary>
internal static partial class MenuWindow
{
    private const float PlayerMark = 26f;
    private const float PlayerTextLeft = 46f;
    private const float PlayerButtonGap = 4f;
    private const float ColorButtonWidth = 46f;
    private const float RoleButtonWidth = 40f;
    private const float KickButtonWidth = 42f;
    private const float BanButtonWidth = 40f;

    // What the four buttons take at the right of the row (the text of the player ends before them).
    private const float PlayerButtonsWidth = 12f + ColorButtonWidth + RoleButtonWidth + KickButtonWidth + BanButtonWidth + 3f * PlayerButtonGap + 8f;

    // The grid under a row: colours are small squares, roles are wider buttons with a name.
    private const int PlayerColorColumns = 9;
    private const int PlayerRoleColumns = 3;
    private const float PlayerColorCell = 28f;
    private const float PlayerRoleCell = 30f;
    private const float PlayerCellGap = 6f;

    // The text is not clipped by the painter, so a long name or line is shortened to what fits between the mark and the buttons.
    private const int NameLimit = 17;
    private const int LineLimit = 26;

    // For the colour grid of a player who is not the host: the colours other players wear (those cannot be asked for). Null: all are free.
    private static bool[] _playerTaken;

    /// <summary>Called every frame (see Update): reads what the colour grids need.</summary>
    private static void PreparePlayers()
    {
        _playerTaken = null;

        for (int i = _first; i < _end; i++)
        {
            var player = _view[i] as PlayerRowFeature;
            if (player == null || player.Picker != PlayerPicker.Color)
                continue;

            // The host can give any colour to anybody; the others only ask for a free colour for themselves.
            if (!PlayerList.AmHost)
                _playerTaken = ColorPalette.TakenByOthers();

            return;
        }
    }

    private static bool ColorFree(int index)
    {
        return _playerTaken == null || index < 0 || index >= _playerTaken.Length || !_playerTaken[index];
    }

    // ------------------------------------------------------------------ layout

    /// <summary>A normal row, or - while a grid is open under it - the row and the grid.</summary>
    private static float PlayerRowHeight(PlayerRowFeature player)
    {
        int count = player.GridCount;
        if (count <= 0)
            return RowHeight;

        bool colors = player.GridIsColor;
        int columns = colors ? PlayerColorColumns : PlayerRoleColumns;
        float cell = colors ? PlayerColorCell : PlayerRoleCell;
        int lines = (count + columns - 1) / columns;

        return RowHeight + lines * cell + (lines - 1) * PlayerCellGap + SwatchBottom;
    }

    // The buttons, counted from the right edge of the row: Color Role Kick Ban
    private static Rect PlayerButton(Rect row, float fromRight, float width)
    {
        return new Rect(row.x + row.width - 12f - fromRight - width, row.y + (RowHeight - ChipHeight) * 0.5f, width, ChipHeight);
    }

    private static Rect PlayerBanRect(Rect row)
    {
        return PlayerButton(row, 0f, BanButtonWidth);
    }

    private static Rect PlayerKickRect(Rect row)
    {
        return PlayerButton(row, BanButtonWidth + PlayerButtonGap, KickButtonWidth);
    }

    private static Rect PlayerRoleRect(Rect row)
    {
        return PlayerButton(row, BanButtonWidth + KickButtonWidth + 2f * PlayerButtonGap, RoleButtonWidth);
    }

    private static Rect PlayerColorRect(Rect row)
    {
        return PlayerButton(row, BanButtonWidth + KickButtonWidth + RoleButtonWidth + 3f * PlayerButtonGap, ColorButtonWidth);
    }

    private static Rect PlayerCellRect(Rect row, bool colors, int index)
    {
        int columns = colors ? PlayerColorColumns : PlayerRoleColumns;
        float height = colors ? PlayerColorCell : PlayerRoleCell;
        float width = (row.width - 2f * SwatchSide - (columns - 1) * PlayerCellGap) / columns;
        int column = index % columns;
        int line = index / columns;

        return new Rect(
            row.x + SwatchSide + column * (width + PlayerCellGap),
            row.y + RowHeight + line * (height + PlayerCellGap),
            width,
            height);
    }

    /// <summary>The number of the cell of the open grid under the point, or -1.</summary>
    private static int PlayerCellAt(Rect row, PlayerRowFeature player, float x, float y)
    {
        int count = player.GridCount;
        if (count <= 0)
            return -1;

        bool colors = player.GridIsColor;
        for (int i = 0; i < count; i++)
        {
            if (Hit(PlayerCellRect(row, colors, i), x, y))
                return i;
        }

        return -1;
    }

    // ------------------------------------------------------------------ input

    /// <summary>A click in a player's row: one of the four buttons, or a cell of the grid under it.</summary>
    private static void ClickPlayerRow(Rect row, PlayerRowFeature player, bool left)
    {
        if (!left)
            return;

        if (Hit(PlayerColorRect(row), _mx, _my))
        {
            player.PressColor();
        }
        else if (Hit(PlayerRoleRect(row), _mx, _my))
        {
            player.PressRole();
        }
        else if (Hit(PlayerKickRect(row), _mx, _my))
        {
            player.PressKick();
        }
        else if (Hit(PlayerBanRect(row), _mx, _my))
        {
            player.PressBan();
        }
        else
        {
            int cell = PlayerCellAt(row, player, _mx, _my);
            if (cell >= 0 && (!player.GridIsColor || ColorFree(cell)))
                player.PickGrid(cell);
        }
    }

    // ------------------------------------------------------------------ drawing

    private static void DrawPlayerRow(Rect row, PlayerRowFeature player)
    {
        var info = player.Info;
        if (info == null)
            return;

        var titleLine = new Rect(row.x, row.y, row.width, RowHeight);
        Painter.Fill(row, Row);
        if (Hit(titleLine, _mx, _my))
            Painter.Fill(titleLine, RowHover);

        // The mark at the left is the colour of the player.
        var mark = new Rect(row.x + 12f, row.y + (RowHeight - PlayerMark) * 0.5f, PlayerMark, PlayerMark);
        Painter.Fill(mark, ColorPalette.ColorOf(info.ColorId));

        int count = player.GridCount;
        bool colors = player.GridIsColor;
        int hover = count > 0 ? PlayerCellAt(row, player, _mx, _my) : -1;

        // While the mouse is over a cell, the line under the name says what the cell is (a colour or a role).
        string line = hover >= 0 ? player.GridLabel(hover) : player.InfoLine;

        float textWidth = row.width - PlayerTextLeft - PlayerButtonsWidth;
        Painter.Text(new Rect(row.x + PlayerTextLeft, row.y + 5f, textWidth, 22f), Clip(info.Name, NameLimit), TextBright, BodyFont, Painter.Align.Left);
        Painter.Text(new Rect(row.x + PlayerTextLeft, row.y + 27f, textWidth, 18f), Clip(line, LineLimit), TextDim, SmallFont, Painter.Align.Left);

        DrawPlayerButton(PlayerColorRect(row), "Color", player.ColorEnabled, player.Picker == PlayerPicker.Color, false);
        DrawPlayerButton(PlayerRoleRect(row), "Role", player.RoleEnabled, player.Picker == PlayerPicker.Role, false);

        bool kickArmed = player.KickArmed;
        bool banArmed = player.BanArmed;
        DrawPlayerButton(PlayerKickRect(row), kickArmed ? "Sure?" : "Kick", player.KickEnabled, false, kickArmed);
        DrawPlayerButton(PlayerBanRect(row), banArmed ? "Sure?" : "Ban", player.BanEnabled, false, banArmed);

        if (count <= 0)
            return;

        int selected = player.GridSelected;
        for (int i = 0; i < count; i++)
        {
            var cell = PlayerCellRect(row, colors, i);
            if (colors)
                DrawPlayerColorCell(cell, player.GridColor(i), i == selected, i == hover, ColorFree(i));
            else
                DrawPlayerRoleCell(cell, player.GridLabel(i), i == selected, i == hover);
        }
    }

    /// <summary>
    /// A button of a player's row. A button that does not work now (the player is not the host) is dimmed, but it can still be clicked:
    /// the footer then says why. An open grid is marked with the accent colour, a button that waits for the second press is red.
    /// </summary>
    private static void DrawPlayerButton(Rect r, string text, bool enabled, bool open, bool danger)
    {
        if (!enabled)
        {
            Painter.Fill(r, TrackOff);
            Painter.Text(r, text, TextDim, ChipFont, Painter.Align.Center);
            return;
        }

        if (danger)
        {
            Painter.Fill(r, CloseHover);
            Painter.Text(r, text, White, ChipFont, Painter.Align.Center);
            return;
        }

        DrawChip(r, text, open);
    }

    private static void DrawPlayerColorCell(Rect r, Color color, bool selected, bool hover, bool free)
    {
        // A ring around the cell: the accent colour for the colour the player has, a light one under the mouse.
        if (selected)
            Painter.Fill(Inflate(r, 2f), Accent);
        else if (hover && free)
            Painter.Fill(Inflate(r, 2f), TextMid);

        if (free)
        {
            Painter.Fill(r, color);
            return;
        }

        // Another player wears this colour and it cannot be asked for: faded and crossed.
        Painter.Fill(r, Fade(color));
        Painter.Text(r, "x", TextDim, BodyFont, Painter.Align.Center);
    }

    private static void DrawPlayerRoleCell(Rect r, string label, bool selected, bool hover)
    {
        Painter.Fill(r, selected ? Accent : (hover ? ChipHover : Chip));
        Painter.Text(r, label, selected ? White : TextMid, ChipFont, Painter.Align.Center);
    }

    /// <summary>The text, shortened (with ".." at the end) to at most <paramref name="limit"/> characters.</summary>
    private static string Clip(string text, int limit)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        return text.Length <= limit ? text : text.Substring(0, limit - 2) + "..";
    }
}
