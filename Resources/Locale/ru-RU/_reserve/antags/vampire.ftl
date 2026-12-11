# Base actions

alerts-vampire-blood-name = Кровавое опьянение
alerts-vampire-blood-desc = Показывает, сколько крови вы выпили. Выпустите клыки и нажмите ЛКМ по цели, чтобы пить кровь.
alerts-vampire-fed-name = Сытость кровью
alerts-vampire-fed-desc = Текущая “сытость” кровью. Пейте кровь, чтобы не голодать.
alerts-vampire-fangs-name = Клыки выпущены
alerts-vampire-fangs-desc = Ваши клыки выпущены. Нажмите ЛКМ по цели, чтобы пить кровь.
vampire-fangs-extended = Вы выпускаете клыки.
vampire-fangs-extended-others = { CAPITALIZE(THE($vampire)) } обнажает острые клыки.
vampire-fangs-retracted = Вы прячете клыки.

roles-antag-vampire-name = Вампир
roles-antag-vampire-description = Питайтесь экипажем. Выпустите клыки и пейте их кровь.
roles-antag-vampire-thrall-name = Слуга вампира
roles-antag-vampire-thrall-description = Подчиняйтесь своему хозяину-вампиру.
role-subtype-vampire = Вампир
role-subtype-vampire-thrall = Слуга вампира
vampire-thrall-admin-note = хозяин: { $master }
vampire-thrall-admin-note-other-roles = { $note }, также: { $roles }

vampire-roundend-name = вампир

vampire-drink-start = Вы вонзаете клыки в { CAPITALIZE(THE($target)) }.
vampire-drink-start-target = { CAPITALIZE(THE($vampire)) } вонзает клыки в вашу шею!
vampire-drink-start-others = { CAPITALIZE(THE($vampire)) } вонзает клыки в шею { THE($target) }!
vampire-drink-no-progression = В этой крови нет разума. Она утоляет голод, но не делает вас сильнее.
vampire-not-enough-blood = Недостаточно крови.
vampire-mouth-covered = Ваш рот закрыт!
vampire-drink-invalid-target = Нельзя пить кровь у вампиров и их треллов.
vampire-target-protected-by-faith = Этого человека защищает вера!
vampire-drink-target-maxed = Вы уже выпили у этой цели { $amount } единиц крови.
vampire-drink-target-hard-max = Вы выпили максимум крови у этой цели ({ $amount } единиц).
vampire-full-power-achieved = Ваша вампирская сущность достигает полной силы!
vampire-umbrae-full-power-fov = Тени склоняются перед вашей волей. Теперь вы видите сквозь стены!

vampire-role-greeting =
    Вы — вампир!
    Жажда крови заставляет вас охотиться на экипаж. Используйте способности, чтобы обращать других.
    Ваши клыки позволяют пить кровь людей. Кровь лечит и открывает новые силы.
    Найдите, чего хотите добиться в эту смену!

# Objectives
objective-issuer-vampire = [color=crimson]Вампир[/color]
objective-condition-drain-title = Выпейте { $count } единиц крови
objective-condition-drain-description = Выпейте { $count } единиц крови у членов экипажа с помощью клыков.
objective-vampire-thrall-obey-master-title = Подчиняйтесь своему хозяину, { $targetName }.

# Class selection action
action-vampire-class-select = Выбрать класс вампира
action-vampire-class-select-desc = Выберите свой подкласс вампира

# Round end statistics
roundend-prepend-vampire-drained-low = Вампиры почти не питались в эту смену, выпив всего { $blood } единиц крови.
roundend-prepend-vampire-drained-medium = Вампиры неплохо поели, выпив { $blood } единиц крови.
roundend-prepend-vampire-drained-high = Вампиры устроили пир, выпив { $blood } единиц крови!
roundend-prepend-vampire-drained-critical = Вампиры сорвались в кровавую вакханалию, выпив невероятные { $blood } единиц крови!
roundend-prepend-vampire-drained = Ни один вампир не смог выпить заметное количество крови в этом раунде.
roundend-prepend-vampire-drained-named = Самым кровожадным вампиром был { $name }, выпив { $number } единиц крови.

# Vampire class selection tooltips
vampire-class-hemomancer-tooltip =
    Хемомант
    Фокус на магии крови и управлении кровью вокруг вас
