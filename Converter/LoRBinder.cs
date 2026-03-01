using System;
using System.Reflection;
using System.Runtime.Serialization;
using Sd;

namespace Converter
{
    /// <summary>
    /// Redirects BinaryFormatter type lookups from the game's "Assembly-CSharp" assembly
    /// to the equivalent local types in this project, and vice versa on serialization.
    /// </summary>
    public class LoRBinder : SerializationBinder
    {
        private static readonly Dictionary<string, Type> TypeMap = new()
        {
            ["Sd.Di"]   = typeof(Di),
            ["Sd.Kv"]   = typeof(Kv),
            ["Sd.Kv[]"] = typeof(Kv[]),
        };

        public override Type? BindToType(string assemblyName, string typeName)
        {
            if (TypeMap.TryGetValue(typeName, out var mapped))
                return mapped;

            // Fall back to normal resolution for BCL types (int, string, object[], etc.)
            return Type.GetType(typeName)
                ?? Type.GetType($"{typeName}, {assemblyName}");
        }

        internal const string GameAssembly = "Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null";

        private static readonly Assembly OurAssembly = typeof(Di).Assembly;

        public override void BindToName(Type serializedType, out string? assemblyName, out string? typeName)
        {
            // Remap any type from our assembly to Assembly-CSharp.
            // Note: BindToName is NOT called for array field type metadata (Kv[]) in .NET 8's
            // BinaryFormatter — that case is handled by post-processing in Serializer.
            if (serializedType.Assembly == OurAssembly)
            {
                assemblyName = GameAssembly;
                typeName = serializedType.FullName;
            }
            else
            {
                assemblyName = null;
                typeName = null;
            }
        }
    }
}
