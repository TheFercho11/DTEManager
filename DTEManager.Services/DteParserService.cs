// Archivo: DTEManager.Services/DteParserService.cs
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Globalization;
using System.Collections.Generic;
using DTEManager.Core.Models;
using DTEManager.Core.Helpers;

namespace DTEManager.Services
{
    public class DteParserService
    {
        public VistaPreviaDte AnalizarDocumentoJson(string contenidoJson, string nombreArchivoOriginal)
        {
            var vista = new VistaPreviaDte
            {
                NombreArchivoOriginal = nombreArchivoOriginal,
                Estado = "Analizando..."
            };

            var documentosAbiertos = new List<JsonDocument>();

            try
            {
                contenidoJson = LimpiarTextoJson(contenidoJson);
                var opciones = new JsonDocumentOptions { AllowTrailingCommas = true };

                JsonDocument documentoPrincipal = JsonDocument.Parse(contenidoJson, opciones);
                documentosAbiertos.Add(documentoPrincipal);

                JsonElement raiz = documentoPrincipal.RootElement;
                List<string> llavesVistas = new List<string>();

                // 1. ¿Es Recibo de Hacienda?
                if (EscanearProfundo(raiz, "selloRecibido", llavesVistas, documentosAbiertos) != null &&
                    EscanearProfundo(raiz, "codigoMsg", llavesVistas, documentosAbiertos) != null &&
                    EscanearProfundo(raiz, "identificaci", null, documentosAbiertos) == null)
                {
                    vista.TipoDocumentoCorto = "RECIBO-MH";
                    vista.NombreEmpresaOriginal = "MINISTERIO DE HACIENDA";
                    vista.EmpresaLimpia = "MINISTERIO DE HACIENDA";
                    vista.NombreReceptorOriginal = "GOBIERNO DE EL SALVADOR";

                    JsonElement? fechaHacienda = EscanearProfundo(raiz, "fhProcesamiento", null, documentosAbiertos);
                    if (fechaHacienda != null && DateTime.TryParse(fechaHacienda.Value.GetString() ?? "", out DateTime fh))
                        vista.FechaEmision = fh;

                    GenerarRutas(vista);
                    vista.Estado = "ℹ️ Recibo de Aprobación MH";
                    return vista;
                }

                // 2. Extraer Identificación (Fecha y Tipo)
                JsonElement? nodoIdent = EscanearProfundo(raiz, "identificaci", llavesVistas, documentosAbiertos);
                if (nodoIdent == null)
                {
                    vista.Estado = $"❌ JSON Desconocido. Vi esto: {string.Join(", ", llavesVistas)}";
                    return vista;
                }

                JsonElement? fecEmiProp = EscanearProfundo(nodoIdent.Value, "fecEmi", null, documentosAbiertos);
                if (fecEmiProp != null)
                {
                    string fechaStr = fecEmiProp.Value.GetString() ?? "";
                    if (DateTime.TryParseExact(fechaStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime f1))
                        vista.FechaEmision = f1;
                    else if (DateTime.TryParse(fechaStr, out DateTime f2))
                        vista.FechaEmision = f2;
                }

                JsonElement? tipoDteProp = EscanearProfundo(nodoIdent.Value, "tipoDte", null, documentosAbiertos);
                if (tipoDteProp != null)
                    vista.TipoDocumentoCorto = ObtenerSiglasPorCodigo(tipoDteProp.Value.GetString() ?? "");

                // 3. Extraer Emisor (Empresa vendedora)
                JsonElement? nodoEmisor = EscanearProfundo(raiz, "emisor", llavesVistas, documentosAbiertos);
                if (nodoEmisor != null)
                {
                    JsonElement? nomComercial = EscanearProfundo(nodoEmisor.Value, "nombreComercial", null, documentosAbiertos);
                    if (nomComercial != null && !string.IsNullOrWhiteSpace(nomComercial.Value.GetString()))
                        vista.NombreEmpresaOriginal = nomComercial.Value.GetString()!;
                    else
                    {
                        JsonElement? nomSocial = EscanearProfundo(nodoEmisor.Value, "nombre", null, documentosAbiertos);
                        if (nomSocial != null && !string.IsNullOrWhiteSpace(nomSocial.Value.GetString()))
                            vista.NombreEmpresaOriginal = nomSocial.Value.GetString()!;
                    }
                }
                vista.EmpresaLimpia = TextHelper.LimpiarNombreParaCarpetaOArchivo(vista.NombreEmpresaOriginal);

                // 4. Extraer RECEPTOR (Tú)
                JsonElement? nodoReceptor = EscanearProfundo(raiz, "receptor", llavesVistas, documentosAbiertos);
                if (nodoReceptor != null)
                {
                    JsonElement? nomReceptor = EscanearProfundo(nodoReceptor.Value, "nombre", null, documentosAbiertos);
                    if (nomReceptor != null && !string.IsNullOrWhiteSpace(nomReceptor.Value.GetString()))
                    {
                        vista.NombreReceptorOriginal = nomReceptor.Value.GetString()!;
                    }
                }

                GenerarRutas(vista);
                vista.Estado = "✓ Listo para organizar";
            }
            catch (Exception ex)
            {
                vista.Estado = $"❌ JSON Ilegible: {ex.Message}";
                vista.EmpresaLimpia = "ERROR";
            }
            finally
            {
                foreach (var doc in documentosAbiertos) doc.Dispose();
            }

            return vista;
        }

