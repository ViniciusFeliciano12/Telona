namespace Telona;

/// <summary>O que o app faz com a própria janela e o MAUI não cobre.</summary>
public interface IAppWindow
{
    /// <summary>Leva a janela ao monitor escolhido nas configurações, se ele estiver ligado.</summary>
    void GoToChosenMonitor();

    void EnterFullscreen();
    void ToggleFullscreen();
    void BringToFront();
    void Quit();
}
