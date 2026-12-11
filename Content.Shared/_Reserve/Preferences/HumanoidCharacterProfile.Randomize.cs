using System.Linq;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Shared.Preferences;

public sealed partial class HumanoidCharacterProfile
{
    /// <summary>
    /// An enum defining randomizable values in character editor.
    /// </summary>
    [Flags]
    public enum RandomizeCfg
    {
        // Profile
        None = 0,
        Name = 1 << 0,
        Species = 1 << 1,
        Age = 1 << 2,
        Sex = 1 << 3,
        Gender = 1 << 4,
        Size = 1 << 5,
        // Appearance
        Eyes = 1 << 6,
        Skin = 1 << 7,
        Hair = 1 << 8,
        FacialHair = 1 << 9,
        Markings = 1 << 10,
    }

    /// <summary>
    /// A randomize config that covers all possible values (including appearance).
    /// </summary>
    public const RandomizeCfg RandomizeConfigAll =
        RandomizeCfg.Name
        | RandomizeCfg.Species
        | RandomizeCfg.Age
        | RandomizeCfg.Sex
        | RandomizeCfg.Gender
        | RandomizeCfg.Size
        | RandomizeCfg.Eyes
        | RandomizeCfg.Skin
        | RandomizeCfg.Hair
        | RandomizeCfg.FacialHair
        | RandomizeCfg.Markings;

    /// <summary>
    /// Picks a random species from roundstart species.
    /// </summary>
    /// <param name="ignoredSpecies">Species to exclude from randomizer.</param>
    public static SpeciesPrototype RandomSpecies(HashSet<string>? ignoredSpecies = null)
    {
        var prototypeManager = IoCManager.Resolve<IPrototypeManager>();
        var random = IoCManager.Resolve<IRobustRandom>();

        var pool = prototypeManager.EnumeratePrototypes<SpeciesPrototype>()
            .Where(x => ignoredSpecies == null ? x.RoundStart : x.RoundStart && !ignoredSpecies.Contains(x.ID))
            .ToArray();
        return random.Pick(pool);
    }

    /// <summary>
    /// Picks a random name using species and gender.
    /// </summary>
    public static string RandomName(SpeciesPrototype species, Gender gender)
    {
        return GetName(species.ID, gender);
    }

    /// <summary>
    /// Picks a random age using species.
    /// </summary>
    public static int RandomAge(SpeciesPrototype species)
    {
        var random = IoCManager.Resolve<IRobustRandom>();
        return random.Next(species.MinAge, species.OldAge);
    }

    /// <summary>
    /// Picks a random sex using species.
    /// </summary>
    public static Sex RandomSex(SpeciesPrototype species)
    {
        var random = IoCManager.Resolve<IRobustRandom>();
        return random.Pick(species.Sexes);
    }

    /// <summary>
    /// Picks a random gender using species sex.
    /// </summary>
    public static Gender RandomGender(Sex sex)
    {
        return sex switch
        {
            Sex.Male => Gender.Male,
            Sex.Female => Gender.Female,
            _ => Gender.Epicene,
        };
    }

    /// <summary>
    /// Picks a random height using species.
    /// </summary>
    public static float RandomHeight(SpeciesPrototype species)
    {
        var random = IoCManager.Resolve<IRobustRandom>();
        return random.NextFloat(species.MinHeight, species.MaxHeight);
    }

    /// <summary>
    /// Picks a random width using species.
    /// </summary>
    public static float RandomWidth(SpeciesPrototype species)
    {
        var random = IoCManager.Resolve<IRobustRandom>();
        return random.NextFloat(species.MinWidth, species.MaxWidth);
    }

    /// <summary>
    /// Generates a randomized character profile with selective randomizing.
    /// </summary>
    /// <param name="randomizeCfg">Which values to randomize.</param>
    /// <param name="baseProfile">Profile to base the new profile on. Values that are not randomized will be taken from this profile.</param>
    /// <returns>A new character profile with selected values randomized.</returns>
    public static HumanoidCharacterProfile Random(RandomizeCfg randomizeCfg, HumanoidCharacterProfile baseProfile)
    {
        var prototypeManager = IoCManager.Resolve<IPrototypeManager>();

        var profile = new HumanoidCharacterProfile(baseProfile);
        if ((randomizeCfg & RandomizeCfg.Species) != 0)
        {
            profile.Species = RandomSpecies().ID;
        }
        else
        {
            profile.Species = SharedHumanoidAppearanceSystem.DefaultSpecies;
            if (prototypeManager.HasIndex<SpeciesPrototype>(baseProfile.Species))
            {
                profile.Species = baseProfile.Species;
            }
        }

        if (prototypeManager.TryIndex<SpeciesPrototype>(profile.Species, out var speciesProto))
        {
            profile.Sex = (randomizeCfg & RandomizeCfg.Sex) != 0 || !speciesProto.Sexes.Contains(baseProfile.Sex)
                ? RandomSex(speciesProto)
                : baseProfile.Sex;
            profile.Gender = (randomizeCfg & RandomizeCfg.Gender) != 0
                ? RandomGender(profile.Sex)
                : baseProfile.Gender;
            profile.Name = (randomizeCfg & RandomizeCfg.Name) != 0
                ? RandomName(speciesProto, profile.Gender)
                : baseProfile.Name;
            profile.Age = (randomizeCfg & RandomizeCfg.Age) != 0
                ? RandomAge(speciesProto)
                : Math.Clamp(baseProfile.Age, speciesProto.MinAge, speciesProto.MaxAge);
            profile.Height = (randomizeCfg & RandomizeCfg.Size) != 0
                ? RandomHeight(speciesProto)
                : Math.Clamp(baseProfile.Height, speciesProto.MinHeight, speciesProto.MaxHeight);
            profile.Width = (randomizeCfg & RandomizeCfg.Size) != 0
                ? RandomWidth(speciesProto)
                : Math.Clamp(baseProfile.Width, speciesProto.MinWidth, speciesProto.MaxWidth);
        }
        else
        {
            profile.Sex = (randomizeCfg & RandomizeCfg.Sex) != 0 ? Sex.Unsexed : baseProfile.Sex;
            profile.Gender = (randomizeCfg & RandomizeCfg.Gender) != 0 ? RandomGender(profile.Sex) : baseProfile.Gender;
            profile.Name = (randomizeCfg & RandomizeCfg.Name) != 0 ? GetName(profile.Species, profile.Gender) : baseProfile.Name;
            profile.Age = (randomizeCfg & RandomizeCfg.Age) != 0 ? 18 : baseProfile.Age;
            profile.Height = (randomizeCfg & RandomizeCfg.Size) != 0 ? 1f : baseProfile.Height;
            profile.Width = (randomizeCfg & RandomizeCfg.Size) != 0 ? 1f : baseProfile.Width;
        }

        profile.Appearance = HumanoidCharacterAppearance.Random(profile.Species, profile.Sex, randomizeCfg, baseProfile.Appearance);

        return profile;
    }
}
