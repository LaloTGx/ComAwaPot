using ComAwaPot.Models;
using ComAwaPot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ComAwaPot.ViewModels;

public partial class TarifasViewModel : ObservableObject
{
    private readonly TarifaService _tarifaService;

    private int _consultaTarifasVersion;

    public ObservableCollection<Tarifa> Tarifas { get; } = new();

    public string[] Meses { get; } =
    {
        "Enero", "Febrero", "Marzo", "Abril",
        "Mayo", "Junio", "Julio", "Agosto",
        "Septiembre", "Octubre", "Noviembre", "Diciembre"
    };

    public ObservableCollection<int> Anios { get; } = new();

    // Periodo en el que entrarán en vigor los nuevos importes.

    public string PeriodoNuevaTarifaTexto =>
        DateTime.Today.AddMonths(1).ToString(
            "MMMM yyyy",
            new CultureInfo("es-MX"));

    // Estado del modal.

    [ObservableProperty]
    private bool mostrandoFormulario;

    // Últimos importes registrados.
    // Se muestran como referencia, no se modifican directamente.

    [ObservableProperty]
    private decimal? montoVigenteDomestica;

    [ObservableProperty]
    private decimal? montoVigenteComercial;

    // Nuevos importes.
    // Si permanecen nulos, ese tipo de tarifa no cambia.

    [ObservableProperty]
    private decimal? nuevoMontoTarifaDomestica;

    [ObservableProperty]
    private decimal? nuevoMontoTarifaComercial;

    [ObservableProperty]
    private string mensajeRegistroTarifas = string.Empty;

    [ObservableProperty]
    private bool estaRegistrandoTarifas;

    // Periodo de preparación de mensualidades.

    [ObservableProperty]
    private string mesGeneracionSeleccionado =
        DateTime.Today.ToString(
            "MMMM",
            new CultureInfo("es-MX"));

    [ObservableProperty]
    private int anioGeneracionSeleccionado = DateTime.Today.Year;

    [ObservableProperty]
    private string mensajeGeneracion = string.Empty;

    // Estado de las tarifas del periodo seleccionado.

    [ObservableProperty]
    private bool tarifaDomesticaConfigurada;

    [ObservableProperty]
    private bool tarifaComercialConfigurada;

    [ObservableProperty]
    private string estadoTarifaDomestica = "Comprobando...";

    [ObservableProperty]
    private string estadoTarifaComercial = "Comprobando...";

    [ObservableProperty]
    private decimal? montoTarifaDomestica;

    [ObservableProperty]
    private decimal? montoTarifaComercial;

    [ObservableProperty]
    private bool estaComprobandoTarifas;

    // Propiedades auxiliares para la interfaz.

    public bool TarifaDomesticaPendiente =>
        !TarifaDomesticaConfigurada;

    public bool TarifaComercialPendiente =>
        !TarifaComercialConfigurada;

    partial void OnTarifaDomesticaConfiguradaChanged(bool value)
    {
        OnPropertyChanged(nameof(TarifaDomesticaPendiente));
    }

    partial void OnTarifaComercialConfiguradaChanged(bool value)
    {
        OnPropertyChanged(nameof(TarifaComercialPendiente));
    }

    public TarifasViewModel(TarifaService tarifaService)
    {
        _tarifaService = tarifaService;
    }

    // Actualizar el periodo de preparación cuando cambia el mes.

    partial void OnMesGeneracionSeleccionadoChanged(string value)
    {
        _ = ActualizarEstadoTarifasAsync();
    }

    partial void OnAnioGeneracionSeleccionadoChanged(int value)
    {
        _ = ActualizarEstadoTarifasAsync();
    }

    // Cargar el historial completo de tarifas.

    [RelayCommand]
    public async Task CargarTarifasAsync()
    {
        var tarifas = await _tarifaService.ObtenerTodasAsync();

        Tarifas.Clear();

        foreach (var tarifa in tarifas)
        {
            Tarifas.Add(tarifa);
        }

        ActualizarAnios();
        ActualizarImportesVigentes();

        await ActualizarEstadoTarifasAsync();
    }

    // Generar los años disponibles a partir del historial.
    // No se permiten años posteriores al actual.

