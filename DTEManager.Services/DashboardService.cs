using DTEManager.Core.Models;

namespace DTEManager.Services
{
    /// <summary>
    /// Genera estadísticas para el Dashboard a partir de los DTEs escaneados
    /// </summary>
    public class DashboardService
    {
        public ResumenDashboard GenerarResumen(List<DteCorreo> dtes, int totalCuentas)
        {
            var resumen = new ResumenDashboard
            {
                TotalDtesEscaneados = dtes.Count,
                TotalDtesDescargados = dtes.Count(d => d.Descargado),
                TotalCuentas = totalCuentas,
                MontoTotalGeneral = dtes.Sum(d => d.MontoTotal),

                PorTipoDocumento = dtes
                    .GroupBy(d => d.TipoDteDescripcion)
                    .Select(g => new EstadisticaDte
                    {
                        Etiqueta = g.Key,
                        Cantidad = g.Count(),
                        MontoTotal = g.Sum(d => d.MontoTotal)
                    }).ToList(),

                PorEmisor = dtes
                    .GroupBy(d => string.IsNullOrEmpty(d.RazonSocialEmisor) ? d.RutEmisor : d.RazonSocialEmisor)
                    .Select(g => new EstadisticaDte
                    {
                        Etiqueta = g.Key,
                        Cantidad = g.Count(),
                        MontoTotal = g.Sum(d => d.MontoTotal)
                    })
                    .OrderByDescending(e => e.Cantidad)
                    .Take(10)
                    .ToList(),

                PorCuenta = dtes
                    .GroupBy(d => d.Cuenta)
                    .Select(g => new EstadisticaDte
                    {
                        Etiqueta = g.Key,
                        Cantidad = g.Count(),
                        MontoTotal = g.Sum(d => d.MontoTotal)
                    }).ToList(),

                PorMes = dtes
                    .GroupBy(d => d.FechaEmision.ToString("yyyy-MM"))
                    .OrderBy(g => g.Key)
                    .Select(g => new EstadisticaDte
                    {
                        Etiqueta = g.Key,
                        Cantidad = g.Count(),
                        MontoTotal = g.Sum(d => d.MontoTotal)
                    }).ToList()
            };

            return resumen;
        }
    }
}