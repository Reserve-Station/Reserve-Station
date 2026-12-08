# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Battle Royale

# Game Mode

battle-royale-title = Battle Royale
battle-royale-kill-or-be-killed = Kill or be killed, there is no other choice.
battle-royale-description = Fight to be the last one standing! The shrinking zone will force you into combat.
battle-royale-winner = The winner is [color=lime]{ $player }![/color]
battle-royale-scoreboard-header = [bold]Kill leaderboard[/bold]
battle-royale-zone-shrinking = The combat zone is shrinking! Find a safe spot within { $time } seconds.
battle-royale-zone-closing = The combat zone is closing in fast! Move to the center now!
battle-royale-winner-announcement = { $player } is the last one standing! The round will end soon.
battle-royale-single-player = { $player } is the only participant. Automatic victory!
roles-battle-royale-name = Battle Royale fighter
roles-battle-royale-objective = Kill everyone you meet.
role-information-battle-royale-rules = It's [color=red][bold]every fighter for themselves[/bold][/color]: teaming up with others is not allowed.
battleroyale-briefing =
    You are a Battle Royale fighter. Survive at any cost, kill everyone!
ent-BattleRoyale = Battle Royale
    .desc = { ent-BaseGameRule.desc }

# Roles

ent-BattleRoyaleFighter = Battle Royale fighter role
    .desc = { ent-BaseMindRole.desc }
ent-SpawnPointMarkerBattleRoyale = Battle Royale spawn
    .desc = { ent-MarkerBase.desc }
    .suffix = Battle Royale

# Gear

ent-ClothingBackpackDuffelSyndicateBattleRoyalBundle = syndicate royal survival bundle
    .desc = Contains everything you need to survive here.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalPinpointer = safepointer
    .desc = A portable device that directs you toward salvation or death.
    .suffix = DO NOT MAP, Battle Royale

# Loot

ent-RoyalCrateSupplyDrop = supply drop
    .desc = Airdropped crate containing valuable battle equipment.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalCrateSupplyDropSpawner = supply drop spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalArmorTableSpawner = armor spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalHelmetTableSpawner = helmet spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalMedicalTableSpawner = medicine spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalPistolTableSpawner = pistol spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalPistolAmmoTableSpawner = pistol ammo spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalShotgunTableSpawner = shotgun spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalShotgunAmmoTableSpawner = shotgun ammo spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalCarbineTableSpawner = rifle spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalCarbineAmmoTableSpawner = rifle ammo spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalHeavyTableSpawner = heavy weapon spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalGrenadeTableSpawner = grenade spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalMeleeTableSpawner = melee weapon spawner
    .desc = For Battle Royale.
    .suffix = DO NOT MAP, Battle Royale

# Medicine

reagent-name-royal-omniheal = omniheal
reagent-desc-royal-omniheal = A golden medical marvel that rapidly repairs every kind of cellular damage. Considered the pinnacle of medical science, it can heal even the most severe injuries.
omniheal-effect-rejuvenating = Your wounds are healing rapidly.
reagent-name-royal-hyperphase = hyperphase
reagent-desc-royal-hyperphase = A bright red reagent that greatly boosts physical abilities, temporarily purging toxins and neutralizing negative effects. An overdose causes catastrophic systemic shock.
hyperphase-effect-rejuvenating = A wave of energy surges through your body!
hyperphase-overdose-effect-burning = Your veins feel like they are on fire!
hyperphase-overdose-effect-shocking = Electric jolts pulse through your muscles!
hyperphase-overdose-effect-too-much-power = Your body can't handle this much power!
ent-RoyalOmnihealT1Medipen = basic omniheal injector
    .desc = A standard medical auto-injector containing 5 units of omniheal. Effective for treating minor injuries and stabilizing patients.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalOmnihealT2Medipen = enhanced omniheal injector
    .desc = An improved medical auto-injector containing 10 units of omniheal. Effectively treats moderate injuries and provides rapid tissue regeneration.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalOmnihealT3Medipen = advanced omniheal injector
    .desc = An advanced medical auto-injector containing 15 units of omniheal. Designed for treating severe injuries and critical conditions.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalOmnihealT4Medipen = experimental omniheal injector
    .desc = A military-grade auto-injector containing 30 units of omniheal. For extreme emergencies only. Can revitalize even the most gravely injured patients.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalHyperphaseT1Medipen = basic hyperphase injector
    .desc = A standard auto-injector containing 5 units of hyperphase. Provides a short boost to physical capabilities and clears minor status effects.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalHyperphaseT2Medipen = enhanced hyperphase injector
    .desc = An improved auto-injector containing 10 units of hyperphase. Significantly enhances combat performance and neutralizes most debilitating effects.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalHyperphaseT3Medipen = advanced hyperphase injector
    .desc = An advanced auto-injector containing 15 units of hyperphase. Reserved for elite operatives. Provides exceptional performance enhancement and system purging.
    .suffix = DO NOT MAP, Battle Royale
ent-RoyalHyperphaseT4Medipen = experimental hyperphase injector
    .desc = An experimental auto-injector containing 20 units of hyperphase. WARNING: approaches a lethal dosage. Provides maximum performance at extreme risk.
    .suffix = DO NOT MAP, Battle Royale
