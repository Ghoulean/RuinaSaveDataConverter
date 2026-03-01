using System.Text.Json;
using System.Text.Json.Nodes;
using GameSave;

namespace Converter
{
    public static class JsonConverter
    {
        private static readonly JsonSerializerOptions PrettyPrint = new() { WriteIndented = true };

        public static string Convert(SaveData data)
        {
            var node = ToNode(data);
            return node?.ToJsonString(PrettyPrint) ?? "null";
        }

        private static JsonNode? ToNode(SaveData data)
        {
            return data.GetDataType() switch
            {
                SaveDataType.Dictionary => DictToNode(data),
                SaveDataType.List       => ListToNode(data),
                SaveDataType.Int        => JsonValue.Create(data.GetIntSelf()),
                SaveDataType.String     => JsonValue.Create(data.GetStringSelf()),
                // ulong can exceed JSON number precision; emit as string to preserve value
                SaveDataType.UnsignedLong => JsonValue.Create(data.GetUnsignedLongSelf().ToString()),
                _                       => null,
            };
        }

        private static JsonObject DictToNode(SaveData data)
        {
            var obj = new JsonObject();
            foreach (var kvp in data.GetDictionarySelf())
                obj[kvp.Key] = ToNode(kvp.Value);
            return obj;
        }

        private static JsonArray ListToNode(SaveData data)
        {
            var arr = new JsonArray();
            var enumerator = data.GetEnumerator();
            while (enumerator.MoveNext())
                arr.Add(ToNode(enumerator.Current));
            return arr;
        }
    }
}
