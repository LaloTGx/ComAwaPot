using System.Collections.ObjectModel;
using ComAwaPot.Models;
using ComAwaPot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TipoTarifaEnum = ComAwaPot.Models.TipoTarifa;

namespace ComAwaPot.ViewModels;

public partial class EditTomaViewModel : ObservableObject
{
    private readonly TomaService _tomaService;
    private readonly CalleService _calleService;

    private int _tomaId;

    public static Situacion[] Estados { get; } =
        Enum.GetValues<Situacion>();

    public ObservableCollection<Calle> Calles { get; } = [];

    public event Func<Task>? TomaActualizada;
    public event Func<Task>? CancelarSolicitado;

    [ObservableProperty]
    private int numeroContrato;

    [ObservableProperty]
    private Calle? calleSeleccionada;

    [ObservableProperty]
    private int numExt;

    [ObservableProperty]
    private Situacion estado = Situacion.Activa;

    [ObservableProperty]
    private TipoTarifaEnum tipoTarifa = TipoTarifaEnum.Domestica;

    [ObservableProperty]
    private string mensajeError = string.Empty;

    public EditTomaViewModel(
        TomaService tomaService,
        CalleService calleService)
    {
        _tomaService = tomaService;
        _calleService = calleService;
    }

    public async Task PrepararParaTomaAsync(Toma toma)
    {
        _tomaId = toma.TomaId;

        NumeroContrato = toma.NumeroContrato;
        NumExt = toma.NumExt;
        Estado = toma.Estado;
        TipoTarifa = toma.TipoTarifa;

        MensajeError = string.Empty;

        await CargarCallesAsync();

        CalleSeleccionada = Calles.FirstOrDefault(
            c => c.CalleId == toma.CalleId);
    }

    private async Task CargarCallesAsync()
    {
        var calles = await _calleService.ObtenerTodasAsync();

        Calles.Clear();

        foreach (var calle in calles)
            Calles.Add(calle);
    }

    [RelayCommand]
    private void AlternarTipoTarifa()
    {
        TipoTarifa = TipoTarifa == TipoTarifaEnum.Domestica
            ? TipoTarifaEnum.Comercial
            : TipoTarifaEnum.Domestica;
    }

    [RelayCommand]
    private async Task Cancelar()
    {
        if (CancelarSolicitado is not null)
            await CancelarSolicitado();
    }

    [RelayCommand]
    private async Task Guardar()
    {
        MensajeError = string.Empty;

        if (_tomaId <= 0)
        {
            MensajeError = "No se ha seleccionado una toma válida.";
            return;
        }

        if (NumeroContrato <= 0)
        {
            MensajeError = "Ingresa un número de contrato válido.";
            return;
        }

        if (CalleSeleccionada is null)
        {
            MensajeError = "Selecciona una calle.";
            return;
        }

        if (NumExt <= 0)
        {
            MensajeError = "Ingresa un número válido.";
            return;
        }

        var toma = new Toma
        {
            TomaId = _tomaId,
            NumeroContrato = NumeroContrato,

            CalleId = CalleSeleccionada.CalleId,
            Calle = CalleSeleccionada.Nombre,

            NumExt = NumExt,
            TipoTarifa = TipoTarifa
        };

        var actualizada = await _tomaService.ActualizarCompletaAsync(
            toma,
            Estado,
            DateTime.Today);

        if (!actualizada)
        {
            MensajeError =
                "No se pudieron guardar los cambios. " +
                "Verifica que el contrato no esté registrado " +
                "y vuelve a intentarlo.";

            return;
        }

        if (TomaActualizada is not null)
            await TomaActualizada();
    }
}
