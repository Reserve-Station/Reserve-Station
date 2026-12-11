reagent-name-eldritch = жуткая эссенция
reagent-desc-eldritch = Странная жидкость, которая противоречит законам физики. Она заряжает энергией и исцеляет тех, кто способен заглянуть за пределы этой хрупкой реальности, но невероятно вредна для ограниченных людей.

reagent-name-crucible-soul = душа тигля
reagent-desc-crucible-soul = Ярко-оранжевая полупрозрачная жидкость. Позволяет проходить сквозь стены. По истечении действия переносит вас обратно в исходную точку.

reagent-name-clarity = закат и рассвет
reagent-desc-clarity = Тускло-жёлтая жидкость. Кажется, она то появляется, то исчезает. Позволяет видеть сквозь стены и объекты.

reagent-name-marshal = раненый солдат
reagent-desc-marshal = Бесцветная тёмная жидкость. Усиливает физическую мощь: ваши атаки становятся яростнее, а получаемый урон снижается тем сильнее, чем сильнее вы ранены. Удары в ближнем бою восстанавливают здоровье и выносливость, но вы постоянно получаете урон — чем вы здоровее, тем он сильнее.

reagent-name-ether = эфир новорождённого
reagent-desc-ether = Густая зелёная жидкость, вызывающая тошноту. Полностью восстанавливает ваше тело, затем погружает в усиленный сон на целую минуту.

reagent-name-eldritch-rust = жуткая ржавчина
reagent-desc-eldritch-rust = Вязкая густая коричневая жижа.

entity-condition-guidebook-heretic-or-ghoul = цель является еретиком или гулем
entity-condition-guidebook-not-heretic-or-ghoul = цель не является еретиком или гулем

entity-condition-guidebook-environment-temperature = температура среды
    { $invert ->
        [true] не ниже
        *[false] не выше
    } {$threshold} градусов

entity-condition-guidebook-has-body-part = у цели
    { $invert ->
        [true] отсутствует
        *[false] есть
    } {$part}

entity-condition-guidebook-on-fire = цель
    { $invert ->
        [true] не горит
        *[false] горит
    }

reagent-effect-guidebook-has-status-effect =
    { $invert ->
        [true] не имеет
        *[false] имеет
    } эффект статуса {$effect}

entity-condition-guidebook-nullrod-protected = цель защищена нуль-жезлом
entity-condition-guidebook-nullrod-not-protected = цель не защищена нуль-жезлом

reagent-effect-guidebook-deconvert-ghoul = обращает огуливание цели вспять

reagent-physical-desc-eldritch = жуткий
reagent-physical-desc-crucible-soul = потусторонний
reagent-physical-desc-clarity = прозрачный
reagent-physical-desc-marshal = агонизирующий
reagent-physical-desc-ether = оцепеневший
reagent-physical-desc-rusty = ржавый

flavor-complex-eldritch = Аг'хсдж'садже'ш
flavor-complex-crucible-soul = как что-то между планами бытия
flavor-complex-clarity = как глаза
flavor-complex-marshal = болезненный
flavor-complex-ether = освежающий
flavor-complex-rust = как прогнившая медь

crucible-soul-effect-examine-message =
    {"["}color=#fb793a]{ CAPITALIZE(SUBJECT($ent)) } выглядит не совсем здесь.[/color]

wounded-solider-effect-examine-message = [color=#5e718e]{ CAPITALIZE(SUBJECT($ent)) } пребывает в состоянии неумирающего безумия.[/color]
