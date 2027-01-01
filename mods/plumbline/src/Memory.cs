using System.Diagnostics;
using System.Numerics;
using Meitou.Game;
using Meitou.Game.Building;
using Meitou.Game.Host;
using Meitou.Simulation.Construction;

namespace Plumbline;

/// <summary>
/// What is remembered about built pieces, by site id: what the player raised each by, and the pose a move just sent for one. Site ids die with
/// their world, so another world forgets all of it.
/// </summary>
static class Memory
{
    /// <summary>A sent pose stands in this long at most (seconds): a move the server refuses or adjusts is never shown as sent.</summary>
    const double Wait = 1.5;

    /// <summary>
    /// What the player raised each built piece by, at every place this world left it, so an undo finds it again. A piece or a place not in here
    /// counts as not raised: what stands higher may be the game's old lean and nudge as well as the player's hand, so it comes down.
    /// </summary>
    static readonly Dictionary<string, List<(Vector3 At, float Raised)>> s_raised = new(StringComparer.Ordinal);

    readonly record struct Sent(Vector3 Position, Quaternion Rotation, int Floor, string? Parent, bool Outside, long At, bool Overtook);

    static readonly Dictionary<string, Sent> s_sent = new(StringComparer.Ordinal);

    static (ClientSession?, long) s_world;

    /// <summary>A joined or left server is another session; a save loaded in place keeps the session and moves its epoch.</summary>
    public static void Watch(PlayerInterface player)
    {
        var world = (player.Session, player.Session.Epoch);
        if (world == s_world) return;

        s_world = world;
        s_raised.Clear();
        s_sent.Clear();
    }

    public static float Raised(string site, Vector3 at)
    {
        if (!s_raised.TryGetValue(site, out var places)) return 0;

        for (int i = places.Count - 1; i >= 0; i--)
        {
            if (Vector3.DistanceSquared(places[i].At, at) < 0.25f) return places[i].Raised;
        }
        return 0;
    }

    public static void Keep(string site, Vector3 at, float raised)
    {
        if (!s_raised.TryGetValue(site, out var places)) s_raised[site] = places = [];
        places.Add((at, raised));
    }

    /// <summary>A move was sent: by the gizmo, or by undo or redo of one.</summary>
    public static void Moved(object? edit, bool undo)
    {
        if (edit is not BuildMode.SiteMoveEdit m) return;

        bool overtook = s_sent.ContainsKey(m.SiteId);
        long now = Stopwatch.GetTimestamp();
        s_sent[m.SiteId] = undo
            ? new(m.BeforePos, m.BeforeRot, m.BeforeFloor, m.BeforeParent, m.BeforeOutside, now, overtook)
            : new(m.AfterPos, m.AfterRot, m.AfterFloor, m.AfterParent, m.AfterOutside, now, overtook);
    }

    /// <summary>
    /// The site as the last move sent it, while the snapshot still shows it as before that move. A move that overtook another is held for the
    /// whole wait: a snapshot that looks like it may be the one before both.
    /// </summary>
    public static BuildingSnapshot AsSent(BuildingSnapshot site)
    {
        if (!s_sent.TryGetValue(site.Id, out var sent)) return site;

        bool shown = !sent.Overtook && Vector3.DistanceSquared(site.Position, sent.Position) < 0.05f
            && MathF.Abs(Quaternion.Dot(site.Rotation, sent.Rotation)) > 0.9999f && site.Parent == sent.Parent && site.Floor == sent.Floor;
        if (shown || Stopwatch.GetElapsedTime(sent.At).TotalSeconds >= Wait)
        {
            s_sent.Remove(site.Id);
            return site;
        }
        return site with
        {
            Position = sent.Position, Rotation = sent.Rotation, Floor = sent.Floor, Parent = sent.Parent, Outside = sent.Outside,
        };
    }

    /// <summary>Whether a move of the site is still unseen: asked before the site is looked up.</summary>
    public static bool Waiting(string site) => s_sent.ContainsKey(site);
}
