using System.Text.RegularExpressions;

namespace Telona;

/// <summary>Um texto curto em que os botões do controle, escritos como [A] ou [LB], aparecem como ícones.</summary>
public sealed partial class KeyText : ContentView
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(nameof(Text), typeof(string), typeof(KeyText), "",
        propertyChanged: (view, _, _) => ((KeyText)view).Build());
    public static readonly BindableProperty LabelStyleProperty = BindableProperty.Create(nameof(LabelStyle), typeof(Style), typeof(KeyText),
        propertyChanged: (view, _, _) => ((KeyText)view).Build());
    public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(nameof(IconSize), typeof(double), typeof(KeyText), 20.0,
        propertyChanged: (view, _, _) => ((KeyText)view).Build());

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public Style? LabelStyle { get => (Style?)GetValue(LabelStyleProperty); set => SetValue(LabelStyleProperty, value); }

    /// <summary>A altura dos ícones; os botões de cima são mais largos.</summary>
    public double IconSize { get => (double)GetValue(IconSizeProperty); set => SetValue(IconSizeProperty, value); }

    private void Build()
    {
        var parts = Icon().Split(Text ?? "");
        if (parts.Length == 1) { Content = Label(parts[0]); return; } // sozinho, o texto pode quebrar em mais de uma linha

        var line = new HorizontalStackLayout();
        for (var i = 0; i < parts.Length; i++)
        {
            if (i % 2 == 1) line.Add(Image(parts[i]));
            else if (parts[i].Length > 0)
            {
                // O WinUI ignora o espaço nas pontas de um texto; a margem faz o papel dele.
                var label = Label(parts[i].Trim());
                label.Margin = new Thickness(parts[i].StartsWith(' ') ? 5 : 0, 0, parts[i].EndsWith(' ') && label.Text.Length > 0 ? 5 : 0, 0);
                line.Add(label);
            }
        }
        Content = line;
    }

    private Label Label(string text) => new() { Text = text, Style = LabelStyle, VerticalOptions = LayoutOptions.Center };

    private Image Image(string button)
    {
        var image = new Image { Source = $"btn_{button.ToLowerInvariant()}.png", HeightRequest = IconSize, Aspect = Aspect.AspectFit, VerticalOptions = LayoutOptions.Center };
        SemanticProperties.SetDescription(image, button);
        return image;
    }

    [GeneratedRegex(@"\[(\w+)\]")]
    private static partial Regex Icon();
}
