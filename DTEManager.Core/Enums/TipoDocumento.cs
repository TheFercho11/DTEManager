namespace DTEManager.Core.Enums
{
    public enum TipoDocumento
    {
        FCF = 1,   // 01 - Factura consumidor final
        CCF = 3,   // 03 - Comprobante de crédito fiscal
        NC = 4,   // 04 - Nota de crédito
        ND = 5,   // 05 - Nota de débito
        CR = 7    // 07 - Comprobante de retención
    }

    public static class TipoDocumentoHelper
    {
        private static readonly Dictionary<string, string> Descripciones = new()
        {
            { "01", "Factura consumidor final (FCF)" },
            { "03", "Comprobante de crédito fiscal (CCF)" },
            { "04", "Nota de crédito" },
            { "05", "Nota de débito" },
            { "07", "Comprobante de retención (CR)" }
        };

        private static readonly Dictionary<string, string> Carpetas = new()
        {
            { "01", "FCF" },
            { "03", "CCF" },
            { "04", "NC" },
            { "05", "ND" },
            { "07", "CR" }
        };

        public static string ObtenerDescripcion(string codigo)
            => Descripciones.TryGetValue(codigo, out var desc) ? desc : $"Tipo {codigo}";

        public static string ObtenerNombreCarpeta(string codigo, string textoFallback)
            => Carpetas.TryGetValue(codigo, out var carpeta) ? carpeta : textoFallback;
    }
}