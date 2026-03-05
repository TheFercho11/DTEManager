using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using DTEManager.Core.Models;
using DTEManager.Services;

namespace DTEManager.UI.ViewModels
{
    public class ProcesarDteViewModel : BaseViewModel
    {
        private readonly DteParserService _parserService;
        private readonly ProveedorGmail _gmailService;

        private ObservableCollection<VistaPreviaDte> _listaDocumentos = new ObservableCollection<VistaPreviaDte>();
        public ObservableCollection<VistaPreviaDte> ListaDocumentos
        {
            get { return _listaDocumentos; }
            set { _listaDocumentos = value; OnPropertyChanged(nameof(ListaDocumentos)); }
        }

        private bool _estaCargando;
        public bool EstaCargando
        {
            get { return _estaCargando; }
            set { _estaCargando = value; OnPropertyChanged(nameof(EstaCargando)); }
        }

        private ObservableCollection<string> _cuentasDisponibles = new ObservableCollection<string>();
        public ObservableCollection<string> CuentasDisponibles
        {
            get { return _cuentasDisponibles; }
            set { _cuentasDisponibles = value; OnPropertyChanged(nameof(CuentasDisponibles)); }
        }

        private string _cuentaSeleccionada = "Todas las cuentas";
        public string CuentaSeleccionada
        {
            get { return _cuentaSeleccionada; }
            set { _cuentaSeleccionada = value; OnPropertyChanged(nameof(CuentaSeleccionada)); }
        }

        private DateTime _fechaDesde = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        public DateTime FechaDesde
        {
            get { return _fechaDesde; }
            set { _fechaDesde = value; OnPropertyChanged(nameof(FechaDesde)); }
        }

        private DateTime _fechaHasta = DateTime.Now;
        public DateTime FechaHasta
        {
            get { return _fechaHasta; }
            set { _fechaHasta = value; OnPropertyChanged(nameof(FechaHasta)); }
        }

        public ICommand AnalizarPruebaCommand { get; set; }
        public ICommand EscanearGmailCommand { get; set; }
        public ICommand GuardarDocumentosCommand { get; set; }

        public ProcesarDteViewModel()
        {
            _parserService = new DteParserService();
            _gmailService = new ProveedorGmail();

            AnalizarPruebaCommand = new RelayCommand(p => EjecutarAnalisisPruebaSeguro());
            EscanearGmailCommand = new RelayCommand(p => EjecutarEscanearGmailSeguro());
            GuardarDocumentosCommand = new RelayCommand(p => EjecutarGuardarDocumentosSeguro());

            CargarCuentasEnDropdown();
        }

        private void CargarCuentasEnDropdown()
        {
            CuentasDisponibles.Clear();
            CuentasDisponibles.Add("Todas las cuentas");

            var cuentasVinculadas = _gmailService.ObtenerCuentasVinculadas();
            foreach (var cuenta in cuentasVinculadas)
            {
                CuentasDisponibles.Add(cuenta.CorreoElectronico);
            }
            CuentaSeleccionada = "Todas las cuentas";
        }

