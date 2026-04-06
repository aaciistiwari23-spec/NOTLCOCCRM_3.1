using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NCC_MMS.Data.FMMigration
{
    /// <inheritdoc />
    public partial class RemoveDiscountOfferMemberBridge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DiscountOfferMembers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DiscountOfferMembers",
                columns: table => new
                {
                    DiscountOfferID = table.Column<int>(type: "INTEGER", nullable: false),
                    MemberID = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscountOfferMembers", x => new { x.DiscountOfferID, x.MemberID });
                    table.ForeignKey(
                        name: "FK_DiscountOfferMembers_DiscountOffers_DiscountOfferID",
                        column: x => x.DiscountOfferID,
                        principalTable: "DiscountOffers",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DiscountOfferMembers_Members_MemberID",
                        column: x => x.MemberID,
                        principalTable: "Members",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DiscountOfferMembers_MemberID",
                table: "DiscountOfferMembers",
                column: "MemberID");
        }
    }
}