vampire-class-umbrae-tooltip =
    Умбра
    Фокус на темноте, скрытности, засадах и мобильности
vampire-class-gargantua-tooltip =
    Гаргантюа
    Фокус на выживаемости и уроне в ближнем бою
vampire-class-dantalion-tooltip =
    Данталион
    Фокус на треллах и иллюзиях

# Hemomancer abilities
action-vampire-hemomancer-tendrils-wrong-place = Нельзя применить здесь.
action-vampire-blood-barrier-wrong-place = Нельзя поставить барьеры здесь.
action-vampire-sanguine-pool-already-in = Вы уже в форме кровавой лужи!
action-vampire-sanguine-pool-invalid-tile = Здесь нельзя стать кровавой лужей.
action-vampire-sanguine-pool-enter = Вы превращаетесь в лужу крови!
action-vampire-sanguine-pool-exit = Вы собираетесь обратно из лужи крови!
vampire-space-burn-warning = Жестокий свет пустоты обжигает вашу нежить!
action-vampire-blood-eruption-activated = Вы заставляете кровь вокруг извергнуться шипами!
action-vampire-blood-bringers-rite-not-enough-power = Ваша сила недостаточна (нужно >1000 общей крови и 8 уникальных жертв).
action-vampire-blood-brighters-rite-not-enough-blood = Недостаточно крови для активации ритуала.
action-vampire-blood-bringers-rite-start = Ритуал Кровавого Вестника активирован!
action-vampire-blood-bringers-rite-stop = Ритуал Кровавого Вестника деактивирован.
action-vampire-blood-bringers-rite-stop-blood = Ритуал деактивирован — недостаточно крови.

vampire-locate-result = Ваши чувства ведут к { $target }: { $location }.
vampire-locate-not-same-sector = Этот человек не находится в вашем секторе.
vampire-locate-unknown = Неизвестная зона
vampire-locate-no-targets = На этом секторе не ощущается добычи.
predator-sense-title = Чутьё хищника
vampire-locate-search-placeholder = Поиск...
vampiric-claws-remove-popup = Вы заставляете когти исчезнуть.

# Umbrae abilities
action-vampire-cloak-of-darkness-start = Вы сливаетесь с тенями!
action-vampire-cloak-of-darkness-stop = Вы выходите из теней.
action-vampire-shadow-snare-placed = Вы ставите теневую ловушку.
action-vampire-shadow-snare-wrong-place = Здесь нельзя поставить ловушку.
action-vampire-shadow-snare-scatter = Вы рассеяли теневую ловушку.
vampire-shadow-snare-oldest-removed = Ваша старая ловушка рассеивается.
ent-shadow-snare-ensnare = теневая ловушка
action-vampire-shadow-anchor-returned = Вы возвращаетесь к теневому якорю.
action-vampire-shadow-anchor-installed = Вы закрепляете место в тенях.
action-vampire-shadow-boxing-start = Вы начинаете теневой бокс.
action-vampire-shadow-boxing-stop = Теневой бокс прекращён.
action-vampire-shadow-boxing-ends = Теневой бокс заканчивается.
action-vampire-dark-passage-wrong-place = Тьма здесь непроницаема...
action-vampire-dark-passage-activated = Вы скользите сквозь тьму...
action-vampire-extinguish-activated = Вы поглощаете свет вокруг себя...({ $count })
action-vampire-eternal-darkness-not-enough-blood = У вас закончилась кровь, чтобы поддерживать вечную тьму.
action-vampire-eternal-darkness-start = Вы сотворяете вечную тьму...
action-vampire-eternal-darkness-stop = Вечная тьма рассеивается...

# Dantalion
vampire-enthrall-start = Вы проникаете в разум { CAPITALIZE(THE($target)) }...
vampire-enthrall-success = { CAPITALIZE(THE($target)) } преклоняет колено и становится вашим треллом.
vampire-enthrall-target = Ваш разум подавлен вампирской властью!
vampire-enthrall-limit = Вы не можете контролировать больше треллов.
vampire-enthrall-invalid = Эту цель нельзя поработить.
vampire-thrall-released = Вампирская хватка над вашим разумом ослабевает.

vampire-pacify-invalid = Эту цель нельзя умиротворить.
vampire-pacify-success = { CAPITALIZE(THE($target)) } поддаётся вашей подавляющей безмятежности.
vampire-pacify-target = Сокрушительное спокойствие топит вашу волю к борьбе!

