# Reserve Red - AdminGuard: admin actions and one-time events in Discord

admin-guard-title-playtime = Playtime changed
admin-guard-title-rank-added = Permission group created
admin-guard-title-rank-updated = Permission group updated
admin-guard-title-rank-removed = Permission group deleted
admin-guard-title-perms-added = Admin permissions granted
admin-guard-title-perms-updated = Admin permissions changed
admin-guard-title-perms-removed = Admin permissions removed
admin-guard-title-discord-linked = Discord account linked
admin-guard-title-discord-unlinked = Discord account unlinked
admin-guard-title-perms-violation = :rotating_light: Blocked permission change attempt
admin-guard-title-session-login = Admin session started
admin-guard-title-session-reload = Admin session permissions changed
admin-guard-title-host-promoted = :warning: promotehost used

admin-guard-target = **Player:** { $target }
admin-guard-by = **Admin:** { $admin }
admin-guard-field = **{ $field }:** { $value }
admin-guard-field-changed = **{ $field }:** { $old } → { $new }
admin-guard-field-name = Name
admin-guard-field-title = Title
admin-guard-field-rank = Group
admin-guard-field-flags = Flags
admin-guard-field-suspended = Suspended
admin-guard-field-discord = Discord
admin-guard-field-reason = Reason
admin-guard-field-suppressed = Repeats
admin-guard-field-source = Source
admin-guard-field-active = Active
admin-guard-field-stealth = Stealth
admin-guard-actor = **Who:** { $actor }
admin-guard-field-address = Address
admin-guard-source-db = database
admin-guard-source-localhost = :warning: host - localhost connection (console.loginlocal)
admin-guard-source-hostuser = :warning: host - username matches console.login_host_user
admin-guard-source-promotehost = :warning: host - promotehost command
admin-guard-violation-higher-rank = tried to modify a permission group above their own permissions
admin-guard-violation-higher-admin = tried to modify an admin above their own permissions
admin-guard-violation-flags-above = tried to grant flags they do not have themselves
admin-guard-violation-rank-above = tried to assign a permission group above their own permissions
admin-guard-violation-overlap = sent the same flags as both granted and revoked (modified client)
admin-guard-perms-violation-alert = :rotating_light: { $actor } **was blocked** while changing admin permissions: { $reason }
admin-guard-perms-violation-suppressed = { $count } more { $count ->
    [one] time
   *[other] times
} in the previous { $seconds } s
admin-guard-host-login-alert = :warning: { $name } received **host** permissions (all flags, bypassing the database). Source: { $source }
admin-guard-playtime-added = - { $tracker }: **{ $minutes }** min.
admin-guard-playtime-set = - { $tracker }: set to **{ $minutes }** min.
admin-guard-none = *none*
admin-guard-never = *never*
admin-guard-unknown = *unknown*
admin-guard-no-reason = not specified

admin-guard-kick = { $admin } kicked { $target }. Reason: { $reason }
admin-guard-freeze = { $admin } froze { $target }.
admin-guard-unfreeze = { $admin } unfroze { $target }.
admin-guard-freeze-and-mute = { $admin } froze and muted { $target }.

admin-guard-admin-login = Admin **joined**: { $name }
admin-guard-admin-logout = Admin **left**: { $name }
admin-guard-admin-deadmin = { $name } **removed** their admin powers.
admin-guard-admin-readmin = { $name } **restored** their admin powers.

admin-guard-watchlist-joined = **Watchlisted player:** { $player } joined the server. ID { $id }
admin-guard-watchlist-message = **Text:** { $message }
admin-guard-watchlist-expiry = **Expires:** { $expiry }
admin-guard-userid-mismatch = { $name } is attempting to connect with a userid from { $main }.

# Coin log: one line per event, like the Discord bot's (admin.coin_discord_channel_id)
# Used when admin.coin_discord_label isn't set
admin-guard-coin = GC
admin-guard-coin-add = admin: give
admin-guard-coin-remove = admin: take
admin-guard-coin-set = admin: set balance
admin-guard-coin-transfer = transfer
admin-guard-coin-token = purchase
admin-guard-coin-token-refund = purchase failed: refund
admin-guard-coin-round = round #{ $round } results
admin-guard-coin-round-players = { $count } { $count ->
    [one] player
   *[other] players
}
admin-guard-coin-round-total = total { $total }
admin-guard-coin-round-unpaid = ⚠️ { $count } not paid
admin-guard-coin-round-failed = not paid
admin-guard-coin-round-shift = 💼 shift { $amount }
admin-guard-coin-round-shift-job = 💼 shift ({ $job }) { $amount }
admin-guard-coin-round-objectives = 🎯 objectives { $amount }
