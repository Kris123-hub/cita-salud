using CitaSalud.Core;
using Microsoft.EntityFrameworkCore;

namespace CitaSalud.Data;

public record AsignarCitaDto(
    int PacienteId, int ProfesionalId, int SalaId, int TipoCitaId,
    DateTime Fecha, int HoraInicioMin);

/// <summary>
/// Motor de doble reserva. Garantiza que una cita no se solape con otra
/// del mismo profesional, de la misma sala o del mismo paciente (RF-08).
/// La validación corre dentro de una transacción; la base de datos
/// garantiza la integridad bajo concurrencia (RNF-08).
/// </summary>
public class CitaService
{
    private readonly AppDbContext _db;

    public CitaService(AppDbContext db) => _db = db;

    public Cita Asignar(int usuarioId, AsignarCitaDto dto)
    {
        if (dto.HoraInicioMin < 0 || dto.HoraInicioMin > 23 * 60)
        {
            throw new ArgumentException("La hora de inicio debe estar dentro del día.");
        }

        var profesional = _db.Profesionales
            .FirstOrDefault(p => p.Id == dto.ProfesionalId && p.Activo)
            ?? throw new ArgumentException("El profesional no existe o está inactivo.");
        var sala = _db.Salas
            .FirstOrDefault(s => s.Id == dto.SalaId && s.EnServicio)
            ?? throw new ArgumentException("La sala no existe o está fuera de servicio.");
        var tipo = _db.TipoCitas
            .FirstOrDefault(t => t.Id == dto.TipoCitaId && t.Activo)
            ?? throw new ArgumentException("El tipo de cita no existe o está inactivo.");
        var paciente = _db.Pacientes.FirstOrDefault(p => p.Id == dto.PacienteId)
            ?? throw new ArgumentException("El paciente no existe.");

        var inicio = dto.HoraInicioMin;
        var fin = inicio + tipo.DuracionMinutos;

        using var transaccion = _db.Database.IsSqlServer()
            ? _db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable)
            : _db.Database.BeginTransaction();
        bool commitido = false;
        try
        {
            VerificarSolapamiento("profesional", profesional.Nombre, profesional.Id, "ProfesionalId",
                dto.Fecha, inicio, fin);
            VerificarSolapamiento("sala", $"Sala {sala.Numero}", sala.Id, "SalaId",
                dto.Fecha, inicio, fin);
            VerificarSolapamiento("paciente", paciente.Nombre, paciente.Id, "PacienteId",
                dto.Fecha, inicio, fin);

            var cita = new Cita
            {
                PacienteId = dto.PacienteId,
                ProfesionalId = dto.ProfesionalId,
                SalaId = dto.SalaId,
                TipoCitaId = dto.TipoCitaId,
                Fecha = dto.Fecha.Date,
                HoraInicioMin = inicio,
                HoraFinMin = fin,
                Estado = EstadoCita.Programada,
                CreadoPor = usuarioId,
                CreadoFecha = DateTime.Now,
            };
            _db.Citas.Add(cita);
            _db.SaveChanges();
            transaccion.Commit();
            commitido = true;
            return cita;
        }
        catch (Exception ex) when (ex is DbUpdateException
            or Microsoft.Data.Sqlite.SqliteException)
        {
            // Dos recepcionistas guardaron a la vez: la restricción de la
            // base de datos (o el bloqueo de escritura) dejó una sola cita.
            // Se traduce al aviso de doble reserva.
            throw new DobleReservaException(
                "recurso",
                $"profesional {profesional.Nombre} / sala {sala.Numero}",
                CitaConflictivaDeConcurrencia(dto.ProfesionalId, dto.SalaId, dto.PacienteId, dto.Fecha, inicio, fin));
        }
        finally
        {
            if (!commitido && transaccion != null)
            {
                transaccion.Rollback();
            }
        }
    }

    public Cita Cambiar(int usuarioId, int citaId,
        int? nuevoProfesionalId, int? nuevaSalaId, DateTime? nuevaFecha, int? nuevaHoraInicioMin,
        bool confirmar)
    {
        if (!confirmar)
        {
            throw new ConfirmaException();
        }

        var cita = _db.Citas.FirstOrDefault(c => c.Id == citaId)
                   ?? throw new ArgumentException("La cita no existe.");
        if (cita.Estado == EstadoCita.Cancelada)
        {
            throw new InvalidOperationException("La cita ya está cancelada.");
        }

        var profesionalId = nuevoProfesionalId ?? cita.ProfesionalId;
        var salaId = nuevaSalaId ?? cita.SalaId;
        var fecha = (nuevaFecha ?? cita.Fecha).Date;
        var inicio = nuevaHoraInicioMin ?? cita.HoraInicioMin;
        var duracion = _db.TipoCitas.First(t => t.Id == cita.TipoCitaId).DuracionMinutos;
        var fin = inicio + duracion;

        if (nuevoProfesionalId is not null)
        {
            var p = _db.Profesionales.FirstOrDefault(x => x.Id == profesionalId && x.Activo)
                    ?? throw new ArgumentException("El profesional no existe o está inactivo.");
            VerificarSolapamiento("profesional", p.Nombre, p.Id, "ProfesionalId",
                fecha, inicio, fin, excluirCitaId: citaId);
            cita.ProfesionalId = p.Id;
        }

        if (nuevaSalaId is not null)
        {
            var s = _db.Salas.FirstOrDefault(x => x.Id == salaId && x.EnServicio)
                    ?? throw new ArgumentException("La sala no existe o está fuera de servicio.");
            VerificarSolapamiento("sala", $"Sala {s.Numero}", s.Id, "SalaId",
                fecha, inicio, fin, excluirCitaId: citaId);
            cita.SalaId = s.Id;
        }

        VerificarSolapamiento("paciente", "paciente de la cita", cita.PacienteId, "PacienteId",
            fecha, inicio, fin, excluirCitaId: citaId);

        cita.Fecha = fecha;
        cita.HoraInicioMin = inicio;
        cita.HoraFinMin = fin;
        cita.Estado = EstadoCita.Reasignada;
        cita.ModificadoPor = usuarioId;
        cita.ModificadoFecha = DateTime.Now;
        _db.SaveChanges();
        return cita;
    }

    public Cita Cancelar(int usuarioId, int citaId, bool confirmar)
    {
        if (!confirmar)
        {
            throw new ConfirmaException();
        }

        var cita = _db.Citas.FirstOrDefault(c => c.Id == citaId)
                   ?? throw new ArgumentException("La cita no existe.");
        if (cita.Estado == EstadoCita.Cancelada)
        {
            throw new InvalidOperationException("La cita ya está cancelada.");
        }

        cita.Estado = EstadoCita.Cancelada;
        cita.ModificadoPor = usuarioId;
        cita.ModificadoFecha = DateTime.Now;
        _db.SaveChanges();
        return cita;
    }

    /// <summary>
    /// Panel de agenda en curso (RF-10): citas de un día con sus recursos.
    /// </summary>
    public List<CitaConRecursos> Agendar(DateTime? fecha)
    {
        return _db.Citas.AsNoTracking()
            .Where(c => fecha == null || c.Fecha == fecha)
            .OrderBy(c => c.HoraInicioMin)
            .Select(c => new CitaConRecursos(
                c.Id, c.PacienteId, c.Paciente!.Nombre,
                c.ProfesionalId, c.Profesional!.Nombre, c.Profesional.Especialidad,
                c.SalaId, c.Sala!.Numero,
                c.TipoCitaId, c.TipoCita!.Nombre,
                c.Fecha, c.HoraInicioMin, c.HoraFinMin, c.Estado,
                c.ModificadoPor, c.ModificadoFecha)).ToList();
    }

    public List<CitaConRecursos> CitasDePaciente(int pacienteId)
        => _db.Citas.AsNoTracking()
            .Where(c => c.PacienteId == pacienteId)
            .OrderBy(c => c.Fecha)
            .ThenBy(c => c.HoraInicioMin)
            .Select(c => new CitaConRecursos(
                c.Id, c.PacienteId, c.Paciente!.Nombre,
                c.ProfesionalId, c.Profesional!.Nombre, c.Profesional.Especialidad,
                c.SalaId, c.Sala!.Numero,
                c.TipoCitaId, c.TipoCita!.Nombre,
                c.Fecha, c.HoraInicioMin, c.HoraFinMin, c.Estado,
                c.ModificadoPor, c.ModificadoFecha)).ToList();

    private void VerificarSolapamiento(
        string recursoTipo, string recursoNombre, int recursoId,
        string propiedad, DateTime fecha, int inicio, int fin, int? excluirCitaId = null)
    {
        var baseQ = _db.Citas.AsNoTracking()
            .Where(c => c.Estado != EstadoCita.Cancelada);

        Cita? conflicto = recursoId switch
        {
             var id when propiedad == "ProfesionalId"
                => baseQ.FirstOrDefault(c => c.ProfesionalId == id
                    && c.Fecha == fecha && c.HoraInicioMin < fin && c.HoraFinMin > inicio
                    && (excluirCitaId == null || c.Id != excluirCitaId)),
            var id when propiedad == "SalaId"
                => baseQ.FirstOrDefault(c => c.SalaId == id
                    && c.Fecha == fecha && c.HoraInicioMin < fin && c.HoraFinMin > inicio
                    && (excluirCitaId == null || c.Id != excluirCitaId)),
            _
                => baseQ.FirstOrDefault(c => c.PacienteId == recursoId
                    && c.Fecha == fecha && c.HoraInicioMin < fin && c.HoraFinMin > inicio
                    && (excluirCitaId == null || c.Id != excluirCitaId)),
        };

        if (conflicto is not null)
        {
            throw new DobleReservaException(recursoTipo, recursoNombre, conflicto);
        }
    }

    private Cita CitaConflictivaDeConcurrencia(
        int profesionalId, int salaId, int pacienteId, DateTime fecha, int inicio, int fin)
        => _db.Citas
            .FirstOrDefault(c => c.Fecha == fecha && c.HoraInicioMin < fin && c.HoraFinMin > inicio
                && (c.ProfesionalId == profesionalId || c.SalaId == salaId || c.PacienteId == pacienteId))
            ?? new Cita
            {
                Id = -1,
                Fecha = fecha,
                HoraInicioMin = inicio,
                HoraFinMin = fin,
            };
}

public record CitaConRecursos(
    int Id,
    int PacienteId, string PacienteNombre,
    int ProfesionalId, string ProfesionalNombre, string ProfesionalEspecialidad,
    int SalaId, int SalaNumero,
    int TipoCitaId, string TipoCitaNombre,
    DateTime Fecha, int HoraInicioMin, int HoraFinMin,
    EstadoCita Estado,
    int? ModificadoPor, DateTime? ModificadoFecha);
