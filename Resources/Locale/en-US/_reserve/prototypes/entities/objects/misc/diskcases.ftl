# SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
#
# SPDX-License-Identifier: AGPL-3.0-or-later

ent-BluespaceDiskCase = bluespace { ent-DiskCase }
    .desc = A CD case with a pocket of bluespace inside. Fits a whole discography in the space of two discs.

ent-BluespaceDiskCaseFilled = { ent-BluespaceDiskCase }
    .desc = { ent-BluespaceDiskCase.desc }
    .suffix = Filled, Random
