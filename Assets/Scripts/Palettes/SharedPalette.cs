using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SharedPalette", menuName = "Grid3D/Shared Palette")]
public class SharedPalette : ScriptableObject
{
    [Header("Team Ownership Colors")]
    [SerializeField] private Color32 _ally = new(48, 144, 255, 255);
    [SerializeField] private Color32 _neutral = new(176, 96, 255, 255);
    [SerializeField] private Color32 _enemy = new(230, 50, 60, 255);

    [Header("Objective Colors")]
    [SerializeField] private Color32 _capture = new(56, 224, 152, 255);

    public event Action Changed;

    public Color32 Ally => _ally;
    public Color32 Neutral => _neutral;
    public Color32 Enemy => _enemy;
    public Color32 Capture => _capture;

    public Color32 TeamColorForSide(int side, int viewerSide)
        => side == 0 ? _neutral : side == viewerSide ? _ally : _enemy;

    public Color32 TeamColorFor(Entity entity, int viewerSide)
        => entity.TryGetComponent<ControlComponent>(out var control) && control.PlayerController != 0
            ? TeamColorForSide(control.Side, viewerSide)
            : _neutral;

    private void OnValidate() => Changed?.Invoke();
}
