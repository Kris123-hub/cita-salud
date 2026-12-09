using System.Security.Claims;
using CitaSalud.Core;
using CitaSalud.Data;

namespace CitaSalud.Api;

public static class Guardia
{
    public static Usuario? UsuarioDelContexto(AppDbContext db, ClaimsPrincipal principal)
    {
        if (principal.FindFirstValue(ClaimTypes.NameIdentifier) is not { } id)
        {
            return null;
        }

        return db.Usuarios.FirstOrDefault(u => u.Id == int.Parse(id) && u.Activo);
    }

    public static void ExigirRol(ClaimsPrincipal principal, params Rol[] roles)
    {
        var rolTexto = principal.FindFirstValue("rol");
        var rol = rolTexto is null ? default : Enum.Parse<Rol>(rolTexto);
        if (!roles.Contains(rol))
        {
            throw new UnauthorizedAccessException(
                $"El rol '{rol}' no tiene permiso para esta operación.");
        }
    }

    public static int UsuarioId(ClaimsPrincipal principal)
        => int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Sesión no válida."));
}

public static class ManejadorErrores
{
    public static IResult Convertir(Exception ex) => ex switch
    {
        UnauthorizedAccessException e => Results.Json(new { mensaje = e.Message }, statusCode: StatusCodes.Status403Forbidden),
        CredencialesInvalidasException e => Results.Json(new { mensaje = e.Message }, statusCode: StatusCodes.Status401Unauthorized),
        UsuarioInactivoException e => Results.Json(new { mensaje = e.Message }, statusCode: StatusCodes.Status403Forbidden),
        DobleReservaException e => Results.Conflict(new { mensaje = e.Message, citaConflictivaId = e.CitaConflictivaId }),
        ConfirmaException e => Results.Json(new { mensaje = e.Message }, statusCode: StatusCodes.Status428PreconditionRequired),
        ArgumentException e => Results.BadRequest(e.Message),
        InvalidOperationException e => Results.Conflict(e.Message),
        _ => Results.Problem(detail: ex.Message),
    };
}
