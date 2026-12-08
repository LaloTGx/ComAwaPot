using ComAwaPot.Data;
using ComAwaPot.Models;
using Microsoft.EntityFrameworkCore;

namespace ComAwaPot.Services;

public class DashboardService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public DashboardService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    public async Task<DashboardInfo> ObtenerIndicadoresAsync()
    {
        using var db = new AppDbContext(_dbOptions);

        // Excluir tomas en baja definitiva.
        var tomas = await db.Tomas
            .Where(t => t.Estado != Situacion.BajaDefinitiva)
            .Select(t => new
            {
                t.TomaId,
                t.PersonaId
            })
            .ToListAsync();

        var resultado = new DashboardInfo
        {
            TotalTomas = tomas.Count,

            // Una persona cuenta una sola vez,
            // aunque tenga varias tomas.
            TotalPersonas = tomas
                .Select(t => t.PersonaId)
                .Distinct()
                .Count()
        };

        if (tomas.Count == 0)
            return resultado;

        var mensualidadService = new MensualidadService(_dbOptions);

        var periodoActual = new DateTime(
            DateTime.Today.Year,
            DateTime.Today.Month,
            1);

        var personasConAdeudo = new HashSet<int>();
        var personasPendientes = new HashSet<int>();

        foreach (var toma in tomas)
        {
            var mensualidades = await mensualidadService
                .ObtenerMensualidadesPorTomaAsync(toma.TomaId);

            if (mensualidades.Any(m =>
                m.Estado == EstadoPeriodo.Adeudo))
            {
                personasConAdeudo.Add(toma.PersonaId);
            }

            if (mensualidades.Any(m =>
                m.Periodo == periodoActual &&
                m.Estado == EstadoPeriodo.Pendiente))
            {
                personasPendientes.Add(toma.PersonaId);
            }
        }

        resultado.PersonasConAdeudo = personasConAdeudo.Count;
        resultado.PersonasPendientes = personasPendientes.Count;

        return resultado;
    }
}
