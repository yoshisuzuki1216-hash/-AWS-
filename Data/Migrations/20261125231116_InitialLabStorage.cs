using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalCloudLab.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialLabStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Name);
                });

            migrationBuilder.CreateTable(
                name: "Vpcs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Cidr = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vpcs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActivityLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    User = table.Column<string>(type: "TEXT", nullable: false),
                    Resource = table.Column<string>(type: "TEXT", nullable: false),
                    Action = table.Column<string>(type: "TEXT", nullable: false),
                    At = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActivityLogs_Users_User",
                        column: x => x.User,
                        principalTable: "Users",
                        principalColumn: "Name",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SecurityGroups",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecurityGroups", x => x.Id);
                    table.UniqueConstraint("AK_SecurityGroups_Id_VpcId", x => new { x.Id, x.VpcId });
                    table.ForeignKey(
                        name: "FK_SecurityGroups_Vpcs_VpcId",
                        column: x => x.VpcId,
                        principalTable: "Vpcs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Subnets",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false),
                    Cidr = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subnets", x => x.Id);
                    table.UniqueConstraint("AK_Subnets_Id_VpcId", x => new { x.Id, x.VpcId });
                    table.ForeignKey(
                        name: "FK_Subnets_Vpcs_VpcId",
                        column: x => x.VpcId,
                        principalTable: "Vpcs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InboundRules",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    Port = table.Column<int>(type: "INTEGER", nullable: false),
                    Source = table.Column<string>(type: "TEXT", nullable: false),
                    SecurityGroupId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InboundRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InboundRules_SecurityGroups_SecurityGroupId",
                        column: x => x.SecurityGroupId,
                        principalTable: "SecurityGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Instances",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Gateway = table.Column<string>(type: "TEXT", nullable: false),
                    Prefix = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Os = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    State = table.Column<string>(type: "TEXT", nullable: false),
                    PrivateIp = table.Column<string>(type: "TEXT", nullable: false),
                    PublicIp = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false),
                    SubnetId = table.Column<string>(type: "TEXT", nullable: false),
                    SecurityGroupId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Instances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Instances_SecurityGroups_SecurityGroupId_VpcId",
                        columns: x => new { x.SecurityGroupId, x.VpcId },
                        principalTable: "SecurityGroups",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Instances_Subnets_SubnetId_VpcId",
                        columns: x => new { x.SubnetId, x.VpcId },
                        principalTable: "Subnets",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Instances_Vpcs_VpcId",
                        column: x => x.VpcId,
                        principalTable: "Vpcs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InstanceRuntime",
                columns: table => new
                {
                    InstanceId = table.Column<string>(type: "TEXT", nullable: false),
                    Cwd = table.Column<string>(type: "TEXT", nullable: false),
                    Packages = table.Column<string>(type: "TEXT", nullable: false),
                    Services = table.Column<string>(type: "TEXT", nullable: false),
                    Files = table.Column<string>(type: "TEXT", nullable: false),
                    History = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstanceRuntime", x => x.InstanceId);
                    table.ForeignKey(
                        name: "FK_InstanceRuntime_Instances_InstanceId",
                        column: x => x.InstanceId,
                        principalTable: "Instances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Vpcs",
                columns: new[] { "Id", "Cidr", "Name" },
                values: new object[] { "vpc-a7218fd3", "10.0.0.0/16", "main-vpc" });

            migrationBuilder.InsertData(
                table: "SecurityGroups",
                columns: new[] { "Id", "Name", "VpcId" },
                values: new object[] { "sg-291fa813", "web-sg", "vpc-a7218fd3" });

            migrationBuilder.InsertData(
                table: "Subnets",
                columns: new[] { "Id", "Cidr", "Name", "Type", "VpcId" },
                values: new object[] { "subnet-82ac891f", "10.0.1.0/24", "public-subnet", "Public", "vpc-a7218fd3" });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_User",
                table: "ActivityLogs",
                column: "User");

            migrationBuilder.CreateIndex(
                name: "IX_InboundRules_SecurityGroupId_Port_Source",
                table: "InboundRules",
                columns: new[] { "SecurityGroupId", "Port", "Source" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Instances_PrivateIp",
                table: "Instances",
                column: "PrivateIp",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Instances_SecurityGroupId_VpcId",
                table: "Instances",
                columns: new[] { "SecurityGroupId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_Instances_SubnetId_VpcId",
                table: "Instances",
                columns: new[] { "SubnetId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_Instances_VpcId",
                table: "Instances",
                column: "VpcId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityGroups_VpcId",
                table: "SecurityGroups",
                column: "VpcId");

            migrationBuilder.CreateIndex(
                name: "IX_Subnets_VpcId",
                table: "Subnets",
                column: "VpcId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityLogs");

            migrationBuilder.DropTable(
                name: "InboundRules");

            migrationBuilder.DropTable(
                name: "InstanceRuntime");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Instances");

            migrationBuilder.DropTable(
                name: "SecurityGroups");

            migrationBuilder.DropTable(
                name: "Subnets");

            migrationBuilder.DropTable(
                name: "Vpcs");
        }
    }
}
