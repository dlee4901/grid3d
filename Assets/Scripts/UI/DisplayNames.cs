public static class DisplayNames
{
    public static string Of(IDisplayNamed item)
    {
        if (item == null) return "";
        return item.DisplayName ?? item.Id;
    }

    public static string Of(Entity entity)
    {
        if (entity == null) return "";
        if (IdRegistry<EntityConfig>.TryGet(entity.Id, out var config)) return Of(config);
        return entity.Id;
    }
}
