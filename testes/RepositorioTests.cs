using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Telona;

/// <summary>O que o compilador não confere: traduções completas e nomes usados dos dois lados, em C# e no inject.js.</summary>
public class RepositorioTests
{
    private static readonly string Root = typeof(RepositorioTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == "Raiz").Value!;

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root, "Resources", "Strings", file)).Root!.Elements("data")
            .ToDictionary(d => d.Attribute("name")!.Value, d => d.Element("value")!.Value);

    private static string[] Placeholders(string text) => [.. Regex.Matches(text, @"\{\d+").Select(m => m.Value).Distinct().Order()];

    [Theory]
    [InlineData("Texts.pt.resx")]
    [InlineData("Texts.es.resx")]
    public void Traducao_completa(string file)
    {
        var neutral = Texts("Texts.resx");
        var translated = Texts(file);
        Assert.Equal(neutral.Keys.Order(), translated.Keys.Order());
        Assert.All(translated, t =>
        {
            Assert.False(string.IsNullOrWhiteSpace(t.Value), t.Key);
            Assert.Equal(Placeholders(neutral[t.Key]), Placeholders(t.Value));
        });
    }

    [Fact]
    public void Textos_usados_no_XAML_existem()
    {
        var names = Texts("Texts.resx").Keys.ToHashSet();
        var used = Directory.GetFiles(Path.Combine(Root, "Views"), "*.xaml").SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\{local:Text (\w+)\}")).Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(used);
        Assert.All(used, name => Assert.Contains(name, names));
    }

    [Fact]
    public void Toda_acao_de_botao_existe_na_pagina()
    {
        var script = File.ReadAllText(Path.Combine(Root, "Web", "inject.js"));
        var block = Regex.Match(script, @"ACTIONS_BY_NAME = \{(.*?)\n  \};", RegexOptions.Singleline).Groups[1].Value;
        Assert.All(Enum.GetValues<ButtonAction>(), action =>
            Assert.Matches($@"\b{new ControllerMap(X: action).ToPage()[2]}: \{{|\b{new ControllerMap(X: action).ToPage()[2]}: key\(", block));
    }

    [Fact]
    public void Textos_pedidos_pela_pagina_sao_enviados()
    {
        var sent = Regex.Matches(File.ReadAllText(Path.Combine(Root, "Handlers", "PageTexts.cs")), @"^\s+(\w+) = Texts\.", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToHashSet();
        var script = File.ReadAllText(Path.Combine(Root, "Web", "inject.js"));
        var asked = Regex.Matches(script, @"\btr\('(\w+)'\)").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(asked);
        Assert.All(asked, name => Assert.Contains(name, sent));
    }

    [Fact]
    public void Todo_botao_citado_tem_icone()
    {
        string[] sources = [.. Directory.GetFiles(Path.Combine(Root, "Views"), "*.xaml"), .. Directory.GetFiles(Path.Combine(Root, "Resources", "Strings"), "*.resx"), Path.Combine(Root, "ViewModels", "HelpViewModel.cs")];
        var used = sources.SelectMany(f => Regex.Matches(File.ReadAllText(f), @"(?<=[>"" (][^<""]*)\[([A-Z]\w*)\]")).Select(m => m.Groups[1].Value).Where(b => b != "RelayCommand").Distinct().ToList();
        Assert.Contains("LB", used);
        Assert.All(used, b => Assert.True(File.Exists(Path.Combine(Root, "Resources", "Images", "Controle", $"btn_{b.ToLowerInvariant()}.svg")), b));
    }
}
