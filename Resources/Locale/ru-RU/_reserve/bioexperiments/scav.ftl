# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Scav experiment

## Раса

species-name-speciman = Эксперимент

names-speciman-dataset-1 = 45993
names-speciman-dataset-2 = 47693
names-speciman-dataset-3 = 46536
names-speciman-dataset-4 = 48584
names-speciman-dataset-5 = 43435
names-speciman-dataset-6 = 43850
names-speciman-dataset-7 = 45864
names-speciman-dataset-8 = 41279
names-speciman-dataset-9 = 49538
names-speciman-dataset-10 = 46346
names-speciman-dataset-11 = 41436
names-speciman-dataset-12 = 46001
names-speciman-dataset-13 = 40250
names-speciman-dataset-14 = 48144
names-speciman-dataset-15 = 54028
names-speciman-dataset-16 = 55235
names-speciman-dataset-17 = 52094
names-speciman-dataset-18 = 51845
names-speciman-dataset-19 = 50214
names-speciman-dataset-20 = 50036
names-speciman-dataset-21 = 51847
names-speciman-dataset-22 = 56293
names-speciman-dataset-23 = 50329
names-speciman-dataset-24 = 59426
names-speciman-dataset-25 = 59085

## Черты внешности

marking-SpecimanEarsBase = Уши эксперимента
marking-SpecimanTailBase = Хвост эксперимента
marking-SpecimanEyesBase = Глаза эксперимента
marking-SpecimanTailSmall = Хвост эксперимента (маленький)
marking-SpecimanEarScarRight = Уши эксперимента (надорвано правое)
marking-SpecimanEarScarLeft = Уши эксперимента (надорвано левое)
marking-SpecimanScarChestDiagonal = Диагональный шрам на груди
marking-SpecimanScarChestVertical = Вертикальный шрам на груди
marking-SpecimanScarLeftEye = Шрам на левом глазу
marking-SpecimanScarRightEye = Шрам на правом глазу
marking-GauzeLeftEyeSpeciman = Перевязанный левый глаз
marking-GauzeRightEyeSpeciman = Перевязанный правый глаз
marking-GauzeShoulderSpeciman = Перевязанное плечо
marking-GauzeLeftArmSpeciman = Перевязанная левая рука
marking-GauzeRightArmSpeciman = Перевязанная правая рука

## Мобы

ent-MobSpeciman = Урист МакСкав
    .desc = { ent-BaseMobSpeciesOrganic.desc }
    .suffix = { species-name-speciman }
ent-MobSpecimanDummy = { ent-MobSpeciman }
    .desc = { ent-MobSpeciman.desc }
    .suffix = { species-name-speciman }
ent-MobSpecimanGhostRole = эксперимент
    .desc = { ent-MobSpeciman.desc }
    .suffix = Роль призрака
ent-MobSpecimanAI = { ent-MobSpecimanGhostRole }
    .desc = { ent-MobSpecimanGhostRole.desc }
    .suffix = AI, Роль призрака

ghost-role-information-speciman-name = Эксперимент
ghost-role-information-speciman-description = Выращенная в лаборатории смесь человека, лисы и крысы. Никто не объяснил, зачем вас создали, так что найдите своё место на станции.

## Спавнеры

ent-SpawnMobSpeciman = спавнер - { ent-MobSpecimanAI }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSpecimanAI.suffix }
ent-SpawnMobSpecimanGhostRole = спавнер - { ent-MobSpecimanGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSpecimanGhostRole.suffix }

## Тело

ent-PartSpeciman = { ent-BasePart }
    .desc = { ent-BasePart.desc }
ent-ChestSpeciman = грудная клетка эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-GroinSpeciman = пах эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-HeadSpeciman = голова эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-LeftArmSpeciman = левая рука эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-RightArmSpeciman = правая рука эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-LeftHandSpeciman = левая кисть эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-RightHandSpeciman = правая кисть эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-LeftLegSpeciman = левая нога эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-RightLegSpeciman = правая нога эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-LeftFootSpeciman = левая стопа эксперимента
    .desc = { ent-PartSpeciman.desc }
ent-RightFootSpeciman = правая стопа эксперимента
    .desc = { ent-PartSpeciman.desc }

ent-OrganSpecimanStomach = { ent-OrganAnimalStomach }
    .desc = { ent-OrganAnimalStomach.desc }
    .suffix = { species-name-speciman }
ent-OrganSpecimanLiver = { ent-OrganAnimalLiver }
    .desc = { ent-OrganAnimalLiver.desc }
    .suffix = { species-name-speciman }
ent-OrganSpecimanHeart = { ent-OrganAnimalHeart }
    .desc = { ent-OrganAnimalHeart.desc }
    .suffix = { species-name-speciman }

## Кровь и мясо

metabolizer-type-speciman = Эксперимент
reagent-name-yellow-blood = жёлтая кровь
reagent-desc-yellow-blood = Надеюсь, что это горчица.

ent-FoodYellowMeat = сырое жёлтое мясо
    .desc = Кусок сырого жёлтого мяса. О боже...
    .suffix = { species-name-speciman }
ent-FoodYellowMeatCooked = жёлтый стейк
    .desc = Зажаренный кусок жёлтого мяса. Пахнет странно, но знакомо...
    .suffix = { species-name-speciman }
ent-FoodYellowMeatCutlet = сырая жёлтая котлета
    .desc = Котлета из сырого жёлтого мяса. Господи, кто это сделал?
    .suffix = { species-name-speciman }
ent-FoodYellowMeatCutletCooked = жёлтая котлета
    .desc = Приготовленная жёлтая котлета. Требуется немного приправы.
    .suffix = { species-name-speciman }

## Предметы

ent-SpecimanCube = кубик эксперимента
    .desc = { ent-MonkeyCube.desc }

ent-BoxBuildABuddySpeciman = набор для создания приятеля
    .desc = Набор для создания приятеля "Скав-эксперимент". В основном запасные части.
    .suffix = { species-name-speciman }
ent-CrateScienceBuildABuddySpeciman = { ent-CrateScienceSecure } с набором для создания приятеля
    .desc = Содержит набор запасных частей для создания приятеля "Скав-эксперимент". Чтобы открыть, необходим уровень доступа Научный.
    .suffix = { ent-CrateScienceSecure.suffix }
