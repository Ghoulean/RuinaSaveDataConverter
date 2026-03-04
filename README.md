# RuinaSaveDataConverter

CLI tool that converts Library of Ruina's binary `.dat` save files to and from JSON, for human-readable inspection and editing.

**AI Disclaimer**: This was vibecoded with Claude Sonnet 4.6

## Compilation

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Do **not** upgrade to .NET 9+ as BinaryFormatter is obsolete, removed in .NET 9, and should not be used. See https://aka.ms/binaryformatter for more information.

To build this project on Windows 11, install Visual Studio 2022 (or some other compatible version), open project, and build.

To build this project using .NET SDK on Ubuntu 24.04:

```
dotnet build
```

The compiled binary is placed in `bin/Debug/net8.0/RuinaSaveDataConverter`.

To run tests:

```
cd RuinaSaveDataConverter.Tests
dotnet test
```

## Usage

```
RuinaSaveDataConverter <input> [options]

Options:
  --from-format dat|json    Force input format  (default: auto-detected from extension)
  --to-format   dat|json    Force output format (default: auto-detected from --output extension,
                                                or 'json' when writing to stdout)
  --output <file>           Write output to file instead of stdout
                            Required when --to-format is 'dat'.
```

Format is auto-detected from file extension (`.dat` -> binary, `.json` -> JSON). Use `--from-format` or `--to-format` to override when the extension is absent or non-standard.

### Examples

```bash
# Inspect a save file as JSON (prints to stdout)
SaveDataConverter save_slot_1.dat

# Convert a save file to a JSON file
SaveDataConverter save_slot_1.dat --output save_slot_1.json

# Edit the JSON file, then convert it back to a .dat
SaveDataConverter save_slot_1.json --output save_slot_1.dat

# Force format when the file extension is ambiguous
SaveDataConverter mystery_file --from-format dat --to-format json
```

The save files are located in the game's AppData directory, typically:

```
%AppData%\..\LocalLow\Project Moon\Library Of Ruina\
```

## Known Bugs and Limitations

### Legacy saves may fail to round-trip correctly

Very old LoR saves stored certain fields (e.g. `workshopId`) as raw `UnsignedLong` values. This tool serializes those values to JSON as quoted strings and deserializes them back as `SaveDataType.String`, not `UnsignedLong`. A re-serialized `.dat` would differ from the original in type tag, which may cause the game to misread those fields.

Modern saves do not contain `UnsignedLong` values, so this does not affect saves created with current versions of the game. The type confusion cannot be fixed without a reliable way to distinguish legacy ulong fields from player-defined numeric strings (e.g. deck names `"0"`, `"1"`, ...).

### No validation of save data structure

The tool is a transparent data converter. It does not validate that the JSON you provide matches the structure the game expects. Editing a `.json` file with incorrect types, missing keys, or out-of-range values and converting it back to `.dat` may produce a save file that the game rejects or misparses silently.

### Binary output differs from the original at the byte level

The `.dat` files produced by this tool are **not byte-identical** to the originals, even when the save data is unchanged. The original file contains one `BinaryLibrary` record named `Assembly-CSharp`; the output contains two records with that name (one from the serialization binder, one from the post-processing patch that fixes array type metadata). The game's BinaryFormatter resolves both to the same assembly, so this is functionally harmless.

