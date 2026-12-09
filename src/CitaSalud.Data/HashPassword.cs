using System.Security.Cryptography;

namespace CitaSalud.Data;

/// <summary>
/// Hash de contraseñas con PBKDF2 (RFC 2898) y sal aleable de 16 bytes.
/// Formato almacenado: pbkdf2$iteraciones$salBase64$hashBase64
/// Nunca se guarda la contraseña en texto.
/// </summary>
public static class HashPassword
{
    private const int Iteraciones = 100_000;
    private const int TamanoHash = 32;

    public static string Crear(string contrasena)
    {
        var sal = RandomNumberGenerator.GetBytes(16);
        var hash = Pbkdf2(contrasena, sal);
        return $"pbkdf2${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verificar(string contrasena, string almacenado)
    {
        var partes = almacenado.Split('$');
        if (partes.Length != 4 || partes[0] != "pbkdf2")
        {
            return false;
        }

        var sal = Convert.FromBase64String(partes[2]);
        var esperado = Convert.FromBase64String(partes[3]);
        var real = Pbkdf2(contrasena, sal);
        return CryptographicOperations.FixedTimeEquals(real, esperado);
    }

    private static byte[] Pbkdf2(string contrasena, byte[] sal)
    {
        using var der = new Rfc2898DeriveBytes(
            contrasena, sal, Iteraciones, HashAlgorithmName.SHA256);
        return der.GetBytes(TamanoHash);
    }
}
