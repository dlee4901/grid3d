using System;
using System.Collections.Generic;
using System.Reflection;

public static class ContentRegistry
{
    public static bool UseNewConfigs = true;

    public static Type UnitConfigType => UseNewConfigs ? typeof(NewUnitConfigs) : typeof(UnitConfigs);
    public static Type AbilityConfigType => UseNewConfigs ? typeof(NewAbilityConfigs) : typeof(AbilityConfigs);
    public static Type StatusConfigType => UseNewConfigs ? typeof(NewStatusConfigs) : typeof(StatusConfigs);
    public static Type TerrainConfigType => UseNewConfigs ? typeof(NewTerrainConfigs) : typeof(TerrainConfigs);
    public static Type MapConfigType => UseNewConfigs ? typeof(NewMapConfigs) : typeof(MapConfigs);

    public static void RegisterAll()
    {
        var effectIds = new HashSet<string>();
        RegisterStaticFields<EntityConfig>(UnitConfigType, effectIds);
        RegisterStaticFields<AbilityConfig>(AbilityConfigType, effectIds);
        RegisterStaticFields<StatusConfig>(StatusConfigType, effectIds);
        RegisterStaticFields<TerrainConfig>(TerrainConfigType, effectIds);
        RegisterMaps();
    }

    private static void RegisterStaticFields<T>(Type container, HashSet<string> effectIds) where T : INameId
    {
        foreach (var field in container.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!typeof(T).IsAssignableFrom(field.FieldType) || field.GetValue(null) is not T config) continue;
            if (config is IDisplayNamed named && string.IsNullOrWhiteSpace(named.DisplayName))
                GridLog.Error($"{typeof(T).Name} '{config.Id}' is missing a DisplayName");
            if (config is EffectConfig && !effectIds.Add(config.Id))
                GridLog.Error($"Effect id '{config.Id}' is used by more than one ability, status or terrain");
            IdRegistry<T>.Register(config);
            if (config is EffectConfig effectConfig)
                foreach (var issue in Descriptions.Validate(effectConfig)) GridLog.Error(issue);
        }
    }

    private static void RegisterMaps()
    {
        foreach (var map in MapConfigs.All())
        {
            if (string.IsNullOrWhiteSpace(map.DisplayName))
                GridLog.Error($"GridDefinition '{map.Id}' is missing a DisplayName");
            map.Init();
            IdRegistry<GridDefinition>.Register(map);
        }
    }
}
