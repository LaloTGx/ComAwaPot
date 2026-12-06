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

        // Verificar que se hayan seleccionado periodos.
        if (periodos is null || periodos.Count == 0)
        {
            return new ResultadoPagoTarifa
            {
                Estado = ResultadoPago.PeriodosNoSeleccionados
            };
        }

        // Normalizar los periodos al primer día de cada mes.
        var periodosNormalizados = periodos
            .Select(p => new DateTime(p.Year, p.Month, 1))
            .ToList();

        // Verificar periodos duplicados.
        if (periodosNormalizados.Count !=
            periodosNormalizados.Distinct().Count())
        {
            return new ResultadoPagoTarifa
            {
                Estado = ResultadoPago.PeriodoDuplicado
            };
        }

        // Verificar que la toma exista.
        var tomaExiste = await db.Tomas
            .AnyAsync(t => t.TomaId == tomaId);

        if (!tomaExiste)
        {
            return new ResultadoPagoTarifa
            {
                Estado = ResultadoPago.TomaNoExiste
            };
        }

        // Obtener las mensualidades calculadas para la toma.
        var mensualidadService = new MensualidadService(_dbOptions);

        var mensualidades = await mensualidadService
            .ObtenerMensualidadesPorTomaAsync(tomaId);

        // Buscar los periodos seleccionados.
        var mensualidadesSeleccionadas = mensualidades
            .Where(m => periodosNormalizados.Contains(m.Periodo))
            .ToList();

        // Verificar que todos los periodos sean elegibles.
        if (mensualidadesSeleccionadas.Count !=
            periodosNormalizados.Count)
        {
            return new ResultadoPagoTarifa
            {
                Estado = ResultadoPago.PeriodoNoElegible
            };
        }

        // Verificar que ningún periodo esté pagado.
        if (mensualidadesSeleccionadas.Any(
            m => m.Estado == EstadoPeriodo.Pagado))
        {
            return new ResultadoPagoTarifa
            {
                Estado = ResultadoPago.PeriodoYaPagado
            };
        }

        // Verificar que los periodos tengan una tarifa válida.
        if (mensualidadesSeleccionadas.Any(
            m => m.Tarifa is null || m.Tarifa.TarifaId <= 0))
        {
            return new ResultadoPagoTarifa
            {
                Estado = ResultadoPago.SinTarifaConfigurada
            };
        }

        // Crear el pago.
        var pago = new PagoTarifa
        {
            TomaId = tomaId,
            FechaPago = fechaPago,
            MontoTotal = mensualidadesSeleccionadas
                .Sum(m => m.Monto)
        };

        // Crear un detalle por cada mensualidad.
        foreach (var mensualidad in mensualidadesSeleccionadas)
        {
            pago.Detalles.Add(new DetallePagoTarifa
            {
                TarifaId = mensualidad.Tarifa.TarifaId,
                Periodo = mensualidad.Periodo,
                MontoAplicado = mensualidad.Monto
            });
        }

        // Guardar el pago y sus detalles.
        db.PagosTarifa.Add(pago);

        await db.SaveChangesAsync();

        return new ResultadoPagoTarifa
        {
            Estado = ResultadoPago.Exitoso,
            Pago = pago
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
