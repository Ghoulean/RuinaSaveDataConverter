using Converter;
using GameSave;

const string Usage = """
Usage: RuinaSaveDataConverter <input> [options]

Converts between LoR's binary save format (.dat) and JSON.

Options:
  --from-format dat|json    Force input format  (default: auto-detected from extension)
  --to-format   dat|json    Force output format (default: auto-detected from --output extension,
                                                 or 'json' when writing to stdout)
  --output <file>           Write output to file instead of stdout
                            Required when --to-format is 'dat'.

Examples:
  RuinaSaveDataConverter save_slot_1.dat                    # .dat -> JSON (stdout)
  RuinaSaveDataConverter save_slot_1.dat --output save.json # .dat -> JSON file
  RuinaSaveDataConverter save.json --output save_slot_1.dat # JSON -> .dat
  RuinaSaveDataConverter mystery --from-format dat --to-format json
""";

if (args.Length == 0 || args[0] is "-h" or "--help")
{
    Console.WriteLine(Usage);
    return 0;
}

string inputPath = args[0];
string? outputPath = null;
string? fromFormatOverride = null;
string? toFormatOverride = null;

for (int i = 1; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--from-format" when i + 1 < args.Length:
            fromFormatOverride = args[++i].ToLowerInvariant();
            break;
        case "--to-format" when i + 1 < args.Length:
            toFormatOverride = args[++i].ToLowerInvariant();
            break;
        case "--output" when i + 1 < args.Length:
            outputPath = args[++i];
            break;
        default:
            Console.Error.WriteLine($"Unknown argument: {args[i]}");
            Console.Error.WriteLine(Usage);
            return 1;
    }
}

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"File not found: {inputPath}");
    return 1;
}

string? fromFormat = fromFormatOverride ?? DetectFormat(inputPath);
if (fromFormat is null)
{
    Console.Error.WriteLine($"Cannot detect input format from extension '{Path.GetExtension(inputPath)}'. Use --from-format.");
    return 1;
}

string? toFormat = toFormatOverride
    ?? (outputPath is not null ? DetectFormat(outputPath) : "json");
if (toFormat is null)
{
    Console.Error.WriteLine($"Cannot detect output format from extension '{Path.GetExtension(outputPath)}'. Use --to-format.");
    return 1;
}

if (!IsValidFormat(fromFormat))
{
    Console.Error.WriteLine($"Unknown --from-format '{fromFormat}'. Use dat or json.");
    return 1;
}
if (!IsValidFormat(toFormat))
{
    Console.Error.WriteLine($"Unknown --to-format '{toFormat}'. Use dat or json.");
    return 1;
}

if (toFormat == "dat" && outputPath is null)
{
    Console.Error.WriteLine("Cannot write binary .dat to stdout. Use --output <file>.");
    return 1;
}

try
{
    Console.Error.WriteLine($"Reading  ({fromFormat}): {inputPath}");

    SaveData saveData = fromFormat switch
    {
        "dat"  => Deserializer.Load(inputPath),
        "json" => JsonToSaveData.Load(File.ReadAllText(inputPath)),
        _      => throw new InvalidOperationException()
    };

    Console.Error.WriteLine($"Writing  ({toFormat}): {outputPath ?? "(stdout)"}");

    if (toFormat == "dat")
    {
        Serializer.Save(outputPath!, saveData);
    }
    else
    {
        string text = JsonConverter.Convert(saveData);
        if (outputPath is not null)
            File.WriteAllText(outputPath, text);
        else
            Console.WriteLine(text);
    }

    Console.Error.WriteLine("Done.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    Console.Error.WriteLine(ex.ToString());
    return 1;
}

static string? DetectFormat(string path) => Path.GetExtension(path).ToLowerInvariant() switch
{
    ".dat"  => "dat",
    ".json" => "json",
    _       => null
};

static bool IsValidFormat(string fmt) => fmt is "dat" or "json";
