using System.Collections.ObjectModel;
using ComAwaPot.Models;
using ComAwaPot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TipoTarifaEnum = ComAwaPot.Models.TipoTarifa;

namespace ComAwaPot.ViewModels;

public partial class NewTomaViewModel : ObservableObject
{
    private readonly TomaService _tomaService;
    private readonly CalleService _calleService;

    private int _personaId;

    public static Situacion[] Estados { get; } =
        Enum.GetValues<Situacion>();

    public ObservableCollection<Calle> Calles { get; } = [];

    public event Func<Task>? TomaCreada;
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

    public NewTomaViewModel(
        TomaService tomaService,
        CalleService calleService)
    {
        _tomaService = tomaService;
        _calleService = calleService;
    }

    public async Task PrepararParaPersonaAsync(int personaId)
    {
        _personaId = personaId;

        NumeroContrato =
            await _tomaService.ObtenerSiguienteNumeroContratoAsync();

        await CargarCallesAsync();

        CalleSeleccionada = null;
        NumExt = 0;
        Estado = Situacion.Activa;
        TipoTarifa = TipoTarifaEnum.Domestica;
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
        if (_personaId <= 0)
            return;

        if (NumeroContrato <= 0)
            return;

        if (CalleSeleccionada is null)
            return;

        if (NumExt <= 0)
            return;

        var toma = new Toma
        {
            NumeroContrato = NumeroContrato,
            PersonaId = _personaId,

            CalleId = CalleSeleccionada.CalleId,
            Calle = CalleSeleccionada.Nombre,

            NumExt = NumExt,
            Estado = Estado,
            TipoTarifa = TipoTarifa
        };

        var tomaCreada = await _tomaService.CrearAsync(toma);

        if (tomaCreada is null)
            return;

        NumeroContrato = 0;
        CalleSeleccionada = null;
        NumExt = 0;
        Estado = Situacion.Activa;
        TipoTarifa = TipoTarifaEnum.Domestica;

        if (TomaCreada is not null)
            await TomaCreada();
    }
}
