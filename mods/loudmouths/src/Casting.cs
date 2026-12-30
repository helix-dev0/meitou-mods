using Meitou.Data.Characters;
using Meitou.Simulation;

namespace Loudmouths;

/// <summary>
/// Who speaks with which voice. It follows from the character's id alone, so every player hears the same voice from the same character.
/// </summary>
public static class Casting
{
    static readonly string[] Men = ["bandit", "swamper", "paladin"], Women = ["wom1", "wom3", "wom5"], ShekMen = ["shm1", "shm2"], Fogmen = ["fogq", "fogv"];

    /// <summary>
    /// The voices of a race and sex; none for those without recordings yet.
    /// </summary>
    public static string[] Voices(string race, bool female) => race switch
    {
        "Greenlander" or "Scorchlander" => female ? Women : Men,
        "Shek" => female ? [] : ShekMen,
        _ when race.StartsWith("Deadhive", StringComparison.Ordinal) => Fogmen,
        _ => [],
    };

    public static string[] Voices(CharacterAppearance look) => Voices(look.Race.Name, look.Female);

    /// <summary>
    /// The clip a character says for a bubble that can be any of <paramref name="lines"/>: in their own voice, else (not recorded in it) in the
    /// next of their kind; null when nobody recorded it.
    /// </summary>
    public static Clip? Pick(string[] voices, CharacterId who, IEnumerable<Line> lines, string bubble)
    {
        uint own = Mix(who);
        Line[] all = [.. lines];
        for (int i = 0; i < voices.Length; i++)
            foreach (var line in all)
                if (VoicePack.Nearest(line, voices[(int)((own + i) % voices.Length)], bubble) is { } clip) return clip;
        return null;
    }

    /// <summary>
    /// The character's own pitch: up to a semitone up or down.
    /// </summary>
    public static float Pitch(CharacterId who) => MathF.Pow(2, ((Mix(who) >> 8) % 201 / 100f - 1) / 12);

    static uint Mix(CharacterId who)
    {
        uint h = (uint)who.Slot * 2654435761u ^ (uint)who.Generation * 2246822519u;
        h = (h ^ h >> 15) * 3266489917u;
        return h ^ h >> 13;
    }
}
