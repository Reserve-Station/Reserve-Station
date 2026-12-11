// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.JobListings;
using Content.Shared._Reserve.Traitor;
using Content.Shared.Mind;
using Content.Shared.Objectives.Components;
using Content.Shared.Objectives.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Reserve.JobListings;

/// <inheritdoc />
public sealed partial class ServerJobListingsSystem : JobListingsSystem
{
    [Dependency] private IRobustRandom _random = default!;

    /// <summary>
    /// Assign the store owner a random side job.
    /// </summary>
    public bool AssignSideJob(Entity<JobListingsComponent> jobBoard, int effectiveLevel)
    {
        if (jobBoard.Comp.Mind is not { } mind)
            return false;

        if (!MindQuery.TryComp(mind, out var mindComp))
            return false;

        var ev = new GenerateSideJobsEvent(effectiveLevel, (mind, mindComp), new(), new());
        RaiseLocalEvent(jobBoard, ref ev);
        if (ev.PrioritySideJobs.Count == 0 && ev.SideJobs.Count == 0)
            return false;

        var sideJob = _random.PickAndTake(ev.PrioritySideJobs.Count >= 1 ? ev.PrioritySideJobs : ev.SideJobs);
        Container.Insert(sideJob, jobBoard.Comp.AvailableSideJobs);

        foreach (var otherSideJob in ev.PrioritySideJobs)
        {
            Del(otherSideJob);
        }
        foreach (var otherSideJob in ev.SideJobs)
        {
            Del(otherSideJob);
        }

        return true;
    }

    /// <summary>
    /// Raise all the necessary events to initialise the side job.
    /// </summary>
    /// <returns>Returns false if initialisation failed and the side job was deleted.</returns>
    public bool InitializeSideJob(EntityUid sideJob, Entity<MindComponent> mind, int effectiveLevel)
    {
        if (!ObjectiveQuery.TryComp(sideJob, out var objectiveComp))
        {
            Del(sideJob);
            return false;
        }

        var ev1 = new ObjectiveAssignedEvent(mind, mind.Comp);
        RaiseLocalEvent(sideJob, ref ev1);
        if (ev1.Cancelled)
        {
            Del(sideJob);
            return false;
        }

        var ev3 = new SideJobCreatedEvent(effectiveLevel);
        RaiseLocalEvent(sideJob, ref ev3);

        if (ev3.Cancelled || !SideJobQuery.TryComp(sideJob, out var sideJobComp) || sideJobComp.Reward is null)
        {
            Del(sideJob);
            return false;
        }

        var ev2 = new ObjectiveAfterAssignEvent(mind, mind.Comp, objectiveComp, MetaData(sideJob));
        RaiseLocalEvent(sideJob, ref ev2);

        return true;
    }

    /// <summary>
    /// Assign the traitor side jobs until their available slots are filled.
    /// </summary>
    public bool FillSideJobs(Entity<JobListingsComponent> jobBoard)
    {
        var effectiveLevel = GetReputationLevel(jobBoard);
        var jobsAssignedOfCurrentLevel = 0;

        while (CountSideJobs(jobBoard) < jobBoard.Comp.MaximumSideJobs)
        {
            if (!AssignSideJob(jobBoard, effectiveLevel))
            {
                if (effectiveLevel > 0)
                {
                    jobsAssignedOfCurrentLevel = 0;
                    effectiveLevel -= 1;
                    continue;
                }

                return false;
            }

            jobsAssignedOfCurrentLevel += 1;
            if (jobsAssignedOfCurrentLevel >= jobBoard.Comp.SideJobsPerLevel && effectiveLevel > 0)
            {
                jobsAssignedOfCurrentLevel = 0;
                effectiveLevel -= 1;
            }
        }

        return true;
    }

    public override void Refresh(Entity<JobListingsComponent> jobBoard)
    {
        base.Refresh(jobBoard);
        Container.CleanContainer(jobBoard.Comp.AvailableSideJobs);
        FillSideJobs(jobBoard);
    }

