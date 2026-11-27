namespace SIMS.Application.Courses;

public static class PrerequisiteGraph
{
    public static bool IsValid(Guid courseId, Guid? parent, IReadOnlyList<PrerequisiteLink> graph)
    {
        var links = graph.ToDictionary(n => n.Id);
        var visited = new HashSet<Guid> { courseId };
        while (parent is { } id)
        {
            if (!visited.Add(id) || !links.TryGetValue(id, out var node) || node.IsDeleted) return false;
            parent = node.Parent;
        }
        return true;
    }
}
