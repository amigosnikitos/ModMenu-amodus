using UnityEngine;

namespace Amodus;

/// <summary>
/// A short message for the player ("Kicked Bob", "Host only"). The footer of the menu shows it for a few seconds.
/// Code that has no room for a message in its own row uses this.
/// </summary>
internal static class Notice
{
    private const float Seconds = 3.5f;

    private static string _text = string.Empty;
    private static float _until;

    public static void Say(string text)
    {
        _text = text ?? string.Empty;
        _until = Time.unscaledTime + Seconds;
    }

    /// <summary>Takes the message away (the menu does it when it starts waiting for a key, so an old message does not come back).</summary>
    public static void Clear()
    {
        _until = 0f;
    }

    /// <summary>The message that is on now, or null when there is none.</summary>
    public static string Current => Time.unscaledTime < _until && _text.Length > 0 ? _text : null;
}
