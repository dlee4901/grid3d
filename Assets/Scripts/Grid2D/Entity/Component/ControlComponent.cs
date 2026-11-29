public class ControlComponent : IEntityComponent
{
    public int PlayerController { get; internal set; } = 0;
    public int Side { get; internal set; } = 0;
    
    public ControlComponent(int playerController, int side)
    {
        PlayerController = playerController;
        Side = side;
    }
    
    public IEntityComponent Copy() => new ControlComponent(PlayerController, Side);

    public bool IsAlly(ControlComponent controlComponent)
        => controlComponent.Side == Side;
}
