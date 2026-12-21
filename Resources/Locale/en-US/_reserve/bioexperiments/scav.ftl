# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Scav experiment

## Species

species-name-speciman = Experiment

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

## Markings

marking-SpecimanEarsBase = Experiment Ears
marking-SpecimanTailBase = Experiment Tail
marking-SpecimanEyesBase = Experiment Eyes
marking-SpecimanTailSmall = Experiment Tail (Small)
marking-SpecimanEarScarRight = Experiment Ears (Torn Right)
marking-SpecimanEarScarLeft = Experiment Ears (Torn Left)
marking-SpecimanScarChestDiagonal = Chest Scar (Diagonal)
marking-SpecimanScarChestVertical = Chest Scar (Vertical)
marking-SpecimanScarLeftEye = Left Eye Scar
marking-SpecimanScarRightEye = Right Eye Scar
marking-GauzeLeftEyeSpeciman = Left Eye Gauze
marking-GauzeRightEyeSpeciman = Right Eye Gauze
marking-GauzeShoulderSpeciman = Shoulder Gauze
marking-GauzeLeftArmSpeciman = Left Arm Gauze
marking-GauzeRightArmSpeciman = Right Arm Gauze

## Mobs

ent-MobSpeciman = Urist McExperiment
    .desc = { ent-BaseMobSpeciesOrganic.desc }
ent-MobSpecimanDummy = { ent-MobSpeciman }
    .desc = { ent-MobSpeciman.desc }
ent-MobSpecimanGhostRole = experiment
    .desc = { ent-MobSpeciman.desc }
    .suffix = Ghost role
ent-MobSpecimanAI = { ent-MobSpecimanGhostRole }
    .desc = { ent-MobSpecimanGhostRole.desc }
    .suffix = AI, Ghost role

ghost-role-information-speciman-name = Experiment
ghost-role-information-speciman-description = A lab-grown mix of human, fox and rat. Nobody told you what you were made for, so find your place on the station.

## Spawners

ent-SpawnMobSpeciman = { ent-MobSpecimanAI } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSpecimanAI.suffix }
ent-SpawnMobSpecimanGhostRole = { ent-MobSpecimanGhostRole } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobSpecimanGhostRole.suffix }

## Body

ent-PartSpeciman = { ent-BasePart }
    .desc = { ent-BasePart.desc }
ent-ChestSpeciman = experiment chest
    .desc = { ent-PartSpeciman.desc }
ent-GroinSpeciman = experiment groin
    .desc = { ent-PartSpeciman.desc }
ent-HeadSpeciman = experiment head
    .desc = { ent-PartSpeciman.desc }
ent-LeftArmSpeciman = left experiment arm
    .desc = { ent-PartSpeciman.desc }
ent-RightArmSpeciman = right experiment arm
    .desc = { ent-PartSpeciman.desc }
ent-LeftHandSpeciman = left experiment hand
    .desc = { ent-PartSpeciman.desc }
ent-RightHandSpeciman = right experiment hand
    .desc = { ent-PartSpeciman.desc }
ent-LeftLegSpeciman = left experiment leg
    .desc = { ent-PartSpeciman.desc }
ent-RightLegSpeciman = right experiment leg
    .desc = { ent-PartSpeciman.desc }
ent-LeftFootSpeciman = left experiment foot
    .desc = { ent-PartSpeciman.desc }
ent-RightFootSpeciman = right experiment foot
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

## Blood and meat

metabolizer-type-speciman = Experiment
reagent-name-yellow-blood = yellow blood
reagent-desc-yellow-blood = I hope this is mustard.

ent-FoodYellowMeat = raw yellow meat
    .desc = A slab of raw yellow meat. Oh god...
    .suffix = { species-name-speciman }
ent-FoodYellowMeatCooked = yellow steak
    .desc = A cooked slab of yellow meat. Smells strange, yet familiar...
    .suffix = { species-name-speciman }
ent-FoodYellowMeatCutlet = raw yellow cutlet
    .desc = A cutlet of raw yellow meat. Lord, who did this?
    .suffix = { species-name-speciman }
ent-FoodYellowMeatCutletCooked = yellow cutlet
    .desc = A cooked yellow cutlet. Needs some seasoning.
    .suffix = { species-name-speciman }

## Items

ent-SpecimanCube = experiment cube
    .desc = { ent-MonkeyCube.desc }

ent-BoxBuildABuddySpeciman = Build-a-Buddy kit
    .desc = "Expie the Experiment" Build-a-Buddy kit. Mostly spare parts.
    .suffix = { species-name-speciman }
ent-CrateScienceBuildABuddySpeciman = Build-a-Buddy kit crate
    .desc = Contains an "Expie the Experiment" Build-a-Buddy kit. Requires Science access to open.
