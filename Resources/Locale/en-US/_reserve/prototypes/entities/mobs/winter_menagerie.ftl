# SPDX-FileCopyrightText: Made by Ceterai on GitHub.
#
# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Winter Menagerie

ent-MobGingerbreadElf = gingerbread elf
    .desc = A small gingerbread helper, dressed for the cold and carrying a present.
    .suffix = Christmas, Winter, Winter Menagerie, Admeme
ent-MobGingerbreadElfHostile = { ent-MobGingerbreadElf }
    .desc = { ent-MobGingerbreadElf.desc }
    .suffix = { ent-MobGingerbreadElf.suffix }, Hostile, AI
ent-MobGingerbreadBaker = gingerbread baker
    .desc = A gingerbread man with a rolling pin. Don't ask what the dough is made of.
    .suffix = Christmas, Winter, Winter Menagerie, Admeme
ent-MobGingerbreadBakerHostile = { ent-MobGingerbreadBaker }
    .desc = { ent-MobGingerbreadBaker.desc }
    .suffix = { ent-MobGingerbreadBaker.suffix }, Hostile, AI

ent-MobKrampus = Krampus
    .desc = A huge, dark goat-like beast. It brings coal to those who misbehaved.
    .suffix = Christmas, Winter, Winter Menagerie, Admeme, Hostile

ent-MobChristmasNinja = Christmas ninja
    .desc = Silent as falling snow. Leaves nothing behind but footprints and festive throwing stars.
    .suffix = Christmas, Winter, Winter Menagerie, Admeme
ent-MobChristmasNinjaHostile = { ent-MobChristmasNinja }
    .desc = { ent-MobChristmasNinja.desc }
    .suffix = { ent-MobChristmasNinja.suffix }, Hostile, AI

ent-MobPresentMimic = present
    .desc = { ent-PresentBase.desc }
    .suffix = Christmas, Winter, Winter Menagerie, Mimic, Hostile, AI

ent-MobDecoratedFirTreeMimic = { ent-DecoratedFirTree }
    .desc = { ent-DecoratedFirTree.desc }
    .suffix = Christmas, Winter, Winter Menagerie, Mimic, Hostile, AI

ent-MobFlyingPresentBase = flying present
    .desc = A present that refuses to wait under the tree.
    .suffix = Christmas, Winter, Winter Menagerie, Admeme
ent-MobFlyingPresent = { ent-MobFlyingPresentBase }
    .desc = { ent-MobFlyingPresentBase.desc }
    .suffix = { ent-MobFlyingPresentBase.suffix }
ent-MobFlyingPresentHostile = { ent-MobFlyingPresentBase }
    .desc = { ent-MobFlyingPresentBase.desc }
    .suffix = { ent-MobFlyingPresentBase.suffix }, Hostile, AI
ent-MobFlyingThrowingStarBase = flying throwing star
    .desc = A throwing star that throws itself.
    .suffix = Christmas, Winter, Winter Menagerie, Admeme
ent-MobFlyingThrowingStar = { ent-MobFlyingThrowingStarBase }
    .desc = { ent-MobFlyingThrowingStarBase.desc }
    .suffix = { ent-MobFlyingThrowingStarBase.suffix }
ent-MobFlyingThrowingStarHostile = { ent-MobFlyingThrowingStarBase }
    .desc = { ent-MobFlyingThrowingStarBase.desc }
    .suffix = { ent-MobFlyingThrowingStarBase.suffix }, Hostile, AI

ent-MobReindeerRudolph = red-nosed reindeer
    .desc = Its nose is so bright, it could guide a sleigh tonight.
    .suffix = Christmas, Winter, Winter Menagerie
ent-MobPenguinEmperor = emperor penguin
    .desc = The biggest and most dignified of penguins.
    .suffix = Christmas, Winter, Winter Menagerie

ent-MobPlushieCeteraiOrchiDeaFestive = living { ent-PlushieCeteraiOrchiDeaFestive }
    .desc = She came to life to hand out presents. One per person, she checks.
    .suffix = { ent-PlushieCeteraiOrchiDeaFestive.suffix }, Admeme, AI

