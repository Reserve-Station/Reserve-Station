ptl-examine-status = Входная цепь [color=yellow]{ $input }[/color], а лазер [color=red]{ $output }[/color].
ptl-examine-charge = В резерве [color=cyan]{ POWERJOULES($charge) }[/color].
ptl-examine-earnings = Неотправлено: [color=yellow]{ $unsent } { $unsent ->
        [one] кредит
        [few] кредита
       *[other] кредитов
    }[/color], всего заработано: [color=yellow]{ $total } { $total ->
        [one] кредит
        [few] кредита
       *[other] кредитов
    }[/color], продано энергии: [color=cyan]{ POWERJOULES($energy) }[/color].

ptl-enabled = включена
ptl-disabled = выключена
ptl-firing = стреляет
ptl-idle = простаивает

ptl-ui-title = Энергопередающий лазер
ptl-ui-status = Состояние
ptl-ui-reserve = Резерв энергии
ptl-ui-saturation = Насыщение сети
ptl-ui-surplus = Доступный излишек
ptl-ui-energy-of = { POWERJOULES($amount) } / { POWERJOULES($max) }
ptl-ui-percent = { TOSTRING($value, "P0") }
ptl-ui-power = { POWERWATTS($power) }

ptl-ui-input-controls = Управление входом
ptl-ui-input-circuit = Входная цепь
ptl-ui-input-level = Уровень входа
ptl-ui-input-level-value = { POWERWATTS($drawing) } / { POWERWATTS($setpoint) }

ptl-ui-output-controls = Управление выходом
ptl-ui-laser-circuit = Цепь лазера
ptl-ui-output-level = Уровень выхода
ptl-ui-output-level-value = { POWERWATTS($output) } / { POWERWATTS($setpoint) }
ptl-ui-obstructed = ЛУЧ ПЕРЕКРЫТ — энергия не передаётся!

ptl-ui-enabled = Включено
ptl-ui-disabled = Выключено
ptl-ui-online = В сети
ptl-ui-idle = Простой
ptl-ui-offline = Не в сети

ptl-ui-earnings = Заработано кредитов
ptl-ui-energy-sold = Продано энергии
ptl-ui-credits = { $amount } { $amount ->
        [one] кредит
        [few] кредита
       *[other] кредитов
    }
ptl-ui-energy = { POWERJOULES($amount) }