    private void ActualizarAnios()
    {
        Anios.Clear();

        var anioActual = DateTime.Today.Year;

        var primerAnio = Tarifas
            .Where(t => t.Periodo <= new DateTime(
                anioActual,
                DateTime.Today.Month,
                1))
            .Select(t => t.Periodo.Year)
            .DefaultIfEmpty(anioActual)
            .Min();

        for (var anio = primerAnio; anio <= anioActual; anio++)
        {
            Anios.Add(anio);
        }

        if (!Anios.Contains(AnioGeneracionSeleccionado))
        {
            AnioGeneracionSeleccionado = anioActual;
        }
    }

    // Obtener los últimos importes registrados de cada tipo.

    private void ActualizarImportesVigentes()
    {
        var tarifaDomestica = Tarifas
            .Where(t => t.Tipo == TipoTarifa.Domestica)
            .OrderByDescending(t => t.Periodo)
            .FirstOrDefault();

        var tarifaComercial = Tarifas
            .Where(t => t.Tipo == TipoTarifa.Comercial)
            .OrderByDescending(t => t.Periodo)
            .FirstOrDefault();

        MontoVigenteDomestica =
            tarifaDomestica?.MontoMensual;

        MontoVigenteComercial =
            tarifaComercial?.MontoMensual;
    }

    // Abrir el modal.

    [RelayCommand]
    private async Task NuevaTarifaAsync()
    {
        NuevoMontoTarifaDomestica = null;
        NuevoMontoTarifaComercial = null;

        MensajeRegistroTarifas = string.Empty;
        MensajeGeneracion = string.Empty;

        await CargarTarifasAsync();

        MostrandoFormulario = true;
    }

    // Cerrar el modal.

    [RelayCommand]
    private void Cancelar()
    {
        MostrandoFormulario = false;

        NuevoMontoTarifaDomestica = null;
        NuevoMontoTarifaComercial = null;

        MensajeRegistroTarifas = string.Empty;
        MensajeGeneracion = string.Empty;
    }

    // Registrar los cambios de tarifas.

    [RelayCommand]
    private async Task RegistrarCambiosTarifasAsync()
    {
        MensajeRegistroTarifas = string.Empty;

        if (!NuevoMontoTarifaDomestica.HasValue &&
            !NuevoMontoTarifaComercial.HasValue)
        {
            MensajeRegistroTarifas =
                "Ingresa al menos un importe para registrar un cambio.";

            return;
        }

        if (NuevoMontoTarifaDomestica.HasValue &&
            NuevoMontoTarifaDomestica.Value <= 0)
        {
            MensajeRegistroTarifas =
                "El importe doméstico debe ser mayor que cero.";

            return;
        }

        if (NuevoMontoTarifaComercial.HasValue &&
            NuevoMontoTarifaComercial.Value <= 0)
        {
            MensajeRegistroTarifas =
                "El importe comercial debe ser mayor que cero.";

            return;
        }

        EstaRegistrandoTarifas = true;

        try
        {
            var tarifasCreadas = await _tarifaService
                .RegistrarCambiosAsync(
                    NuevoMontoTarifaDomestica,
                    NuevoMontoTarifaComercial);

            NuevoMontoTarifaDomestica = null;
            NuevoMontoTarifaComercial = null;

            await CargarTarifasAsync();

            if (tarifasCreadas.Count == 0)
            {
                MensajeRegistroTarifas =
                    "Los importes ingresados coinciden con las últimas " +
                    "tarifas registradas. No se realizaron cambios.";

                return;
            }

            var tiposRegistrados = string.Join(
                " y ",
                tarifasCreadas.Select(t =>
                    t.Tipo == TipoTarifa.Domestica
                        ? "doméstica"
                        : "comercial"));

            MensajeRegistroTarifas =
                $"Se registró la tarifa {tiposRegistrados} " +
                $"con vigencia a partir de " +
                $"{DateTime.Today.AddMonths(1):MMMM yyyy}.";
        }
        catch (InvalidOperationException ex)
        {
            MensajeRegistroTarifas = ex.Message;
        }
        catch (Exception)
        {
            MensajeRegistroTarifas =
                "Ocurrió un error al registrar las nuevas tarifas.";
        }
        finally
        {
            EstaRegistrandoTarifas = false;
        }
    }

    // Consultar las tarifas aplicables al periodo seleccionado.

