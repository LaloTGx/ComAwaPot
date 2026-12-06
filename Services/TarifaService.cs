using ComAwaPot.Data;
using ComAwaPot.Models;
using Microsoft.EntityFrameworkCore;

namespace ComAwaPot.Services;

public class TarifaService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public TarifaService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    // Consultar la tarifa aplicable a un tipo y periodo.
    // Se obtiene la última tarifa registrada hasta ese mes.

    public async Task<Tarifa?> ObtenerTarifaAplicableAsync(
        TipoTarifa tipo,
        DateTime periodo)
    {
        using var db = new AppDbContext(_dbOptions);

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

    // Obtener las tarifas aplicables a un periodo.

    public async Task<List<Tarifa>> ObtenerTarifasAplicablesAsync(
        DateTime periodo)
    {
        using var db = new AppDbContext(_dbOptions);

        var inicioPeriodo = new DateTime(
            periodo.Year,
            periodo.Month,
            1);

        var tarifas = new List<Tarifa>();

        foreach (var tipo in Enum.GetValues<TipoTarifa>())
        {
            var tarifa = await db.Tarifas
                .Where(t =>
                    t.Tipo == tipo &&
                    t.Periodo <= inicioPeriodo)
                .OrderByDescending(t => t.Periodo)
                .FirstOrDefaultAsync();

            if (tarifa is not null)
                tarifas.Add(tarifa);
        }

        return tarifas;
    }

    // Registrar cambios de tarifa.
    // Los importes nulos significan que ese tipo no cambia.
    // Las tarifas nuevas entran en vigor el siguiente mes.

    public async Task<List<Tarifa>> RegistrarCambiosAsync(
        decimal? montoDomestica,
        decimal? montoComercial)
    {
        if (!montoDomestica.HasValue &&
            !montoComercial.HasValue)
        {
            throw new InvalidOperationException(
                "Ingresa al menos un importe para registrar un cambio.");
        }

        if (montoDomestica.HasValue &&
            montoDomestica.Value <= 0)
        {
            throw new InvalidOperationException(
                "El importe doméstico debe ser mayor que cero.");
        }

        if (montoComercial.HasValue &&
            montoComercial.Value <= 0)
        {
            throw new InvalidOperationException(
                "El importe comercial debe ser mayor que cero.");
        }

        using var db = new AppDbContext(_dbOptions);

        var inicioVigencia = new DateTime(
            DateTime.Today.Year,
            DateTime.Today.Month,
            1).AddMonths(1);

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var tarifasCreadas = new List<Tarifa>();

        await RegistrarCambioTipoAsync(
            db,
            TipoTarifa.Domestica,
            montoDomestica,
            inicioVigencia,
            tarifasCreadas);

        await RegistrarCambioTipoAsync(
            db,
            TipoTarifa.Comercial,
            montoComercial,
            inicioVigencia,
            tarifasCreadas);

        await db.SaveChangesAsync();

        await transaction.CommitAsync();

        return tarifasCreadas;
    }

    private async Task RegistrarCambioTipoAsync(
        AppDbContext db,
        TipoTarifa tipo,
        decimal? nuevoMonto,
        DateTime inicioVigencia,
        List<Tarifa> tarifasCreadas)
    {
        // Si no se proporcionó un importe, no se modifica este tipo.

        if (!nuevoMonto.HasValue)
            return;

        // Buscar la tarifa más reciente que será aplicable
        // al periodo de vigencia.

        var tarifaAnterior = await db.Tarifas
            .Where(t =>
                t.Tipo == tipo &&
                t.Periodo <= inicioVigencia)
            .OrderByDescending(t => t.Periodo)
            .FirstOrDefaultAsync();

        // Si el importe no cambió, no se crea otro registro.

        if (tarifaAnterior is not null &&
            tarifaAnterior.MontoMensual == nuevoMonto.Value)
        {
            return;
        }

        // No permitir dos tarifas del mismo tipo
        // para el mismo periodo.

        var existe = await db.Tarifas
            .AnyAsync(t =>
                t.Tipo == tipo &&
                t.Periodo == inicioVigencia);

        if (existe)
        {
            throw new InvalidOperationException(
                $"Ya existe una tarifa {tipo} registrada para " +
                $"{inicioVigencia:MMMM yyyy}. " +
                "No se puede registrar otro cambio para ese mismo periodo.");
        }

        var nuevaTarifa = new Tarifa
        {
            Tipo = tipo,
            Periodo = inicioVigencia,
            MontoMensual = nuevoMonto.Value
        };

        db.Tarifas.Add(nuevaTarifa);
        tarifasCreadas.Add(nuevaTarifa);
    }

    // Consultar una tarifa de un periodo exacto.

    public async Task<Tarifa?> ObtenerPorPeriodoAsync(
        TipoTarifa tipo,
        DateTime periodo)
    {
        using var db = new AppDbContext(_dbOptions);

        var inicioPeriodo = new DateTime(
            periodo.Year,
            periodo.Month,
            1);

        return await db.Tarifas
            .FirstOrDefaultAsync(t =>
                t.Tipo == tipo &&
                t.Periodo == inicioPeriodo);
    }

    // Consultar todas las tarifas de un periodo exacto.

    public async Task<List<Tarifa>> ObtenerPorPeriodoAsync(
        DateTime periodo)
    {
        using var db = new AppDbContext(_dbOptions);

        var inicioPeriodo = new DateTime(
            periodo.Year,
            periodo.Month,
            1);

        return await db.Tarifas
            .Where(t => t.Periodo == inicioPeriodo)
            .OrderBy(t => t.Tipo)
            .ToListAsync();
    }

    // Consultar el historial completo.

    public async Task<List<Tarifa>> ObtenerTodasAsync()
    {
        using var db = new AppDbContext(_dbOptions);

        return await db.Tarifas
            .OrderBy(t => t.Periodo)
            .ThenBy(t => t.Tipo)
            .ToListAsync();
    }

    // Preparar mensualidades utilizando las tarifas aplicables.
    // Si el periodo no tiene un registro propio, se crea
    // una referencia histórica con el importe vigente.

    public async Task<ResultadoGeneracionMensualidades>
        PrepararMensualidadesAsync(DateTime periodo)
    {
        using var db = new AppDbContext(_dbOptions);

        var resultado = new ResultadoGeneracionMensualidades();

        var inicioPeriodo = new DateTime(
            periodo.Year,
            periodo.Month,
            1);

        var periodoActual = new DateTime(
            DateTime.Today.Year,
            DateTime.Today.Month,
            1);

        if (inicioPeriodo > periodoActual)
        {
            throw new InvalidOperationException(
                "No puedes preparar mensualidades de periodos futuros.");
        }

        var finPeriodo = inicioPeriodo.AddMonths(1);

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        // Asegurar que exista una tarifa para cada tipo
        // en el periodo que se va a preparar.

        foreach (var tipo in Enum.GetValues<TipoTarifa>())
        {
            var tarifaPeriodo = await db.Tarifas
                .FirstOrDefaultAsync(t =>
                    t.Tipo == tipo &&
                    t.Periodo == inicioPeriodo);

            if (tarifaPeriodo is not null)
                continue;

            // Recuperar la última tarifa anterior o vigente.

            var tarifaAnterior = await db.Tarifas
                .Where(t =>
                    t.Tipo == tipo &&
                    t.Periodo < inicioPeriodo)
                .OrderByDescending(t => t.Periodo)
                .FirstOrDefaultAsync();

            if (tarifaAnterior is null)
            {
                resultado.TiposTarifaFaltantes.Add(tipo);
                continue;
            }

            // Crear una referencia mensual con el importe vigente.

            db.Tarifas.Add(new Tarifa
            {
                Tipo = tipo,
                Periodo = inicioPeriodo,
                MontoMensual = tarifaAnterior.MontoMensual
            });
        }

        // Si falta algún tipo, no se realiza ninguna operación.

        if (resultado.TiposTarifaFaltantes.Count > 0)
            return resultado;

        await db.SaveChangesAsync();

        // Generar las relaciones de mensualidades.

        resultado = await GenerarMensualidadesEnContextoAsync(
            db,
            inicioPeriodo);

        if (resultado.TiposTarifaFaltantes.Count > 0)
            return resultado;

        await db.SaveChangesAsync();

        await transaction.CommitAsync();

        return resultado;
    }

    // Se conserva como método alternativo para mantener
    // compatibilidad con posibles llamadas existentes.

    public async Task<ResultadoGeneracionMensualidades>
        GenerarMensualidadesAsync(DateTime periodo)
    {
        return await PrepararMensualidadesAsync(periodo);
    }

    // Lógica compartida de asignación de mensualidades.

    private async Task<ResultadoGeneracionMensualidades>
        GenerarMensualidadesEnContextoAsync(
            AppDbContext db,
            DateTime inicioPeriodo)
    {
        var resultado = new ResultadoGeneracionMensualidades();

        var finPeriodo = inicioPeriodo.AddMonths(1);

        // Comprobar que estén configurados ambos tipos de tarifa.

        var tiposConfigurados = await db.Tarifas
            .Where(t => t.Periodo == inicioPeriodo)
            .Select(t => t.Tipo)
            .ToListAsync();

        foreach (var tipo in Enum.GetValues<TipoTarifa>())
        {
            if (!tiposConfigurados.Contains(tipo))
            {
                resultado.TiposTarifaFaltantes.Add(tipo);
            }
        }

        if (resultado.TiposTarifaFaltantes.Count > 0)
            return resultado;

        // Obtener tomas registradas antes de finalizar el periodo.

        var tomas = await db.Tomas
            .Where(t => t.FechaRegistro < finPeriodo)
            .ToListAsync();

        foreach (var toma in tomas)
        {
            var inicioEvaluacion = toma.FechaRegistro > inicioPeriodo
                ? toma.FechaRegistro
                : inicioPeriodo;

            var estuvoActiva = await EstuvoActivaDurantePeriodoAsync(
                db,
                toma.TomaId,
                inicioEvaluacion,
                finPeriodo);

            if (!estuvoActiva)
            {
                resultado.TomasNoElegibles++;
                continue;
            }

            // Obtener el historial de tipo de tarifa correspondiente.

            var historialesTipo = await db.HistorialTiposTarifa
                .Where(h =>
                    h.TomaId == toma.TomaId &&
                    h.FechaInicio < finPeriodo &&
                    (h.FechaFin == null || h.FechaFin > inicioPeriodo))
                .OrderByDescending(h => h.FechaInicio)
                .ToListAsync();

            if (historialesTipo.Count == 0)
            {
                resultado.TomasSinHistorialTipoTarifa.Add(
                    toma.TomaId);

                continue;
            }

            var historialTipo = historialesTipo[0];

            // Buscar la tarifa materializada del tipo y periodo.

            var tarifa = await db.Tarifas
                .FirstOrDefaultAsync(t =>
                    t.Tipo == historialTipo.Tipo &&
                    t.Periodo == inicioPeriodo);

            if (tarifa is null)
            {
                resultado.TomasSinTarifa.Add(toma.TomaId);
                resultado.TarifasNoConfiguradas++;

                continue;
            }

            // Evitar asignaciones duplicadas para el mismo periodo.

            var relacionExiste = await db.TarifaTomas
                .AnyAsync(tt =>
                    tt.TomaId == toma.TomaId &&
                    tt.Tarifa.Periodo == inicioPeriodo);

            if (relacionExiste)
                continue;

            db.TarifaTomas.Add(new TarifaToma
            {
                TomaId = toma.TomaId,
                TarifaId = tarifa.TarifaId
            });

            resultado.PeriodosAsignados++;
        }

        return resultado;
    }

    private async Task<bool> EstuvoActivaDurantePeriodoAsync(
        AppDbContext db,
        int tomaId,
        DateTime inicioPeriodo,
        DateTime finPeriodo)
    {
        var historiales = await db.HistorialSituaciones
            .Where(h =>
                h.TomaId == tomaId &&
                h.FechaInicio < finPeriodo &&
                (h.FechaFin == null || h.FechaFin > inicioPeriodo))
            .OrderBy(h => h.FechaInicio)
            .ToListAsync();

        var fechaCubierta = inicioPeriodo;

        foreach (var historial in historiales)
        {
            if (historial.FechaInicio > fechaCubierta)
                return false;

            if (historial.Estado != Situacion.Activa)
                return false;

            var finHistorial = historial.FechaFin ?? finPeriodo;

            if (finHistorial > fechaCubierta)
                fechaCubierta = finHistorial;

            if (fechaCubierta >= finPeriodo)
                return true;
        }

        return false;
    }
}
