using DTEManager.Core.Models;

namespace DTEManager.Services.Interfaces
{
    public interface IProveedorCorreo
    {
        Task<List<DteCorreo>> BuscarDtesAsync(DateTime fechaDesde, DateTime fechaHasta);
        Task DescargarYOrganizarAsync(List<DteCorreo> dtes, string destinoBase);
        Task DeshacerSesionAsync();
        Task EliminarCorreosAsync(List<DteCorreo> dtes);
    }
}