    private async Task ActualizarEstadoTarifasAsync()
    {
        var version = ++_consultaTarifasVersion;

        EstaComprobandoTarifas = true;

        try
        {
            var numeroMes = Array.IndexOf(
                Meses,
                MesGeneracionSeleccionado) + 1;

            if (numeroMes < 1)
                return;

            var periodoSeleccionado = new DateTime(
                AnioGeneracionSeleccionado,
                numeroMes,
                1);

            var periodoActual = new DateTime(
                DateTime.Today.Year,
                DateTime.Today.Month,
                1);

            if (periodoSeleccionado > periodoActual)
            {
                if (version != _consultaTarifasVersion)
                    return;

                EstadoTarifaDomestica = "Periodo futuro";
                EstadoTarifaComercial = "Periodo futuro";

                TarifaDomesticaConfigurada = false;
                TarifaComercialConfigurada = false;

                MontoTarifaDomestica = null;
                MontoTarifaComercial = null;

                return;
            }

            var tarifas = await _tarifaService
                .ObtenerTarifasAplicablesAsync(periodoSeleccionado);

            if (version != _consultaTarifasVersion)
                return;

            var tarifaDomestica = tarifas.FirstOrDefault(
                t => t.Tipo == TipoTarifa.Domestica);

            var tarifaComercial = tarifas.FirstOrDefault(
                t => t.Tipo == TipoTarifa.Comercial);

            TarifaDomesticaConfigurada =
                tarifaDomestica is not null;

            TarifaComercialConfigurada =
                tarifaComercial is not null;

            EstadoTarifaDomestica =
                TarifaDomesticaConfigurada
                    ? "Tarifa disponible"
                    : "Sin tarifa histórica";

            EstadoTarifaComercial =
                TarifaComercialConfigurada
                    ? "Tarifa disponible"
                    : "Sin tarifa histórica";

            MontoTarifaDomestica =
                tarifaDomestica?.MontoMensual;

            MontoTarifaComercial =
                tarifaComercial?.MontoMensual;
        }
        catch (Exception)
        {
            if (version != _consultaTarifasVersion)
                return;

            EstadoTarifaDomestica = "No se pudo comprobar";
            EstadoTarifaComercial = "No se pudo comprobar";

            TarifaDomesticaConfigurada = false;
            TarifaComercialConfigurada = false;

            MontoTarifaDomestica = null;
            MontoTarifaComercial = null;
        }
        finally
        {
            if (version == _consultaTarifasVersion)
            {
                EstaComprobandoTarifas = false;
            }
        }
    }

    // Preparar mensualidades del periodo seleccionado.

    [RelayCommand]
    private async Task GenerarMensualidadesAsync()
    {
        MensajeGeneracion = string.Empty;

        var numeroMes = Array.IndexOf(
            Meses,
            MesGeneracionSeleccionado) + 1;

        if (numeroMes < 1)
        {
            MensajeGeneracion =
                "Selecciona un mes válido.";

            return;
        }

        var periodoGeneracion = new DateTime(
            AnioGeneracionSeleccionado,
            numeroMes,
            1);

        var periodoActual = new DateTime(
            DateTime.Today.Year,
            DateTime.Today.Month,
            1);

        if (periodoGeneracion > periodoActual)
        {
            MensajeGeneracion =
                "No puedes preparar mensualidades de periodos futuros.";

            return;
        }

        if (!TarifaDomesticaConfigurada ||
            !TarifaComercialConfigurada)
        {
            MensajeGeneracion =
                "No existen tarifas aplicables para ambos tipos " +
                "en el periodo seleccionado.";

            return;
        }

        try
        {
            var resultado = await _tarifaService
                .PrepararMensualidadesAsync(periodoGeneracion);

            if (resultado.TiposTarifaFaltantes.Count > 0)
            {
                var tiposFaltantes = string.Join(
                    ", ",
                    resultado.TiposTarifaFaltantes);

                MensajeGeneracion =
                    "No se pudo completar la preparación. " +
                    $"No existe una tarifa histórica para: {tiposFaltantes}.";

                return;
            }

            await CargarTarifasAsync();

            MensajeGeneracion =
                "Preparación completada.\n" +
                $"Mensualidades asignadas: {resultado.PeriodosAsignados}\n" +
                $"Tomas no elegibles: {resultado.TomasNoElegibles}\n" +
                $"Tomas sin historial de tipo de tarifa: " +
                $"{resultado.TomasSinHistorialTipoTarifa.Count}\n" +
                $"Tomas sin tarifa correspondiente: " +
                $"{resultado.TomasSinTarifa.Count}";
        }
        catch (Exception)
        {
            MensajeGeneracion =
                "Ocurrió un error durante la preparación. " +
                "No se completó la operación.";
        }
    }
}
