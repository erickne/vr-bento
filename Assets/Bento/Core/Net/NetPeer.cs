using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;

namespace Bento.Core
{
    /// <summary>
    /// Uma conexão TCP com o outro aparelho. Lê e escreve em threads próprias; o jogo só toca nas filas.
    /// Nenhuma exceção de socket sai daqui: qualquer erro só fecha a conexão.
    /// </summary>
    internal sealed class NetPeer
    {
        private const int ReadBufferBytes = 16 * 1024;
        private const int SocketTimeoutMs = 2000;
        /// <summary>Com mais que isso esperando para sair, poses novas são descartadas (rede travada).</summary>
        private const int MaxQueuedMessages = 64;

        private readonly Socket _socket;
        private readonly BlockingCollection<byte[]> _out = new BlockingCollection<byte[]>();
        private long _lastHeard;
        private int _closed;

        /// <summary>Mensagens já lidas, esperando a thread do Unity.</summary>
        public readonly ConcurrentQueue<NetMessage> Inbox = new ConcurrentQueue<NetMessage>();

        public NetPeer(Socket socket)
        {
            _socket = socket;
            try
            {
                _socket.NoDelay = true;
                _socket.SendTimeout = SocketTimeoutMs;
            }
            catch (Exception) { }
            Interlocked.Exchange(ref _lastHeard, Stopwatch.GetTimestamp());
            Start(ReadLoop, "BentoNetRead");
            Start(WriteLoop, "BentoNetWrite");
        }

        /// <summary>A conexão acabou (erro, fim do outro lado ou Close).</summary>
        public bool Closed => Volatile.Read(ref _closed) != 0;

        /// <summary>Segundos desde o último byte recebido.</summary>
        public double SecondsSinceHeard =>
            (Stopwatch.GetTimestamp() - Interlocked.Read(ref _lastHeard)) / (double)Stopwatch.Frequency;

        /// <summary>Põe a mensagem na fila de saída. Falso se fechada ou se é pose e a fila está cheia.</summary>
        public bool Send(NetMessage message)
        {
            if (Closed) return false;
            if (message.Kind == NetKind.Pose && _out.Count > MaxQueuedMessages) return false;
            try { _out.Add(message.ToBytes()); return true; }
            catch (InvalidOperationException) { return false; }
        }

        /// <summary>Fecha. flush = espera a fila de saída ir embora antes (para o Bye chegar).</summary>
        public void Close(bool flush = false)
        {
            if (flush)
            {
                // A escrita termina a fila e fecha o socket sozinha.
                try { _out.CompleteAdding(); } catch (Exception) { }
                return;
            }
            Shut();
        }

        private void Shut()
        {
            if (Interlocked.Exchange(ref _closed, 1) != 0) return;
            try { _out.CompleteAdding(); } catch (Exception) { }
            try { _socket.Shutdown(SocketShutdown.Both); } catch (Exception) { }
            try { _socket.Close(); } catch (Exception) { }
        }

        private static void Start(ThreadStart loop, string name) =>
            new Thread(loop) { IsBackground = true, Name = name }.Start();

        private void ReadLoop()
        {
            var buffer = new byte[ReadBufferBytes];
            var filled = 0;
            try
            {
                while (!Closed)
                {
                    if (filled == buffer.Length) break; // mensagem maior que o buffer: não é nossa
                    var got = _socket.Receive(buffer, filled, buffer.Length - filled, SocketFlags.None);
                    if (got <= 0) break; // o outro lado fechou
                    Interlocked.Exchange(ref _lastHeard, Stopwatch.GetTimestamp());
                    filled += got;
                    var at = 0;
                    while (true)
                    {
                        var result = NetMessage.TryRead(buffer, at, filled - at, out var message, out var used);
                        if (result == NetRead.NeedMore) break;
                        if (result == NetRead.Invalid) { Shut(); return; }
                        Inbox.Enqueue(message);
                        at += used;
                    }
                    if (at > 0)
                    {
                        Buffer.BlockCopy(buffer, at, buffer, 0, filled - at);
                        filled -= at;
                    }
                }
            }
            catch (Exception) { }
            Shut();
        }

        private void WriteLoop()
        {
            try
            {
                foreach (var bytes in _out.GetConsumingEnumerable())
                {
                    var sent = 0;
                    while (sent < bytes.Length)
                    {
                        var n = _socket.Send(bytes, sent, bytes.Length - sent, SocketFlags.None);
                        if (n <= 0) throw new SocketException();
                        sent += n;
                    }
                }
            }
            catch (Exception) { }
            Shut();
        }
    }
}
