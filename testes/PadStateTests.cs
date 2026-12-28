namespace Telona;

public class PadStateTests
{
    [Theory]
    [InlineData(0x1000, 0)]
    [InlineData(0x2000, 1)]
    [InlineData(0x0100, 4)]
    [InlineData(0x0020, 8)]
    [InlineData(0x0010, 9)]
    [InlineData(0x0001, 12)]
    [InlineData(0x0008, 15)]
    public void Botao_vai_para_o_indice_do_navegador(int bit, int index) =>
        Assert.Equal([index], PadState.FromXInput(bit, 0, 0, 0, 0).Indexes);

    [Fact]
    public void Gatilhos_contam_a_partir_da_metade() =>
        Assert.Equal([7], PadState.FromXInput(0, 127, 128, 0, 0).Indexes);

    [Fact]
    public void Analogico_para_cima_e_Y_negativo()
    {
        var pad = PadState.FromXInput(0, 0, 0, short.MinValue, short.MaxValue);
        Assert.Equal((-1.0, -1.0), (pad.X, pad.Y));
    }

    [Fact]
    public void Oscilacao_do_analogico_parado_nao_e_mudanca() =>
        Assert.Equal(default, PadState.FromXInput(0, 0, 0, 900, -1200));

    [Fact]
    public void Dois_controles_somam()
    {
        var both = PadState.FromXInput(0x1000, 0, 0, 0, 0).With(PadState.FromXInput(0x2000, 0, 0, 32767, 0));
        Assert.Equal([0, 1], both.Indexes);
        Assert.Equal(1.0, both.X);
    }
}
