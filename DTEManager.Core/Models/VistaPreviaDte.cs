// Archivo: DTEManager.Core/Models/VistaPreviaDte.cs
using System;

namespace DTEManager.Core.Models
{
    public class VistaPreviaDte
    {
        public string IdMensajeGmail { get; set; } = string.Empty;
        public string AsuntoCorreo { get; set; } = string.Empty;
        public string NombreArchivoOriginal { get; set; } = string.Empty;

        // ¡ESTA ES LA LÍNEA QUE FALTABA Y QUE TE DABA EL ERROR!
        public string RutaArchivoLocalOriginal { get; set; } = string.Empty;

        public DateTime FechaEmision { get; set; }
        public string TipoDocumentoCorto { get; set; } = string.Empty;

        public string NombreEmpresaOriginal { get; set; } = string.Empty;
        public string EmpresaLimpia { get; set; } = string.Empty;

        // Nuevas variables para el Receptor (Dueño de la carpeta principal)
        public string NombreReceptorOriginal { get; set; } = "RECEPTOR DESCONOCIDO";
        public string ReceptorLimpio { get; set; } = string.Empty;

        public string CarpetaDestinoPropuesta { get; set; } = string.Empty;
        public string NombreArchivoPropuesto { get; set; } = string.Empty;

        public string Estado { get; set; } = "Pendiente de descargar";
    }
}