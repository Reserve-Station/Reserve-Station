#if !PRIVATE_MODULE
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Content.Server.Database;

/// <summary>
/// Public-build stub of the pipeline DB surface: storage is disabled without the private module.
/// The full declarations live in Private/Content.Server/Database/IServerDbManager.PipelineMetrics.cs.
/// </summary>
public partial interface IServerDbManager
{
    Task<int> AddPipelineReportAsync(ClientPipelineReport report, CancellationToken cancel = default);

    Task<ClientCacheTag> UpsertCacheTagAsync(
        string tagId,
        Guid userId,
        IPAddress lastIp,
        DateTimeOffset seenAt,
        CancellationToken cancel = default);

    Task<Dictionary<string, List<Guid>>> GetLinkedUserIdsByTagsAsync(
        IReadOnlyCollection<string> tagIds,
        CancellationToken cancel = default);
}
#endif
