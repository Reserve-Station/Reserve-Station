#if !PRIVATE_MODULE
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Content.Server.Database;

/// <summary>
/// Public-build stub delegation for the pipeline DB surface (storage disabled).
/// </summary>
public sealed partial class ServerDbManager
{
    public Task<int> AddPipelineReportAsync(
        ClientPipelineReport report,
        CancellationToken cancel = default)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.AddPipelineReportAsync(report, cancel));
    }

    public Task<ClientCacheTag> UpsertCacheTagAsync(
        string tagId,
        Guid userId,
        IPAddress lastIp,
        DateTimeOffset seenAt,
        CancellationToken cancel = default)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.UpsertCacheTagAsync(tagId, userId, lastIp, seenAt, cancel));
    }

    public Task<Dictionary<string, List<Guid>>> GetLinkedUserIdsByTagsAsync(
        IReadOnlyCollection<string> tagIds,
        CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetLinkedUserIdsByTagsAsync(tagIds, cancel));
    }
}
#endif
