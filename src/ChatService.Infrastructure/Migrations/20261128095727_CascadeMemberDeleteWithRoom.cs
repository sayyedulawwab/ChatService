using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChatService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CascadeMemberDeleteWithRoom : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_members_room_room_id",
                table: "members");

            migrationBuilder.AddForeignKey(
                name: "fk_members_room_room_id",
                table: "members",
                column: "room_id",
                principalTable: "rooms",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_members_room_room_id",
                table: "members");

            migrationBuilder.AddForeignKey(
                name: "fk_members_room_room_id",
                table: "members",
                column: "room_id",
                principalTable: "rooms",
                principalColumn: "id");
        }
    }
}
