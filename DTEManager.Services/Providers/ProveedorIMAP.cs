using System.Text.Json;
using DTEManager.Core.Enums;
using DTEManager.Core.Models;
using DTEManager.Data.Models;
using DTEManager.Services.Interfaces;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MimeKit;
using Microsoft.Extensions.Logging;

namespace DTEManager.Services.Providers
{
    public class ProveedorIMAP : IProveedorCorreo
    {
        private readonly CuentaConfig _cuenta;
        private readonly DteParserService _parser;
        private readonly ILogger<ProveedorIMAP> _logger;
        private readonly List<UniqueId> _sesionUids = new();

        public ProveedorIMAP(CuentaConfig cuenta, DteParserService parser, ILogger<ProveedorIMAP> logger)
        {
            _cuenta = cuenta;
            _parser = parser;
            _logger = logger;
        }

        private ImapClient Connect()
        {
            var client = new ImapClient();
            client.Connect(
                _cuenta.ImapHost ?? throw new InvalidOperationException("IMAP host no configurado"),
                _cuenta.ImapPort,
                _cuenta.ImapSsl ? MailKit.Security.SecureSocketOptions.SslOnConnect
                                : MailKit.Security.SecureSocketOptions.None);
            client.Authenticate(_cuenta.ImapUsername ?? "", _cuenta.ImapPassword ?? "");
            return client;
        }

        public async Task<List<DteCorreo>> BuscarDtesAsync(DateTime fechaDesde, DateTime fechaHasta)
        {
            _logger.LogInformation("[IMAP] Buscando DTEs entre {Desde} y {Hasta}", fechaDesde, fechaHasta);

            var dtes = new List<DteCorreo>();
            _sesionUids.Clear();

            using var client = Connect();
            var inbox = client.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadWrite);

            var query = SearchQuery.NotSeen
                .And(SearchQuery.DeliveredAfter(fechaDesde))
                .And(SearchQuery.DeliveredBefore(fechaHasta.AddDays(1)));

            var uids = await inbox.SearchAsync(query);
            _logger.LogInformation("[IMAP] UIDs encontrados: {Count}", uids.Count);

            foreach (var uid in uids)
            {
                try
                {
                    var message = await inbox.GetMessageAsync(uid);
                    var subject = message.Subject ?? "";

                    var dte = ProcesarMensajeImap(message, uid.ToString(), subject);
                    if (dte == null) continue;

                    dte.Cuenta = _cuenta.Email;
                    dtes.Add(dte);
                    _sesionUids.Add(uid);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[IMAP] Error procesando UID {Uid}", uid);
                }
            }

            await inbox.CloseAsync();
            await client.DisconnectAsync(true);

            _logger.LogInformation("[IMAP] Total DTEs procesados: {Count}", dtes.Count);
            return dtes;
        }

        private DteCorreo? ProcesarMensajeImap(MimeMessage message, string uid, string subject)
        {
            foreach (var attachment in message.Attachments)
            {
                if (attachment is not MimePart mimePart) continue;
                if (!mimePart.FileName?.EndsWith(".json", StringComparison.OrdinalIgnoreCase) == true)
                    continue;

                try
                {
                    using var ms = new MemoryStream();
                    mimePart.Content.DecodeTo(ms);
                    var bytes = ms.ToArray();

                    var dte = _parser.ParsearJsonDte(bytes, uid, subject);
                    if (dte != null) return dte;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[IMAP] Error parseando JSON {File} en UID {Uid}",
                        mimePart.FileName, uid);
                }
            }
            return null;
        }

        public async Task DescargarYOrganizarAsync(List<DteCorreo> dtes, string destinoBase)
        {
            Directory.CreateDirectory(destinoBase);

            using var client = Connect();
            var inbox = client.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadWrite);

            foreach (var dte in dtes)
            {
                try
                {
                    var uid = UniqueId.Parse(dte.MessageId);
                    var message = await inbox.GetMessageAsync(uid);

                    var receptor = DteParserService.SanitizeFolderName(
                        string.IsNullOrEmpty(dte.RazonSocialReceptor) ? "SIN_NOMBRE" : dte.RazonSocialReceptor);
                    var tipoCarpeta = TipoDocumentoHelper.ObtenerNombreCarpeta(dte.TipoDteCodigo, dte.TipoDteDescripcion);

                    var carpetaDestino = Path.Combine(destinoBase, receptor, tipoCarpeta);
                    Directory.CreateDirectory(carpetaDestino);

                    var fechaStr = dte.FechaEmision.ToString("yyyy-MM-dd");
                    var emisor = string.IsNullOrEmpty(dte.RazonSocialEmisor) ? dte.RutEmisor : dte.RazonSocialEmisor;

                    foreach (var attachment in message.Attachments)
                    {
                        if (attachment is not MimePart mimePart || mimePart.FileName == null) continue;
                        var ext = Path.GetExtension(mimePart.FileName).ToLower();
                        if (ext != ".json" && ext != ".pdf") continue;

                        var nuevoNombre = DteParserService.SanitizeFileName(
                            $"{fechaStr} {tipoCarpeta} {emisor}{ext}");
                        var rutaDestino = Path.Combine(carpetaDestino, nuevoNombre);

                        using var fs = File.Create(rutaDestino);
                        mimePart.Content.DecodeTo(fs);
                        _logger.LogInformation("[IMAP] Descargado: {Ruta}", rutaDestino);
                    }

                    // Marcar como leído
                    await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[IMAP] Error descargando adjuntos UID {Id}", dte.MessageId);
                }
            }

            await inbox.CloseAsync();
            await client.DisconnectAsync(true);
        }

        public async Task DeshacerSesionAsync()
        {
            if (_sesionUids.Count == 0) return;

            using var client = Connect();
            var inbox = client.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadWrite);

            foreach (var uid in _sesionUids)
            {
                try
                {
                    await inbox.RemoveFlagsAsync(uid, MessageFlags.Seen, true);
                    _logger.LogInformation("[IMAP] UID {Uid} marcado como no leído", uid);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[IMAP] Error deshaciendo UID {Uid}", uid);
                }
            }

            await inbox.CloseAsync();
            await client.DisconnectAsync(true);
        }

        public async Task EliminarCorreosAsync(List<DteCorreo> dtes)
        {
            if (dtes.Count == 0) return;

            using var client = Connect();
            var inbox = client.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadWrite);

            foreach (var dte in dtes)
            {
                try
                {
                    var uid = UniqueId.Parse(dte.MessageId);
                    await inbox.AddFlagsAsync(uid, MessageFlags.Deleted, true);
                    _logger.LogInformation("[IMAP] UID {Id} marcado como eliminado", dte.MessageId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[IMAP] Error eliminando UID {Id}", dte.MessageId);
                }
            }

            await inbox.ExpungeAsync();
            await inbox.CloseAsync();
            await client.DisconnectAsync(true);
        }
    }
}