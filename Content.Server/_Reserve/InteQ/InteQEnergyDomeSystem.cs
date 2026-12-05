// Адаптировано из ArcaneSS14/arcane fccc709a1ee41d4471f081014218997f8b7c6548.
using Content.Server.Power.EntitySystems;
using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Popups;
using Content.Shared.PowerCell;
using Content.Shared.Timing;
using Content.Shared.Toggleable;
using Content.Shared.Verbs;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.InteQ;

[RegisterComponent, Access(typeof(InteQEnergyDomeSystem))]
public sealed partial class InteQEnergyDomeComponent : Component
{
    [DataField] public EntityUid? Generator;
}

[RegisterComponent, Access(typeof(InteQEnergyDomeSystem))]
public sealed partial class InteQEnergyDomeGeneratorComponent : Component
{
    [DataField] public float DamageEnergyDraw = 8f;
    [DataField] public EntProtoId DomePrototype = "EnergyDomeSmallOrange";
    [DataField] public EntityUid? SpawnedDome;
    [DataField] public EntityUid? DomeParentEntity;
    [DataField] public EntityUid? ToggleActionEntity;
}

public sealed class InteQEnergyDomeSystem : EntitySystem
{
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly BatterySystem _battery = default!;
    [Dependency] private readonly SharedContainerSystem _containers = default!;
    [Dependency] private readonly UseDelaySystem _delay = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly PowerCellSystem _cells = default!;

    private static readonly SoundSpecifier OnSound = new SoundPathSpecifier("/Audio/Machines/anomaly_sync_connect.ogg");
    private static readonly SoundSpecifier OffSound = new SoundPathSpecifier("/Audio/Machines/button.ogg");
    private static readonly SoundSpecifier OutSound = new SoundPathSpecifier("/Audio/_Reserve/InteQ/Machines/Energy/energyshield_down.ogg");
    private static readonly SoundSpecifier ParrySound = new SoundPathSpecifier("/Audio/_Reserve/InteQ/Machines/Energy/energyshield_parry.ogg");

    public override void Initialize()
    {
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, UseInHandEvent>(OnUse);
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, GetItemActionsEvent>(OnActions);
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, ToggleActionEvent>(OnAction);
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, PowerCellChangedEvent>(OnCellChanged);
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, PowerCellSlotEmptyEvent>(OnCellEmpty);
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, EntParentChangedMessage>(OnParentChanged);
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, GetVerbsEvent<ActivationVerb>>(OnVerb);
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, ExaminedEvent>(OnExamine);
        SubscribeLocalEvent<InteQEnergyDomeGeneratorComponent, ComponentRemove>(OnRemove);
        SubscribeLocalEvent<InteQEnergyDomeComponent, DamageChangedEvent>(OnDamage);
    }

    private EntityUid ProtectedEntity(EntityUid uid) =>
        _containers.TryGetOuterContainer(uid, Transform(uid), out var container) ? container.Owner : uid;

    private void OnActivate(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, ActivateInWorldEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        Toggle((uid, comp));
    }

    private void OnUse(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, UseInHandEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        Toggle((uid, comp));
    }

    private void OnActions(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, GetItemActionsEvent args) =>
        args.AddAction(ref comp.ToggleActionEntity, "ActionToggleInteQEnergyDome");

    private void OnAction(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, ToggleActionEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        Toggle((uid, comp));
    }

    private void OnVerb(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, GetVerbsEvent<ActivationVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;
        args.Verbs.Add(new ActivationVerb
        {
            Text = Loc.GetString("inteq-energy-dome-verb-toggle"),
            Act = () => Toggle((uid, comp)),
        });
    }

    private void OnExamine(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, ExaminedEvent args) =>
        args.PushMarkup(Loc.GetString(comp.SpawnedDome != null
            ? "inteq-energy-dome-on-examine-is-on-message"
            : "inteq-energy-dome-on-examine-is-off-message"));

    private void OnCellChanged(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, ref PowerCellChangedEvent args)
    {
        if (args.Ejected)
            Disable((uid, comp), false);
    }

    private void OnCellEmpty(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, ref PowerCellSlotEmptyEvent args) =>
        Disable((uid, comp), true);

    private void OnParentChanged(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, ref EntParentChangedMessage args)
    {
        if (comp.SpawnedDome != null && comp.DomeParentEntity != ProtectedEntity(uid))
            Disable((uid, comp), false);
    }

    private void OnRemove(EntityUid uid, InteQEnergyDomeGeneratorComponent comp, ref ComponentRemove args) =>
        Disable((uid, comp), false);

    private void OnDamage(EntityUid uid, InteQEnergyDomeComponent comp, DamageChangedEvent args)
    {
        if (args.DamageDelta == null || comp.Generator is not { } generator ||
            !TryComp<InteQEnergyDomeGeneratorComponent>(generator, out var gen) || gen.SpawnedDome != uid)
            return;
        var amount = args.DamageDelta.GetTotal().Float() * gen.DamageEnergyDraw;
        if (amount <= 0)
            return;
        _audio.PlayPvs(ParrySound, uid);
        if (!_cells.TryGetBatteryFromSlot(generator, out var cell))
        {
            Disable((generator, gen), true);
            return;
        }
        _battery.UseCharge(cell.Value.AsNullable(), amount);
        if (_battery.GetCharge(cell.Value.AsNullable()) <= 0)
            Disable((generator, gen), true);
    }

    public bool Toggle(Entity<InteQEnergyDomeGeneratorComponent> generator)
    {
        var comp = generator.Comp;
        if (comp.SpawnedDome != null)
        {
            Disable(generator, false);
            return true;
        }
        if (_delay.IsDelayed(generator.Owner))
        {
            _popup.PopupEntity(Loc.GetString("inteq-energy-dome-recharging"), generator);
            return false;
        }
        if (!_cells.TryGetBatteryFromSlot(generator.Owner, out var cell))
        {
            _popup.PopupEntity(Loc.GetString("inteq-energy-dome-no-cell"), generator);
            return false;
        }
        if (_battery.GetCharge(cell.Value.AsNullable()) <= 0)
        {
            _popup.PopupEntity(Loc.GetString("inteq-energy-dome-no-power"), generator);
            return false;
        }
        var parent = ProtectedEntity(generator);
        var dome = Spawn(comp.DomePrototype, Transform(parent).Coordinates);
        _transform.SetParent(dome, parent);
        Comp<InteQEnergyDomeComponent>(dome).Generator = generator;
        comp.SpawnedDome = dome;
        comp.DomeParentEntity = parent;
        _audio.PlayPvs(OnSound, generator);
        return true;
    }

    private void Disable(Entity<InteQEnergyDomeGeneratorComponent> generator, bool depleted)
    {
        var comp = generator.Comp;
        if (comp.SpawnedDome is not { } dome)
            return;
        comp.SpawnedDome = null;
        comp.DomeParentEntity = null;
        QueueDel(dome);
        if (TerminatingOrDeleted(generator.Owner))
            return;
        _audio.PlayPvs(depleted ? OutSound : OffSound, generator);
        if (depleted)
            _delay.TryResetDelay(generator.Owner);
    }
}
