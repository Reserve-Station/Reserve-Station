eldritch-id-card-component-examine-inverted = Текущий эффект: [color=yellow]инвертированный[/color]

eldritch-id-card-component-examine-message =
    Зачаровано Мансусом!
    Использование ID-карты на этом предмете (или этого предмета на другой ID-карте) поглотит её и скопирует её доступы.
    Использование в руке позволяет изменить внешний вид карты.
    Использование на паре дверей позволяет связать их вместе. Войдя в одну дверь, вы перенесётесь ко второй, а нечестивых перебросит к случайному шлюзу.
    Alt-клик по ID-карте переключает создание инвертированных порталов, которые переносят вас к случайному шлюзу станции, а нечестивых — к связанной точке назначения.

eldritch-id-card-component-on-invert =
    { $inverted ->
      [true] теперь создаёт
      *[false] больше не создаёт
    } инвертированные разломы

eldritch-id-card-component-portal-inverted =
    портал { $inverted ->
             [true] инвертирован
             *[false] больше не инвертирован
           }

eldritch-id-card-component-invert = Инвертировать
eldritch-id-card-component-invert-message = Заставляет ID-карту создавать инвертированные порталы, переносящие вас к случайному шлюзу станции, а нечестивых — к точке назначения (или наоборот).

eldritch-id-card-component-link-one = связь 1/2
eldritch-id-card-component-link-two = связь 2/2

lock-portal-component-clear-portals = Сбросить обе связи

lock-portal-component-examine-inverted = [color=yellow]инвертирован[/color]
lock-portal-component-examine-not-inverted = [color=yellow]не инвертирован[/color]

lock-portal-component-examine-message =
    Портал {$status}.
    Кликните по нему жуткой ID-картой, чтобы инвертировать.
    Alt-клик жуткой ID-картой, чтобы удалить обе связи.
