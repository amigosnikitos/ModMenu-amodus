using System;
using AmongUs.GameOptions;
using InnerNet;
using UnityEngine;

namespace Amodus;

/// <summary>One player of the game, as the player list shows him. A new copy is made a few times a second.</summary>
internal sealed class PlayerInfo
{
    public byte Id;
    public int ClientId;
    public string Name = string.Empty;
    public int ColorId;
    public bool IsDead;
    public bool IsLocal;
    public bool IsHost;

    /// <summary>True when the role is known to this player: the host knows every role, the others only their own.</summary>
    public bool RoleKnown;

    public RoleTypes Role;

    /// <summary>The second line of the player's row: the role, "dead", "you" or "host".</summary>
    public string Line = string.Empty;
}

/// <summary>
/// The players of the game the local player is in (a snapshot, read a few times a second), and what can be done to them:
/// kick, ban, give a role, give a colour. The rows of the Players tab (see <see cref="Features.PlayerRowFeature"/>) use this class.
/// Kicking, banning and giving roles are the host's rights; a player who is not the host gets a short reason instead.
/// </summary>
internal static class PlayerList
{
    /// <summary>The game has at most 15 players.</summary>
    public const int MaxSlots = 15;

    private const float ReadEvery = 0.25f;

    private static readonly PlayerInfo[] Slots = new PlayerInfo[MaxSlots];

    private static int _count;
    private static float _nextRead;
    private static bool _amHost;
    private static bool _gameStarted;
    private static bool _canKick;
    private static bool _canBan;

    public static int Count
    {
        get
        {
            Refresh();
            return _count;
        }
    }

    /// <summary>True when the game has started (not in the lobby, not on the end screen).</summary>
    public static bool GameStarted
    {
        get
        {
            Refresh();
            return _gameStarted;
        }
    }

    public static bool AmHost
    {
        get
        {
            Refresh();
            return _amHost;
        }
    }

    /// <summary>The player in this place of the list, or null.</summary>
    public static PlayerInfo At(int slot)
    {
        Refresh();
        return slot >= 0 && slot < _count ? Slots[slot] : null;
    }

    // ------------------------------------------------------------------ what is allowed

    /// <summary>Why the player cannot be kicked (or banned) now, or null when he can.</summary>
    public static string KickBlocked(PlayerInfo info, bool ban)
    {
        Refresh();

        string verb = ban ? "ban" : "kick";
        if (info == null)
            return "No such player";
        if (info.IsLocal)
            return "You cannot " + verb + " yourself";
        if (_amHost)
            return null;
        if (info.IsHost)
            return "Nobody can " + verb + " the host";

        // A player who is not the host may be allowed by the game (a vote to kick).
        if (ban ? _canBan : _canKick)
            return null;

        return "Only the host can " + verb;
    }

    /// <summary>Why the colour of the player cannot be changed now, or null when it can.</summary>
    public static string ColorBlocked(PlayerInfo info)
    {
        Refresh();

        if (info == null)
            return "No such player";

        // The host gives any colour to anybody; everybody else can only ask for his own.
        return _amHost || info.IsLocal ? null : "Only the host can change the color of others";
    }

    /// <summary>Why the role of the player cannot be changed now, or null when it can.</summary>
    public static string RoleBlocked(PlayerInfo info)
    {
        Refresh();

        if (info == null)
            return "No such player";
        if (!_amHost)
            return "Only the host can change roles";
        if (!_gameStarted)
            return "Roles can be changed once the game has started";

        return null;
    }

    // ------------------------------------------------------------------ what can be done

    /// <summary>Kicks (or bans) the player. Returns a line for the player: what was done, or what went wrong.</summary>
    public static string Kick(PlayerInfo info, bool ban)
    {
        string verb = ban ? "ban" : "kick";

        try
        {
            var client = AmongUsClient.Instance;
            if (client == null)
                return "Not in a game";

            client.KickPlayer(info.ClientId, ban);
            AmodusPlugin.LogSource.LogInfo("Players: asked the game to " + verb + " " + info.Name + " (client " + info.ClientId + ").");
            return (ban ? "Banned " : "Kicked ") + info.Name;
        }
        catch (Exception e)
        {
            ErrorOnce.Log("Players." + verb, e);
            return "Could not " + verb + " " + info.Name;
        }
    }

