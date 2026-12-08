using System.Collections.ObjectModel;
using ComAwaPot.Models;
using ComAwaPot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComAwaPot.ViewModels;

public partial class PagoViewModel : ObservableObject
{
    private readonly MensualidadService _mensualidadService;
    private readonly PagoService _pagoService;

    [ObservableProperty]
    private Toma? tomaActual;

    // Historial completo de mensualidades.
    public ObservableCollection<EstadoPeriodoInfo> Mensualidades { get; }
        = [];

    // Mensualidades comprendidas en el rango seleccionado.
    public ObservableCollection<EstadoPeriodoInfo> MensualidadesEnRango { get; }
        = [];

    // Mes inicial y final.
    [ObservableProperty]
    private EstadoPeriodoInfo? periodoInicialSeleccionado;

    [ObservableProperty]
    private EstadoPeriodoInfo? periodoFinalSeleccionado;

    // Información calculada del rango.
    [ObservableProperty]
    private decimal totalSeleccionado;

    [ObservableProperty]
    private bool rangoCompleto;

    // Modal de confirmación.
    [ObservableProperty]
    private bool mostrandoDetallesPago;

    [ObservableProperty]
    private string mensajeError = string.Empty;

    [ObservableProperty]
    private bool procesandoPago;

    // Solicitar cierre del historial.
    public event Func<Task>? SolicitarCerrar;

    // Periodos que se enviarán al servicio.
    private readonly List<DateTime> _periodosDelRango = [];

    // Habilitar confirmación únicamente con un rango válido.
    public bool PuedeConfirmarPago =>
        RangoCompleto &&
        _periodosDelRango.Count > 0 &&
        TotalSeleccionado > 0 &&
        !ProcesandoPago;

    public PagoViewModel(
        MensualidadService mensualidadService,
        PagoService pagoService)
    {
        _mensualidadService = mensualidadService;
        _pagoService = pagoService;
    }

    // Cargar mensualidades de todos los años hasta el actual.
    public async Task CargarMensualidadesAsync(Toma toma)
    {
        TomaActual = toma;

        Mensualidades.Clear();
        MensualidadesEnRango.Clear();

        PeriodoInicialSeleccionado = null;
        PeriodoFinalSeleccionado = null;

        TotalSeleccionado = 0;
        RangoCompleto = false;

        _periodosDelRango.Clear();

        var anioActual = DateTime.Today.Year;

        for (int anio = toma.FechaRegistro.Year;
             anio <= anioActual;
             anio++)
        {
            var mensualidadesAnuales = await _mensualidadService
                .ObtenerMensualidadesPorTomaYAnioAsync(
                    toma.TomaId,
                    anio);

            foreach (var mensualidad in mensualidadesAnuales)
            {
                Mensualidades.Add(mensualidad);
            }
        }

        OnPropertyChanged(nameof(PuedeConfirmarPago));
    }

    // Actualizar rango cuando cambia el mes inicial.
    partial void OnPeriodoInicialSeleccionadoChanged(
        EstadoPeriodoInfo? value)
    {
        ActualizarRangoSeleccionado();
    }

    // Actualizar rango cuando cambia el mes final.
    partial void OnPeriodoFinalSeleccionadoChanged(
        EstadoPeriodoInfo? value)
    {
        ActualizarRangoSeleccionado();
    }


	// Actualizar el rango y calcular su importe.
	private void ActualizarRangoSeleccionado()
	{
	    MensualidadesEnRango.Clear();
	    _periodosDelRango.Clear();

	    TotalSeleccionado = 0;
	    RangoCompleto = false;
	    MensajeError = string.Empty;

	    if (PeriodoInicialSeleccionado is null ||
	        PeriodoFinalSeleccionado is null)
	    {
	        OnPropertyChanged(nameof(PuedeConfirmarPago));
	        return;
	    }

	    var inicio = PeriodoInicialSeleccionado.Periodo;
	    var fin = PeriodoFinalSeleccionado.Periodo;

	    if (fin < inicio)
	    {
	        MensajeError =
	            "El mes final no puede ser anterior al mes inicial.";

	        OnPropertyChanged(nameof(PuedeConfirmarPago));
	        return;
	    }

	    // Recorrer todos los meses del rango.
	    var periodo = inicio;

	    while (periodo <= fin)
	    {
	        // Todos los meses forman parte del rango,
	        // incluso aquellos que no generan mensualidad.
	        _periodosDelRango.Add(periodo);

	        var mensualidad = Mensualidades.FirstOrDefault(
	            m => m.Periodo == periodo);

	        // Agregar únicamente los meses que generan cobro.
	        if (mensualidad is not null)
	        {
	            MensualidadesEnRango.Add(mensualidad);
	        }

	        periodo = periodo.AddMonths(1);
	    }

	    // El rango es válido estructuralmente si contiene
	    // al menos una mensualidad cobrable.
	    RangoCompleto = MensualidadesEnRango.Count > 0;

	    // Sumar únicamente mensualidades que no estén pagadas.
	    TotalSeleccionado = MensualidadesEnRango
	        .Where(m => m.Estado != EstadoPeriodo.Pagado)
	        .Sum(m => m.Monto);

	    if (!RangoCompleto)
	    {
	        MensajeError =
	            "El rango no contiene mensualidades para cobrar.";
	    }

	    OnPropertyChanged(nameof(PuedeConfirmarPago));
	}

