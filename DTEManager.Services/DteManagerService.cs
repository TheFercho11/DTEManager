// Archivo: DTEManager.Services/DteManagerService.cs
using System.Threading;
using System.Threading.Tasks;

namespace DTEManager.Services
{
    public class DteManagerService
    {
        // Constructor que recibe lo que App.xaml.cs le envía, para que no marque error
        public DteManagerService(object configManager, object parser, object loggerFactory)
        {
        }

        public async Task IniciarAsync(CancellationToken cancellationToken)
        {
            // Ya no usamos el escáner de fondo antiguo, ahora usamos el botón de la interfaz
            await Task.CompletedTask;
        }

        public async Task DetenerAsync(CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
        }
    }
}