vampire-subspace-swap-thrall = Нельзя менять местами своих треллов.
vampire-subspace-swap-dead = Этот разум вне вашей досягаемости.
vampire-subspace-swap-failed = Подпространственный разлом бесполезно гаснет.
vampire-subspace-swap-success = Пространство изгибается — вы меняетесь местами с { CAPITALIZE(THE($target)) }!
vampire-subspace-swap-target = Реальность искажается, и вас вырывает в новую позицию!

vampire-rally-thralls-success =
    { $count ->
        [one] Ваш зов возвращает трелла на вашу сторону!
       *[other] Ваш зов возвращает { $count } треллов на вашу сторону!
    }
vampire-rally-thralls-none = Ни один из ваших треллов не может ответить на зов.
vampire-thrall-holy-water-freed = Святая вода очищает ваш разум от вампирской власти!
vampire-blood-bond-start = Реки крови связывают вас с треллами.
vampire-blood-bond-stop = Вы ослабляете кровавую связь.
vampire-blood-bond-no-thralls = У вас нет треллов для связи.
vampire-blood-bond-stop-blood = Связь рвётся — у вас недостаточно крови.
action-vampire-not-enough-power = Ваша сила недостаточна (нужно >1000 общей крови и 8 уникальных жертв).

# Gargantua
vampire-blood-swell-start = Ваши мышцы набухают от нечестивой силы!
vampire-blood-swell-end = Кровавая ярость утихает.
vampire-blood-rush-start = Кровь бурлит в ваших жилах!
vampire-blood-rush-end = Ваша сверхъестественная скорость угасает.
vampire-seismic-stomp-activate = Земля содрогается от вашей ярости!
vampire-overwhelming-force-start = Ваше присутствие становится неодолимым.
vampire-overwhelming-force-stop = Вы расслабляете железную хватку.
vampire-overwhelming-force-too-heavy = Этот объект слишком тяжёлый, чтобы сдвинуть!
vampire-overwhelming-force-door-pried = Вы выламываете дверь грубой силой.
vampire-demonic-grasp-hit = Демонический коготь хватает вас!
vampire-demonic-grasp-pull = Коготь тащит вас к вампиру!
vampire-charge-start = Вы срываетесь вперёд неудержимым рывком!
vampire-charge-impact = Вы врезаетесь в { CAPITALIZE(THE($target)) } с сокрушительной силой!
vampire-blood-swell-cancel-shoot = Ваши пальцы не пролезают в спусковую скобу!!
vampire-holy-place-burn = Святая земля обжигает вашу нечестивую плоть!

alerts-vampire-blood-swell-name = Кровавое набухание
alerts-vampire-blood-swell-desc = Ваши мышцы переполняет нечестивая сила.
alerts-vampire-blood-rush-name = Кровавый рывок
alerts-vampire-blood-rush-desc = Сверхъестественная скорость течёт по вашим конечностям.

# region Админ-панель антагонистов

admin-verb-text-make-vampire = Сделать вампиром
admin-verb-make-vampire = Сделать цель вампиром.

# endregion

# region Записи в руководстве

guide-entry-vampire = Вампир
guide-entry-vampire-progression = Прогрессия вампира
guide-entry-vampire-classes = Классы вампира
guide-entry-vampire-counterplay = Противодействие вампиру

mind-role-vampire-name = Роль вампира
objective-vampire-survive-name = Выжить
objective-vampire-survive-desc = Я должен выжить любой ценой.
objective-vampire-escape-name = Эвакуироваться живым и без оков.
objective-vampire-escape-desc = Мне нужно покинуть станцию на эвакуационном шаттле, не будучи задержанным.
objective-vampire-kill-random-desc = Любыми средствами не дайте цели добраться до Центкома.
objective-vampire-thrall-obey-name = Подчиняйся своему хозяину
objective-vampire-thrall-obey-desc = Вы обращены в трелла. Следуйте приказам своего хозяина.

# endregion

# region Сущности

ent-VampiricClawsItem = вампирские когти
    .desc = Когти, выкованные из крови. Вытягивают витэ при ударе и исчезают после 15 атак или рассеивания.
ent-VampireDecoyEntity = вампирская приманка
ent-MobVampireSanguinePool = кровавый сгусток
    .desc = Разумная лужа вампирской крови.

