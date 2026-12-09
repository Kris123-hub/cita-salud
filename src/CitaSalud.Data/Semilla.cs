using CitaSalud.Core;
using Microsoft.EntityFrameworkCore;

namespace CitaSalud.Data;

/// <summary>
/// Dataset repetible para desarrollo, demo y pruebas.
/// Se ejecuta cuando la base está vacía (flag "Seed:On" en config).
/// </summary>
public static class Semilla
{
    public const string ContrasenaDemo = "Cita2026!";

    public static void Ejecutar(AppDbContext db)
    {
        if (db.Usuarios.Any())
        {
            return;
        }

        var hash = HashPassword.Crear(ContrasenaDemo);
        db.Usuarios.AddRange(
            new Usuario { Id = 1, UsuarioNombre = "admin", NombreCompleto = "Cuenta Administrador",
                HashContrasena = hash, Rol = Rol.Admin, CreadoFecha = DateTime.Now },
            new Usuario { Id = 2, UsuarioNombre = "recepcion", NombreCompleto = "Cuenta Recepcionista",
                HashContrasena = hash, Rol = Rol.Recepcionista, CreadoFecha = DateTime.Now },
            new Usuario { Id = 3, UsuarioNombre = "paciente", NombreCompleto = "Cuenta Paciente (Juan Pérez)",
                HashContrasena = hash, Rol = Rol.Paciente, PacienteId = 1, CreadoFecha = DateTime.Now });

        db.Profesionales.AddRange(
            new Profesional { Id = 1, Nombre = "Dra. Ana Martínez", Especialidad = "Medicina general",
                Telefono = "809-555-0101", ModificadoPor = 1, ModificadoFecha = DateTime.Now },
            new Profesional { Id = 2, Nombre = "Dr. Luis Rojas", Especialidad = "Cardiología",
                Telefono = "809-555-0102", ModificadoPor = 1, ModificadoFecha = DateTime.Now },
            new Profesional { Id = 3, Nombre = "Dra. Carla Peña", Especialidad = "Pediatría",
                Telefono = "809-555-0103", ModificadoPor = 1, ModificadoFecha = DateTime.Now },
            new Profesional { Id = 4, Nombre = "Dr. Miguel Salas", Especialidad = "Ortopedia",
                Telefono = "809-555-0104", ModificadoPor = 1, ModificadoFecha = DateTime.Now });

        db.Salas.AddRange(
            new Sala { Id = 1, Numero = 1, Capacidad = 2, ModificadoPor = 1, ModificadoFecha = DateTime.Now },
            new Sala { Id = 2, Numero = 2, Capacidad = 1, ModificadoPor = 1, ModificadoFecha = DateTime.Now },
            new Sala { Id = 3, Numero = 3, Capacidad = 3, ModificadoPor = 1, ModificadoFecha = DateTime.Now });

        db.TipoCitas.AddRange(
            new TipoCita { Id = 1, Nombre = "Consulta general", DuracionMinutos = 30,
                ModificadoPor = 1, ModificadoFecha = DateTime.Now },
            new TipoCita { Id = 2, Nombre = "Control de rutina", DuracionMinutos = 15,
                ModificadoPor = 1, ModificadoFecha = DateTime.Now },
            new TipoCita { Id = 3, Nombre = "Evaluación de especialidad", DuracionMinutos = 45,
                ModificadoPor = 1, ModificadoFecha = DateTime.Now });

        db.Pacientes.AddRange(
            new Paciente { Id = 1, Nombre = "Juan Pérez", Telefono = "809-555-0201",
                ModificadoPor = 1, ModificadoFecha = DateTime.Now },
            new Paciente { Id = 2, Nombre = "María Gómez", Telefono = "809-555-0202",
                ModificadoPor = 1, ModificadoFecha = DateTime.Now },
            new Paciente { Id = 3, Nombre = "Carlos Díaz", Telefono = "809-555-0203",
                ModificadoPor = 1, ModificadoFecha = DateTime.Now });

        var manana = DateTime.Today;
        db.Citas.AddRange(
            new Cita { Id = 1, PacienteId = 2, ProfesionalId = 1, SalaId = 1, TipoCitaId = 1,
                Fecha = manana, HoraInicioMin = 540, HoraFinMin = 570, // 09:00-09:30
                Estado = EstadoCita.Programada, CreadoPor = 2, CreadoFecha = DateTime.Now },
            new Cita { Id = 2, PacienteId = 3, ProfesionalId = 2, SalaId = 2, TipoCitaId = 3,
                Fecha = manana, HoraInicioMin = 540, HoraFinMin = 585, // 09:00-09:45
                Estado = EstadoCita.Programada, CreadoPor = 2, CreadoFecha = DateTime.Now });

        db.SaveChanges();
    }
}
