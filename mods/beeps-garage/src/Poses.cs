using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Modding;

namespace BeepsGarage;

/// <summary>
/// The riders' poses (<c>SeatDefinition.Clip</c>): Mad Beep's still clips in two skeleton files, one a sex, linked to every person's body.
/// </summary>
static class Poses
{
    public const string SitLow = "beepsgarage sit low", SitLowTucked = "beepsgarage sit low tucked", DriveLow = "beepsgarage drive low",
        Handlebars = "beepsgarage handlebars";

    /// <summary>The game's own: on their feet, arms folded or hands at the belt.</summary>
    public const string StandFolded = "idle_stand_confident", StandGuard = "idle_stand_guard";

    public static readonly string[] Clips = [SitLow, SitLowTucked, DriveLow, Handlebars];

    const string FileId = "beepsgarage-poses", Stock = "sitting chair";

    /// <summary>
    /// The ANIMATION_FILE naming the two skeleton files, and an ANIMATION record for each pose: a copy of the game's chair's playing the
    /// pose's clip.
    /// </summary>
    public static void AddRecords(ModDataContext context)
    {
        var file = context.Add(FileId, FcsRecordType.AnimationFile, "BeepsGarage poses");
        file.Filenames["male animation"] = "beepsgarage_poses_male.skeleton";
        file.Filenames["female animation"] = "beepsgarage_poses_female.skeleton";

        var chair = context.Data.OfType(FcsRecordType.Animation).FirstOrDefault(r => r.BaseName == Stock && !r.GetBool("disabled"));
        if (chair is null)
        {
            context.Log($"The game's '{Stock}' animation is not in the data: no poses.");
            return;
        }

        foreach (var pose in Clips)
        {
            var record = context.Add(pose.Replace(' ', '-').Replace("beepsgarage-", "beepsgarage-pose-"), FcsRecordType.Animation, pose);
            foreach (var (k, v) in chair.Bools) record.Bools[k] = v;
            foreach (var (k, v) in chair.Ints) record.Ints[k] = v;
            foreach (var (k, v) in chair.Floats) record.Floats[k] = v;
            foreach (var (k, v) in chair.Strings) record.Strings[k] = v;
            record.Strings["anim name"] = pose;
        }
    }

    /// <summary>
    /// Links the poses' file to every race but the animals' (one an ANIMAL_CHARACTER names), whose skeletons are others; in the late
    /// pass, so that the races other mods add have it too.
    /// </summary>
    public static void LinkRaces(ModDataContext context)
    {
        var animals = context.Data.OfType(FcsRecordType.AnimalCharacter).Select(CharacterAppearance.AnimalRaceId).ToHashSet();
        foreach (var race in context.Data.OfType(FcsRecordType.Race).ToArray())
        {
            if (animals.Contains(race.StringId) || race.GetReferences("animation files").Any(r => r.TargetStringId == FileId)) continue;

            var edit = context.Edit(race.StringId);
            if (!edit.References.TryGetValue("animation files", out var references)) edit.References["animation files"] = references = [];
            references.Add(new FcsReference(FileId, 0, 0, 0));
        }
    }
}
