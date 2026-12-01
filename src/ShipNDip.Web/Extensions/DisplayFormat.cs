using System.Globalization;
using ShipNDip.Domain.Enums;

namespace ShipNDip.Web.Extensions;

/// <summary>Presentation helpers shared by views (currency, dates, status badges).</summary>
public static class DisplayFormat
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
    private static readonly TimeZoneInfo Jordan = FindJordanTimeZone();

    /// <summary>12.5 → "12.500 JD"</summary>
    public static string Jod(decimal amount) => $"{amount.ToString("N3", Culture)} JD";

    public static string LocalDate(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, Jordan).ToString("dd MMM yyyy", Culture);

    public static string LocalDateTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, Jordan).ToString("dd MMM yyyy, HH:mm", Culture);

    /// <summary>A date picked in Jordan (e.g. coupon expiry) → the last moment of that day, in UTC.</summary>
    public static DateTime ToUtcEndOfDay(DateTime localDate) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localDate.Date.AddDays(1).AddSeconds(-1), DateTimeKind.Unspecified), Jordan);

    public static DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Jordan);

    public static string StatusCss(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "badge-amber",
        OrderStatus.Paid => "badge-blue",
        OrderStatus.Processing => "badge-violet",
        OrderStatus.Shipped => "badge-teal",
        OrderStatus.Delivered => "badge-green",
        OrderStatus.Cancelled => "badge-red",
        _ => "badge-gray"
    };

    public static string PaymentCss(PaymentStatus status) => status switch
    {
        PaymentStatus.Paid => "badge-green",
        PaymentStatus.Refunded => "badge-gray",
        _ => "badge-amber"
    };

    /// <summary>A stable colour per product, used by the image placeholder when no photo is uploaded.</summary>
    public static int Hue(int id) => id * 47 % 360;

    public static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => char.IsLetterOrDigit(w[0])).Take(2).Select(w => char.ToUpperInvariant(w[0])));

    private static TimeZoneInfo FindJordanTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time"); }
    }
}
