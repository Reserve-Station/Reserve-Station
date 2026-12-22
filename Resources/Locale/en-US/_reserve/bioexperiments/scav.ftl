# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Scav experiment

## Species

species-name-scav-experiment = Experiment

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

## Markings

marking-ScavExperimentEarsBase = Experiment Ears
marking-ScavExperimentTailBase = Experiment Tail
marking-ScavExperimentEyesBase = Experiment Eyes
marking-ScavExperimentTailSmall = Experiment Tail (Small)
marking-ScavExperimentEarScarRight = Experiment Ears (Torn Right)
marking-ScavExperimentEarScarLeft = Experiment Ears (Torn Left)
marking-ScavExperimentScarChestDiagonal = Chest Scar (Diagonal)
marking-ScavExperimentScarChestVertical = Chest Scar (Vertical)
marking-ScavExperimentScarLeftEye = Left Eye Scar
marking-ScavExperimentScarRightEye = Right Eye Scar
marking-GauzeLeftEyeScavExperiment = Left Eye Gauze
marking-GauzeRightEyeScavExperiment = Right Eye Gauze
marking-GauzeShoulderScavExperiment = Shoulder Gauze
marking-GauzeLeftArmScavExperiment = Left Arm Gauze
marking-GauzeRightArmScavExperiment = Right Arm Gauze

## Mobs

ent-MobScavExperiment = Urist McExperiment
    .desc = { ent-BaseMobSpeciesOrganic.desc }
ent-MobScavExperimentDummy = { ent-MobScavExperiment }
    .desc = { ent-MobScavExperiment.desc }
ent-MobScavExperimentGhostRole = experiment
    .desc = { ent-MobScavExperiment.desc }
    .suffix = Ghost role
ent-MobScavExperimentAI = { ent-MobScavExperimentGhostRole }
    .desc = { ent-MobScavExperimentGhostRole.desc }
    .suffix = AI, Ghost role

ghost-role-information-scav-experiment-name = Experiment
ghost-role-information-scav-experiment-description = A lab-grown mix of human, fox and rat. Nobody told you what you were made for, so find your place on the station.

## Spawners

ent-SpawnMobScavExperiment = { ent-MobScavExperimentAI } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobScavExperimentAI.suffix }
ent-SpawnMobScavExperimentGhostRole = { ent-MobScavExperimentGhostRole } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobScavExperimentGhostRole.suffix }

## Body

ent-PartScavExperiment = { ent-BasePart }
    .desc = { ent-BasePart.desc }
ent-ChestScavExperiment = experiment chest
    .desc = { ent-PartScavExperiment.desc }
ent-GroinScavExperiment = experiment groin
    .desc = { ent-PartScavExperiment.desc }
ent-HeadScavExperiment = experiment head
    .desc = { ent-PartScavExperiment.desc }
ent-LeftArmScavExperiment = left experiment arm
    .desc = { ent-PartScavExperiment.desc }
ent-RightArmScavExperiment = right experiment arm
    .desc = { ent-PartScavExperiment.desc }
ent-LeftHandScavExperiment = left experiment hand
    .desc = { ent-PartScavExperiment.desc }
ent-RightHandScavExperiment = right experiment hand
    .desc = { ent-PartScavExperiment.desc }
ent-LeftLegScavExperiment = left experiment leg
    .desc = { ent-PartScavExperiment.desc }
ent-RightLegScavExperiment = right experiment leg
    .desc = { ent-PartScavExperiment.desc }
ent-LeftFootScavExperiment = left experiment foot
    .desc = { ent-PartScavExperiment.desc }
ent-RightFootScavExperiment = right experiment foot
    .desc = { ent-PartScavExperiment.desc }

ent-OrganScavExperimentStomach = { ent-OrganAnimalStomach }
    .desc = { ent-OrganAnimalStomach.desc }
    .suffix = { species-name-scav-experiment }
ent-OrganScavExperimentLiver = { ent-OrganAnimalLiver }
    .desc = { ent-OrganAnimalLiver.desc }
    .suffix = { species-name-scav-experiment }
ent-OrganScavExperimentHeart = { ent-OrganAnimalHeart }
    .desc = { ent-OrganAnimalHeart.desc }
    .suffix = { species-name-scav-experiment }

## Blood and meat

metabolizer-type-scav-experiment = Experiment
reagent-name-yellow-blood = yellow blood
reagent-desc-yellow-blood = I hope this is mustard.

ent-FoodYellowMeat = raw yellow meat
    .desc = A slab of raw yellow meat. Oh god...
    .suffix = { species-name-scav-experiment }
ent-FoodYellowMeatCooked = yellow steak
    .desc = A cooked slab of yellow meat. Smells strange, yet familiar...
    .suffix = { species-name-scav-experiment }
ent-FoodYellowMeatCutlet = raw yellow cutlet
    .desc = A cutlet of raw yellow meat. Lord, who did this?
    .suffix = { species-name-scav-experiment }
ent-FoodYellowMeatCutletCooked = yellow cutlet
    .desc = A cooked yellow cutlet. Needs some seasoning.
    .suffix = { species-name-scav-experiment }

## Items

ent-ScavExperimentCube = experiment cube
    .desc = { ent-MonkeyCube.desc }

ent-BoxBuildABuddyScavExperiment = Build-a-Buddy kit
    .desc = "Expie the Experiment" Build-a-Buddy kit. Mostly spare parts.
    .suffix = { species-name-scav-experiment }
