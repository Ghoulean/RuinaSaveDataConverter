# RuinaSaveDataConverter Notes

## Purpose

CLI tool that converts Library of Ruina's binary `.dat` save files to/from JSON for human-readable inspection and editing.

## Project Structure

```
RuinaSaveDataConverter/
├── RuinaSaveDataConverter.csproj
├── Program.cs                    -- CLI entry point
├── Sd/
│   ├── Di.cs                     -- Serializable dictionary wrapper (mirrors Assembly-CSharp/Sd/Di.cs)
│   └── Kv.cs                     -- Serializable key-value pair  (mirrors Assembly-CSharp/Sd/Kv.cs)
├── GameSave/
│   ├── SaveDataType.cs           -- Enum: None/List/Dictionary/Int/String/UnsignedLong
│   └── SaveData.cs               -- Recursive data container (mirrors Assembly-CSharp/GameSave/SaveData.cs)
├── Converter/
│   ├── LoRBinder.cs              -- SerializationBinder for BinaryFormatter type redirect
│   ├── Deserializer.cs           -- .dat -> SaveData
│   ├── Serializer.cs             -- SaveData -> .dat
│   ├── JsonConverter.cs          -- SaveData -> JSON string
│   └── JsonToSaveData.cs         -- JSON string -> SaveData
├── test/
│   └── save_slot_1.dat           -- Test save file
└── RuinaSaveDataConverter.Tests/
    ├── RuinaSaveDataConverter.Tests.csproj
    └── RoundTripTests.cs         -- xUnit tests (run with: dotnet test)
```

The main csproj excludes `RuinaSaveDataConverter.Tests/**` from its compile glob to prevent the nested test project's files from being picked up.

## How It Works

### Binary format
LoR saves use .NET `BinaryFormatter` to serialize a tree of `Sd.Di` (dictionary) and `Sd.Kv[]` (key-value pairs) objects. `SaveData` is the in-memory representation; `Di`/`Kv` are the on-disk serializable forms.

### Type redirect (LoRBinder)
BinaryFormatter embeds the originating assembly name in the binary. The game's types live in `Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null`. `LoRBinder` handles both directions:
- **BindToType**: on load, redirects `Sd.Di` / `Sd.Kv` / `Sd.Kv[]` from `Assembly-CSharp` -> local types
- **BindToName**: on save, redirects any type from our assembly to `Assembly-CSharp`

### JSON encoding
- `Dictionary` -> JSON object
- `List` -> JSON array
- `Int` -> JSON number
- `String` -> JSON string
- `UnsignedLong` -> JSON string (number as string, to avoid IEEE 754 precision loss beyond 2^53)
- `None` -> JSON null

### ulong handling
`SaveDataType.UnsignedLong` exists in the type system but is **never written by modern save code**. It only appears as a legacy deserialization fallback in `LorId.LoadFromSaveData()` (reading old saves that stored a raw Steam workshop ulong under the `workshopId` key, before the `packageIdTable` system replaced it). No current `GetSaveData()` call produces a ulong.

All JSON strings are therefore decoded as `SaveDataType.String`. A previous heuristic that tried to recover ulongs from numeric-looking strings was removed because it would corrupt player-defined string fields (e.g. deck names like "0", "1", "2") that happen to be numeric.

## CLI Usage

```
SaveDataConverter <input> [options]

  --from-format dat|json    Override auto-detected input format
  --to-format   dat|json    Override auto-detected output format
  --output <file>           Write to file (required for --to-format dat)
```

Format is auto-detected from file extension (`.dat` -> dat, `.json` -> json).

## Assembly Reference Handling

The game's BinaryFormatter expects all `Sd.Di`/`Sd.Kv`/`Sd.Kv[]` types to come from `Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null`. Our tool handles this in two layers:

1. **`LoRBinder.BindToName`** -- called for object instances (`Di`, `Kv`). Redirects any type from our assembly to `Assembly-CSharp`.

2. **`Serializer.PatchAssemblyReferences`** -- post-processes the serialized byte buffer. `BindToName` is NOT called by .NET 8's BinaryFormatter for array field type metadata (`Kv[]`). The array type gets written with our assembly name. The patch finds this NRBF-encoded string and replaces it with `Assembly-CSharp`. The search pattern is built at runtime from `typeof(Di).Assembly.FullName`, so it stays correct if the project is renamed.

**Side effect**: the output contains two `BinaryLibrary` records both named `Assembly-CSharp` (one from `BindToName`, one from the patch), vs one in the original. This is harmless -- the game's BinaryFormatter resolves both to the same assembly.

**BCL types (int, string, etc.)**: these use NRBF primitive encoding which embeds no assembly name at all, so no remapping is needed.

### Round-trip fidelity
JSON -> SaveData -> JSON is byte-identical (verified with diff and unit tests).
Binary -> JSON -> Binary -> JSON is also byte-identical in the JSON layer, but the `.dat` files differ at the binary level (two `Assembly-CSharp` library records vs one).

## Tests

Run from `RuinaSaveDataConverter.Tests/`:
```
dotnet test
```

| Test | Coverage |
|------|----------|
| `DatToJson_ThenJsonToDat_ThenDatToJson_ProducesIdenticalJson` | Full round-trip correctness |
| `WrittenDat_ContainsNoToolAssemblyReference` | Assembly reference patch regression |
| `NumericDeckNames_SurviveJsonRoundTripAsStrings` | String/ulong type confusion regression |
| `SaveMetadata_IsPreservedThroughRoundTrip` | `_ver` / `_iver` field fidelity |
| `AllTopLevelKeys_ArePreservedThroughJsonRoundTrip` | No top-level keys silently dropped |

## Target Framework

`net8.0` -- BinaryFormatter re-enabled via `<EnableUnsafeBinaryFormatterSerialization>true</EnableUnsafeBinaryFormatterSerialization>` in the csproj. BinaryFormatter is removed in .NET 9+; do not upgrade the target framework without a migration plan.
