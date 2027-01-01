namespace VehicleFramework.Vehicles;

/// <summary>
/// A definition fitted to components, made the same way on a server and in a joined player's game. Building one runs the code of the mods' parts and
/// slots (<see cref="ComponentDefinition.Apply"/>, <see cref="ComponentDefinition.Tune"/>, <see cref="SlotDefinition.Fit"/> and the rest), which may
/// throw for a combination its mod did not think of: that is caught here, so it stops no system.
/// </summary>
static class VehicleFits
{
    /// <summary>
    /// The components a vehicle can be fitted with, by id: the <paramref name="registered"/> ones, and the <paramref name="definitions"/>' stock and
    /// template ones, which need not be registered.
    /// </summary>
    internal static Dictionary<string, ComponentDefinition> Known(IEnumerable<VehicleDefinition> definitions, IEnumerable<ComponentDefinition>? registered)
    {
        var known = new Dictionary<string, ComponentDefinition>(StringComparer.Ordinal);
        foreach (var stock in definitions.SelectMany(d => d.Slots).Select(s => s.Stock).OfType<ComponentDefinition>()) known.TryAdd(stock.Id, stock);
        foreach (var named in definitions.SelectMany(d => d.Templates).SelectMany(t => t.Components.Values)) known.TryAdd(named.Id, named);
        foreach (var component in registered ?? []) known[component.Id] = component;
        return known;
    }

    /// <summary>
    /// <paramref name="registered"/> with the components <paramref name="named"/> (component id by slot id; null: its stock ones) among
    /// <paramref name="components"/>. An unknown id leaves its slot empty; a fit that can't be built gives the stock one. <paramref name="problem"/>
    /// says either for the log, else null.
    /// </summary>
    internal static VehicleDefinition Of(VehicleDefinition registered, IReadOnlyDictionary<string, ComponentDefinition> components,
        IReadOnlyDictionary<string, string>? named, out string? problem)
    {
        problem = null;
        if (named is null) return registered.Stocked;

        var installed = new Dictionary<string, ComponentDefinition>();
        foreach (var (slot, id) in named)
            if (components.TryGetValue(id, out var component)) installed[slot] = component;
            else problem = $"no component '{id}' is registered: its slot is left empty";

        if (Build(registered.Bare, installed, out var unbuilt) is { } built) return built;

        problem = unbuilt;
        return registered.Stocked;
    }

    /// <summary>
    /// <paramref name="bare"/> with <paramref name="installed"/> (<see cref="VehicleDefinition.WithInstalled"/>); null with
    /// <paramref name="problem"/> when that throws or can't be built (<see cref="VehicleDefinition.FitProblem"/>).
    /// </summary>
    internal static VehicleDefinition? Build(VehicleDefinition bare, IReadOnlyDictionary<string, ComponentDefinition> installed, out string? problem)
    {
        try
        {
            var built = bare.WithInstalled(installed);
            problem = built.FitProblem();
            return problem is null ? built : null;
        }
        catch (Exception e)
        {
            problem = $"{e.GetType().Name}: {e.Message}";
            return null;
        }
    }
}
