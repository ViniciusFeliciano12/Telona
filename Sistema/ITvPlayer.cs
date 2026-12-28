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

    /// <summary>Atualiza o painel de ajuda.</summary>
    void RefreshStatus();

    void FocusTv();
}
