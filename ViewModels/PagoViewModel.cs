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

    // Toma cuyo historial estamos consultando.
    [ObservableProperty]
    private Toma? tomaActual;

    // Mensualidades correspondientes a la toma.
    public ObservableCollection<EstadoPeriodoInfo> Mensualidades { get; }
        = [];

    // Mensualidad seleccionada para pagar.
    [ObservableProperty]
    private EstadoPeriodoInfo? mensualidadSeleccionada;

    // Control del segundo modal.
    [ObservableProperty]
    private bool mostrandoDetallesPago;

    // Mensajes de validación o error.
    [ObservableProperty]
    private string mensajeError = string.Empty;

    // Evitar múltiples solicitudes simultáneas.
    [ObservableProperty]
    private bool procesandoPago;

    // Solicitar cierre del historial.
    public event Func<Task>? SolicitarCerrar;

    public PagoViewModel(
        MensualidadService mensualidadService,
        PagoService pagoService)
    {
        _mensualidadService = mensualidadService;
        _pagoService = pagoService;
    }

    // Cargar historial de mensualidades de una toma.
    public async Task CargarMensualidadesAsync(Toma toma)
    {
        TomaActual = toma;

        Mensualidades.Clear();

        var mensualidades = await _mensualidadService
            .ObtenerMensualidadesPorTomaAsync(toma.TomaId);

        foreach (var mensualidad in mensualidades)
        {
            Mensualidades.Add(mensualidad);
        }
    }

    // Solicitar el pago de una mensualidad.
    [RelayCommand]
    private void Pagar(EstadoPeriodoInfo mensualidad)
    {
        if (TomaActual is null ||
            mensualidad.Estado == EstadoPeriodo.Pagado ||
            ProcesandoPago)
        {
            return;
        }

        MensualidadSeleccionada = mensualidad;
        MensajeError = string.Empty;
        MostrandoDetallesPago = true;
    }

    // Cancelar la confirmación del pago.
    [RelayCommand]
    private void CancelarPago()
    {
        if (ProcesandoPago)
            return;

        MostrandoDetallesPago = false;
        MensualidadSeleccionada = null;
        MensajeError = string.Empty;
    }

    // Confirmar y registrar el pago.
    [RelayCommand]
    private async Task ConfirmarPago()
    {
        if (TomaActual is null ||
            MensualidadSeleccionada is null ||
            ProcesandoPago)
        {
            return;
        }

        ProcesandoPago = true;
        MensajeError = string.Empty;

        try
        {
            var resultado = await _pagoService.CrearPagoTarifaAsync(
                TomaActual.TomaId,
                DateTime.Today,
                [MensualidadSeleccionada.Periodo]);

            if (!resultado.Exitoso)
            {
                MensajeError = ObtenerMensajeError(resultado.Estado);
                return;
            }

            // Cerrar confirmación.
            MostrandoDetallesPago = false;

            // Recargar historial para mostrar el nuevo estado.
            await CargarMensualidadesAsync(TomaActual);

            MensualidadSeleccionada = null;
        }
        catch (Exception)
        {
            MensajeError = "Ocurrió un error al registrar el pago. Intenta nuevamente.";
        }
        finally
        {
            ProcesandoPago = false;
        }
    }

    // Traducir resultados del servicio a mensajes.
    private static string ObtenerMensajeError(ResultadoPago estado)
    {
        return estado switch
        {
            ResultadoPago.TomaNoExiste =>
                "La toma ya no existe.",

            ResultadoPago.PeriodosNoSeleccionados =>
                "No se seleccionó ninguna mensualidad.",

            ResultadoPago.PeriodoNoElegible =>
                "La mensualidad seleccionada no es elegible para pago.",

            ResultadoPago.PeriodoDuplicado =>
                "El periodo seleccionado está duplicado.",

            ResultadoPago.PeriodoYaPagado =>
                "Esta mensualidad ya fue pagada.",

            ResultadoPago.SinTarifaConfigurada =>
                "No existe una tarifa configurada para esta mensualidad.",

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
