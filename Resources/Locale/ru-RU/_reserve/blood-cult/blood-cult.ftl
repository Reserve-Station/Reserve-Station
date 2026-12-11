# Based on wwdpublic (White Dream) Blood Cult
admin-verb-text-make-blood-cultist = Сделать кровавым культистом
admin-verb-make-blood-cultist = Превращает цель в кровавого культиста.

alerts-blood-cult-empowered-name = Усиление крови
alerts-blood-cult-empowered-desc = Магия крови и начертание рун требуют гораздо меньше времени, а также расходуют меньше крови.

blood-cult-title = Кровавый культ
blood-cult-description = Самая древняя и сильная человеческая эмоция — страх, а самый древний и сильный страх — страх перед неведомым.

roles-antag-blood-cultist-name = Кровавый культист
roles-antag-blood-cultist-objective = Призвать Древнюю Богиню Нар'Си.
role-subtype-blood-cultist = Кровавый культист
mind-role-blood-cultist-name = Роль кровавого культиста

blood-cult-role-greeting = Геометр Крови, Нар'Си, отправила вас, своих последователей, на космическую станцию.
    Культисты обладают множеством тёмных заклинаний, рун и построек для выполнения своей задачи — используйте их.
    Работайте сообща с собратьями, чтобы призвать в этот мир аватар своей древней богини!

blood-cult-role-briefing-short = Используйте древний язык или телепатию культа, чтобы связываться с другими членами культа.
blood-cult-role-briefing-rending-locations = Место для разрыва измерений находится около {$location}, {$coordinates}.
blood-cult-role-briefing-emergency-rending =
    { $amount ->
        [one] Культ может начертить ещё {$amount} руну разрыва измерений или апокалипсиса.
        [few] Культ может начертить ещё {$amount} руны разрыва измерений или апокалипсиса.
       *[other] Культ может начертить ещё {$amount} рун разрыва измерений или апокалипсиса.
    }

blood-cult-condition-win = Геометру Крови удалось призвать свою древнюю Богиню!
blood-cult-condition-draw = Обе стороны были уничтожены.
blood-cult-condition-failure = Экипажу удалось предотвратить разрыв измерений!

blood-cult-roundend-stats = Культистов: {$cultists}, конструктов: {$constructs}, обращений: {$conversions}, жертв: {$sacrifices}.
blood-cult-admin-note-member = Кровавый культист
blood-cult-admin-note-leader = Лидер Кровавого культа
blood-cult-admin-note-construct = Конструкт Кровавого культа

blood-cultists-list-start = Приспешниками Геометра Крови были:
blood-cultists-list-name = [color=White]{ $name }[/color] ([color=gray]{ $user }[/color])

guide-entry-blood-cult = Культ крови
materials-runed-metal = рунический металл
stack-runed-metal =
    { $amount ->
        [one] лист
        [few] листа
       *[other] листов
    } рунического металла

objective-issuer-geometer-of-blood = [color=#8b0000]Геометр Крови[/color]
objective-kill-target-cult-title = Принести в жертву { $targetName }, должность: { CAPITALIZE($job) }.
objective-kill-target-cult-desc = Эту душу необходимо принести в жертву на руне во славу нашей Богини.

name-selector-title = Выберите имя
name-selector-accept-button = Принять

pylon-toggle-on = Кристалл воспаряет над пьедесталом и начинает пульсировать.
pylon-toggle-off = Кристалл перестаёт пульсировать и опускается на пьедестал.

mood-effect-BloodCultFocused = Геометр Крови требует преданности. Сама реальность истечёт кровью.
mood-effect-BloodCultConvert = Геометр Крови принимает нового слугу в свои ряды.
mood-effect-BloodCultPurified = Тёмная пелена спала с вашего разума, оставив гнетущую пустоту.
mood-effect-BloodCultRendingTerror = Древнее, удушающее присутствие разрывает рассудок.

construction-step-condition-no-pylons-nearby = Нельзя строить рядом с другим пилоном культа.

collective-mind-blood-cult = Кровавый культ
chat-manager-send-cult-chat-wrap-message = [bold]\[{ $channelName }\] [BubbleHeader]{ $player }[/BubbleHeader]:[/bold] [BubbleContent]{ $message }[/BubbleContent]
chat-manager-cult-channel-name = Кровавый культ

reagent-effect-guidebook-purify-evil = Очищает от тёмной скверны культа крови
entity-effect-guidebook-purify-evil = Очищает от тёмной скверны культа крови

tiles-blood-cult-floor = гравированный пол

blood-cult-target-sacrificed = Цель Нар'Си принесена в жертву! Призовите её в ваш мир и вознесите культ к божественности!
blood-cult-target-rerolled = Предыдущая цель Нар'Си утрачена! Теперь она требует принести в жертву {$target}!
blood-cult-no-valid-target = Достойных жертв больше не осталось. Путь к призыву Нар'Си открыт!
