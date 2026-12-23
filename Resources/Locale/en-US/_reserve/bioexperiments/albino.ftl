# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Albino experiment

## Species

species-name-albino-experiment = Albino

## Markings

marking-AlbinoExperimentEarsBase = Albino Ears
marking-AlbinoExperimentTailBase = Albino Tail
marking-AlbinoExperimentEyesBase = Albino Eyes
marking-AlbinoExperimentTailSmall = Albino Tail (Small)
marking-AlbinoExperimentEarScarRight = Albino Ears (Torn Right)
marking-AlbinoExperimentEarScarLeft = Albino Ears (Torn Left)
marking-AlbinoExperimentScarChestDiagonal = Chest Scar (Diagonal)
marking-AlbinoExperimentScarChestVertical = Chest Scar (Vertical)
marking-AlbinoExperimentScarLeftEye = Left Eye Scar
marking-AlbinoExperimentScarRightEye = Right Eye Scar
marking-GauzeLeftEyeAlbinoExperiment = Left Eye Gauze
marking-GauzeRightEyeAlbinoExperiment = Right Eye Gauze
marking-GauzeShoulderAlbinoExperiment = Shoulder Gauze
marking-GauzeLeftArmAlbinoExperiment = Left Arm Gauze
marking-GauzeRightArmAlbinoExperiment = Right Arm Gauze

## Mobs

ent-MobAlbinoExperiment = Urist McAlbino
    .desc = { ent-BaseMobSpeciesOrganic.desc }
    .suffix = { species-name-albino-experiment }
ent-MobAlbinoExperimentDummy = { ent-MobAlbinoExperiment }
    .desc = { ent-MobAlbinoExperiment.desc }
    .suffix = { species-name-albino-experiment }
ent-MobAlbinoExperimentGhostRole = albino
    .desc = { ent-MobAlbinoExperiment.desc }
    .suffix = Ghost role
ent-MobAlbinoExperimentAI = { ent-MobAlbinoExperimentGhostRole }
    .desc = { ent-MobAlbinoExperimentGhostRole.desc }
    .suffix = AI, Ghost role

ghost-role-information-albino-experiment-name = Albino
ghost-role-information-albino-experiment-description = A pale, frailer cousin of the experiment. You're skittish and anxious, but try to find your place on the station anyway.

## Spawners

ent-SpawnMobAlbinoExperiment = { ent-MobAlbinoExperimentAI } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobAlbinoExperimentAI.suffix }
ent-SpawnMobAlbinoExperimentGhostRole = { ent-MobAlbinoExperimentGhostRole } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobAlbinoExperimentGhostRole.suffix }

## Body

ent-PartAlbinoExperiment = { ent-BasePart }
    .desc = { ent-BasePart.desc }
ent-ChestAlbinoExperiment = albino chest
    .desc = { ent-PartAlbinoExperiment.desc }
ent-GroinAlbinoExperiment = albino groin
    .desc = { ent-PartAlbinoExperiment.desc }
ent-HeadAlbinoExperiment = albino head
    .desc = { ent-PartAlbinoExperiment.desc }
ent-LeftArmAlbinoExperiment = left albino arm
    .desc = { ent-PartAlbinoExperiment.desc }
ent-RightArmAlbinoExperiment = right albino arm
    .desc = { ent-PartAlbinoExperiment.desc }
ent-LeftHandAlbinoExperiment = left albino hand
    .desc = { ent-PartAlbinoExperiment.desc }
ent-RightHandAlbinoExperiment = right albino hand
    .desc = { ent-PartAlbinoExperiment.desc }
ent-LeftLegAlbinoExperiment = left albino leg
    .desc = { ent-PartAlbinoExperiment.desc }
ent-RightLegAlbinoExperiment = right albino leg
    .desc = { ent-PartAlbinoExperiment.desc }
ent-LeftFootAlbinoExperiment = left albino foot
    .desc = { ent-PartAlbinoExperiment.desc }
ent-RightFootAlbinoExperiment = right albino foot
    .desc = { ent-PartAlbinoExperiment.desc }

## Items

ent-AlbinoExperimentCube = albino cube
    .desc = { ent-MonkeyCube.desc }

ent-BoxBuildABuddyAlbinoExperiment = Build-a-Buddy kit
    .desc = "Albie the Albino" Build-a-Buddy kit. Mostly spare parts.
    .suffix = { species-name-albino-experiment }

ent-PlushieAlbinoExperiment = albino plushie
    .desc = A white version of the experiment plushie.
