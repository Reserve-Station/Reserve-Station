entity-effect-guidebook-spawn-entity =
    { $chance ->
        [1] Создаёт
       *[other] создать
    } { $amount ->
        [1] { $entname }
       *[other] { $amount } { $entname }
    }
entity-effect-guidebook-destroy =
    { $chance ->
        [1] Уничтожает
       *[other] уничтожить
    } объект
entity-effect-guidebook-break =
    { $chance ->
        [1] Ломает
       *[other] сломать
    } объект
entity-effect-guidebook-explosion =
    { $chance ->
        [1] Вызывает
       *[other] вызвать
    } взрыв
entity-effect-guidebook-satiate-thirst =
    { $chance ->
        [1] Утоляет
       *[other] утолить
    } { $relative ->
        [1] жажду в обычном темпе
       *[other] жажду в { NATURALFIXED($relative, 3) }x от обычного темпа
    }
entity-effect-guidebook-satiate-hunger =
    { $chance ->
        [1] Насыщает
       *[other] насытить
    } { $relative ->
        [1] голод в обычном темпе
       *[other] голод в { NATURALFIXED($relative, 3) }x от обычного темпа
    }
entity-effect-guidebook-health-change =
    { $chance ->
        [1]
            { $healsordeals ->
                [heals] Излечивает
                [deals] Наносит
               *[both] Изменяет здоровье на
            }
       *[other]
            { $healsordeals ->
                [heals] излечить
                [deals] нанести
               *[both] изменить здоровье на
            }
    } { $changes }
entity-effect-guidebook-even-health-change =
    { $chance ->
        [1]
            { $healsordeals ->
                [heals] Равномерно излечивает
                [deals] Равномерно наносит
               *[both] Равномерно изменяет здоровье на
            }
       *[other]
            { $healsordeals ->
                [heals] равномерно излечить
                [deals] равномерно нанести
               *[both] равномерно изменить здоровье на
            }
    } { $changes }
entity-effect-guidebook-status-effect-old =
    { $type ->
        [update] { $chance ->
                [1] Вызывает
               *[other] вызвать
            } { LOC($key) } минимум на { NATURALFIXED($time, 3) } { $time ->
                [one] секунду
                [few] секунды
                [many] секунд
               *[other] секунды
            } без накопления
        [add] { $chance ->
                [1] Вызывает
               *[other] вызвать
            } { LOC($key) } минимум на { NATURALFIXED($time, 3) } { $time ->
                [one] секунду
                [few] секунды
                [many] секунд
               *[other] секунды
            } с накоплением
        [set] { $chance ->
                [1] Вызывает
               *[other] вызвать
            } { LOC($key) } на { NATURALFIXED($time, 3) } { $time ->
                [one] секунду
                [few] секунды
                [many] секунд
               *[other] секунды
            } без накопления
       *[remove] { $chance ->
                [1] Убирает
               *[other] убрать
            } { NATURALFIXED($time, 3) } { $time ->
                [one] секунду
                [few] секунды
                [many] секунд
               *[other] секунды
            } эффекта { LOC($key) }
    }
entity-effect-guidebook-status-effect =
    { $type ->
        [update] { $chance ->
                [1] Вызывает
               *[other] вызвать
            } { $key } минимум на { NATURALFIXED($time, 3) } { $time ->
                [one] секунду
                [few] секунды
                [many] секунд
               *[other] секунды
            } без накопления
        [add] { $chance ->
                [1] Вызывает
               *[other] вызвать
            } { $key } минимум на { NATURALFIXED($time, 3) } { $time ->
                [one] секунду
                [few] секунды
                [many] секунд
               *[other] секунды
            } с накоплением
        [set] { $chance ->
                [1] Вызывает
               *[other] вызвать
            } { $key } минимум на { NATURALFIXED($time, 3) } { $time ->
                [one] секунду
                [few] секунды
                [many] секунд
               *[other] секунды
            } без накопления
       *[remove] { $chance ->
                [1] Убирает
               *[other] убрать
            } { NATURALFIXED($time, 3) } { $time ->
                [one] секунду
                [few] секунды
                [many] секунд
               *[other] секунды
            } эффекта { $key }
    } { $delay ->
        [0] сразу
       *[other] с задержкой в { NATURALFIXED($delay, 3) } { $delay ->
            [one] секунду
            [few] секунды
            [many] секунд
           *[other] секунды
        }
    }