orchi-dea-festive-plushie-got-gift = Orchi Dea hands you a present with your name on it!
orchi-dea-festive-plushie-no-gift = Orchi Dea shakes her head. You already got your present!

ghost-role-information-gingerbread-elf-name = Gingerbread Elf
ghost-role-information-gingerbread-elf-description = You are one of Santa's gingerbread helpers. Spread holiday cheer!
ghost-role-information-gingerbread-baker-name = Gingerbread Baker
ghost-role-information-gingerbread-baker-description = Bake festive treats for the station. Try not to bake any of your friends.
ghost-role-information-krampus-name = Krampus
ghost-role-information-krampus-description = Punish those who misbehaved this year.
ghost-role-information-christmas-ninja-name = Christmas Ninja
ghost-role-information-christmas-ninja-description = You are a Christmas ninja. Deliver holiday cheer swiftly and silently.
ghost-role-information-flying-present-name = Flying Present
ghost-role-information-flying-present-description = You are a flying present. Find someone who deserves you.
ghost-role-information-flying-present-hostile-name = Vengeful Present
ghost-role-information-flying-present-hostile-description = Nobody opened you. Make them regret it.
ghost-role-information-flying-throwing-star-name = Flying Throwing Star
ghost-role-information-flying-throwing-star-description = You are a flying throwing star. Decide for yourself whether to fight or flee.
ghost-role-information-flying-throwing-star-hostile-name = Sinister Throwing Star
ghost-role-information-flying-throwing-star-hostile-description = Hunt down nearby people with your sharp points.
ghost-role-information-orchi-dea-festive-plushie-name = Festive Orchi Dea Plushie
ghost-role-information-orchi-dea-festive-plushie-description = You are a festive Orchi Dea plushie. Hand out presents and spread holiday cheer!

## Spawners

ent-SpawnMobGingerbreadElf = { ent-MobGingerbreadElf } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobGingerbreadElf.suffix }
ent-SpawnMobGingerbreadElfHostile = { ent-MobGingerbreadElfHostile } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobGingerbreadElfHostile.suffix }
ent-SpawnMobGingerbreadBaker = { ent-MobGingerbreadBaker } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobGingerbreadBaker.suffix }
ent-SpawnMobGingerbreadBakerHostile = { ent-MobGingerbreadBakerHostile } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobGingerbreadBakerHostile.suffix }
ent-SpawnMobKrampus = { ent-MobKrampus } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobKrampus.suffix }
ent-SpawnMobChristmasNinja = { ent-MobChristmasNinja } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobChristmasNinja.suffix }
ent-SpawnMobChristmasNinjaHostile = { ent-MobChristmasNinjaHostile } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobChristmasNinjaHostile.suffix }
ent-SpawnMobPresentMimic = { ent-MobPresentMimic } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobPresentMimic.suffix }
ent-SpawnMobDecoratedFirTreeMimic = { ent-MobDecoratedFirTreeMimic } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobDecoratedFirTreeMimic.suffix }
ent-SpawnMobFlyingPresent = { ent-MobFlyingPresent } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobFlyingPresent.suffix }
ent-SpawnMobFlyingPresentHostile = { ent-MobFlyingPresentHostile } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobFlyingPresentHostile.suffix }
ent-SpawnMobFlyingThrowingStar = { ent-MobFlyingThrowingStar } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobFlyingThrowingStar.suffix }
ent-SpawnMobFlyingThrowingStarHostile = { ent-MobFlyingThrowingStarHostile } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobFlyingThrowingStarHostile.suffix }
ent-SpawnMobReindeerRudolph = { ent-MobReindeerRudolph } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobReindeerRudolph.suffix }
ent-SpawnMobPenguinEmperor = { ent-MobPenguinEmperor } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobPenguinEmperor.suffix }
ent-SpawnMobPlushieCeteraiOrchiDeaFestive = { ent-MobPlushieCeteraiOrchiDeaFestive } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobPlushieCeteraiOrchiDeaFestive.suffix }
