terminator-round-end-agent-name = nt-800

objective-issuer-susnet = [color=#d64119]Susnet[/color]

terminator-role-greeting =
    You are the exterminator, a relentless assassin sent into the past to secure our future.
    We need you to eliminate {$target}, {$job}.
    Use any means at your disposal to complete the mission.
    Glory to Cybersun.

terminator-role-briefing = Kill the assigned target at all costs, then shut down.

terminator-endoskeleton-gib-popup = All the battered flesh falls apart, revealing a titanium endoskeleton!
terminator-endoskeleton-burn-popup = The seared flesh is burned to a crisp, revealing a titanium endoskeleton!

objective-terminate-title = Terminate {$targetName}, {CAPITALIZE($job)}

roles-antag-terminator-name = Exterminator
roles-antag-terminator-objective = Eliminate your assigned target, then shut down.
role-subtype-terminator = Exterminator
ghost-role-information-exterminator-name = Exterminator
ghost-role-information-exterminator-description = An infiltrator android sent to eliminate a specific target and shut down after completing its mission.
species-name-terminator = Exterminator
ent-MobHumanTerminator = exterminator
    .desc = { ent-MobHuman.desc }
ent-MobTerminatorEndoskeleton = NT-800 "exterminator" endoskeleton
    .desc = The inner powerhouse of Susnet's infiltrator androids. Ridiculously hard alloy on the inside, unassuming flesh on the outside.
ent-TerminateObjective = Terminate the target
    .desc = Follow your programming and terminate the target.
ent-ShutDownObjective = Shut down
    .desc = Once the mission is complete, die to prevent our technology from being stolen.
ent-SpawnPointGhostTerminator = exterminator spawn point
ent-MindRoleTerminator = Exterminator role
ent-TerminatorSpawn = exterminator event
ent-GroinTerminator = NT-800 pelvis
    .desc = { ent-BasePartInorganic.desc }

admin-smite-exterminator-name = Terminate
admin-smite-exterminator-prompt = I'll be back.
admin-smite-exterminator-description = Creates an exterminator ghost role targeting this character.
ghost-role-information-exterminator-rules = You are an antagonist and may kill anyone that tries to stop you, but killing the target is always your top priority.

ent-PartTerminator = NT-800 body part
    .desc = { ent-BasePartInorganic.desc }

ent-TorsoTerminator = NT-800 torso
    .desc = { ent-BasePartInorganic.desc }

ent-HeadTerminator = NT-800 skull
    .desc = Its red eyes have powered down... for now.

ent-LeftArmTerminator = left NT-800 arm
    .desc = { ent-BasePartInorganic.desc }

ent-RightArmTerminator = right NT-800 arm
    .desc = { ent-BasePartInorganic.desc }

ent-LeftHandTerminator = left NT-800 hand
    .desc = { ent-BasePartInorganic.desc }

ent-RightHandTerminator = right NT-800 hand
    .desc = { ent-BasePartInorganic.desc }

ent-LeftLegTerminator = left NT-800 leg
    .desc = { ent-BasePartInorganic.desc }

ent-RightLegTerminator = right NT-800 leg
    .desc = { ent-BasePartInorganic.desc }

ent-LeftFootTerminator = left NT-800 foot
    .desc = { ent-BasePartInorganic.desc }

ent-RightFootTerminator = right NT-800 foot
    .desc = { ent-BasePartInorganic.desc }
