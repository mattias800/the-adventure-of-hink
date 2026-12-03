using Godot;

namespace Theadventureofhink.utils;

public static class InputHints
{
    /// <summary>The keyboard key bound to an input action, as shown to the player (e.g. "C").</summary>
    public static string KeyFor(string action)
    {
        foreach (var e in InputMap.ActionGetEvents(action))
        {
            if (e is InputEventKey key)
            {
                var code = key.PhysicalKeycode != Key.None
                    ? DisplayServer.KeyboardGetKeycodeFromPhysical(key.PhysicalKeycode)
                    : key.Keycode;
                return OS.GetKeycodeString(code);
            }
        }

        return action;
    }
}
