using CitaSalud.Core;
using Microsoft.EntityFrameworkCore;

namespace CitaSalud.Data;

public record RecursoLibre(int Id, string Nombre, int HorasLibres);

/// <summary>
/// Consulta de disponibilidad (RF-09): qué profesionales y qué salas
/// están libres en un rango de hora.
/// </summary>
public class DisponibilidadService
{
    private readonly AppDbContext _db;

    public DisponibilidadService(AppDbContext db) => _db = db;

    public List<RecursoLibre> ProfesionalesLibres(DateTime fecha, int inicioMin, int finMin)
        => _db.Profesionales.AsNoTracking()
            .Where(p => p.Activo
                && !_db.Citas.Any(c => c.ProfesionalId == p.Id
                    && c.Estado != EstadoCita.Cancelada
                    && c.Fecha == fecha
                    && c.HoraInicioMin < finMin
                    && c.HoraFinMin > inicioMin))
            .OrderBy(p => p.Nombre)
            .Select(p => new RecursoLibre(p.Id, p.Nombre, 1))
            .ToList();

    public List<RecursoLibre> SalasLibres(DateTime fecha, int inicioMin, int finMin)
        => _db.Salas.AsNoTracking()
            .Where(s => s.EnServicio
                && !_db.Citas.Any(c => c.SalaId == s.Id
                    && c.Estado != EstadoCita.Cancelada
                    && c.Fecha == fecha
                    && c.HoraInicioMin < finMin
                    && c.HoraFinMin > inicioMin))
            .OrderBy(s => s.Numero)
            .Select(s => new RecursoLibre(s.Id, $"Sala {s.Numero}", 1))
            .ToList();
}
