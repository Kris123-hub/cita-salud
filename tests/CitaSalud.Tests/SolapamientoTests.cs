using CitaSalud.Core;
using Xunit;

namespace CitaSalud.Tests;

/// <summary>
/// Regla pura de solapamiento (base del motor de doble reserva, RF-08).
/// </summary>
public class SolapamientoTests
{
    private static readonly DateTime Dia = new(2026, 12, 8);

    [Theory]
    [InlineData(540, 570, 540, 570)]  // mismo horario
    [InlineData(540, 570, 555, 585)]  // entrada dentro del intervalo
    [InlineData(540, 570, 525, 555)]  // salida dentro del intervalo
    [InlineData(540, 570, 500, 600)]  // la nueva envuelve a la antigua
    [InlineData(540, 570, 570, 600)]  // tope a tope: no se solapan
    public void SeSolapan(int iniA, int finA, int iniB, int finB)
    {
        var esperado = iniA < finB && iniB < finA;
        Assert.Equal(esperado, Solapamiento.SeSolapan(Dia, iniA, finA, Dia, iniB, finB));
    }

    [Fact]
    public void DistintoDia_NuncaSeSolapan()
        => Assert.False(Solapamiento.SeSolapan(Dia, 540, 570, Dia.AddDays(1), 540, 570));

    [Fact]
    public void CitaSinSolape_ConExtension()
    {
        var cita = new Cita { Fecha = Dia, HoraInicioMin = 540, HoraFinMin = 570 };
        Assert.False(cita.SeSolapanCon(Dia, 570, 600));
        Assert.True(cita.SeSolapanCon(Dia, 560, 590));
    }
}
