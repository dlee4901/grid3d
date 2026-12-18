using System.Collections.Generic;
using System.Reflection;

public static partial class MapConfigs
{
    public static IEnumerable<GridDefinition> All()
    {
        foreach (var field in ContentRegistry.MapConfigType.GetFields(BindingFlags.Public | BindingFlags.Static))
            if (field.GetValue(null) is GridDefinition map) yield return map;
    }
}
