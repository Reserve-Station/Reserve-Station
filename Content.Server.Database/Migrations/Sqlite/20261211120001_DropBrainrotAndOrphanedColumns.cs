// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class DropBrainrotAndOrphanedColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "brainrot_triggers");

            migrationBuilder.DropColumn(
                name: "ghost_id",
                table: "preference");

            migrationBuilder.DropColumn(
                name: "bark_pause",
                table: "profile");

            migrationBuilder.DropColumn(
                name: "bark_pitch",
                table: "profile");

            migrationBuilder.DropColumn(
                name: "bark_pitch_variance",
                table: "profile");

            migrationBuilder.DropColumn(
                name: "bark_volume",
                table: "profile");

            migrationBuilder.DropColumn(
                name: "voice",
                table: "profile");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "bark_pause",
                table: "profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: (byte) 0);

            migrationBuilder.AddColumn<byte>(
                name: "bark_pitch",
                table: "profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: (byte) 0);

            migrationBuilder.AddColumn<byte>(
                name: "bark_pitch_variance",
                table: "profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: (byte) 0);

            migrationBuilder.AddColumn<byte>(
                name: "bark_volume",
                table: "profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: (byte) 0);

            migrationBuilder.AddColumn<string>(
                name: "voice",
                table: "profile",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ghost_id",
                table: "preference",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "brainrot_triggers",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    trigger = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brainrot_triggers", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_brainrot_triggers_trigger",
                table: "brainrot_triggers",
                column: "trigger",
                unique: true);
        }
    }
}
