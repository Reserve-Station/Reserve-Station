// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Common.Patrons;
using Content.Server._RMC14.LinkAccount;
using Content.Shared._RMC14.LinkAccount;
using Content.Shared._Reserve.Maecenas;
using Content.Shared.Ghost;
using Robust.Server.Player;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Maecenas;

/// <summary>
/// Gives ghosts and admin ghosts their player's personal or tier-unlocked ghost sprite.
/// </summary>
public sealed class PersonalGhostSystem : EntitySystem
{
    [Dependency] private readonly LinkAccountManager _linkAccount = default!;
    [Dependency] private readonly IPlayerManager _player = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;

    public override void Initialize()
    {
        // Broadcast, since GhostComponent's directed PlayerAttachedEvent is taken by ghost cosmetics.
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeNetworkEvent<ChangePersonalGhostEvent>(OnChangePersonalGhost);

        _linkAccount.PatronUpdated += OnPatronUpdated;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _linkAccount.PatronUpdated -= OnPatronUpdated;
    }

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        if (HasComp<GhostComponent>(args.Entity))
            Apply(args.Entity, args.Player);
    }

    private void OnPatronUpdated((NetUserId Id, SharedRMCPatronFull Patron) tuple)
    {
        if (_player.TryGetSessionById(tuple.Id, out var session) &&
            session.AttachedEntity is { } uid &&
            HasComp<GhostComponent>(uid))
        {
            Apply(uid, session);
        }
    }

    private void OnChangePersonalGhost(ChangePersonalGhostEvent ev, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        var ghosts = MaecenasPersonal.GetAvailableGhosts(_prototypes, session.Name, GetTiers(session));
        if (ghosts.Count == 0)
            return;

        if (ev.Ghost is not { } id)
        {
            _linkAccount.SetPersonalGhost(session.UserId, MaecenasPersonal.DefaultGhost);
            return;
        }

        if (ghosts.Exists(ghost => ghost.ID == id.Id))
            _linkAccount.SetPersonalGhost(session.UserId, id.Id);
    }

    private void Apply(EntityUid ghost, ICommonSession session)
    {
        var selection = _linkAccount.GetPatron(session.UserId)?.PersonalGhost;
        if (MaecenasPersonal.ResolveGhost(_prototypes, session.Name, GetTiers(session), selection) is not { } personal)
        {
            RemCompDeferred<PersonalGhostComponent>(ghost);
            return;
        }

        var comp = EnsureComp<PersonalGhostComponent>(ghost);
        if (comp.Ghost == personal.ID)
            return;

        comp.Ghost = personal.ID;
        Dirty(ghost, comp);
    }

    private List<ProtoId<PatronTierPrototype>> GetTiers(ICommonSession session)
    {
        return _linkAccount.GetPatronTiers(session.UserId)
            .Select(tier => new ProtoId<PatronTierPrototype>(tier.ID))
            .ToList();
    }
}
