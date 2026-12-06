namespace ComAwaPot.Models;

public class HistorialTipoTarifa
{
    public int HistorialTipoTarifaId { get; set; }

    public int TomaId { get; set; }

    public TipoTarifa Tipo { get; set; }

    public DateTime FechaInicio { get; set; }

    public DateTime? FechaFin { get; set; }

    public Toma Toma { get; set; } = null!;
}