        // =======================================================
        // EL DICCIONARIO INTELIGENTE DE CLIENTES
        // =======================================================
        private string NormalizarNombreReceptor(string nombreOriginal)
        {
            string nombreLimpio = TextHelper.LimpiarNombreParaCarpetaOArchivo(nombreOriginal);

            // ALIAS: Si detecta que es Neftali, sin importar el orden, fuerza una carpeta única y limpia.
            if (nombreLimpio.Contains("NEFTALI") && nombreLimpio.Contains("ROSALES"))
            {
                return "NEFTALI ELI ROSALES HERNANDEZ";
            }

            // ALIAS para el Gobierno
            if (nombreLimpio.Contains("MINISTERIO DE HACIENDA") || nombreLimpio.Contains("GOBIERNO DE EL SALVADOR"))
            {
                return "MINISTERIO DE HACIENDA";
            }

            // Si es otro cliente distinto, simplemente lo devuelve limpio
            return nombreLimpio;
        }

        // =======================================================
        // EL CONSTRUCTOR DE LA ESTRUCTURA DE CARPETAS EXACTA
        // =======================================================
        private void GenerarRutas(VistaPreviaDte vista)
        {
            // 1. Pasamos tu nombre por el filtro de inteligencia
            vista.ReceptorLimpio = NormalizarNombreReceptor(vista.NombreReceptorOriginal);

            if (vista.FechaEmision != DateTime.MinValue)
            {
                // 2. Nombre del archivo: "08-01-2026 FCF FARMAVALUE.json"
                string fechaFormato = vista.FechaEmision.ToString("dd-MM-yyyy");
                vista.NombreArchivoPropuesto = $"{fechaFormato} {vista.TipoDocumentoCorto} {vista.EmpresaLimpia}.json";

                // 3. Calculamos Año y Mes
                string anoCarpeta = vista.FechaEmision.ToString("yyyy");
                CultureInfo culturaSV = new CultureInfo("es-SV");
                string numMes = vista.FechaEmision.ToString("MM");
                string nombreMes = vista.FechaEmision.ToString("MMMM", culturaSV);
                nombreMes = char.ToUpper(nombreMes[0]) + nombreMes.Substring(1);
                string carpetaMes = $"{numMes} - {nombreMes}";

                // 4. LA MAGIA: Armamos la ruta exacta SIN usar la empresa vendedora como carpeta
                // Ejemplo: NEFTALI ELI ROSALES HERNANDEZ \ 2026 \ 01 - Enero \ FCF
                vista.CarpetaDestinoPropuesta = Path.Combine(vista.ReceptorLimpio, anoCarpeta, carpetaMes, vista.TipoDocumentoCorto);
            }
            else
            {
                vista.NombreArchivoPropuesto = $"SIN_FECHA_{vista.EmpresaLimpia}.json";
                vista.CarpetaDestinoPropuesta = Path.Combine(vista.ReceptorLimpio, "REVISAR_MANUALMENTE");
            }
        }

