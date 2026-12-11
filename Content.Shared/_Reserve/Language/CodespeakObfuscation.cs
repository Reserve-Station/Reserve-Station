// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text;
using Content.Shared._EinsteinEngines.Language;
using Content.Shared._EinsteinEngines.Language.Systems;
using Robust.Shared.Random;

namespace Content.Shared._Reserve.Language;

/// <summary>
/// Codespeak language's unique obfuscation method.
/// </summary>
public sealed partial class CodespeakObfuscation : ObfuscationMethod
{
    internal override void Obfuscate(StringBuilder builder, string message, SharedLanguageSystem context)
    {
        var rand = new RobustRandom();
        rand.SetSeed(message.GetHashCode());

        var entMan = IoCManager.Resolve<IEntityManager>();
        var codespeak = entMan.System<CodespeakSystem>();
        var target = message.Length;
        var people = codespeak.GetAllPeople();
        while (builder.Length < target)
        {
            codespeak.GenerateCodePhrase(builder, rand, people);
        }
    }
}