# Objectives
ent-VampireSurviveObjective = Выжить
    .desc = Доживите до конца смены.
ent-VampireEscapeObjective = Сбежать
    .desc = Улетите живым на эвакуационном шаттле.
ent-VampireKillRandomPersonObjective = { ent-BaseKillObjective }
    .desc = Устраните свою цель и убедитесь, что она не улетит живой.
ent-VampireThrallObeyMasterObjective = Подчиняйтесь своему хозяину
    .desc = Выполняйте приказы хозяина превыше всего.

# endregion

# region Действия

ent-ActionVampireToggleFangs = Клыки (переключение)
    .desc = Выпустить или убрать клыки для питья крови у жертв.
ent-ActionVampireGlare = Взгляд (бесплатно)
    .desc = Парализует и заставляет молчать ближайшие цели, нанося им урон по выносливости со временем.
ent-ActionVampireRejuvenateI = Регенерация (бесплатно)
    .desc = Мгновенно снимает оглушение и восстанавливает 100 урона по выносливости.
ent-ActionVampireRejuvenateII = Регенерация (бесплатно)
    .desc = Мгновенно снимает оглушение, восстанавливает 100 выносливости, очищает вредные реагенты (10 ед.) и лечит урон.
ent-ActionClassSelectId = Выбрать класс вампира
    .desc = Выберите свой подкласс вампира.

# Hemomancer

ent-ActionVampireHemomancerClaws = Вампирские когти (30)
    .desc = Выращивает одноручные кровавые когти (каждый удар даёт +5 крови). Нажмите снова, чтобы бесплатно втянуть.
ent-ActionVampireSanguinePool = Кровавый сгусток
    .desc = Превращает вас в лужу крови на 8 секунд, позволяя проходить через двери и окна.
ent-ActionVampireHemomancerTendrils = Кровавые щупальца
    .desc = После короткой задержки в области 3x3 вырываются щупальца, отравляя и сильно замедляя жертв.
ent-ActionVampireBloodBarrier = Кровавый барьер
    .desc = Задаёт две точки (до 3.2 тайла) и возводит линию кровавых стен. Вампиры и священник проходят сквозь них.
ent-ActionVampirePredatorSense = Чутьё хищника
    .desc = Выследите свою добычу, ей негде спрятаться...
ent-ActionVampireBloodEruption = Кровавое извержение (100)
    .desc = Любая кровь в радиусе 4 тайлов извергается, нанося 50 дробящего урона стоящим на ней.
ent-ActionVampireBloodBringersRite = Ритуал Кровавого Вестника (переключение)
    .desc = При активации все рядом начинают сильно кровоточить. Вы пьёте их кровь и исцеляетесь.

# Umbrae

ent-ActionVampireCloakOfDarkness = Покров тьмы (переключение)
    .desc = Невидимость и +50% скорости, зависящие от освещения. Срывается огнём и даёт +10% уязвимости к жару и току.
ent-ActionVampireShadowSnare = Теневая ловушка (20)
    .desc = Ставит теневую ловушку: бьёт, ослепляет, замедляет, гасит фонари цели и тает на ярком свету за 5 секунд.
ent-ActionVampireShadowAnchor = Теневой якорь (20)
    .desc = Ставит маяк на 2 минуты. Повторное нажатие вернёт к нему, а по таймеру создаст двойника и скроет вас на 4 секунды.
ent-ActionVampireShadowBoxing = Теневой бокс (50)
    .desc = Прикажите теневым летучим мышам избивать цель. Вы должны оставаться в пределах 4 тайлов.
ent-ActionVampireDarkPassage = Тёмный проход (20)
    .desc = Телепортирует в выбранную точку через тени.
ent-ActionVampireExtinguish = Погасить свет (0)
    .desc = Уничтожает лампы и гасит переносные фонари в радиусе 4 тайлов, давая 5 крови за каждый.
ent-ActionVampireEternalDarkness = Вечная тьма (переключение)
    .desc = Погружает зону во тьму, охлаждает людей и вдвое ослабляет урон лазеров в радиусе 8 тайлов (нужна полная сила).

# Dantalion

ent-ActionVampireEnthrall = Порабощение (150)
    .desc = Канал 15 секунд на гуманоиде, чтобы подчинить его вашей воле. Срывается, если кто-то из вас двинется.
ent-ActionVampirePacify = Умиротворение (30)
    .desc = Наполняет разум жертвы блаженством, пацифицируя её на 40 секунд.
