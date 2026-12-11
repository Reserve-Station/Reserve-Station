using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared.Database;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._Reserve.PipelineMetrics;

/// <summary>
/// Server-side coordinator for client pipeline metrics warmups, cache tags,
/// correlation evaluation, and session holds.
/// </summary>
public interface IPipelineMetricsManager
{
    /// <summary>
    /// Returns true when PipelineMetrics is enabled via CVar and has a configured signing key.
    /// </summary>
    bool IsEnabled { get; }

    void Initialize();
    void Shutdown();

    /// <summary>
    /// Evaluates currently connected sessions against a newly placed server ban.
    /// </summary>
    void OnPlayerBanned(BanDef ban);

    /// <summary>
    /// Signs a cache tag ID with the server signing key.
    /// </summary>
    string SignCacheTag(string tagId, long issuedUnixSeconds);

    /// <summary>
    /// Verifies a signed cache tag string and extracts its <paramref name="tagId"/>.
    /// </summary>
    bool TryVerifyCacheTag(string signedTag, out string tagId, out long issuedUnixSeconds);

    /// <summary>
    /// Returns true if the connected session currently has an active hold in memory.
    /// </summary>
    bool IsSessionHoldActive(NetUserId userId);

    /// <summary>
    /// Checks whether an incoming connection has an active hold and applies probabilistic connect throttling.
    /// </summary>
    Task<(ConnectionDenyReason Reason, string Message)?> CheckHoldOnConnectAsync(NetConnectingArgs e);

    /// <summary>
    /// Applies or updates a manual session hold for <paramref name="userId"/>.
    /// </summary>
    Task<ClientSessionHold> ApplyManualHoldAsync(
        Guid userId,
        string? targetUsername = null,
        string? reason = null,
        NetUserId? adminUserId = null,
        string? adminName = null);

    /// <summary>
    /// Revokes any active session holds for <paramref name="userId"/>.
    /// </summary>
    Task<int> RevokeHoldAsync(
        Guid userId,
        string? targetUsername = null,
        NetUserId? adminUserId = null,
        string? adminName = null);

    /// <summary>
    /// Clears in-memory hold state and cancels any scheduled pacing fault for a session.
    /// </summary>
    void ClearSessionHold(NetUserId userId);

    /// <summary>
    /// Gets the latest recorded DB report ID for an active session, if any.
    /// </summary>
    bool TryGetActiveReportId(ICommonSession session, out int reportId);
}
