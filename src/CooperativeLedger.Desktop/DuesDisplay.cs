using System.Globalization;
using System.Windows.Data;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

// Display labels only. Financial values come from application operations.
public sealed class DuesDisplay : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not DuesHistoryRow row) return "";
        var period = row.BillingPeriod;
        return (parameter as string) switch
        {
            "Period" => period.Start.Day == 1 && period.End == period.Start.AddMonths(1).AddDays(-1)
                ? period.Start.ToString("MMM yyyy", CultureInfo.GetCultureInfo("en-IN")) : row.Period,
            "Charge" => row.Charge is {} charge ? Money(charge) : "Unknown",
            "Estimate" => row.Posted is null && row.Charge is not null ? "Estimate" : "",
            "Unpaid" => row.Outstanding is {} unpaid ? Money(unpaid) : "Not posted",
            "Action" => row.Issue != UnpostedDuesIssue.None ? "Resolve" : row.Posted is null ? "Review" : row.Pending ? "Pay" : "View",
            _ => ""
        };
    }
    public static string Money(decimal amount) => "\u20b9" + amount.ToString("N2", CultureInfo.GetCultureInfo("en-IN"));
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
