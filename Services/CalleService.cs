using ComAwaPot.Data;
using ComAwaPot.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace ComAwaPot.Services;

public class CalleService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public CalleService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    // Obtener todas las calles
    public async Task<List<Calle>> ObtenerTodasAsync()
    {
        using var db = new AppDbContext(_dbOptions);

        return await db.Calles
            .OrderBy(c => c.Nombre)
            .ToListAsync();
    }

    // Obtener calle por ID
    public async Task<Calle?> ObtenerPorIdAsync(int calleId)
    {
        using var db = new AppDbContext(_dbOptions);

        return await db.Calles
            .FirstOrDefaultAsync(c => c.CalleId == calleId);
    }

    // Crear calle
    public async Task<Calle?> CrearAsync(string nombre)
    {
        using var db = new AppDbContext(_dbOptions);

        nombre = NormalizarNombre(nombre);

        if (string.IsNullOrWhiteSpace(nombre))
            return null;

        // Evitar nombres duplicados, incluso si cambia la capitalización.
        var calles = await db.Calles
            .Select(c => c.Nombre)
            .ToListAsync();

        if (calles.Any(c =>
            string.Equals(c, nombre, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var calle = new Calle
        {
            Nombre = nombre
        };

        db.Calles.Add(calle);

        await db.SaveChangesAsync();

        return calle;
    }

    // Actualizar nombre de calle
    public async Task<bool> ActualizarAsync(int calleId, string nuevoNombre)
    {
        using var db = new AppDbContext(_dbOptions);

        nuevoNombre = NormalizarNombre(nuevoNombre);

        if (string.IsNullOrWhiteSpace(nuevoNombre))
            return false;

        var calle = await db.Calles
            .FirstOrDefaultAsync(c => c.CalleId == calleId);

        if (calle is null)
            return false;

        var nombresExistentes = await db.Calles
            .Where(c => c.CalleId != calleId)
            .Select(c => c.Nombre)
            .ToListAsync();

        if (nombresExistentes.Any(c =>
            string.Equals(
                c,
                nuevoNombre,
                StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        calle.Nombre = nuevoNombre;

        await db.SaveChangesAsync();

        return true;
    }

    // Eliminar Calle
	public async Task<ResultadoEliminarCalle> EliminarAsync(int calleId)
	{
	    using var db = new AppDbContext(_dbOptions);

	    var calle = await db.Calles
	        .FirstOrDefaultAsync(c => c.CalleId == calleId);

	    if (calle is null)
	        return ResultadoEliminarCalle.NoExiste;

	    // Comprobar si existen tomas relacionadas.
	    var tieneTomas = await db.Tomas
	        .AnyAsync(t => t.CalleId == calleId);

	    if (tieneTomas)
	        return ResultadoEliminarCalle.TieneTomasAsociadas;

	    db.Calles.Remove(calle);

	    await db.SaveChangesAsync();

	    return ResultadoEliminarCalle.Eliminada;
	}

    // Obtener cuantas tomas usan la calle
    public async Task<int> ObtenerCantidadTomasAsync(int calleId)
	{
	    using var db = new AppDbContext(_dbOptions);

	    return await db.Tomas
	        .CountAsync(t => t.CalleId == calleId);
	}

    // Normalizar espacios del nombre
    private static string NormalizarNombre(string nombre)
    {
        return Regex.Replace(
            nombre.Trim(),
            @"\s+",
            " ");
    }
}
