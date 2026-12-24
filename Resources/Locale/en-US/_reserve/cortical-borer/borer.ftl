alerts-borer-chemical-name = Chemicals
alerts-borer-chemical-desc = Chemicals made in your body, used for your abilities.

chat-manager-entity-say-direct-wrap-message = [BubbleHeader][bold][Name]{ $entityName }[/Name][/bold][/BubbleHeader], [font="MonospaceBold" size=17][color=purple]"[BubbleContent]{ $message }[/BubbleContent]"[/color][/font]

collective-mind-cortical-borer = Cortical Borer Hivemind


## Infest Messages
cortical-borer-has-host = You already have a host.
cortical-borer-host-already-infested = {THE($target)} is already infested.
cortical-borer-invalid-host = {THE($target)} is not a valid host.
cortical-borer-face-covered = {THE($target)}'s face is covered.
cortical-borer-headless = {THE($target)} does not have a head!
cortical-borer-start-infest = You begin to crawl into {THE($target)}.

## Generic messages
cortical-borer-no-host = You do not have a host.
cortical-borer-dead-host = Your host is dead.
cortical-borer-not-enough-chem = You do not have enough chemicals.
cortical-borer-not-enough-chem-storage = You cannot hold enough chemicals.
cortical-borer-sugar-block = You taste something sweet.

## Control messages
cortical-borer-already-control = You are already controlling your host.
cortical-borer-vomit = {$name} vomits out a {$egg}!
cortical-borer-lost-control = You lose control of your body!

## UI
cortical-borer-dispenser-window-cost = {$cost} chemicals
cortical-borer-ghostrole-name = Cortical Borer
cortical-borer-ghostrole-desc = A space worm with the sole purpose in life to enter peoples heads and lay its eggs.

## Examine Text
cortical-borer-infested-examine = [color=#d842fc]Movements look extremely unnatural...[/color]

infested-control-examined = You have [color=#d842fc]{$timeremaining}[/color] seconds left controlling this body.
cortical-borer-self-examine = You have [color=#d842fc]{$chempoints}[/color] chemicals.

guide-entry-cortical-borer = Cortical Borer

uplink-cortical-borer-egg-name = Cortical Borer Egg
uplink-cortical-borer-egg-desc = Egg with parasite that can become your worst friend or best enemy, the parasite is able to inject useful and not so useful chemicals into the host. Submission is not guaranteed.

surgery-popup-step-SurgeryStepRemoveCorticalBorer = {$user} is removing the Cortical Borer from {$target}'s {$part}!

ent-MobCorticalBorer = cortical borer
    .desc = A worm that burrows into brains.
ent-CorticalBorerEgg = cortical borer egg
    .desc = A wet, soft egg containing a parasite.
ent-SpawnPointGhostCorticalBorer = ghost role spawn point
    .desc = A cortical borer spawn marker.
    .suffix = cortical borer
ent-ActionCorticalBorerChemMenu = Chemicals
    .desc = Open the chemicals menu.
ent-ActionCorticalBorerInfest = Infest
    .desc = Burrow into a host with a bloodstream.
ent-ActionCorticalBorerEject = Eject Host
    .desc = Leave your host.
ent-ActionCheckBlood = Check Blood
    .desc = Analyze the health and bloodstream of your host.
ent-ActionControlHost = Take Control
    .desc = Take full control of your host for 40 seconds on awake hosts. Costs 150 chemicals.
ent-ActionEndControlHost = Relinquish Control
    .desc = Give up control of the host early.
ent-ActionLayEggHost = Lay Egg
    .desc = Force your host to vomit an egg. Costs 50 chemicals.
ent-SurgeryCorticalBorerRemoval = Remove cortical borer
    .desc = Remove the infestation from the brain.
ent-SurgeryStepRemoveCorticalBorer = Remove cortical borer
ent-CorticalBorerProtection = protected from cortical borer
cortical-borer-dispenser-title = Secrete chemicals
cortical-borer-dispenser-points = Chemicals: {$amount}/{$max}
cortical-borer-dispenser-denied = You cannot secrete chemicals right now.

ent-BorerSpawn = Cortical borer
    .desc = { ent-BaseGameRule.desc }
cortical-borer-ghostrole-rules = You are a [color={ role-type-solo-antagonist-color }][bold]{ role-type-solo-antagonist-name }[/bold][/color]. Choose a host, preserve your brood, and stay alive long enough to leave offspring.
