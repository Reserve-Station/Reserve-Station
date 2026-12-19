# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Vox Raiders

# Game Mode

voxraiders-title = Воксы-налётчики
voxraiders-description = На станцию летит отряд воксов, намеревающихся украсть ценности станции.
roles-antag-vox-raiders-commander-name = Командир воксов-налётчиков
roles-antag-vox-raiders-commander-objective = Возглавьте отряд в похищении целей.
roles-antag-vox-raiders-operative-name = Вокс-налётчик
roles-antag-vox-raiders-operative-objective = Похитьте все целевые предметы.
vox-raiders-success = Воксы-налётчики [color=green]справились[/color] со своими целями.
vox-raiders-fail = Воксы-налётчики [color=red]не справились[/color] со своими целями.
vox-raiders-objectives = Цели:
vox-raiders-map-name = Убежище воксов
ent-VoxRaiders = Воксы-рейдеры
    .desc = { ent-BaseGameRule.desc }

# Roles

ent-MindRoleVoxRaiders = Роль вокса-рейдера
    .desc = { ent-BaseMindRoleAntag.desc }
ent-MindRoleVoxRaidersCommander = Роль командира воксов-рейдеров
    .desc = { ent-MindRoleVoxRaiders.desc }
ent-SpawnPointVoxRaidersCommander = { ent-BaseAntagSpawner }
    .desc = { ent-BaseAntagSpawner.desc }
    .suffix = Воксы-рейдеры, Командир
ent-SpawnPointVoxRaidersOperative = { ent-BaseAntagSpawner }
    .desc = { ent-BaseAntagSpawner.desc }
    .suffix = Воксы-рейдеры, Оперативник

# Objectives

ent-BaseVoxRaidersObjective = { ent-BaseObjective }
    .desc = { ent-BaseObjective.desc }
ent-VoxRaidersSurviveObjective = Выжить.
    .desc = Все члены отряда должны выжить. Не оставляйте своих позади.
ent-CaptainGunExtractObjective = { ent-BaseVoxRaidersObjective }
    .desc = { ent-BaseVoxRaidersObjective.desc }
ent-HandTeleporterExtractObjective = { ent-BaseVoxRaidersObjective }
    .desc = { ent-BaseVoxRaidersObjective.desc }

# Radio

chat-radio-vox-raiders = Рейдерский
ent-EncryptionKeyVoxRaiders = рейдерский ключ шифрования
    .desc = Ключ шифрования, используемый рейдерами.
    .suffix = Воксы-рейдеры
ent-ClothingHeadsetAltVoxRaiders = полноразмерная рейдерская гарнитура
    .desc = { ent-ClothingHeadsetAlt.desc }
    .suffix = Воксы-рейдеры

# Clothing

ent-ClothingMaskGasVoxRaiders = рейдерская маска
    .desc = Удобная чёрная маска... для клювов воксов.
    .suffix = Воксы-рейдеры
ent-ClothingOuterHardsuitVoxRaidersCombat = боевой рейдерский скафандр
    .desc = Странная голубая одёжка.
    .suffix = Воксы-рейдеры
ent-ClothingOuterHardsuitVoxRaidersEngineer = инженерный рейдерский скафандр
    .desc = Странная оранжевая одёжка.
    .suffix = Воксы-рейдеры
ent-ClothingOuterHardsuitVoxRaidersMedical = медицинский рейдерский скафандр
    .desc = Странная зелёная одёжка.
    .suffix = Воксы-рейдеры
ent-ClothingOuterHardsuitVoxRaidersStealth = рейдерский стелс-скафандр
    .desc = Странная серая одёжка.
    .suffix = Воксы-рейдеры
ent-ClothingHeadHelmetHardsuitVoxRaidersCombat = боевой рейдерский шлем
    .desc = Странная голубая одёжка.
    .suffix = Воксы-рейдеры
ent-ClothingHeadHelmetHardsuitVoxRaidersEngineer = инженерный рейдерский шлем
    .desc = Странная оранжевая одёжка.
    .suffix = Воксы-рейдеры
ent-ClothingHeadHelmetHardsuitVoxRaidersMedical = медицинский рейдерский шлем
    .desc = Странная зелёная одёжка.
    .suffix = Воксы-рейдеры
ent-ClothingHeadHelmetHardsuitVoxRaidersStealth = рейдерский стелс-шлем
    .desc = Странная серая одёжка.
    .suffix = Воксы-рейдеры
ent-ActionToggleStealthHardsuit = стелс-скафандр
    .desc = Включает и выключает ваш стелс-скафандр. Следите, чтобы он не разрядился.
    .suffix = Воксы-рейдеры

# Weapons

ent-WeaponSpike = спайк
    .desc = Лёгкая рейдерская винтовка воксов. Тихая и эффективная.
    .suffix = Оружие, Винтовка, Воксы-рейдеры
ent-BulletSpike = спайк
    .desc = { ent-BaseBullet.desc }
ent-EnergySpike = энергоспайк
    .desc = Странная штука.
    .suffix = Оружие, Ближний бой, Воксы-рейдеры

# Devices

ent-VoxRaidersPinpointer = рейдерский пинпоинтер
    .desc = { ent-PinpointerBase.desc }
    .suffix = Воксы-рейдеры
verb-categories-pinpointer-target = Задать цель

# Shuttle

ent-WallShuttleVox = { ent-WallShuttle }
    .desc = { ent-WallShuttle.desc }
    .suffix = Воксы-рейдеры, Экстерьер
ent-WallShuttleVoxInterior = { ent-WallShuttleInterior }
    .desc = { ent-WallShuttleInterior.desc }
    .suffix = Воксы-рейдеры, Интерьер
ent-WallShuttleVoxDiagonal = { ent-WallShuttleDiagonal }
    .desc = { ent-WallShuttleDiagonal.desc }
    .suffix = Воксы-рейдеры, Диагональная
