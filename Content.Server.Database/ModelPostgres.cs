// SPDX-License-Identifier: MIT

using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql;

namespace Content.Server.Database
{
    public sealed class PostgresServerDbContext : ServerDbContext
    {
        public PostgresServerDbContext(DbContextOptions<PostgresServerDbContext> options) : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder options)
        {
            ((IDbContextOptionsBuilderInfrastructure) options).AddOrUpdateExtension(new SnakeCaseExtension());

            options.ConfigureWarnings(x =>
            {
                x.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning);
#if DEBUG
                // for tests
                x.Ignore(CoreEventId.SensitiveDataLoggingEnabledWarning);
#endif
            });

#if DEBUG
            options.EnableSensitiveDataLogging();
#endif
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ReSharper disable StringLiteralTypo
            // Enforce that an address cannot be IPv6-mapped IPv4.
            // So that IPv4 addresses are consistent between separate-socket and dual-stack socket modes.
            modelBuilder.Entity<BanAddress>().ToTable(t =>
                t.HasCheckConstraint("AddressNotIPv6MappedIPv4", "NOT inet '::ffff:0.0.0.0/96' >>= address"));

            modelBuilder.Entity<Player>().ToTable(t =>
                t.HasCheckConstraint("LastSeenAddressNotIPv6MappedIPv4",
                    "NOT inet '::ffff:0.0.0.0/96' >>= last_seen_address"));

            modelBuilder.Entity<ConnectionLog>().ToTable(t =>
                t.HasCheckConstraint("AddressNotIPv6MappedIPv4",
                    "NOT inet '::ffff:0.0.0.0/96' >>= address"));

#if PRIVATE_MODULE
            modelBuilder.Entity<ClientCacheTag>().ToTable(t =>
                t.HasCheckConstraint("LastIpNotIPv6MappedIPv4",
                    "NOT inet '::ffff:0.0.0.0/96' >>= last_ip"));

            modelBuilder.Entity<ClientPipelineReport>().ToTable(t =>
                t.HasCheckConstraint("IpAddressNotIPv6MappedIPv4",
                    "NOT inet '::ffff:0.0.0.0/96' >>= ip_address"));

            var utcDateTimeOffsetConverter = new ValueConverter<DateTimeOffset, DateTimeOffset>(
                v => v.ToUniversalTime(),
                v => v);

            modelBuilder.Entity<ClientCacheTag>().Property(t => t.IssuedAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientCacheTag>().Property(t => t.LastSeenAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientCacheTagLink>().Property(u => u.FirstSeenAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientCacheTagLink>().Property(u => u.LastSeenAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientPipelineReport>().Property(t => t.RecordedAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientCorrelationEvent>().Property(a => a.CreatedAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientSessionHold>().Property(b => b.CreatedAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientSessionHold>().Property(b => b.ExpiresAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientSessionHold>().Property(b => b.RevokedAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientSessionHold>().Property(b => b.LastTriggeredAt).HasConversion(utcDateTimeOffsetConverter);
            modelBuilder.Entity<ClientSessionHold>().Property(b => b.LastAuditLoggedAt).HasConversion(utcDateTimeOffsetConverter);
#endif

            // ReSharper restore StringLiteralTypo

            modelBuilder.Entity<AdminLog>()
                .HasIndex(l => l.Message)
                .HasMethod("GIN")
                .IsTsVectorExpressionIndex("english");

            foreach(var entity in modelBuilder.Model.GetEntityTypes())
            {
                foreach(var property in entity.GetProperties())
                {
                    if (property.FieldInfo?.FieldType == typeof(DateTime) || property.FieldInfo?.FieldType == typeof(DateTime?))
                        property.SetColumnType("timestamp with time zone");
                }
            }
        }

        public override IQueryable<AdminLog> SearchLogs(IQueryable<AdminLog> query, string searchText)
        {
            return query.Where(log => EF.Functions.ToTsVector("english", log.Message).Matches(searchText));
        }

        public override int CountAdminLogs()
        {
            using var command = new NpgsqlCommand("SELECT reltuples FROM pg_class WHERE relname = 'admin_log';", (NpgsqlConnection?) Database.GetDbConnection());

            Database.GetDbConnection().Open();
            var count = Convert.ToInt32((float) (command.ExecuteScalar() ?? 0));
            Database.GetDbConnection().Close();
            return count;
        }
    }
}