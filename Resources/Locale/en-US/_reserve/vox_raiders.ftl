# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Vox Raiders

# Game Mode

voxraiders-title = Vox Raiders
voxraiders-description = A squad of vox is heading for the station, intent on stealing its valuables.
roles-antag-vox-raiders-commander-name = Vox raider commander
roles-antag-vox-raiders-commander-objective = Lead your squad in stealing the targets.
roles-antag-vox-raiders-operative-name = Vox raider
roles-antag-vox-raiders-operative-objective = Steal all of the target items.
vox-raiders-success = The vox raiders [color=green]succeeded[/color] at their objectives.
vox-raiders-fail = The vox raiders [color=red]failed[/color] their objectives.
vox-raiders-objectives = Objectives:
vox-raiders-map-name = Vox hideout
ent-VoxRaiders = Vox Raiders
    .desc = { ent-BaseGameRule.desc }

# Roles

ent-MindRoleVoxRaiders = Vox Raider Role
    .desc = { ent-BaseMindRoleAntag.desc }
ent-MindRoleVoxRaidersCommander = Vox Raiders Commander Role
    .desc = { ent-MindRoleVoxRaiders.desc }
ent-SpawnPointVoxRaidersCommander = { ent-BaseAntagSpawner }
    .desc = { ent-BaseAntagSpawner.desc }
    .suffix = Vox Raiders, Commander
ent-SpawnPointVoxRaidersOperative = { ent-BaseAntagSpawner }
    .desc = { ent-BaseAntagSpawner.desc }
    .suffix = Vox Raiders, Operative

# Objectives

ent-BaseVoxRaidersObjective = { ent-BaseObjective }
    .desc = { ent-BaseObjective.desc }
ent-VoxRaidersSurviveObjective = Survive.
    .desc = All of you must survive. Leave no one behind.
ent-CaptainGunExtractObjective = { ent-BaseVoxRaidersObjective }
    .desc = { ent-BaseVoxRaidersObjective.desc }
ent-HandTeleporterExtractObjective = { ent-BaseVoxRaidersObjective }
    .desc = { ent-BaseVoxRaidersObjective.desc }

# Radio

chat-radio-vox-raiders = Raider
ent-EncryptionKeyVoxRaiders = raider encryption key
    .desc = An encryption key used by raiders.
    .suffix = Vox Raiders
ent-ClothingHeadsetAltVoxRaiders = raider over-ear headset
    .desc = { ent-ClothingHeadsetAlt.desc }
    .suffix = Vox Raiders

# Clothing

ent-ClothingMaskGasVoxRaiders = raider mask
    .desc = A comfortable black mask... for vox beaks.
    .suffix = Vox Raiders
ent-ClothingOuterHardsuitVoxRaidersCombat = combat raider hardsuit
    .desc = Strange blue clothing.
    .suffix = Vox Raiders
ent-ClothingOuterHardsuitVoxRaidersEngineer = engineer raider hardsuit
    .desc = Strange orange clothing.
    .suffix = Vox Raiders
ent-ClothingOuterHardsuitVoxRaidersMedical = medical raider hardsuit
    .desc = Strange green clothing.
    .suffix = Vox Raiders
ent-ClothingOuterHardsuitVoxRaidersStealth = stealth raider hardsuit
    .desc = Strange gray clothing.
    .suffix = Vox Raiders
ent-ClothingHeadHelmetHardsuitVoxRaidersCombat = combat raider helmet
    .desc = Strange blue clothing.
    .suffix = Vox Raiders
ent-ClothingHeadHelmetHardsuitVoxRaidersEngineer = engineer raider helmet
    .desc = Strange orange clothing.
    .suffix = Vox Raiders
ent-ClothingHeadHelmetHardsuitVoxRaidersMedical = medical raider helmet
    .desc = Strange green clothing.
    .suffix = Vox Raiders
ent-ClothingHeadHelmetHardsuitVoxRaidersStealth = stealth raider helmet
    .desc = Strange gray clothing.
    .suffix = Vox Raiders
ent-ActionToggleStealthHardsuit = Stealth hardsuit
    .desc = Toggles your stealth hardsuit. Keep an eye on its charge.
    .suffix = Vox Raiders

# Weapons

ent-WeaponSpike = spike
    .desc = A light vox raider rifle. Silent and effective.
    .suffix = Weapon, Rifle, Vox Raiders
ent-BulletSpike = spike
    .desc = { ent-BaseBullet.desc }
ent-EnergySpike = energy spike
    .desc = A strange thing.
    .suffix = Weapon, Melee, Vox Raiders

# Devices

ent-VoxRaidersPinpointer = raider pinpointer
    .desc = { ent-PinpointerBase.desc }
    .suffix = Vox Raiders
verb-categories-pinpointer-target = Set target

# Shuttle

ent-WallShuttleVox = shuttle wall
    .desc = { ent-BaseWall.desc }
    .suffix = Vox Raiders, Exterior
ent-WallShuttleVoxInterior = shuttle wall
    .desc = { ent-BaseWall.desc }
    .suffix = Vox Raiders, Interior
ent-WallShuttleVoxDiagonal = shuttle wall
    .desc = Keeps the air in and the greytide out.
    .suffix = Vox Raiders, Diagonal
