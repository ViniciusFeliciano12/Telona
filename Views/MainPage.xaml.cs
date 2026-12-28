namespace Telona;

/// <summary>Página única do app: a TV e, por cima dela, a tela de abertura.</summary>
public partial class MainPage : ContentPage
{
    public MainPage(MainViewModel model)
    {
        InitializeComponent();
        BindingContext = model;
    }
}
