using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Tipos de mensagem do jogo a dois. O número viaja no fio: não mude os que já existem.</summary>
    public enum NetKind : byte
    {
        Hello = 1,
        Pose = 2,
        WorldEvent = 3,
        LevelChange = 4,
        Bye = 5,
        Ping = 6,
    }

    /// <summary>Resultado de tentar ler uma mensagem de um pedaço de bytes.</summary>
    public enum NetRead { Complete, NeedMore, Invalid }

    /// <summary>
    /// Uma mensagem entre os dois aparelhos. No fio: 4 bytes com o tamanho do resto (little-endian),
    /// 1 byte com o tipo e depois os campos do tipo. Texto vai em UTF-8 com o tamanho na frente.
    /// </summary>
    public sealed class NetMessage
    {
        /// <summary>Versão do protocolo. Aparelhos com versões diferentes não jogam juntos.</summary>
        public const int ProtocolVersion = 1;
        /// <summary>Maior mensagem aceita, em bytes depois do tamanho. Mais que isso é lixo ou ataque.</summary>
        public const int MaxBodyBytes = 4096;
        private const int HeaderBytes = 4;

        public NetKind Kind;

        // Hello
        public int Version;
        public string Story = "";
        public int Slot;

        // Hello, LevelChange e WorldEvent: a fase de quem mandou ("" = no mapa).
        public string Level = "";

        // Pose
        public Vector3 Position;
        public float Yaw;
        public bool Grounded;

        // WorldEvent
        /// <summary>Chave única do acontecimento: quem recebe ignora a mesma chave duas vezes.</summary>
        public string Key = "";
        /// <summary>O que aconteceu: "collect", "bubble", "escape", "deliver", "signal", "checkpoint", "villain", "step", "done".</summary>
        public string Action = "";
        /// <summary>Id da peça no nível ("" = acontecimento sem peça).</summary>
        public string Piece = "";
        public string Arg = "";
        public int Amount;

        public static NetMessage Hello(string story, int slot, string level, int version = ProtocolVersion) =>
            new NetMessage { Kind = NetKind.Hello, Version = version, Story = story ?? "", Slot = slot, Level = level ?? "" };

        public static NetMessage PoseOf(Vector3 position, float yaw, bool grounded) =>
            new NetMessage { Kind = NetKind.Pose, Position = position, Yaw = yaw, Grounded = grounded };

        public static NetMessage LevelChanged(string level) => new NetMessage { Kind = NetKind.LevelChange, Level = level ?? "" };
        public static NetMessage ByeMessage() => new NetMessage { Kind = NetKind.Bye };
        public static NetMessage PingMessage() => new NetMessage { Kind = NetKind.Ping };

        public static NetMessage World(string level, string key, string action, string piece, string arg, int amount, Vector3 at) =>
            new NetMessage
            {
                Kind = NetKind.WorldEvent, Level = level ?? "", Key = key ?? "", Action = action ?? "", Piece = piece ?? "",
                Arg = arg ?? "", Amount = amount, Position = at,
            };

        /// <summary>Verdadeiro se este Hello é de um aparelho com o mesmo protocolo.</summary>
        public bool Compatible => Kind == NetKind.Hello && Version == ProtocolVersion;

        /// <summary>A mensagem pronta para o fio, com o tamanho na frente.</summary>
        public byte[] ToBytes()
        {
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                w.Write(0); // tamanho, preenchido no fim
                w.Write((byte)Kind);
                switch (Kind)
                {
                    case NetKind.Hello:
                        w.Write(Version); w.Write(Story ?? ""); w.Write(Slot); w.Write(Level ?? "");
                        break;
                    case NetKind.Pose:
                        WriteVector(w, Position); w.Write(Yaw); w.Write(Grounded);
                        break;
                    case NetKind.WorldEvent:
                        w.Write(Level ?? ""); w.Write(Key ?? ""); w.Write(Action ?? ""); w.Write(Piece ?? "");
                        w.Write(Arg ?? ""); w.Write(Amount); WriteVector(w, Position);
                        break;
                    case NetKind.LevelChange:
                        w.Write(Level ?? "");
                        break;
                }
            }
            var bytes = stream.ToArray();
            var body = bytes.Length - HeaderBytes;
            if (body > MaxBodyBytes) throw new InvalidOperationException("Mensagem grande demais: " + body + " bytes.");
            WriteInt(bytes, 0, body);
            return bytes;
        }

        /// <summary>
        /// Tenta ler uma mensagem a partir de offset. NeedMore = ainda faltam bytes (nada é consumido);
        /// Invalid = os bytes não formam uma mensagem (quem lê deve fechar a conexão).
        /// </summary>
        public static NetRead TryRead(byte[] buffer, int offset, int count, out NetMessage message, out int consumed)
        {
            message = null;
            consumed = 0;
            if (count < HeaderBytes) return NetRead.NeedMore;
            var body = ReadInt(buffer, offset);
            if (body < 1 || body > MaxBodyBytes) return NetRead.Invalid;
            if (count < HeaderBytes + body) return NetRead.NeedMore;
            try
            {
                using var stream = new MemoryStream(buffer, offset + HeaderBytes, body, false);
                using var r = new BinaryReader(stream, Encoding.UTF8);
                var m = new NetMessage { Kind = (NetKind)r.ReadByte() };
                switch (m.Kind)
                {
                    case NetKind.Hello:
                        m.Version = r.ReadInt32(); m.Story = r.ReadString(); m.Slot = r.ReadInt32(); m.Level = r.ReadString();
                        break;
                    case NetKind.Pose:
                        m.Position = ReadVector(r); m.Yaw = r.ReadSingle(); m.Grounded = r.ReadBoolean();
                        break;
                    case NetKind.WorldEvent:
                        m.Level = r.ReadString(); m.Key = r.ReadString(); m.Action = r.ReadString(); m.Piece = r.ReadString();
                        m.Arg = r.ReadString(); m.Amount = r.ReadInt32(); m.Position = ReadVector(r);
                        break;
                    case NetKind.LevelChange:
                        m.Level = r.ReadString();
                        break;
                    case NetKind.Bye:
                    case NetKind.Ping:
                        break;
                    default:
                        return NetRead.Invalid;
                }
                // Sobrou byte no corpo: não é o formato que a gente conhece.
                if (stream.Position != stream.Length) return NetRead.Invalid;
                if (!Finite(m.Position) || float.IsNaN(m.Yaw) || float.IsInfinity(m.Yaw)) return NetRead.Invalid;
                message = m;
                consumed = HeaderBytes + body;
                return NetRead.Complete;
            }
            catch (EndOfStreamException) { return NetRead.Invalid; }
            catch (IOException) { return NetRead.Invalid; }
            catch (DecoderFallbackException) { return NetRead.Invalid; }
            catch (ArgumentException) { return NetRead.Invalid; }
        }

        private static bool Finite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) &&
            !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);

        private static void WriteVector(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        private static Vector3 ReadVector(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        private static void WriteInt(byte[] b, int at, int value)
        {
            b[at] = (byte)value; b[at + 1] = (byte)(value >> 8); b[at + 2] = (byte)(value >> 16); b[at + 3] = (byte)(value >> 24);
        }

        private static int ReadInt(byte[] b, int at) => b[at] | (b[at + 1] << 8) | (b[at + 2] << 16) | (b[at + 3] << 24);
    }
}
