namespace Telona;

/// <summary>O que o resto do app pode pedir à TV, sem conhecer a tela nem o WebView2.</summary>
public interface ITvPlayer
{
    /// <summary>Carrega a interface de TV, com os parâmetros mandados pelo celular, se houver.</summary>
    void GoToTv(string? query = null);

    /// <summary>Abre um link sem recarregar a página. Se ela ainda não carregou, ele espera.</summary>
    void OpenLink(string query);

    void Pause();
    void ShowToast(string text);

    /// <summary>Aplica na página o tema, o idioma e os botões do controle escolhidos.</summary>
    void ApplySettings();

    /// <summary>Com uma tela do app por cima, a página repassa as teclas em vez de usá-las.</summary>
    void SetOverlayOpen(bool open);

    /// <summary>Com o timer à espera do fim do vídeo, a página pausa ao chegar nele e avisa.</summary>
    void SetStopAtEnd(bool on);

    void FocusTv();
}
