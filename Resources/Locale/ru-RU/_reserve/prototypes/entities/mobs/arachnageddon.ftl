# SPDX-FileCopyrightText: Made by Ceterai on GitHub.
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

ent-MobBloodmotherSpider = кровоматка
    .desc = Багровый тарантул, плетущий кровавую паутину.
    .suffix = Хэллоуин, Арахнагеддон, Паук, AI
ent-MobBloodmotherSpiderAngry = { ent-MobBloodmotherSpider }
    .desc = { ent-MobBloodmotherSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, Паук, Злой, AI

ent-MobBrutemotherSpider = брутоматка
    .desc = Оно идёт.
    .suffix = Хэллоуин, Арахнагеддон, Паук, AI
ent-MobBrutemotherSpiderAngry = { ent-MobBrutemotherSpider }
    .desc = { ent-MobBrutemotherSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, Паук, Злой, AI

ent-MobXenorantulaSpider = ксенарантул
    .desc = Что это вообще такое?..
    .suffix = Хэллоуин, Арахнагеддон, Паук, AI
ent-MobXenorantulaSpiderAngry = { ent-MobXenorantulaSpider }
    .desc = { ent-MobXenorantulaSpider.desc }
    .suffix = Хэллоуин, Арахнагеддон, Паук, Злой, AI

ent-SpiderWebBlood = кровавая паутина
    .desc = Кроваво-красная паутина, наполненная сами знаете чем.
    .suffix = Хэллоуин, Арахнагеддон, Кровоматка, AI
ent-SpiderWebXeno = ксенопаутина
    .desc = Паутина ксенарантулы, оставляющая лужу кислоты при разрушении.
    .suffix = Хэллоуин, Арахнагеддон, Ксенарантул, AI

ent-MobChamelespider = хамелеук
    .desc = Его панцирь принимает цвет окружающих камней. Вы не заметите его, пока он уже не окажется на вас.
    .suffix = Арахнагеддон, Паук, Лаваленд, Злой, AI

ent-MobBlackDeathSpider = Чёрная Смерть
    .desc = Колоссальный монстр. К сожалению, невероятно агрессивный. И плодовитый.
    .suffix = Хэллоуин, Арахнагеддон, Паук, Злой, Босс, Адмем, AI

ent-ActionSpawnTinyAngrySpider = Родить маленького паука
    .desc = Породить маленького злого паука, который будет сражаться на вашей стороне.

ghost-role-information-black-death-name = Чёрная смерть
ghost-role-information-black-death-description = Пожирайте обитателей станции и призывайте полчища пауков.
ghost-role-information-black-death-rules = Вы [color={ role-type-team-antagonist-color }][bold]{ role-type-team-antagonist-name }[/bold][/color]. Охотьтесь на экипаж и сеяйте хаос.

ent-MobArachnidWeb = паутинный рыцарь
    .desc = Паук в паутинной броне, который сплёл её сам.
    .suffix = Хэллоуин, Арахнагеддон, Арахнид, Адмем
ent-MobArachnidWebHostile = { ent-MobArachnidWeb }
    .desc = { ent-MobArachnidWeb.desc }
    .suffix = { ent-MobArachnidWeb.suffix }, Злой, AI

ghost-role-information-arachnageddon-arachnid-name = Паутинный рыцарь
ghost-role-information-arachnageddon-arachnid-description = Вы сами сплели себе свою паутинную броню. Жаль, прочность её оставляет желать лучшего...
ghost-role-information-arachnageddon-arachnid-rules = Вы - свободный агент. Вы не обязаны выполнять приказы или нападать на кого-либо.

ent-MobArachnidRich = богатый арахнид
    .desc = На самом деле у него просто шёлк розовый.
    .suffix = Хэллоуин, Арахнагеддон, Адмем

ghost-role-information-arachnageddon-arachnid-rich-name = Богатый арахнид
ghost-role-information-arachnageddon-arachnid-rich-description = Вы любите роскошь и богатство. Ваши карманы полны денег, а шёлк розовый.

ent-MobArachnidAncient = предтечь
    .desc = Древний страж, обладающий невероятной силой.
    .suffix = Хэллоуин, Арахнагеддон, Арахнид, Древний, Адмем, Лаваленд
ent-MobArachnidAncientHostile = { ent-MobArachnidAncient }
    .desc = { ent-MobArachnidAncient.desc }
    .suffix = { ent-MobArachnidAncient.suffix }, Злой, AI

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
    .suffix = Хэллоуин, Арахнагеддон
ent-SpawnMobSmallSpiderAngry = спавнер - { ent-MobSmallSpiderAngry }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон, Злой
ent-SpawnMobBloodmotherSpider = спавнер - { ent-MobBloodmotherSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон
ent-SpawnMobBloodmotherSpiderAngry = спавнер - { ent-MobBloodmotherSpiderAngry }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон, Злой
ent-SpawnMobBrutemotherSpider = спавнер - { ent-MobBrutemotherSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон
ent-SpawnMobBrutemotherSpiderAngry = спавнер - { ent-MobBrutemotherSpiderAngry }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон, Злой
ent-SpawnMobXenorantulaSpider = спавнер - { ent-MobXenorantulaSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон
ent-SpawnMobXenorantulaSpiderAngry = спавнер - { ent-MobXenorantulaSpiderAngry }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон, Злой
ent-SpawnMobChamelespider = спавнер - { ent-MobChamelespider }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон, Лаваленд, Злой
ent-SpawnMobBlackDeathSpider = спавнер - { ent-MobBlackDeathSpider }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон, Злой, Босс
ent-SpawnMobGiantSpiderRandom = спавнер - случайный гигантский паук
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон, Злой, Тарантул, Кровоматка, Брутоматка, Ксенарантул, Хамелеук, Клоун, Космический
ent-SpawnMobSkeletonCocoonVictim = спавнер - { ent-MobSkeletonCocoonVictim }
    .desc = { ent-MarkerBase.desc }
    .suffix = Хэллоуин, Арахнагеддон
ent-SpawnMobArachnidWeb = спавнер - { ent-MobArachnidWeb }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidWeb.suffix }
ent-SpawnMobArachnidWebHostile = спавнер - { ent-MobArachnidWebHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidWebHostile.suffix }
ent-SpawnMobArachnidRich = спавнер - { ent-MobArachnidRich }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidRich.suffix }
ent-SpawnMobArachnidAncient = спавнер - { ent-MobArachnidAncient }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidAncient.suffix }
ent-SpawnMobArachnidAncientHostile = спавнер - { ent-MobArachnidAncientHostile }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidAncientHostile.suffix }
