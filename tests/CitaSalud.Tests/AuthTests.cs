using CitaSalud.Core;
using CitaSalud.Data;
using Xunit;

namespace CitaSalud.Tests;

/// <summary>
/// Autenticación: TC-01 (login por rol) y TC-14 (hash, nunca en texto).
/// </summary>
public class AuthTests : IDisposable
{
    private readonly TestInfra _infra;
    private readonly AppDbContext _db;
    private readonly AuthService _auth;

    public AuthTests()
    {
        _infra = new TestInfra();
        _db = _infra.Contexto();
        _auth = new AuthService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _infra.Dispose();
    }

    [Fact]
    public void Login_Valido_DevuelveToken()
    {
        var (token, usuario) = _auth.Login("admin", Semilla.ContrasenaDemo);
        Assert.False(string.IsNullOrEmpty(token));
        Assert.Equal(Rol.Admin, usuario.Rol);
        Assert.NotNull(_auth.Validar(token));
    }

    [Theory]
    [InlineData("admin", "clave-falsa")]
    [InlineData("inexistente", Semilla.ContrasenaDemo)]
    public void Login_Invalido_LanzaCredencialesInvalidas(string usuario, string clave)
        => Assert.Throws<CredencialesInvalidasException>(() => _auth.Login(usuario, clave));

    [Fact]
    public void Login_PorRol_CadaRolEntraASuPanel()
    {
        var (_, admin) = _auth.Login("admin", Semilla.ContrasenaDemo);
        var (_, rec) = _auth.Login("recepcion", Semilla.ContrasenaDemo);
        var (_, pac) = _auth.Login("paciente", Semilla.ContrasenaDemo);
        Assert.Equal(Rol.Admin, admin.Rol);
        Assert.Equal(Rol.Recepcionista, rec.Rol);
        Assert.Equal(Rol.Paciente, pac.Rol);
    }

    [Fact]
    public void Sesion_Vencida_NoSeValida()
    {
        var (token, _) = _auth.Login("admin", Semilla.ContrasenaDemo);
        var sesion = _db.Sesiones.First(s => s.Token == token);
        sesion.Vence = DateTime.Now.AddSeconds(-1);
        _db.SaveChanges();
        Assert.Null(_auth.Validar(token));
    }

    [Fact]
    public void UsuarioDesactivado_NoPuedeEntrar()
    {
        _auth.DesactivarUsuario(2, 1);
        Assert.Throws<UsuarioInactivoException>(() => _auth.Login("recepcion", Semilla.ContrasenaDemo));
    }

    [Fact]
    public void Contraseñas_SoloSeGuardaHash()
    {
        var almacenado = _db.Usuarios.First().HashContrasena;
        Assert.StartsWith("pbkdf2$", almacenado);
        Assert.DoesNotContain(Semilla.ContrasenaDemo, almacenado);
        Assert.True(HashPassword.Verificar(Semilla.ContrasenaDemo, almacenado));
        Assert.False(HashPassword.Verificar("otra-clave", almacenado));
    }

    [Fact]
    public void CambiarContrasena_ConActualIncorrecta_Falla()
        => Assert.Throws<CredencialesInvalidasException>(
            () => _auth.CambiarContrasena(1, "clave-falsa", "NuevaClave2026!"));

    [Fact]
    public void CambiarContrasena_Corta_Falla()
        => Assert.Throws<ArgumentException>(
            () => _auth.CambiarContrasena(1, Semilla.ContrasenaDemo, "123"));

    [Fact]
    public void CambiarContrasena_Valida_CambiaYLaAnteriorDejaDeServir()
    {
        var (token, usuario) = _auth.Login("admin", Semilla.ContrasenaDemo);
        _auth.CambiarContrasena(usuario.Id, Semilla.ContrasenaDemo, "NuevaClave2026!");
        Assert.NotNull(_auth.Validar(token)); // la sesión abierta sigue viva
        var (token2, _) = _auth.Login("admin", "NuevaClave2026!");
        Assert.False(string.IsNullOrEmpty(token2));
        Assert.Throws<CredencialesInvalidasException>(() => _auth.Login("admin", Semilla.ContrasenaDemo));
    }
}
