using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

/// <summary>
/// Processing history milestone recorded for an <see cref="AccountAccessRequest"/>.
/// </summary>
public class AccountAccessRequestEvent : BaseEntity
{
    public Guid RequestId { get; set; }

    public AccountAccessRequest? Request { get; set; }

    public required string EventType { get; set; }

    public string? ActorUserId { get; set; }

    public string? ActorDisplay { get; set; }

    public required string Summary { get; set; }

    public string? Detail { get; set; }

    public DateTime OccurredAt { get; set; }
}
