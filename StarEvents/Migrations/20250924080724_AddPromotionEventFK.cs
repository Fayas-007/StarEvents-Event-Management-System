using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StarEvents.Migrations
{
    public partial class AddPromotionEventFK : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add EventId column to Promotions table
            migrationBuilder.AddColumn<int>(
                name: "EventId",
                table: "Promotions",
                type: "int",
                nullable: true);

            // Add CreatedById column
            migrationBuilder.AddColumn<string>(
                name: "CreatedById",
                table: "Promotions",
                type: "nvarchar(max)",
                nullable: true);

            // Create index on EventId
            migrationBuilder.CreateIndex(
                name: "IX_Promotions_EventId",
                table: "Promotions",
                column: "EventId");

            // Add foreign key constraint
            migrationBuilder.AddForeignKey(
                name: "FK_Promotions_Events_EventId",
                table: "Promotions",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop foreign key
            migrationBuilder.DropForeignKey(
                name: "FK_Promotions_Events_EventId",
                table: "Promotions");

            // Drop index
            migrationBuilder.DropIndex(
                name: "IX_Promotions_EventId",
                table: "Promotions");

            // Drop columns
            migrationBuilder.DropColumn(
                name: "EventId",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "Promotions");
        }

    }
}
