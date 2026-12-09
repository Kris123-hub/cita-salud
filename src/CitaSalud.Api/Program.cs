using System.Security.Claims;
using CitaSalud.Api;
using CitaSalud.Core;
using CitaSalud.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    o.JsonSerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase));
});

var conexion = builder.Configuration.GetSection("Conexion").Value ?? "DataSource=citasalud.db";
var esSqlite = !conexion.StartsWith("Server=", StringComparison.OrdinalIgnoreCase);

builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (esSqlite)
    {
        o.UseSqlite(conexion);
    }
    else
    {
        o.UseSqlServer(conexion);
    }
});

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CatalogoService>();
builder.Services.AddScoped<CitaService>();
builder.Services.AddScoped<DisponibilidadService>();

var app = builder.Build();

using (var ambito = app.Services.CreateScope())
{
    var db = ambito.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (builder.Configuration.GetValue("Seed:On", true))
    {
        Semilla.Ejecutar(db);
    }
}

app.Use(async (ctx, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex) when (ex is UnauthorizedAccessException
        or CredencialesInvalidasException
        or UsuarioInactivoException
        or DobleReservaException
        or ConfirmaException
        or ArgumentException
        or InvalidOperationException)
    {
        if (!ctx.Response.HasStarted)
        {
            await ManejadorErrores.Convertir(ex).ExecuteAsync(ctx);
        }
    }
});

app.UseStaticFiles();

app.Use(async (ctx, next) =>
{
    var auth = ctx.Request.Headers.Authorization;
    var token = auth.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        ? auth.ToString()[7..]
        : null;

    var svc = ctx.RequestServices.GetRequiredService<AuthService>();
    var usuario = svc.Validar(token);
    if (usuario is not null)
    {
        var identidad = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim("rol", usuario.Rol.ToString()),
                new Claim(ClaimTypes.Name, usuario.NombreCompleto),
            },
            "citasalud");
        ctx.User = new ClaimsPrincipal(identidad);
    }

    await next();
});

app.MapControllers();

app.MapGet("/", () => Results.Redirect("/index.html"));

app.Run();

public partial class Program { }
