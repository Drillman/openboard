namespace OpenBoard.Core;

/// Payload encoding and drop validation for drag-reordering projects in Manage Projects.
public static class ProjectReorderDrag
{
    public const string PayloadPrefix = "project:";

    public static string Encode(string projectId) => PayloadPrefix + projectId;

    public static bool CanAccept(string? draggingProjectId, string targetProjectId, bool hasText) =>
        draggingProjectId is not null && draggingProjectId != targetProjectId && hasText;

    public static string? TryResolveSource(string? draggingProjectId, string targetProjectId, string? payload)
    {
        if (draggingProjectId is null || payload is null || !payload.StartsWith(PayloadPrefix, StringComparison.Ordinal))
            return null;
        var sourceId = payload[PayloadPrefix.Length..];
        if (sourceId.Length == 0 || sourceId != draggingProjectId || sourceId == targetProjectId)
            return null;
        return sourceId;
    }
}
