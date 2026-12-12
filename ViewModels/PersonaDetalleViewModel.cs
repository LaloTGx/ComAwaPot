using System.Collections.ObjectModel;
using ComAwaPot.Models;
using ComAwaPot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComAwaPot.ViewModels;

public partial class PersonaDetalleViewModel : ObservableObject
{
    private readonly PersonaService _personaService;
    private readonly TomaService _tomaService;

    // Datos de la persona.
    [ObservableProperty]
    private Persona? persona;

    public ObservableCollection<Toma> Tomas { get; } = [];

    // Eliminación de tomas.
    [ObservableProperty]
    private Toma? tomaPendienteEliminar;

    [ObservableProperty]
    private bool mostrandoConfirmacionEliminar;

    [ObservableProperty]
    private string mensajeEliminar = string.Empty;

    // Eliminación de persona.
    [ObservableProperty]
    private bool mostrandoConfirmacionEliminarPersona;

    [ObservableProperty]
    private string mensajeEliminarPersona = string.Empty;

    // Eventos de navegación.
    public event Func<int, Task>? SolicitarNuevaToma;

    public event Func<Persona, Task>? SolicitarEditarPersona;

    public event Func<Toma, Task>? SolicitarEditarToma;

    public event Func<Toma, Task>? SolicitarPagosToma;

    public event Func<Task>? SolicitarRegresarAListaPersonas;

    public PersonaDetalleViewModel(
        PersonaService personaService,
        TomaService tomaService)
    {
        _personaService = personaService;
        _tomaService = tomaService;
    }

    // Indicadores de mensajes.
    public bool HayMensajeEliminar =>
        !string.IsNullOrWhiteSpace(MensajeEliminar);

    partial void OnMensajeEliminarChanged(string value)
    {
        OnPropertyChanged(nameof(HayMensajeEliminar));
    }

    public bool HayMensajeEliminarPersona =>
        !string.IsNullOrWhiteSpace(MensajeEliminarPersona);

    partial void OnMensajeEliminarPersonaChanged(string value)
    {
        OnPropertyChanged(nameof(HayMensajeEliminarPersona));
    }

    // Cargar persona y sus tomas.
    public async Task CargarPersonaAsync(int personaId)
    {
        var personaEncontrada =
            await _personaService.ObtenerPorIdAsync(personaId);

        Persona = personaEncontrada;

        Tomas.Clear();

        if (personaEncontrada is null)
            return;

        foreach (var toma in personaEncontrada.Tomas)
        {
            Tomas.Add(toma);
        }
    }

    // Crear nueva toma.
    [RelayCommand]
    private async Task NuevaToma()
    {
        if (Persona is null)
            return;

        if (SolicitarNuevaToma is not null)
        {
            await SolicitarNuevaToma(Persona.PersonaId);
        }
    }

    // Editar persona.
    [RelayCommand]
    private async Task EditarPersona()
    {
        if (Persona is null)
            return;

        if (SolicitarEditarPersona is not null)
        {
            await SolicitarEditarPersona(Persona);
        }
    }

    // Editar toma.
    [RelayCommand]
    private async Task SeleccionarToma(Toma toma)
    {
        if (SolicitarEditarToma is not null)
        {
            await SolicitarEditarToma(toma);
        }
    }

    // Consultar pagos de una toma.
    [RelayCommand]
    private async Task VerPagos(Toma toma)
    {
        if (SolicitarPagosToma is not null)
        {
            await SolicitarPagosToma(toma);
        }
    }

    // ==========================================
    // ELIMINACIÓN DE TOMA
    // ==========================================

    [RelayCommand]
    private void SolicitarEliminar(Toma? toma)
    {
        if (toma is null ||
            toma.Estado != Situacion.BajaDefinitiva)
        {
            return;
        }

        TomaPendienteEliminar = toma;
        MensajeEliminar = string.Empty;
        MostrandoConfirmacionEliminar = true;
    }

    [RelayCommand]
    private void CancelarEliminar()
    {
        MostrandoConfirmacionEliminar = false;
        TomaPendienteEliminar = null;
        MensajeEliminar = string.Empty;
    }

    [RelayCommand]
    private async Task ConfirmarEliminar()
    {
        if (TomaPendienteEliminar is null)
            return;

        try
        {
            var resultado = await _tomaService.EliminarAsync(
                TomaPendienteEliminar.TomaId);

            if (resultado != ResultadoEliminarToma.Eliminada)
            {
                MensajeEliminar = resultado switch
                {
                    ResultadoEliminarToma.TomaNoExiste =>
                        "La toma ya no existe.",

                    ResultadoEliminarToma.TomaNoEstaEnBajaDefinitiva =>
                        "Solamente se pueden eliminar tomas en baja definitiva.",

                    ResultadoEliminarToma.TienePagosRegistrados =>
                        "No se puede eliminar esta toma porque tiene pagos registrados.",

                    ResultadoEliminarToma.TieneMovimientosRelacionados =>
                        "No se puede eliminar esta toma porque tiene movimientos relacionados.",

                    _ =>
                        "Ocurrió un error al eliminar la toma."
                };

                return;
            }

            var personaId = Persona?.PersonaId;

            CancelarEliminar();

            if (personaId.HasValue)
            {
                await CargarPersonaAsync(personaId.Value);
            }
        }
        catch (Exception)
        {
            MensajeEliminar =
                "Ocurrió un error al eliminar la toma. Intenta nuevamente.";
        }
    }

    // ==========================================
    // ELIMINACIÓN COMPLETA DE PERSONA
    // ==========================================

    // Abrir modal de confirmación.
    [RelayCommand]
    private void SolicitarEliminarPersona()
    {
        if (Persona is null)
            return;

        MensajeEliminarPersona = string.Empty;
        MostrandoConfirmacionEliminarPersona = true;
    }

    // Cancelar eliminación de persona.
    [RelayCommand]
    private void CancelarEliminarPersona()
    {
        MostrandoConfirmacionEliminarPersona = false;
        MensajeEliminarPersona = string.Empty;
    }

    // Confirmar eliminación de persona.
    [RelayCommand]
    private async Task ConfirmarEliminarPersona()
    {
        if (Persona is null)
            return;

        try
        {
            var resultado = await _personaService.EliminarAsync(
                Persona.PersonaId);

            if (resultado != ResultadoEliminarPersona.Eliminada)
            {
                MensajeEliminarPersona = resultado switch
                {
                    ResultadoEliminarPersona.PersonaNoExiste =>
                        "La persona ya no existe.",

                    ResultadoEliminarPersona.TieneTomasActivas =>
                        "No se puede eliminar porque tiene tomas activas.",

                    ResultadoEliminarPersona.TieneTomasEnBajaTemporal =>
                        "No se puede eliminar porque tiene tomas en baja temporal.",

                    _ =>
                        "Ocurrió un error al eliminar la persona."
                };

                return;
            }

            MostrandoConfirmacionEliminarPersona = false;

            if (SolicitarRegresarAListaPersonas is not null)
            {
                await SolicitarRegresarAListaPersonas();
            }
        }
        catch (Exception)
        {
            MensajeEliminarPersona =
                "Ocurrió un error al eliminar la persona. Intenta nuevamente.";
        }
    }
}
