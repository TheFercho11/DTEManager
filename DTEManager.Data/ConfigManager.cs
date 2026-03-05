using System.Text.Json;
using DTEManager.Data.Models;
using Microsoft.Extensions.Logging;

namespace DTEManager.Data
{
    public class ConfigManager
    {
        private readonly string _appDir;
        private readonly string _cuentasPath;
        private readonly string _credentialsPath;
        private readonly ILogger<ConfigManager> _logger;

        public string AppDir => _appDir;
        public string CredentialsPath => _credentialsPath;

        public ConfigManager(ILogger<ConfigManager> logger)
        {
            _logger = logger;

            // Equivalente a appdirs.user_data_dir
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _appDir = Path.Combine(appData, "SCC Auditoria DTE");
            Directory.CreateDirectory(_appDir);

            _cuentasPath = Path.Combine(_appDir, "cuentas.json");
            _credentialsPath = Path.Combine(_appDir, "credentials.json");

            EnsureCuentasJson();
            _logger.LogInformation("ConfigManager inicializado. AppDir: {AppDir}", _appDir);
        }

        private void EnsureCuentasJson()
        {
            if (!File.Exists(_cuentasPath))
            {
                var defaultData = new CuentasData();
                SaveCuentasData(defaultData);
                _logger.LogInformation("Creado cuentas.json inicial");
            }
        }

        public CuentasData LoadCuentasData()
        {
            try
            {
                var json = File.ReadAllText(_cuentasPath);
                return JsonSerializer.Deserialize<CuentasData>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? new CuentasData();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar cuentas.json");
                return new CuentasData();
            }
        }

        public void SaveCuentasData(CuentasData data)
        {
            try
            {
                var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
                {
                    WriteIndented = true
                });
                File.WriteAllText(_cuentasPath, json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar cuentas.json");
            }
        }

        public List<CuentaConfig> GetCuentas() => LoadCuentasData().Cuentas;

        public CuentaConfig? GetCuentaActiva()
        {
            var data = LoadCuentasData();
            return data.Cuentas.FirstOrDefault(c => c.Id == data.CuentaActivaId);
        }

        public void SetCuentaActiva(string? cuentaId)
        {
            var data = LoadCuentasData();
            data.CuentaActivaId = cuentaId;
            SaveCuentasData(data);
        }

        public void AddOrUpdateCuenta(CuentaConfig cuenta)
        {
            var data = LoadCuentasData();
            var idx = data.Cuentas.FindIndex(c => c.Id == cuenta.Id);
            if (idx >= 0)
                data.Cuentas[idx] = cuenta;
            else
                data.Cuentas.Add(cuenta);
            SaveCuentasData(data);
        }

        public void EliminarCuenta(string cuentaId)
        {
            var data = LoadCuentasData();
            data.Cuentas.RemoveAll(c => c.Id == cuentaId);
            if (data.CuentaActivaId == cuentaId)
                data.CuentaActivaId = null;
            SaveCuentasData(data);
        }

        public string GetTokenPath(CuentaConfig cuenta)
        {
            var tokenFile = cuenta.TokenFile ?? "token.json";
            return Path.Combine(_appDir, tokenFile);
        }
    }
}