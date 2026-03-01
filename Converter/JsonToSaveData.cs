using System.Text.Json.Nodes;
using GameSave;

namespace Converter
{
    public static class JsonToSaveData
    {
        public static SaveData Load(string json)
        {
            var node = JsonNode.Parse(json);
            return FromNode(node);
        }

        private static SaveData FromNode(JsonNode? node)
        {
            return node switch
            {
                JsonObject obj => FromObject(obj),
                JsonArray arr  => FromArray(arr),
                JsonValue val  => FromValue(val),
                null           => new SaveData(),
                _              => throw new InvalidOperationException($"Unexpected JsonNode type: {node.GetType()}")
            };
        }

        private static SaveData FromObject(JsonObject obj)
        {
            var data = new SaveData(SaveDataType.Dictionary);
            foreach (var prop in obj)
                data.AddData(prop.Key, FromNode(prop.Value));
            return data;
        }

        private static SaveData FromArray(JsonArray arr)
        {
            var data = new SaveData(SaveDataType.List);
            foreach (var item in arr)
                data.AddToList(FromNode(item));
            return data;
        }

        private static SaveData FromValue(JsonValue val)
        {
            // Integer number
            if (val.TryGetValue<int>(out var i))
                return new SaveData(i);

            // String — always treated as string.
            // SaveDataType.UnsignedLong exists in the game's type system but is only read
            // (never written) in modern saves — it was a legacy path for raw Steam workshop IDs.
            // Treating numeric strings as ulongs would corrupt player-defined string fields
            // (e.g. deck names) that happen to contain numbers.
            if (val.TryGetValue<string>(out var s))
                return new SaveData(s);

            Console.Error.WriteLine($"JsonToSaveData: unexpected JsonValue kind, treating as None");
            return new SaveData();
        }
    }
}
