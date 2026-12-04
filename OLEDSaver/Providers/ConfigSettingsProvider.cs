using System.Text.Json;
using OLEDSaver.Models;
using System;
using System.IO;
using System.Text;
using Serilog;

namespace OLEDSaver.Providers
{
    /// <summary>
    /// Bare bones implementation to load and save settings.
    /// </summary>
    public class ConfigSettingsProvider
    {
        private static readonly ILogger Log = Serilog.Log.ForContext<ConfigSettingsProvider>();

        #region Private fields

        private WindowConfigSettingsModel _windowConfigSettings;

        #endregion

        #region Constructors

        public ConfigSettingsProvider()
        {
            _windowConfigSettings = new WindowConfigSettingsModel();
        }

        #endregion

        #region Public Properties

        #endregion

        #region Methods

        public WindowConfigSettingsModel GetWindowConfigSettings()
        {
            return _windowConfigSettings;
        }

        public (bool Success, string Message) LoadConfigSettings(string filePath)
        {
            Log.Debug("Loading config settings from {FilePath}", filePath);
            try
            {
                if (string.IsNullOrEmpty(filePath)) throw new ArgumentNullException(nameof(filePath));

                var fileExists = File.Exists(filePath);
                Log.Debug("Config file existence: path={FilePath} exists={FileExists}", filePath, fileExists);
                if (!fileExists)
                    throw new FileNotFoundException(String.Format("Could not find file '{0}'.", filePath));

                var byteCount = new FileInfo(filePath).Length;
                Log.Debug("Reading config file {FilePath} bytes={ByteCount}", filePath, byteCount);
                string fileData = File.ReadAllText(filePath);
                WindowConfigSettingsModel? windowConfigSettings =
                    JsonSerializer.Deserialize<WindowConfigSettingsModel>(fileData);

                if (windowConfigSettings == null)
                {
                    Log.Warning("Config deserialization returned null: path={FilePath} bytes={ByteCount}",
                        filePath, byteCount);
                    return (false, "Error! Could not deserialize settings data!");
                }

                _windowConfigSettings = windowConfigSettings;
                Log.Information("Config settings loaded: path={FilePath} bytes={ByteCount}", filePath, byteCount);
                return (true, "Loaded Window config settings.");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to load config settings from {FilePath}", filePath);
                throw;
            }
        }

        public (bool Success, string Message) SaveConfigSettings(string filePath,
            WindowConfigSettingsModel windowConfigSettings)
        {
            if (string.IsNullOrEmpty(filePath)) throw new ArgumentNullException(nameof(filePath));
            ArgumentNullException.ThrowIfNull(windowConfigSettings, nameof(windowConfigSettings));

            Log.Debug("Saving config settings to {FilePath}", filePath);
            try
            {
                var fileExists = File.Exists(filePath);
                long? existingByteCount = fileExists ? new FileInfo(filePath).Length : null;
                Log.Debug("Config file before save: path={FilePath} exists={FileExists} bytes={ByteCount}",
                    filePath, fileExists, existingByteCount);

                string fileData = JsonSerializer.Serialize(windowConfigSettings,
                    new JsonSerializerOptions { WriteIndented = true });
                var serializedByteCount = Encoding.UTF8.GetByteCount(fileData);
                Log.Debug("Config serialization completed: path={FilePath} bytes={ByteCount}",
                    filePath, serializedByteCount);
                File.WriteAllText(filePath, fileData);
                var writtenByteCount = new FileInfo(filePath).Length;
                Log.Information("Config settings saved: path={FilePath} bytes={ByteCount}", filePath, writtenByteCount);
                return (true, "Config settings saved!");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to save config settings to {FilePath}", filePath);
                return (false, ex.Message);
            }
        }

        #endregion
    }
}