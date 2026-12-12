using ComAwaPot.Data;
using ComAwaPot.Models;
using Microsoft.EntityFrameworkCore;

namespace ComAwaPot.Services;

public class PersonaService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public PersonaService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    public async Task<List<Persona>> ObtenerTodasAsync()
    {
        using var db = new AppDbContext(_dbOptions);

        return await db.Personas
            .Include(p => p.Tomas)
            .OrderBy(p => p.Nombre)
            .ToListAsync();
    }

    public async Task<Persona?> ObtenerPorIdAsync(int personaId)
	{
	    using var db = new AppDbContext(_dbOptions);

	    return await db.Personas
	        .Include(p => p.Tomas)
	            .ThenInclude(t => t.CalleCatalogo)
	        .FirstOrDefaultAsync(p => p.PersonaId == personaId);
	}

    public async Task<Persona> CrearAsync(Persona persona)
    {
        using var db = new AppDbContext(_dbOptions);

        db.Personas.Add(persona);
        await db.SaveChangesAsync();

        return persona;
    }

    public async Task<bool> CrearConPrimeraTomaAsync(
	    Persona persona,
	    Toma toma)
	{
	    using var db = new AppDbContext(_dbOptions);

	    var contratoExiste = await db.Tomas
	        .AnyAsync(t => t.NumeroContrato == toma.NumeroContrato);

	    if (contratoExiste)
	    {
	        return false;
	    }

	    // Registrar la fecha de alta de la toma.
	    toma.FechaRegistro = DateTime.Today;

	    persona.Tomas.Add(toma);
	    db.Personas.Add(persona);

	    // Crear el historial inicial de situación.
	    db.HistorialSituaciones.Add(new HistorialSituacion
	    {
	        Toma = toma,
	        Estado = toma.Estado,
	        FechaInicio = toma.FechaRegistro,
	        FechaFin = null
	    });

	    // Crear el historial inicial de tipo de tarifa.
	    db.HistorialTiposTarifa.Add(new HistorialTipoTarifa
	    {
	        Toma = toma,
	        Tipo = toma.TipoTarifa,
	        FechaInicio = toma.FechaRegistro,
	        FechaFin = null
	    });

	    await db.SaveChangesAsync();

	    return true;
	}

    public async Task ActualizarAsync(Persona persona)
    {
        using var db = new AppDbContext(_dbOptions);

        db.Personas.Update(persona);
        await db.SaveChangesAsync();
    }


	public async Task<ResultadoEliminarPersona> EliminarAsync(int personaId)
	{
	    using var db = new AppDbContext(_dbOptions);

	    await using var transaction =
	        await db.Database.BeginTransactionAsync();

	    try
	    {
	        // Obtener la persona junto con todas sus tomas.
	        var persona = await db.Personas
	            .Include(p => p.Tomas)
	            .FirstOrDefaultAsync(p => p.PersonaId == personaId);

	        if (persona is null)
	        {
	            return ResultadoEliminarPersona.PersonaNoExiste;
	        }

	        var tomas = persona.Tomas.ToList();

	        // No permitir eliminar personas con tomas activas.
	        if (tomas.Any(t => t.Estado == Situacion.Activa))
	        {
	            return ResultadoEliminarPersona.TieneTomasActivas;
	        }

	        // No permitir eliminar personas con tomas en baja temporal.
	        if (tomas.Any(t => t.Estado == Situacion.BajaTemporal))
	        {
	            return ResultadoEliminarPersona.TieneTomasEnBajaTemporal;
	        }

	        // Si existen tomas, todas deben estar en baja definitiva.
	        var tomasIds = tomas
	            .Select(t => t.TomaId)
	            .ToList();

	        if (tomasIds.Count > 0)
	        {
	            // Obtener los pagos asociados a todas las tomas.
	            var pagos = await db.PagosTarifa
	                .Where(p => tomasIds.Contains(p.TomaId))
	                .ToListAsync();

	            var pagosIds = pagos
	                .Select(p => p.PagoTarifaId)
	                .ToList();

	            // Eliminar primero los detalles de los pagos.
	            if (pagosIds.Count > 0)
	            {
	                var detalles = await db.DetallesPagoTarifa
	                    .Where(d => pagosIds.Contains(d.PagoTarifaId))
	                    .ToListAsync();

	                db.DetallesPagoTarifa.RemoveRange(detalles);
	            }

	            // Eliminar los pagos.
	            db.PagosTarifa.RemoveRange(pagos);

	            // Eliminar las asignaciones de tarifas.
	            var tarifasToma = await db.TarifaTomas
	                .Where(tt => tomasIds.Contains(tt.TomaId))
	                .ToListAsync();

	            db.TarifaTomas.RemoveRange(tarifasToma);

	            // Eliminar el historial de situaciones.
	            var historialesSituacion = await db.HistorialSituaciones
	                .Where(h => tomasIds.Contains(h.TomaId))
	                .ToListAsync();

	            db.HistorialSituaciones.RemoveRange(historialesSituacion);

	            // Eliminar el historial de tipos de tarifa.
	            var historialesTipo = await db.HistorialTiposTarifa
	                .Where(h => tomasIds.Contains(h.TomaId))
	                .ToListAsync();

	            db.HistorialTiposTarifa.RemoveRange(historialesTipo);

	            // Eliminar todas las tomas de la persona.
	            db.Tomas.RemoveRange(tomas);
	        }

	        // Eliminar finalmente a la persona.
	        db.Personas.Remove(persona);

	        await db.SaveChangesAsync();
	        await transaction.CommitAsync();

	        return ResultadoEliminarPersona.Eliminada;
	    }
	    catch
	    {
	        await transaction.RollbackAsync();

	        return ResultadoEliminarPersona.Error;
	    }
	}

}
