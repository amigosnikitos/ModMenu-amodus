using UnityEngine;

namespace Amodus.Features;

/// <summary>
/// While it is on, the game cannot end: every end of a round (the last impostor gone, all tasks done, a sabotage, a vote...)
/// is announced by the host with <c>GameManager.RpcEndGame</c>, and the patch in <see cref="Patches.GameEndPatches"/> makes that call do
/// nothing. It is for the host (the other players' games end when the host's game does). It is meant for trying things out,
/// for example changing roles in the middle of a round, which can leave a team without a player and end the round at once.
/// </summary>
internal sealed class NoGameEndFeature : Feature
{
    private const float LogEvery = 5f;

    private float _lastLog = -100f;

    public override string Id => "NoGameEnd";

    public override string Title => "No game end";

    public override string Category => "Host";

    public override string Description => Enabled ? "On: nothing can end the game" : "Stop the game from ending";

    /// <summary>Called by the patch each time the game tried to end while the feature is on.</summary>
    public void OnBlocked()
    {
        // The game asks again on every physics step while its end condition holds, so the message is shown now and then only.
        float now = Time.unscaledTime;
        if (now - _lastLog < LogEvery)
            return;

        _lastLog = now;
        AmodusPlugin.LogSource.LogInfo("NoGameEnd: the game tried to end, it was stopped.");
        Notice.Say("The game wanted to end - stopped");
    }
}
