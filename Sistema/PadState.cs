namespace Telona;

/// <summary>Um instante do controle, nos índices do "standard gamepad" do navegador. Os eixos vão de -1 a 1, com Y positivo para baixo.</summary>
public readonly record struct PadState(int Pressed, double X, double Y)
{
    // Bit de cada botão no XInput -> índice no navegador. Os gatilhos (6 e 7) vêm à parte, como um curso de 0 a 255.
    private static readonly (int Bit, int Index)[] Buttons =
    [
        (0x1000, 0), (0x2000, 1), (0x4000, 2), (0x8000, 3), (0x0100, 4), (0x0200, 5), (0x0020, 8), (0x0010, 9),
        (0x0040, 10), (0x0080, 11), (0x0001, 12), (0x0002, 13), (0x0004, 14), (0x0008, 15),
    ];

    public static PadState FromXInput(int buttons, byte leftTrigger, byte rightTrigger, short x, short y)
    {
        var pressed = Buttons.Where(b => (buttons & b.Bit) != 0).Aggregate(0, (all, b) => all | 1 << b.Index);
        if (leftTrigger > 127) pressed |= 1 << 6;
        if (rightTrigger > 127) pressed |= 1 << 7;
        // Em décimos: a oscilação natural do analógico não conta como mudança.
        return new(pressed, Axis(x), Axis(-y));
    }

    private static double Axis(int value) => Math.Round(value / 32767.0, 1) + 0.0; // + 0.0 desfaz o -0

    /// <summary>Junta dois controles: valem os botões de ambos e o analógico mais inclinado.</summary>
    public PadState With(PadState other)
    {
        var useOther = Math.Max(Math.Abs(other.X), Math.Abs(other.Y)) > Math.Max(Math.Abs(X), Math.Abs(Y));
        return new(Pressed | other.Pressed, useOther ? other.X : X, useOther ? other.Y : Y);
    }

    public int[] Indexes { get { var pressed = Pressed; return [.. Enumerable.Range(0, 16).Where(i => (pressed >> i & 1) != 0)]; } }
}
