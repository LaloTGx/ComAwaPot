namespace ComAwaPot.Models;

public class ResultadoGeneracionMensualidades
{
    public int PeriodosAsignados { get; set; }

    public int TomasNoElegibles { get; set; }

    public int TarifasNoConfiguradas { get; set; }

    public List<int> TomasSinTarifa { get; set; } = new();

    public List<int> TomasSinHistorialTipoTarifa { get; set; } = new();

    public List<TipoTarifa> TiposTarifaFaltantes { get; set; } = new();
}
