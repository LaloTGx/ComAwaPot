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
}
