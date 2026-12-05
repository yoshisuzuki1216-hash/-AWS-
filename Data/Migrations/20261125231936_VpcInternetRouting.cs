using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalCloudLab.Data.Migrations
{
    /// <inheritdoc />
    public partial class VpcInternetRouting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InternetGateways",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InternetGateways", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RouteTables",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RouteTables", x => x.Id);
                    table.UniqueConstraint("AK_RouteTables_Id_VpcId", x => new { x.Id, x.VpcId });
                    table.ForeignKey(
                        name: "FK_RouteTables_Vpcs_VpcId",
                        column: x => x.VpcId,
                        principalTable: "Vpcs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GatewayAttachments",
                columns: table => new
                {
                    GatewayId = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GatewayAttachments", x => x.GatewayId);
                    table.UniqueConstraint("AK_GatewayAttachments_GatewayId_VpcId", x => new { x.GatewayId, x.VpcId });
                    table.ForeignKey(
                        name: "FK_GatewayAttachments_InternetGateways_GatewayId",
                        column: x => x.GatewayId,
                        principalTable: "InternetGateways",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GatewayAttachments_Vpcs_VpcId",
                        column: x => x.VpcId,
                        principalTable: "Vpcs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SubnetRouteTableAssociations",
                columns: table => new
                {
                    SubnetId = table.Column<string>(type: "TEXT", nullable: false),
                    TableId = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubnetRouteTableAssociations", x => x.SubnetId);
                    table.ForeignKey(
                        name: "FK_SubnetRouteTableAssociations_RouteTables_TableId_VpcId",
                        columns: x => new { x.TableId, x.VpcId },
                        principalTable: "RouteTables",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubnetRouteTableAssociations_Subnets_SubnetId_VpcId",
                        columns: x => new { x.SubnetId, x.VpcId },
                        principalTable: "Subnets",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Routes",
                columns: table => new
                {
                    TableId = table.Column<string>(type: "TEXT", nullable: false),
                    Destination = table.Column<string>(type: "TEXT", nullable: false),
                    VpcId = table.Column<string>(type: "TEXT", nullable: false),
                    GatewayId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Routes", x => new { x.TableId, x.Destination });
                    table.ForeignKey(
                        name: "FK_Routes_GatewayAttachments_GatewayId_VpcId",
                        columns: x => new { x.GatewayId, x.VpcId },
                        principalTable: "GatewayAttachments",
                        principalColumns: new[] { "GatewayId", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Routes_RouteTables_TableId_VpcId",
                        columns: x => new { x.TableId, x.VpcId },
                        principalTable: "RouteTables",
                        principalColumns: new[] { "Id", "VpcId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GatewayAttachments_VpcId",
                table: "GatewayAttachments",
                column: "VpcId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Routes_GatewayId_VpcId",
                table: "Routes",
                columns: new[] { "GatewayId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_Routes_TableId_VpcId",
                table: "Routes",
                columns: new[] { "TableId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_RouteTables_VpcId",
                table: "RouteTables",
                column: "VpcId");

            migrationBuilder.CreateIndex(
                name: "IX_SubnetRouteTableAssociations_SubnetId_VpcId",
                table: "SubnetRouteTableAssociations",
                columns: new[] { "SubnetId", "VpcId" });

            migrationBuilder.CreateIndex(
                name: "IX_SubnetRouteTableAssociations_TableId_VpcId",
                table: "SubnetRouteTableAssociations",
                columns: new[] { "TableId", "VpcId" });
            // Preserve legacy reachability without modifying the existing subnets or instances.
            migrationBuilder.Sql("""
                INSERT INTO RouteTables(Id,Name,VpcId)
                    SELECT 'rtb-' || substr(Id,5),'main',Id FROM Vpcs;
                INSERT INTO Routes(TableId,Destination,VpcId,GatewayId)
                    SELECT 'rtb-' || substr(Id,5),Cidr,Id,NULL FROM Vpcs;
                INSERT INTO InternetGateways(Id,Name)
                    SELECT DISTINCT 'igw-' || substr(VpcId,5),'legacy-public' FROM Subnets WHERE Type='Public';
                INSERT INTO GatewayAttachments(GatewayId,VpcId)
                    SELECT DISTINCT 'igw-' || substr(VpcId,5),VpcId FROM Subnets WHERE Type='Public';
                INSERT INTO Routes(TableId,Destination,VpcId,GatewayId)
                    SELECT 'rtb-' || substr(VpcId,5),'0.0.0.0/0',VpcId,GatewayId FROM GatewayAttachments;
                INSERT INTO SubnetRouteTableAssociations(SubnetId,TableId,VpcId)
                    SELECT Id,'rtb-' || substr(VpcId,5),VpcId FROM Subnets WHERE Type='Public';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Routes");

            migrationBuilder.DropTable(
                name: "SubnetRouteTableAssociations");

            migrationBuilder.DropTable(
                name: "GatewayAttachments");

            migrationBuilder.DropTable(
                name: "RouteTables");

            migrationBuilder.DropTable(
                name: "InternetGateways");
        }
    }
}
