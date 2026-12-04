
using Content.Server._EinsteinEngines.Language;
using Content.Shared._EinsteinEngines.Language;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.InteQ;

public sealed class InteQLanguageSystem : EntitySystem
{
    private static readonly ProtoId<LanguagePrototype> OldFastCodes = "OldFastCodes";

    [Dependency] private readonly LanguageSystem _language = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<InteQLanguageComponent, MapInitEvent>(OnMapInit);
    }

    private void OnMapInit(EntityUid uid, InteQLanguageComponent component, MapInitEvent args)
    {
        _language.AddLanguage(uid, OldFastCodes);
    }
}
