using System.Globalization;
using System.Windows.Data;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public sealed class BusinessLabel : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        Member m => $"{m.MemberId}, {m.FullName}, joined {m.JoiningDate:dd MMM yyyy}",
        StaffAccount a => $"{a.Username}, {a.Role}",
        DuesBalance b => $"{b.MemberId}, {b.FullName}, {b.Period}, assessed INR {b.Assessed:N2}, paid {b.Paid:N2}, outstanding {b.Outstanding:N2}, overdue {b.Overdue:N2}",
        DuesHistoryRow r => $"{r.Period}, {r.Status}, charge INR {r.Charge:N2}, outstanding {r.Outstanding:N2}",
        LoanListItem l => $"{l.Reference}, {l.MemberId}, {l.FullName}, original principal INR {l.OriginalPrincipal:N2}",
        MemberLoanDetails l => $"{l.Reference}, {l.Status}, principal INR {l.Principal:N2}, posted interest {l.PostedInterest:N2}",
        LoanEntry e => $"{e.Date:dd MMM yyyy}, {e.Kind}, INR {e.Amount:N2}, {e.Reference}",
        LoanInstallmentBalance i => $"Due {i.DueDate:dd MMM yyyy}, assessed INR {i.Assessed:N2}, paid {i.Paid:N2}, outstanding {i.Outstanding:N2}",
        JoiningChargeMode.FullPeriod => "Full period",
        JoiningChargeMode.Prorated => "Prorated by active days",
        _ => value?.ToString() ?? ""
    };
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
