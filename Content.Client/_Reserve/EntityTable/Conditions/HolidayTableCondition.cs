// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityTable;
using Content.Shared.EntityTable.Conditions;
using Content.Shared.EntityTable.EntitySelectors;
using Robust.Shared.Prototypes;

namespace Content.Client._Reserve.EntityTable.Conditions;

/// <summary>
///     Client counterpart of the server-only HolidayTableCondition in Content.Goobstation.Server,
///     so the client can read entity tables that use it. Tables are only rolled on the server.
/// </summary>
public sealed partial class HolidayTableCondition : EntityTableCondition
{
    [DataField]
    public List<string> Holidays = [];

    protected override bool EvaluateImplementation(EntityTableSelector root,
        IEntityManager entMan,
        IPrototypeManager proto,
        EntityTableContext ctx)
    {
        return false;
    }
}