entity-effect-guidebook-status-effect-indef =
    { $type ->
        [update] { $chance ->
                [1] Вызывает
               *[other] вызвать
            } постоянный эффект { $key }
        [add] { $chance ->
                [1] Вызывает
               *[other] вызвать
            } постоянный эффект { $key }
        [set] { $chance ->
                [1] Вызывает
               *[other] вызвать
            } постоянный эффект { $key }
       *[remove] { $chance ->
                [1] Убирает
               *[other] убрать
            } { $key }
    } { $delay ->
        [0] сразу
       *[other] с задержкой в { NATURALFIXED($delay, 3) } { $delay ->
            [one] секунду
            [few] секунды
            [many] секунд
           *[other] секунды
        }
    }
entity-effect-guidebook-set-solution-temperature-effect =
    { $chance ->
        [1] Устанавливает
       *[other] установить
    } температуру раствора ровно { NATURALFIXED($temperature, 2) }K
entity-effect-guidebook-adjust-solution-temperature-effect =
    { $chance ->
        [1]
            { $deltasign ->
                [1] Добавляет
               *[-1] Отводит
            }
       *[other]
            { $deltasign ->
                [1] добавить
               *[-1] отвести
            }
    } тепло { $deltasign ->
        [1] к раствору
       *[-1] от раствора
    }, пока его температура не достигнет { $deltasign ->
        [1] не более { NATURALFIXED($maxtemp, 2) }K
       *[-1] не менее { NATURALFIXED($mintemp, 2) }K
    }
entity-effect-guidebook-adjust-reagent-reagent =
    { $chance ->
        [1]
            { $deltasign ->
                [1] Добавляет
               *[-1] Удаляет
            }
       *[other]
            { $deltasign ->
                [1] добавить
               *[-1] удалить
            }
    } { NATURALFIXED($amount, 2) } ед. { $reagent } { $deltasign ->
        [1] в раствор
       *[-1] из раствора
    }
entity-effect-guidebook-jittering =
    { $chance ->
        [1] Вызывает
       *[other] вызвать
    } тряску
entity-effect-guidebook-clean-bloodstream =
    { $chance ->
        [1] Очищает
       *[other] очистить
    } кровоток от других веществ
entity-effect-guidebook-eye-damage =
    { $chance ->
        [1]
            { $deltasign ->
                [1] Наносит
               *[-1] Излечивает
            }
       *[other]
            { $deltasign ->
                [1] нанести
               *[-1] излечить
            }
    } повреждения глаз
entity-effect-guidebook-vomit =
    { $chance ->
        [1] Вызывает
       *[other] вызвать
    } рвоту
entity-effect-guidebook-create-gas =
    { $chance ->
        [1] Создаёт
       *[other] создать
    } { $moles } моль газа { $gas }
entity-effect-guidebook-drunk =
    { $chance ->
        [1] Вызывает
       *[other] вызвать
    } опьянение
entity-effect-guidebook-electrocute =
    { $chance ->
        [1] Бьёт током
       *[other] ударить током
    } употребившего на { NATURALFIXED($time, 3) } { $time ->
        [one] секунду
        [few] секунды
        [many] секунд
       *[other] секунды
    }
entity-effect-guidebook-emote =
    { $chance ->
        [1] Заставляет
       *[other] заставить
    } употребившего выполнить эмоцию [bold][color=white]{ $emote }[/color][/bold]
entity-effect-guidebook-extinguish-reaction =
    { $chance ->
        [1] Гасит
       *[other] погасить
    } огонь
entity-effect-guidebook-flammable-reaction =
    { $chance ->
        [1] Повышает
       *[other] повысить
    } воспламеняемость
entity-effect-guidebook-ignite =
    { $chance ->
        [1] Поджигает
       *[other] поджечь
    } употребившего
entity-effect-guidebook-make-sentient =
    { $chance ->
        [1] Делает
       *[other] сделать
    } употребившего разумным
entity-effect-guidebook-make-polymorph =
    { $chance ->
        [1] Превращает
       *[other] превратить
    } употребившего в { $entityname }
entity-effect-guidebook-modify-bleed-amount =
    { $chance ->
        [1]
            { $deltasign ->
                [1] Усиливает
               *[-1] Ослабляет
            }
       *[other]
            { $deltasign ->
                [1] усилить
               *[-1] ослабить
            }
    } кровотечение
