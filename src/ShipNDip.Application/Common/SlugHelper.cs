using System.Text;
using System.Text.RegularExpressions;

namespace ShipNDip.Application.Common;

/// <summary>Turns a name like "Wireless Earbuds Pro" into a URL-friendly slug: "wireless-earbuds-pro".</summary>
public static partial class SlugHelper
{
    public static string Generate(string text)
    {
        var lower = text.Trim().ToLowerInvariant();
        var builder = new StringBuilder(lower.Length);
        foreach (var c in lower)
            builder.Append(char.IsLetterOrDigit(c) ? c : '-');

        var slug = MultipleDashes().Replace(builder.ToString(), "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? "item" : slug;
    }

    /// <summary>Appends -2, -3, ... until <paramref name="exists"/> says the slug is free.</summary>
    public static async Task<string> GenerateUniqueAsync(string text, Func<string, Task<bool>> exists)
    {
        var baseSlug = Generate(text);
        var slug = baseSlug;
        var counter = 2;
        while (await exists(slug))
            slug = $"{baseSlug}-{counter++}";
        return slug;
    }

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultipleDashes();
}
