// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common._Reserve.CorticalBorer;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Steps;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared._Shitmed.Surgery;

namespace Content.Shared._Shitmed.Medical.Surgery;

public abstract partial class SharedSurgerySystem
{
    private void OnCorticalBorerValid(Entity<SurgeryCorticalBorerConditionComponent> ent, ref SurgeryValidEvent args)
    {
        var ev = new CheckCorticalBorerEvent();
        RaiseLocalEvent(args.Body, ref ev);
        if (!ev.Found || !HasComp<IncisionOpenComponent>(args.Part))
            args.Cancelled = true;
    }

    private void OnCorticalBorerRemovalStep(Entity<SurgeryStepRemoveCorticalBorerComponent> ent, ref SurgeryStepEvent args)
    {
        var ev = new EjectCorticalBorerEvent();
        RaiseLocalEvent(args.Body, ref ev);
    }

    private void OnCorticalBorerRemovalCheck(Entity<SurgeryStepRemoveCorticalBorerComponent> ent, ref SurgeryStepCompleteCheckEvent args)
    {
        var ev = new CheckCorticalBorerEvent();
        RaiseLocalEvent(args.Body, ref ev);
        if (ev.Found)
            args.Cancelled = true;
    }
}
