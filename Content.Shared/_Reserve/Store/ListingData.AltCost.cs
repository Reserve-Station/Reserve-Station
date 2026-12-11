using System.Linq;
using Content.Goobstation.Maths.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Shared.Store;

public partial class ListingData
{
    [DataField]
    public Dictionary<ProtoId<CurrencyPrototype>, int>? AltCostCurrencyPriorities;
}

public sealed partial class ListingDataWithCostModifiers
{
    /// <summary>
    /// Selects a set amount of currencies from <see cref="ListingData.AltCostCurrencyPriorities"/> based on priority.
    /// </summary>
    public Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2>? TryGetSelectedCurrenciesForPurchase(
        Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> balance,
        out bool skipped)
    {
        skipped = true;

        if (AltCostCurrencyPriorities is not { } dict || dict.Count == 0)
            return null;

        skipped = false;

        var selectedCurrencies = new Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2>();
        var sum = Cost.Sum(x => x.Value.Float());
        var remainingSum = sum;

        foreach (var (key, _) in dict.OrderByDescending(x => x.Value))
        {
            if (!Cost.TryGetValue(key, out var cost))
                continue;

            if (cost == FixedPoint2.Zero)
            {
                selectedCurrencies[key] = FixedPoint2.Zero;
                return selectedCurrencies;
            }

            var ratio = sum / cost.Float();
            if (ratio == 0f)
                return selectedCurrencies;

            var oldRemaining = remainingSum;
            remainingSum = MathF.Max(0f, oldRemaining - balance.GetValueOrDefault(key, 0).Float() * ratio);

            selectedCurrencies[key] = (oldRemaining - remainingSum) / ratio;
            if (remainingSum <= 0f)
                return selectedCurrencies;
        }

        return null;
    }
}