    /// <summary>
    /// Update the CachedProgress field on a sidejob.
    /// </summary>
    private void UpdateSideJob(Entity<JobListingsComponent> jobBoard, Entity<SideJobComponent> sideJob)
    {
        if (jobBoard.Comp.Mind is null)
            return;
        var mind = jobBoard.Comp.Mind;
        if (!MindQuery.TryComp(mind, out var mindComp))
            return;
        var progress = Objectives.GetProgress(sideJob.Owner, (mind.Value, mindComp));
        if (progress is null)
            return;
        sideJob.Comp.CachedProgress = progress.Value;
        DirtyField(sideJob.Owner, sideJob.Comp, nameof(SideJobComponent.CachedProgress));
    }

    protected override void UpdateAllSideJobs(Entity<JobListingsComponent> jobBoard)
    {
        foreach (var sideJob in jobBoard.Comp.AvailableSideJobs.ContainedEntities)
        {
            if (!SideJobQuery.TryComp(sideJob, out var sideJobComp))
                continue;
            UpdateSideJob(jobBoard, (sideJob, sideJobComp));
        }

        foreach (var sideJob in jobBoard.Comp.AcceptedSideJobs.ContainedEntities)
        {
            if (!SideJobQuery.TryComp(sideJob, out var sideJobComp))
                continue;
            UpdateSideJob(jobBoard, (sideJob, sideJobComp));
        }
    }

    /// <summary>
    /// Create a job board for a mind.
    /// The mind needs the <see cref="UplinkOwnerComponent"/> so this method knows what entities to make into remotes.
    /// </summary>
    public void CreateJobBoard(Entity<MindComponent> mind, EntProtoId<JobListingsComponent> jobBoardProto)
    {
        var jobBoard = Spawn(jobBoardProto);
        PVSOverrideEntity(mind, jobBoard);
        var jobBoardComp = JobListingsQuery.Comp(jobBoard);

        jobBoardComp.Mind = mind.Owner;
        DirtyField(jobBoard, jobBoardComp, nameof(JobListingsComponent.Mind));
        AddComp(mind, new JobListingsOwnerComponent { JobListings = jobBoard });

        FillSideJobs((jobBoard, jobBoardComp));
        SetRefreshTime((jobBoard, jobBoardComp));

        if (!UplinkQuery.TryComp(mind, out var uplinkComp))
            return;

        foreach (var remote in uplinkComp.Remotes)
        {
            LinkRemote((jobBoard, jobBoardComp), remote);
            var ev = new JobBoardCreatedEvent();
            RaiseLocalEvent(remote, ref ev);
        }
    }

    [SubscribeLocalEvent]
    private void OnUplinkCreated(ref UplinkCreatedEvent args)
    {
        if (Mind.GetMind(args.User) is not { } mind)
            return;

        var ownerComp = EnsureComp<UplinkOwnerComponent>(mind);
        if (!ownerComp.Remotes.Contains(args.Host))
        {
            ownerComp.Remotes.Add(args.Host);
            Dirty(mind, ownerComp);
        }

        if (OwnerQuery.TryComp(mind, out var jobOwnerComp) &&
            JobListingsQuery.TryComp(jobOwnerComp.JobListings, out var jobBoardComp) &&
            !HasComp<RemoteJobListingsComponent>(args.Host))
        {
            LinkRemote((jobOwnerComp.JobListings, jobBoardComp), args.Host);
        }
    }

    [SubscribeLocalEvent]
    private void OnUplinkRelinked(ref UplinkRelinkedEvent args)
    {
        if (HasComp<RemoteJobListingsComponent>(args.Host))
            return;

        var uplinkComp = EnsureComp<UplinkOwnerComponent>(args.Mind);
        if (!uplinkComp.Remotes.Contains(args.Host))
        {
            uplinkComp.Remotes.Add(args.Host);
            Dirty(args.Mind, uplinkComp);
        }

        if (!OwnerQuery.TryComp(args.Mind, out var ownerComp))
            return;
        if (!JobListingsQuery.TryComp(ownerComp.JobListings, out var jobBoardComp))
            return;

        LinkRemote((ownerComp.JobListings, jobBoardComp), args.Host);
    }

    [SubscribeLocalEvent]
    private void OnCreateJobBoard(Entity<MindComponent> mind, ref CreateJobBoardEvent args)
    {
        CreateJobBoard(mind, args.JobBoardProto);
    }
}
