using System.Globalization;

namespace Mall.Client.Models;

public sealed class CatalogFilterState
{
    public const string AllPreset = "all";
    public const string Under100Preset = "0-99";
    public const string Between100And199Preset = "100-199";
    public const string Over200Preset = "200+";

    public string Keyword { get; set; } = string.Empty;
    public string MinPriceText { get; set; } = string.Empty;
    public string MaxPriceText { get; set; } = string.Empty;
    public string SelectedPricePreset { get; set; } = AllPreset;

    public void ApplyPreset(string preset)
    {
        SelectedPricePreset = preset;

        switch (preset)
        {
            case Under100Preset:
                MinPriceText = "0";
                MaxPriceText = "99";
                break;
            case Between100And199Preset:
                MinPriceText = "100";
                MaxPriceText = "199";
                break;
            case Over200Preset:
                MinPriceText = "200";
                MaxPriceText = string.Empty;
                break;
            default:
                MinPriceText = string.Empty;
                MaxPriceText = string.Empty;
                SelectedPricePreset = AllPreset;
                break;
        }
    }

    public void Clear()
    {
        Keyword = string.Empty;
        MinPriceText = string.Empty;
        MaxPriceText = string.Empty;
        SelectedPricePreset = AllPreset;
    }

    public (decimal? MinPrice, decimal? MaxPrice, string? Error) ParsePriceRange()
    {
        var minPrice = ParseDecimal(MinPriceText, out var minValid);
        if (!minValid)
        {
            return (null, null, "最低价格格式不正确，请填写数字。");
        }

        var maxPrice = ParseDecimal(MaxPriceText, out var maxValid);
        if (!maxValid)
        {
            return (null, null, "最高价格格式不正确，请填写数字。");
        }

        if (minPrice is < 0 || maxPrice is < 0)
        {
            return (null, null, "价格不能小于 0。");
        }

        if (minPrice is not null && maxPrice is not null && minPrice > maxPrice)
        {
            return (null, null, "最低价不能高于最高价。");
        }

        return (minPrice, maxPrice, null);
    }

    private static decimal? ParseDecimal(string? text, out bool isValid)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            isValid = true;
            return null;
        }

        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value) ||
            decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
        {
            isValid = true;
            return value;
        }

        isValid = false;
        return null;
    }
}