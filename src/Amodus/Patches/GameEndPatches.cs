using System;
using Amodus.Features;
using HarmonyLib;

namespace Amodus.Patches;

/// <summary>
/// Every end of a round goes through <c>GameManager.RpcEndGame</c> (the host calls it, and it tells everybody that the game is over).
/// While "No game end" is on, the call is skipped.
/// </summary>
[HarmonyPatch(typeof(GameManager), nameof(GameManager.RpcEndGame))]
internal static class GameEndPatches
{
    /// <summary>Returning false skips the game's own code.</summary>
    [HarmonyPrefix]
    public static bool Prefix()
    {
        try
        {
            var feature = FeatureRegistry.NoGameEnd;
            if (feature.Enabled)
            {
                feature.OnBlocked();
                return false;
            }
        }
        catch (Exception e)
        {
            ErrorOnce.Log("GameManager.RpcEndGame", e);
        }

        return true;
    }
}
