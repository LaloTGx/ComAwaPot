using ComAwaPot.Data;
using ComAwaPot.Models;
using Microsoft.EntityFrameworkCore;

namespace ComAwaPot.Services;

public class PagoService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public PagoService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    // Crear pago de mensualidades.
    public async Task<ResultadoPagoTarifa> CrearPagoTarifaAsync(
        int tomaId,
        DateTime fechaPago,
        List<DateTime> periodos)
    {
        using var db = new AppDbContext(_dbOptions);

        // 1. Verificar que existan periodos seleccionados.
        if (periodos is null || periodos.Count == 0)
        {
            return CrearResultado(ResultadoPago.PeriodosNoSeleccionados);
        }

        // 2. Normalizar los periodos al primer día de cada mes.
        var periodosNormalizados = periodos
            .Select(p => new DateTime(p.Year, p.Month, 1))
            .ToList();

        // 3. Verificar periodos duplicados.
        if (periodosNormalizados.Count !=
            periodosNormalizados.Distinct().Count())
        {
            return CrearResultado(ResultadoPago.PeriodoDuplicado);
        }

        // 4. Ordenar los periodos.
        periodosNormalizados = periodosNormalizados
            .OrderBy(p => p)
            .ToList();

        // 5. Verificar que los periodos sean consecutivos.
        for (int i = 1; i < periodosNormalizados.Count; i++)
        {
            var periodoEsperado = periodosNormalizados[i - 1]
                .AddMonths(1);

            if (periodosNormalizados[i] != periodoEsperado)
            {
                return CrearResultado(
                    ResultadoPago.PeriodosNoConsecutivos);
            }
        }

        // 6. Obtener la toma.
        var toma = await db.Tomas
            .FirstOrDefaultAsync(t => t.TomaId == tomaId);

        if (toma is null)
        {
            return CrearResultado(ResultadoPago.TomaNoExiste);
        }

        // 7. Una toma en baja definitiva no puede recibir pagos.
        if (toma.Estado == Situacion.BajaDefinitiva)
        {
            return CrearResultado(ResultadoPago.TomaBajaDefinitiva);
        }

        var hoy = DateTime.Today;

        var periodoActual = new DateTime(
            hoy.Year,
            hoy.Month,
            1);

        // 8. No permitir periodos de años futuros.
        if (periodosNormalizados.Any(p => p.Year > hoy.Year))
        {
            return CrearResultado(
                ResultadoPago.PeriodoFueraDelAnioActual);
        }

        // 9. Obtener las mensualidades de todos los años
        // desde el registro de la toma hasta el año actual.
        var mensualidadService = new MensualidadService(_dbOptions);

        var todasLasMensualidades = new List<EstadoPeriodoInfo>();

        for (int anio = toma.FechaRegistro.Year;
             anio <= hoy.Year;
             anio++)
        {
            var mensualidadesAnuales = await mensualidadService
                .ObtenerMensualidadesPorTomaYAnioAsync(
                    tomaId,
                    anio);

            todasLasMensualidades.AddRange(mensualidadesAnuales);
        }

        // 10. Verificar que el rango no incluya meses anteriores
		// al registro de la toma.
		var primerPeriodo = new DateTime(
		    toma.FechaRegistro.Year,
		    toma.FechaRegistro.Month,
		    1);

		if (periodosNormalizados.Any(p => p < primerPeriodo))
		{
		    return CrearResultado(ResultadoPago.PeriodoNoElegible);
		}

		// 11. Obtener las mensualidades comprendidas en el rango.
		var mensualidadesSeleccionadas = todasLasMensualidades
		    .Where(m => periodosNormalizados.Contains(m.Periodo))
		    .OrderBy(m => m.Periodo)
		    .ToList();

		// 12. Identificar los meses del rango que no tienen mensualidad.
		var periodosSinMensualidad = periodosNormalizados
		    .Where(periodo => !mensualidadesSeleccionadas
		        .Any(m => m.Periodo == periodo))
		    .ToList();

		// 13. Comprobar que los meses sin mensualidad
		// realmente estuvieron sin actividad.
		foreach (var periodo in periodosSinMensualidad)
		{
		    var inicioEvaluacion = periodo == primerPeriodo
		        ? toma.FechaRegistro
		        : periodo;

		    var finEvaluacion = periodo == periodoActual
		        ? hoy.AddDays(1)
		        : periodo.AddMonths(1);

		    var tuvoActividad = await db.HistorialSituaciones
		        .AnyAsync(h =>
		            h.TomaId == tomaId &&
		            h.Estado == Situacion.Activa &&
		            h.FechaInicio < finEvaluacion &&
		            (h.FechaFin == null ||
		             h.FechaFin > inicioEvaluacion));

		    // Si hubo actividad, debería existir una mensualidad.
		    // Su ausencia indica un periodo no elegible.
		    if (tuvoActividad)
		    {
		        return CrearResultado(ResultadoPago.PeriodoNoElegible);
		    }
		}

		// 14. Si ningún mes del rango genera mensualidad,
		// no existe ningún importe que cobrar.
		if (mensualidadesSeleccionadas.Count == 0)
		{
		    return CrearResultado(ResultadoPago.PeriodoNoElegible);
		}

        // 15. Identificar los adeudos históricos de la toma.
        var adeudosHistoricos = todasLasMensualidades
            .Where(m =>
                m.Estado == EstadoPeriodo.Adeudo &&
                m.Periodo < periodoActual)
            .ToList();

        // 16. Identificar si el rango incluye meses futuros.
        var incluyePeriodosFuturos = periodosNormalizados
            .Any(p => p > periodoActual);

        // 17. No permitir anticipos mientras existan adeudos históricos.
        // Se permite liquidar cualquier cantidad de adeudos,
        // sin exigir que todos estén incluidos en el pago.
        if (adeudosHistoricos.Count > 0 && incluyePeriodosFuturos)
        {
            return CrearResultado(
                ResultadoPago.AdeudosHistoricosPendientes);
        }

		// 18. No permitir anticipos mientras existan adeudos históricos.
		if (adeudosHistoricos.Count > 0 && incluyePeriodosFuturos)
		{
		    return CrearResultado(
		        ResultadoPago.AdeudosHistoricosPendientes);
		}

        // 19. Una toma en baja temporal puede liquidar adeudos
		// y pagar el mes actual, pero no anticipar mensualidades.
		if (toma.Estado == Situacion.BajaTemporal &&
		    incluyePeriodosFuturos)
		{
		    return CrearResultado(
		        ResultadoPago.TomaBajaTemporalNoPermiteAnticipos);
		}

		// 20. Excluir mensualidades que ya están pagadas.
		var mensualidadesPorPagar = mensualidadesSeleccionadas
		    .Where(m => m.Estado != EstadoPeriodo.Pagado)
		    .ToList();

		// Si todas estaban pagadas, no generar otro pago.
		if (mensualidadesPorPagar.Count == 0)
		{
		    return CrearResultado(ResultadoPago.PeriodoYaPagado);
		}

		// 21. Verificar que las mensualidades tengan tarifa.
		if (mensualidadesPorPagar.Any(
		    m => m.Tarifa is null || m.Tarifa.TarifaId <= 0))
		{
		    return CrearResultado(
		        ResultadoPago.SinTarifaConfigurada);
		}

		// 22. Crear el pago con las mensualidades pendientes.
		var pago = new PagoTarifa
		{
		    TomaId = tomaId,
		    FechaPago = fechaPago,
		    MontoTotal = mensualidadesPorPagar.Sum(m => m.Monto)
		};

		// 23. Crear un detalle por cada mensualidad no pagada.
		foreach (var mensualidad in mensualidadesPorPagar)
		{
		    pago.Detalles.Add(new DetallePagoTarifa
		    {
		        TarifaId = mensualidad.Tarifa.TarifaId,
		        Periodo = mensualidad.Periodo,
		        MontoAplicado = mensualidad.Monto
		    });
		}

		// 24. Guardar el pago y sus detalles.
		db.PagosTarifa.Add(pago);

		await db.SaveChangesAsync();

		return new ResultadoPagoTarifa
		{
		    Estado = ResultadoPago.Exitoso,
		    Pago = pago
		};
    }

    // Crear resultado de error.
    private static ResultadoPagoTarifa CrearResultado(
        ResultadoPago estado)
    {
        return new ResultadoPagoTarifa
        {
            Estado = estado
        };
    }

    // Obtener pago por ID.
    public async Task<PagoTarifa?> ObtenerPagoTarifaPorIdAsync(
        int pagoTarifaId)
    {
        using var db = new AppDbContext(_dbOptions);

        return await db.PagosTarifa
            .Include(p => p.Toma)
                .ThenInclude(t => t.Persona)
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Tarifa)
            .FirstOrDefaultAsync(
                p => p.PagoTarifaId == pagoTarifaId);
    }

    // Obtener periodos pagados por toma.
    public async Task<List<DetallePagoTarifa>>
        ObtenerPeriodosPagadosAsync(int tomaId)
    {
        using var db = new AppDbContext(_dbOptions);

        return await db.DetallesPagoTarifa
            .Where(d => d.PagoTarifa.TomaId == tomaId)
            .Include(d => d.Tarifa)
            .OrderBy(d => d.Periodo)
            .ToListAsync();
    }

    // Obtener estado de los periodos para una toma.
    public async Task<List<EstadoPeriodoInfo>>
        ObtenerEstadoPeriodosAsync(int tomaId)
    {
        var mensualidadService = new MensualidadService(_dbOptions);

        return await mensualidadService
            .ObtenerMensualidadesPorTomaAsync(tomaId);
    }
}
