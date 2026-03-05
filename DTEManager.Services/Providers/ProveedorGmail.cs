using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using DTEManager.Core.Models;

namespace DTEManager.Services
{
    public class ProveedorGmail
    {
        private readonly string[] Scopes = { GmailService.Scope.GmailModify };
        private readonly string ApplicationName = "DTEManager";

        private readonly string TokenBasePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TokensGmail");

        public async Task<string> VincularNuevaCuentaAsync()
        {
            try
            {
                if (!Directory.Exists(TokenBasePath)) Directory.CreateDirectory(TokenBasePath);

                string idTemporal = Guid.NewGuid().ToString();
                string carpetaTemp = Path.Combine(TokenBasePath, idTemporal);

                UserCredential credential;
                using (var stream = new FileStream("credentials.json", FileMode.Open, FileAccess.Read))
                {
                    credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                        GoogleClientSecrets.FromStream(stream).Secrets,
                        Scopes,
                        "user",
                        CancellationToken.None,
                        new FileDataStore(carpetaTemp, true));
                }

                var service = new GmailService(new BaseClientService.Initializer() { HttpClientInitializer = credential, ApplicationName = ApplicationName });
                var profile = await service.Users.GetProfile("me").ExecuteAsync();
                string correoReal = profile.EmailAddress;

                string carpetaReal = Path.Combine(TokenBasePath, correoReal);

                if (Directory.Exists(carpetaReal))
                {
                    Directory.Delete(carpetaTemp, true);
                    return $"La cuenta {correoReal} ya estaba vinculada.";
                }
                else
                {
                    Directory.Move(carpetaTemp, carpetaReal);
                    return $"¡Éxito! La cuenta {correoReal} se vinculó correctamente con permisos de lectura y escritura.";
                }
            }
            catch (Exception ex)
            {
                return $"Error al vincular: {ex.Message}";
            }
        }

        public List<CuentaConectada> ObtenerCuentasVinculadas()
        {
            var lista = new List<CuentaConectada>();
            if (Directory.Exists(TokenBasePath))
            {
                foreach (var dir in Directory.GetDirectories(TokenBasePath))
                {
                    lista.Add(new CuentaConectada { CorreoElectronico = new DirectoryInfo(dir).Name });
                }
            }
            return lista;
        }

        public bool EliminarCuenta(string correo)
        {
            try
            {
                string carpetaReal = Path.Combine(TokenBasePath, correo);
                if (Directory.Exists(carpetaReal))
                {
                    Directory.Delete(carpetaReal, true);
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<string>> DescargarAdjuntosDte(DateTime fechaDesde, DateTime fechaHasta, int cantidadCorreos = 50, string correoEspecifico = "Todas las cuentas")
        {
            List<string> rutasJsonDescargados = new List<string>();
            if (!Directory.Exists(TokenBasePath)) return rutasJsonDescargados;

            var carpetasCuentas = Directory.GetDirectories(TokenBasePath);
            string carpetaTemp = Path.Combine(Path.GetTempPath(), "DTEManager_Nube");
            if (!Directory.Exists(carpetaTemp)) Directory.CreateDirectory(carpetaTemp);

            string desdeStr = fechaDesde.ToString("yyyy/MM/dd");
            string hastaStr = fechaHasta.AddDays(1).ToString("yyyy/MM/dd");

            foreach (var carpetaCuenta in carpetasCuentas)
            {
                string emailCuenta = new DirectoryInfo(carpetaCuenta).Name;

                if (correoEspecifico != "Todas las cuentas" && emailCuenta != correoEspecifico) continue;

                try
                {
                    using (var stream = new FileStream("credentials.json", FileMode.Open, FileAccess.Read))
                    {
                        var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                            GoogleClientSecrets.FromStream(stream).Secrets,
                            Scopes,
                            "user",
                            CancellationToken.None,
                            new FileDataStore(carpetaCuenta, true));

                        var service = new GmailService(new BaseClientService.Initializer() { HttpClientInitializer = credential, ApplicationName = ApplicationName });

                        var request = service.Users.Messages.List("me");
                        request.Q = $"is:unread has:attachment filename:json after:{desdeStr} before:{hastaStr}";
                        request.MaxResults = cantidadCorreos;

                        var response = await request.ExecuteAsync();
                        if (response.Messages != null)
                        {
                            foreach (var msgItem in response.Messages)
                            {
                                var msg = await service.Users.Messages.Get("me", msgItem.Id).ExecuteAsync();
                                bool descargoAlgo = false;

                                if (msg.Payload.Parts != null)
                                {
                                    foreach (var part in msg.Payload.Parts)
                                    {
                                        if (!string.IsNullOrEmpty(part.Filename) &&
                                            (part.Filename.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ||
                                             part.Filename.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)))
                                        {
                                            string attId = part.Body.AttachmentId;
                                            if (string.IsNullOrEmpty(attId)) continue;

                                            var attachPart = await service.Users.Messages.Attachments.Get("me", msgItem.Id, attId).ExecuteAsync();
                                            String attachData = attachPart.Data.Replace('-', '+').Replace('_', '/');
                                            byte[] data = Convert.FromBase64String(attachData);

                                            string rutaArchivo = Path.Combine(carpetaTemp, part.Filename);
                                            File.WriteAllBytes(rutaArchivo, data);

                                            if (part.Filename.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                                            {
                                                rutasJsonDescargados.Add(rutaArchivo);
                                                descargoAlgo = true;
                                            }
                                        }
                                    }
                                }

                                if (descargoAlgo)
                                {
                                    var mods = new ModifyMessageRequest { RemoveLabelIds = new List<string> { "UNREAD" } };
                                    await service.Users.Messages.Modify(mods, "me", msgItem.Id).ExecuteAsync();
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // AQUÍ ESTÁ EL DETECTOR: Si falla, tiramos el error para que tú lo veas
                    throw new Exception($"Fallo en la cuenta {emailCuenta}. ¿Seguro que la eliminaste y la volviste a vincular? Detalle técnico: {ex.Message}");
                }
            }

            return rutasJsonDescargados;
        }
    }
}