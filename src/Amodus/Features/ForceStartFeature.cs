using InnerNet;
using UnityEngine;

namespace Amodus.Features;

/// <summary>
/// Starts the game from the lobby even when there are fewer players than the game wants (the host only).
/// The game's own Start button stays grey until there are enough players. This button does what the Start button does,
/// but first lowers the number of players the lobby screen asks for (see <see cref="Patches.GameStartManagerPatches"/>
/// keeps it low while the start is under way). The usual five second countdown still runs, and a second press cancels it.
/// The game has several ways to start, so the button tries them one after another and writes each try into the log.
/// </summary>
internal sealed class ForceStartFeature : Feature
{
    private const string ReadyText = "Start even without enough players";

    // The Update of the lobby screen runs every frame; if it was not seen for this long, the lobby screen is gone.
    private const float SeenSeconds = 0.5f;

    // How long the lobby screen is held at "one player is enough" after a press (the countdown itself is 5 seconds).
    private const float ForceSeconds = 12f;

    private const float SayForSeconds = 3f;

    private GameStartManager _manager;
    private float _seenAt = -100f;
    private float _forceUntil;
    private int _stage;
    private float _stageAt;
    private int _savedMinPlayers;
    private string _say = string.Empty;
    private float _sayUntil;
    private string _description = ReadyText;

    public override string Id => "ForceStart";

    public override string Title => "Force start";

    public override string Category => "Lobby";

    public override string Description => _description;

    public override bool IsButton => true;

    /// <summary>True from the press until the game starts or the start is cancelled.</summary>
    public bool Forcing => Time.unscaledTime < _forceUntil;

    /// <summary>Called by the patch before every Update of the lobby screen.</summary>
    public void OnStartManagerUpdate(GameStartManager manager)
    {
        _manager = manager;
        _seenAt = Time.unscaledTime;

        if (Forcing && manager.MinPlayers != 1)
            manager.MinPlayers = 1;
    }

    public override void OnUpdate()
    {
        var client = AmongUsClient.Instance;
        bool inLobby = client != null && client.GameState == InnerNetClient.GameStates.Joined;

        if (!inLobby)
        {
            // The game has begun, or the player left the lobby: nothing is forced any more.
            if (_stage != 0 || Forcing)
            {
                Log(client != null && client.GameState == InnerNetClient.GameStates.Started ? "the game has started" : "left the lobby");
                _stage = 0;
                _forceUntil = 0f;
            }
        }
        else if (_stage != 0)
        {
            Advance();
        }
        else if (Forcing)
        {
            // The countdown has stopped without the game starting (cancelled with the Start button, for example).
            var manager = LobbyScreen();
            if (manager != null && manager.startState == GameStartManager.StartingStates.NotStarting)
                Stop();
        }

        RefreshDescription(client, inLobby);
    }

    protected override void OnPressed()
    {
        var client = AmongUsClient.Instance;
        var manager = LobbyScreen();

        if (client == null || manager == null || client.GameState != InnerNetClient.GameStates.Joined)
        {
            Say("Only in the lobby");
            return;
        }

        if (!client.AmHost)
        {
            Say("Only the host can start");
            return;
        }

        // The first try is still being checked.
        if (_stage != 0)
            return;

        if (manager.startState != GameStartManager.StartingStates.NotStarting)
        {
            // The countdown is running: a second press cancels it.
            manager.ResetStartState();
            Stop();
            Say("Start cancelled");
            Log("cancelled");
            return;
        }

        _savedMinPlayers = manager.MinPlayers;
        _forceUntil = Time.unscaledTime + ForceSeconds;
        manager.MinPlayers = 1;

        Log($"{PlayerCount()} players, the game wants {_savedMinPlayers}: starting anyway");

        // "true" is the answer to the game's "start with too few players?" question.
        manager.ReallyBegin(true);

        _stage = 1;
        _stageAt = Time.unscaledTime;
        Say("Starting...");
    }

    /// <summary>
    /// Checks whether the last try started the countdown; when it did not, the next way is tried.
    /// A call that does nothing is harmless, so a way is only tried when the one before it left the lobby screen unchanged.
    /// </summary>
    private void Advance()
    {
        var manager = LobbyScreen();
        if (manager == null)
        {
            Stop();
            return;
        }

        if (manager.startState != GameStartManager.StartingStates.NotStarting)
        {
            Log($"the countdown has started (try {_stage})");
            _stage = 0;
            return;
        }

        // The last try (starting at once) gets longer: the answer has to come back from the server.
        float wait = _stage >= 3 ? 2.5f : 0.6f;
        float now = Time.unscaledTime;
        if (now - _stageAt < wait)
            return;

        _stageAt = now;

        switch (_stage)
        {
            case 1:
                Log("ReallyBegin did not start the countdown, trying BeginGame");
                _stage = 2;
                manager.BeginGame();
                break;
            case 2:
                Log("BeginGame did not start the countdown, trying FinallyBegin");
                _stage = 3;
                manager.FinallyBegin();
                break;
            default:
                Log("the game did not start, giving up");
                Say("Could not start (see the log)");
                Stop();
                break;
        }
    }

    /// <summary>Nothing is forced any more: the lobby screen gets back the number of players it asked for.</summary>
    private void Stop()
    {
        _stage = 0;
        _forceUntil = 0f;

        var manager = LobbyScreen();
        if (manager != null && _savedMinPlayers > 0)
            manager.MinPlayers = _savedMinPlayers;
    }

    /// <summary>The lobby screen, or null when the player is not looking at one.</summary>
    private GameStartManager LobbyScreen()
    {
        if (_manager == null || Time.unscaledTime - _seenAt > SeenSeconds)
            return null;

        return _manager;
    }

    private void RefreshDescription(AmongUsClient client, bool inLobby)
    {
        if (Time.unscaledTime < _sayUntil)
            _description = _say;
        else if (!inLobby || LobbyScreen() == null)
            _description = "Only in the lobby";
        else if (!client.AmHost)
            _description = "Only the host can start";
        else if (_stage != 0 || Forcing)
            _description = "Starting... press again to cancel";
        else
            _description = ReadyText;
    }

    private void Say(string text)
    {
        _say = text;
        _sayUntil = Time.unscaledTime + SayForSeconds;
    }

    private static int PlayerCount()
    {
        var players = PlayerControl.AllPlayerControls;
        return players == null ? 0 : players.Count;
    }

    private static void Log(string text)
    {
        AmodusPlugin.LogSource.LogInfo("ForceStart: " + text);
    }
}
