using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Migrations
{
    /// <inheritdoc />
    public partial class AddVoting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Ballots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VotingRoundId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ballots", x => x.Id);
                    table.UniqueConstraint("AK_Ballots_Id_VotingRoundId", x => new { x.Id, x.VotingRoundId });
                    table.ForeignKey(
                        name: "FK_Ballots_VotingRounds_VotingRoundId",
                        column: x => x.VotingRoundId,
                        principalTable: "VotingRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VoterParticipations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VotingRoundId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VoterParticipations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VoterParticipations_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VoterParticipations_VotingRounds_VotingRoundId",
                        column: x => x.VotingRoundId,
                        principalTable: "VotingRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BallotSelections",
                columns: table => new
                {
                    BallotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoundOptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VotingRoundId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rank = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BallotSelections", x => new { x.BallotId, x.RoundOptionId });
                    table.CheckConstraint("CK_BallotSelections_Rank", "\"Rank\" BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_BallotSelections_Ballots_BallotId_VotingRoundId",
                        columns: x => new { x.BallotId, x.VotingRoundId },
                        principalTable: "Ballots",
                        principalColumns: new[] { "Id", "VotingRoundId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BallotSelections_RoundOptions_VotingRoundId_RoundOptionId",
                        columns: x => new { x.VotingRoundId, x.RoundOptionId },
                        principalTable: "RoundOptions",
                        principalColumns: new[] { "VotingRoundId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ballots_VotingRoundId",
                table: "Ballots",
                column: "VotingRoundId");

            migrationBuilder.CreateIndex(
                name: "IX_BallotSelections_BallotId_Rank",
                table: "BallotSelections",
                columns: new[] { "BallotId", "Rank" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BallotSelections_BallotId_VotingRoundId",
                table: "BallotSelections",
                columns: new[] { "BallotId", "VotingRoundId" });

            migrationBuilder.CreateIndex(
                name: "IX_BallotSelections_VotingRoundId_RoundOptionId",
                table: "BallotSelections",
                columns: new[] { "VotingRoundId", "RoundOptionId" });

            migrationBuilder.CreateIndex(
                name: "IX_VoterParticipations_UserId",
                table: "VoterParticipations",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_VoterParticipations_VotingRoundId_UserId",
                table: "VoterParticipations",
                columns: new[] { "VotingRoundId", "UserId" },
                unique: true);

            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION prevent_vote_mutation()
                RETURNS trigger AS $$
                BEGIN
                    RAISE EXCEPTION 'Registros de votação são imutáveis (% em % não é permitido).', TG_OP, TG_TABLE_NAME;
                END;
                $$ LANGUAGE plpgsql;

                CREATE TRIGGER trg_voter_participations_no_update_delete
                    BEFORE UPDATE OR DELETE ON "VoterParticipations"
                    FOR EACH ROW EXECUTE FUNCTION prevent_vote_mutation();
                CREATE TRIGGER trg_voter_participations_no_truncate
                    BEFORE TRUNCATE ON "VoterParticipations"
                    FOR EACH STATEMENT EXECUTE FUNCTION prevent_vote_mutation();

                CREATE TRIGGER trg_ballots_no_update_delete
                    BEFORE UPDATE OR DELETE ON "Ballots"
                    FOR EACH ROW EXECUTE FUNCTION prevent_vote_mutation();
                CREATE TRIGGER trg_ballots_no_truncate
                    BEFORE TRUNCATE ON "Ballots"
                    FOR EACH STATEMENT EXECUTE FUNCTION prevent_vote_mutation();

                CREATE TRIGGER trg_ballot_selections_no_update_delete
                    BEFORE UPDATE OR DELETE ON "BallotSelections"
                    FOR EACH ROW EXECUTE FUNCTION prevent_vote_mutation();
                CREATE TRIGGER trg_ballot_selections_no_truncate
                    BEFORE TRUNCATE ON "BallotSelections"
                    FOR EACH STATEMENT EXECUTE FUNCTION prevent_vote_mutation();

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'lga_app') THEN
                        REVOKE UPDATE, DELETE, TRUNCATE ON "VoterParticipations", "Ballots", "BallotSelections" FROM lga_app;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_ballot_selections_no_truncate ON "BallotSelections";
                DROP TRIGGER IF EXISTS trg_ballot_selections_no_update_delete ON "BallotSelections";
                DROP TRIGGER IF EXISTS trg_ballots_no_truncate ON "Ballots";
                DROP TRIGGER IF EXISTS trg_ballots_no_update_delete ON "Ballots";
                DROP TRIGGER IF EXISTS trg_voter_participations_no_truncate ON "VoterParticipations";
                DROP TRIGGER IF EXISTS trg_voter_participations_no_update_delete ON "VoterParticipations";
                DROP FUNCTION IF EXISTS prevent_vote_mutation();
                """);
            migrationBuilder.DropTable(
                name: "BallotSelections");

            migrationBuilder.DropTable(
                name: "VoterParticipations");

            migrationBuilder.DropTable(
                name: "Ballots");
        }
    }
}
