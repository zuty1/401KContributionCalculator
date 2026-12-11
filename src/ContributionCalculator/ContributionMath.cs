namespace ContributionCalculator;

public record PayInputs(
    decimal MaxContribution,
    decimal ContributedYtd,
    int RemainingPaychecks,
    decimal PaycheckGross,
    decimal RemainingBonus);

public enum BonusRate
{
    First,
    Second
}

public record SplitPlan(decimal FirstPercent, int FirstPaycheckCount, decimal SecondPercent, BonusRate BonusRate);

public record WithholdingResult(decimal PaycheckWithholding, decimal BonusWithholding)
{
    public decimal Total => PaycheckWithholding + BonusWithholding;
}

public static class ContributionMath
{
    public static decimal RemainingAllowed(PayInputs inputs) =>
        Math.Max(0m, inputs.MaxContribution - inputs.ContributedYtd);

    public static decimal RemainingGross(PayInputs inputs) =>
        inputs.RemainingPaychecks * inputs.PaycheckGross + inputs.RemainingBonus;

    public static decimal RequiredPercent(PayInputs inputs)
    {
        var remainingGross = RemainingGross(inputs);
        if (remainingGross <= 0m)
            return 0m;
        return Math.Round(RemainingAllowed(inputs) / remainingGross * 100m, 2);
    }

    public static decimal WithholdingFor(decimal gross, decimal percent) =>
        Math.Round(gross * percent / 100m, 2);

    public static WithholdingResult SingleRate(PayInputs inputs, decimal percent) =>
        new(
            WithholdingFor(inputs.PaycheckGross, percent) * inputs.RemainingPaychecks,
            WithholdingFor(inputs.RemainingBonus, percent));

    public static WithholdingResult SplitRate(PayInputs inputs, SplitPlan plan)
    {
        var secondPaycheckCount = inputs.RemainingPaychecks - plan.FirstPaycheckCount;
        var paycheckWithholding =
            WithholdingFor(inputs.PaycheckGross, plan.FirstPercent) * plan.FirstPaycheckCount +
            WithholdingFor(inputs.PaycheckGross, plan.SecondPercent) * secondPaycheckCount;
        var bonusPercent = plan.BonusRate == BonusRate.First ? plan.FirstPercent : plan.SecondPercent;
        return new(paycheckWithholding, WithholdingFor(inputs.RemainingBonus, bonusPercent));
    }
}
