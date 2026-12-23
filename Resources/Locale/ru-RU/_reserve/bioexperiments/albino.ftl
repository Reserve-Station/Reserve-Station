# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Albino experiment

## Раса

species-name-albino-experiment = Савианец SCAV-1A

## Черты внешности

marking-AlbinoExperimentEarsBase = Уши эксперимента SCAV-1A
marking-AlbinoExperimentTailBase = Хвост эксперимента SCAV-1A
marking-AlbinoExperimentEyesBase = Глаза эксперимента SCAV-1A
marking-AlbinoExperimentTailSmall = Хвост эксперимента SCAV-1A (маленький)
marking-AlbinoExperimentEarScarRight = Уши эксперимента SCAV-1A (надорвано правое)
marking-AlbinoExperimentEarScarLeft = Уши эксперимента SCAV-1A (надорвано левое)
marking-AlbinoExperimentScarChestDiagonal = Диагональный шрам на груди
marking-AlbinoExperimentScarChestVertical = Вертикальный шрам на груди
marking-AlbinoExperimentScarLeftEye = Шрам на левом глазу
marking-AlbinoExperimentScarRightEye = Шрам на правом глазу
marking-GauzeLeftEyeAlbinoExperiment = Перевязанный левый глаз
marking-GauzeRightEyeAlbinoExperiment = Перевязанный правый глаз
marking-GauzeShoulderAlbinoExperiment = Перевязанное плечо
marking-GauzeLeftArmAlbinoExperiment = Перевязанная левая рука
marking-GauzeRightArmAlbinoExperiment = Перевязанная правая рука

## Мобы

ent-MobAlbinoExperiment = Урист МакБеляш
    .desc = { ent-BaseMobSpeciesOrganic.desc }
    .suffix = { species-name-albino-experiment }, Эксперимент SCAV-1A
ent-MobAlbinoExperimentDummy = { ent-MobAlbinoExperiment }
    .desc = { ent-MobAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-MobAlbinoExperimentGhostRole = эксперимент SCAV-1A
    .desc = { ent-MobAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }, Роль призрака
ent-MobAlbinoExperimentAI = { ent-MobAlbinoExperimentGhostRole }
    .desc = { ent-MobAlbinoExperimentGhostRole.desc }
    .suffix = { species-name-albino-experiment }, AI, Роль призрака

ghost-role-information-albino-experiment-name = { species-name-albino-experiment }
ghost-role-information-albino-experiment-description = Бледный и более хрупкий собрат SCAV-1. Вы пугливы и тревожны, но всё же попробуйте найти своё место на станции.

## Спавнеры

ent-SpawnMobAlbinoExperiment = спавнер - { ent-MobAlbinoExperimentAI }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobAlbinoExperimentAI.suffix }
ent-SpawnMobAlbinoExperimentGhostRole = спавнер - { ent-MobAlbinoExperimentGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobAlbinoExperimentGhostRole.suffix }

## Тело

ent-PartAlbinoExperiment = { ent-BasePart }
    .desc = { ent-BasePart.desc }
    .suffix = { species-name-albino-experiment }
ent-ChestAlbinoExperiment = грудная клетка эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-GroinAlbinoExperiment = пах эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-HeadAlbinoExperiment = голова эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-LeftArmAlbinoExperiment = левая рука эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-RightArmAlbinoExperiment = правая рука эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-LeftHandAlbinoExperiment = левая кисть эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-RightHandAlbinoExperiment = правая кисть эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-LeftLegAlbinoExperiment = левая нога эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-RightLegAlbinoExperiment = правая нога эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-LeftFootAlbinoExperiment = левая стопа эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-RightFootAlbinoExperiment = правая стопа эксперимента SCAV-1A
    .desc = { ent-PartAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }

## Предметы

ent-AlbinoExperimentCube = кубик эксперимента SCAV-1A
    .desc = { ent-MonkeyCube.desc }
    .suffix = { species-name-albino-experiment }

ent-BoxBuildABuddyAlbinoExperiment = { ent-BoxBuildABuddyHuman }
    .desc = Набор для создания приятеля "SCAV-1A". В основном запасные части.
    .suffix = { species-name-albino-experiment }

ent-PlushieAlbinoExperiment = { ent-PlushieExperiment }
    .desc = Белая версия плюшевого эксперимента SCAV-1.
    .suffix = { ent-BasePlushie.suffix }, { species-name-albino-experiment }
