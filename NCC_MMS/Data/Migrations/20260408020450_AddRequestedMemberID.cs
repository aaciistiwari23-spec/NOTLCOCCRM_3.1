using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NCC_MMS.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRequestedMemberID : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RequestedMemberID",
                table: "AspNetUsers",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequestedMemberID",
                table: "AspNetUsers");
        }
    }
}
