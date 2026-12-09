namespace CitaSalud.Core;

public enum Rol
{
    Admin = 1,
    Recepcionista = 2,
    Paciente = 3,
}

public enum EstadoCita
{
    Programada = 1,
    Atendida = 2,
    Cancelada = 3,
    Reasignada = 4,
}

public class Usuario
{
    public int Id { get; set; }
    public string UsuarioNombre { get; set; } = "";
    public string NombreCompleto { get; set; } = "";
    public string HashContrasena { get; set; } = "";
    public Rol Rol { get; set; }
    public bool Activo { get; set; } = true;
    public int? PacienteId { get; set; }
    public DateTime CreadoFecha { get; set; }
    public int? CreadoPor { get; set; }
    public int? ModificadoPor { get; set; }
    public DateTime? ModificadoFecha { get; set; }
}

public class Sesion
{
    public string Token { get; set; } = "";
    public int UsuarioId { get; set; }
    public DateTime CreadoFecha { get; set; }
    public DateTime Vence { get; set; }
}

public class Profesional
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Especialidad { get; set; } = "";
    public string Telefono { get; set; } = "";
    public bool Activo { get; set; } = true;
    public int? ModificadoPor { get; set; }
    public DateTime? ModificadoFecha { get; set; }
}

public class Sala
{
    public int Id { get; set; }
    public int Numero { get; set; }
    public int Capacidad { get; set; } = 1;
    public bool EnServicio { get; set; } = true;
    public int? ModificadoPor { get; set; }
    public DateTime? ModificadoFecha { get; set; }
}

public class TipoCita
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public int DuracionMinutos { get; set; } = 30;
    public bool Activo { get; set; } = true;
    public int? ModificadoPor { get; set; }
    public DateTime? ModificadoFecha { get; set; }
}

public class Paciente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Telefono { get; set; } = "";
    public int? ModificadoPor { get; set; }
    public DateTime? ModificadoFecha { get; set; }
}

public class Cita
{
    public int Id { get; set; }
    public int PacienteId { get; set; }
    public int ProfesionalId { get; set; }
    public int SalaId { get; set; }
    public int TipoCitaId { get; set; }
    public DateTime Fecha { get; set; }
    public int HoraInicioMin { get; set; }
    public int HoraFinMin { get; set; }
    public EstadoCita Estado { get; set; } = EstadoCita.Programada;
    public int? ModificadoPor { get; set; }
    public DateTime? ModificadoFecha { get; set; }
    public int CreadoPor { get; set; }
    public DateTime CreadoFecha { get; set; }

    public Paciente? Paciente { get; set; }
    public Profesional? Profesional { get; set; }
    public Sala? Sala { get; set; }
    public TipoCita? TipoCita { get; set; }
}
