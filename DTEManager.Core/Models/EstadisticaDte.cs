// Archivo: DTEManager.Core/Models/EstadisticaDte.cs
using System.Collections.Generic;

namespace DTEManager.Core.Models
{
    public class EstadisticaDte
    {
        public string Etiqueta { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal MontoTotal { get; set; }
    }

    public class ResumenDashboard
    {
        public int TotalDtesEscaneados { get; set; }
        public int TotalDtesDescargados { get; set; }
        public int TotalCuentas { get; set; }
        public decimal MontoTotalGeneral { get; set; }

        // Para gráficos
        public List<EstadisticaDte> PorTipoDocumento { get; set; } = new();
        public List<EstadisticaDte> PorEmisor { get; set; } = new();
        public List<EstadisticaDte> PorCuenta { get; set; } = new();
        public List<EstadisticaDte> PorMes { get; set; } = new();

        // ==========================================================
        // ALIAS MAGÍCOS (Para que DashboardViewModel deje de marcar error)
        // ==========================================================
        public int TotalDtes => TotalDtesEscaneados;
        public int TotalEmisores => PorEmisor?.Count ?? 0;
        public List<EstadisticaDte> PorTipo => PorTipoDocumento;
    }
}