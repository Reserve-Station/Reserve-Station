# Arm augments

ent-BaseArmAugment = { ent-BaseItem }
    .desc = { ent-BaseItem.desc }

ent-ActionAugmentOpenToolsPanel = открыть панель инструментов
    .desc = Получить доступ к инструментам, имплантированным в вас.

ent-BaseAugmentToolPanel = { ent-BaseItem }
    .desc = { ent-BaseItem.desc }

ent-BaseAugmentElectronics = { ent-BaseItem }
    .desc = { ent-BaseItem.desc }

ent-AugmentUtilityPanelElectronics = электроника панели утилилизации
    .desc = Электронная плата, которая программирует панель инструментов для хранения определённого типа предметов. Эта держит инструменты утилизации.
    .suffix = { ent-BaseElectronics.suffix }

ent-AugmentBotanyPanelElectronics = электроника панели ботаники
    .desc = Электронная плата, которая программирует панель инструментов для хранения определённого типа предметов. Эта держит инструменты ботаники.
    .suffix = { ent-BaseElectronics.suffix }

ent-AugmentSurgeryPanelElectronics = электроника панели хирургии
    .desc = Электронная плата, которая программирует панель инструментов для хранения определённого типа предметов. Эта держит хирургические инструменты.
    .suffix = { ent-BaseElectronics.suffix }

ent-AugmentPaperworkPanelElectronics = электроника панели документов
    .desc = Электронная плата, которая программирует панель инструментов для хранения определённого типа предметов. Эта держит документы.
    .suffix = { ent-BaseElectronics.suffix }

ent-AugmentStrengthElectronics = электроника усиления
    .desc = Электронная плата, которая контролирует имплант увеличения физической силы.
    .suffix = { ent-BaseElectronics.suffix }

ent-BaseIncompleteAugmentToolPanel = { ent-BaseItem }
    .desc = Может быть имплантирован в тело, чтобы обеспечить доступ к определённым инструментам. Этот неполный.

ent-AugmentToolPanelCasing = корпус панели инструментов
    .desc = { ent-BaseIncompleteAugmentToolPanel.desc }

ent-AugmentToolPanelCables = корпус панели инструментов с кабелями
    .desc = { ent-BaseIncompleteAugmentToolPanel.desc }

ent-AugmentToolsPanel = имплант панели утилит
    .desc = Панель, которая может быть имплантирована в руку пациента, чтобы дать ему доступ к её содержимому. Эта может держать базовые инструменты.

ent-AugmentBotanyPanel = имплант панели ботаники
    .desc = Панель, которая может быть имплантирована в руку пациента, чтобы дать ему доступ к её содержимому. Эта может держать инструменты ботаники.

ent-AugmentPaperworkPanel = имплант панели документов
    .desc = Панель, которая может быть имплантирована в руку пациента, чтобы дать ему доступ к её содержимому. Эта может держать документы.

ent-AugmentSurgicalPanel = имплант панели хирургии
    .desc = Панель, которая может быть имплантирована в руку пациента, чтобы дать ему доступ к её содержимому. Эта может держать хирургические инструменты.

ent-BaseIncompleteAugmentStrength = { ent-BaseItem }
    .desc = Может быть имплантирован в тело для увеличения физической силы. Этот неполный.

ent-AugmentStrengthCasing = корпус панели усиления
    .desc = { ent-BaseIncompleteAugmentStrength.desc }

ent-AugmentStrengthCables = корпус панели усиления с кабелями
    .desc = { ent-BaseIncompleteAugmentStrength.desc }

ent-ActionAugmentToggleStrength = переключить имплант силы
    .desc = Увеличивает вашу урон в ближнем бою на 25%, потребляет 30 Вт при активации.

ent-AugmentStrength = имплант усиления
    .desc = Может быть имплантирован в тело для увеличения физической силы.
