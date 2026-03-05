using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using DTEManager.Core.Models;
using DTEManager.Services;

namespace DTEManager.UI.ViewModels
{
    public class CuentasViewModel : BaseViewModel
    {
        private readonly ProveedorGmail _gmailService;

        public ObservableCollection<CuentaConectada> ListaCuentas { get; set; } = new ObservableCollection<CuentaConectada>();

        private string _alias = string.Empty;
        public string Alias { get { return _alias; } set { _alias = value; OnPropertyChanged(nameof(Alias)); } }

        private string _correo = string.Empty;
        public string Correo { get { return _correo; } set { _correo = value; OnPropertyChanged(nameof(Correo)); } }

        private bool _esGmail = true;
        public bool EsGmail
        {
            get { return _esGmail; }
            set
            {
                _esGmail = value;
                OnPropertyChanged(nameof(EsGmail));
                OnPropertyChanged(nameof(EsImap));
            }
        }

        public bool EsImap
        {
            get { return !_esGmail; }
            set
            {
                _esGmail = !value;
                OnPropertyChanged(nameof(EsGmail));
                OnPropertyChanged(nameof(EsImap));
            }
        }

        private string _servidor = string.Empty;
        public string Servidor { get { return _servidor; } set { _servidor = value; OnPropertyChanged(nameof(Servidor)); } }

        private int _puerto = 993;
        public int Puerto { get { return _puerto; } set { _puerto = value; OnPropertyChanged(nameof(Puerto)); } }

        private bool _usarSsl = true;
        public bool UsarSsl { get { return _usarSsl; } set { _usarSsl = value; OnPropertyChanged(nameof(UsarSsl)); } }

        private string _usuarioImap = string.Empty;
        public string UsuarioImap { get { return _usuarioImap; } set { _usuarioImap = value; OnPropertyChanged(nameof(UsuarioImap)); } }

        private string _contrasena = string.Empty;
        public string Contrasena { get { return _contrasena; } set { _contrasena = value; OnPropertyChanged(nameof(Contrasena)); } }

        public ICommand GuardarCuentaCommand { get; }
        public ICommand EliminarCuentaCommand { get; }

        public CuentasViewModel()
        {
            _gmailService = new ProveedorGmail();
            GuardarCuentaCommand = new RelayCommand(async (p) => await EjecutarGuardarCuenta());
            EliminarCuentaCommand = new RelayCommand(EjecutarEliminarCuenta);

            CargarCuentas();
        }

        private void CargarCuentas()
        {
            ListaCuentas.Clear();
            var cuentasGmail = _gmailService.ObtenerCuentasVinculadas();
            foreach (var cuenta in cuentasGmail)
            {
                cuenta.EsGmail = true;
                cuenta.Alias = $"Gmail: {cuenta.CorreoElectronico}";
                ListaCuentas.Add(cuenta);
            }
        }

        private async Task EjecutarGuardarCuenta()
        {
            if (EsGmail)
            {
                string resultado = await _gmailService.VincularNuevaCuentaAsync();
                MessageBox.Show(resultado, "Gestor de Cuentas", MessageBoxButton.OK, MessageBoxImage.Information);
                CargarCuentas();
            }
            else
            {
                MessageBox.Show($"¡Diseño listo! Pronto conectaremos la cuenta IMAP: {Correo} al servidor {Servidor}", "Modo IMAP", MessageBoxButton.OK, MessageBoxImage.Information);
                Alias = ""; Correo = ""; Servidor = ""; Contrasena = ""; UsuarioImap = "";
            }
        }

        // ========================================================
        // ELIMINAR CUENTA (AHORA CON LÓGICA DE BORRADO REAL)
        // ========================================================
        private void EjecutarEliminarCuenta(object? parametro)
        {
            if (parametro is CuentaConectada cuenta)
            {
                // 1. Le preguntamos si está seguro de borrarla (para evitar clics por accidente)
                MessageBoxResult confirmacion = MessageBox.Show(
                    $"¿Estás completamente seguro de que deseas desvincular y eliminar la cuenta {cuenta.CorreoElectronico}?",
                    "Confirmar Eliminación",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                // 2. Si dice que sí, la borramos del disco duro
                if (confirmacion == MessageBoxResult.Yes)
                {
                    bool exito = _gmailService.EliminarCuenta(cuenta.CorreoElectronico);

                    if (exito)
                    {
                        MessageBox.Show($"La cuenta {cuenta.CorreoElectronico} ha sido eliminada.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                        CargarCuentas(); // Recargamos la tabla para que desaparezca visualmente
                    }
                    else
                    {
                        MessageBox.Show("Hubo un error al intentar eliminar la cuenta.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}