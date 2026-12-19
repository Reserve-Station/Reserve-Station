-coins = { $count ->
    [one] Резерв Коин
    [few] Резерв Коина
   *[other] Резерв Коинов
}
-remark-hint = (удалите заметку после выдачи)

server-currency-name-singular = Резерв Коин
server-currency-name-plural = Резерв Коины

## Commands

server-currency-gift-command = gift
server-currency-gift-command-description = Подарить часть своего баланса другому игроку.
server-currency-gift-command-help = Использование: gift <игрок> <значение>
server-currency-gift-command-error-1 = Нельзя дарить монеты самому себе!
server-currency-gift-command-error-2 = Недостаточно средств! Ваш баланс: { $balance } { -coins(count: $balance) }.
server-currency-gift-command-giver = Вы подарили { $player } { $amount }.
server-currency-gift-command-reciever = { $player } отправляет вам { $amount }.
server-currency-balance-command = balance
server-currency-balance-command-description = Показывает ваш баланс.
server-currency-balance-command-help = Использование: balance
server-currency-balance-command-return = Ваш баланс: { $balance }.
server-currency-add-command = balance:add
server-currency-add-command-description = Добавляет валюту к балансу игрока.
server-currency-add-command-help = Использование: balance:add <игрок> <значение>
server-currency-remove-command = balance:rem
server-currency-remove-command-description = Списывает валюту с баланса игрока.
server-currency-remove-command-help = Использование: balance:rem <игрок> <значение>
server-currency-set-command = balance:set
server-currency-set-command-description = Устанавливает баланс игрока.
server-currency-set-command-help = Использование: balance:set <игрок> <значение>
server-currency-get-command = balance:get
server-currency-get-command-description = Показывает баланс игрока.
server-currency-get-command-help = Использование: balance:get <игрок>
server-currency-command-completion-1 = Имя пользователя
server-currency-command-completion-2 = Значение
server-currency-command-error-1 = Игрок с таким именем не найден.
server-currency-command-error-2 = Значение должно быть целым числом.
server-currency-command-return = Баланс { $player }: { $balance }.
server-currency-operation-gift = перевод
server-currency-operation-add = выдачу монет
server-currency-operation-remove = изъятие монет
server-currency-operation-set = установку баланса
server-currency-operation-get = получение баланса
server-currency-error-format = Не удалось провести { $operation }: { $reason } [ID ошибки: { $id }, { $time } UTC] Если проблема повторяется, покажите это сообщение мейнтейнеру.
server-currency-error-unexpected = непредвиденная ошибка ({ $type }: { $message }).
server-currency-error-never-joined = игрок { $player } ни разу не заходил на этот сервер, поэтому баланса нет.
server-currency-error-integration-enabled = эта команда отключена из-за включённой интеграции с Reserve API.
server-currency-admin-add-author = Вы выдали { $player } { $amount }. Баланс игрока теперь: { $balance } { -coins(count: $balance) }.
server-currency-admin-add-target = Администратор выдал вам { $amount }. Ваш баланс теперь: { $balance } { -coins(count: $balance) }.
server-currency-admin-remove-author = Вы забрали { $amount } у { $player }. Баланс игрока теперь: { $balance } { -coins(count: $balance) }.
server-currency-admin-remove-target = Администратор забрал у вас { $amount }. Ваш баланс теперь: { $balance } { -coins(count: $balance) }.
server-currency-admin-set-author = Вы установили { $player } баланс { $balance } { -coins(count: $balance) }.
server-currency-admin-set-target = Администратор установил ваш баланс: { $balance } { -coins(count: $balance) }.

## UI

gs-balanceui-title = Магазин
gs-balanceui-confirm = Подтвердить

## UI Coin Transfer

gs-balanceui-gift-label = Передать:
gs-balanceui-gift-player = Игрок
gs-balanceui-gift-player-tooltip = Введите имя игрока, которому хотите отправить монеты.
gs-balanceui-gift-value = Сумма
gs-balanceui-gift-value-tooltip = Сумма перевода

## UI Admin

gs-balanceui-admin-add-title = Админ-панель
gs-balanceui-admin-add-label = Добавить (или вычесть) монеты:
gs-balanceui-admin-add-player = Имя игрока
gs-balanceui-admin-add-value = Сумма

## UI Shop

