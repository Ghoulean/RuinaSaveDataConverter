using System;

namespace Sd
{
    // Verbatim copy of Assembly-CSharp/Sd/Di.cs.
    // Must match the serialized type name exactly so the BinaryFormatter binder can redirect it.
    [Serializable]
    public class Di
    {
        public Kv[] li = Array.Empty<Kv>();
    }
}
