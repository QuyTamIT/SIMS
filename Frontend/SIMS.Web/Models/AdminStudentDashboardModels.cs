using System.Globalization;
using SIMS.Application.Dashboards;

namespace SIMS.Web.Models;

public sealed record DashboardRatio(long Value, long Total)
{
    public decimal? Percent => Total > 0 && Value >= 0 && Value <= Total
        ? Math.Round(Value * 100m / Total, 1, MidpointRounding.AwayFromZero) : null;
    public string Label => Percent?.ToString("0.#", CultureInfo.GetCultureInfo("vi-VN")) + (Percent.HasValue ? "%" : "—");
    public string SvgValue => (Percent ?? 0).ToString("0.#", CultureInfo.InvariantCulture);
    public string SvgRemainder => (100 - (Percent ?? 0)).ToString("0.#", CultureInfo.InvariantCulture);
}

public sealed record AdminSystemViewModel(AdminDashboardData Totals, AdminAnalyticsData Analytics)
{
    public DashboardRatio GradeProgress => new(Analytics.GradedEnrollments, Analytics.ActiveEnrollments);
}

public sealed record StudentHubViewModel(StudentGpaData? LatestGpa)
{
    public string GpaLabel => LatestGpa is { IsActive: true } ? "GPA kỳ hiện tại"
        : LatestGpa is { IsPreviousSemester: true } ? "GPA kỳ trước" : "GPA đã lưu gần nhất";
}
