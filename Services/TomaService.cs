using ComAwaPot.Data;
using ComAwaPot.Models;
using Microsoft.EntityFrameworkCore;

namespace ComAwaPot.Services;

public class TomaService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public TomaService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    // Crear toma
	public async Task<Toma?> CrearAsync(
	    Toma toma,
	    DateTime? fechaInicioSituacion = null)
	{
	    using var db = new AppDbContext(_dbOptions);

	    var personaExiste = await db.Personas
	        .AnyAsync(p => p.PersonaId == toma.PersonaId);

	    if (!personaExiste)
	        return null;

	    var contratoExiste = await db.Tomas
	        .AnyAsync(t => t.NumeroContrato == toma.NumeroContrato);

	    if (contratoExiste)
	        return null;

	    // Validar que la calle exista en el catálogo.
	    if (!toma.CalleId.HasValue)
	        return null;

	    var calle = await db.Calles
	        .FirstOrDefaultAsync(c => c.CalleId == toma.CalleId.Value);

	    if (calle is null)
	        return null;

	    // Mantener sincronizado el campo antiguo.
	    toma.Calle = calle.Nombre;

	    toma.FechaRegistro = DateTime.Today;

	    db.Tomas.Add(toma);

	    db.HistorialTiposTarifa.Add(new HistorialTipoTarifa
	    {
	        Toma = toma,
	        Tipo = toma.TipoTarifa,
	        FechaInicio = toma.FechaRegistro,
	        FechaFin = null
	    });

	    db.HistorialSituaciones.Add(new HistorialSituacion
	    {
	        Toma = toma,
	        Estado = toma.Estado,
	        FechaInicio = fechaInicioSituacion ?? DateTime.Today,
	        FechaFin = null
	    });

	    await db.SaveChangesAsync();

	    return toma;
	}

    // Obtener siguiente numero
    public async Task<int> ObtenerSiguienteNumeroContratoAsync()
	{
	    using var db = new AppDbContext(_dbOptions);

	    var ultimoContrato = await db.Tomas
	        .Select(t => (int?)t.NumeroContrato)
	        .MaxAsync();

	    return (ultimoContrato ?? 0) + 1;
	}

    // Obtener toma por ID
    public async Task<Toma?> ObtenerPorIdAsync(int tomaId)
	{
	    using var db = new AppDbContext(_dbOptions);

	    return await db.Tomas
	        .Include(t => t.Persona)
	        .Include(t => t.CalleCatalogo)
	        .FirstOrDefaultAsync(t => t.TomaId == tomaId);
	}

    // Obtener toma por contrato
    public async Task<Toma?> ObtenerPorContratoAsync(int numeroContrato)
	{
	    using var db = new AppDbContext(_dbOptions);

	    return await db.Tomas
	        .Include(t => t.Persona)
	        .Include(t => t.CalleCatalogo)
	        .FirstOrDefaultAsync(
	            t => t.NumeroContrato == numeroContrato);
	}

    // Obtener todas las tomas
    public async Task<List<Toma>> ObtenerTodasAsync()
	{
	    using var db = new AppDbContext(_dbOptions);

	    return await db.Tomas
	        .Include(t => t.Persona)
	        .Include(t => t.CalleCatalogo)
	        .OrderBy(t => t.NumeroContrato)
	        .ToListAsync();
	}

    // Obtener tomas por persona
    public async Task<List<Toma>> ObtenerPorPersonaAsync(int personaId)
	{
	    using var db = new AppDbContext(_dbOptions);

	    return await db.Tomas
	        .Include(t => t.Persona)
	        .Include(t => t.CalleCatalogo)
	        .Where(t => t.PersonaId == personaId)
	        .OrderBy(t => t.NumeroContrato)
	        .ToListAsync();
	}

    // Actualizar toma
	public async Task<bool> ActualizarAsync(Toma toma)
	{
	    using var db = new AppDbContext(_dbOptions);

	    await using var transaction =
	        await db.Database.BeginTransactionAsync();

	    var tomaExistente = await db.Tomas
	        .FirstOrDefaultAsync(t => t.TomaId == toma.TomaId);

	    if (tomaExistente is null)
	        return false;

	    var contratoExiste = await db.Tomas
	        .AnyAsync(t =>
	            t.NumeroContrato == toma.NumeroContrato &&
	            t.TomaId != toma.TomaId);

	    if (contratoExiste)
	        return false;

	    // Validar calle.
	    if (!toma.CalleId.HasValue)
	        return false;

	    var calle = await db.Calles
	        .FirstOrDefaultAsync(c => c.CalleId == toma.CalleId.Value);

	    if (calle is null)
	        return false;

	    var historialActualizado =
	        await ActualizarHistorialTipoTarifaAsync(
	            db,
	            tomaExistente,
	            toma.TipoTarifa);

	    if (!historialActualizado)
	        return false;

	    tomaExistente.NumeroContrato = toma.NumeroContrato;
	    tomaExistente.CalleId = calle.CalleId;
	    tomaExistente.Calle = calle.Nombre;
	    tomaExistente.NumExt = toma.NumExt;

	    await db.SaveChangesAsync();
	    await transaction.CommitAsync();

	    return true;
	}

    // Actualizar todos los datos de una toma y su situación
	public async Task<bool> ActualizarCompletaAsync(
	    Toma toma,
	    Situacion nuevoEstado,
	    DateTime fechaInicio)
	{
	    using var db = new AppDbContext(_dbOptions);

	    await using var transaction =
	        await db.Database.BeginTransactionAsync();

	    var tomaExistente = await db.Tomas
	        .FirstOrDefaultAsync(t => t.TomaId == toma.TomaId);

	    if (tomaExistente is null)
	        return false;

	    if (toma.NumeroContrato <= 0 ||
	        !toma.CalleId.HasValue ||
	        toma.NumExt <= 0)
	        return false;

	    var contratoExiste = await db.Tomas
	        .AnyAsync(t =>
	            t.NumeroContrato == toma.NumeroContrato &&
	            t.TomaId != toma.TomaId);

	    if (contratoExiste)
	        return false;

	    // Validar calle.
	    var calle = await db.Calles
	        .FirstOrDefaultAsync(c => c.CalleId == toma.CalleId.Value);

	    if (calle is null)
	        return false;

	    var historialTipoActualizado =
	        await ActualizarHistorialTipoTarifaAsync(
	            db,
	            tomaExistente,
	            toma.TipoTarifa);

	    if (!historialTipoActualizado)
	        return false;

	    if (tomaExistente.Estado != nuevoEstado)
	    {
	        var historialActual = await db.HistorialSituaciones
	            .FirstOrDefaultAsync(h =>
	                h.TomaId == toma.TomaId &&
	                h.FechaFin == null);

	        if (historialActual is null)
	            return false;

	        if (!EsCambioSituacionValido(
	            tomaExistente.Estado,
	            nuevoEstado,
	            fechaInicio,
	            historialActual.FechaInicio))
	            return false;

	        historialActual.FechaFin = fechaInicio;

	        db.HistorialSituaciones.Add(new HistorialSituacion
	        {
	            TomaId = toma.TomaId,
	            Estado = nuevoEstado,
	            FechaInicio = fechaInicio,
	            FechaFin = null
	        });

	        tomaExistente.Estado = nuevoEstado;
	    }

	    tomaExistente.NumeroContrato = toma.NumeroContrato;

	    // Actualizar la relación con el catálogo.
	    tomaExistente.CalleId = calle.CalleId;
	    tomaExistente.Calle = calle.Nombre;

	    tomaExistente.NumExt = toma.NumExt;

	    await db.SaveChangesAsync();
	    await transaction.CommitAsync();

	    return true;
	}

    // Cambiar situación
    public async Task<HistorialSituacion?> CambiarSituacionAsync(
        int tomaId,
        Situacion nuevoEstado,
        DateTime fechaInicio)
    {
        using var db = new AppDbContext(_dbOptions);

        var toma = await db.Tomas
            .FirstOrDefaultAsync(t => t.TomaId == tomaId);

        if (toma is null)
        {
            return null;
        }

        // No crear historial si la situación no cambia
        if (toma.Estado == nuevoEstado)
        {
            return null;
        }

        // Obtener el historial actual
        var historialActual = await db.HistorialSituaciones
            .FirstOrDefaultAsync(h =>
                h.TomaId == tomaId &&
                h.FechaFin == null
            );

        if (historialActual is null)
        {
            return null;
        }

        if (!EsCambioSituacionValido(
		    toma.Estado,
		    nuevoEstado,
		    fechaInicio,
		    historialActual.FechaInicio))
		{
		    return null;
		}

        // Cerrar situación anterior
        historialActual.FechaFin = fechaInicio;

        // Crear nueva situación
        var nuevoHistorial = new HistorialSituacion
        {
            TomaId = tomaId,
            Estado = nuevoEstado,
            FechaInicio = fechaInicio,
            FechaFin = null
        };

        // Actualizar situación actual de la toma
        toma.Estado = nuevoEstado;

        db.HistorialSituaciones.Add(nuevoHistorial);

        await db.SaveChangesAsync();

        return nuevoHistorial;
    }


	private async Task<bool> ActualizarHistorialTipoTarifaAsync(
	    AppDbContext db,
	    Toma toma,
	    TipoTarifa nuevoTipo)
	{
	    // Si no cambia el tipo, no modificar el historial.
	    if (toma.TipoTarifa == nuevoTipo)
	    {
	        return true;
	    }

	    // El cambio entra en vigor el primer día del próximo mes.
	    var fechaVigencia = new DateTime(
	        DateTime.Today.Year,
	        DateTime.Today.Month,
	        1
	    ).AddMonths(1);

	    // Obtener el tipo vigente o el cambio programado.
	    var historialActual = await db.HistorialTiposTarifa
	        .FirstOrDefaultAsync(h =>
	            h.TomaId == toma.TomaId &&
	            h.FechaFin == null);

	    if (historialActual is null)
	    {
	        return false;
	    }

	    // Si ya existe un cambio programado para el próximo mes,
	    // modificarlo en lugar de crear otro.
	    if (historialActual.FechaInicio >= fechaVigencia)
	    {
	        var historialAnterior = await db.HistorialTiposTarifa
	            .FirstOrDefaultAsync(h =>
	                h.TomaId == toma.TomaId &&
	                h.FechaFin == historialActual.FechaInicio);

	        if (historialAnterior is null)
	        {
	            return false;
	        }

	        // Si se vuelve al tipo anterior, cancelar el cambio programado.
	        if (historialAnterior.Tipo == nuevoTipo)
	        {
	            historialAnterior.FechaFin = null;
	            db.HistorialTiposTarifa.Remove(historialActual);
	        }
	        else
	        {
	            historialActual.Tipo = nuevoTipo;
	        }
	    }
	    else
	    {
	        // Cerrar el historial anterior.
	        historialActual.FechaFin = fechaVigencia;

	        // Registrar el nuevo tipo.
	        db.HistorialTiposTarifa.Add(new HistorialTipoTarifa
	        {
	            TomaId = toma.TomaId,
	            Tipo = nuevoTipo,
	            FechaInicio = fechaVigencia,
	            FechaFin = null
	        });
	    }

	    // Actualizar el tipo actual de la toma.
	    toma.TipoTarifa = nuevoTipo;

	    return true;
	}

    private static bool EsCambioSituacionValido(
	    Situacion estadoActual,
	    Situacion nuevoEstado,
	    DateTime fechaInicio,
	    DateTime? fechaInicioActual)
	{
	    // No permitir reactivar una toma con baja definitiva.
	    if (estadoActual == Situacion.BajaDefinitiva &&
	        nuevoEstado != Situacion.BajaDefinitiva)
	    {
	        return false;
	    }

	    // No permitir fechas anteriores al inicio de la situación actual.
	    if (fechaInicioActual.HasValue &&
	        fechaInicio < fechaInicioActual.Value)
	    {
	        return false;
	    }

	    return true;
	}

    // Eliminar toma
	public async Task<ResultadoEliminarToma> EliminarAsync(int tomaId)
	{
	    using var db = new AppDbContext(_dbOptions);

	    await using var transaction =
	        await db.Database.BeginTransactionAsync();

	    try
	    {
	        var toma = await db.Tomas
	            .FirstOrDefaultAsync(t => t.TomaId == tomaId);

	        if (toma is null)
	            return ResultadoEliminarToma.TomaNoExiste;

	        // Solo permitir eliminar tomas en baja definitiva.
	        if (toma.Estado != Situacion.BajaDefinitiva)
	        {
	            return ResultadoEliminarToma
	                .TomaNoEstaEnBajaDefinitiva;
	        }

	        // No eliminar tomas con pagos registrados.
	        var tienePagos = await db.PagosTarifa
	            .AnyAsync(p => p.TomaId == tomaId);

	        if (tienePagos)
	            return ResultadoEliminarToma.TienePagosRegistrados;

	        // Comprobar relaciones financieras adicionales.
	        var tieneMovimientos = await db.DetallesPagoTarifa
	            .AnyAsync(d => d.PagoTarifa.TomaId == tomaId);

	        if (tieneMovimientos)
	        {
	            return ResultadoEliminarToma
	                .TieneMovimientosRelacionados;
	        }

	        // Eliminar asignaciones de tarifas de la toma.
	        var tarifasToma = await db.TarifaTomas
	            .Where(tt => tt.TomaId == tomaId)
	            .ToListAsync();

	        db.TarifaTomas.RemoveRange(tarifasToma);

	        // Eliminar historial de situaciones.
	        var historialesSituacion = await db.HistorialSituaciones
	            .Where(h => h.TomaId == tomaId)
	            .ToListAsync();

	        db.HistorialSituaciones.RemoveRange(historialesSituacion);

	        // Eliminar historial de tipos de tarifa.
	        var historialesTipo = await db.HistorialTiposTarifa
	            .Where(h => h.TomaId == tomaId)
	            .ToListAsync();

	        db.HistorialTiposTarifa.RemoveRange(historialesTipo);

	        // Eliminar la toma.
	        db.Tomas.Remove(toma);

	        await db.SaveChangesAsync();
	        await transaction.CommitAsync();

	        return ResultadoEliminarToma.Eliminada;
	    }
	    catch
	    {
	        await transaction.RollbackAsync();
	        return ResultadoEliminarToma.Error;
	    }
	}

}
