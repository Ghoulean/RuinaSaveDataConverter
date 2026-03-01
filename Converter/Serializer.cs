#pragma warning disable SYSLIB0011 // BinaryFormatter is obsolete

using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using GameSave;
using Sd;

namespace Converter
{
    public static class Serializer
    {
        // BindToName is not called for array field type metadata (Kv[]) in .NET 8's
        // BinaryFormatter — only for object instances. As a result, Sd.Kv[] gets written
        // with our assembly name instead of Assembly-CSharp. We fix this by serializing to
        // a buffer, then patching any occurrences of our assembly name in the byte stream.
        //
        // NRBF encodes strings as LEB128-length + UTF-8 bytes. Both assembly names are
        // < 128 bytes so the length fits in a single byte.
        private static readonly byte[] OurAssemblyBytes   = NrbfString(typeof(Di).Assembly.FullName!);
        private static readonly byte[] GameAssemblyBytes  = NrbfString(LoRBinder.GameAssembly);

        public static void Save(string path, SaveData data)
        {
            var formatter = new BinaryFormatter { Binder = new LoRBinder() };
            var serialized = data.GetSerializedData()
                ?? throw new InvalidOperationException("SaveData root serialized to null.");

            using var ms = new MemoryStream();
            formatter.Serialize(ms, serialized);

            var patched = PatchAssemblyReferences(ms.ToArray());
            File.WriteAllBytes(path, patched);
        }

        private static byte[] PatchAssemblyReferences(byte[] data)
        {
            // Scan the buffer for OurAssemblyBytes and replace with GameAssemblyBytes.
            // The two strings have different lengths, so we splice rather than overwrite.
            int count = CountOccurrences(data, OurAssemblyBytes);
            if (count == 0)
                return data;

            int sizeDelta = (GameAssemblyBytes.Length - OurAssemblyBytes.Length) * count;
            var result = new byte[data.Length + sizeDelta];
            int src = 0, dst = 0;

            while (src < data.Length)
            {
                if (MatchAt(data, src, OurAssemblyBytes))
                {
                    GameAssemblyBytes.CopyTo(result, dst);
                    src += OurAssemblyBytes.Length;
                    dst += GameAssemblyBytes.Length;
                }
                else
                {
                    result[dst++] = data[src++];
                }
            }

            return result;
        }

        private static int CountOccurrences(byte[] data, byte[] pattern)
        {
            int count = 0;
            for (int i = 0; i <= data.Length - pattern.Length; i++)
                if (MatchAt(data, i, pattern))
                {
                    count++;
                    i += pattern.Length - 1;
                }
            return count;
        }

        private static bool MatchAt(byte[] data, int offset, byte[] pattern)
        {
            if (offset + pattern.Length > data.Length) return false;
            for (int i = 0; i < pattern.Length; i++)
                if (data[offset + i] != pattern[i]) return false;
            return true;
        }

        // Encode a string as an NRBF length-prefixed string (LEB128 length + UTF-8 content).
        private static byte[] NrbfString(string s)
        {
            var content = Encoding.UTF8.GetBytes(s);
            var length = EncodeLeb128((uint)content.Length);
            var result = new byte[length.Length + content.Length];
            length.CopyTo(result, 0);
            content.CopyTo(result, length.Length);
            return result;
        }

        private static byte[] EncodeLeb128(uint value)
        {
            var buf = new List<byte>();
            do
            {
                byte b = (byte)(value & 0x7F);
                value >>= 7;
                if (value != 0) b |= 0x80;
                buf.Add(b);
            } while (value != 0);
            return buf.ToArray();
        }
    }
}
