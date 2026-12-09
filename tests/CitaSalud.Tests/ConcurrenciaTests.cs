using System.Collections.Concurrent;
using CitaSalud.Core;
using CitaSalud.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CitaSalud.Tests;

/// <summary>
/// TC-05 (RNF-08): dos recepcionistas asignan el mismo recurso a la vez.
/// Solo una cita se guarda; la otra recibe el aviso de doble reserva.
/// </summary>
public class ConcurrenciaTests : IDisposable
{
    private readonly TestInfraConcurrencia _infra;
    private static readonly DateTime Dia = DateTime.Today;

    public ConcurrenciaTests() => _infra = new TestInfraConcurrencia();

    public void Dispose() => _infra.Dispose();

    [Fact]
    public void DosAsignacionesSimultaneas_SoloUnaSeGuarda()
    {
        var resultados = new ConcurrentBag<Resultado>();
        Parallel.For(0, 2, i =>
        {
            using var conexion = new SqliteConnection(_infra.CadenaConexion);
            conexion.Open();
            using var db = new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conexion).Options);
            var citas = new CitaService(db);
            // Ambos reciben el mismo profesional (id 3), la misma sala (id 3),
            // la misma fecha y la misma hora.
            var resultado = TryAsignar(citas, PacienteId: 1, ProfesionalId: 3, SalaId: 3,
                TipoCitaId: 1, HoraInicioMin: 660);
            resultados.Add(new Resultado(i, resultado.Exito, resultado.DobleReserva));
        });

        var ganadora = resultados.Count(r => r.Exito);
        var perdedora = resultados.Count(r => r.DobleReserva);
        Assert.Equal(1, ganadora);
        Assert.Equal(1, perdedora);

        using var dbFinal = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(new SqliteConnection(_infra.CadenaConexion)).Options);
        dbFinal.Database.OpenConnection();
        Assert.Equal(1, dbFinal.Citas.Count(c => c.ProfesionalId == 3 && c.Fecha == Dia));
    }

    private static (bool Exito, bool DobleReserva) TryAsignar(CitaService citas, int PacienteId,
        int ProfesionalId, int SalaId, int TipoCitaId, int HoraInicioMin)
    {
        try
        {
            citas.Asignar(2, new AsignarCitaDto(PacienteId, ProfesionalId, SalaId, TipoCitaId, Dia, HoraInicioMin));
            return (true, false);
        }
        catch (DobleReservaException)
        {
            return (false, true);
        }
    }

    private readonly record struct Resultado(int _, bool Exito = false, bool DobleReserva = false);
}
