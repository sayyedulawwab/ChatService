using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChatService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomPrivacyAndInviteCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "password_hash",
                table: "rooms",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "invite_code",
                table: "rooms",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            // Give rooms created before this migration their own invite code before the unique index.
            // An invite code bypasses a private room's password, so it comes from a cryptographic source.
            migrationBuilder.Sql("UPDATE rooms SET invite_code = substr(replace(gen_random_uuid()::text, '-', ''), 1, 16) WHERE invite_code = '';");

            migrationBuilder.CreateIndex(
                name: "ix_rooms_invite_code",
                table: "rooms",
                column: "invite_code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_rooms_invite_code",
                table: "rooms");

            migrationBuilder.DropColumn(
                name: "invite_code",
                table: "rooms");

            migrationBuilder.AlterColumn<string>(
                name: "password_hash",
                table: "rooms",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
