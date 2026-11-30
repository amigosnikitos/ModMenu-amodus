using System;
using Amodus.Features;
using HarmonyLib;

namespace Amodus.Patches;

/// <summary>
/// GameStartManager is the lobby screen (the Start button, the countdown, the number of players). Its Update runs every frame.
/// Force start takes the screen from here, and keeps the number of players the screen asks for at one while the start is under way.
/// </summary>
[HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
internal static class GameStartManagerPatches
{
    [HarmonyPrefix]
    public static void Prefix(GameStartManager __instance)
    {
        try
        {
            FeatureRegistry.ForceStart.OnStartManagerUpdate(__instance);
        }
        catch (Exception e)
        {
            ErrorOnce.Log("GameStartManager.Update", e);
        }
    }
}
