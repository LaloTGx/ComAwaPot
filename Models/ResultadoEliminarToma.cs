namespace ComAwaPot.Models;

public enum ResultadoEliminarToma
{
    Eliminada,
    TomaNoExiste,
    TomaNoEstaEnBajaDefinitiva,
    TienePagosRegistrados,
    TieneMovimientosRelacionados,
    Error
}
