using System;
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalPalette", menuName = "Grid3D/Global Palette")]
public class GlobalPalette : ScriptableObject
{
    [Header("Core Semantic Colors")]
    [SerializeField] private Color _health = new(238f / 255f, 76f / 255f, 42f / 255f, 1f);
    [SerializeField] private Color _mana = new(24f / 255f, 106f / 255f, 214f / 255f, 1f);
    [SerializeField] private Color _selection = new(255f / 255f, 208f / 255f, 72f / 255f, 1f);

    [Header("Team Ownership Colors")]
    [SerializeField] private Color _ally = new(32f / 255f, 196f / 255f, 120f / 255f, 1f);
    [SerializeField] private Color _neutral = new(128f / 255f, 128f / 255f, 128f / 255f, 1f);

    public event Action Changed;

    public Color Health => _health;
    public Color Mana => _mana;
    public Color Selection => _selection;
    public Color Ally => _ally;
    public Color Neutral => _neutral;
    public Color Enemy => _health;

    public Color TeamColorForSide(int side, int viewerSide)
        => side == 0 ? _neutral : side == viewerSide ? _ally : _health;

    public Color TeamColorFor(Entity entity, int viewerSide)
        => entity.TryGetComponent<ControlComponent>(out var control) && control.PlayerController != 0
            ? TeamColorForSide(control.Side, viewerSide)
            : _neutral;

    private void OnValidate() => Changed?.Invoke();
}
