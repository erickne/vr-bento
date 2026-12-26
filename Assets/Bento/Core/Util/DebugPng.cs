using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// PNG de 8 bits RGB escrito à mão para o diagnóstico (o projeto não tem os módulos ScreenCapture nem ImageConversion).
    /// Puro C#, sem Unity: roda fora da linha principal para a foto não travar o quadro que está sendo medido.
    /// </summary>
    public static class DebugPng
    {
        private static uint[] _crc;

        /// <summary>Grava pixels (de baixo para cima, como o ReadPixels dá) em path como PNG.</summary>
        public static void Write(string path, Color32[] pixels, int width, int height)
        {
            var raw = new MemoryStream(height * (width * 3 + 1));
            for (var y = height - 1; y >= 0; y--)
            {
                raw.WriteByte(0);   // filtro "nenhum"
                var o = y * width;
                for (var x = 0; x < width; x++)
                {
                    var p = pixels[o + x];
                    raw.WriteByte(p.r); raw.WriteByte(p.g); raw.WriteByte(p.b);
                }
            }
            var data = raw.ToArray();
            var z = new MemoryStream();
            z.WriteByte(0x78); z.WriteByte(0x9C);
            using (var deflate = new DeflateStream(z, System.IO.Compression.CompressionLevel.Fastest, true)) deflate.Write(data, 0, data.Length);
            WriteBig(z, Adler32(data));

            using (var file = new FileStream(path, FileMode.Create))
            {
                file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
                var header = new MemoryStream();
                WriteBig(header, (uint)width); WriteBig(header, (uint)height);
                header.WriteByte(8); header.WriteByte(2); header.WriteByte(0); header.WriteByte(0); header.WriteByte(0);
                Chunk(file, "IHDR", header.ToArray());
                Chunk(file, "IDAT", z.ToArray());
                Chunk(file, "IEND", new byte[0]);
            }
        }

        private static void Chunk(Stream s, string type, byte[] body)
        {
            WriteBig(s, (uint)body.Length);
            var t = System.Text.Encoding.ASCII.GetBytes(type);
            s.Write(t, 0, 4);
            s.Write(body, 0, body.Length);
            var c = Crc(Crc(0xFFFFFFFFu, t), body) ^ 0xFFFFFFFFu;
            WriteBig(s, c);
        }

        private static uint Crc(uint c, byte[] bytes)
        {
            if (_crc == null)
            {
                var table = new uint[256];
                for (uint n = 0; n < 256; n++)
                {
                    var k = n;
                    for (var i = 0; i < 8; i++) k = (k & 1) != 0 ? 0xEDB88320u ^ (k >> 1) : k >> 1;
                    table[n] = k;
                }
                _crc = table;
            }
            foreach (var b in bytes) c = _crc[(c ^ b) & 0xFF] ^ (c >> 8);
            return c;
        }

        private static uint Adler32(byte[] data)
        {
            uint a = 1, b = 0;
            foreach (var d in data) { a = (a + d) % 65521; b = (b + a) % 65521; }
            return (b << 16) | a;
        }

        private static void WriteBig(Stream s, uint v)
        {
            s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v);
        }
    }
}
