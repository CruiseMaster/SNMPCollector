using Lextm.SharpSnmpLib.Messaging;
using Lextm.SharpSnmpLib.Security;
using System.Net;
using System.Net.Sockets;
using Timer = System.Timers.Timer;

namespace SNMPCollectorCore
{
    public class Worker(ILogger<Worker> logger, ISnmpDbWriter writer) : BackgroundService
    {
        public bool ShuttingDown { get; set; }
        public event EventHandler<SNMPMessage> MessagesReceived;
        private CancellationToken _stoppingToken;
        private event EventHandler connectionClosed;
        private ISnmpDbWriter _writer;
        private ushort _gcCount;

        private IPEndPoint endpoint;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _stoppingToken = stoppingToken;
            _writer = writer;
            _gcCount = 0;
            Configuration.LoadConfiguration();
            Configuration.ConfigurationChanged += HandleConfigurationChanged;
            ShuttingDown = false;

            endpoint = new IPEndPoint(IPAddress.Any, Configuration.ListenPort);
            var listener = new UdpClient(endpoint);

            while (!stoppingToken.IsCancellationRequested && !ShuttingDown)
            {
                try
                {
                    var remoteEndpoint = new IPEndPoint(IPAddress.Any, Configuration.ListenPort);
                    var data = await listener.ReceiveAsync(stoppingToken);
                    remoteEndpoint = data.RemoteEndPoint;
                    Task.Factory.StartNew(async () => await HandleIncommingMessage(data.Buffer, remoteEndpoint));
                }
                catch (OperationCanceledException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                }


                //if (logger.IsEnabled(LogLevel.Information))
                //{
                //    logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                //}
            }

            listener.Close();
            listener.Dispose();

            if (connectionClosed != null)
                connectionClosed.Invoke(this, EventArgs.Empty);
        }

        private void HandleConfigurationChanged(object sender, EventArgs args)
        {
            ShuttingDown = true;
            var newService = new Worker(logger, _writer);
            newService.MessagesReceived += MessagesReceived;
            connectionClosed += async (connectionClosedSender, e) => { await newService.ExecuteAsync(_stoppingToken); };
            Configuration.ConfigurationChanged -= HandleConfigurationChanged;
            var senderEndpoint = new IPEndPoint(IPAddress.Loopback, endpoint.Port);
            var udpSender = new UdpClient();
            udpSender.Connect(senderEndpoint);
            udpSender.Send(new byte[] {0}, 0);
            udpSender.Close();
        }

        private async Task HandleIncommingMessage(byte[] data, IPEndPoint sender)
        {
            try
            {
                var messageList = MessageFactory.ParseMessages(data, new UserRegistry());
                if (MessagesReceived != null)
                    MessagesReceived.Invoke(this, new SNMPMessage() {Messages = messageList, Sender = sender});

                await _writer.SaveAsync(new SNMPMessage() {Messages = messageList, Sender = sender});
                _gcCount++;

                if (_gcCount > 500)
                {
                    GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false, false);
                    _gcCount = 0;

                    //Console.WriteLine("GC Collect");
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
        }
    }

    public class SNMPMessage
    {
        public IList<ISnmpMessage> Messages { get; set; }
        public IPEndPoint Sender { get; set; }
    }
}