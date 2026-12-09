using CitaSalud.Core;
using CitaSalud.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CitaSalud.Tests;

/// <summary>
/// Infraestructura de pruebas: base de datos SQLite en memoria con el
/// dataset de semilla. Cada test recibe una base limpia y repetible.
/// </summary>
public class TestInfra : IDisposable
{
    public TestInfra()
    {
        // Nombre único por instancia: cada test parte de una base limpia y
        // las clases no se cruzan entre sí aunque corran en paralelo.
        Conexion = new SqliteConnection(
            $"DataSource=citasalud_{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        Conexion.Open();
        var db = Contexto();
        using (db)
        {
            db.Database.EnsureCreated();
            Semilla.Ejecutar(db);
        }
    }

    public SqliteConnection Conexion { get; }

    public AppDbContext Contexto()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(Conexion)
            .Options;
        return new AppDbContext(options);
    }

    public CitaService Citas()
    {
        using var db = Contexto();
        return new CitaService(db);
    }

    public void Dispose() => Conexion.Dispose();
}

/// <summary>
/// Variante para concurrencia: dos conexiones sobre la misma base compartida.
/// </summary>
public class TestInfraConcurrencia : IDisposable
{
    private readonly SqliteConnection _mantenimiento;

    public TestInfraConcurrencia()
    {
        CadenaConexion = "DataSource=citasalud_conc;Mode=Memory;Cache=Shared";
        _mantenimiento = new SqliteConnection(CadenaConexion);
        _mantenimiento.Open();
        using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_mantenimiento).Options);
        db.Database.EnsureCreated();
        Semilla.Ejecutar(db);
    }

    public string CadenaConexion { get; }

    public void Dispose() => _mantenimiento.Dispose();
}
