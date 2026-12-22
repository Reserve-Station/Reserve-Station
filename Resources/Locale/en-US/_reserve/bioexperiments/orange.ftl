# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Orange experiment

## Species

species-name-orange-experiment = Orange

## Markings

marking-OrangeExperimentEarsBase = Orange Ears
marking-OrangeExperimentTailBase = Orange Tail
marking-OrangeExperimentEyesBase = Orange Eyes
marking-OrangeExperimentLowLeftArm = Orange Lower Left Arm
marking-OrangeExperimentLowRightArm = Orange Lower Right Arm
marking-OrangeExperimentLowLeftHand = Orange Lower Left Hand
marking-OrangeExperimentLowRightHand = Orange Lower Right Hand
marking-OrangeExperimentLowLeftArmBandaged = Orange Lower Left Arm (Bandaged)

markings-category-LowerLeftArm = Lower Left Arm
markings-category-LowerRightArm = Lower Right Arm
markings-category-LowerLeftHand = Lower Left Hand
markings-category-LowerRightHand = Lower Right Hand

## Mobs

ent-MobOrangeExperiment = Urist McOrange
    .desc = { ent-BaseMobSpeciesOrganic.desc }
    .suffix = { species-name-orange-experiment }
ent-MobOrangeExperimentDummy = { ent-MobOrangeExperiment }
    .desc = { ent-MobOrangeExperiment.desc }
    .suffix = { species-name-orange-experiment }
ent-MobOrangeExperimentGhostRole = orange
    .desc = { ent-MobOrangeExperiment.desc }
    .suffix = Ghost role
ent-MobOrangeExperimentAI = { ent-MobOrangeExperimentGhostRole }
    .desc = { ent-MobOrangeExperimentGhostRole.desc }
    .suffix = AI, Ghost role

ghost-role-information-orange-experiment-name = Orange
ghost-role-information-orange-experiment-description = A big, four-armed cousin of the experiment. Naive but loyal, and tougher than the rest. Find your place on the station.

## Spawners

ent-SpawnMobOrangeExperiment = { ent-MobOrangeExperimentAI } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobOrangeExperimentAI.suffix }
ent-SpawnMobOrangeExperimentGhostRole = { ent-MobOrangeExperimentGhostRole } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobOrangeExperimentGhostRole.suffix }

## Body

ent-PartOrangeExperiment = { ent-BasePart }
    .desc = { ent-BasePart.desc }
ent-ChestOrangeExperiment = orange chest
    .desc = { ent-PartOrangeExperiment.desc }
ent-GroinOrangeExperiment = orange groin
    .desc = { ent-PartOrangeExperiment.desc }
ent-HeadOrangeExperiment = orange head
    .desc = { ent-PartOrangeExperiment.desc }
ent-LeftArmOrangeExperiment = left orange arm
    .desc = { ent-PartOrangeExperiment.desc }
ent-RightArmOrangeExperiment = right orange arm
    .desc = { ent-PartOrangeExperiment.desc }
ent-LeftHandOrangeExperiment = left orange hand
    .desc = { ent-PartOrangeExperiment.desc }
ent-RightHandOrangeExperiment = right orange hand
    .desc = { ent-PartOrangeExperiment.desc }
ent-LeftLegOrangeExperiment = left orange leg
    .desc = { ent-PartOrangeExperiment.desc }
ent-RightLegOrangeExperiment = right orange leg
    .desc = { ent-PartOrangeExperiment.desc }
ent-LeftFootOrangeExperiment = left orange foot
    .desc = { ent-PartOrangeExperiment.desc }
ent-RightFootOrangeExperiment = right orange foot
    .desc = { ent-PartOrangeExperiment.desc }
ent-LowLeftArmOrangeExperiment = lower left orange arm
    .desc = { ent-PartOrangeExperiment.desc }
ent-LowRightArmOrangeExperiment = lower right orange arm
    .desc = { ent-PartOrangeExperiment.desc }
ent-LowLeftHandOrangeExperiment = lower left orange hand
    .desc = { ent-PartOrangeExperiment.desc }
ent-LowRightHandOrangeExperiment = lower right orange hand
    .desc = { ent-PartOrangeExperiment.desc }

## Items

ent-OrangeExperimentCube = orange cube
    .desc = { ent-MonkeyCube.desc }

ent-BoxBuildABuddyOrangeExperiment = Build-a-Buddy kit
    .desc = "Orrie the Orange" Build-a-Buddy kit. Mostly spare parts.
    .suffix = { species-name-orange-experiment }

ent-PlushieOrangeExperiment = orange plushie
    .desc = Seems like publishers were a bit lazy. It's missing two more arms.
