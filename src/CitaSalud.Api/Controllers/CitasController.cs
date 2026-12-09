using CitaSalud.Core;
using CitaSalud.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CitaSalud.Api;

[ApiController]
[Route("api/citas")]
public class CitasController : ControllerBase
{
    private readonly CitaService _citas;
    private readonly DisponibilidadService _dispo;
    private readonly AppDbContext _db;

    public CitasController(CitaService citas, DisponibilidadService dispo, AppDbContext db)
    {
        _citas = citas;
        _dispo = dispo;
        _db = db;
    }

    [HttpPost]
    public IActionResult Asignar([FromBody] AsignarCitaDto dto)
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        var id = Guardia.UsuarioId(User);
        var cita = _citas.Asignar(id, dto.AData());
        return Ok(cita);
    }

    [HttpGet("disponibilidad")]
    public IActionResult Disponibilidad([FromQuery] DateTime fecha, [FromQuery] int hora, [FromQuery] int duracion)
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        var fin = hora + duracion;
        return Ok(new
        {
            Profesionales = _dispo.ProfesionalesLibres(fecha.Date, hora, fin),
            Salas = _dispo.SalasLibres(fecha.Date, hora, fin),
        });
    }

    [HttpGet]
    public IActionResult Agenda([FromQuery] DateTime? fecha)
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        return Ok(_citas.Agendar(fecha?.Date));
    }

    [HttpPatch("{id:int}")]
    public IActionResult Cambiar(int id, [FromBody] CambiarCitaDto dto)
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        var cita = _citas.Cambiar(Guardia.UsuarioId(User), id,
            dto.ProfesionalId, dto.SalaId, dto.Fecha is null ? null : DateTime.Parse(dto.Fecha),
            dto.HoraInicioMin, dto.Confirmar);
        return Ok(cita);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Cancelar(int id, [FromQuery] bool confirmar)
    {
        Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        var cita = _citas.Cancelar(Guardia.UsuarioId(User), id, confirmar);
        return Ok(cita);
    }

    [HttpGet("paciente/{pacienteId:int}")]
    public IActionResult CitasDelPaciente(int pacienteId)
    {
        var u = Guardia.UsuarioDelContexto(_db, User)
            ?? throw new UnauthorizedAccessException("Sesión no válida o vencida.");
        if (u.Rol == Rol.Paciente)
        {
            if (u.PacienteId is not { } propio || propio != pacienteId)
            {
                throw new UnauthorizedAccessException("El paciente solo puede ver sus propias citas.");
            }
        }
        else
        {
            Guardia.ExigirRol(User, Rol.Admin, Rol.Recepcionista);
        }

        return Ok(_citas.CitasDePaciente(pacienteId));
    }
}
