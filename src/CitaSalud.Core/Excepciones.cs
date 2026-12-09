namespace CitaSalud.Core;

public sealed class DobleReservaException : Exception
{
    public DobleReservaException(string recursoTipo, string recursoNombre, Cita citaConflictiva)
        : base($"El {recursoTipo} '{recursoNombre}' ya tiene una cita " +
               $"el {citaConflictiva.Fecha:dd/MM} de {MinutosAHora(citaConflictiva.HoraInicioMin)} a " +
               $"{MinutosAHora(citaConflictiva.HoraFinMin)}.")
    {
        RecursoTipo = recursoTipo;
        CitaConflictivaId = citaConflictiva.Id;
    }

    public string RecursoTipo { get; }
    public int CitaConflictivaId { get; }

    public static string MinutosAHora(int minutos)
        => string.Concat(minutos / 60, ":", (minutos % 60).ToString("D2"));
}

public sealed class CredencialesInvalidasException : Exception
{
    public CredencialesInvalidasException() : base("Usuario o contraseña incorrectos.") { }
}

public sealed class UsuarioInactivoException : Exception
{
    public UsuarioInactivoException() : base("La cuenta está desactivada. Contacte al administrador.") { }
}

public sealed class ConfirmaException : Exception
{
    public ConfirmaException() : base("Falta la confirmación para este cambio.") { }
}
