# CitaSalud — Sistema de Agendamiento de Citas

Proyecto Final de Programación III. Sistema de agendamiento de citas médicas
para una clínica, con control de **doble reserva** de recursos (profesional,
sala o paciente) y tres roles de usuario.

## Roles

| Rol           | Puede |
|---------------|-------|
| Administrador | Todo: catálogos, usuarios, asignar, cambiar, cancelar, agenda. |
| Recepcionista | Asignar, cambiar y cancelar citas, ver disponibilidad y agenda, catálogos. |
| Paciente      | Ver solo sus propias citas. |

## Regla central (RF-08)

Una cita no se guarda si **el profesional, la sala o el paciente** ya tienen
otra cita activa en el mismo rango de tiempo. La validación se hace con
solapamiento real de intervalos (`inicio < finOtro && fin > inicioOtro`):
horarios contiguos (09:00–09:30 y 09:30–10:00) se permiten, los solapados no.
Las citas canceladas liberan su recurso. Bajo concurrencia, la transacción
`Serializable` y los índices compuestos `(RecursoId, Fecha, HoraInicioMin)`
evitan que dos peticiones simultáneas reserven el mismo recurso.

## Requisitos

- [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (producción) o nada (demo y pruebas usan SQLite)

## Puesta en marcha

```bash
# 1. Restaurar y compilar
dotnet build

# 2. Correr la API (demo con SQLite, datos de semilla)
cd src/CitaSalud.Api
dotnet run
# → http://localhost:5000 (frontend en la raíz, API en /api)

# 3. O contra SQL Server
dotnet run --configuration Release -- \
  "ConnectionStrings:Default=Server=localhost;Database=CitaSalud;User Id=sa;Password=TuPassword;TrustServerCertificate=True"
```

Credenciales de la semilla (solo demo):

| Usuario     | Contraseña  | Rol           |
|-------------|-------------|---------------|
| `admin`     | `Cita2026!` | Administrador |
| `recepcion` | `Cita2026!` | Recepcionista |
| `paciente`  | `Cita2026!` | Paciente (Juan Pérez) |

## Pruebas

```bash
dotnet test
```

35 pruebas xUnit que cubren:

- **Motor de doble reserva**: solapamientos exactos de intervalos,
  profesional/sala/paciente, horarios contiguos permitidos, cita cancelada
  libera el recurso, cita en otra fecha no conflictúa.
- **Concurrencia**: dos peticiones simultáneas por el mismo recurso → una
  gana, la otra recibe `409`.
- **Autenticación**: login válido/inválido, sesión vencida, cambio de
  contraseña, usuario inactivo.
- **Cambios y disponibilidad**: reasignar con confirmación, consulta de
  profesionales y salas libres.

## Arquitectura

```
CitaSalud.sln
├── src/
│   ├── CitaSalud.Core/     Entidades, enums y excepciones de dominio
│   │                       (Sin dependencias: es el núcleo del sistema)
│   ├── CitaSalud.Data/     EF Core: contexto, servicios (AuthService,
│   │                       CitaService = motor de doble reserva,
│   │                       CatalogoService, DisponibilidadService) y semilla
│   └── CitaSalud.Api/      ASP.NET Core: controllers por rol, middleware
│                           de autenticación (token en tabla Sesion) y
│                           frontend mínimo (wwwroot)
└── tests/
    └── CitaSalud.Tests/    xUnit + SQLite en memoria
```

Decisiones:

- **Core no depende de nada**: las reglas de negocio (solapamiento,
  validaciones) se prueban sin EF ni ASP.NET.
- **El proveedor de base de datos se elige por configuración**
  (`ConnectionStrings:Default`): SQLite para la demo y las pruebas,
  SQL Server para producción. La consulta de disponibilidad y el motor de
  doble reserva se prueban contra SQLite, que aplica la misma semántica de
  intervalos.
- **Autenticación sin dependencias externas**: hash PBKDF2 propio y
  sesiones en tabla `Sesion` (token aleatorio, vigencia configurable).

## CI

GitHub Actions corre `dotnet build` y `dotnet test` en cada push y PR
(archivo `.github/workflows/ci.yml`).
