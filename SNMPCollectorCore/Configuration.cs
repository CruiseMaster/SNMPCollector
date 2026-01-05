using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using IniParser;
using IniParser.Model;

namespace SNMPCollectorCore
{
    public static class Configuration
    {
        public static string ConfigFilePath { get; set; }
        public static int ListenPort { get; set; }
        public static string DatabaseAddress { get; set; }
        public static string DatabaseUsername { get; set; }
        public static string DatabasePassword { get; set; }
        public static string DatabaseType { get; set; }
        public static string DatabaseSchema { get; set; }
        public static bool IsDatabasePasswordCrypted { get; set; }
        public static bool IsDatabaseUsingUTCTime { get; set; }

        public static event EventHandler ConfigurationChanged;

        public static bool ConfigurationLoaded = false;

        private static FileSystemWatcher _fileSystemWatcher;


        public static void LoadConfiguration()
        {
            if (ConfigurationLoaded)
                return;

            var args = Environment.GetCommandLineArgs();

            if (args.Length < 2)
            {
                // Keine Konfigurations-Datei konfiguriert, standard nehmen

                ConfigFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini");
            }
            else
            {
                ConfigFilePath = args[1];
            }

            LoadConfigurationFile();

            ConfigurationLoaded = true;
        }

        private static void WriteConfigurationFile()
        {
            try
            {
                var fp = new FileIniDataParser();
                var iniData = new IniData();

                iniData["SNMP"]["Port"] = ListenPort.ToString();
                iniData["Database"]["DatabaseAddress"] = DatabaseAddress;
                iniData["Database"]["DatabaseUsername"] = DatabaseUsername;
                iniData["Database"]["DatabasePassword"] = DatabasePassword;
                iniData["Database"]["DatabaseType"] = DatabaseType;
                iniData["Database"]["DatabaseSchema"] = DatabaseSchema;
                iniData["Database"]["UseUTC"] = IsDatabaseUsingUTCTime.ToString();
                iniData["Database"]["IsDatabasePasswordCrypted"] = IsDatabasePasswordCrypted.ToString();

                fp.WriteFile(ConfigFilePath, iniData);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        private static void LoadConfigurationFile(bool inherited = false)
        {
            try
            {
                var fp = new FileIniDataParser();

                if (!File.Exists(ConfigFilePath))
                {
                    ListenPort = 162;
                    DatabaseAddress = "127.0.0.1";
                    DatabaseUsername = "MyUserName";
                    DatabasePassword = "MyPassword";
                    DatabaseType = "MariaDB";
                    DatabaseSchema = "SNMPCollector";
                    IsDatabaseUsingUTCTime = false;
                    IsDatabasePasswordCrypted = false;

                    WriteConfigurationFile();
                }
                else
                {
                    var iniData = fp.ReadFile(ConfigFilePath);
                    var tmpPort = -1;
                    int.TryParse(iniData["SNMP"]["Port"], out tmpPort);
                    if (tmpPort > 0)
                        ListenPort = tmpPort;

                    DatabaseAddress = iniData["Database"]["DatabaseAddress"];
                    DatabaseUsername = iniData["Database"]["DatabaseUsername"];
                    DatabasePassword = iniData["Database"]["DatabasePassword"];
                    DatabaseType = iniData["Database"]["DatabaseType"];
                    DatabaseSchema = iniData["Database"]["DatabaseSchema"];

                    var tmpIsCrypted = false;
                    bool.TryParse(iniData["Database"]["IsDatabasePasswordCrypted"], out tmpIsCrypted);

                    IsDatabasePasswordCrypted = tmpIsCrypted;

                    tmpIsCrypted = false;
                    bool.TryParse(iniData["Database"]["UseUTC"], out tmpIsCrypted);

                    IsDatabaseUsingUTCTime = tmpIsCrypted;

                    if (IsDatabasePasswordCrypted)
                    {
                        DatabasePassword = DecryptEncryptedPassword(DatabasePassword);
                        IsDatabasePasswordCrypted = false;
                    }
                    else
                    {
                        if (!DatabasePassword.Equals("MyPassword"))
                        {
                            var encryptedDBPassword = DatabasePassword;
                            DatabasePassword = CryptNonEncryptedPassword(DatabasePassword);
                            IsDatabasePasswordCrypted = true;

                            WriteConfigurationFile();

                            DatabasePassword = encryptedDBPassword;
                        }
                    }
                }

                if (inherited)
                    return;

                _fileSystemWatcher = new FileSystemWatcher(new FileInfo(ConfigFilePath).Directory.FullName);
                _fileSystemWatcher.Changed += (sender, e) =>
                {
                    if (e.FullPath.Trim().ToLower().Equals(ConfigFilePath.Trim().ToLower()))
                    {
                        LoadConfigurationFile(true);

                        if (ConfigurationChanged != null)
                            ConfigurationChanged.Invoke(null, EventArgs.Empty);
                    }
                };

                _fileSystemWatcher.IncludeSubdirectories = false;
                _fileSystemWatcher.EnableRaisingEvents = true;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        private static string CryptNonEncryptedPassword(string password)
        {
            byte[] encrypted = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(password),
                optionalEntropy: null,
                scope: DataProtectionScope.LocalMachine);

            return Convert.ToBase64String(encrypted);
        }

        private static string DecryptEncryptedPassword(string encryptedPassword)
        {
            byte[] decrypted = ProtectedData.Unprotect(
                Convert.FromBase64String(encryptedPassword),
                optionalEntropy: null,
                scope: DataProtectionScope.LocalMachine);

            return Encoding.UTF8.GetString(decrypted);
        }
    }
}