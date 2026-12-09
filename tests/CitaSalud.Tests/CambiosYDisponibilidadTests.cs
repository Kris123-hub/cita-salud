using CitaSalud.Core;
using CitaSalud.Data;
using Xunit;

namespace CitaSalud.Tests;

/// <summary>
/// TC-07 (consulta de libres y agenda en curso) y TC-08
/// (cambiar/cancelar cita con confirmación y trazabilidad).
/// </summary>
public class CambiosYDisponibilidadTests : IDisposable
{
    private readonly TestInfra _infra;
    private readonly AppDbContext _db;
    private readonly CitaService _citas;
    private readonly DisponibilidadService _dispo;
    private static readonly DateTime Dia = DateTime.Today;

    public CambiosYDisponibilidadTests()
    {
        _infra = new TestInfra();
        _db = _infra.Contexto();
        _citas = new CitaService(_db);
        _dispo = new DisponibilidadService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _infra.Dispose();
    }

    [Fact]
    public void Disponibilidad_ExcluyeLoOcupadoEnElHorario()
    {
        // Semilla: Dra. Ana (1) y Dr. Rojas (2) ocupados 09:00-09:30/09:45 en salas 1 y 2.
        var libres = _dispo.ProfesionalesLibres(Dia, 540, 570); // 09:00-09:30
        Assert.DoesNotContain(libres, r => r.Id == 1);
        Assert.DoesNotContain(libres, r => r.Id == 2);
        Assert.Contains(libres, r => r.Id == 3); // Dra. Peña libre

        var salas = _dispo.SalasLibres(Dia, 540, 570);
        Assert.DoesNotContain(salas, r => r.Id == 1);
        Assert.DoesNotContain(salas, r => r.Id == 2);
        Assert.Contains(salas, r => r.Id == 3);
    }

    [Fact]
    public void Disponibilidad_PermiteElMismoProfesionalEnOtroHorario()
    {
        var libres = _dispo.ProfesionalesLibres(Dia, 600, 630); // 10:00-10:30
        Assert.Contains(libres, r => r.Id == 1);
    }

    [Fact]
    public void Cancelar_LiberaElRecursoParaOtraCita()
    {
        var citaId = _db.Citas.First(c => c.ProfesionalId == 1).Id;
        _citas.Cancelar(2, citaId, confirmar: true);

        // Con la cita de María (id 2) cancelada, la Dra. Ana y la sala 1 quedan libres.
        var cita = _citas.Asignar(2, new AsignarCitaDto(
            PacienteId: 2, ProfesionalId: 1, SalaId: 1, TipoCitaId: 1,
            Fecha: Dia, HoraInicioMin: 540));
        Assert.Equal(EstadoCita.Programada, cita.Estado);
    }

    [Fact]
    public void Cancelar_SinConfirmacion_LanzaConfirma()
        => Assert.Throws<ConfirmaException>(
            () => _citas.Cancelar(2, 1, confirmar: false));

    [Fact]
    public void Cambiar_SinConfirmacion_LanzaConfirma()
        => Assert.Throws<ConfirmaException>(() =>
            _citas.Cambiar(2, 1, nuevoProfesionalId: 3, nuevaSalaId: 3,
                nuevaFecha: null, nuevaHoraInicioMin: null, confirmar: false));

    [Fact]
    public void Cambiar_AProfesionalOcupado_LanzaDobleReserva()
    {
        // La cita 1 (Dra. Ana, 09:00-09:30, sala 1) se mueve a la Dra. Peña (3),
        // pero esta ya está libre; se prueba el revés: mover la cita 2 (09:00-09:45,
        // Dr. Rojas, sala 2) al horario de la Dra. Ana.
        var ex = Assert.Throws<DobleReservaException>(() =>
            _citas.Cambiar(2, 2, nuevoProfesionalId: 1, nuevaSalaId: 3,
                nuevaFecha: null, nuevaHoraInicioMin: null, confirmar: true));
        Assert.Equal("profesional", ex.RecursoTipo);
    }

    [Fact]
    public void Cambiar_Valido_ActualizaYDejaTrazabilidad()
    {
        var cita = _citas.Cambiar(2, 1, nuevoProfesionalId: 3, nuevaSalaId: 3,
            nuevaFecha: null, nuevaHoraInicioMin: null, confirmar: true);
        Assert.Equal(3, cita.ProfesionalId);
        Assert.Equal(EstadoCita.Reasignada, cita.Estado);
        Assert.Equal(2, cita.ModificadoPor);
        Assert.NotNull(cita.ModificadoFecha);
    }

    [Fact]
    public void Agenda_MuestraSoloElDiaSolicitado()
    {
        var hoy = _citas.Agendar(Dia);
        var mañana = _citas.Agendar(Dia.AddDays(1));
        Assert.Equal(2, hoy.Count);
        Assert.Empty(mañana);
    }

    [Fact]
    public void CitasDelPaciente_MuestraLasSuyasConRecursos()
    {
        var citas = _citas.CitasDePaciente(2); // María Gómez
        var cita = Assert.Single(citas);
        Assert.Equal("Dra. Ana Martínez", cita.ProfesionalNombre);
        Assert.Equal(1, cita.SalaNumero);
    }
}