ent-ActionVampireSubspaceSwap = Подпространственный обмен (30)
    .desc = Выберите цель в радиусе 7 тайлов, поменяйтесь с ней местами и замедлите её на 4 секунды.
ent-ActionVampireDecoy = Приманка (30)
    .desc = Оставляет вашего двойника-иллюзию, ослепляющую атакующих при ударе, пока вы скрываетесь в невидимости.
ent-ActionVampireRallyThralls = Сбор треллов (100)
    .desc = В радиусе 7 тайлов снимает с треллов оглушение и сон, возвращает выносливость, лечит раны и чистит яды.
ent-ActionVampireBloodBond = Кровавая связь (переключение)
    .desc = Переключает кровавую связь с ближайшими треллами, перераспределяя урон ценой 2.5 крови в секунду.
ent-ActionVampireMassHysteria = Массовая истерия (70)
    .desc = Насылает ужас на все ближайшие умы (кроме треллов), ослепляя и вызывая галлюцинации на 30 секунд.

# Gargantua

ent-ActionVampireBloodSwell = Кровавый прилив силы (30)
    .desc = На 30 секунд снижает входящий урон, сокращает длительность станов. Оружие не работает, но растёт ближний бой.
ent-ActionVampireBloodRush = Кровавый рывок (30)
    .desc = На 10 секунд увеличивает вашу скорость передвижения на 50%.
ent-ActionVampireSeismicStomp = Сейсмический топот (30)
    .desc = Ударяет по земле, сбивая и отбрасывая существ в радиусе 3 тайлов.
ent-ActionVampireOverwhelmingForce = Непреодолимая сила (переключение)
    .desc = Автоматически вскрывает обесточенные двери. Пока активно, вас нельзя толкать или тянуть. Стоит 15 крови за дверь.
ent-ActionVampireDemonicGrasp = Демоническая хватка (20)
    .desc = Запускает демоническую руку до 15 тайлов. Обездвиживает цель на 10 секунд и может притянуть в боевом режиме.
ent-ActionVampireCharge = Таран (30)
    .desc = Рывок до препятствия: сбивает существ, наносит 200 урона мехам и 500 структурного урона стенам и преградам.

# endregion

# region Эффекты

ent-VampireBloodTendrilVisual = кровавые щупальца
ent-VampireShadowBoxingPunch = теневой удар
ent-VampireBloodBarrier = кровавый барьер
    .desc = Барьер из застывшей крови, блокирующий проход.
ent-VampireSanguinePoolOut = превращение вампира (выход)
ent-VampireSanguinePoolIn = превращение вампира (вход)
ent-VampireBloodEruptionVisual = кровавое извержение
ent-VampireDrainBeam = луч высасывания
    .desc = Багровый луч, вытягивающий жизненную силу.
ent-VampireDrainBeamVisual = визуал луча высасывания
    .desc = Клиентский визуальный эффект луча высасывания вампира.
ent-VampireBloodBondBeamVisual = визуал луча кровавой связи
    .desc = Клиентский визуальный эффект луча кровавой связи вампира.
ent-VampireShadowAnchorBeacon = теневой якорь
    .desc = Пульсирующий узел тени, к которому можно вернуться.
ent-VampireShadowSnare = теневая ловушка
    .desc = Почти невидимая ловушка из уплотнённой тьмы.
ent-VampireShadowSnareEnsnare = теневые щупальца
    .desc = Тёмные щупальца, сковывающие ноги.

ent-Vampire = Вампир
    .desc = { ent-BaseGameRule.desc }

# region Изгнание, чеснок и логово

vampire-abilities-blocked-by-holy = Святая сила подавляет ваши способности!
vampire-nullification-maxed = Святая энергия переполняет вас — ваши способности временно заблокированы!
vampire-nullified-hit = Удар священного оружия подавляет вашу силу (Изгнание: { $amount }/120)!

vampire-blood-alert-popup = Кровь: { $usable } доступно | { $total } всего | Жертв: { $victims }
vampire-blood-alert-popup-nullified = Кровь: { $usable } доступно | { $total } всего | Жертв: { $victims } | Изгнание: { $nullification }/120

vampire-garlic-vomit = Запах и вкус чеснока вызывают у вас сильную тошноту!
vampire-night-vision-gained = Ваши глаза привыкли к тьме — теперь вы видите в темноте.
vampire-glare-blind = Вы не можете использовать Взгляд, пока ослеплены!

