#if !PRIVATE_MODULE
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Content.Server.Database;

/// <summary>
/// Public-build stub: pipeline reports/tags are not persisted without the private module.
/// </summary>
public abstract partial class ServerDbBase
{
    public virtual Task<int> AddPipelineReportAsync(
        ClientPipelineReport report,
        CancellationToken cancel = default)
    {
        return Task.FromResult(0);
    }

    public virtual Task<ClientCacheTag> UpsertCacheTagAsync(
        string tagId,
        Guid userId,
        IPAddress lastIp,
        DateTimeOffset seenAt,
        CancellationToken cancel = default)
    {
        return Task.FromResult(new ClientCacheTag
        {
            TagId = tagId,
            IssuedAt = seenAt,
            FirstUserId = userId,
            LastUserId = userId,
            LastSeenAt = seenAt,
            LastIp = lastIp,
        });
    }

    public virtual Task<Dictionary<string, List<Guid>>> GetLinkedUserIdsByTagsAsync(
        IReadOnlyCollection<string> tagIds,
        CancellationToken cancel = default)
    {
        return Task.FromResult(new Dictionary<string, List<Guid>>());
    }
}
#endif
