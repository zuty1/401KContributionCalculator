using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ContributionCalculator;

public partial class MainWindow : Window
{
    private const string Blank = "—";

    private bool _valuesRestored;

    public MainWindow()
    {
        InitializeComponent();
        RestoreValues(SavedValues.Load());
        _valuesRestored = true;
        Recalculate();
    }

    private void OnInputChanged(object sender, RoutedEventArgs e)
    {
        if (!_valuesRestored)
            return;
        Recalculate();
        CaptureValues().Save();
    }

    private void RestoreValues(SavedValues values)
    {
        MaxContributionBox.Text = values.MaxContribution;
        ContributedYtdBox.Text = values.ContributedYtd;
        RemainingPaychecksBox.Text = values.RemainingPaychecks;
        PaycheckGrossBox.Text = values.PaycheckGross;
        RemainingBonusBox.Text = values.RemainingBonus;
        SinglePercentBox.Text = values.SinglePercent;
        FirstPercentBox.Text = values.FirstPercent;
        FirstPaycheckCountBox.Text = values.FirstPaycheckCount;
        SecondPercentBox.Text = values.SecondPercent;
        BonusFirstRadio.IsChecked = values.BonusRate == BonusRate.First;
        BonusSecondRadio.IsChecked = values.BonusRate == BonusRate.Second;
    }

    private SavedValues CaptureValues() => new(
        MaxContributionBox.Text,
        ContributedYtdBox.Text,
        RemainingPaychecksBox.Text,
        PaycheckGrossBox.Text,
        RemainingBonusBox.Text,
        SinglePercentBox.Text,
        FirstPercentBox.Text,
        FirstPaycheckCountBox.Text,
        SecondPercentBox.Text,
        BonusSecondRadio.IsChecked == true ? BonusRate.Second : BonusRate.First);

    private void OnTextBoxFocused(object sender, RoutedEventArgs e) => ((TextBox)sender).SelectAll();

    private void Recalculate()
    {
        var inputs = ReadInputs();
        ShowResults(inputs);
        ShowSingleRate(inputs);
        ShowSplitRate(inputs);
    }

    private PayInputs? ReadInputs()
    {
        if (TryParseMoney(MaxContributionBox, out var max) &&
            TryParseMoney(ContributedYtdBox, out var ytd) &&
            TryParseCount(RemainingPaychecksBox, out var paychecks) &&
            TryParseMoney(PaycheckGrossBox, out var gross))
        {
            var bonus = string.IsNullOrWhiteSpace(RemainingBonusBox.Text) ? 0m : ParseMoneyOrNull(RemainingBonusBox);
            if (bonus is { } validBonus)
                return new PayInputs(max, ytd, paychecks, gross, validBonus);
        }
        return null;
    }

    private void ShowResults(PayInputs? inputs)
    {
        if (inputs is null)
        {
            RemainingAllowedText.Text = Blank;
            RemainingGrossText.Text = Blank;
            RequiredPercentText.Text = Blank;
            return;
        }

        RemainingAllowedText.Text = FormatMoney(ContributionMath.RemainingAllowed(inputs));
        RemainingGrossText.Text = FormatMoney(ContributionMath.RemainingGross(inputs));
        RequiredPercentText.Text = FormatPercent(ContributionMath.RequiredPercent(inputs));
    }

    private void ShowSingleRate(PayInputs? inputs)
    {
        if (inputs is null || !TryParsePercent(SinglePercentBox, out var percent))
        {
            ShowWithholding(null, null, SinglePaycheckText, SingleBonusText, SingleTotalText, SingleDifferenceText);
            return;
        }

        ShowWithholding(inputs, ContributionMath.SingleRate(inputs, percent),
            SinglePaycheckText, SingleBonusText, SingleTotalText, SingleDifferenceText);
    }

    private void ShowSplitRate(PayInputs? inputs)
    {
        SecondPercentLabel.Content = inputs is not null && TryParseCount(FirstPaycheckCountBox, out var firstCount)
            ? $"Percentage 2 (remaining {Math.Max(0, inputs.RemainingPaychecks - firstCount)} paychecks)"
            : "Percentage 2";

        var plan = ReadSplitPlan(inputs);
        if (inputs is null || plan is null)
        {
            ShowWithholding(null, null, SplitPaycheckText, SplitBonusText, SplitTotalText, SplitDifferenceText);
            return;
        }

        if (plan.FirstPaycheckCount > inputs.RemainingPaychecks)
        {
            ShowWithholding(null, null, SplitPaycheckText, SplitBonusText, SplitTotalText, SplitDifferenceText);
            SplitDifferenceText.Text = "Paychecks at percentage 1 exceeds remaining paychecks";
            SplitDifferenceText.Foreground = Brushes.Firebrick;
            return;
        }

        ShowWithholding(inputs, ContributionMath.SplitRate(inputs, plan),
            SplitPaycheckText, SplitBonusText, SplitTotalText, SplitDifferenceText);
    }

    private SplitPlan? ReadSplitPlan(PayInputs? inputs)
    {
        if (inputs is null ||
            !TryParsePercent(FirstPercentBox, out var first) ||
            !TryParseCount(FirstPaycheckCountBox, out var firstCount) ||
            !TryParsePercent(SecondPercentBox, out var second))
            return null;

        var bonusRate = BonusSecondRadio.IsChecked == true ? BonusRate.Second : BonusRate.First;
        return new SplitPlan(first, firstCount, second, bonusRate);
    }

    private static void ShowWithholding(
        PayInputs? inputs,
        WithholdingResult? result,
        TextBlock paycheckText,
        TextBlock bonusText,
        TextBlock totalText,
        TextBlock differenceText)
    {
        if (inputs is null || result is null)
        {
            paycheckText.Text = Blank;
            bonusText.Text = Blank;
            totalText.Text = Blank;
            differenceText.Text = string.Empty;
            return;
        }

        paycheckText.Text = FormatMoney(result.PaycheckWithholding);
        bonusText.Text = FormatMoney(result.BonusWithholding);
        totalText.Text = FormatMoney(result.Total);

        var difference = result.Total - ContributionMath.RemainingAllowed(inputs);
        (differenceText.Text, differenceText.Foreground) = difference switch
        {
            > 0 => ($"Over the max by {FormatMoney(difference)}", Brushes.Firebrick),
            < 0 => ($"Under the max by {FormatMoney(-difference)}", Brushes.DarkGoldenrod),
            _ => ("Exactly reaches the max", Brushes.ForestGreen)
        };
    }

    private static bool TryParseMoney(TextBox box, out decimal value)
    {
        var parsed = ParseMoneyOrNull(box);
        value = parsed ?? 0m;
        return parsed is not null;
    }

    private static decimal? ParseMoneyOrNull(TextBox box) =>
        decimal.TryParse(box.Text, NumberStyles.Currency, CultureInfo.CurrentCulture, out var value) && value >= 0
            ? value
            : null;

    private static bool TryParsePercent(TextBox box, out decimal value) =>
        decimal.TryParse(box.Text.Trim().TrimEnd('%'), NumberStyles.Number, CultureInfo.CurrentCulture, out value) &&
        value is >= 0 and <= 100;

    private static bool TryParseCount(TextBox box, out int value) =>
        int.TryParse(box.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value) && value >= 0;

    private static string FormatMoney(decimal value) => value.ToString("C2", CultureInfo.CurrentCulture);

    private static string FormatPercent(decimal value) => $"{value:0.00}%";
}
