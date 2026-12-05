# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Security SWAT

# Clothing

ent-ClothingHeadHelmetSecuritySwat = шлем спецназа СБ
    .desc = Тёмный шлем с подбородочным ремнём, выдаваемый опытным офицерам спецназа СБ. Защищает не лучше стандартного, зато выглядит гораздо серьёзнее.
    .suffix = СБ, Спецназ
ent-ClothingMaskBalaclavaSecuritySwat = балаклава
    .desc = Чёрная вязаная маска с прорезью для глаз. Скрывает лицо от подозреваемых и от их жалоб. Встроенный дыхательный фильтр можно подключить к баллону.
    .suffix = СБ, Спецназ
ent-ClothingOuterArmorSecuritySwat = бронежилет спецназа СБ
    .desc = Чёрный бронежилет с подсумками и крупной надписью NT на спине. Защищает так же, как стандартный бронежилет СБ.
    .suffix = СБ, Спецназ
ent-ClothingUniformJumpsuitSecuritySwat = комбинезон спецназа СБ
    .desc = Практичный серый комбинезон, который носят бойцы спецназа СБ.
    .suffix = СБ, Спецназ
ent-ClothingHandsGlovesSecuritySwat = перчатки спецназа СБ
    .desc = Тёмные тактические перчатки с цепким хватом. От удара током не защищают.
    .suffix = СБ, Спецназ
ent-ClothingBeltWebbingSecuritySwat = РПС спецназа СБ
    .desc = РПС армейского образца. Вмещает то же снаряжение СБ, что и стандартная, только выглядит строже.
    .suffix = СБ, Спецназ, A
ent-ClothingBeltWebbingSecuritySwatFilled = { ent-ClothingBeltWebbingSecuritySwat }
    .desc = { ent-ClothingBeltWebbingSecuritySwat.desc }
    .suffix = СБ, Спецназ, A, Заполненный
ent-ClothingBeltWebbingSecuritySwatPlain = { ent-ClothingBeltWebbingSecuritySwat }
    .desc = { ent-ClothingBeltWebbingSecuritySwat.desc }
    .suffix = СБ, Спецназ, B
ent-ClothingBeltWebbingSecuritySwatPlainFilled = { ent-ClothingBeltWebbingSecuritySwat }
    .desc = { ent-ClothingBeltWebbingSecuritySwat.desc }
    .suffix = СБ, Спецназ, B, Заполненный
ent-ClothingBackpackSecuritySwat = рюкзак спецназа СБ
    .desc = Рюкзак СБ в серой расцветке. Вмещает столько же.
    .suffix = СБ, Спецназ

# Loadouts

loadout-group-security-officer-mask = Офицер СБ, маска

# Crafting

construction-graph-tag-breath-mask = дыхательная маска

# Uplink

uplink-balaclava-name = Балаклава
uplink-balaclava-desc = Чёрная вязаная маска, которая скрывает лицо и подключается к баллону. СБ может заинтересоваться, зачем она вам.

# Debug ghost roles

ent-RandomHumanoidSpawnerSecuritySwatOperative = оперативник спецназа СБ
    .desc = Создаёт случайного гуманоида - оперативника спецназа СБ с MP5.
    .suffix = DEBUG, Роль призрака, Вооружён, MP5
ent-RandomHumanoidSpawnerSecuritySwatRifleman = стрелок спецназа СБ
    .desc = Создаёт случайного гуманоида - стрелка спецназа СБ с винтовкой «Лектер».
    .suffix = DEBUG, Роль призрака, Вооружён, Лектер
ent-RandomHumanoidSpawnerSecuritySwatBreacher = штурмовик спецназа СБ
    .desc = Создаёт случайного гуманоида - штурмовика спецназа СБ с дробовиком «Силовик» и щитом.
    .suffix = DEBUG, Роль призрака, Вооружён, Силовик, Щит

ghost-role-information-security-swat-operative-name = Оперативник спецназа СБ
ghost-role-information-security-swat-operative-description = Помогайте службе безопасности станции в самых опасных операциях.
ghost-role-information-security-swat-rifleman-name = Стрелок спецназа СБ
ghost-role-information-security-swat-rifleman-description = Прикрывайте отряд огнём из винтовки и помогайте службе безопасности станции.
ghost-role-information-security-swat-breacher-name = Штурмовик спецназа СБ
ghost-role-information-security-swat-breacher-description = Заходите первым, держите щит и помогайте службе безопасности станции.
