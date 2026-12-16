using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DCFormaCalc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCabinetEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Dictionary<string, object>>(
                name: "Values",
                table: "UserPreferences",
                type: "jsonb",
                nullable: false,
                defaultValue: new Dictionary<string, object>(),
                oldClrType: typeof(Dictionary<string, object>),
                oldType: "jsonb",
                oldDefaultValue: new Dictionary<string, object>());

            migrationBuilder.CreateTable(
                name: "BoardSpecifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ThicknessMm = table.Column<int>(type: "integer", nullable: false),
                    WidthMm = table.Column<int>(type: "integer", nullable: false),
                    HeightMm = table.Column<int>(type: "integer", nullable: false),
                    Grade = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoardSpecifications", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Cabinets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    KitchenId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Configuration_WidthMm = table.Column<int>(type: "integer", nullable: false),
                    Configuration_HeightMm = table.Column<int>(type: "integer", nullable: false),
                    Configuration_DepthMm = table.Column<int>(type: "integer", nullable: false),
                    Configuration_DoorCount = table.Column<int>(type: "integer", nullable: false),
                    Configuration_DrawerCount = table.Column<int>(type: "integer", nullable: false),
                    Configuration_DrawerHeightsMm = table.Column<string>(type: "jsonb", nullable: false),
                    Configuration_ShelfCount = table.Column<int>(type: "integer", nullable: false),
                    Configuration_HingeSide = table.Column<int>(type: "integer", nullable: false),
                    Configuration_HasToeKick = table.Column<bool>(type: "boolean", nullable: false),
                    Configuration_ToeKickHeightMm = table.Column<int>(type: "integer", nullable: false),
                    Configuration_ToeKickDepthMm = table.Column<int>(type: "integer", nullable: false),
                    Configuration_HasBackPanel = table.Column<bool>(type: "boolean", nullable: false),
                    Configuration_MaterialCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Configuration_BoardSpecificationId = table.Column<Guid>(type: "uuid", nullable: true),
                    PositionX = table.Column<int>(type: "integer", nullable: false),
                    PositionY = table.Column<int>(type: "integer", nullable: false),
                    RotationDegrees = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cabinets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConstructionRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PrimaryJoinery = table.Column<int>(type: "integer", nullable: false),
                    SecondaryJoinery = table.Column<int>(type: "integer", nullable: false),
                    GlueType = table.Column<int>(type: "integer", nullable: false),
                    HoleSystemMm = table.Column<int>(type: "integer", nullable: false),
                    HoleDiameterMm = table.Column<int>(type: "integer", nullable: false),
                    HoleDepthMm = table.Column<int>(type: "integer", nullable: false),
                    FirstHoleFromTopMm = table.Column<int>(type: "integer", nullable: false),
                    FirstHoleFromBottomMm = table.Column<int>(type: "integer", nullable: false),
                    RowSpacingMm = table.Column<int>(type: "integer", nullable: false),
                    DoorGapMm = table.Column<int>(type: "integer", nullable: false),
                    DrawerGapMm = table.Column<int>(type: "integer", nullable: false),
                    HingeClearanceMm = table.Column<int>(type: "integer", nullable: false),
                    FillerWidthMm = table.Column<int>(type: "integer", nullable: false),
                    ToeKickHeightMm = table.Column<int>(type: "integer", nullable: false),
                    ToeKickDepthMm = table.Column<int>(type: "integer", nullable: false),
                    DefaultBoardThicknessMm = table.Column<int>(type: "integer", nullable: false),
                    BackPanelThicknessMm = table.Column<int>(type: "integer", nullable: false),
                    EdgeBandThicknessMm = table.Column<int>(type: "integer", nullable: false),
                    DefaultHingeType = table.Column<int>(type: "integer", nullable: false),
                    DefaultDrawerSlideType = table.Column<int>(type: "integer", nullable: false),
                    DefaultShelfPinType = table.Column<int>(type: "integer", nullable: false),
                    ProjectPrefix = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CabinetCodeFormat = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ComponentCodeFormat = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    JsonSchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConstructionRules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Materials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Materials", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CabinetComponents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CabinetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    WidthMm = table.Column<int>(type: "integer", nullable: false),
                    HeightMm = table.Column<int>(type: "integer", nullable: false),
                    DepthMm = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    BoardSpecificationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Machining = table.Column<string>(type: "jsonb", nullable: false),
                    GrainDirection = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CabinetComponents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CabinetComponents_Cabinets_CabinetId",
                        column: x => x.CabinetId,
                        principalTable: "Cabinets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CabinetComponents_CabinetId",
                table: "CabinetComponents",
                column: "CabinetId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BoardSpecifications");

            migrationBuilder.DropTable(
                name: "CabinetComponents");

            migrationBuilder.DropTable(
                name: "ConstructionRules");

            migrationBuilder.DropTable(
                name: "Materials");

            migrationBuilder.DropTable(
                name: "Cabinets");

            migrationBuilder.AlterColumn<Dictionary<string, object>>(
                name: "Values",
                table: "UserPreferences",
                type: "jsonb",
                nullable: false,
                defaultValue: new Dictionary<string, object>(),
                oldClrType: typeof(Dictionary<string, object>),
                oldType: "jsonb",
                oldDefaultValue: new Dictionary<string, object>());
        }
    }
}
