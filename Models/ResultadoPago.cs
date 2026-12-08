namespace ComAwaPot.Models;

public enum ResultadoPago
{
    Exitoso,
    TomaNoExiste,
    PeriodosNoSeleccionados,
    PeriodoNoElegible,
    PeriodoDuplicado,
    PeriodoYaPagado,
    SinTarifaConfigurada,

    PeriodosNoConsecutivos,
    TomaBajaDefinitiva,
    TomaBajaTemporalNoPermiteAnticipos,
    AdeudosHistoricosPendientes,
    PeriodoFueraDelAnioActual
}
