using System.Text;
using Converter;
using GameSave;
using Xunit;

namespace RuinaSaveDataConverter.Tests;

public class RoundTripTests : IDisposable
{
    private static readonly string TestDat = Path.Combine(
        Path.GetDirectoryName(typeof(RoundTripTests).Assembly.Location)!,
        "save_slot_1.dat");

    // Temp .dat files written during tests
    private readonly List<string> _tempFiles = new();

    private string TempDat()
    {
        var path = Path.GetTempFileName();
        _tempFiles.Add(path);
        return path;
    }

    public void Dispose()
    {
        foreach (var f in _tempFiles)
            if (File.Exists(f)) File.Delete(f);
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static SaveData LoadDat(string path) => Deserializer.Load(path);
    private static string ToJson(SaveData d) => JsonConverter.Convert(d);
    private static SaveData FromJson(string json) => JsonToSaveData.Load(json);
    private static void SaveDat(string path, SaveData d) => Serializer.Save(path, d);

    // -------------------------------------------------------------------------
    // Tests
    // -------------------------------------------------------------------------

    /// <summary>
    /// Primary round-trip: dat → JSON → dat → JSON.
    /// The two JSON strings must be identical.
    /// </summary>
    [Fact]
    public void DatToJson_ThenJsonToDat_ThenDatToJson_ProducesIdenticalJson()
    {
        var json1 = ToJson(LoadDat(TestDat));

        var tmp = TempDat();
        SaveDat(tmp, FromJson(json1));

        var json2 = ToJson(LoadDat(tmp));

        Assert.Equal(json1, json2);
    }

    /// <summary>
    /// The .dat files we write must reference only Assembly-CSharp, never our own
    /// assembly name. Any leak of our assembly name would prevent the game from loading.
    /// </summary>
    [Fact]
    public void WrittenDat_ContainsNoToolAssemblyReference()
    {
        var json = ToJson(LoadDat(TestDat));
        var tmp = TempDat();
        SaveDat(tmp, FromJson(json));

        // Read raw bytes; assembly names in NRBF are ASCII so Latin-1 covers them
        var raw = Encoding.Latin1.GetString(File.ReadAllBytes(tmp));

        Assert.DoesNotContain("RuinaSaveDataConverter", raw);
        Assert.Contains("Assembly-CSharp", raw);
    }

    /// <summary>
    /// Regression: numeric deck names ("0", "1", …) must survive the JSON round-trip
    /// as strings, not be misidentified as ulongs or any other type.
    /// </summary>
    [Fact]
    public void NumericDeckNames_SurviveJsonRoundTripAsStrings()
    {
        var original = LoadDat(TestDat);

        // Reach into deckList.deckList[N].name
        var deckList = original.GetData("deckList")?.GetData("deckList");
        Assert.NotNull(deckList);
        Assert.Equal(SaveDataType.List, deckList.GetDataType());

        // Collect names from the original
        var originalNames = DeckNames(deckList);
        Assert.NotEmpty(originalNames);
        Assert.All(originalNames, name => Assert.Equal(SaveDataType.String, name.GetDataType()));

        // Round-trip through JSON and verify names are unchanged
        var json = ToJson(original);
        var restored = FromJson(json);
        var restoredDeckList = restored.GetData("deckList")?.GetData("deckList");
        Assert.NotNull(restoredDeckList);

        var restoredNames = DeckNames(restoredDeckList);
        Assert.Equal(originalNames.Count, restoredNames.Count);
        for (int i = 0; i < originalNames.Count; i++)
        {
            Assert.Equal(SaveDataType.String, restoredNames[i].GetDataType());
            Assert.Equal(originalNames[i].GetStringSelf(), restoredNames[i].GetStringSelf());
        }
    }

    /// <summary>
    /// Top-level save metadata (_ver, _iver) must be preserved exactly.
    /// </summary>
    [Fact]
    public void SaveMetadata_IsPreservedThroughRoundTrip()
    {
        var original = LoadDat(TestDat);
        var ver = original.GetString("_ver");
        var iver = original.GetInt("_iver");

        var json = ToJson(original);
        var restored = FromJson(json);

        Assert.Equal(ver, restored.GetString("_ver"));
        Assert.Equal(iver, restored.GetInt("_iver"));
    }

    /// <summary>
    /// Every top-level key present in the original must also be present after
    /// a JSON round-trip. No data should be silently dropped.
    /// </summary>
    [Fact]
    public void AllTopLevelKeys_ArePreservedThroughJsonRoundTrip()
    {
        var original = LoadDat(TestDat);
        Assert.Equal(SaveDataType.Dictionary, original.GetDataType());

        var json = ToJson(original);
        var restored = FromJson(json);

        var originalKeys = original.GetDictionarySelf().Keys.ToHashSet();
        var restoredKeys = restored.GetDictionarySelf().Keys.ToHashSet();

        Assert.Equal(originalKeys, restoredKeys);
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static List<SaveData> DeckNames(SaveData deckList)
    {
        var names = new List<SaveData>();
        var e = deckList.GetEnumerator();
        while (e.MoveNext())
        {
            var name = e.Current.GetData("name");
            if (name != null) names.Add(name);
        }
        return names;
    }
}
