// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Reserve.Discord.Logger;

/// <summary>
///     Куда отправлять лог-сообщение. Каналы можно комбинировать.
/// </summary>
[Flags]
public enum DiscordLogChannel
{
    None = 0,

    /// <summary>
    ///     Только вебхук банов (<c>discord.bans_webhook</c>).
    /// </summary>
    Bans = 1 << 0,

    /// <summary>
    ///     Админские логи: бот (канал логов, иначе канал админ-чата), иначе вебхук логов, иначе вебхук админ-чата.
    /// </summary>
    AdminLogs = 1 << 1,

    /// <summary>
    ///     Админ-чат: бот (канал админ-чата), иначе вебхук админ-чата.
    /// </summary>
    AdminChat = 1 << 2,

    /// <summary>
    ///     я потом придумаю
    /// </summary>
    Custos = 1 << 3,

    /// <summary>
    ///     добавление и удаление триггеров
    /// </summary>
    Brainrot = 1 << 4,

    /// <summary>
    ///     Admin security: bot (security channel), otherwise the security webhook. No fallback, since it may contain IPs.
    /// </summary>
    AdminSecurity = 1 << 5,

    /// <summary>
    ///     Coin log: bot (coin channel, otherwise the admin logs channel, otherwise admin chat), otherwise the coin
    ///     webhook, otherwise the admin logs webhook, otherwise the admin chat webhook.
    /// </summary>
    AdminCoins = 1 << 6,
}
