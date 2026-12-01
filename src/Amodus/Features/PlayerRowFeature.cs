using UnityEngine;

namespace Amodus.Features;

/// <summary>What is open under a player's row: a grid of colours, a grid of roles, or nothing.</summary>
internal enum PlayerPicker
{
    None = 0,
    Color = 1,
    Role = 2,
}

/// <summary>
/// One row of the Players tab: a player with the buttons Color, Role, Kick and Ban. There are as many of these features as a game
/// can have players (see <see cref="PlayerList.MaxSlots"/>); the row with number N shows the N-th player and is hidden while there is none.
/// Color and Role open a grid under the row (a click on a cell gives the player that colour or role); Kick and Ban have to be pressed
/// twice, so a wrong click does no harm. What the buttons do to the game is in <see cref="PlayerList"/>; the menu window draws the row and
/// reports the clicks (see <c>MenuWindow.Players.cs</c>).
/// </summary>
internal sealed class PlayerRowFeature : Feature
{
    private const float ConfirmSeconds = 3f;

    private enum Armed
    {
        None = 0,
        Kick = 1,
        Ban = 2,
    }

    private readonly int _slot;

    // The row follows the player: when another player takes this place of the list, whatever was open or armed is forgotten.
    private int _boundId = -1;
    private PlayerPicker _picker;
    private Armed _armed;
    private float _armedUntil;

    public PlayerRowFeature(int slot)
    {
        _slot = slot;
    }

    public override string Id => "PlayerRow" + (_slot + 1);

    public override string Title
    {
        get
        {
            var info = Bind();
            return info != null ? info.Name : string.Empty;
        }
    }

    public override string Category => "Players";

    public override string Description => InfoLine;

    public override bool IsButton => true;

    public override bool HasHotkey => false;

    public override bool IsShown => PlayerList.Count > _slot;

    public override string TabHint => "Color / Role: pick for a player     Kick / Ban: press twice     Host only";

    /// <summary>The player of this row, or null while there is none.</summary>
    public PlayerInfo Info => Bind();

    /// <summary>What is open under the row.</summary>
    public PlayerPicker Picker
    {
        get
        {
            Bind();
            return _picker;
        }
    }

    /// <summary>The second line of the row: the role, "dead", "you", "host".</summary>
    public string InfoLine
    {
        get
        {
            var info = Bind();
            return info != null ? info.Line : string.Empty;
        }
    }

    // ------------------------------------------------------------------ the buttons

    public bool ColorEnabled => PlayerList.ColorBlocked(Bind()) == null;

    public bool RoleEnabled => PlayerList.RoleBlocked(Bind()) == null;

    public bool KickEnabled => PlayerList.KickBlocked(Bind(), false) == null;

    public bool BanEnabled => PlayerList.KickBlocked(Bind(), true) == null;

    /// <summary>True for the five seconds after Kick was pressed once: the next press kicks.</summary>
    public bool KickArmed
    {
        get
        {
            Bind();
            return _armed == Armed.Kick && Time.unscaledTime < _armedUntil;
        }
    }

    public bool BanArmed
    {
        get
        {
            Bind();
            return _armed == Armed.Ban && Time.unscaledTime < _armedUntil;
        }
    }

    public void PressColor()
    {
        var info = Bind();
        if (info == null)
            return;

        string why = PlayerList.ColorBlocked(info);
        if (why != null)
        {
            Notice.Say(why);
            return;
        }

        _armed = Armed.None;
        _picker = _picker == PlayerPicker.Color ? PlayerPicker.None : PlayerPicker.Color;
    }

    public void PressRole()
    {
        var info = Bind();
        if (info == null)
            return;

        string why = PlayerList.RoleBlocked(info);
        if (why != null)
        {
            Notice.Say(why);
            return;
        }

        _armed = Armed.None;
        _picker = _picker == PlayerPicker.Role ? PlayerPicker.None : PlayerPicker.Role;
    }

    public void PressKick() => PressDanger(false);

    public void PressBan() => PressDanger(true);

    /// <summary>The first press arms the button ("Sure?"), the second one within a few seconds does it.</summary>
    private void PressDanger(bool ban)
    {
        var info = Bind();
        if (info == null)
            return;

        string why = PlayerList.KickBlocked(info, ban);
        if (why != null)
        {
            Notice.Say(why);
            return;
        }

        var wanted = ban ? Armed.Ban : Armed.Kick;
        if (_armed == wanted && Time.unscaledTime < _armedUntil)
        {
            _armed = Armed.None;
            Notice.Say(PlayerList.Kick(info, ban));
            return;
        }

        _armed = wanted;
        _armedUntil = Time.unscaledTime + ConfirmSeconds;
        _picker = PlayerPicker.None;
        Notice.Say((ban ? "Ban " : "Kick ") + info.Name + "? Press again to confirm");
    }

    // ------------------------------------------------------------------ the grid under the row

    /// <summary>True when the grid is made of colours (otherwise of roles).</summary>
    public bool GridIsColor => Picker == PlayerPicker.Color;

    /// <summary>How many cells the open grid has (0 when nothing is open).</summary>
    public int GridCount
    {
        get
        {
            switch (Picker)
            {
                case PlayerPicker.Color:
                    return ColorPalette.Count;
                case PlayerPicker.Role:
                    return Roles().Length;
                default:
                    return 0;
            }
        }
    }

    public string GridLabel(int index)
    {
        if (_picker == PlayerPicker.Role)
        {
            var roles = Roles();
            return index >= 0 && index < roles.Length ? GameRoles.NameOf(roles[index]) : string.Empty;
        }

        return ColorPalette.NameOf(index);
    }

    public Color GridColor(int index) => ColorPalette.ColorOf(index);

    /// <summary>The cell that is the player's colour or role now, or -1.</summary>
    public int GridSelected
    {
        get
        {
            var info = Bind();
            if (info == null)
                return -1;

            if (_picker == PlayerPicker.Color)
                return info.ColorId;

            if (_picker == PlayerPicker.Role && info.RoleKnown)
            {
                var roles = Roles();
                for (int i = 0; i < roles.Length; i++)
                {
                    if (roles[i] == info.Role)
                        return i;
                }
            }

            return -1;
        }
    }

    /// <summary>A cell of the grid was clicked: the player gets that colour or role.</summary>
    public void PickGrid(int index)
    {
        var info = Bind();
        if (info == null)
            return;

        if (_picker == PlayerPicker.Color)
        {
            if (index >= 0 && index < ColorPalette.Count)
                Notice.Say(PlayerList.SetColor(info, index));
        }
        else if (_picker == PlayerPicker.Role)
        {
            var roles = Roles();
            if (index < 0 || index >= roles.Length)
                return;

            Notice.Say(PlayerList.SetRole(info, roles[index]));

            // A role is given once; a colour grid stays open, to try one colour after another.
            _picker = PlayerPicker.None;
        }
    }

    private AmongUs.GameOptions.RoleTypes[] Roles()
    {
        var info = Bind();
        return GameRoles.For(info != null && info.IsDead);
    }

    /// <summary>Looks up the player of this row. If it is another one than last time, the row starts afresh.</summary>
    private PlayerInfo Bind()
    {
        var info = PlayerList.At(_slot);
        int id = info != null ? info.Id : -1;

        if (id != _boundId)
        {
            _boundId = id;
            _picker = PlayerPicker.None;
            _armed = Armed.None;
        }

        return info;
    }
}
