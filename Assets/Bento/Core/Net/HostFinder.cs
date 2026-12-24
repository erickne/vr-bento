using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Bento.Core
{
    /// <summary>
    /// Procura o anfitrião sem multicast (que no iOS pede permissão especial da Apple): tenta abrir TCP na porta
    /// do jogo em todos os endereços da sub-rede /24 de uma vez, com tempo curto, e repete enquanto não acha.
    /// Achou quando o outro lado responde com um Hello compatível. Roda numa thread própria.
    /// </summary>
    public sealed class HostFinder : IDisposable
    {
        /// <summary>Quanto cada rodada espera as conexões abrirem, em ms.</summary>
        public const int ProbeTimeoutMs = 500;
        /// <summary>Quanto espera o Hello depois de conectar, em ms.</summary>
        public const int HelloTimeoutMs = 800;
        /// <summary>Pausa entre rodadas, em ms.</summary>
        public const int RetryMs = 2000;

        private readonly int _port;
        private readonly IReadOnlyList<IPAddress> _fixed;
        private readonly ManualResetEvent _stop = new ManualResetEvent(false);
        private volatile bool _disposed;
        private readonly object _gate = new object();
        private IPEndPoint _found;
        private NetMessage _hello;

        /// <summary>candidates nulo = a sub-rede /24 deste aparelho. Os testes passam só o loopback.</summary>
        public HostFinder(int port = NetSession.DefaultPort, IReadOnlyList<IPAddress> candidates = null)
        {
            _port = port;
            _fixed = candidates;
        }

        /// <summary>Endereço do anfitrião achado (null enquanto procura).</summary>
        public IPEndPoint Found { get { lock (_gate) return _found; } }
        /// <summary>O Hello do anfitrião achado (personagem e fase dele).</summary>
        public NetMessage HostHello { get { lock (_gate) return _hello; } }
        /// <summary>Quantas rodadas de procura já terminaram.</summary>
        public int Rounds { get; private set; }

        /// <summary>Começa a procurar em segundo plano.</summary>
        public void Start() => new Thread(Loop) { IsBackground = true, Name = "BentoHostFinder" }.Start();

        private void Loop()
        {
            try
            {
                while (!_disposed && Found == null)
                {
                    var candidates = _fixed ?? SubnetCandidates();
                    Probe(candidates);
                    Rounds++;
                    if (Found != null || _stop.WaitOne(RetryMs)) break;
                }
            }
            catch (Exception) { } // nada de rede derruba o jogo
        }

        private void Probe(IReadOnlyList<IPAddress> candidates)
        {
            var sockets = new List<Socket>();
            var tasks = new List<Task>();
            foreach (var address in candidates)
            {
                try
                {
                    var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    sockets.Add(socket);
                    var task = socket.ConnectAsync(new IPEndPoint(address, _port));
                    _ = task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                    tasks.Add(task);
                }
                catch (Exception) { }
            }
            try { Task.WaitAll(tasks.ToArray(), ProbeTimeoutMs); } catch (Exception) { }

            foreach (var socket in sockets)
            {
                if (_disposed || Found != null) break;
                try
                {
                    if (!socket.Connected) continue;
                    var hello = ReadHello(socket);
                    if (hello == null || !hello.Compatible) continue;
                    lock (_gate)
                    {
                        _found = (IPEndPoint)socket.RemoteEndPoint;
                        _hello = hello;
                    }
                }
                catch (Exception) { }
            }
            // Fecha tudo: o convidado abre a conexão de verdade depois. O anfitrião ignora quem não manda Hello.
            foreach (var socket in sockets) { try { socket.Close(); } catch (Exception) { } }
        }

        private static NetMessage ReadHello(Socket socket)
        {
            socket.ReceiveTimeout = HelloTimeoutMs;
            var buffer = new byte[NetMessage.MaxBodyBytes + 8];
            var filled = 0;
            while (filled < buffer.Length)
            {
                var n = socket.Receive(buffer, filled, buffer.Length - filled, SocketFlags.None);
                if (n <= 0) return null;
                filled += n;
                var result = NetMessage.TryRead(buffer, 0, filled, out var message, out _);
                if (result == NetRead.Invalid) return null;
                if (result == NetRead.Complete) return message.Kind == NetKind.Hello ? message : null;
            }
            return null;
        }

        /// <summary>Os 253 vizinhos de cada endereço IPv4 privado deste aparelho (a sub-rede /24, sem ele mesmo).</summary>
        public static IReadOnlyList<IPAddress> SubnetCandidates()
        {
            var mine = LocalAddresses();
            var all = new List<IPAddress>();
            var seen = new HashSet<string>();
            foreach (var own in mine)
            {
                var b = own.GetAddressBytes();
                var prefix = b[0] + "." + b[1] + "." + b[2];
                if (!seen.Add(prefix)) continue;
                for (var host = 1; host <= 254; host++)
                {
                    if (host == b[3]) continue;
                    all.Add(new IPAddress(new[] { b[0], b[1], b[2], (byte)host }));
                }
            }
            return all;
        }

        /// <summary>Endereços IPv4 privados (casa: 10.x, 172.16-31.x, 192.168.x) deste aparelho.</summary>
        public static List<IPAddress> LocalAddresses()
        {
            var list = new List<IPAddress>();
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var info in nic.GetIPProperties().UnicastAddresses)
                        if (IsPrivate(info.Address) && !list.Contains(info.Address)) list.Add(info.Address);
                }
            }
            catch (Exception) { }
            if (list.Count > 0) return list;
            try
            {
                // Plano B para plataformas em que a lista de interfaces não funciona.
                foreach (var address in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (IsPrivate(address) && !list.Contains(address)) list.Add(address);
            }
            catch (Exception) { }
            return list;
        }

        /// <summary>Verdadeiro para IPv4 de rede de casa.</summary>
        public static bool IsPrivate(IPAddress address)
        {
            if (address == null || address.AddressFamily != AddressFamily.InterNetwork) return false;
            var b = address.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
        }

        /// <summary>Para de procurar.</summary>
        public void Dispose()
        {
            _disposed = true;
            try { _stop.Set(); } catch (Exception) { }
        }
    }
}
