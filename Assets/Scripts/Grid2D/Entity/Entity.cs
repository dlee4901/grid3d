#nullable enable
using System;
using System.Collections.Generic;

public class Entity : INameId
{
    public string Id { get; }
    public int Uid { get; internal set; }
    public int Cost { get; }
    public bool IsObstacle { get; }
    
    public GridPosition Position { get; private set; }
    public GridDirectionFacing Facing { get; private set; } = GridDirectionFacing.North;
    private Dictionary<Type, IEntityComponent> _components { get; } = new();
    
    private Entity(string id, int cost, bool isObstacle)
    {
        Id = id;
        Cost = cost;
        IsObstacle = isObstacle;
    }
    
    public static Entity Create(EntityConfig config, int playerController, int side, GridDirectionFacing facing)
    {
        var entity = new Entity(config.Id, config.Cost, config.IsObstacle)
        {
            Facing = facing
        };
        entity.AddComponent(new HealthComponent(config.Health));
        entity.AddComponent(new AbilityComponent(config.Abilities));
        entity.AddComponent(new ControlComponent(playerController, side));
        entity.AddComponent(new StatusComponent(config.Statuses));
        return entity;
    }
    
    internal Entity Copy()
    {
        var copy = new Entity(Id, Cost, IsObstacle) { Facing = Facing };
        foreach (var (type, component) in _components) copy._components[type] = component.Copy();
        return copy;
    }

    internal void AddComponent<T>(T component) where T : class, IEntityComponent
        => _components[typeof(T)] = component;
    
    public bool TryGetComponent<T>(out T component) where T : class, IEntityComponent
    {
        var success = _components.TryGetValue(typeof(T), out var value);
        component = (T)value;
        return success;
    }
    
    internal void SetPosition(GridPosition position)
    {
        Position = position;
    }

    internal void SetFacing(GridDirectionFacing facing)
    {
        Facing = facing;
    }
}
