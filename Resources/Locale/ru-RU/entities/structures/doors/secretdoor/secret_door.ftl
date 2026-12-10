ent-BaseSecretDoor = обычная стена
    .desc = Удерживает воздух внутри, а ассистентов снаружи.
    .suffix = Потайная дверь
ent-BaseSecretDoorAssembly = каркас потайной двери
    .desc = Он открывается, он закрывается, и он может вас раздавить.
ent-SolidSecretDoor = обычная стена
    .desc = { ent-BaseSecretDoor.desc }
    .suffix = { ent-BaseSecretDoor.suffix }

ent-BaseReinforcedSecretDoor = { ent-WallReinforced }
    .desc = { ent-WallReinforced.desc }
    .suffix = { ent-BaseSecretDoor.suffix }
ent-ReinforcedSecretDoorAssembly = { ent-BaseSecretDoorAssembly }
    .desc = { ent-BaseSecretDoorAssembly.desc }
    .suffix = { ent-WallReinforced }
ent-ReinforcedSecretDoor = { ent-WallReinforced }
    .desc = { ent-WallReinforced.desc }
    .suffix = { ent-BaseSecretDoor.suffix }
