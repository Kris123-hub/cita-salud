using CitaSalud.Core;
using Microsoft.EntityFrameworkCore;

namespace CitaSalud.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Sesion> Sesiones => Set<Sesion>();
    public DbSet<Profesional> Profesionales => Set<Profesional>();
    public DbSet<Sala> Salas => Set<Sala>();
    public DbSet<TipoCita> TipoCitas => Set<TipoCita>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Cita> Citas => Set<Cita>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Sesion>().HasKey(s => s.Token);
        mb.Entity<Profesional>().HasIndex(p => p.Nombre);
        mb.Entity<Sala>().HasIndex(s => s.Numero).IsUnique();
        mb.Entity<TipoCita>().HasIndex(t => t.Nombre);
        mb.Entity<Paciente>().HasIndex(p => p.Nombre);

        mb.Entity<Cita>()
            .HasIndex(c => new { c.PacienteId, c.Fecha, c.HoraInicioMin })
            .HasDatabaseName("IX_Citas_Paciente_Fecha_Hora");
        mb.Entity<Cita>()
            .HasIndex(c => new { c.ProfesionalId, c.Fecha, c.HoraInicioMin })
            .HasDatabaseName("IX_Citas_Profesional_Fecha_Hora");
        mb.Entity<Cita>()
            .HasIndex(c => new { c.SalaId, c.Fecha, c.HoraInicioMin })
            .HasDatabaseName("IX_Citas_Sala_Fecha_Hora");
    }
}
