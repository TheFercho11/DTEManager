// Archivo: DTEManager.Core/Helpers/TextHelper.cs
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace DTEManager.Core.Helpers
{
    public static class TextHelper
    {
        /// <summary>
        /// Limpia un texto para usarlo como nombre de carpeta o archivo:
        /// Quita acentos, convierte a mayúsculas, borra espacios dobles y quita caracteres prohibidos en Windows.
        /// </summary>
        public static string LimpiarNombreParaCarpetaOArchivo(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return "DESCONOCIDO";

            // 1. Quitar acentos (diacríticos) como á, é, í, ó, ú
            string textoNormalizado = texto.Normalize(NormalizationForm.FormD);
            StringBuilder constructorTexto = new StringBuilder();

            foreach (char letra in textoNormalizado)
            {
                UnicodeCategory categoria = CharUnicodeInfo.GetUnicodeCategory(letra);
                if (categoria != UnicodeCategory.NonSpacingMark)
                {
                    constructorTexto.Append(letra);
                }
            }
            string sinAcentos = constructorTexto.ToString().Normalize(NormalizationForm.FormC);

            // 2. Convertir todo a MAYÚSCULAS
            string enMayusculas = sinAcentos.ToUpper();

            // 3. Quitar caracteres que Windows NO permite en nombres de carpetas/archivos ( \ / : * ? " < > | )
            char[] caracteresInvalidos = Path.GetInvalidFileNameChars();
            foreach (char invalido in caracteresInvalidos)
            {
                enMayusculas = enMayusculas.Replace(invalido.ToString(), "");
            }

            // 4. Quitar espacios dobles o triples (convertirlos en un solo espacio)
            string sinEspaciosDobles = Regex.Replace(enMayusculas, @"\s+", " ");

            // 5. Quitar espacios vacíos al principio y al final, y devolver el resultado
            return sinEspaciosDobles.Trim();
        }
    }
}