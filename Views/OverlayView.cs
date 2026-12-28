namespace Telona;

/// <summary>
/// Base das telas por cima da TV. São desenhadas para 1280 × 720 e aumentam ou diminuem com a janela,
/// para continuarem legíveis de longe numa tela grande.
/// </summary>
public class OverlayView : Grid
{
    private const double DesignWidth = 1280, DesignHeight = 720;

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0 || height <= 0) return;
        foreach (var child in Children.OfType<View>()) child.Scale = Math.Min(width / DesignWidth, height / DesignHeight);
    }
}
