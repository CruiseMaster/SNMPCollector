using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.ServiceProcess;
using Timer = System.Timers.Timer;

namespace SNMPCollectorCore
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);

            var isServiceInstalled = IsSNMMPCollectorServiceInstalled();

            PrintHelpScreenIfNeeded(args);
            InstallServiceWhenNeeded(args);
            UninstallServiceWhenNeeded(args);
            StartServiceWhenNeeded(args);
            StopServiceWhenNeeded(args);

            if (!Configuration.ConfigurationLoaded)
                Configuration.LoadConfiguration();

            var connectionString = string.Empty;

            switch (Configuration.DatabaseType.ToLower())
            {
                case "mysql":
                case "mariadb":
                    connectionString =
                        $"Server={Configuration.DatabaseAddress};Database={Configuration.DatabaseSchema};User={Configuration.DatabaseUsername};Password={Configuration.DatabasePassword};";
                    builder.Services.AddSingleton<ISnmpDbWriter>(_ => new MariaDbWriter(connectionString));
                    break;
                case "oracle":
                    connectionString =
                        $"DATA SOURCE={Configuration.DatabaseAddress}/{Configuration.DatabaseSchema};PERSIST SECURITY INFO=True;USER ID={Configuration.DatabaseUsername}; password={Configuration.DatabasePassword};";
                    builder.Services.AddSingleton<ISnmpDbWriter>(_ => new OracleDbWriter(connectionString));
                    break;
                default:
                    throw new NotSupportedException("Unbekannter DB-Provider");
            }


            builder.Services.AddHostedService<Worker>();
            builder.Services.AddWindowsService(options => { options.ServiceName = "SNMP-Collector"; });

            var host = builder.Build();

            if (!isServiceInstalled)
                Console.WriteLine(
                    "Der Dienst 'SNMP-Collector' ist nicht installiert.\r\nStarten Sie dieses Programm mit dem Parameter '-installService', um den Dienst zu installieren.\r\nAlso: " +
                    Path.Combine(Environment.CurrentDirectory, Assembly.GetExecutingAssembly().GetName().Name) +
                    ".exe" + " -installService");

            var t = new Timer(new TimeSpan(0, 12, 0, 0));
            t.AutoReset = true;
            t.Elapsed += (sender, e) => { GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false, false); };
            t.Start();

            host.Run();
        }

        private static void PrintHelpScreenIfNeeded(string[] args)
        {
            var needPrintigHelpText = false;

            foreach (var entry in args)
            {
                if (entry.ToLower().Contains("-?"))
                    needPrintigHelpText = true;
                else if (entry.ToLower().Contains("/?"))
                    needPrintigHelpText = true;
            }

            if (!needPrintigHelpText)
                return;


            Console.WriteLine("This service is meant to receive SNNP-Datagrams and store them to a database provided.\r\n");
            Console.WriteLine("Known parameters:");
            Console.WriteLine("-InstallService -> Installs the SNMP-Collector as Windows-Service on this location.");
            Console.WriteLine("-UnInstallService -> Uninstalls the SNMP-Collector as Windows-Service on any location.");
            Console.WriteLine("-StartService -> Starts the SNMP-Collector as Windows-Service on any location.");
            Console.WriteLine("-StopService -> Stops the SNMP-Collector as Windows-Service on any location.");
            Console.WriteLine("-? -> Prints this help-text.\r\n");
            Console.WriteLine("Any of the parameters above terminates the program-instance after performing the desired action.");
            Environment.Exit(0);
        }

        private static void StopServiceWhenNeeded(string[] args)
        {
            var neededStopping = false;

            foreach (var entry in args)
            {
                if (entry.ToLower().Contains("-stopservice"))
                    neededStopping = true;
            }

            if (!neededStopping)
                return;

            var services = ServiceController.GetServices();

            foreach (var service in services)
            {
                if (service.DisplayName.Equals("SNMP-Collector"))
                {
                    if (service.Status == ServiceControllerStatus.Stopped)
                    {
                        Console.WriteLine("Service already stopped.");
                        Environment.Exit(0);
                    }
                    else if (service.Status == ServiceControllerStatus.Running)
                    {
                        service.Stop();
                        Thread.Sleep(5000);
                        service.Refresh();
                        if (service.Status == ServiceControllerStatus.Stopped)
                        {
                            Console.WriteLine("Service stopped successfully.");
                            Environment.Exit(0);
                        }
                        else
                        {
                            Console.WriteLine("Error in stopping the service.");
                            Environment.Exit(1);
                        }
                    }
                }
            }

            Console.WriteLine("Service 'SNMP-Collector' could not have been found.");
            Environment.Exit(1);
        }

        private static void StartServiceWhenNeeded(string[] args)
        {
            var neededStarting = false;

            foreach (var entry in args)
            {
                if (entry.ToLower().Contains("-startservice"))
                    neededStarting = true;
            }

            if (!neededStarting)
                return;

            var services = ServiceController.GetServices();

            foreach (var service in services)
            {
                if (service.DisplayName.Equals("SNMP-Collector"))
                {
                    if (service.Status == ServiceControllerStatus.Running)
                    {
                        Console.WriteLine("Service already running.");
                        Environment.Exit(0);
                    }
                    else if (service.Status == ServiceControllerStatus.Stopped)
                    {
                        service.Start();
                        Thread.Sleep(5000);
                        service.Refresh();
                        if (service.Status == ServiceControllerStatus.Running)
                        {
                            Console.WriteLine("Service started successfully.");
                            Environment.Exit(0);
                        }
                        else
                        {
                            Console.WriteLine("Error in starting the service.");
                            Environment.Exit(1);
                        }
                    }
                }
            }

            Console.WriteLine("Service 'SNMP-Collector' could not have been found.");
            Environment.Exit(1);
        }

        private static void UninstallServiceWhenNeeded(string[] args)
        {
            var needUninstall = false;

            foreach (var entry in args)
            {
                if (entry.ToLower().Contains("-uninstallservice"))
                    needUninstall = true;
            }

            if (!needUninstall)
                return;

            var p = new Process();
            p.StartInfo = new ProcessStartInfo()
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                FileName = "sc.exe",
                Arguments = " stop \"SNMP-Collector\""
            };

            p.Start();
            p.WaitForExit();

            if (p.ExitCode != 0)
            {
                var service = ServiceController.GetServices().SingleOrDefault(e => e.DisplayName.Equals("SNMP-Collector"));
                if (service != null)
                {
                    if (service.Status != ServiceControllerStatus.Stopped)
                    {
                        Console.WriteLine("Error stopping the service.");
                        Environment.Exit(1);
                    }
                }
                else
                {
                    Console.WriteLine("Error stopping the service.");
                    Environment.Exit(1);
                }
            }

            p = new Process();
            p.StartInfo = new ProcessStartInfo()
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                FileName = "sc.exe",
                Arguments = " delete \"SNMP-Collector\""
            };

            p.Start();
            p.WaitForExit();

            if (p.ExitCode != 0)
            {
                Console.WriteLine("Error deleting the service.");
                Environment.Exit(1);
            }

            Console.WriteLine("Successfully uninstalled the service.");
            Environment.Exit(0);
        }

        private static void InstallServiceWhenNeeded(string[] args)
        {
            var needInstall = false;

            foreach (var entry in args)
            {
                if (entry.ToLower().Contains("-installservice"))
                    needInstall = true;
            }

            if (!needInstall)
                return;

            var p = new Process();
            p.StartInfo = new ProcessStartInfo()
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                FileName = "sc.exe",
                Arguments = " create \"SNMP-Collector\" binpath=" + Path.Combine(Environment.CurrentDirectory, Assembly.GetExecutingAssembly().GetName().Name) +
                            ".exe"
            };

            p.Start();
            p.WaitForExit();

            if (p.ExitCode != 0)
            {
                Console.WriteLine("Error creating the service.");
                Environment.Exit(1);
            }

            p = new Process();
            p.StartInfo = new ProcessStartInfo()
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                FileName = "sc.exe",
                Arguments = " failure \"SNMP-Collector\" reset=0 actions=restart/10000/restart/10000/restart/10000"
            };

            p.Start();
            p.WaitForExit();

            p = new Process();
            p.StartInfo = new ProcessStartInfo()
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                FileName = "sc.exe",
                Arguments =
                    " description \"SNMP-Collector\" \"Dieser Dienst sammelt SNMP-Nachrichten und schreibt die Datagramme in eine spezifizierte Datenbank.\""
            };

            p.Start();
            p.WaitForExit();

            p = new Process();
            p.StartInfo = new ProcessStartInfo()
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                FileName = "sc.exe",
                Arguments =
                    " config \"SNMP-Collector\" start= delayed-auto"
            };

            p.Start();
            p.WaitForExit();

            if (p.ExitCode == 0)
                Console.WriteLine("Successfully installed as Service");
            else
                Console.WriteLine("Error configuring the service.");

            Environment.Exit(0);
        }

        private static bool IsSNMMPCollectorServiceInstalled()
        {
            var services = ServiceController.GetServices();

            foreach (var service in services)
            {
                if (service.DisplayName.Equals("SNMP-Collector"))
                    return true;
            }

            return false;
        }
    }
}