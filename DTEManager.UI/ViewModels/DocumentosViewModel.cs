namespace DTEManager.UI.ViewModels;

public class DocumentosViewModel : BaseViewModel
{
    // Placeholder - se expandirá para gestión de cuentas
    private string _info = "Gestión de cuentas y configuración";
    public string Info { get => _info; set => SetProperty(ref _info, value); }
}