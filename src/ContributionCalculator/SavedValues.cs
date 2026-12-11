using System.IO;
using System.Text.Json;

namespace ContributionCalculator;

public record SavedValues(
    string MaxContribution = "",
    string ContributedYtd = "",
    string RemainingPaychecks = "",
    string PaycheckGross = "",
    string RemainingBonus = "",
    string SinglePercent = "",
    string FirstPercent = "",
    string FirstPaycheckCount = "",
    string SecondPercent = "",
    BonusRate BonusRate = BonusRate.First)
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ContributionCalculator",
        "values.json");

    public static SavedValues Load()
    {
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize<SavedValues>(File.ReadAllText(FilePath)) ?? new SavedValues()
                : new SavedValues();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new SavedValues();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
