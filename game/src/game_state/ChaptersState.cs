using System.Collections.Generic;

namespace Theadventureofhink.game_state;

/// <summary>
/// Story progress through the chapters (see game/design/game.md): which chapters are done and which
/// story moments have been seen. Ids are strings, such as "old_fort" or "interlude", so new chapters
/// need no new fields and old saves stay valid.
/// </summary>
public class ChaptersState
{
    public List<string> Completed = new();

    /// <summary>Story moments seen once, such as "old_fort:intro".</summary>
    public List<string> Seen = new();

    public bool IsCompleted(string id) => Completed.Contains(id);

    public void Complete(string id)
    {
        if (!Completed.Contains(id))
        {
            Completed.Add(id);
        }
    }

    /// <summary>True the first time it's called for this id, then false.</summary>
    public bool SeeOnce(string id)
    {
        if (Seen.Contains(id))
        {
            return false;
        }

        Seen.Add(id);
        return true;
    }
}