        private JsonElement? EscanearProfundo(JsonElement elemento, string fragmentoBuscado, List<string>? cajaNegra, List<JsonDocument> boveda)
        {
            if (elemento.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty prop in elemento.EnumerateObject())
                {
                    if (cajaNegra != null && cajaNegra.Count < 20 && !cajaNegra.Contains(prop.Name))
                        cajaNegra.Add(prop.Name);

                    if (prop.Name.IndexOf(fragmentoBuscado, StringComparison.OrdinalIgnoreCase) >= 0)
                        return prop.Value;
                }

                foreach (JsonProperty prop in elemento.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Object || prop.Value.ValueKind == JsonValueKind.Array)
                    {
                        var resultado = EscanearProfundo(prop.Value, fragmentoBuscado, cajaNegra, boveda);
                        if (resultado != null) return resultado;
                    }
                    else if (prop.Value.ValueKind == JsonValueKind.String)
                    {
                        string texto = prop.Value.GetString() ?? "";
                        texto = texto.Trim(' ', '\n', '\r', '\t');
                        if (texto.StartsWith("{") || texto.StartsWith("["))
                        {
                            try
                            {
                                JsonDocument docEscondido = JsonDocument.Parse(texto);
                                boveda.Add(docEscondido);
                                var resultado = EscanearProfundo(docEscondido.RootElement, fragmentoBuscado, cajaNegra, boveda);
                                if (resultado != null) return resultado;
                            }
                            catch { }
                        }
                    }
                }
            }
            else if (elemento.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in elemento.EnumerateArray())
                {
                    var resultado = EscanearProfundo(item, fragmentoBuscado, cajaNegra, boveda);
                    if (resultado != null) return resultado;
                }
            }
            return null;
        }

        private string LimpiarTextoJson(string contenido)
        {
            int s1 = contenido.IndexOf('{');
            int s2 = contenido.IndexOf('[');
            int start = s1;
            if (start == -1 || (s2 != -1 && s2 < start)) start = s2;

            int e1 = contenido.LastIndexOf('}');
            int e2 = contenido.LastIndexOf(']');
            int end = e1;
            if (end < e2) end = e2;

            if (start >= 0 && end > start)
                return contenido.Substring(start, end - start + 1);

            return contenido;
        }

        private string ObtenerSiglasPorCodigo(string codigoTipoDte)
        {
            return codigoTipoDte switch
            {
                "01" => "FCF",
                "03" => "CCF",
                "04" => "NR",
                "05" => "NC",
                "06" => "ND",
                "07" => "CR",
                "08" => "CL",
                "11" => "FEX",
                "14" => "FSE",
                "15" => "CD",
                _ => "DTE"
            };
        }

        public DteCorreo ParsearJsonDte(byte[] bytes, string msgId, string subject)
        {
            try
            {
                string jsonString = Encoding.UTF8.GetString(bytes);
                var vista = AnalizarDocumentoJson(jsonString, "adjunto.json");
                return new DteCorreo { MessageId = msgId, Asunto = subject, FechaEmision = vista.FechaEmision, TipoDteCodigo = vista.TipoDocumentoCorto, TipoDteDescripcion = vista.TipoDocumentoCorto, RazonSocialEmisor = vista.NombreEmpresaOriginal, RutEmisor = "0000", RazonSocialReceptor = "CLIENTE" };
            }
            catch { return null; }
        }

        public static string SanitizeFolderName(string name) => TextHelper.LimpiarNombreParaCarpetaOArchivo(name ?? "CARPETA");
        public static string SanitizeFileName(string name) => TextHelper.LimpiarNombreParaCarpetaOArchivo(name ?? "archivo");
    }
}