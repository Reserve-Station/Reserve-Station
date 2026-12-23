# SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
#
# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Syndicate mobs

ent-MobNukieMouseHostile = { ent-MobNukieMouse }
    .desc = { ent-MobNukieMouse.desc }
    .suffix = Синдикат, Злой, AI
ent-MobNukieSpiderHostile = { ent-MobNukieSpider }
    .desc = { ent-MobNukieSpider.desc }
    .suffix = Синдикат, Злой, AI
ent-MobNukieCarpHostile = { ent-MobNukieCarp }
    .desc = { ent-MobNukieCarp.desc }
    .suffix = Синдикат, Злой, AI
ent-MobNukieBehonkerHostile = { ent-MobNukieBehonker }
    .desc = { ent-MobNukieBehonker.desc }
    .suffix = Синдикат, Злой, AI

ent-NukeBotGhostRole = { ent-NukeBot }
    .desc = { ent-NukeBot.desc }
    .suffix = Синдикат, Злой, AI, Роль призрака

ent-MobSyndicateFootsoldierGhostRole = { ent-MobSyndicateFootsoldier }
    .desc = { ent-MobSyndicateFootsoldier.desc }
    .suffix = Синдикат, Роль призрака

ghost-role-information-syndicate-mob-rules = Вы [color={ role-type-team-antagonist-color }][bold]{ role-type-team-antagonist-name }[/bold][/color] на стороне Синдиката. Помогайте его агентам и сражайтесь с экипажем.
ghost-role-information-nukie-spider-rules = { ghost-role-information-nukeop-rules }
ghost-role-information-nukie-behonker-description = В Горлексе подумали, что будет забавно иметь бехонкера. Докажите их правоту.
ghost-role-information-nukebot-name = Пушкобот Синдиката
ghost-role-information-nukebot-description = Старый боевой робот Синдиката. Охраняйте то, что Синдикат оставил после себя.
ghost-role-information-syndicate-footsoldier-name = Пехотинец Синдиката
ghost-role-information-syndicate-footsoldier-description = Рядовой солдат Синдиката. Удерживайте свой пост и разберитесь с незваными гостями.

## Спавнеры

ent-SpawnMobNukieMouse = спавнер - { ent-MobNukieMouseHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieMouseHostile.suffix }
ent-SpawnMobNukieMouseGhostRole = спавнер - { ent-MobNukieMouse }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieMouse.suffix }
ent-SpawnMobNukieSpider = спавнер - { ent-MobNukieSpiderHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieSpiderHostile.suffix }
ent-SpawnMobNukieSpiderGhostRole = спавнер - { ent-MobNukieSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieSpider.suffix }
ent-SpawnMobNukieCarp = спавнер - { ent-MobNukieCarpHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieCarpHostile.suffix }
ent-SpawnMobNukieCarpGhostRole = спавнер - { ent-MobNukieCarp }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieCarp.suffix }
ent-SpawnMobNukieBehonker = спавнер - { ent-MobNukieBehonkerHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieBehonkerHostile.suffix }
ent-SpawnMobNukieBehonkerGhostRole = спавнер - { ent-MobNukieBehonker }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobNukieBehonker.suffix }
ent-SpawnNukeBotGhostRole = спавнер - { ent-NukeBotGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-NukeBotGhostRole.suffix }
ent-SpawnMobSyndicateFootsoldierGhostRole = спавнер - { ent-MobSyndicateFootsoldierGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSyndicateFootsoldierGhostRole.suffix }
