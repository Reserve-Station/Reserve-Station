# SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
#
# SPDX-License-Identifier: AGPL-3.0-or-later

ent-BluespaceDiskCase = блюспейс { ent-DiskCase }
    .desc = Кейс для CD-дисков с блюспейс-карманом внутри. Вмещает целую дискографию в объём двух дисков.

ent-BluespaceDiskCaseFilled = { ent-BluespaceDiskCase }
    .desc = { ent-BluespaceDiskCase.desc }
    .suffix = Заполненный, Случайный
