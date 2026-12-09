namespace CitaSalud.Core;

/// <summary>
/// Regla de solapamiento pura: dos citas de un mismo recurso comparten intervalo
/// cuando el inicio de una cae dentro de la otra (o viceversa).
/// </summary>
public static class Solapamiento
{
    public static bool SeSolapan(
        DateTime fechaA, int inicioA, int finA,
        DateTime fechaB, int inicioB, int finB)
    {
        if (fechaA.Date != fechaB.Date)
        {
            return false;
        }

        return inicioA < finB && inicioB < finA;
    }

    public static bool SeSolapanCon(this Cita cita, DateTime fecha, int inicioMin, int finMin)
        => SeSolapan(cita.Fecha, cita.HoraInicioMin, cita.HoraFinMin, fecha, inicioMin, finMin);
}
