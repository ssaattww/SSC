using System.Text.Json;
using System.Text.Json.Serialization;
using SSC;

if (args is not (["start", _, _] or ["resume", _, _, _]))
{
    Console.Error.WriteLine("start <models.json> <new-result.json> | resume <previous-result.json> <more-models.json> <new-result.json>");
    return 2;
}

try
{
    Product[] more = Load<Product[]>(args[^2]);
    if (more.Length == 0) throw new InvalidDataException("追加する入力が空です。");

    // 表示用の差分から元の入力を推測せず、保存した順序のまま前回分の後ろに追加する。
    Product[] inputs = args[0] == "resume" ? [.. ReadPrevious(args[1]), .. more] : more;
    if (inputs.Any(p => p?.Color is null || p.Labels is null))
        throw new InvalidDataException("各入力には Color と Labels が必要です。");

    var result = ParallelCompareApi.Compare(inputs, new() { StringKeyComparison = StringComparison.OrdinalIgnoreCase });
    if (result.HasError) throw new InvalidDataException(string.Join("; ", result.Issues.Select(i => i.Message)));
    var differences = result.GetDiffEntries().Select(e => new
    {
        e.Path, Kind = e.Kind.ToString(),
        Slots = e.Values.Select(v => new { v.ModelIndex, v.Value, State = v.State.ToString() })
    });
    var json = JsonSerializer.SerializeToUtf8Bytes(new { FormatVersion = 1, ModelContract = "product-v1",
        Profile = "keys-ordinal-ignore-case-v1", Inputs = inputs, Differences = differences, result.Issues },
        new JsonSerializerOptions { WriteIndented = true });

    // 完成したファイルだけを公開し、既存の結果は上書きしない。
    var destination = Path.GetFullPath(args[^1]);
    var temp = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
    var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    try
    {
        using (stream) { stream.Write(json); }
        File.Move(temp, destination);
    }
    catch
    {
        File.Delete(temp);
        throw;
    }
    return 0;
}
catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or InvalidDataException or ArgumentException or NotSupportedException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static T Load<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllBytes(path))
    ?? throw new InvalidDataException("入力が null です。");

static Product[] ReadPrevious(string path) =>
    Load<Previous>(path) is { FormatVersion: 1, ModelContract: "product-v1", Profile: "keys-ordinal-ignore-case-v1", Inputs.Length: > 0 } prior
        ? prior.Inputs : throw new InvalidDataException("保存形式・モデル契約・設定の版、または保存入力を確認してください。");

record Previous(int FormatVersion, string ModelContract, string Profile, Product[] Inputs);
record Product([property: JsonRequired] int Price, [property: JsonRequired] string Color,
               [property: JsonRequired] Dictionary<string, int?> Labels);