entity-effect-guidebook-modify-blood-level =
    { $chance ->
        [1]
            { $deltasign ->
                [1] Повышает
               *[-1] Понижает
            }
       *[other]
            { $deltasign ->
                [1] повысить
               *[-1] понизить
            }
    } уровень крови
entity-effect-guidebook-paralyze =
    { $chance ->
        [1] Парализует
       *[other] парализовать
    } употребившего минимум на { NATURALFIXED($time, 3) } { $time ->
        [one] секунду
        [few] секунды
        [many] секунд
       *[other] секунды
    }
entity-effect-guidebook-movespeed-modifier =
    { $chance ->
        [1] Изменяет
       *[other] изменить
    } скорость передвижения до { NATURALFIXED($sprintspeed, 3) }x от обычной минимум на { NATURALFIXED($time, 3) } { $time ->
        [one] секунду
        [few] секунды
        [many] секунд
       *[other] секунды
    }
entity-effect-guidebook-reset-narcolepsy =
    { $chance ->
        [1] Временно сдерживает
       *[other] временно сдержать
    } нарколепсию
entity-effect-guidebook-wash-cream-pie-reaction =
    { $chance ->
        [1] Смывает
       *[other] смыть
    } кремовый пирог с лица
entity-effect-guidebook-cure-zombie-infection =
    { $chance ->
        [1] Лечит
       *[other] вылечить
    } развивающуюся зомби-инфекцию
entity-effect-guidebook-cause-zombie-infection =
    { $chance ->
        [1] Заражает
       *[other] заразить
    } существо зомби-вирусом
entity-effect-guidebook-innoculate-zombie-infection =
    { $chance ->
        [1] Лечит
       *[other] вылечить
    } развивающуюся зомби-инфекцию и даёт иммунитет к будущим заражениям
entity-effect-guidebook-reduce-rotting =
    { $chance ->
        [1] Регенерирует
       *[other] регенерировать
    } { NATURALFIXED($time, 3) } { $time ->
        [one] секунду
        [few] секунды
        [many] секунд
       *[other] секунды
    } гниения
entity-effect-guidebook-area-reaction =
    { $chance ->
        [1] Вызывает
       *[other] вызвать
    } дымовую или пенную реакцию на { NATURALFIXED($duration, 3) } { $duration ->
        [one] секунду
        [few] секунды
        [many] секунд
       *[other] секунды
    }
entity-effect-guidebook-add-to-solution-reaction =
    { $chance ->
        [1] Заставляет
       *[other] заставить
    } { $reagent } добавиться во внутренний контейнер для растворов
entity-effect-guidebook-artifact-unlock =
    { $chance ->
        [1] Помогает
       *[other] помочь
    } разблокировать инопланетный артефакт.
entity-effect-guidebook-artifact-durability-restore = Восстанавливает { $restored } прочности в активных узлах инопланетного артефакта.
entity-effect-guidebook-plant-attribute =
    { $chance ->
        [1] Изменяет
       *[other] изменить
    } { $attribute } на { $positive ->
        [true] [color=red]{ $amount }[/color]
       *[false] [color=green]{ $amount }[/color]
    }
entity-effect-guidebook-plant-cryoxadone =
    { $chance ->
        [1] Омолаживает
       *[other] омолодить
    } растение в зависимости от его возраста и времени роста
entity-effect-guidebook-plant-phalanximine =
    { $chance ->
        [1] Восстанавливает
       *[other] восстановить
    } жизнеспособность растения, ставшего нежизнеспособным из-за мутации
entity-effect-guidebook-plant-diethylamine =
    { $chance ->
        [1] Повышает
       *[other] повысить
    } продолжительность жизни растения и/или его базовое здоровье с шансом 10% для каждого
entity-effect-guidebook-plant-robust-harvest =
    { $chance ->
        [1] Повышает
       *[other] повысить
    } потенцию растения на { $increase } до максимума в { $limit }. Когда потенция достигает { $seedlesstreshold }, растение теряет семена. Попытка повысить потенцию выше { $limit } может с шансом 10% снизить урожайность
entity-effect-guidebook-plant-seeds-add =
    { $chance ->
        [1] Восстанавливает
       *[other] восстановить
    } семена растения
entity-effect-guidebook-plant-seeds-remove =
    { $chance ->
        [1] Убирает
       *[other] убрать
    } семена растения
entity-effect-guidebook-plant-mutate-chemicals =
    { $chance ->
        [1] Мутирует
       *[other] мутировать
    } растение, чтобы оно производило { $name }
