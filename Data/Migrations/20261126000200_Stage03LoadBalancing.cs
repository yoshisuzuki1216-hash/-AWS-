using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalCloudLab.Data.Migrations
{
    /// <inheritdoc />
    public partial class Stage03LoadBalancing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Instances_Id_VpcId",
                table: "Instances",
                columns: new[] { "Id", "VpcId" });

            migrationBuilder.CreateTable(
                name: "LoadBalancer",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false),
                    DnsName = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoadBalancer", x => x.Id);
                    table.UniqueConstraint("AK_LoadBalancer_Id_VpcId", x => new { x.Id, x.VpcId });
                    table.ForeignKey(
                        name: "FK_LoadBalancer_Vpcs_VpcId",
                        column: x => x.VpcId,
                        principalTable: "Vpcs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TargetGroup",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false),
                    Path = table.Column<string>(type: "TEXT", nullable: false),
                    IntervalSeconds = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TargetGroup", x => x.Id);
                    table.UniqueConstraint("AK_TargetGroup_Id_VpcId", x => new { x.Id, x.VpcId });
                    table.ForeignKey(
                        name: "FK_TargetGroup_Vpcs_VpcId",
                        column: x => x.VpcId,
                        principalTable: "Vpcs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AlbGroup",
                columns: table => new
                {
                    AlbId = table.Column<string>(type: "TEXT", nullable: false),
                    SecurityGroupId = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlbGroup", x => new { x.AlbId, x.SecurityGroupId });
                    table.ForeignKey(
                        name: "FK_AlbGroup_LoadBalancer_AlbId_VpcId",
                        columns: x => new { x.AlbId, x.VpcId },
                        principalTable: "LoadBalancer",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AlbGroup_SecurityGroups_SecurityGroupId_VpcId",
                        columns: x => new { x.SecurityGroupId, x.VpcId },
                        principalTable: "SecurityGroups",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AlbRequestLog",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AlbId = table.Column<string>(type: "TEXT", nullable: false),
                    TargetId = table.Column<string>(type: "TEXT", nullable: true),
                    Result = table.Column<string>(type: "TEXT", nullable: false),
                    At = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlbRequestLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AlbRequestLog_LoadBalancer_AlbId",
                        column: x => x.AlbId,
                        principalTable: "LoadBalancer",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AlbSubnet",
                columns: table => new
                {
                    AlbId = table.Column<string>(type: "TEXT", nullable: false),
                    SubnetId = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlbSubnet", x => new { x.AlbId, x.SubnetId });
                    table.ForeignKey(
                        name: "FK_AlbSubnet_LoadBalancer_AlbId_VpcId",
                        columns: x => new { x.AlbId, x.VpcId },
                        principalTable: "LoadBalancer",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AlbSubnet_Subnets_SubnetId_VpcId",
                        columns: x => new { x.SubnetId, x.VpcId },
                        principalTable: "Subnets",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HttpListener",
                columns: table => new
                {
                    AlbId = table.Column<string>(type: "TEXT", nullable: false),
                    Port = table.Column<int>(type: "INTEGER", nullable: false),
                    GroupId = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false),
                    LastTargetId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HttpListener", x => new { x.AlbId, x.Port });
                    table.ForeignKey(
                        name: "FK_HttpListener_LoadBalancer_AlbId_VpcId",
                        columns: x => new { x.AlbId, x.VpcId },
                        principalTable: "LoadBalancer",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HttpListener_TargetGroup_GroupId_VpcId",
                        columns: x => new { x.GroupId, x.VpcId },
                        principalTable: "TargetGroup",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TargetRegistration",
                columns: table => new
                {
                    GroupId = table.Column<string>(type: "TEXT", nullable: false),
                    InstanceId = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TargetRegistration", x => new { x.GroupId, x.InstanceId });
                    table.ForeignKey(
                        name: "FK_TargetRegistration_Instances_InstanceId_VpcId",
                        columns: x => new { x.InstanceId, x.VpcId },
                        principalTable: "Instances",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TargetRegistration_TargetGroup_GroupId_VpcId",
                        columns: x => new { x.GroupId, x.VpcId },
                        principalTable: "TargetGroup",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlbGroup_AlbId_VpcId",
                table: "AlbGroup",
                columns: new[] { "AlbId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_AlbGroup_SecurityGroupId_VpcId",
                table: "AlbGroup",
                columns: new[] { "SecurityGroupId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_AlbRequestLog_AlbId",
                table: "AlbRequestLog",
                column: "AlbId");

            migrationBuilder.CreateIndex(
                name: "IX_AlbSubnet_AlbId_VpcId",
                table: "AlbSubnet",
                columns: new[] { "AlbId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_AlbSubnet_SubnetId_VpcId",
                table: "AlbSubnet",
                columns: new[] { "SubnetId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_HttpListener_AlbId_VpcId",
                table: "HttpListener",
                columns: new[] { "AlbId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_HttpListener_GroupId_VpcId",
                table: "HttpListener",
                columns: new[] { "GroupId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_LoadBalancer_DnsName",
                table: "LoadBalancer",
                column: "DnsName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoadBalancer_VpcId",
                table: "LoadBalancer",
                column: "VpcId");

            migrationBuilder.CreateIndex(
                name: "IX_TargetGroup_VpcId",
                table: "TargetGroup",
                column: "VpcId");

            migrationBuilder.CreateIndex(
                name: "IX_TargetRegistration_GroupId_VpcId",
                table: "TargetRegistration",
                columns: new[] { "GroupId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_TargetRegistration_InstanceId_VpcId",
                table: "TargetRegistration",
                columns: new[] { "InstanceId", "VpcId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlbGroup");

            migrationBuilder.DropTable(
                name: "AlbRequestLog");

            migrationBuilder.DropTable(
                name: "AlbSubnet");

            migrationBuilder.DropTable(
                name: "HttpListener");

            migrationBuilder.DropTable(
                name: "TargetRegistration");

            migrationBuilder.DropTable(
                name: "LoadBalancer");

            migrationBuilder.DropTable(
                name: "TargetGroup");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Instances_Id_VpcId",
                table: "Instances");
        }
    }
}
