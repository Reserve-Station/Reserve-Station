# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Orange experiment

## Раса

species-name-orange-experiment = Савианец SCAV-2

## Черты внешности

marking-OrangeExperimentEarsBase = Уши эксперимента SCAV-2
marking-OrangeExperimentTailBase = Хвост эксперимента SCAV-2
marking-OrangeExperimentEyesBase = Глаза эксперимента SCAV-2
marking-OrangeExperimentLowLeftArm = Нижняя левая рука эксперимента SCAV-2
marking-OrangeExperimentLowRightArm = Нижняя правая рука эксперимента SCAV-2
marking-OrangeExperimentLowLeftHand = Нижняя левая кисть эксперимента SCAV-2
marking-OrangeExperimentLowRightHand = Нижняя правая кисть эксперимента SCAV-2
marking-OrangeExperimentLowLeftArmBandaged = Нижняя левая рука эксперимента SCAV-2 (перевязана)

markings-category-LowerLeftArm = Нижняя левая рука
markings-category-LowerRightArm = Нижняя правая рука
markings-category-LowerLeftHand = Нижняя левая кисть
markings-category-LowerRightHand = Нижняя правая кисть

## Мобы

ent-MobOrangeExperiment = Урист МакАпельсин
    .desc = { ent-BaseMobSpeciesOrganic.desc }
    .suffix = { species-name-orange-experiment }, Эксперимент SCAV-2
ent-MobOrangeExperimentDummy = { ent-MobOrangeExperiment }
    .desc = { ent-MobOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-MobOrangeExperimentGhostRole = эксперимент SCAV-2
    .desc = { ent-MobOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }, Роль призрака
ent-MobOrangeExperimentAI = { ent-MobOrangeExperimentGhostRole }
    .desc = { ent-MobOrangeExperimentGhostRole.desc }
    .suffix = { species-name-orange-experiment }, AI, Роль призрака

ghost-role-information-orange-experiment-name = { species-name-orange-experiment }
ghost-role-information-orange-experiment-description = Крупный четырёхрукий собрат SCAV-1. Наивный, но верный, и крепче остальных. Найдите своё место на станции.

## Спавнеры

ent-SpawnMobOrangeExperiment = спавнер - { ent-MobOrangeExperimentAI }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobOrangeExperimentAI.suffix }
ent-SpawnMobOrangeExperimentGhostRole = спавнер - { ent-MobOrangeExperimentGhostRole }
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobOrangeExperimentGhostRole.suffix }

## Тело

ent-PartOrangeExperiment = { ent-BasePart }
    .desc = { ent-BasePart.desc }
    .suffix = { species-name-orange-experiment }
ent-ChestOrangeExperiment = грудная клетка эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-GroinOrangeExperiment = пах эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-HeadOrangeExperiment = голова эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-LeftArmOrangeExperiment = левая рука эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-RightArmOrangeExperiment = правая рука эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-LeftHandOrangeExperiment = левая кисть эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-RightHandOrangeExperiment = правая кисть эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-LeftLegOrangeExperiment = левая нога эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-RightLegOrangeExperiment = правая нога эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-LeftFootOrangeExperiment = левая стопа эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-RightFootOrangeExperiment = правая стопа эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-LowLeftArmOrangeExperiment = нижняя левая рука эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-LowRightArmOrangeExperiment = нижняя правая рука эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-LowLeftHandOrangeExperiment = нижняя левая кисть эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-LowRightHandOrangeExperiment = нижняя правая кисть эксперимента SCAV-2
    .desc = { ent-PartOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }

## Предметы

ent-OrangeExperimentCube = кубик эксперимента SCAV-2
    .desc = { ent-MonkeyCube.desc }
    .suffix = { species-name-orange-experiment }

ent-BoxBuildABuddyOrangeExperiment = { ent-BoxBuildABuddyHuman }
    .desc = Набор для создания приятеля "SCAV-2". В основном запасные части.
    .suffix = { species-name-orange-experiment }

ent-PlushieOrangeExperiment = { ent-PlushieExperiment }
    .desc = Похоже, издатели слегка поленились. Двух рук не хватает.
    .suffix = { ent-BasePlushie.suffix }, { species-name-orange-experiment }
