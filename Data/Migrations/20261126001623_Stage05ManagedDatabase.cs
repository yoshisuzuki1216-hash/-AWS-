using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalCloudLab.Data.Migrations
{
    /// <inheritdoc />
    public partial class Stage05ManagedDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ManagedDatabase",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Engine = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false),
                    SubnetId = table.Column<string>(type: "TEXT", nullable: false),
                    SecurityGroupId = table.Column<string>(type: "TEXT", nullable: false),
                    Endpoint = table.Column<string>(type: "TEXT", nullable: false),
                    Port = table.Column<int>(type: "INTEGER", nullable: false),
                    State = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManagedDatabase", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ManagedDatabase_SecurityGroups_SecurityGroupId_VpcId",
                        columns: x => new { x.SecurityGroupId, x.VpcId },
                        principalTable: "SecurityGroups",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ManagedDatabase_Subnets_SubnetId_VpcId",
                        columns: x => new { x.SubnetId, x.VpcId },
                        principalTable: "Subnets",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DatabaseQueryLog",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    DatabaseId = table.Column<string>(type: "TEXT", nullable: false),
                    InstanceId = table.Column<string>(type: "TEXT", nullable: false),
                    Operation = table.Column<string>(type: "TEXT", nullable: false),
                    At = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatabaseQueryLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DatabaseQueryLog_ManagedDatabase_DatabaseId",
                        column: x => x.DatabaseId,
                        principalTable: "ManagedDatabase",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DatabaseSession",
                columns: table => new
                {
                    InstanceId = table.Column<string>(type: "TEXT", nullable: false),
                    DatabaseId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatabaseSession", x => x.InstanceId);
                    table.ForeignKey(
                        name: "FK_DatabaseSession_Instances_InstanceId",
                        column: x => x.InstanceId,
                        principalTable: "Instances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DatabaseSession_ManagedDatabase_DatabaseId",
                        column: x => x.DatabaseId,
                        principalTable: "ManagedDatabase",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DatabaseQueryLog_DatabaseId",
                table: "DatabaseQueryLog",
                column: "DatabaseId");

            migrationBuilder.CreateIndex(
                name: "IX_DatabaseSession_DatabaseId",
                table: "DatabaseSession",
                column: "DatabaseId");

            migrationBuilder.CreateIndex(
                name: "IX_ManagedDatabase_Endpoint",
                table: "ManagedDatabase",
                column: "Endpoint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ManagedDatabase_Name",
                table: "ManagedDatabase",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ManagedDatabase_SecurityGroupId_VpcId",
                table: "ManagedDatabase",
                columns: new[] { "SecurityGroupId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_ManagedDatabase_SubnetId_VpcId",
                table: "ManagedDatabase",
                columns: new[] { "SubnetId", "VpcId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DatabaseQueryLog");

            migrationBuilder.DropTable(
                name: "DatabaseSession");

            migrationBuilder.DropTable(
                name: "ManagedDatabase");
        }
    }
}
