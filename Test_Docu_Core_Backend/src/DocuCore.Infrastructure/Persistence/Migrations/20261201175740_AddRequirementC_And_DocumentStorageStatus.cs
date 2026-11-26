using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocuCore.Infrastructure.Persistence.Migrations
{
    public partial class AddRequirementC_And_DocumentStorageStatus : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChangeDescription",
                table: "RecordTypeVersions",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PublishedAtUtc",
                table: "RecordTypeVersions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "RecordTypeVersions",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Published");

            migrationBuilder.AddColumn<string>(
                name: "StorageStatus",
                table: "Documents",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Available");

            migrationBuilder.Sql(
                "UPDATE RecordTypeVersions SET PublishedAtUtc = CreatedAtUtc WHERE PublishedAtUtc IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RecordTypeVersions_RecordTypeId_Status",
                table: "RecordTypeVersions",
                columns: new[] { "RecordTypeId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_RecordId_StorageStatus",
                table: "Documents",
                columns: new[] { "RecordId", "StorageStatus" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RecordTypeVersions_RecordTypeId_Status",
                table: "RecordTypeVersions");

            migrationBuilder.DropIndex(
                name: "IX_Documents_RecordId_StorageStatus",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "ChangeDescription",
                table: "RecordTypeVersions");

            migrationBuilder.DropColumn(
                name: "PublishedAtUtc",
                table: "RecordTypeVersions");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "RecordTypeVersions");

            migrationBuilder.DropColumn(
                name: "StorageStatus",
                table: "Documents");
        }
    }
}
