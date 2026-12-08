using ComAwaPot.Models;
using ComAwaPot.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComAwaPot.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly DashboardService _dashboardService;

    [ObservableProperty]
    private DashboardInfo indicadores = new();

    [ObservableProperty]
    private bool cargando;

    public HomeViewModel(DashboardService dashboardService)
    {
        _dashboardService = dashboardService;

        _ = CargarIndicadoresAsync();
    }

    [RelayCommand]
    private async Task CargarIndicadoresAsync()
    {
        if (Cargando)
            return;

        try
        {
            Cargando = true;

            Indicadores = await _dashboardService
                .ObtenerIndicadoresAsync();
        }
        finally
        {
            Cargando = false;
        }
    }
}
