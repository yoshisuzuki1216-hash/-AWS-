using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalCloudLab.Data.Migrations
{
    /// <inheritdoc />
    public partial class Stage04ObjectStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LabBucket",
                columns: table => new
                {
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Owner = table.Column<string>(type: "TEXT", nullable: false),
                    PublicRead = table.Column<bool>(type: "INTEGER", nullable: false),
                    Reader = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabBucket", x => x.Name);
                    table.ForeignKey(
                        name: "FK_LabBucket_Users_Owner",
                        column: x => x.Owner,
                        principalTable: "Users",
                        principalColumn: "Name",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LabObject",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Bucket = table.Column<string>(type: "TEXT", nullable: false),
                    Key = table.Column<string>(type: "TEXT", nullable: false),
                    Size = table.Column<long>(type: "INTEGER", nullable: false),
                    MediaType = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabObject", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LabObject_LabBucket_Bucket",
                        column: x => x.Bucket,
                        principalTable: "LabBucket",
                        principalColumn: "Name",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LabBucket_Owner",
                table: "LabBucket",
                column: "Owner");

            migrationBuilder.CreateIndex(
                name: "IX_LabObject_Bucket_Key",
                table: "LabObject",
                columns: new[] { "Bucket", "Key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LabObject");

            migrationBuilder.DropTable(
                name: "LabBucket");
        }
    }
}
