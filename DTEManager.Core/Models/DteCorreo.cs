namespace DTEManager.Core.Models
{
    public class DteCorreo
    {
        public string MessageId { get; set; } = string.Empty;
        public string Cuenta { get; set; } = string.Empty;
        public string Remitente { get; set; } = string.Empty;
        public string Asunto { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }

        // Datos del DTE parseados del JSON
        public string RutEmisor { get; set; } = string.Empty;
        public string RazonSocialEmisor { get; set; } = string.Empty;
        public string RutReceptor { get; set; } = string.Empty;
        public string RazonSocialReceptor { get; set; } = string.Empty;
        public string TipoDteCodigo { get; set; } = string.Empty;
        public string TipoDteDescripcion { get; set; } = string.Empty;
        public long Folio { get; set; }
        public DateTime FechaEmision { get; set; }
        public decimal MontoTotal { get; set; }

        // Adjuntos
        public List<AdjuntoInfo> Adjuntos { get; set; } = new();

        // Control UI
        public bool Seleccionado { get; set; }
        public bool Descargado { get; set; }
    }
}