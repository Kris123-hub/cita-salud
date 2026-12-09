using CitaSalud.Core;
using Microsoft.EntityFrameworkCore;

namespace CitaSalud.Data;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly int _sesionMinutos;

    public AuthService(AppDbContext db, int sesionMinutos = 15)
    {
        _db = db;
        _sesionMinutos = sesionMinutos;
    }

    public (string Token, Usuario Usuario) Login(string usuarioNombre, string contrasena)
    {
        var u = _db.Usuarios.FirstOrDefault(x => x.UsuarioNombre == usuarioNombre);
        if (u is null || !HashPassword.Verificar(contrasena, u.HashContrasena))
        {
            throw new CredencialesInvalidasException();
        }

        if (!u.Activo)
        {
            throw new UsuarioInactivoException();
        }

        var sesion = new Sesion
        {
            Token = Guid.NewGuid().ToString("N"),
            UsuarioId = u.Id,
            CreadoFecha = DateTime.Now,
            Vence = DateTime.Now.AddMinutes(_sesionMinutos),
        };
        _db.Sesiones.Add(sesion);
        _db.SaveChanges();
        return (sesion.Token, u);
    }

    public Usuario? Validar(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var s = _db.Sesiones.FirstOrDefault(x => x.Token == token);
        if (s is null || s.Vence < DateTime.Now)
        {
            return null;
        }

        return _db.Usuarios.FirstOrDefault(u => u.Id == s.UsuarioId && u.Activo);
    }

    public void CerrarSesion(string token)
    {
        var s = _db.Sesiones.FirstOrDefault(x => x.Token == token);
        if (s is not null)
        {
            _db.Sesiones.Remove(s);
            _db.SaveChanges();
        }
    }

    public void CambiarContrasena(int usuarioId, string contrasenaActual, string contrasenaNueva)
    {
        var u = _db.Usuarios.FirstOrDefault(x => x.Id == usuarioId);
        if (u is null)
        {
            throw new CredencialesInvalidasException();
        }

        if (!HashPassword.Verificar(contrasenaActual, u.HashContrasena))
        {
            throw new CredencialesInvalidasException();
        }

        if (string.IsNullOrWhiteSpace(contrasenaNueva) || contrasenaNueva.Length < 8)
        {
            throw new ArgumentException("La nueva contraseña debe tener al menos 8 caracteres.");
        }

        u.HashContrasena = HashPassword.Crear(contrasenaNueva);
        _db.SaveChanges();
    }

    public Usuario RegistrarUsuario(int adminId, string usuarioNombre, string contrasena,
        string nombreCompleto, Rol rol)
    {
        if (_db.Usuarios.Any(u => u.UsuarioNombre == usuarioNombre))
        {
            throw new ArgumentException($"Ya existe un usuario con el nombre '{usuarioNombre}'.");
        }

        var u = new Usuario
        {
            UsuarioNombre = usuarioNombre,
            NombreCompleto = nombreCompleto,
            HashContrasena = HashPassword.Crear(contrasena),
            Rol = rol,
            CreadoPor = adminId,
            CreadoFecha = DateTime.Now,
        };
        _db.Usuarios.Add(u);
        _db.SaveChanges();
        return u;
    }

    public void DesactivarUsuario(int usuarioId, int adminId)
    {
        var u = _db.Usuarios.FirstOrDefault(x => x.Id == usuarioId);
        if (u is null)
        {
            throw new ArgumentException("El usuario no existe.");
        }

        u.Activo = false;
        u.ModificadoPor = adminId;
        u.ModificadoFecha = DateTime.Now;
        _db.SaveChanges();
    }
}
