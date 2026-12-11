# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Security SWAT

# Clothing

ent-ClothingHeadHelmetSecuritySwat = security SWAT helmet
    .desc = A dark helmet with a chin strap, issued to seasoned officers of the security SWAT team. Protects just as well as the standard one, but looks much more serious.
    .suffix = Security, SWAT
ent-ClothingMaskBalaclavaSecuritySwat = balaclava
    .desc = A black knitted mask with a slit for the eyes. Hides the face from suspects, and from their complaints. Has a built-in breathing filter that connects to internals.
    .suffix = Security, SWAT
ent-ClothingOuterArmorSecuritySwat = security SWAT vest
    .desc = A black armored vest with pouches and a large NT marking on the back. Provides the same protection as the standard security vest.
    .suffix = Security, SWAT
ent-ClothingUniformJumpsuitSecuritySwat = security SWAT jumpsuit
    .desc = A practical grey jumpsuit worn by the security SWAT team.
    .suffix = Security, SWAT
ent-ClothingHandsGlovesSecuritySwat = security SWAT gloves
    .desc = Dark tactical gloves with a firm grip. They do not protect from electric shocks.
    .suffix = Security, SWAT
ent-ClothingBeltWebbingSecuritySwat = security SWAT chest rig
    .desc = A military-pattern chest rig. Holds the same security gear as the standard carrier, just in a sterner look.
    .suffix = Security, SWAT, A
ent-ClothingBeltWebbingSecuritySwatFilled = { ent-ClothingBeltWebbingSecuritySwat }
    .desc = { ent-ClothingBeltWebbingSecuritySwat.desc }
    .suffix = Security, SWAT, A, Filled
ent-ClothingBeltWebbingSecuritySwatPlain = { ent-ClothingBeltWebbingSecuritySwat }
    .desc = { ent-ClothingBeltWebbingSecuritySwat.desc }
    .suffix = Security, SWAT, B
ent-ClothingBeltWebbingSecuritySwatPlainFilled = { ent-ClothingBeltWebbingSecuritySwat }
    .desc = { ent-ClothingBeltWebbingSecuritySwat.desc }
    .suffix = Security, SWAT, B, Filled
ent-ClothingBackpackSecuritySwat = security SWAT backpack
    .desc = A security backpack in grey. Holds just as much.
    .suffix = Security, SWAT

# Loadouts

loadout-group-security-officer-mask = Security mask

# Crafting

construction-graph-tag-breath-mask = breath mask

# Uplink

uplink-balaclava-name = Balaclava
uplink-balaclava-desc = A black knitted mask that hides your face and works with internals. Security may take an interest in why you have it.

# Debug ghost roles

ent-RandomHumanoidSpawnerSecuritySwatOperative = security SWAT operative
    .desc = Spawns a random humanoid security SWAT operative with an MP5.
    .suffix = DEBUG, Ghost Role, Armed, MP5
ent-RandomHumanoidSpawnerSecuritySwatRifleman = security SWAT rifleman
    .desc = Spawns a random humanoid security SWAT rifleman with a Lecter.
    .suffix = DEBUG, Ghost Role, Armed, Lecter
ent-RandomHumanoidSpawnerSecuritySwatBreacher = security SWAT breacher
    .desc = Spawns a random humanoid security SWAT breacher with an Enforcer and a riot shield.
    .suffix = DEBUG, Ghost Role, Armed, Enforcer, Shield

ghost-role-information-security-swat-operative-name = Security SWAT Operative
ghost-role-information-security-swat-operative-description = Assist station security in the most dangerous operations.
ghost-role-information-security-swat-rifleman-name = Security SWAT Rifleman
ghost-role-information-security-swat-rifleman-description = Cover your team with rifle fire and assist station security.
ghost-role-information-security-swat-breacher-name = Security SWAT Breacher
ghost-role-information-security-swat-breacher-description = Go in first, hold the shield, and assist station security.
