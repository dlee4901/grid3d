using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class EntityCastVfxPlayer
{
    private readonly GridManager _gridManager;
    private readonly GridRenderer _gridRenderer;
    private readonly Transform _vfxParent;
    private readonly List<GameObject> _activeVfx = new();

    public int AimUid { get; private set; } = -1;
    public Quaternion AimRotation { get; private set; }

    public EntityCastVfxPlayer(GridManager gridManager, GridRenderer gridRenderer, Transform vfxParent)
    {
        _gridManager = gridManager;
        _gridRenderer = gridRenderer;
        _vfxParent = vfxParent;
    }

    public void PlayCast(Command command, Action<int, AbilityVisuals, Quaternion?> onCasterCast)
    {
        if (command is not AbilityCommand cast) return;
        if (!IdRegistry<AbilityVisuals>.TryGet(cast.AbilityId, out var visuals)) return;
        var caster = ResolveCaster(cast);
        if (caster != null)
        {
            Quaternion? aimRotation = null;
            if (TryAimFromSource(cast, out var resolved)) aimRotation = resolved;
            onCasterCast?.Invoke(caster.Uid, visuals, aimRotation);
        }
        SpawnAbilityVfx(cast, caster, visuals);
    }

    public void UpdateAim(Func<int, EntityModel.Pose> previewPoseOf)
    {
        AimUid = -1;
        if (_gridManager.PreviewCommand is not AbilityCommand cast) return;
        if (!TryAim(cast, out var caster, out var rotation)) return;
        if (previewPoseOf(caster.Uid) != EntityModel.Pose.Casting) return;
        AimUid = caster.Uid;
        AimRotation = rotation;
    }

    public void ClearActiveVfx()
    {
        for (var i = 0; i < _activeVfx.Count; i++)
        {
            if (_activeVfx[i] != null) UnityEngine.Object.Destroy(_activeVfx[i]);
        }
        _activeVfx.Clear();
    }

    private Entity ResolveCaster(AbilityCommand cast)
    {
        var direct = _gridManager.GridState.GetEntity(cast.SourcePosition);
        if (direct != null) return direct;
        var moves = _gridManager.GridState.Moves;
        for (var i = 0; i < moves.Count; i++)
        {
            var move = moves[i];
            if (move.Forced || move.From.Dim1 != cast.SourcePosition) continue;
            var moved = _gridManager.GridState.GetEntityByUid(move.Uid);
            if (moved != null) return moved;
        }
        return null;
    }

    private void SpawnAbilityVfx(AbilityCommand cast, Entity caster, AbilityVisuals visuals)
    {
        if (visuals.Vfx == null) return;
        var state = _gridManager.GridState;
        var sourceCell = new GridPosition(state, cast.SourcePosition);
        var sourceWorld = _gridRenderer.CellCenter(sourceCell);
        var targetWorld = sourceWorld;
        if (cast.TargetPositions.Length > 0)
        {
            var targetCell = new GridPosition(state, cast.TargetPositions[0]);
            targetWorld = _gridRenderer.CellCenter(targetCell);
        }
        var offset = targetWorld - sourceWorld;
        offset.y = 0f;
        Quaternion rotation;
        if (offset != Vector3.zero) rotation = Quaternion.LookRotation(offset);
        else if (caster != null) rotation = EntityRenderer.RotationOf(caster.Facing);
        else rotation = Quaternion.identity;

        rotation *= Quaternion.Euler(0f, 180f, 0f);
        var spawnPosition = visuals.VfxAnchor == VfxAnchor.Target ? targetWorld : sourceWorld;
        var instance = UnityEngine.Object.Instantiate(visuals.Vfx, spawnPosition, rotation, _vfxParent);
        PruneDestroyedVfx();
        _activeVfx.Add(instance);
    }

    private void PruneDestroyedVfx()
    {
        for (var i = _activeVfx.Count - 1; i >= 0; i--)
        {
            if (_activeVfx[i] == null) _activeVfx.RemoveAt(i);
        }
    }

    private bool TryAimFromSource(AbilityCommand cast, out Quaternion rotation)
    {
        rotation = Quaternion.identity;
        if (cast.TargetPositions.Length == 0) return false;
        var source = new GridPosition(_gridManager.GridState, cast.SourcePosition);
        var target = new GridPosition(_gridManager.GridState, cast.TargetPositions[0]);
        var offset = _gridRenderer.CellCenter(target) - _gridRenderer.CellCenter(source);
        offset.y = 0f;
        if (offset == Vector3.zero) return false;
        rotation = Quaternion.LookRotation(offset);
        return true;
    }

    private bool TryAim(AbilityCommand cast, out Entity caster, out Quaternion rotation)
    {
        rotation = Quaternion.identity;
        caster = _gridManager.GridState.GetEntity(cast.SourcePosition);
        if (caster == null || cast.TargetPositions.Length == 0) return false;
        var target = new GridPosition(_gridManager.GridState, cast.TargetPositions[0]);
        var offset = _gridRenderer.CellCenter(target) - _gridRenderer.CellCenter(caster.Position);
        offset.y = 0f;
        if (offset == Vector3.zero) return false;
        rotation = Quaternion.LookRotation(offset);
        return true;
    }
}
