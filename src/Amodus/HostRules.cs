using System;
using AmongUs.GameOptions;
using UnityEngine;

namespace Amodus;

/// <summary>
/// The rules of the game (kill cooldown, speed...) that the host can change from the menu.
/// This class only knows where the game keeps them and how to tell the other players about a change;
/// the rows of the Rules tab (see <see cref="Features.RuleFeature"/>) say which rule they change and how far it may go.
/// The menu may set values that the game's own settings screen does not allow (a kill cooldown of 0.01 s, for example).
/// </summary>
internal static class HostRules
{
    // However fast the player clicks or holds a button, the rules are sent to the others at most this often.
    private const float SyncInterval = 0.25f;

    private enum Status
    {
        NotInGame,
        NotHost,
        NotClassic,
        Ready,
    }

    private static int _frame = -1;
    private static Status _status = Status.NotInGame;
    private static bool _dirty;
    private static float _lastSync = -100f;

    /// <summary>True when the rules can be changed now: the player is the host of a game in the classic mode.</summary>
    public static bool Available
    {
        get
        {
            Refresh();
            return _status == Status.Ready;
        }
    }

    /// <summary>True when the rules can at least be read (a player who is not the host sees the rules of the host).</summary>
    public static bool Readable
    {
        get
        {
            Refresh();
            return _status == Status.Ready || _status == Status.NotHost;
        }
    }

    /// <summary>Why the rules cannot be changed now (a few words for the row in the menu).</summary>
    public static string Reason
    {
        get
        {
            Refresh();
            switch (_status)
            {
                case Status.NotHost:
                    return "Host only";
                case Status.NotClassic:
                    return "Classic mode only";
                case Status.Ready:
                    return string.Empty;
                default:
                    return "Not in a game";
            }
        }
    }

    /// <summary>
    /// The options of the game the player is in. The game may replace this object (it does when options arrive from the host),
    /// so it is read again every time and never kept.
    /// </summary>
    public static IGameOptions Options
    {
        get
        {
            var manager = GameOptionsManager.Instance;
            return manager == null ? null : manager.CurrentGameOptions;
        }
    }

    /// <summary>
    /// True when the game itself would call the options invalid (a speed above 3, no impostor, more impostors than the lobby can
    /// have...). A game that is given such options disconnects the host, and the options stay in its memory, so no new lobby can be
    /// made until the game is restarted. A rule row asks this after every change and takes the change back when the answer is yes.
    /// </summary>
    public static bool IsInvalid(IGameOptions options)
    {
        try
        {
            int players = options.MaxPlayers;
            if (players <= 0)
                players = 15;

            return options.AreInvalid(players);
        }
        catch (Exception e)
        {
            ErrorOnce.Log("HostRules.IsInvalid", e);
            return false;
        }
    }

    /// <summary>A change was taken back because the game would not accept it: the player is told.</summary>
    public static void Warn(string rule, string value)
    {
        Notice.Say(rule + ": the game does not accept " + value);
    }

    /// <summary>A rule was changed: it is sent to the other players a moment later.</summary>
    public static void MarkChanged()
    {
        _dirty = true;
    }

    /// <summary>Sends the changes that are waiting. Called every frame by the rule rows.</summary>
    public static void Tick()
    {
        if (!_dirty)
            return;

        float now = Time.unscaledTime;
        if (now - _lastSync < SyncInterval)
            return;

        _dirty = false;
        _lastSync = now;

        try
        {
            Sync();
        }
        catch (Exception e)
        {
            ErrorOnce.Log("HostRules.Sync", e);
        }
    }

    private static void Sync()
    {
        if (!Available)
            return;

        var logic = GameManager.Instance.LogicOptions;
        logic.SyncOptions();

        // The kill cooldown is read back from the game's own logic: it shows whether the game uses what the menu has set.
        AmodusPlugin.LogSource.LogInfo($"Rules: sent to the players (the game now reads a kill cooldown of {logic.GetKillCooldown()} s).");
    }

    // The state is looked up once per frame, however many rows ask for it.
    private static void Refresh()
    {
        int frame = Time.frameCount;
        if (frame == _frame)
            return;

        _frame = frame;

        try
        {
            _status = Evaluate();
        }
        catch (Exception e)
        {
            _status = Status.NotInGame;
            ErrorOnce.Log("HostRules", e);
        }
    }

    private static Status Evaluate()
    {
        var game = GameManager.Instance;
        if (game == null || game.LogicOptions == null || GameOptionsManager.Instance == null)
            return Status.NotInGame;

        if (!game.IsNormal())
            return Status.NotClassic;

        var client = AmongUsClient.Instance;
        return client != null && client.AmHost ? Status.Ready : Status.NotHost;
    }
}
