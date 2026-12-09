using CitaSalud.Core;
using CitaSalud.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CitaSalud.Api;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly AppDbContext _db;

    public AuthController(AuthService auth, AppDbContext db)
    {
        _auth = auth;
        _db = db;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginDto dto)
    {
        var (token, usuario) = _auth.Login(dto.Usuario, dto.Contrasena);
        return Ok(new LoginOkDto(token, usuario.NombreCompleto, usuario.Rol.ToString()));
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        var token = Request.Headers.Authorization.ToString()[7..];
        _auth.CerrarSesion(token);
        return Ok(new { mensaje = "Sesión cerrada." });
    }

    [HttpPost("cambiar-contrasena")]
    public IActionResult CambiarContrasena([FromBody] CambiarContrasenaDto dto)
    {
        var id = Guardia.UsuarioId(User);
        _auth.CambiarContrasena(id, dto.ContrasenaActual, dto.ContrasenaNueva);
        return Ok(new { mensaje = "Contraseña actualizada." });
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        var u = Guardia.UsuarioDelContexto(_db, User)
            ?? throw new UnauthorizedAccessException("Sesión no válida o vencida.");
        return Ok(new { u.Id, u.UsuarioNombre, u.NombreCompleto, u.PacienteId, Rol = u.Rol.ToString() });
    }

    [HttpPost("usuarios")]
    public IActionResult RegistrarUsuario([FromBody] RegistrarUsuarioDto dto)
    {
        Guardia.ExigirRol(User, Rol.Admin);
        var id = Guardia.UsuarioId(User);
        var rolTexto = Enum.Parse<Rol>(dto.Rol);
        var u = _auth.RegistrarUsuario(id, dto.Usuario, dto.Contrasena, dto.NombreCompleto, rolTexto);
        return Ok(new { u.Id, u.UsuarioNombre, u.NombreCompleto, Rol = u.Rol.ToString() });
    }

    [HttpPatch("usuarios/{id:int}/desactivar")]
    public IActionResult DesactivarUsuario(int id)
    {
        Guardia.ExigirRol(User, Rol.Admin);
        var adminId = Guardia.UsuarioId(User);
        _auth.DesactivarUsuario(id, adminId);
        return Ok(new { mensaje = "Usuario desactivado." });
    }
}
