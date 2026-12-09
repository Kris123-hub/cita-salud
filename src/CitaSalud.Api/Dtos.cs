using CitaSalud.Core;

namespace CitaSalud.Api;

public record LoginDto(string Usuario, string Contrasena);

public record LoginOkDto(string Token, string Nombre, string Rol);

public record CambiarContrasenaDto(string ContrasenaActual, string ContrasenaNueva);

public record RegistrarUsuarioDto(string Usuario, string Contrasena, string NombreCompleto, string Rol);

public record AgregarProfesionalDto(string Nombre, string Especialidad, string Telefono);

public record AgregarSalaDto(int Numero, int Capacidad);

public record AgregarTipoCitaDto(string Nombre, int DuracionMinutos);

public record AgregarPacienteDto(string Nombre, string Telefono);

public record AsignarCitaDto(
    int PacienteId, int ProfesionalId, int SalaId, int TipoCitaId,
    string Fecha, int HoraInicioMin);

public record CambiarCitaDto(
    int? ProfesionalId, int? SalaId, string? Fecha, int? HoraInicioMin, bool Confirmar);

public record CancelarCitaDto(bool Confirmar);

public static class DtoConversiones
{
    public static CitaSalud.Data.AsignarCitaDto AData(this AsignarCitaDto dto)
        => new(dto.PacienteId, dto.ProfesionalId, dto.SalaId, dto.TipoCitaId,
            DateTime.Parse(dto.Fecha), dto.HoraInicioMin);
}
