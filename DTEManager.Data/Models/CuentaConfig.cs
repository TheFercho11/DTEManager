using DTEManager.Core.Enums;

namespace DTEManager.Data.Models
{
    public class CuentaConfig
    {
        public string Id { get; set; } = string.Empty;
        public string Alias { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public TipoCuenta Tipo { get; set; }
        public string? TokenFile { get; set; }  // Solo Gmail

        // IMAP
        public string? ImapHost { get; set; }
        public int ImapPort { get; set; } = 993;
        public bool ImapSsl { get; set; } = true;
        public string? ImapUsername { get; set; }
        public string? ImapPassword { get; set; }
    }

    public class CuentasData
    {
        public List<CuentaConfig> Cuentas { get; set; } = new();
        public string? CuentaActivaId { get; set; }
    }
}