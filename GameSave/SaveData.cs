using System.Collections.Generic;
using Sd;

namespace GameSave
{
    // Adapted from Assembly-CSharp/GameSave/SaveData.cs.
    // Changes: removed Unity dependency; Debug.LogError -> Console.Error.WriteLine.
    public class SaveData
    {
        private SaveDataType _type;
        private List<SaveData> _list = new();
        private Dictionary<string, SaveData> _dic = new();
        private ulong _pdul;
        private int _pdi;
        private string? _pds;

        public SaveData() { _type = SaveDataType.None; }

        public SaveData(SaveDataType type) { _type = type; }

        public SaveData(int value) { _type = SaveDataType.Int; _pdi = value; }

        public SaveData(ulong value) { _type = SaveDataType.UnsignedLong; _pdul = value; }

        public SaveData(string value) { _type = SaveDataType.String; _pds = value; }

        public SaveData(List<int> listI)
        {
            _type = SaveDataType.List;
            _list = new List<SaveData>(listI.Count);
            foreach (int num in listI)
                _list.Add(new SaveData(num));
        }

        public SaveDataType GetDataType() => _type;

        public void AddData(string key, SaveData data)
        {
            if (_type != SaveDataType.None && _type != SaveDataType.Dictionary)
                Console.Error.WriteLine("SaveData: cannot have multiple types");
            _type = SaveDataType.Dictionary;
            _dic.Add(key, data);
        }

        public void AddToList(SaveData data)
        {
            if (_type != SaveDataType.None && _type != SaveDataType.List)
                Console.Error.WriteLine("SaveData: cannot have multiple types");
            _type = SaveDataType.List;
            _list.Add(data);
        }

        public SaveData? GetData(string key) => _dic.TryGetValue(key, out var v) ? v : null;

        public int GetInt(string key) => GetData(key)?.GetIntSelf() ?? 0;

        public string GetString(string key) => GetData(key)?.GetStringSelf() ?? string.Empty;

        public IEnumerator<SaveData> GetEnumerator() => _list.GetEnumerator();

        public int GetListCount() => _list.Count;

        public int GetIntSelf() => _pdi;

        public ulong GetUnsignedLongSelf() => _pdul;

        public string? GetStringSelf() => _pds;

        public Dictionary<string, SaveData> GetDictionarySelf() => _dic;

        public object? GetSerializedData()
        {
            switch (_type)
            {
                case SaveDataType.List:
                {
                    var list = new List<object?>(_list.Capacity);
                    foreach (var item in _list)
                        list.Add(item.GetSerializedData());
                    return list.ToArray();
                }
                case SaveDataType.Dictionary:
                {
                    var di = new Di();
                    var kvList = new List<Kv>(_dic.Count);
                    foreach (var kvp in _dic)
                        kvList.Add(new Kv { k = kvp.Key, b = kvp.Value.GetSerializedData() });
                    di.li = kvList.ToArray();
                    return di;
                }
                case SaveDataType.Int:         return _pdi;
                case SaveDataType.String:      return _pds;
                case SaveDataType.UnsignedLong: return _pdul;
                default:                       return null;
            }
        }

        public void LoadFromSerializedData(object? serialized)
        {
            switch (serialized)
            {
                case Dictionary<string, object> dict:
                    _type = SaveDataType.Dictionary;
                    _dic = new Dictionary<string, SaveData>(dict.Count);
                    foreach (var kvp in dict)
                    {
                        var child = new SaveData();
                        child.LoadFromSerializedData(kvp.Value);
                        _dic.Add(kvp.Key, child);
                    }
                    break;

                case List<object> list:
                    _type = SaveDataType.List;
                    _list = new List<SaveData>(list.Count);
                    foreach (var item in list)
                    {
                        var child = new SaveData();
                        child.LoadFromSerializedData(item);
                        _list.Add(child);
                    }
                    break;

                case Di di:
                    _type = SaveDataType.Dictionary;
                    _dic = new Dictionary<string, SaveData>(di.li.Length);
                    foreach (var kv in di.li)
                    {
                        var child = new SaveData();
                        child.LoadFromSerializedData(kv.b);
                        _dic.Add(kv.k, child);
                    }
                    break;

                case object[] arr:
                    _type = SaveDataType.List;
                    _list = new List<SaveData>(arr.Length);
                    foreach (var item in arr)
                    {
                        var child = new SaveData();
                        child.LoadFromSerializedData(item);
                        _list.Add(child);
                    }
                    break;

                case int i:
                    _type = SaveDataType.Int;
                    _pdi = i;
                    break;

                case ulong ul:
                    _type = SaveDataType.UnsignedLong;
                    _pdul = ul;
                    break;

                case string s:
                    _type = SaveDataType.String;
                    _pds = s;
                    break;

                case null:
                    _type = SaveDataType.None;
                    break;

                default:
                    Console.Error.WriteLine($"SaveData: unexpected serialized type {serialized.GetType()}");
                    break;
            }
        }
    }
}