        private async void EjecutarEscanearGmailSeguro()
        {
            try { await EjecutarEscanearGmail(); }
            catch (Exception ex) { MessageBox.Show($"Error crítico en el botón: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void EjecutarAnalisisPruebaSeguro()
        {
            try { EjecutarAnalisisPrueba(); }
            catch (Exception ex) { MessageBox.Show($"Error al abrir PC: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void EjecutarGuardarDocumentosSeguro()
        {
            try { EjecutarGuardarDocumentos(); }
            catch (Exception ex) { MessageBox.Show($"Error al guardar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private async Task EjecutarEscanearGmail()
        {
            EstaCargando = true;
            ListaDocumentos.Clear();

            // Si ves este mensaje en la tabla, el botón reaccionó perfectamente
            ListaDocumentos.Add(new VistaPreviaDte { NombreArchivoOriginal = $"Buscando facturas en {CuentaSeleccionada}... ¡Esto puede tardar unos segundos!" });

            try
            {
                // =================================================================
                // LA MAGIA ANTI-CONGELAMIENTO: Mandamos a Google al fondo (Task.Run)
                // =================================================================
                var rutasNube = await Task.Run(async () =>
                {
                    return await _gmailService.DescargarAdjuntosDte(FechaDesde, FechaHasta, 50, CuentaSeleccionada);
                });

                ListaDocumentos.Clear();

                if (rutasNube.Count == 0)
                {
                    ListaDocumentos.Add(new VistaPreviaDte { NombreArchivoOriginal = "No se encontraron facturas nuevas o ya están marcadas como leídas." });
                    return;
                }

                foreach (string rutaArchivo in rutasNube)
                {
                    try
                    {
                        string contenidoJson = File.ReadAllText(rutaArchivo);
                        string nombreOriginal = Path.GetFileName(rutaArchivo);

                        VistaPreviaDte resultado = _parserService.AnalizarDocumentoJson(contenidoJson, nombreOriginal);
                        resultado.RutaArchivoLocalOriginal = rutaArchivo;

                        ListaDocumentos.Add(resultado);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                ListaDocumentos.Clear();
                MessageBox.Show($"Problema con Google: {ex.Message}", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                EstaCargando = false;
            }
        }

        private void EjecutarAnalisisPrueba()
        {
            OpenFileDialog ventanaArchivos = new OpenFileDialog { Multiselect = true, Filter = "JSON (*.json)|*.json" };
            if (ventanaArchivos.ShowDialog() == true)
            {
                ListaDocumentos.Clear();
                foreach (string ruta in ventanaArchivos.FileNames)
                {
                    try
                    {
                        VistaPreviaDte resultado = _parserService.AnalizarDocumentoJson(File.ReadAllText(ruta), Path.GetFileName(ruta));
                        resultado.RutaArchivoLocalOriginal = ruta;
                        ListaDocumentos.Add(resultado);
                    }
                    catch { }
                }
            }
        }

        private void EjecutarGuardarDocumentos()
        {
            if (ListaDocumentos.Count == 0) return;

            OpenFolderDialog ventanaCarpeta = new OpenFolderDialog { Title = "Selecciona la carpeta principal..." };
            if (ventanaCarpeta.ShowDialog() == true)
            {
                string carpetaBase = ventanaCarpeta.FolderName;
                int contadorGuardados = 0;

                foreach (var doc in ListaDocumentos)
                {
                    if (doc.Estado.Contains("Error") || string.IsNullOrEmpty(doc.CarpetaDestinoPropuesta)) continue;

                    try
                    {
                        string rutaFinalCarpeta = Path.Combine(carpetaBase, doc.CarpetaDestinoPropuesta);
                        Directory.CreateDirectory(rutaFinalCarpeta);

                        string rutaFinalJson = Path.Combine(rutaFinalCarpeta, doc.NombreArchivoPropuesto);
                        File.Copy(doc.RutaArchivoLocalOriginal, rutaFinalJson, true);

                        string rutaPdfOriginal = Path.Combine(Path.GetDirectoryName(doc.RutaArchivoLocalOriginal) ?? "", Path.GetFileNameWithoutExtension(doc.RutaArchivoLocalOriginal) + ".pdf");
                        if (File.Exists(rutaPdfOriginal)) File.Copy(rutaPdfOriginal, Path.Combine(rutaFinalCarpeta, Path.GetFileNameWithoutExtension(doc.NombreArchivoPropuesto) + ".pdf"), true);

                        doc.Estado = "✅ ¡Guardado!";
                        contadorGuardados++;
                    }
                    catch { }
                }
                var copiaTemporal = new ObservableCollection<VistaPreviaDte>(ListaDocumentos);
                ListaDocumentos = copiaTemporal;
                MessageBox.Show($"¡Éxito! Se organizaron {contadorGuardados} documentos.", "Completado", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}