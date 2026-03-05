using System.Windows.Input;

namespace DTEManager.UI.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        // El "= null!" evita el error de variables vacías en C# moderno
        private BaseViewModel _viewModelActual = null!;
        public BaseViewModel ViewModelActual
        {
            get { return _viewModelActual; }
            set { _viewModelActual = value; OnPropertyChanged(nameof(ViewModelActual)); }
        }

        public ICommand MostrarDashboardCommand { get; }
        public ICommand MostrarProcesarDteCommand { get; }
        public ICommand MostrarCuentasCommand { get; }

        public MainViewModel()
        {
            MostrarDashboardCommand = new RelayCommand(o => ViewModelActual = new DashboardViewModel());
            MostrarProcesarDteCommand = new RelayCommand(o => ViewModelActual = new ProcesarDteViewModel());
            MostrarCuentasCommand = new RelayCommand(o => ViewModelActual = new CuentasViewModel());

            // Hice que arranque en Cuentas directamente para que lo pruebes rápido
            ViewModelActual = new CuentasViewModel();
        }
    }
}