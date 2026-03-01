#pragma warning disable SYSLIB0011 // BinaryFormatter is obsolete

using System.Runtime.Serialization.Formatters.Binary;
using GameSave;

namespace Converter
{
    public static class Deserializer
    {
        public static SaveData Load(string path)
        {
            // BinaryFormatter is deprecated in .NET 5+ and removed in .NET 9+.
            // For net8.0 it can be re-enabled via EnableUnsafeBinaryFormatterSerialization
            // in the csproj, which sets the required AppContext switch automatically.
            var formatter = new BinaryFormatter { Binder = new LoRBinder() };
            using var stream = File.OpenRead(path);
            var raw = formatter.Deserialize(stream);

            var saveData = new SaveData();
            saveData.LoadFromSerializedData(raw);
            return saveData;
        }
    }
}
