# SPDX-FileCopyrightText: Made by Ceterai on GitHub.
#
# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Winter Menagerie

ent-MobGingerbreadElf = пряничный эльф
    .desc = Маленький пряничный помощник, одетый по погоде и несущий подарок.
    .suffix = Рождество, Зима, Зимний зверинец, Адмем
ent-MobGingerbreadElfHostile = { ent-MobGingerbreadElf }
    .desc = { ent-MobGingerbreadElf.desc }
    .suffix = { ent-MobGingerbreadElf.suffix }, Злой, AI
ent-MobGingerbreadBaker = пряничный пекарь
    .desc = Пряничный человечек со скалкой. Лучше не спрашивать, из чего его тесто.
    .suffix = Рождество, Зима, Зимний зверинец, Адмем
ent-MobGingerbreadBakerHostile = { ent-MobGingerbreadBaker }
    .desc = { ent-MobGingerbreadBaker.desc }
    .suffix = { ent-MobGingerbreadBaker.suffix }, Злой, AI

ent-MobKrampus = Крампус
    .desc = Огромное тёмное козлоподобное чудище. Приносит уголь тем, кто плохо себя вёл.
    .suffix = Рождество, Зима, Зимний зверинец, Адмем, Злой

ent-MobChristmasNinja = рождественский ниндзя
    .desc = Бесшумен, как падающий снег. Оставляет за собой лишь следы и праздничные сюрикэны.
    .suffix = Рождество, Зима, Зимний зверинец, Адмем
ent-MobChristmasNinjaHostile = { ent-MobChristmasNinja }
    .desc = { ent-MobChristmasNinja.desc }
    .suffix = { ent-MobChristmasNinja.suffix }, Злой, AI

ent-MobPresentMimic = подарок
    .desc = { ent-PresentBase.desc }
    .suffix = Рождество, Зима, Зимний зверинец, Мимик, Злой, AI

ent-MobDecoratedFirTreeMimic = { ent-DecoratedFirTree }
    .desc = { ent-DecoratedFirTree.desc }
    .suffix = Рождество, Зима, Зимний зверинец, Мимик, Злой, AI

ent-MobFlyingPresentBase = летающий подарок
    .desc = Подарок, который не хочет ждать под ёлкой.
    .suffix = Рождество, Зима, Зимний зверинец, Адмем
ent-MobFlyingPresent = { ent-MobFlyingPresentBase }
    .desc = { ent-MobFlyingPresentBase.desc }
    .suffix = { ent-MobFlyingPresentBase.suffix }
ent-MobFlyingPresentHostile = { ent-MobFlyingPresentBase }
    .desc = { ent-MobFlyingPresentBase.desc }
    .suffix = { ent-MobFlyingPresentBase.suffix }, Злой, AI
ent-MobFlyingThrowingStarBase = летающий сюрикэн
    .desc = Сюрикэн, который бросает себя сам.
    .suffix = Рождество, Зима, Зимний зверинец, Адмем
ent-MobFlyingThrowingStar = { ent-MobFlyingThrowingStarBase }
    .desc = { ent-MobFlyingThrowingStarBase.desc }
    .suffix = { ent-MobFlyingThrowingStarBase.suffix }
ent-MobFlyingThrowingStarHostile = { ent-MobFlyingThrowingStarBase }
    .desc = { ent-MobFlyingThrowingStarBase.desc }
    .suffix = { ent-MobFlyingThrowingStarBase.suffix }, Злой, AI

ent-MobReindeerRudolph = красноносый олень
    .desc = Его нос светит так ярко, что по нему можно вести сани.
    .suffix = Рождество, Зима, Зимний зверинец
ent-MobPenguinEmperor = императорский пингвин
    .desc = Самый большой и самый достопочтенный из пингвинов.
    .suffix = Рождество, Зима, Зимний зверинец

ent-MobPlushieCeteraiOrchiDeaFestive = живая { ent-PlushieCeteraiOrchiDeaFestive }
    .desc = Она ожила, чтобы раздавать подарки. Каждому по одному, она следит.
    .suffix = { ent-PlushieCeteraiOrchiDeaFestive.suffix }, Адмем, AI