    /// <summary>Gives the player a role (the host only; the other players are told by the game).</summary>
    public static string SetRole(PlayerInfo info, RoleTypes role)
    {
        try
        {
            var player = Find(info.Id);
            if (player == null)
                return info.Name + " has left";

            // "true": the role replaces the one the player has.
            player.RpcSetRole(role, true);
            AmodusPlugin.LogSource.LogInfo("Players: gave " + info.Name + " the role " + GameRoles.NameOf(role) + ".");
            return info.Name + ": " + GameRoles.NameOf(role);
        }
        catch (Exception e)
        {
            ErrorOnce.Log("Players.SetRole", e);
            return "Could not change the role of " + info.Name;
        }
    }

    /// <summary>Gives the player a colour (see <see cref="ColorPalette.Apply"/> for who may do what).</summary>
    public static string SetColor(PlayerInfo info, int colorId)
    {
        try
        {
            var player = Find(info.Id);
            if (player == null)
                return info.Name + " has left";

            if (!ColorPalette.Apply(player, colorId))
                return "Only the host can change the color of others";

            string color = ColorPalette.NameOf(colorId);
            AmodusPlugin.LogSource.LogInfo("Players: color " + color + " for " + info.Name + ".");
            return AmHost ? info.Name + ": " + color : "Asked the host for " + color;
        }
        catch (Exception e)
        {
            ErrorOnce.Log("Players.SetColor", e);
            return "Could not change the color of " + info.Name;
        }
    }

    // ------------------------------------------------------------------ reading the game

    private static PlayerControl Find(byte id)
    {
        var players = PlayerControl.AllPlayerControls;
        if (players == null)
            return null;

        for (int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            if (player != null && player.PlayerId == id)
                return player;
        }

        return null;
    }

    private static void Refresh()
    {
        float now = Time.unscaledTime;
        if (now < _nextRead)
            return;

        _nextRead = now + ReadEvery;

        try
        {
            Read();
        }
        catch (Exception e)
        {
            Clear();
            ErrorOnce.Log("PlayerList", e);
        }
    }

    private static void Clear()
    {
        _count = 0;
        _amHost = false;
        _gameStarted = false;
        _canKick = false;
        _canBan = false;

        for (int i = 0; i < MaxSlots; i++)
            Slots[i] = null;
    }

    private static void Read()
    {
        var client = AmongUsClient.Instance;
        var players = PlayerControl.AllPlayerControls;
        if (client == null || players == null)
        {
            Clear();
            return;
        }

        _amHost = client.AmHost;
        _gameStarted = client.GameState == InnerNetClient.GameStates.Started;
        _canKick = CanKick(client);
        _canBan = CanBan(client);

        int count = 0;
        for (int i = 0; i < players.Count && count < MaxSlots; i++)
        {
            var player = players[i];
            if (player == null)
                continue;

            var data = player.Data;
            if (data == null || data.Disconnected)
                continue;

            var outfit = data.DefaultOutfit;
            string name = data.PlayerName;
            if (string.IsNullOrEmpty(name))
                name = "Player " + (player.PlayerId + 1);

            var info = new PlayerInfo
            {
                Id = player.PlayerId,
                ClientId = data.ClientId,
                Name = name,
                ColorId = outfit != null ? outfit.ColorId : 0,
                IsDead = data.IsDead,
                IsLocal = player.AmOwner,
                IsHost = data.ClientId == client.HostId,
            };

            // The host knows the role of everybody, the other players only their own.
            if (_gameStarted && (_amHost || info.IsLocal))
            {
                var behaviour = data.Role;
                if (behaviour != null)
                {
                    info.Role = behaviour.Role;
                    info.RoleKnown = true;
                }
            }

            info.Line = DescribeLine(info);
            Slots[count++] = info;
        }

        for (int i = count; i < MaxSlots; i++)
            Slots[i] = null;

        _count = count;
    }

    private static string DescribeLine(PlayerInfo info)
    {
        string line = info.RoleKnown ? GameRoles.NameOf(info.Role) : (_gameStarted ? "role hidden" : "in the lobby");

        if (info.IsDead)
            line += ", dead";

        if (info.IsLocal)
            line += ", you";
        else if (info.IsHost)
            line += ", host";

        return line;
    }

    // Whether the game lets this player kick or ban. A call that fails counts as "no".
    private static bool CanKick(AmongUsClient client)
    {
        try
        {
            return client.CanKick();
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool CanBan(AmongUsClient client)
    {
        try
        {
            return client.CanBan();
        }
        catch (Exception)
        {
            return false;
        }
    }
}
