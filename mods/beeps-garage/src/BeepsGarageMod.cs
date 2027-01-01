using Meitou.Modding;
using VehicleFramework;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

/// <summary>
/// BeepsGarage: the Rat, the Bones, the Puma and the Halo from deseven's Mad Beep, a wagon and a hover speeder, each on a few parts. The parts are items
/// (<see cref="Parts"/>), the vehicles definitions the framework simulates and draws (<see cref="Vehicles"/>). How they are had is records of
/// the data phase (<see cref="BeepsGarageData"/>), a frame set down (<see cref="FrameUse"/>), the parts fitted, and what a wreck leaves mended
/// (<see cref="Repairs"/>). Key parts in ruins, marks of stolen vehicles and bandits are systems of its own (<see cref="VehicleWorld"/>).
/// </summary>
public sealed class BeepsGarageMod : IMod, IModDataPhase
{
    public void EditData(ModDataContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        VehicleComponents.AddRecords(context, Components.All);
        Components.AddItemRecords(context);
        Poses.AddRecords(context);
    }

    public void EditLateData(ModDataContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Poses.LinkRaces(context);
        BeepsGarageData.Edit(context);
    }

    public void Initialize(ModContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var framework = context.Dependency<VehicleFrameworkMod>(VehicleFrameworkMod.Id)
            ?? throw new InvalidOperationException("VehicleFrameworkMP is not loaded.");

        ComponentDefinition[] components =
        [
            .. Components.All.Select(c => c with
            {
                Translate = context.Tr, PickerCategory = Components.PickerCategory, PickerSubCategory = context.Tr(Components.Group(c.Id)),
            }),
        ];
        foreach (var component in components) framework.AddComponent(component);
        FrameUse.Register(context);
        Repairs.Register(context);
        VehicleWorld.Register(context, framework);
        var earlier = framework.WorkshopRule;
        framework.WorkshopRule = ask => Garage.Refusal(ask, context.Tr) ?? earlier?.Invoke(ask);
        VehicleComponents.AddPickerCategories(context, components);
        foreach (var frame in Parts.Frames)
            context.AddItemPickerCategory(frame.Id, Components.PickerCategory, context.Tr(Components.Group(frame.Id)));
        foreach (var (broken, _) in Parts.Broken)
            context.AddItemPickerCategory(broken.Id, Components.PickerCategory, context.Tr("Damaged"));

        foreach (var vehicle in Vehicles.All)
            framework.AddVehicle(vehicle with
            {
                Translate = context.Tr, Picture = vehicle.Picture is { } file ? Path.Combine(context.Folder, file) : null,
            });
    }
}
