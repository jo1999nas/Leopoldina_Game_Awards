using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Migrations
{
    /// <inheritdoc />
    public partial class AddElections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AwardEditions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AwardEditions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CategoryAwards",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AwardEditionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoryAwards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CategoryAwards_AwardEditions_AwardEditionId",
                        column: x => x.AwardEditionId,
                        principalTable: "AwardEditions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CategoryAwards_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VotingRounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryAwardId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OpensAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosesAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TalliedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResultsPublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VotingRounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VotingRounds_CategoryAwards_CategoryAwardId",
                        column: x => x.CategoryAwardId,
                        principalTable: "CategoryAwards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RoundOptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VotingRoundId = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoundOptions", x => x.Id);
                    table.UniqueConstraint("AK_RoundOptions_VotingRoundId_Id", x => new { x.VotingRoundId, x.Id });
                    table.ForeignKey(
                        name: "FK_RoundOptions_Games_GameId",
                        column: x => x.GameId,
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RoundOptions_VotingRounds_VotingRoundId",
                        column: x => x.VotingRoundId,
                        principalTable: "VotingRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AwardEditions_Year",
                table: "AwardEditions",
                column: "Year",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoryAwards_AwardEditionId_CategoryId",
                table: "CategoryAwards",
                columns: new[] { "AwardEditionId", "CategoryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoryAwards_CategoryId",
                table: "CategoryAwards",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_RoundOptions_GameId",
                table: "RoundOptions",
                column: "GameId");

            migrationBuilder.CreateIndex(
                name: "IX_RoundOptions_VotingRoundId_GameId",
                table: "RoundOptions",
                columns: new[] { "VotingRoundId", "GameId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VotingRounds_CategoryAwardId_Type",
                table: "VotingRounds",
                columns: new[] { "CategoryAwardId", "Type" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoundOptions");

            migrationBuilder.DropTable(
                name: "VotingRounds");

            migrationBuilder.DropTable(
                name: "CategoryAwards");

            migrationBuilder.DropTable(
                name: "AwardEditions");
        }
    }
}
