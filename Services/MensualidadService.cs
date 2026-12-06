using ComAwaPot.Data;
using ComAwaPot.Models;
using Microsoft.EntityFrameworkCore;

namespace ComAwaPot.Services;

public class MensualidadService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public MensualidadService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    // Obtener mensualidades de una toma.
	public async Task<List<EstadoPeriodoInfo>>
	    ObtenerMensualidadesPorTomaAsync(int tomaId)
	{
	    using var db = new AppDbContext(_dbOptions);

	    var resultado = new List<EstadoPeriodoInfo>();

	    var toma = await db.Tomas
	        .FirstOrDefaultAsync(t => t.TomaId == tomaId);

	    if (toma is null)
	        return resultado;

	    var primerPeriodo = new DateTime(
	        toma.FechaRegistro.Year,
	        toma.FechaRegistro.Month,
	        1);

	    var periodoActual = new DateTime(
	        DateTime.Today.Year,
	        DateTime.Today.Month,
	        1);

	    for (
	        var periodo = primerPeriodo;
	        periodo <= periodoActual;
	        periodo = periodo.AddMonths(1))
	    {
            var finPeriodo = periodo.AddMonths(1);

			var inicioEvaluacion = periodo == primerPeriodo
			    ? toma.FechaRegistro
			    : periodo;

			var finEvaluacion = periodo == periodoActual
			    ? DateTime.Today.AddDays(1)
			    : finPeriodo;

			var tuvoActividad = await TuvoActividadDurantePeriodoAsync(
			    db,
			    tomaId,
			    inicioEvaluacion,
			    finEvaluacion);

			if (!tuvoActividad)
			    continue;

            var historialTipo = await db.HistorialTiposTarifa
			    .Where(h =>
			        h.TomaId == tomaId &&
			        h.FechaInicio <= inicioEvaluacion &&
			        (h.FechaFin == null || h.FechaFin > inicioEvaluacion))
			    .OrderByDescending(h => h.FechaInicio)
			    .FirstOrDefaultAsync();

	        if (historialTipo is null)
	            continue;

	        var tarifa = await ObtenerTarifaAplicableAsync(
	            db,
	            historialTipo.Tipo,
	            periodo);

	        if (tarifa is null)
	            continue;

            var detallePago = await db.DetallesPagoTarifa
			    .Include(d => d.Tarifa)
			    .FirstOrDefaultAsync(d =>
			        d.PagoTarifa.TomaId == tomaId &&
			        d.Periodo == periodo);

            resultado.Add(new EstadoPeriodoInfo
			{
			    TomaId = tomaId,
			    Periodo = periodo,
			    TipoTarifa = detallePago?.Tarifa.Tipo ?? historialTipo.Tipo,
			    Tarifa = detallePago?.Tarifa ?? tarifa,
			    Monto = detallePago?.MontoAplicado ?? tarifa.MontoMensual,
			    Estado = detallePago is not null
			        ? EstadoPeriodo.Pagado
			        : periodo < periodoActual
			            ? EstadoPeriodo.Adeudo
			            : EstadoPeriodo.Pendiente
			});
	    }

	    return resultado;
	}

    // Obtener mensualidades de todas las tomas para un periodo.
    public async Task<List<EstadoPeriodoInfo>>
	    ObtenerMensualidadesPorPeriodoAsync(DateTime periodo)
	{
	    using var db = new AppDbContext(_dbOptions);

	    var inicioPeriodo = new DateTime(
	        periodo.Year,
	        periodo.Month,
	        1);

	    var finPeriodo = inicioPeriodo.AddMonths(1);

	    var tomas = await db.Tomas
	        .Where(t => t.FechaRegistro < finPeriodo)
	        .ToListAsync();

	    var resultado = new List<EstadoPeriodoInfo>();

	    foreach (var toma in tomas)
	    {
	        var inicioEvaluacion = toma.FechaRegistro > inicioPeriodo
	            ? toma.FechaRegistro
	            : inicioPeriodo;

            var periodoActual = new DateTime(
			    DateTime.Today.Year,
			    DateTime.Today.Month,
			    1);

			var finEvaluacion = inicioPeriodo == periodoActual
			    ? DateTime.Today.AddDays(1)
			    : finPeriodo;

			var tuvoActividad = await TuvoActividadDurantePeriodoAsync(
			    db,
			    toma.TomaId,
			    inicioEvaluacion,
			    finEvaluacion);

			if (!tuvoActividad)
			    continue;

	        var historialTipo = await db.HistorialTiposTarifa
	            .Where(h =>
	                h.TomaId == toma.TomaId &&
	                h.FechaInicio <= inicioEvaluacion &&
	                (h.FechaFin == null || h.FechaFin > inicioEvaluacion))
	            .OrderByDescending(h => h.FechaInicio)
	            .FirstOrDefaultAsync();

	        if (historialTipo is null)
	            continue;

	        var tarifa = await ObtenerTarifaAplicableAsync(
	            db,
	            historialTipo.Tipo,
	            inicioPeriodo);

	        if (tarifa is null)
	            continue;

	        var detallePago = await db.DetallesPagoTarifa
	            .Include(d => d.Tarifa)
	            .FirstOrDefaultAsync(d =>
	                d.PagoTarifa.TomaId == toma.TomaId &&
	                d.Periodo == inicioPeriodo);

	        resultado.Add(new EstadoPeriodoInfo
	        {
	            TomaId = toma.TomaId,
	            Periodo = inicioPeriodo,
	            TipoTarifa = historialTipo.Tipo,
	            Tarifa = detallePago?.Tarifa ?? tarifa,
	            Monto = detallePago?.MontoAplicado ?? tarifa.MontoMensual,
	            Estado = detallePago is not null
	                ? EstadoPeriodo.Pagado
	                : inicioPeriodo < new DateTime(
	                    DateTime.Today.Year,
	                    DateTime.Today.Month,
	                    1)
	                    ? EstadoPeriodo.Adeudo
	                    : EstadoPeriodo.Pendiente
	        });
	    }

	    return resultado
	        .OrderBy(m => m.TomaId)
	        .ToList();
	}

    // Comprobar si una toma estuvo activa en algún momento del periodo.
	private async Task<bool> TuvoActividadDurantePeriodoAsync(
	    AppDbContext db,
	    int tomaId,
	    DateTime inicioPeriodo,
	    DateTime finPeriodo)
	{
	    return await db.HistorialSituaciones
	        .AnyAsync(h =>
	            h.TomaId == tomaId &&
	            h.Estado == Situacion.Activa &&
	            h.FechaInicio < finPeriodo &&
	            (h.FechaFin == null || h.FechaFin > inicioPeriodo));
	}

    // Obtener la tarifa aplicable según el tipo y el periodo.
    private async Task<Tarifa?> ObtenerTarifaAplicableAsync(
        AppDbContext db,
        TipoTarifa tipo,
        DateTime periodo)
    {
        var inicioPeriodo = new DateTime(
            periodo.Year,
            periodo.Month,
            1);

        return await db.Tarifas
            .Where(t =>
                t.Tipo == tipo &&
                t.Periodo <= inicioPeriodo)
            .OrderByDescending(t => t.Periodo)
            .FirstOrDefaultAsync();
    }
}
