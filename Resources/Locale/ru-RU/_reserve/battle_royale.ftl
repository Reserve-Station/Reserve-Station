# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Battle Royale

# Game Mode

battle-royale-title = Королевская битва
battle-royale-kill-or-be-killed = Убей или будь убитым, другого выбора нет.
battle-royale-description = Сражайтесь, чтобы остаться последним выжившим! Сужающаяся зона будет заставлять вас вступать в бой.
battle-royale-winner = Победитель — [color=lime]{ $player }![/color]
battle-royale-scoreboard-header = [bold]Таблица убийств[/bold]
battle-royale-zone-shrinking = Зона боя сужается! Найдите безопасное место в течение { $time } секунд.
battle-royale-zone-closing = Зона боя стремительно сокращается! Немедленно перемещайтесь к центру!
battle-royale-winner-announcement = { $player } — последний выживший! Раунд скоро завершится.
battle-royale-single-player = { $player } — единственный участник. Автоматическая победа!
roles-battle-royale-name = Участник королевской битвы
roles-battle-royale-objective = Убейте каждого, кого встретите.
role-information-battle-royale-rules = Каждый [color=red][bold]сам за себя[/bold][/color]: объединяться с другими запрещено.
battleroyale-briefing =
    Вы — участник королевской битвы. Выживите любой ценой, убивайте всех!
ent-BattleRoyale = Королевская битва
    .desc = { ent-BaseGameRule.desc }

# Roles

ent-BattleRoyaleFighter = Роль бойца королевской битвы
    .desc = { ent-BaseMindRole.desc }
ent-SpawnPointMarkerBattleRoyale = спавн королевской битвы
    .desc = { ent-MarkerBase.desc }
    .suffix = Королевская битва, Battle Royale

# Gear

ent-ClothingBackpackDuffelSyndicateBattleRoyalBundle = королевская связка выживания Синдиката
    .desc = Здесь есть всё, что вам нужно, чтобы выжить.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalPinpointer = сэйфпоинтер
    .desc = Портативное устройство, указывающее путь к вашему спасению или смерти.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale, Пинпоинтер

# Loot

ent-RoyalCrateSupplyDrop = ящик припасов
    .desc = Ящик с припасами, содержащий разнообразное вооружение.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalCrateSupplyDropSpawner = спавнер - { ent-RoyalCrateSupplyDrop }
    .desc = Для королевской битвы.
    .suffix = { ent-RoyalCrateSupplyDrop.suffix }
ent-RoyalArmorTableSpawner = спавнер - броня
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalHelmetTableSpawner = спавнер - шлем
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalMedicalTableSpawner = спавнер - медикаменты
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalPistolTableSpawner = спавнер - пистолет
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalPistolAmmoTableSpawner = спавнер - боеприпасы для пистолета
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalShotgunTableSpawner = спавнер - дробовик
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalShotgunAmmoTableSpawner = спавнер - боеприпасы для дробовика
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalCarbineTableSpawner = спавнер - винтовка
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalCarbineAmmoTableSpawner = спавнер - боеприпасы для винтовки
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalHeavyTableSpawner = спавнер - тяжёлое оружие
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalGrenadeTableSpawner = спавнер - граната
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalMeleeTableSpawner = спавнер - холодное оружие
    .desc = Для королевской битвы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale

# Medicine

reagent-name-royal-omniheal = омнихил
reagent-desc-royal-omniheal = Золотистое медицинское чудо, быстро восстанавливающее все виды клеточных повреждений. Считается вершиной медицинской науки, способной лечить даже самые тяжёлые травмы.
omniheal-effect-rejuvenating = Ваши раны быстро заживают.
reagent-name-royal-hyperphase = гиперфаза
reagent-desc-royal-hyperphase = Ярко-красный реагент, который значительно усиливает физические возможности, временно очищая организм от токсинов и нейтрализуя негативные эффекты. Передозировка вызывает катастрофический системный шок.
hyperphase-effect-rejuvenating = Волна энергии проходит через ваше тело!
hyperphase-overdose-effect-burning = Ваши вены словно горят огнём!
hyperphase-overdose-effect-shocking = Электрические разряды пульсируют в ваших мышцах!
hyperphase-overdose-effect-too-much-power = Ваше тело не может справиться с такой мощью!
ent-RoyalOmnihealT1Medipen = базовый инъектор омнихила
    .desc = Стандартный медицинский автоматический инъектор, содержащий 5 единиц омнихила. Эффективен для лечения незначительных травм и стабилизации состояния пациентов.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalOmnihealT2Medipen = улучшенный инъектор омнихила
    .desc = Улучшенный медицинский автоматический инъектор, содержащий 10 единиц омнихила. Эффективно лечит травмы средней тяжести и обеспечивает быструю регенерацию тканей.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalOmnihealT3Medipen = усовершенствованный инъектор омнихила
    .desc = Усовершенствованный медицинский автоматический инъектор, содержащий 15 единиц омнихила. Предназначен для лечения тяжёлых травм и критических состояний.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalOmnihealT4Medipen = экспериментальный инъектор омнихила
    .desc = Автоматический инъектор военного образца, содержащий 30 единиц омнихила. Только для экстренных случаев. Может оживить даже пациентов с самыми тяжёлыми травмами.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalHyperphaseT1Medipen = базовый инъектор гиперфазы
    .desc = Стандартный автоматический инъектор, содержащий 5 единиц гиперфазы. Обеспечивает кратковременное повышение физических возможностей и устраняет незначительные статусные эффекты.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalHyperphaseT2Medipen = улучшенный инъектор гиперфазы
    .desc = Улучшенный автоматический инъектор, содержащий 10 единиц гиперфазы. Значительно повышает боевые характеристики и нейтрализует большинство ослабляющих эффектов.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalHyperphaseT3Medipen = усовершенствованный инъектор гиперфазы
    .desc = Усовершенствованный автоматический инъектор, содержащий 15 единиц гиперфазы. Предназначен для элитных специалистов. Обеспечивает исключительное повышение производительности и очистку системы.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
ent-RoyalHyperphaseT4Medipen = экспериментальный инъектор гиперфазы
    .desc = Экспериментальный автоматический инъектор, содержащий 20 единиц гиперфазы. ВНИМАНИЕ: дозировка близка к смертельной. Обеспечивает максимальную эффективность ценой огромного риска.
    .suffix = НЕ МАППИТЬ, Королевская битва, Battle Royale
