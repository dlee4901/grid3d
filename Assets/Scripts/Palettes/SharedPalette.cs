using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SharedPalette", menuName = "Grid3D/Shared Palette")]
public class SharedPalette : ScriptableObject
{
    [Header("Team Ownership Colors")]
    [SerializeField] private Color _ally = new(48f / 255f, 144f / 255f, 1f, 1f);
    [SerializeField] private Color _neutral = new(128f / 255f, 128f / 255f, 128f / 255f, 1f);
    [SerializeField] private Color _enemy = new(230f / 255f, 50f / 255f, 60f / 255f, 1f);

    [Header("Objective Colors")]
    [SerializeField] private Color _capture = new(56f / 255f, 224f / 255f, 152f / 255f, 1f);

    public event Action Changed;

    public Color Ally => _ally;
    public Color Neutral => _neutral;
    public Color Enemy => _enemy;
    public Color Capture => _capture;

    public Color TeamColorForSide(int side, int viewerSide)
        => side == 0 ? _neutral : side == viewerSide ? _ally : _enemy;

    public Color TeamColorFor(Entity entity, int viewerSide)
        => entity.TryGetComponent<ControlComponent>(out var control) && control.PlayerController != 0
            ? TeamColorForSide(control.Side, viewerSide)
            : _neutral;

    private void OnValidate() => Changed?.Invoke();
}
