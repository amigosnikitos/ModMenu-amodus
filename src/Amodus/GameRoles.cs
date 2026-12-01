using System;
using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using UnityEngine;

namespace Amodus;

/// <summary>
/// Which roles the game has, and what to call them. The list comes from the game itself (its role manager), so a role that a
/// game update adds shows up by itself; until the game has been read, a fixed list of the usual roles is used.
/// </summary>
internal static class GameRoles
{
    private const float ReadEvery = 2f;

    private static readonly RoleTypes[] FallbackAlive =
    {
        RoleTypes.Crewmate, RoleTypes.Impostor, RoleTypes.Scientist, RoleTypes.Engineer, RoleTypes.Shapeshifter,
        RoleTypes.Noisemaker, RoleTypes.Phantom, RoleTypes.Tracker, RoleTypes.Detective, RoleTypes.Viper,
    };

    private static readonly RoleTypes[] FallbackGhost =
    {
        RoleTypes.CrewmateGhost, RoleTypes.ImpostorGhost, RoleTypes.GuardianAngel,
    };

    private static readonly Dictionary<int, string> NameCache = new Dictionary<int, string>();

    private static RoleTypes[] _alive = FallbackAlive;
    private static RoleTypes[] _ghost = FallbackGhost;
    private static HashSet<int> _known;         // null: the game's list was not read, every role is assumed to exist
    private static float _nextRead;
    private static bool _broken;

    /// <summary>The roles a player can be given: the roles of the living, or (for a dead player) the roles of ghosts.</summary>
    public static RoleTypes[] For(bool dead)
    {
        Refresh();
        return dead ? _ghost : _alive;
    }

    /// <summary>False when the game has been read and has no such role.</summary>
    public static bool Exists(RoleTypes role)
    {
        Refresh();
        return _known == null || _known.Contains((int)role);
    }

    /// <summary>"Shapeshifter", "Guardian Angel".</summary>
    public static string NameOf(RoleTypes role)
    {
        int key = (int)role;
        string cached;
        if (NameCache.TryGetValue(key, out cached))
            return cached;

        string raw = role.ToString();
        var text = new StringBuilder();
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (i > 0 && char.IsUpper(c))
                text.Append(' ');

            text.Append(c);
        }

        string name = text.ToString();
        NameCache[key] = name;
        return name;
    }

    private static void Refresh()
    {
        float now = Time.unscaledTime;
        if (now < _nextRead)
            return;

        _nextRead = now + ReadEvery;
        if (_broken)
            return;

        try
        {
            var manager = RoleManager.Instance;
            var all = manager != null ? manager.AllRoles : null;
            if (all == null || all.Count == 0)
            {
                _known = null;
                _alive = FallbackAlive;
                _ghost = FallbackGhost;
                return;
            }

            var known = new HashSet<int>();
            var alive = new List<RoleTypes>();
            var ghost = new List<RoleTypes>();

            for (int i = 0; i < all.Count; i++)
            {
                var behaviour = all[i];
                if (behaviour == null)
                    continue;

                RoleTypes type = behaviour.Role;
                if (!known.Add((int)type))
                    continue;

                if (RoleManager.IsGhostRole(type))
                    ghost.Add(type);
                else
                    alive.Add(type);
            }

            alive.Sort();
            ghost.Sort();

            _known = known;
            _alive = alive.ToArray();
            _ghost = ghost.ToArray();
        }
        catch (Exception e)
        {
            // The usual roles are used from now on.
            _broken = true;
            _known = null;
            _alive = FallbackAlive;
            _ghost = FallbackGhost;
            ErrorOnce.Log("GameRoles", e);
        }
    }
}
