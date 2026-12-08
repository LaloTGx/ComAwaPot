using System.Collections.ObjectModel;
using ComAwaPot.Models;
using ComAwaPot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComAwaPot.ViewModels;

public partial class CallesViewModel : ObservableObject
{
    private readonly CalleService _calleService;

    public ObservableCollection<Calle> Calles { get; } = [];

    [ObservableProperty]
    private string nombreCalle = string.Empty;

    [ObservableProperty]
    private Calle? calleSeleccionada;

    [ObservableProperty]
    private bool modoEdicion;

    [ObservableProperty]
    private bool mostrarConfirmacionEliminar;

    [ObservableProperty]
    private string mensajeEliminar = string.Empty;

    [ObservableProperty]
    private string mensajeResultado = string.Empty;

    [ObservableProperty]
    private bool mostrarMensajeResultado;

    [ObservableProperty]
    private Calle? callePendienteEliminar;

    public string TextoFormulario =>
        ModoEdicion ? "Editar calle" : "Registrar nueva calle";

    public CallesViewModel(CalleService calleService)
    {
        _calleService = calleService;
    }

    partial void OnModoEdicionChanged(bool value)
    {
        OnPropertyChanged(nameof(TextoFormulario));
    }

    public async Task CargarCallesAsync()
    {
        var calles = await _calleService.ObtenerTodasAsync();

        Calles.Clear();

        foreach (var calle in calles)
            Calles.Add(calle);
    }

    [RelayCommand]
    private async Task Guardar()
    {
        MensajeResultado = string.Empty;
        MostrarMensajeResultado = false;

        if (string.IsNullOrWhiteSpace(NombreCalle))
        {
            MostrarResultado("Ingresa el nombre de la calle.");
            return;
        }

        if (ModoEdicion)
        {
            if (CalleSeleccionada is null)
                return;

            var actualizado = await _calleService.ActualizarAsync(
                CalleSeleccionada.CalleId,
                NombreCalle);

            if (!actualizado)
            {
                MostrarResultado(
                    "No se pudo actualizar la calle. " +
                    "Verifica que el nombre no esté registrado.");
                return;
            }
        }
        else
        {
            var creada = await _calleService.CrearAsync(NombreCalle);

            if (creada is null)
            {
                MostrarResultado(
                    "No se pudo registrar la calle. " +
                    "Verifica que el nombre no esté registrado.");
                return;
            }
        }

        CancelarEdicion();
        await CargarCallesAsync();
    }

    [RelayCommand]
    private void SeleccionarCalle(Calle calle)
    {
        CalleSeleccionada = calle;
        NombreCalle = calle.Nombre;
        ModoEdicion = true;

        MostrarMensajeResultado = false;
    }

    [RelayCommand]
    private void CancelarEdicion()
    {
        CalleSeleccionada = null;
        NombreCalle = string.Empty;
        ModoEdicion = false;
    }

    // Abrir confirmación de eliminación.
    [RelayCommand]
    private void SolicitarEliminar(Calle calle)
    {
        CallePendienteEliminar = calle;

        MensajeEliminar =
            $"¿Estás seguro de que deseas eliminar la calle \"{calle.Nombre}\"?";

        MostrarConfirmacionEliminar = true;
        MostrarMensajeResultado = false;
    }

    // Confirmar eliminación.
    [RelayCommand]
    private async Task ConfirmarEliminar()
    {
        if (CallePendienteEliminar is null)
		    return;

		var calle = CallePendienteEliminar;

        var resultado = await _calleService.EliminarAsync(
            calle.CalleId);

        MostrarConfirmacionEliminar = false;

        switch (resultado)
        {
            case ResultadoEliminarCalle.Eliminada:
                MostrarResultado(
                    $"La calle \"{calle.Nombre}\" fue eliminada correctamente.");

                if (ModoEdicion &&
                    CalleSeleccionada?.CalleId == calle.CalleId)
                {
                    CancelarEdicion();
                }

                await CargarCallesAsync();
                break;

            case ResultadoEliminarCalle.TieneTomasAsociadas:
                var cantidad = await _calleService.ObtenerCantidadTomasAsync(
                    calle.CalleId);

                MostrarResultado(
                    $"No se puede eliminar la calle \"{calle.Nombre}\" " +
                    $"porque está asociada a {cantidad} " +
                    $"{(cantidad == 1 ? "toma" : "tomas")}.");
                break;

            case ResultadoEliminarCalle.NoExiste:
                MostrarResultado(
                    "La calle seleccionada ya no existe. " +
                    "Actualiza el listado.");
                await CargarCallesAsync();
                break;
        }

        CallePendienteEliminar = null;
    }

    // Cancelar eliminación.
    [RelayCommand]
	private void CancelarEliminar()
	{
	    MostrarConfirmacionEliminar = false;
	    CallePendienteEliminar = null;
	    MensajeEliminar = string.Empty;
	}

    private void MostrarResultado(string mensaje)
    {
        MensajeResultado = mensaje;
        MostrarMensajeResultado = true;
    }
}
