using System.Collections.ObjectModel;
using DTEManager.Core.Models;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace DTEManager.UI.ViewModels;

public class DashboardViewModel : BaseViewModel
{
    private int _totalDtes;
    private int _totalEmisores;

    public int TotalDtes { get => _totalDtes; set => SetProperty(ref _totalDtes, value); }
    public int TotalEmisores { get => _totalEmisores; set => SetProperty(ref _totalEmisores, value); }

    public ObservableCollection<ISeries> SeriesPorTipo { get; set; } = new();
    public ObservableCollection<ISeries> SeriesPorEmisor { get; set; } = new();

    public Axis[] EmisorXAxes { get; set; } = Array.Empty<Axis>();
    public Axis[] EmisorYAxes { get; set; } = Array.Empty<Axis>();

    public void ActualizarResumen(ResumenDashboard resumen)
    {
        TotalDtes = resumen.TotalDtes;
        TotalEmisores = resumen.TotalEmisores;

        // Gráfico de pie por tipo
        SeriesPorTipo.Clear();
        foreach (var item in resumen.PorTipo)
        {
            SeriesPorTipo.Add(new PieSeries<int>
            {
                Values = new[] { item.Cantidad },
                Name = item.Etiqueta
            });
        }

        // Gráfico de barras por emisor (top 10)
        SeriesPorEmisor.Clear();
        var etiquetas = resumen.PorEmisor.Select(e => e.Etiqueta).ToArray();
        var valores = resumen.PorEmisor.Select(e => e.Cantidad).ToArray();

        SeriesPorEmisor.Add(new ColumnSeries<int>
        {
            Values = valores,
            Name = "DTEs por Emisor",
            Fill = new SolidColorPaint(SKColors.CornflowerBlue)
        });

        EmisorXAxes = new Axis[]
        {
            new Axis
            {
                Labels = etiquetas,
                LabelsRotation = 45
            }
        };
        OnPropertyChanged(nameof(EmisorXAxes));

        EmisorYAxes = new Axis[]
        {
            new Axis { MinLimit = 0 }
        };
        OnPropertyChanged(nameof(EmisorYAxes));
    }
}