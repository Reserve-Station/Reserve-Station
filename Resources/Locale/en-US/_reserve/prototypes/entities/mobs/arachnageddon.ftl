# SPDX-FileCopyrightText: Made by Ceterai on GitHub.
#
# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Arachnageddon

ent-MobSmallSpider = tiny spider
    .desc = Tiny, but scary.
    .suffix = Halloween, Arachnageddon, AI
ent-MobSmallSpiderAngry = { ent-MobSmallSpider }
    .desc = A tiny, hostile spider.
    .suffix = Halloween, Arachnageddon, Evil, AI

ent-MobBloodmotherSpider = bloodmother
    .desc = A crimson tarantula that spins bloody webs.
    .suffix = Halloween, Arachnageddon, AI
ent-MobBloodmotherSpiderAngry = { ent-MobBloodmotherSpider }
    .desc = { ent-MobBloodmotherSpider.desc }
    .suffix = Halloween, Arachnageddon, Evil, AI

ent-MobBrutemotherSpider = brutemother
    .desc = It is coming.
    .suffix = Halloween, Arachnageddon, AI
ent-MobBrutemotherSpiderAngry = { ent-MobBrutemotherSpider }
    .desc = { ent-MobBrutemotherSpider.desc }
    .suffix = Halloween, Arachnageddon, Evil, AI

ent-MobXenorantulaSpider = xenorantula
    .desc = What even is this?..
    .suffix = Halloween, Arachnageddon, AI
ent-MobXenorantulaSpiderAngry = { ent-MobXenorantulaSpider }
    .desc = { ent-MobXenorantulaSpider.desc }
    .suffix = Halloween, Arachnageddon, Evil, AI

ent-SpiderWebBlood = bloody spider web
    .desc = A blood-red web filled with you-know-what.
    .suffix = Halloween, Arachnageddon, Bloodmother, AI
ent-SpiderWebXeno = xeno web
    .desc = A xenorantula web that leaves a puddle of acid when destroyed.
    .suffix = Halloween, Arachnageddon, Xenorantula, AI

ent-MobChamelespider = chamelespider
    .desc = Its carapace takes on the colour of the rocks around it. You won't see it until it's already on you.
    .suffix = Arachnageddon, Lavaland, Angry, Evil, AI

ent-MobBlackDeathSpider = Black Death
    .desc = A colossal monster. Unfortunately, incredibly aggressive. And prolific.
    .suffix = Halloween, Arachnageddon, Angry, Evil, Boss, AI

ent-ActionSpawnTinyAngrySpider = Summon tiny spider
    .desc = Summon a tiny angry spider to fight alongside you.

ghost-role-information-black-death-name = The Black Death
ghost-role-information-black-death-description = Devour the station's inhabitants and unleash a swarm of spiders.
ghost-role-information-black-death-rules = You are a [color={role-type-team-antagonist-color}][bold]{role-type-team-antagonist-name}[/bold][/color]. Hunt the crew and cause chaos.

ent-MobArachnidWeb = web knight
    .desc = A spider in web armor that wove it themselves.
    .suffix = Halloween, Arachnageddon, Admeme
ent-MobArachnidWebHostile = { ent-MobArachnidWeb }
    .desc = { ent-MobArachnidWeb.desc }
    .suffix = { ent-MobArachnidWeb.suffix }, Evil, AI

ghost-role-information-arachnageddon-arachnid-name = Web Knight
ghost-role-information-arachnageddon-arachnid-description = You wove your own web armor. Unfortunately, its durability leaves much to be desired...
ghost-role-information-arachnageddon-arachnid-rules = You are a free agent. You are not required to follow orders or attack anyone.

ent-MobArachnidRich = rich arachnid
    .desc = In fact, they just have pink silk.
    .suffix = Halloween, Arachnageddon, Admeme

ghost-role-information-arachnageddon-arachnid-rich-name = Rich Arachnid
ghost-role-information-arachnageddon-arachnid-rich-description = You love luxury and wealth. Your pockets are full of money, and your silk is pink.

ent-MobArachnidAncient = predecessor
    .desc = An ancient guardian with incredible strength.
    .suffix = Halloween, Arachnageddon, Admeme, Lavaland
ent-MobArachnidAncientHostile = { ent-MobArachnidAncient }
    .desc = { ent-MobArachnidAncient.desc }
    .suffix = { ent-MobArachnidAncient.suffix }, Evil, AI

ghost-role-information-arachnageddon-arachnid-ancient-name = Predecessor
ghost-role-information-arachnageddon-arachnid-ancient-description = You are an ancient guardian with incredible strength. Your task is to protect Lavaland.

ent-ClothingOuterWebCocoon = web cocoon
    .desc = Tight wrapping of spider silk. Getting someone out of it takes a while.
    .suffix = Halloween, Arachnageddon, Butcherable
ent-MobSkeletonCocoonVictim = { ent-ClothingOuterWebCocoon }
    .desc = { ent-MobSkeletonPerson.desc }
    .suffix = Halloween, Arachnageddon, Cocoon victim

ent-SpawnMobSmallSpider = { ent-MobSmallSpider } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon
ent-SpawnMobSmallSpiderAngry = { ent-MobSmallSpiderAngry } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon, Evil
ent-SpawnMobBloodmotherSpider = { ent-MobBloodmotherSpider } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon
ent-SpawnMobBloodmotherSpiderAngry = { ent-MobBloodmotherSpiderAngry } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon, Evil
ent-SpawnMobBrutemotherSpider = { ent-MobBrutemotherSpider } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon
ent-SpawnMobBrutemotherSpiderAngry = { ent-MobBrutemotherSpiderAngry } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon, Evil
ent-SpawnMobXenorantulaSpider = { ent-MobXenorantulaSpider } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon
ent-SpawnMobXenorantulaSpiderAngry = { ent-MobXenorantulaSpiderAngry } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon, Evil
ent-SpawnMobChamelespider = { ent-MobChamelespider } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon, Lavaland, Angry, Evil
ent-SpawnMobBlackDeathSpider = { ent-MobBlackDeathSpider } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon, Angry, Evil, Boss
ent-SpawnMobGiantSpiderRandom = random giant spider spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon, Angry, Tarantula, Bloodmother, Brutemother, Xenorantula, Chamelespider, Clown, Space
ent-SpawnMobSkeletonCocoonVictim = { ent-MobSkeletonCocoonVictim } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = Halloween, Arachnageddon
ent-SpawnMobArachnidWeb = { ent-MobArachnidWeb } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidWeb.suffix }
ent-SpawnMobArachnidWebHostile = { ent-MobArachnidWebHostile } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidWebHostile.suffix }
ent-SpawnMobArachnidRich = { ent-MobArachnidRich } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidRich.suffix }
ent-SpawnMobArachnidAncient = { ent-MobArachnidAncient } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidAncient.suffix }
ent-SpawnMobArachnidAncientHostile = { ent-MobArachnidAncientHostile } spawner
    .desc = { ent-MarkerBase.desc }
    .suffix = { ent-MobArachnidAncientHostile.suffix }
