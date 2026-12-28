namespace Telona;

/// <summary>O que o app faz com a própria janela e o MAUI não cobre.</summary>
public interface IAppWindow
{
    void EnterFullscreen();
    void ToggleFullscreen();
    void BringToFront();
    void Quit();
}
