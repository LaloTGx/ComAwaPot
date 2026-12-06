using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ComAwaPot.Models;

namespace ComAwaPot.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly PersonasViewModel _personasViewModel;
    private readonly PersonaDetalleViewModel _personaDetalleViewModel;
    private readonly TomasViewModel _tomasViewModel;
    private readonly NewTomaViewModel _newTomaViewModel;
    private readonly EditTomaViewModel _editTomaViewModel;
    private readonly NewPersonaViewModel _newPersonaViewModel;
    private readonly EditPersonaViewModel _editPersonaViewModel;
    private readonly TarifasViewModel _tarifasViewModel;
    private readonly PagoViewModel _pagoViewModel;

    [ObservableProperty]
    private ObservableObject currentViewModel;

    [ObservableProperty]
    private bool mostrarNuevaPersona;

    [ObservableProperty]
    private bool mostrarEditarPersona;

    [ObservableProperty]
    private bool mostrarNuevaToma;


    [ObservableProperty]
    private bool mostrarEditarToma;

    [ObservableProperty]
    private bool mostrarPagosToma;

    public MainWindowViewModel(
        PersonasViewModel personasViewModel,
        TomasViewModel tomasViewModel,
        PersonaDetalleViewModel personaDetalleViewModel,
        NewTomaViewModel newTomaViewModel,
        NewPersonaViewModel newPersonaViewModel,
        EditPersonaViewModel editPersonaViewModel,
        EditTomaViewModel editTomaViewModel,
        TarifasViewModel tarifasViewModel,
        PagoViewModel pagoViewModel)
    {
        _personasViewModel = personasViewModel;
        _personaDetalleViewModel = personaDetalleViewModel;
        _tomasViewModel = tomasViewModel;
        _newTomaViewModel = newTomaViewModel;
        _newPersonaViewModel = newPersonaViewModel;
        _editPersonaViewModel = editPersonaViewModel;
        _editTomaViewModel = editTomaViewModel;
        _tarifasViewModel = tarifasViewModel;
        _pagoViewModel = pagoViewModel;

        // Lista de Personas
        _personasViewModel.SolicitarNuevaPersona += AbrirNuevaPersonaAsync;
        _personasViewModel.SolicitarDetallePersona += MostrarDetallePersonaAsync;

        // Lista de Tomas
        _tomasViewModel.SolicitarDetallePersona += MostrarDetallePersonaAsync;

        // Nueva Toma
        _newTomaViewModel.TomaCreada += VolverAPersonaDetalleAsync;
        _newTomaViewModel.CancelarSolicitado += CerrarNuevaTomaAsync;

        // Editar Toma
        _editTomaViewModel.TomaActualizada += TomaActualizadaAsync;
        _editTomaViewModel.CancelarSolicitado += CerrarEditarTomaAsync;

        // Nueva Persona
        _newPersonaViewModel.PersonaCreada += PersonaCreadaAsync;
        _newPersonaViewModel.CancelarSolicitado += CerrarNuevaPersonaAsync;

        // Editar Persona
        _editPersonaViewModel.PersonaActualizada += PersonaActualizadaAsync;
        _editPersonaViewModel.CancelarSolicitado += CerrarEditarPersonaAsync;

        // DetallePersona
        _personaDetalleViewModel.SolicitarNuevaToma += MostrarNuevaTomaAsync;
        _personaDetalleViewModel.SolicitarEditarPersona += AbrirEditarPersonaAsync;
        _personaDetalleViewModel.SolicitarEditarToma += AbrirEditarTomaAsync;

        // Pagos
        _personaDetalleViewModel.SolicitarPagosToma += AbrirPagosTomaAsync;
        _pagoViewModel.SolicitarCerrar += CerrarPagosTomaAsync;

        currentViewModel = new HomeViewModel();
    }

    public NewPersonaViewModel NewPersonaViewModel =>
        _newPersonaViewModel;

    public EditPersonaViewModel EditPersonaViewModel =>
        _editPersonaViewModel;

    public NewTomaViewModel NewTomaViewModel =>
        _newTomaViewModel;

    public EditTomaViewModel EditTomaViewModel =>
        _editTomaViewModel;

    public PagoViewModel PagoViewModel =>
        _pagoViewModel;

    [RelayCommand]
    private void MostrarInicio()
    {
        CurrentViewModel = new HomeViewModel();
    }

    [RelayCommand]
    public async Task MostrarPersonas()
    {
        await _personasViewModel.CargarPersonasAsync();

        CurrentViewModel = _personasViewModel;
    }

    public async Task MostrarDetallePersonaAsync(int personaId)
    {
        await _personaDetalleViewModel.CargarPersonaAsync(personaId);

        CurrentViewModel = _personaDetalleViewModel;
    }

    [RelayCommand]
    private async Task MostrarTomas()
    {
        await _tomasViewModel.CargarTomasAsync();

        CurrentViewModel = _tomasViewModel;
    }

    private async Task MostrarNuevaTomaAsync(int personaId)
    {
        await _newTomaViewModel.PrepararParaPersonaAsync(personaId);

        MostrarNuevaToma = true;

        await Task.CompletedTask;
    }

    private async Task VolverAPersonaDetalleAsync()
    {
        MostrarNuevaToma = false;

        if (_personaDetalleViewModel.Persona is null)
            return;

        await MostrarDetallePersonaAsync(
            _personaDetalleViewModel.Persona.PersonaId);
    }

	private async Task AbrirEditarTomaAsync(Toma toma)
	{
	    _editTomaViewModel.PrepararParaToma(toma);

	    MostrarEditarToma = true;

	    await Task.CompletedTask;
	}

	private async Task TomaActualizadaAsync()
	{
	    MostrarEditarToma = false;

	    if (_personaDetalleViewModel.Persona is null)
	        return;

	    await MostrarDetallePersonaAsync(
	        _personaDetalleViewModel.Persona.PersonaId);
	}

	private async Task CerrarEditarTomaAsync()
	{
	    MostrarEditarToma = false;

	    await Task.CompletedTask;
	}

	[RelayCommand]
	public void CerrarEditarToma()
	{
	    MostrarEditarToma = false;
	}

    private async Task CerrarNuevaTomaAsync()
    {
        MostrarNuevaToma = false;

        await Task.CompletedTask;
    }

    [RelayCommand]
    public void CerrarNuevaToma()
    {
        MostrarNuevaToma = false;
    }

    private async Task AbrirNuevaPersonaAsync()
    {
        await _newPersonaViewModel.PrepararAsync();

        MostrarNuevaPersona = true;

        await Task.CompletedTask;
    }

    private async Task PersonaCreadaAsync()
    {
        MostrarNuevaPersona = false;

        await MostrarPersonas();
    }

    private async Task CerrarNuevaPersonaAsync()
    {
        MostrarNuevaPersona = false;

        await Task.CompletedTask;
    }

    [RelayCommand]
    public void CerrarNuevaPersona()
    {
        MostrarNuevaPersona = false;
    }

    private async Task AbrirEditarPersonaAsync(Persona persona)
    {
        _editPersonaViewModel.PrepararParaPersona(persona);

        MostrarEditarPersona = true;

        await Task.CompletedTask;
    }

    private async Task PersonaActualizadaAsync()
    {
        MostrarEditarPersona = false;

        if (_personaDetalleViewModel.Persona is null)
            return;

        await MostrarDetallePersonaAsync(
            _personaDetalleViewModel.Persona.PersonaId);
    }

    private async Task CerrarEditarPersonaAsync()
    {
        MostrarEditarPersona = false;

        await Task.CompletedTask;
    }

    [RelayCommand]
    public void CerrarEditarPersona()
    {
        MostrarEditarPersona = false;
    }

    [RelayCommand]
	private async Task MostrarTarifas()
	{
	    await _tarifasViewModel.CargarTarifasAsync();

	    CurrentViewModel = _tarifasViewModel;
	}

    private async Task AbrirPagosTomaAsync(Toma toma)
	{
	    await _pagoViewModel.CargarMensualidadesAsync(toma);

	    MostrarPagosToma = true;
	}

	private Task CerrarPagosTomaAsync()
	{
	    MostrarPagosToma = false;

	    return Task.CompletedTask;
	}

	[RelayCommand]
	public void CerrarPagosToma()
	{
	    MostrarPagosToma = false;
	}
}