orchi-dea-festive-plushie-got-gift = Орхи вручает вам подарок с вашим именем!
orchi-dea-festive-plushie-no-gift = Орхи качает головой. Вы уже получили свой подарок!

ghost-role-information-gingerbread-elf-name = Пряничный эльф
ghost-role-information-gingerbread-elf-description = Вы один из пряничных помощников Санты. Несите праздничное настроение!
ghost-role-information-gingerbread-baker-name = Пряничный пекарь
ghost-role-information-gingerbread-baker-description = Пеките праздничные угощения для станции. Постарайтесь не испечь друзей.
ghost-role-information-krampus-name = Крампус
ghost-role-information-krampus-description = Накажите тех, кто плохо себя вёл в этом году.
ghost-role-information-christmas-ninja-name = Рождественский ниндзя
ghost-role-information-christmas-ninja-description = Вы рождественский ниндзя. Несите праздничное настроение быстро и бесшумно.
ghost-role-information-flying-present-name = Летающий подарок
ghost-role-information-flying-present-description = Вы летающий подарок. Найдите того, кто вас заслужил.
ghost-role-information-flying-present-hostile-name = Мстительный подарок
ghost-role-information-flying-present-hostile-description = Вас никто не открыл. Заставьте их пожалеть об этом.
ghost-role-information-flying-throwing-star-name = Летающий сюрикэн
ghost-role-information-flying-throwing-star-description = Вы летающий сюрикэн. Сами решайте, сражаться или бежать.
ghost-role-information-flying-throwing-star-hostile-name = Зловещий сюрикэн
ghost-role-information-flying-throwing-star-hostile-description = Охотьтесь на людей поблизости своими острыми концами.
ghost-role-information-orchi-dea-festive-plushie-name = Праздничная плюшевая Орхи
ghost-role-information-orchi-dea-festive-plushie-description = Вы праздничная плюшевая Орхи. Раздавайте подарки и несите праздничное настроение!

## Спавнеры

ent-SpawnMobGingerbreadElf = спавнер - { ent-MobGingerbreadElf }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobGingerbreadElf.suffix }
ent-SpawnMobGingerbreadElfHostile = спавнер - { ent-MobGingerbreadElfHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobGingerbreadElfHostile.suffix }
ent-SpawnMobGingerbreadBaker = спавнер - { ent-MobGingerbreadBaker }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobGingerbreadBaker.suffix }
ent-SpawnMobGingerbreadBakerHostile = спавнер - { ent-MobGingerbreadBakerHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobGingerbreadBakerHostile.suffix }
ent-SpawnMobKrampus = спавнер - { ent-MobKrampus }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobKrampus.suffix }
ent-SpawnMobChristmasNinja = спавнер - { ent-MobChristmasNinja }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobChristmasNinja.suffix }
ent-SpawnMobChristmasNinjaHostile = спавнер - { ent-MobChristmasNinjaHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobChristmasNinjaHostile.suffix }
ent-SpawnMobPresentMimic = спавнер - { ent-MobPresentMimic }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobPresentMimic.suffix }
ent-SpawnMobDecoratedFirTreeMimic = спавнер - { ent-MobDecoratedFirTreeMimic }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobDecoratedFirTreeMimic.suffix }
ent-SpawnMobFlyingPresent = спавнер - { ent-MobFlyingPresent }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobFlyingPresent.suffix }
ent-SpawnMobFlyingPresentHostile = спавнер - { ent-MobFlyingPresentHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobFlyingPresentHostile.suffix }
ent-SpawnMobFlyingThrowingStar = спавнер - { ent-MobFlyingThrowingStar }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobFlyingThrowingStar.suffix }
ent-SpawnMobFlyingThrowingStarHostile = спавнер - { ent-MobFlyingThrowingStarHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobFlyingThrowingStarHostile.suffix }
ent-SpawnMobReindeerRudolph = спавнер - { ent-MobReindeerRudolph }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobReindeerRudolph.suffix }
ent-SpawnMobPenguinEmperor = спавнер - { ent-MobPenguinEmperor }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobPenguinEmperor.suffix }
ent-SpawnMobPlushieCeteraiOrchiDeaFestive = спавнер - { ent-MobPlushieCeteraiOrchiDeaFestive }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobPlushieCeteraiOrchiDeaFestive.suffix }