    // Abrir modal de confirmación.
    [RelayCommand]
    private void PagarRango()
    {
        if (TomaActual is null ||
            !PuedeConfirmarPago ||
            ProcesandoPago)
        {
            return;
        }

        MensajeError = string.Empty;
        MostrandoDetallesPago = true;
    }

    // Abrir el modal para pagar una sola mensualidad.
    [RelayCommand]
    private void PagarMensualidad(EstadoPeriodoInfo? mensualidad)
    {
        if (TomaActual is null ||
            mensualidad is null ||
            mensualidad.Estado == EstadoPeriodo.Pagado ||
            ProcesandoPago)
        {
            return;
        }

        // Establecer el mismo mes como inicio y final.
        PeriodoInicialSeleccionado = mensualidad;
        PeriodoFinalSeleccionado = mensualidad;

        if (!PuedeConfirmarPago)
            return;

        MensajeError = string.Empty;
        MostrandoDetallesPago = true;
    }

    // Cancelar confirmación.
    [RelayCommand]
    private void CancelarPago()
    {
        if (ProcesandoPago)
            return;

        MostrandoDetallesPago = false;
        MensajeError = string.Empty;
    }

    // Confirmar y registrar el pago.
    [RelayCommand]
    private async Task ConfirmarPago()
    {
        if (TomaActual is null ||
            !PuedeConfirmarPago ||
            ProcesandoPago)
        {
            return;
        }

        ProcesandoPago = true;
        MensajeError = string.Empty;

        OnPropertyChanged(nameof(PuedeConfirmarPago));

        try
        {
            var resultado = await _pagoService.CrearPagoTarifaAsync(
                TomaActual.TomaId,
                DateTime.Today,
                _periodosDelRango.ToList());

            if (!resultado.Exitoso)
            {
                MensajeError = ObtenerMensajeError(resultado.Estado);
                return;
            }

            MostrandoDetallesPago = false;

            // Recargar historial después del pago.
            await CargarMensualidadesAsync(TomaActual);
        }
        catch (Exception)
        {
            MensajeError =
                "Ocurrió un error al registrar el pago. Intenta nuevamente.";
        }
        finally
        {
            ProcesandoPago = false;
            OnPropertyChanged(nameof(PuedeConfirmarPago));
        }
    }

    // Traducir resultados del servicio.
    private static string ObtenerMensajeError(ResultadoPago estado)
    {
        return estado switch
        {
            ResultadoPago.TomaNoExiste =>
                "La toma ya no existe.",

            ResultadoPago.PeriodosNoSeleccionados =>
                "No se seleccionó ningún periodo.",

            ResultadoPago.PeriodoNoElegible =>
                "Uno o varios meses del rango no son elegibles para pago.",

            ResultadoPago.PeriodoDuplicado =>
                "Hay periodos duplicados en la selección.",

            ResultadoPago.PeriodoYaPagado =>
                "Todas las mensualidades seleccionadas ya están pagadas.",

            ResultadoPago.SinTarifaConfigurada =>
                "No existe una tarifa configurada para una o varias mensualidades.",

            ResultadoPago.PeriodosNoConsecutivos =>
                "Los periodos seleccionados deben ser consecutivos.",

            ResultadoPago.TomaBajaDefinitiva =>
                "No se pueden registrar pagos para una toma en baja definitiva.",

            ResultadoPago.TomaBajaTemporalNoPermiteAnticipos =>
                "Una toma en baja temporal no puede realizar pagos anticipados.",

            ResultadoPago.AdeudosHistoricosPendientes =>
                "No puedes realizar pagos anticipados mientras tengas adeudos históricos pendientes.",

            ResultadoPago.PeriodoFueraDelAnioActual =>
                "No se pueden realizar pagos de años futuros.",

            _ =>
                "No fue posible registrar el pago."
        };
    }

    // Cerrar historial.
    [RelayCommand]
    private async Task Cerrar()
    {
        if (MostrandoDetallesPago)
        {
            CancelarPago();
            return;
        }

        if (SolicitarCerrar is not null)
            await SolicitarCerrar();
    }
}
