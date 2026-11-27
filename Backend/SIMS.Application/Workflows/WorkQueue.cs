namespace SIMS.Application.Workflows;

public sealed record WorkQueueItem(string Title, int Count, string Description, string Path);
public sealed record WorkQueuePage(string Role, IReadOnlyList<WorkQueueItem> Items);
public interface IWorkQueueQueries
{
    Task<WorkQueuePage> GetAsync(WorkflowActor actor, CancellationToken ct = default);
}
