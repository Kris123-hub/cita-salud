using CitaSalud.Core;
using CitaSalud.Data;
using Xunit;

namespace CitaSalud.Tests;

/// <summary>
/// Motor de doble reserva (RF-08 / TC-04, TC-05, TC-06):
/// el profesional, la sala o el paciente ya citados no admiten segunda cita
/// en horario solapante.
/// </summary>
public class MotorDobleReservaTests : IDisposable
{
    private readonly TestInfra _infra;
    private readonly AppDbContext _db;
    private readonly CitaService _citas;
    private static readonly DateTime Dia = DateTime.Today;

    public MotorDobleReservaTests()
    {
        _infra = new TestInfra();
        _db = _infra.Contexto();
        _citas = new CitaService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _infra.Dispose();
    }

    [Fact]
    public void Asignar_SinConflicto_GuardaLaCita()
    {
        var cita = _citas.Asignar(2, new AsignarCitaDto(
            PacienteId: 1, ProfesionalId: 3, SalaId: 3, TipoCitaId: 1,
            Fecha: Dia, HoraInicioMin: 600)); // 10:00, sin citas en la semilla
        Assert.Equal(EstadoCita.Programada, cita.Estado);
        Assert.Equal(630, cita.HoraFinMin); // 30 min de duración
    }

    [Fact]
    public void Profesional_ConCitaEnElHorario_LanzaDobleReserva()
    {
        // La semilla cita a la Dra. Ana Martínez (id 1) el día actual 09:00-09:30.
        var ex = Assert.Throws<DobleReservaException>(() => _citas.Asignar(2, new AsignarCitaDto(
            PacienteId: 3, ProfesionalId: 1, SalaId: 2, TipoCitaId: 1,
            Fecha: Dia, HoraInicioMin: 555))); // 09:15 se solapa
        Assert.Equal("profesional", ex.RecursoTipo);
        Assert.Equal(1, ex.CitaConflictivaId);
    }

    [Fact]
    public void Sala_ConCitaEnElHorario_LanzaDobleReserva()
    {
        // La semilla ocupa la sala 1 (09:00-09:30) y la sala 2 (09:00-09:45).
        var ex = Assert.Throws<DobleReservaException>(() => _citas.Asignar(2, new AsignarCitaDto(
            PacienteId: 1, ProfesionalId: 3, SalaId: 1, TipoCitaId: 1,
            Fecha: Dia, HoraInicioMin: 555))); // 09:15 en la sala 1
        Assert.Equal("sala", ex.RecursoTipo);
    }

    [Fact]
    public void Paciente_ConCitaEnElHorario_LanzaDobleReserva()
    {
        // El paciente María Gómez (id 2) ya tiene cita 09:00-09:30.
        var ex = Assert.Throws<DobleReservaException>(() => _citas.Asignar(2, new AsignarCitaDto(
            PacienteId: 2, ProfesionalId: 3, SalaId: 3, TipoCitaId: 1,
            Fecha: Dia, HoraInicioMin: 540)));
        Assert.Equal("paciente", ex.RecursoTipo);
    }

    [Fact]
    public void HorarioContiguo_SinSolape_SePermite()
    {
        // La Dra. Ana Martínez termina a las 09:30; una cita a las 09:30 no se solapa
        // con ella, con la sala 3 (libre) ni con Juan Pérez (sin citas).
        var cita = _citas.Asignar(2, new AsignarCitaDto(
            PacienteId: 1, ProfesionalId: 1, SalaId: 3, TipoCitaId: 1,
            Fecha: Dia, HoraInicioMin: 570)); // 09:30
        Assert.Equal(600, cita.HoraFinMin);
    }

    [Fact]
    public void OtroDia_MismoHorario_SePermite()
    {
        var cita = _citas.Asignar(2, new AsignarCitaDto(
            PacienteId: 1, ProfesionalId: 1, SalaId: 1, TipoCitaId: 1,
            Fecha: Dia.AddDays(1), HoraInicioMin: 540));
        Assert.NotNull(cita);
    }

    [Fact]
    public void CitaCancelada_LiberaElRecurso()
    {
        // María Gómez (id 2) tiene cita 09:00-09:30. Se cancela y el profesional queda libre.
        using var db = _infra.Contexto();
        var citaId = db.Citas.First(c => c.PacienteId == 2).Id;
        db.Citas.First(c => c.Id == citaId).Estado = EstadoCita.Cancelada;
        db.SaveChanges();

        // María (id 2) es la que libera su horario al cancelar; con su cita cancelada
        // vuelve a poder ocupar a la Dra. Ana y la sala 1.
        var nueva = _citas.Asignar(2, new AsignarCitaDto(
            PacienteId: 2, ProfesionalId: 1, SalaId: 1, TipoCitaId: 1,
            Fecha: Dia, HoraInicioMin: 540));
        Assert.NotNull(nueva);
    }

    [Fact]
    public void RecursoInactivo_NoPuedeAsignarse()
    {
        using var db = _infra.Contexto();
        db.Salas.First(s => s.Id == 3).EnServicio = false;
        db.SaveChanges();
        Assert.Throws<ArgumentException>(() => _citas.Asignar(2, new AsignarCitaDto(
            PacienteId: 1, ProfesionalId: 3, SalaId: 3, TipoCitaId: 1,
            Fecha: Dia, HoraInicioMin: 600)));
    }
}
