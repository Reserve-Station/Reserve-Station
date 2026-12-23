entity-effect-guidebook-modify-disgust =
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
    } уровень отвращения на { $amount }
