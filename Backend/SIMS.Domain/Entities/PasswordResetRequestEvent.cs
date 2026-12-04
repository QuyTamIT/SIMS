using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

/// <summary>
/// Processing history milestone recorded for a <see cref="PasswordResetRequest"/>.
/// </summary>
public class PasswordResetRequestEvent : BaseEntity
{
    public Guid RequestId { get; set; }

    public PasswordResetRequest? Request { get; set; }

    public required string EventType { get; set; }

    public string? ActorUserId { get; set; }

    public string? ActorDisplay { get; set; }

    public required string Summary { get; set; }

    public string? Detail { get; set; }

    public DateTime OccurredAt { get; set; }
}
