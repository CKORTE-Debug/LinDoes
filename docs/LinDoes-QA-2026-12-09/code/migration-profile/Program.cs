using System.Text;
using System.Text.Json;
using LinDoes.MigrationProfile.Reference;

// IDs in example.json and tests are synthetic. They make no compatibility claim.
const string valid = """
{"schemaVersion":1,"locale":"ja-JP","keyboardLayout":"jp","timeZone":"Asia/Tokyo",
"importantGames":[{"steamAppId":123456,"importance":"Critical"}],
"appSelections":["office"],"hardwareHints":["pci:1234:5678"]}
""";

ProfileEnvironment environment = new(
    new HashSet<string>(["ja-JP", "en-US", "sv-SE"], StringComparer.Ordinal),
    new HashSet<string>(["jp", "us", "se"], StringComparer.Ordinal),
    new HashSet<string>(["Asia/Tokyo", "Europe/Stockholm", "UTC"], StringComparer.Ordinal),
    new Dictionary<string, string>(StringComparer.Ordinal) { ["office"] = "org.libreoffice.LibreOffice" });

if (args is ["--inspect", var path])
{
    try
    {
        using FileStream stream = File.OpenRead(path);
        ReviewPlan plan = ProfilePlanner.Create(ProfileReader.Read(stream), environment);
        Console.WriteLine(JsonSerializer.Serialize(plan, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidProfileException)
    {
        Console.Error.WriteLine("The profile could not be imported. No settings were changed.");
        return 2;
    }
}
if (args.Length != 0)
{
    Console.Error.WriteLine("Usage: dotnet run [-- --inspect example.json]");
    return 2;
}

int passed = 0;
void Check(string name, Action test)
{
    test();
    passed++;
    Console.WriteLine($"PASS {name}");
}
MigrationProfile Parse(string json)
{
    using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));
    return ProfileReader.Read(stream);
}
void Reject(string json)
{
    try { Parse(json); }
    catch (InvalidProfileException) { return; }
    throw new Exception("Expected a bounded, safe import rejection.");
}
void Assert(bool condition)
{
    if (!condition) throw new Exception("Reference verification failed.");
}

Check("valid profile produces a review-only plan", () => {
    ReviewPlan plan = ProfilePlanner.Create(Parse(valid), environment);
    Assert(plan.RequiresUserReview && plan.SuggestedFlatpakIds.SequenceEqual(["org.libreoffice.LibreOffice"])
        && plan.ImportantGames.Single().Importance == "Critical");
});
Check("future schema rejected", () => Reject(valid.Replace("\"schemaVersion\":1", "\"schemaVersion\":2")));
Check("missing schema rejected", () => Reject(valid.Replace("\"schemaVersion\":1,", "")));
Check("duplicate root property rejected", () => Reject(valid.Replace("\"schemaVersion\":1", "\"schemaVersion\":1,\"schemaVersion\":1")));
Check("imported command rejected", () => Reject(valid.Replace("\"schemaVersion\":1", "\"schemaVersion\":1,\"command\":\"anything\"")));
Check("duplicate game property rejected", () => Reject(valid.Replace("\"steamAppId\":123456", "\"steamAppId\":123456,\"steamAppId\":123456")));
Check("unknown importance rejected", () => Reject(valid.Replace("Critical", "Mandatory")));
Check("zero Steam ID rejected", () => Reject(valid.Replace("123456", "0")));
Check("duplicate game rejected", () => Reject(valid.Replace("[{\"steamAppId\":123456,\"importance\":\"Critical\"}]", "[{\"steamAppId\":123456,\"importance\":\"Critical\"},{\"steamAppId\":123456,\"importance\":\"Important\"}]")));
Check("app URL rejected", () => Reject(valid.Replace("\"office\"", "\"https://example.invalid/app\"")));
Check("app shell payload rejected", () => Reject(valid.Replace("\"office\"", "\"office; anything\"")));
Check("raw hardware path rejected", () => Reject(valid.Replace("pci:1234:5678", "/home/person/device")));
Check("malformed JSON rejected", () => Reject("{broken"));
Check("null root rejected", () => Reject("null"));
Check("null collection rejected", () => Reject(valid.Replace("[\"office\"]", "null")));
Check("number in text field rejected", () => Reject(valid.Replace("\"ja-JP\"", "42")));
Check("oversized document rejected", () => Reject(new string(' ', ProfileReader.MaximumBytes + 1)));
Check("unsupported local preference rejected before planning", () => {
    try { ProfilePlanner.Create(Parse(valid.Replace("ja-JP", "en-GB")), environment); }
    catch (InvalidProfileException) { return; }
    throw new Exception("Unsupported local preference accepted.");
});
Check("unknown curated app rejected before planning", () => {
    try { ProfilePlanner.Create(Parse(valid.Replace("office", "unknown-app")), environment); }
    catch (InvalidProfileException) { return; }
    throw new Exception("Unknown app accepted.");
});
Console.WriteLine($"{passed} reference checks passed. No settings, applications, disks, or boot entries were changed.");
return 0;
