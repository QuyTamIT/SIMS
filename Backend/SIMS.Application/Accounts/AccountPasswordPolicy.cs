namespace SIMS.Application.Accounts;

public sealed record AccountPasswordPolicy(int MinimumLength, int MaximumLength, bool RequireComplexity)
{
    public static AccountPasswordPolicy Development { get; } = new(6, 100, false);
    public static AccountPasswordPolicy Production { get; } = new(12, 128, true);

    public bool AcceptsLength(string password) => password.Length >= MinimumLength && password.Length <= MaximumLength;
}
