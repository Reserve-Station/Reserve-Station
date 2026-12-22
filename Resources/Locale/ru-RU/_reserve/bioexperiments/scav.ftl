# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Scav experiment

## Раса

species-name-scav-experiment = Савианец SCAV-1

names-scav-experiment-dataset-1 = 45993
names-scav-experiment-dataset-2 = 47693
names-scav-experiment-dataset-3 = 46536
names-scav-experiment-dataset-4 = 48584
names-scav-experiment-dataset-5 = 43435
names-scav-experiment-dataset-6 = 43850
names-scav-experiment-dataset-7 = 45864
names-scav-experiment-dataset-8 = 41279
names-scav-experiment-dataset-9 = 49538
names-scav-experiment-dataset-10 = 46346
names-scav-experiment-dataset-11 = 41436
names-scav-experiment-dataset-12 = 46001
names-scav-experiment-dataset-13 = 40250
names-scav-experiment-dataset-14 = 48144
names-scav-experiment-dataset-15 = 54028
names-scav-experiment-dataset-16 = 55235
names-scav-experiment-dataset-17 = 52094
names-scav-experiment-dataset-18 = 51845
names-scav-experiment-dataset-19 = 50214
names-scav-experiment-dataset-20 = 50036
names-scav-experiment-dataset-21 = 51847
names-scav-experiment-dataset-22 = 56293
names-scav-experiment-dataset-23 = 50329
names-scav-experiment-dataset-24 = 59426
names-scav-experiment-dataset-25 = 59085

## Черты внешности

marking-ScavExperimentEarsBase = Уши эксперимента SCAV-1
marking-ScavExperimentTailBase = Хвост эксперимента SCAV-1
marking-ScavExperimentEyesBase = Глаза эксперимента SCAV-1
marking-ScavExperimentTailSmall = Хвост эксперимента SCAV-1 (маленький)
marking-ScavExperimentEarScarRight = Уши эксперимента SCAV-1 (надорвано правое)
marking-ScavExperimentEarScarLeft = Уши эксперимента SCAV-1 (надорвано левое)
marking-ScavExperimentScarChestDiagonal = Диагональный шрам на груди
marking-ScavExperimentScarChestVertical = Вертикальный шрам на груди
marking-ScavExperimentScarLeftEye = Шрам на левом глазу
marking-ScavExperimentScarRightEye = Шрам на правом глазу
marking-GauzeLeftEyeScavExperiment = Перевязанный левый глаз
marking-GauzeRightEyeScavExperiment = Перевязанный правый глаз
marking-GauzeShoulderScavExperiment = Перевязанное плечо
marking-GauzeLeftArmScavExperiment = Перевязанная левая рука
marking-GauzeRightArmScavExperiment = Перевязанная правая рука

## Мобы

ent-MobScavExperiment = Урист МакСкав
    .desc = { ent-BaseMobSpeciesOrganic.desc }
    .suffix = { species-name-scav-experiment }, Эксперимент SCAV-1
ent-MobScavExperimentDummy = { ent-MobScavExperiment }
    .desc = { ent-MobScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-MobScavExperimentGhostRole = эксперимент SCAV-1
    .desc = { ent-MobScavExperiment.desc }
    .suffix = { species-name-scav-experiment }, Роль призрака
ent-MobScavExperimentAI = { ent-MobScavExperimentGhostRole }
    .desc = { ent-MobScavExperimentGhostRole.desc }
    .suffix = { species-name-scav-experiment }, AI, Роль призрака

ghost-role-information-scav-experiment-name = { species-name-scav-experiment }
ghost-role-information-scav-experiment-description = Выращенная в лаборатории смесь человека, лисы и крысы. Никто не объяснил, зачем вас создали, так что найдите своё место на станции.

## Спавнеры

ent-SpawnMobScavExperiment = спавнер - { ent-MobScavExperimentAI }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobScavExperimentAI.suffix }
ent-SpawnMobScavExperimentGhostRole = спавнер - { ent-MobScavExperimentGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobScavExperimentGhostRole.suffix }

## Тело

ent-PartScavExperiment = { ent-BasePart }
    .desc = { ent-BasePart.desc }
    .suffix = { species-name-scav-experiment }
ent-ChestScavExperiment = грудная клетка эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-GroinScavExperiment = пах эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-HeadScavExperiment = голова эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-LeftArmScavExperiment = левая рука эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-RightArmScavExperiment = правая рука эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-LeftHandScavExperiment = левая кисть эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-RightHandScavExperiment = правая кисть эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-LeftLegScavExperiment = левая нога эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-RightLegScavExperiment = правая нога эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-LeftFootScavExperiment = левая стопа эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }
ent-RightFootScavExperiment = правая стопа эксперимента SCAV-1
    .desc = { ent-PartScavExperiment.desc }
    .suffix = { species-name-scav-experiment }

ent-OrganScavExperimentStomach = { ent-OrganAnimalStomach }
    .desc = { ent-OrganAnimalStomach.desc }
    .suffix = { species-name-scav-experiment }
ent-OrganScavExperimentLiver = { ent-OrganAnimalLiver }
    .desc = { ent-OrganAnimalLiver.desc }
    .suffix = { species-name-scav-experiment }
ent-OrganScavExperimentHeart = { ent-OrganAnimalHeart }
    .desc = { ent-OrganAnimalHeart.desc }
    .suffix = { species-name-scav-experiment }

## Кровь и мясо

metabolizer-type-scav-experiment = Савианец
reagent-name-yellow-blood = жёлтая кровь
reagent-desc-yellow-blood = Надеюсь, что это горчица.

ent-FoodYellowMeat = сырое жёлтое мясо
    .desc = Кусок сырого жёлтого мяса. О боже...
    .suffix = { species-name-scav-experiment }
ent-FoodYellowMeatCooked = жёлтый стейк
    .desc = Зажаренный кусок жёлтого мяса. Пахнет странно, но знакомо...
    .suffix = { species-name-scav-experiment }
ent-FoodYellowMeatCutlet = сырая жёлтая котлета
    .desc = Котлета из сырого жёлтого мяса. Господи, кто это сделал?
    .suffix = { species-name-scav-experiment }
ent-FoodYellowMeatCutletCooked = жёлтая котлета
    .desc = Приготовленная жёлтая котлета. Требуется немного приправы.
    .suffix = { species-name-scav-experiment }

## Предметы

ent-ScavExperimentCube = кубик эксперимента SCAV-1
    .desc = { ent-MonkeyCube.desc }
    .suffix = { species-name-scav-experiment }

ent-BoxBuildABuddyScavExperiment = { ent-BoxBuildABuddyHuman }
    .desc = Набор для создания приятеля "SCAV-1". В основном запасные части.
    .suffix = { species-name-scav-experiment }
