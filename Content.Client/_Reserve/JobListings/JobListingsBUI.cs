// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.JobListings;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Reserve.JobListings;

[UsedImplicitly]
public sealed partial class JobListingsBUI : BoundUserInterface
{
    [ViewVariables]
    private JobListingsMenu? _menu;

    public JobListingsBUI(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        var jobs = EntMan.System<JobListingsSystem>();
        if (jobs.GetJobBoard(owner) is not { } jobBoard)
            return;

        _menu = this.CreateWindow<JobListingsMenu>();
        _menu.OnAccepted += job => SendPredictedMessage(new JobListingsAcceptJobMessage(job));
        _menu.OnClaimed += job => SendPredictedMessage(new JobListingsClaimJobMessage(job));
        _menu.OnCancelled += job => SendPredictedMessage(new JobListingsCancelJobMessage(job));
        _menu.OnRefresh += () => SendPredictedMessage(new JobListingsRefreshMessage());
        _menu.Setup(jobs, jobBoard);
    }

    protected override void Open()
    {
        base.Open();
        _menu?.OpenCenteredLeft();
    }
}
