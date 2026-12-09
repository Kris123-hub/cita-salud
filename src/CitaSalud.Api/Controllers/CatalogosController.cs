using CitaSalud.Core;
using CitaSalud.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CitaSalud.Api;

[ApiController]
public class CatalogosController : ControllerBase
{
    private readonly CatalogoService _cat;
    private readonly AppDbContext _db;

    public CatalogosController(CatalogoService cat, AppDbContext db)
    {
        _cat = cat;
        _db = db;
    }

    // ---------- Profesionales ----------
    [HttpGet("api/profesionales")]
    public IActionResult Profesionales()
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        return Ok(_cat.ListarProfesionales());
    }

    [HttpPost("api/profesionales")]
    public IActionResult AgregarProfesional([FromBody] AgregarProfesionalDto dto)
    {
        Guardia.ExigirRol(User, Rol.Admin);
        var id = Guardia.UsuarioId(User);
        return Ok(_cat.AgregarProfesional(id, dto.Nombre, dto.Especialidad, dto.Telefono));
    }

    [HttpPut("api/profesionales/{id:int}")]
    public IActionResult EditarProfesional(int id, [FromBody] AgregarProfesionalDto dto)
    {
        Guardia.ExigirRol(User, Rol.Admin);
        var adminId = Guardia.UsuarioId(User);
        return Ok(_cat.EditarProfesional(adminId, id, dto.Nombre, dto.Especialidad, dto.Telefono));
    }

    [HttpDelete("api/profesionales/{id:int}")]
    public IActionResult DarDeBajaProfesional(int id)
    {
        Guardia.ExigirRol(User, Rol.Admin);
        _cat.DarDeBajaProfesional(Guardia.UsuarioId(User), id);
        return Ok(new { mensaje = "Profesional dado de baja." });
    }

    // ---------- Salas ----------
    [HttpGet("api/salas")]
    public IActionResult Salas()
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        return Ok(_cat.ListarSalas());
    }

    [HttpPost("api/salas")]
    public IActionResult AgregarSala([FromBody] AgregarSalaDto dto)
    {
        Guardia.ExigirRol(User, Rol.Admin);
        _cat.AgregarSala(Guardia.UsuarioId(User), dto.Numero, dto.Capacidad);
        return Ok(new { mensaje = "Sala registrada." });
    }

    [HttpDelete("api/salas/{id:int}")]
    public IActionResult SacarDeServicioSala(int id)
    {
        Guardia.ExigirRol(User, Rol.Admin);
        _cat.SacarDeServicioSala(Guardia.UsuarioId(User), id);
        return Ok(new { mensaje = "Sala fuera de servicio." });
    }

    // ---------- Tipos de cita ----------
    [HttpGet("api/tipo-citas")]
    public IActionResult TiposDeCita()
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        return Ok(_cat.ListarTiposDeCita());
    }

    [HttpPost("api/tipo-citas")]
    public IActionResult AgregarTipoDeCita([FromBody] AgregarTipoCitaDto dto)
    {
        Guardia.ExigirRol(User, Rol.Admin);
        _cat.AgregarTipoDeCita(Guardia.UsuarioId(User), dto.Nombre, dto.DuracionMinutos);
        return Ok(new { mensaje = "Tipo de cita creado." });
    }

    // ---------- Pacientes ----------
    [HttpGet("api/pacientes")]
    public IActionResult Pacientes()
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        return Ok(_cat.ListarPacientes());
    }

    [HttpPost("api/pacientes")]
    public IActionResult AgregarPaciente([FromBody] AgregarPacienteDto dto)
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        return Ok(_cat.AgregarPaciente(Guardia.UsuarioId(User), dto.Nombre, dto.Telefono));
    }
}
