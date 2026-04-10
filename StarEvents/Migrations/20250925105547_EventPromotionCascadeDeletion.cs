using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StarEvents.Migrations
{
    /// <inheritdoc />
    public partial class EventPromotionCascadeDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Promotions_Events_EventId",
                table: "Promotions");

            migrationBuilder.AddForeignKey(
                name: "FK_Promotions_Events_EventId",
                table: "Promotions",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Promotions_Events_EventId",
                table: "Promotions");

            migrationBuilder.AddForeignKey(
                name: "FK_Promotions_Events_EventId",
                table: "Promotions",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id");
        }
    }
}
