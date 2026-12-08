using System.Collections.ObjectModel;
using System.Linq;
using ComAwaPot.Models;
using ComAwaPot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComAwaPot.ViewModels;

public partial class TomasViewModel : ObservableObject
{
    private readonly TomaService _tomaService;

    public event Func<int, Task>? SolicitarDetallePersona;

    public ObservableCollection<Toma> Tomas { get; } = [];

    public ObservableCollection<Toma> TomasFiltradas { get; } = [];

    [ObservableProperty]
    private string textoBusqueda = string.Empty;

    [ObservableProperty]
    private Toma? tomaSeleccionada;

    public TomasViewModel(TomaService tomaService)
    {
        _tomaService = tomaService;
    }

    public async Task CargarTomasAsync()
    {
        var tomas = await _tomaService.ObtenerTodasAsync();

        Tomas.Clear();

        foreach (var toma in tomas)
        {
            Tomas.Add(toma);
        }

        ActualizarFiltro();
    }

    partial void OnTextoBusquedaChanged(string value)
    {
        ActualizarFiltro();
    }

    private void ActualizarFiltro()
    {
        var texto = TextoBusqueda.Trim();

        var tomas = string.IsNullOrWhiteSpace(texto)
            ? Tomas
            : Tomas.Where(t =>
                t.NumeroContrato.ToString().Contains(texto) ||

                t.Persona.NombreCompleto.Contains(
                    texto,
                    StringComparison.OrdinalIgnoreCase) ||

                (t.CalleCatalogo?.Nombre?.Contains(
                    texto,
                    StringComparison.OrdinalIgnoreCase) ?? false));

        TomasFiltradas.Clear();

        foreach (var toma in tomas)
        {
            TomasFiltradas.Add(toma);
        }
    }

    [RelayCommand]
    private async Task SeleccionarToma(Toma toma)
    {
        TomaSeleccionada = toma;

        if (SolicitarDetallePersona is not null)
        {
            await SolicitarDetallePersona(toma.PersonaId);
        }
    }
}
