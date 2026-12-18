# SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
#
# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Syndicate mobs

ent-MobNukieMouse = nuclear operative mouse
    .desc = A Nuclear Operative... MOUSE?!
    .suffix = Syndicate, AI, Ghost role
ent-MobNukieSpider = nuclear operative tarantula
    .desc = A spider? A NUKIE SPIDER?!
    .suffix = Syndicate, Evil, AI, Ghost role
ent-MobNukieCarp = nuclear operative carp
    .desc = A blood-red carp trained in carp-to-carp combat.
    .suffix = Syndicate, Evil, AI, Ghost role
ent-MobNukieBehonker = nuclear operative behonker
    .desc = Gorlex thought it would be funny to have a behonker. It was.
    .suffix = Syndicate, Evil, AI, Ghost role
ent-MobNukieMouseHostile = nuclear operative mouse
    .desc = A Nuclear Operative... MOUSE?!
    .suffix = Syndicate, Evil, AI
ent-MobNukieSpiderHostile = nuclear operative tarantula
    .desc = A spider? A NUKIE SPIDER?!
    .suffix = Syndicate, Evil, AI
ent-MobNukieCarpHostile = nuclear operative carp
    .desc = A blood-red carp trained in carp-to-carp combat.
    .suffix = Syndicate, Evil, AI
ent-MobNukieBehonkerHostile = nuclear operative behonker
    .desc = Gorlex thought it would be funny to have a behonker. It was.
    .suffix = Syndicate, Evil, AI

ent-NukeBotGhostRole = syndicate gunbot
    .desc = An older model of the syndicate assault borg, specialized for close quarter combat.
    .suffix = Syndicate, Evil, AI, Ghost role

ent-MobSyndicateFootsoldierGhostRole = { ent-MobSyndicateFootsoldier }
    .desc = { ent-MobSyndicateFootsoldier.desc }
    .suffix = Syndicate, Ghost role

ghost-role-information-syndicate-mob-rules = You are a [color={ role-type-team-antagonist-color }][bold]{ role-type-team-antagonist-name }[/bold][/color] on the Syndicate's side. Help its agents and fight the crew.
ghost-role-information-nukie-spider-rules = { ghost-role-information-nukeop-rules }
ghost-role-information-nukie-behonker-description = Gorlex thought it would be funny to have a behonker. Prove them right.
ghost-role-information-nukebot-name = Syndicate gunbot
ghost-role-information-nukebot-description = An old Syndicate combat robot. Guard whatever the Syndicate left behind.
ghost-role-information-syndicate-footsoldier-name = Syndicate footsoldier
ghost-role-information-syndicate-footsoldier-description = A rank-and-file Syndicate soldier. Hold your post and deal with intruders.

## Spawners

ent-SpawnMobNukieMouse = nuclear operative mouse spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieMouseHostile.suffix }
ent-SpawnMobNukieMouseGhostRole = { ent-SpawnMobNukieMouse }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieMouse.suffix }
ent-SpawnMobNukieSpider = nuclear operative tarantula spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieSpiderHostile.suffix }
ent-SpawnMobNukieSpiderGhostRole = { ent-SpawnMobNukieSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieSpider.suffix }
ent-SpawnMobNukieCarp = nuclear operative carp spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieCarpHostile.suffix }
ent-SpawnMobNukieCarpGhostRole = { ent-SpawnMobNukieCarp }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieCarp.suffix }
ent-SpawnMobNukieBehonker = nuclear operative behonker spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieBehonkerHostile.suffix }
ent-SpawnMobNukieBehonkerGhostRole = { ent-SpawnMobNukieBehonker }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieBehonker.suffix }
ent-SpawnNukeBotGhostRole = { ent-NukeBotGhostRole } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-NukeBotGhostRole.suffix }
ent-SpawnMobSyndicateFootsoldierGhostRole = { ent-MobSyndicateFootsoldierGhostRole } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSyndicateFootsoldierGhostRole.suffix }
