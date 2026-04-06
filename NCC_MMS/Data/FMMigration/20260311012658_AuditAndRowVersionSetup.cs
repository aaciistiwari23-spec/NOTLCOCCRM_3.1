using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NCC_MMS.Data.FMMigration
{
    /// <inheritdoc />
    public partial class AuditAndRowVersionSetup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DiscountOffers_Members_MemberID",
                table: "DiscountOffers");

            migrationBuilder.DropIndex(
                name: "IX_DiscountOffers_MemberID",
                table: "DiscountOffers");

            migrationBuilder.DropColumn(
                name: "MemberID",
                table: "DiscountOffers");

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "Members",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                table: "Members",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Members",
                type: "BLOB",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "Members",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedOn",
                table: "Members",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "DiscountOffers",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                table: "DiscountOffers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "DiscountOffers",
                type: "BLOB",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "DiscountOffers",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedOn",
                table: "DiscountOffers",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "UpdatedOn",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "DiscountOffers");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                table: "DiscountOffers");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "DiscountOffers");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "DiscountOffers");

            migrationBuilder.DropColumn(
                name: "UpdatedOn",
                table: "DiscountOffers");

            migrationBuilder.AddColumn<int>(
                name: "MemberID",
                table: "DiscountOffers",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DiscountOffers_MemberID",
                table: "DiscountOffers",
                column: "MemberID");

            migrationBuilder.AddForeignKey(
                name: "FK_DiscountOffers_Members_MemberID",
                table: "DiscountOffers",
                column: "MemberID",
                principalTable: "Members",
                principalColumn: "ID");
        }
    }
}
