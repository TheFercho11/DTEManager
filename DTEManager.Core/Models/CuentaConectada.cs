// Archivo: DTEManager.Core/Models/CuentaConectada.cs
namespace DTEManager.Core.Models
{
    public class CuentaConectada
    {
        public string Alias { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;

        // Saber qué tipo de cuenta es
        public bool EsGmail { get; set; } = true;

        // Datos exclusivos para IMAP (Yahoo, Outlook, Empresarial)
        public string ServidorImap { get; set; } = string.Empty;
        public int Puerto { get; set; } = 993;
        public bool UsarSsl { get; set; } = true;
        public string UsuarioImap { get; set; } = string.Empty;
        public string ContrasenaApp { get; set; } = string.Empty;

        public string Estado { get; set; } = "Vinculada";
    }
}