using CitaSalud.Core;

namespace CitaSalud.Data;

public class CatalogoService
{
    private readonly AppDbContext _db;

    public CatalogoService(AppDbContext db) => _db = db;

    // ---------- Profesionales ----------
    public List<Profesional> ListarProfesionales(bool incluirInactivos = false)
        => _db.Profesionales
            .Where(p => incluirInactivos || p.Activo)
            .OrderBy(p => p.Nombre)
            .ToList();

    public Profesional AgregarProfesional(int usuarioId, string nombre, string especialidad, string telefono)
    {
        ValidarTexto(nombre, "El nombre es obligatorio.");
        if (_db.Profesionales.Any(p => p.Nombre == nombre))
        {
            throw new ArgumentException($"Ya existe un profesional con el nombre '{nombre}'.");
        }

        var p = new Profesional
        {
            Nombre = nombre,
            Especialidad = especialidad,
            Telefono = telefono,
            ModificadoPor = usuarioId,
            ModificadoFecha = DateTime.Now,
        };
        _db.Profesionales.Add(p);
        _db.SaveChanges();
        return p;
    }

    public Profesional EditarProfesional(int usuarioId, int id, string? nombre, string? especialidad, string? telefono)
    {
        var p = ObtenerProfesional(id);
        if (nombre is not null)
        {
            ValidarTexto(nombre, "El nombre no puede estar vacío.");
            if (_db.Profesionales.Any(x => x.Id != id && x.Nombre == nombre))
            {
                throw new ArgumentException($"Ya existe otro profesional con el nombre '{nombre}'.");
            }
            p.Nombre = nombre;
        }

        p.Especialidad = especialidad ?? p.Especialidad;
        p.Telefono = telefono ?? p.Telefono;
        Trazabilidad(p, usuarioId);
        _db.SaveChanges();
        return p;
    }

    public void DarDeBajaProfesional(int usuarioId, int id)
    {
        var p = ObtenerProfesional(id);
        if (_db.Citas.Any(c => c.ProfesionalId == id && c.Estado == EstadoCita.Programada))
        {
            throw new InvalidOperationException("El profesional tiene citas programadas. Cancele o cambie esas citas antes.");
        }

        p.Activo = false;
        Trazabilidad(p, usuarioId);
        _db.SaveChanges();
    }

    private Profesional ObtenerProfesional(int id)
        => _db.Profesionales.FirstOrDefault(p => p.Id == id)
           ?? throw new ArgumentException("El profesional no existe.");

    // ---------- Salas ----------
    public List<Sala> ListarSalas(bool incluirFueraDeServicio = false)
        => _db.Salas
            .Where(s => incluirFueraDeServicio || s.EnServicio)
            .OrderBy(s => s.Numero)
            .ToList();

    public Sala AgregarSala(int usuarioId, int numero, int capacidad)
    {
        if (numero <= 0)
        {
            throw new ArgumentException("El número de sala debe ser mayor que cero.");
        }

        if (_db.Salas.Any(s => s.Numero == numero))
        {
            throw new ArgumentException($"Ya existe la sala {numero}.");
        }

        var s = new Sala
        {
            Numero = numero,
            Capacidad = Math.Max(1, capacidad),
            ModificadoPor = usuarioId,
            ModificadoFecha = DateTime.Now,
        };
        _db.Salas.Add(s);
        _db.SaveChanges();
        return s;
    }

    public void SacarDeServicioSala(int usuarioId, int id)
    {
        var s = ObtenerSala(id);
        if (_db.Citas.Any(c => c.SalaId == id && c.Estado == EstadoCita.Programada))
        {
            throw new InvalidOperationException("La sala tiene citas programadas. Cancele o cambie esas citas antes.");
        }

        s.EnServicio = false;
        s.ModificadoPor = usuarioId;
        s.ModificadoFecha = DateTime.Now;
        _db.SaveChanges();
    }

    private Sala ObtenerSala(int id)
        => _db.Salas.FirstOrDefault(s => s.Id == id)
           ?? throw new ArgumentException("La sala no existe.");

    // ---------- Tipos de cita ----------
    public List<TipoCita> ListarTiposDeCita()
        => _db.TipoCitas.Where(t => t.Activo).OrderBy(t => t.Nombre).ToList();

    public TipoCita AgregarTipoDeCita(int usuarioId, string nombre, int duracionMinutos)
    {
        ValidarTexto(nombre, "El nombre es obligatorio.");
        if (duracionMinutos <= 0 || duracionMinutos > 240)
        {
            throw new ArgumentException("La duración debe estar entre 1 y 240 minutos.");
        }

        if (_db.TipoCitas.Any(t => t.Nombre == nombre))
        {
            throw new ArgumentException($"Ya existe el tipo de cita '{nombre}'.");
        }

        var t = new TipoCita
        {
            Nombre = nombre,
            DuracionMinutos = duracionMinutos,
            ModificadoPor = usuarioId,
            ModificadoFecha = DateTime.Now,
        };
        _db.TipoCitas.Add(t);
        _db.SaveChanges();
        return t;
    }

    // ---------- Pacientes ----------
    public List<Paciente> ListarPacientes()
        => _db.Pacientes.OrderBy(p => p.Nombre).ToList();

    public Paciente AgregarPaciente(int usuarioId, string nombre, string telefono)
    {
        ValidarTexto(nombre, "El nombre del paciente es obligatorio.");
        var p = new Paciente
        {
            Nombre = nombre,
            Telefono = telefono,
            ModificadoPor = usuarioId,
            ModificadoFecha = DateTime.Now,
        };
        _db.Pacientes.Add(p);
        _db.SaveChanges();
        return p;
    }

    private static void ValidarTexto(string valor, string mensaje)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ArgumentException(mensaje);
        }
    }

    private static void Trazabilidad(Profesional p, int usuarioId)
    {
        p.ModificadoPor = usuarioId;
        p.ModificadoFecha = DateTime.Now;
    }
}
