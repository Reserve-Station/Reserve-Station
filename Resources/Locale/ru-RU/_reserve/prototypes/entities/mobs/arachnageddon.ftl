# SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
#
# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Arachnageddon

ent-MobSmallSpider = паук
    .desc = Крошечный, но страшный.
    .suffix = Хэллоуин, Арахнагеддон, AI
ent-MobSmallSpiderAngry = { ent-MobSmallSpider }
    .desc = Крошечный агрессивный паук.
    .suffix = Хэллоуин, Арахнагеддон, Злой, AI
ent-MobSmallSpiderGhostRole = { ent-MobSmallSpider }
    .desc = { ent-MobSmallSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, AI, Роль призрака

ent-MobBloodmotherSpider = кровоматка
    .desc = Багровый тарантул, плетущий кровавую паутину.
    .suffix = Хэллоуин, Арахнагеддон, Паук, AI
ent-MobBloodmotherSpiderAngry = { ent-MobBloodmotherSpider }
    .desc = { ent-MobBloodmotherSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, Паук, Злой, AI
ent-MobBloodmotherSpiderGhostRole = { ent-MobBloodmotherSpider }
    .desc = { ent-MobBloodmotherSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, Паук, AI, Роль призрака

ent-MobBrutemotherSpider = брутоматка
    .desc = Оно идёт.
    .suffix = Хэллоуин, Арахнагеддон, Паук, AI
ent-MobBrutemotherSpiderAngry = { ent-MobBrutemotherSpider }
    .desc = { ent-MobBrutemotherSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, Паук, Злой, AI
ent-MobBrutemotherSpiderGhostRole = { ent-MobBrutemotherSpider }
    .desc = { ent-MobBrutemotherSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, Паук, AI, Роль призрака

ent-MobXenorantulaSpider = ксенарантул
    .desc = Что это вообще такое?..
    .suffix = Хэллоуин, Арахнагеддон, Паук, AI
ent-MobXenorantulaSpiderAngry = { ent-MobXenorantulaSpider }
    .desc = { ent-MobXenorantulaSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, Паук, Злой, AI
ent-MobXenorantulaSpiderGhostRole = { ent-MobXenorantulaSpider }
    .desc = { ent-MobXenorantulaSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, Паук, AI, Роль призрака

ent-SpiderWebBlood = кровавая паутина
    .desc = Кроваво-красная паутина, наполненная сами знаете чем.
    .suffix = Хэллоуин, Арахнагеддон, Кровоматка, AI
ent-SpiderWebXeno = ксенопаутина
    .desc = Паутина ксенарантулы, оставляющая лужу кислоты при разрушении.
    .suffix = Хэллоуин, Арахнагеддон, Ксенарантул, AI

ent-MobChamelespider = хамелеук
    .desc = Его панцирь принимает цвет окружающих камней. Вы не заметите его, пока он уже не окажется на вас.
    .suffix = Арахнагеддон, Паук, Лаваленд, Злой, AI
ent-MobChamelespiderGhostRole = { ent-MobChamelespider }
    .desc = { ent-MobChamelespider.desc }
    .suffix = { ent-MobChamelespider.suffix }, Роль призрака

ent-MobBlackDeathSpider = Чёрная Смерть
    .desc = Колоссальный монстр. К сожалению, невероятно агрессивный. И плодовитый.
    .suffix = Хэллоуин, Арахнагеддон, Паук, Злой, Босс, Адмем, AI
ent-MobBlackDeathSpiderGhostRole = { ent-MobBlackDeathSpider }
    .desc = { ent-MobBlackDeathSpider.desc }
    .suffix = { ent-MobBlackDeathSpider.suffix }, Роль призрака

ent-ActionSpawnTinyAngrySpider = Родить маленького паука
    .desc = Породить маленького злого паука, который будет сражаться на вашей стороне.

ghost-role-information-black-death-name = Чёрная смерть
ghost-role-information-black-death-description = Пожирайте обитателей станции и призывайте полчища пауков.
ghost-role-information-black-death-rules = Вы [color={ role-type-team-antagonist-color }][bold]{ role-type-team-antagonist-name }[/bold][/color]. Охотьтесь на экипаж и сеяйте хаос.
ghost-role-information-small-spider-name = Паук
ghost-role-information-small-spider-description = Вы крошечный паук. Шныряйте вокруг и постарайтесь, чтобы на вас не наступили.
ghost-role-information-bloodmother-name = Кровоматка
ghost-role-information-bloodmother-description = Плетите кровавую паутину по всей станции.
ghost-role-information-brutemother-name = Брутоматка
ghost-role-information-brutemother-description = Вы огромны, крепки и неудержимы.
ghost-role-information-xenorantula-name = Ксенарантул
ghost-role-information-xenorantula-description = Пожирайте всё, что влезет, и опутывайте станцию кислотной паутиной.
ghost-role-information-chamelespider-name = Хамелеук
ghost-role-information-chamelespider-description = Сливайтесь с камнями и ждите, пока добыча подойдёт ближе.

ent-MobArachnidWeb = паутинный рыцарь
    .desc = Паук в паутинной броне, который сплёл её сам.
    .suffix = Хэллоуин, Арахнагеддон, Арахнид, Адмем, AI
ent-MobArachnidWebHostile = { ent-MobArachnidWeb }
    .desc = { ent-MobArachnidWeb.desc }
    .suffix = Хэллоуин, Арахнагеддон, Арахнид, Адмем, Злой, AI
ent-MobArachnidWebGhostRole = { ent-MobArachnidWeb }
    .desc = { ent-MobArachnidWeb.desc }
    .suffix = Хэллоуин, Арахнагеддон, Арахнид, Адмем, Роль призрака

ghost-role-information-arachnageddon-arachnid-name = Паутинный рыцарь
ghost-role-information-arachnageddon-arachnid-description = Вы сами сплели себе свою паутинную броню. Жаль, прочность её оставляет желать лучшего...
ghost-role-information-arachnageddon-arachnid-rules = Вы - свободный агент. Вы не обязаны выполнять приказы или нападать на кого-либо.

ent-MobArachnidRich = богатый арахнид
    .desc = На самом деле у него просто шёлк розовый.
    .suffix = Хэллоуин, Арахнагеддон, Адмем, AI
ent-MobArachnidRichHostile = { ent-MobArachnidRich }
    .desc = { ent-MobArachnidRich.desc }
    .suffix = Хэллоуин, Арахнагеддон, Адмем, Злой, AI
ent-MobArachnidRichGhostRole = { ent-MobArachnidRich }
    .desc = { ent-MobArachnidRich.desc }
    .suffix = Хэллоуин, Арахнагеддон, Адмем, Роль призрака

ghost-role-information-arachnageddon-arachnid-rich-name = Богатый арахнид
ghost-role-information-arachnageddon-arachnid-rich-description = Вы любите роскошь и богатство. Ваши карманы полны денег, а шёлк розовый.

ent-MobArachnidAncient = предтечь
    .desc = Древний страж, обладающий невероятной силой.
    .suffix = Хэллоуин, Арахнагеддон, Арахнид, Древний, Адмем, Лаваленд, AI
ent-MobArachnidAncientHostile = { ent-MobArachnidAncient }
    .desc = { ent-MobArachnidAncient.desc }
    .suffix = Хэллоуин, Арахнагеддон, Арахнид, Древний, Адмем, Лаваленд, Злой, AI
ent-MobArachnidAncientGhostRole = { ent-MobArachnidAncient }
    .desc = { ent-MobArachnidAncient.desc }
    .suffix = Хэллоуин, Арахнагеддон, Арахнид, Древний, Адмем, Лаваленд, Роль призрака

ghost-role-information-arachnageddon-arachnid-ancient-name = Предтечь
ghost-role-information-arachnageddon-arachnid-ancient-description = Вы - древний страж с невероятной силой. Ваша задача — защищать Лаваленд.

ent-ClothingOuterWebCocoon = паутинный кокон
    .desc = Плотная обмотка из паучьего шёлка. Понадобится время, чтобы вытащить кого-то из неё.
    .suffix = Хэллоуин, Арахнагеддон, Разделываемый
ent-MobSkeletonCocoonVictim = { ent-ClothingOuterWebCocoon }
    .desc = { ent-MobSkeletonPerson.desc }
    .suffix = Хэллоуин, Арахнагеддон, Жертва кокона, Скелет

ent-SpawnMobSmallSpider = спавнер - { ent-MobSmallSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSmallSpider.suffix }
ent-SpawnMobSmallSpiderAngry = спавнер - { ent-MobSmallSpiderAngry }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSmallSpiderAngry.suffix }
ent-SpawnMobSmallSpiderGhostRole = спавнер - { ent-MobSmallSpiderGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSmallSpiderGhostRole.suffix }
ent-SpawnMobBloodmotherSpider = спавнер - { ent-MobBloodmotherSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobBloodmotherSpider.suffix }
ent-SpawnMobBloodmotherSpiderAngry = спавнер - { ent-MobBloodmotherSpiderAngry }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobBloodmotherSpiderAngry.suffix }
ent-SpawnMobBloodmotherSpiderGhostRole = спавнер - { ent-MobBloodmotherSpiderGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobBloodmotherSpiderGhostRole.suffix }
ent-SpawnMobBrutemotherSpider = спавнер - { ent-MobBrutemotherSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobBrutemotherSpider.suffix }
ent-SpawnMobBrutemotherSpiderAngry = спавнер - { ent-MobBrutemotherSpiderAngry }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobBrutemotherSpiderAngry.suffix }
ent-SpawnMobBrutemotherSpiderGhostRole = спавнер - { ent-MobBrutemotherSpiderGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobBrutemotherSpiderGhostRole.suffix }
ent-SpawnMobXenorantulaSpider = спавнер - { ent-MobXenorantulaSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobXenorantulaSpider.suffix }
ent-SpawnMobXenorantulaSpiderAngry = спавнер - { ent-MobXenorantulaSpiderAngry }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobXenorantulaSpiderAngry.suffix }
ent-SpawnMobXenorantulaSpiderGhostRole = спавнер - { ent-MobXenorantulaSpiderGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobXenorantulaSpiderGhostRole.suffix }
ent-SpawnMobChamelespider = спавнер - { ent-MobChamelespider }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobChamelespider.suffix }
ent-SpawnMobChamelespiderGhostRole = спавнер - { ent-MobChamelespiderGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobChamelespiderGhostRole.suffix }
ent-SpawnMobBlackDeathSpider = спавнер - { ent-MobBlackDeathSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobBlackDeathSpider.suffix }
ent-SpawnMobBlackDeathSpiderGhostRole = спавнер - { ent-MobBlackDeathSpiderGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobBlackDeathSpiderGhostRole.suffix }
ent-SpawnMobGiantSpiderRandom = спавнер - случайный гигантский паук
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон, Злой, Тарантул, Кровоматка, Брутоматка, Ксенарантул, Хамелеук, Клоун, Космический
ent-SpawnMobSkeletonCocoonVictim = спавнер - { ent-MobSkeletonCocoonVictim }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSkeletonCocoonVictim.suffix }
ent-SpawnMobArachnidWeb = спавнер - { ent-MobArachnidWeb }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidWeb.suffix }
ent-SpawnMobArachnidWebHostile = спавнер - { ent-MobArachnidWebHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidWebHostile.suffix }
ent-SpawnMobArachnidWebGhostRole = спавнер - { ent-MobArachnidWebGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidWebGhostRole.suffix }
ent-SpawnMobArachnidRich = спавнер - { ent-MobArachnidRich }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidRich.suffix }
ent-SpawnMobArachnidRichHostile = спавнер - { ent-MobArachnidRichHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidRichHostile.suffix }
ent-SpawnMobArachnidRichGhostRole = спавнер - { ent-MobArachnidRichGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidRichGhostRole.suffix }
ent-SpawnMobArachnidAncient = спавнер - { ent-MobArachnidAncient }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidAncient.suffix }
ent-SpawnMobArachnidAncientHostile = спавнер - { ent-MobArachnidAncientHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidAncientHostile.suffix }
ent-SpawnMobArachnidAncientGhostRole = спавнер - { ent-MobArachnidAncientGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidAncientGhostRole.suffix }
