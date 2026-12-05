using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalCloudLab.Data.Migrations
{
    /// <inheritdoc />
    public partial class Stage02EdgeNetworking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NatId",
                table: "Routes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AclRule",
                columns: table => new
                {
                    SubnetId = table.Column<string>(type: "TEXT", nullable: false),
                    Direction = table.Column<string>(type: "TEXT", nullable: false),
                    Number = table.Column<int>(type: "INTEGER", nullable: false),
                    Protocol = table.Column<string>(type: "TEXT", nullable: false),
                    Port = table.Column<int>(type: "INTEGER", nullable: false),
                    Cidr = table.Column<string>(type: "TEXT", nullable: false),
                    Allow = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AclRule", x => new { x.SubnetId, x.Direction, x.Number });
                    table.ForeignKey(
                        name: "FK_AclRule_Subnets_SubnetId",
                        column: x => x.SubnetId,
                        principalTable: "Subnets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ElasticAddress",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Ip = table.Column<string>(type: "TEXT", nullable: false),
                    InstanceId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElasticAddress", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ElasticAddress_Instances_InstanceId",
                        column: x => x.InstanceId,
                        principalTable: "Instances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "NatGateway",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    SubnetId = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false),
                    AllocationId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NatGateway", x => x.Id);
                    table.UniqueConstraint("AK_NatGateway_Id_VpcId", x => new { x.Id, x.VpcId });
                    table.ForeignKey(
                        name: "FK_NatGateway_ElasticAddress_AllocationId",
                        column: x => x.AllocationId,
                        principalTable: "ElasticAddress",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NatGateway_Subnets_SubnetId_VpcId",
                        columns: x => new { x.SubnetId, x.VpcId },
                        principalTable: "Subnets",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Routes_NatId_VpcId",
                table: "Routes",
                columns: new[] { "NatId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_ElasticAddress_InstanceId",
                table: "ElasticAddress",
                column: "InstanceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ElasticAddress_Ip",
                table: "ElasticAddress",
                column: "Ip",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NatGateway_AllocationId",
                table: "NatGateway",
                column: "AllocationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NatGateway_SubnetId_VpcId",
                table: "NatGateway",
                columns: new[] { "SubnetId", "VpcId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Routes_NatGateway_NatId_VpcId",
                table: "Routes",
                columns: new[] { "NatId", "VpcId" },
                principalTable: "NatGateway",
                principalColumns: new[] { "Id", "VpcId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Routes_NatGateway_NatId_VpcId",
                table: "Routes");

            migrationBuilder.DropTable(
                name: "AclRule");

            migrationBuilder.DropTable(
                name: "NatGateway");

            migrationBuilder.DropTable(
                name: "ElasticAddress");

            migrationBuilder.DropIndex(
                name: "IX_Routes_NatId_VpcId",
                table: "Routes");

            migrationBuilder.DropColumn(
                name: "NatId",
                table: "Routes");
        }
    }
}