gs-balanceui-shop-label = Магазин Резерва
gs-balanceui-shop-empty = Нет в наличии!
gs-balanceui-shop-buy = Купить
gs-balanceui-shop-footer = ⚠ Чтобы использовать токен, напишите в ахелп.
    Не более одного токена в день.
gs-balanceui-shop-token-label = Токены
gs-balanceui-shop-tittle-label = Титулы
gs-balanceui-shop-click-confirm = Нажмите ещё раз, чтобы подтвердить.
gs-balanceui-shop-purchased = Куплено: { $item }

## UI Shop Options

gs-balanceui-shop-token-admin = Должность младшего игрового модератора
gs-balanceui-shop-token-hat = Токен на шляпу
gs-balanceui-shop-token-antag = Антаг-токен
gs-balanceui-shop-token-hightier-antag = Хайтир антаг-токен
gs-balanceui-shop-token-midtier-antag = Мидтир антаг-токен
gs-balanceui-shop-token-lowtier-antag = Лоутир антаг-токен
gs-balanceui-shop-token-admin-abuse = Токен админ-абуза
gs-balanceui-shop-token-ghost = Токен гост-роли

gs-balanceui-shop-buy-token-admin = Купить должность младшего игрового модератора — { $price } { -coins(count: $price) }
gs-balanceui-shop-buy-token-hat = Купить токен на шляпу — { $price } { -coins(count: $price) }
gs-balanceui-shop-buy-token-antag = Купить антаг-токен — { $price } { -coins(count: $price) }
gs-balanceui-shop-buy-token-hightier-antag = Купить хайтир антаг-токен — { $price } { -coins(count: $price) }
gs-balanceui-shop-buy-token-midtier-antag = Купить мидтир антаг-токен — { $price } { -coins(count: $price) }
gs-balanceui-shop-buy-token-lowtier-antag = Купить лоутир антаг-токен — { $price } { -coins(count: $price) }
gs-balanceui-shop-buy-token-admin-abuse = Купить токен админ-абуза — { $price } { -coins(count: $price) }
gs-balanceui-shop-buy-token-ghost = Купить токен гост-роли — { $price } { -coins(count: $price) }

gs-balanceui-shop-buy-token-admin-desc = Станьте младшим игровым модератором на сервере.
gs-balanceui-shop-buy-token-hat-desc = Администратор выдаст вам НЕ любую вещь на выбор!
gs-balanceui-shop-buy-token-antag-desc = Позволяет стать любым антагонистом (кроме волшебника).
gs-balanceui-shop-buy-token-hightier-antag-desc = Позволяет стать ЯОшником, волшебником, нулевым заражённым или любым антагонистом уровня ниже.
gs-balanceui-shop-buy-token-midtier-antag-desc = Позволяет стать предателем, генокрадом, еретиком или любым антагонистом уровня ниже.
gs-balanceui-shop-buy-token-lowtier-antag-desc = Позволяет стать вором.
gs-balanceui-shop-buy-token-admin-abuse-desc = Позволяет попросить администратора выдать любой косметический предмет в пределах разумного.
gs-balanceui-shop-buy-token-ghost-desc = Позволяет стать антагонистом гост-роли (скелет, ревенант, крысиный король).

gs-balanceui-remark-admin = Куплена должность младшего игрового модератора. { -remark-hint }
gs-balanceui-remark-token-hat = Куплен токен на шляпу. { -remark-hint }
gs-balanceui-remark-token-antag = Куплен антаг-токен. { -remark-hint }
gs-balanceui-remark-token-hightier-antag = Куплен хайтир антаг-токен. { -remark-hint }
gs-balanceui-remark-token-midtier-antag = Куплен мидтир антаг-токен. { -remark-hint }
gs-balanceui-remark-token-lowtier-antag = Куплен лоутир антаг-токен. { -remark-hint }
gs-balanceui-remark-token-admin-abuse = Куплен токен админ-абуза. { -remark-hint }
gs-balanceui-remark-token-ghost = Куплен токен гост-роли. { -remark-hint }

gs-balanceui-shop-token-present = Токен на подарок
gs-balanceui-shop-buy-token-present = Купить токен на подарок — { $price } { -coins(count: $price) }
gs-balanceui-shop-buy-token-present-desc = Администратор выдаст вам подарок. Продаётся только в праздники, но использовать можно когда угодно.
gs-balanceui-remark-token-present = Куплен токен на подарок (PresentRandom). { -remark-hint }
