using CommunityToolkit.Mvvm.ComponentModel;

namespace Telona;

/// <summary>Um texto de Resources\Strings no XAML, que acompanha a troca de idioma: Text="{local:Text Common_Close}".</summary>
[ContentProperty(nameof(Name))]
[AcceptEmptyServiceProvider]
public sealed class TextExtension : IMarkupExtension<BindingBase>
{
    public string Name { get; set; } = "";

    public BindingBase ProvideValue(IServiceProvider serviceProvider) =>
        BindingBase.Create(static (LocalizedText t) => t.Value, BindingMode.OneWay, source: new LocalizedText(Name));

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}

/// <summary>Vive enquanto o app estiver aberto, como as telas.</summary>
internal sealed class LocalizedText : ObservableObject
{
    private readonly string _name;

    public LocalizedText(string name)
    {
        _name = name;
        _ = Value; // um nome errado falha já ao criar a tela
        AppSettings.Changed += () => OnPropertyChanged(nameof(Value));
    }

    public string Value => Texts.ResourceManager.GetString(_name, Texts.Culture)
        ?? throw new ArgumentException($"Não há o texto \"{_name}\" em Texts.resx.");
}
