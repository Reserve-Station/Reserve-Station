using System.Linq;
using Content.Goobstation.Maths.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Shared.Store;

public partial class ListingData
{
    [DataField]
    public Dictionary<ProtoId<CurrencyPrototype>, int>? AltCostCurrencyPriorities;

    /// <summary>
    /// Selects a set amount of currencies from <see cref="AltCostCurrencyPriorities"/> based on priority.
    /// </summary>
    public Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2>? TryGetSelectedCurrenciesForPurchase(
        IReadOnlyDictionary<ProtoId<CurrencyPrototype>, FixedPoint2> actualCost,
        Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> balance,
        out bool skipped)
    {
        skipped = true;

        if (AltCostCurrencyPriorities is not { } dict || dict.Count == 0)
            return null;

        var validCurrencies = new List<(ProtoId<CurrencyPrototype> Key, int Priority, FixedPoint2 Cost)>();
        foreach (var (key, priority) in dict)
        {
            if (actualCost.TryGetValue(key, out var cost) && cost > FixedPoint2.Zero)
                validCurrencies.Add((key, priority, cost));
        }

        if (validCurrencies.Count == 0)
            return null;

        skipped = false;

        var selectedCurrencies = new Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2>();
        var remainingFraction = 1.0;

        foreach (var (key, _, cost) in validCurrencies.OrderByDescending(x => x.Priority).ThenBy(x => x.Key.Id))
        {
            var avail = balance.GetValueOrDefault(key, FixedPoint2.Zero);
            if (avail <= FixedPoint2.Zero)
                continue;

            var neededHundredths = (int) Math.Ceiling(remainingFraction * cost.Value - 1e-9);
            if (neededHundredths <= 0)
                break;

            var needed = FixedPoint2.FromHundredths(neededHundredths);
            if (avail >= needed)
            {
                selectedCurrencies[key] = needed;
                return selectedCurrencies;
            }

            selectedCurrencies[key] = avail;
            remainingFraction -= avail.Value / (double) cost.Value;
            if (remainingFraction <= 1e-9)
                return selectedCurrencies;
        }

        return null;
    }

    /// <summary>
    /// Gets the currency amounts to display for an alt-cost listing, or null if alt-cost does not apply.
    /// </summary>
    public IReadOnlyDictionary<ProtoId<CurrencyPrototype>, FixedPoint2>? GetAltDisplayCost(
        IReadOnlyDictionary<ProtoId<CurrencyPrototype>, FixedPoint2> actualCost,
        Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> balance)
    {
        var selected = TryGetSelectedCurrenciesForPurchase(actualCost, balance, out var skipped);
        if (skipped)
            return null;

        if (selected != null)
            return selected;

        var lowestPriority = AltCostCurrencyPriorities!
            .Where(x => actualCost.TryGetValue(x.Key, out var cost) && cost > FixedPoint2.Zero)
            .OrderBy(x => x.Value)
            .ThenBy(x => x.Key.Id)
            .First()
            .Key;

        return new Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2>
        {
            [lowestPriority] = actualCost[lowestPriority],
        };
    }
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
        return TryGetSelectedCurrenciesForPurchase(Cost, balance, out skipped);
    }
}