vampire-lair-only-coffin = Можно освятить только гроб.
vampire-lair-already-claimed = Этот гроб уже является чьим-то логовом.
vampire-lair-already-have = У вас уже есть освящённый гроб.
vampire-lair-creating = Вы начинаете нечестивый ритуал освящения гроба...
vampire-lair-coffin-desc = Освящённый гроб вампира, источающий холодную тьму. Восстанавливает раны и снимает изгнание, пока вы внутри.
vampire-lair-created = Гроб освящён и стал вашим логовом!
vampire-lair-missing = Ваше логово не найдено или было уничтожено!
vampire-lair-must-be-incapacitated = Телепортация в логово возможна только при тяжёлом ранении или гибели.
vampire-lair-teleported = Тьма переносит вас в спасительное укрытие вашего логова!
vampire-lair-under-attack = Ваше логово пытаются сжечь!
vampire-lair-destroyed = Ваше логово было уничтожено!

# endregion

# region Брифинги классов и чат

vampire-class-hemomancer-briefing = Вы избрали путь Гемоманта. Повелевайте собственной и чужой кровью, разрывайте врагов когтями и возводите кровавые барьеры.
vampire-class-umbrae-briefing = Вы избрали путь Умбры. Станьте едины с тенью, гасите свет и исчезайте прежде, чем враги поймут, что произошло.
vampire-class-gargantua-briefing = Вы избрали путь Гаргантюа. Сокрушайте преграды и противников чудовищной силой и стойкостью.
vampire-class-dantalion-briefing = Вы избрали путь Данталиона. Подчиняйте разум смертных, создавайте иллюзии и ведите рабов по телепатической связи (:v).

collective-mind-dantalion = Данталион

# endregion

# region Новые способности и эффекты

action-vampire-blood-barrier-too-far = Вторая точка барьера слишком далеко.
action-vampire-cloak-of-darkness-fire = Пламя срывает с вас Покров тьмы!
action-vampire-shadow-anchor-fake-recall = Ваш Теневой якорь рассыпался иллюзорным двойником, скрыв вас в тени!
action-vampire-umbral-sight-start = Ваш взгляд пронзает стены и тьму.
action-vampire-umbral-sight-stop = Вы возвращаетесь к обычному зрению.

vampire-duel-start = Кровавая арена сомкнулась вокруг вашей жертвы!
vampire-duel-target = Вокруг вас вырастают кровавые стены нечестивой дуэли!
vampire-legs-ensnared = Ваши ноги скованы — невозможно сделать рывок!

ent-ActionVampireCreateLair = Создать логово
    .desc = Освятить гроб, сделав его вашим логовом для исцеления и аварийного побега.
ent-ActionVampireTeleportLair = Вернуться в логово
    .desc = Переносит вас внутрь освящённого гроба и восстанавливает силы при критическом состоянии или смерти.
ent-ActionVampireUmbralSight = Теневое зрение
    .desc = Переключает зрение сквозь стены и темноту (требуется полная сила).
ent-ActionVampireGargantuaRejuvenate = Омоложение Гаргантюа
    .desc = Очищает кровь от ядов, снимает оглушение и пропорционально залечивает до 50 урона.
ent-ActionVampireBloodSwellII = Кровавый прилив силы II (30)
    .desc = Усиленная форма: ещё сильнее снижает физический урон и увеличивает урон в ближнем бою.
ent-ActionVampireDesecratedDuel = Осквернённая дуэль (150)
    .desc = Прыгнуть к цели и заключить вас обоих на 30 секунд внутри кровавой арены (требуется полная сила).

ent-VampireLairRune = кровавая руна логова
    .desc = Пульсирующая нечестивая печать под гробом вампира.
ent-VampireBloodBarrierPoint = метка кровавого барьера
    .desc = Застывающий сгусток крови, задающий край барьера.

# endregion

# region Цели и итоги раунда

objective-condition-bloodsuck-title = Выпить кровь у { $count } гуманоидов.
objective-condition-bloodsuck-description = Утолите жажду, выпив кровь как минимум у { $count } разных гуманоидов.

roundend-vampire-no-class = Без специализации
roundend-vampire-summary = — { $name } ({ $class }): { $blood } крови, жертв: { $victims }

# endregion
