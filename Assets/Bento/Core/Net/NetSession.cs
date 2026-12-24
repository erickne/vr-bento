using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Bento.Core
{
    /// <summary>Quem abriu a sessão: o anfitrião espera, o convidado procura e entra.</summary>
    public enum NetRole { Host, Guest }

    /// <summary>Como está a sessão agora.</summary>
    public enum NetState
    {
        /// <summary>Anfitrião sem amigo: esperando alguém entrar.</summary>
        Waiting,
        /// <summary>Convidado tentando (re)conectar.</summary>
        Connecting,
        /// <summary>Os dois aparelhos conversando.</summary>
        Connected,
        /// <summary>O convidado desistiu (amigo saiu ou sumiu). O jogo segue sozinho.</summary>
        Lost,
        /// <summary>Fechada por Dispose.</summary>
        Closed,
    }

    /// <summary>
    /// Sessão do jogo a dois por TCP: um anfitrião e um convidado. As threads de rede só enchem filas;
    /// Poll (na thread do Unity) entrega as mensagens e cuida de reconexão e de queda. Nada aqui lança exceção de socket.
    /// </summary>
    public sealed class NetSession : IDisposable
    {
        /// <summary>Porta do jogo na rede de casa.</summary>
        public const int DefaultPort = 47571;
        /// <summary>Sem nenhum byte do amigo por tanto tempo, a conexão caiu (Wi-Fi some sem avisar).</summary>
        public const float SilenceTimeoutS = 6f;
        private const float PingEveryS = 1f;
        private const float HelloTimeoutS = 3f;
        private const float ReconnectEveryS = 2f;
        /// <summary>O convidado tenta voltar por este tempo depois de cair; depois desiste.</summary>
        public const float ReconnectWindowS = 30f;
        private const int ConnectTimeoutMs = 1500;

        private readonly ConcurrentQueue<NetPeer> _arrived = new ConcurrentQueue<NetPeer>();
        private readonly List<(NetPeer peer, float since)> _candidates = new List<(NetPeer, float)>();
        private NetMessage _hello;
        private TcpListener _listener;
        private IPEndPoint _hostEndPoint;
        private NetPeer _active;
        private float _lastPing;
        private float _nextConnect;
        private float _lostAt = -1f;
        private int _connecting;
        private bool _disposed;
        private float _now;

        public NetRole Role { get; private set; }
        public NetState State { get; private set; }
        /// <summary>O Hello do amigo (personagem, historinha, fase). Null antes de conectar.</summary>
        public NetMessage FriendHello { get; private set; }
        /// <summary>Porta em que o anfitrião escuta (útil com porta 0 nos testes).</summary>
        public int Port { get; private set; }
        public bool IsConnected => State == NetState.Connected;

        /// <summary>Mensagem do amigo (já na thread do Unity). Hello, Ping e Bye ficam aqui dentro.</summary>
        public event Action<NetMessage> Received;
        /// <summary>O amigo chegou (ou voltou).</summary>
        public event Action Connected;
        /// <summary>O amigo saiu ou a conexão caiu.</summary>
        public event Action Disconnected;

        private NetSession() { }

        /// <summary>Vira anfitrião e espera um convidado. bind nulo = todas as redes do aparelho.</summary>
        public static NetSession Host(NetMessage hello, int port = DefaultPort, IPAddress bind = null)
        {
            var session = new NetSession { Role = NetRole.Host, State = NetState.Waiting, _hello = hello };
            try
            {
                session._listener = new TcpListener(bind ?? IPAddress.Any, port);
                session._listener.Start();
                session.Port = ((IPEndPoint)session._listener.LocalEndpoint).Port;
                var thread = new Thread(session.AcceptLoop) { IsBackground = true, Name = "BentoNetAccept" };
                thread.Start();
            }
            catch (Exception)
            {
                // Porta ocupada ou rede desligada: a sessão fica "perdida" e o jogo segue.
                session.State = NetState.Lost;
            }
            return session;
        }

        /// <summary>Vira convidado e conecta no anfitrião achado.</summary>
        public static NetSession Join(IPEndPoint host, NetMessage hello)
        {
            var session = new NetSession
            {
                Role = NetRole.Guest, State = NetState.Connecting, _hello = hello, _hostEndPoint = host, Port = host.Port,
            };
            session.ConnectInBackground();
            return session;
        }

        /// <summary>Troca a fase que vai no Hello (para quem conectar depois saber onde estamos).</summary>
        public void SetLevel(string level)
        {
            if (_hello != null) _hello.Level = level ?? "";
        }

        /// <summary>Manda para o amigo, se houver. Falso quando não saiu.</summary>
        public bool Send(NetMessage message) => _active != null && !_active.Closed && _active.Send(message);

        /// <summary>Entrega o que chegou e cuida da conexão. now = segundos de um relógio que só anda para frente.</summary>
        public void Poll(float now)
        {
            if (_disposed) return;
            _now = now;
            while (_arrived.TryDequeue(out var peer))
            {
                peer.Send(_hello);
                _candidates.Add((peer, now));
            }
            PollCandidates(now);
            PollActive(now);
            if (Role == NetRole.Guest) PollReconnect(now);
        }

        // Quem conectou só vale depois de mandar um Hello compatível.
        private void PollCandidates(float now)
        {
            for (var i = _candidates.Count - 1; i >= 0; i--)
            {
                var (peer, since) = _candidates[i];
                var decided = false;
                while (!decided && peer.Inbox.TryDequeue(out var message))
                {
                    if (message.Kind != NetKind.Hello) continue;
                    decided = true;
                    if (!message.Compatible)
                    {
                        // Versão diferente: não joga junto. O convidado para de tentar.
                        peer.Send(NetMessage.ByeMessage());
                        peer.Close(true);
                        if (Role == NetRole.Guest) GiveUp();
                    }
                    else if (_active != null)
                    {
                        peer.Send(NetMessage.ByeMessage());
                        peer.Close(true);
                    }
                    else Accept(peer, message, now);
                }
                if (!decided && (peer.Closed || now - since > HelloTimeoutS))
                {
                    // Sondagem do HostFinder ou conexão que não fala o nosso protocolo.
                    peer.Close();
                    decided = true;
                }
                if (decided) _candidates.RemoveAt(i);
            }
        }

        private void Accept(NetPeer peer, NetMessage hello, float now)
        {
            _active = peer;
            FriendHello = hello;
            State = NetState.Connected;
            _lostAt = -1f;
            _lastPing = now;
            Connected?.Invoke();
        }

        private void PollActive(float now)
        {
            if (_active == null) return;
            var peer = _active;
            while (_active == peer && peer.Inbox.TryDequeue(out var message))
            {
                switch (message.Kind)
                {
                    case NetKind.Hello: FriendHello = message; break;
                    case NetKind.Ping: break;
                    case NetKind.Bye: Drop(byeFromFriend: true); break;
                    default: Received?.Invoke(message); break;
                }
            }
            if (_active != peer) return;
            if (peer.Closed || peer.SecondsSinceHeard > SilenceTimeoutS) { Drop(byeFromFriend: false); return; }
            if (now - _lastPing >= PingEveryS)
            {
                _lastPing = now;
                peer.Send(NetMessage.PingMessage());
            }
        }

        private void Drop(bool byeFromFriend)
        {
            _active?.Close();
            _active = null;
            if (Role == NetRole.Host) State = NetState.Waiting;
            else if (byeFromFriend) GiveUp();
            else
            {
                State = NetState.Connecting;
                _lostAt = _now;
                _nextConnect = _now + ReconnectEveryS;
            }
            Disconnected?.Invoke();
        }

        private void GiveUp()
        {
            State = NetState.Lost;
            _lostAt = -1f;
        }

        private void PollReconnect(float now)
        {
            if (State != NetState.Connecting || _active != null || _candidates.Count > 0) return;
            if (Volatile.Read(ref _connecting) != 0 || now < _nextConnect) return;
            if (_lostAt < 0f) _lostAt = now; // nunca conectou: a janela conta da primeira tentativa
            if (now - _lostAt > ReconnectWindowS) { GiveUp(); return; }
            _nextConnect = now + ReconnectEveryS;
            ConnectInBackground();
        }

        private void ConnectInBackground()
        {
            if (Interlocked.Exchange(ref _connecting, 1) != 0) return;
            var endPoint = _hostEndPoint;
            var thread = new Thread(() =>
            {
                Socket socket = null;
                try
                {
                    socket = new Socket(endPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    var task = socket.ConnectAsync(endPoint);
                    if (task.Wait(ConnectTimeoutMs) && socket.Connected && !_disposed)
                    {
                        _arrived.Enqueue(new NetPeer(socket));
                        socket = null;
                    }
                    else _ = task.ContinueWith(t => _ = t.Exception, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
                }
                catch (Exception) { }
                finally
                {
                    try { socket?.Close(); } catch (Exception) { }
                    Volatile.Write(ref _connecting, 0);
                }
            }) { IsBackground = true, Name = "BentoNetConnect" };
            thread.Start();
        }

        private void AcceptLoop()
        {
            try
            {
                while (!_disposed)
                {
                    var socket = _listener.AcceptSocket();
                    if (_disposed) { try { socket.Close(); } catch (Exception) { } break; }
                    _arrived.Enqueue(new NetPeer(socket));
                }
            }
            catch (Exception) { } // Stop() do listener acorda o Accept com exceção: é o fim normal.
        }

        /// <summary>Despede-se do amigo e fecha tudo. Pode chamar mais de uma vez.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_active != null)
            {
                _active.Send(NetMessage.ByeMessage());
                _active.Close(true);
                _active = null;
            }
            foreach (var (peer, _) in _candidates) peer.Close();
            _candidates.Clear();
            while (_arrived.TryDequeue(out var late)) late.Close();
            try { _listener?.Stop(); } catch (Exception) { }
            State = NetState.Closed;
        }
    }
}
