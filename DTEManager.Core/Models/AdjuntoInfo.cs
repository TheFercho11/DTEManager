namespace DTEManager.Core.Models
{
    public class AdjuntoInfo
    {
        public string Nombre { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public string AttachmentId { get; set; } = string.Empty;
        public byte[]? Contenido { get; set; }
        public bool EsJson { get; set; }
    }
}