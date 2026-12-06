namespace ComAwaPot.Models;

public class EstadoPeriodoInfo
{
    public int TomaId { get; set; }

    public DateTime Periodo { get; set; }

    public TipoTarifa TipoTarifa { get; set; }

    public Tarifa Tarifa { get; set; } = null!;

    public decimal Monto { get; set; }

    public EstadoPeriodo Estado { get; set; }

    public bool PuedePagarse => Estado != EstadoPeriodo.Pagado;

    public bool EstaPagado => Estado == EstadoPeriodo.Pagado;
}
