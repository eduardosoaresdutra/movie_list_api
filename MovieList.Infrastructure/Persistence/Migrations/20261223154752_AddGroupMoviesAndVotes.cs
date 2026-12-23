using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieList.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupMoviesAndVotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "movies",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "genre",
                table: "movies",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "group_id",
                table: "movies",
                type: "integer",
                nullable: true);

            // Movies from before groups were on one list that everyone shared. Keep them together
            // in a group with everyone in it, so nobody loses a movie or access to it.
            migrationBuilder.Sql("""
                WITH shared AS (
                    INSERT INTO groups (name) SELECT 'Movie list' WHERE EXISTS (SELECT 1 FROM movies) RETURNING id
                ), members AS (
                    INSERT INTO group_members (group_id, user_id) SELECT shared.id, users.id FROM shared CROSS JOIN users
                )
                UPDATE movies SET group_id = shared.id, genre = 'Other' FROM shared;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "genre",
                table: "movies",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "group_id",
                table: "movies",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "image_type",
                table: "movies",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "movie_images",
                columns: table => new
                {
                    movie_id = table.Column<int>(type: "integer", nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movie_images", x => x.movie_id);
                    table.ForeignKey(
                        name: "FK_movie_images_movies_movie_id",
                        column: x => x.movie_id,
                        principalTable: "movies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "votes",
                columns: table => new
                {
                    movie_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    score = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_votes", x => new { x.movie_id, x.user_id });
                    table.CheckConstraint("CK_votes_score", "score BETWEEN 0 AND 5");
                    table.ForeignKey(
                        name: "FK_votes_movies_movie_id",
                        column: x => x.movie_id,
                        principalTable: "movies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_votes_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_movies_group_id",
                table: "movies",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_votes_user_id",
                table: "votes",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "FK_movies_groups_group_id",
                table: "movies",
                column: "group_id",
                principalTable: "groups",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_movies_groups_group_id",
                table: "movies");

            migrationBuilder.DropTable(
                name: "movie_images");

            migrationBuilder.DropTable(
                name: "votes");

            migrationBuilder.DropIndex(
                name: "IX_movies_group_id",
                table: "movies");

            migrationBuilder.DropColumn(
                name: "description",
                table: "movies");

            migrationBuilder.DropColumn(
                name: "genre",
                table: "movies");

            migrationBuilder.DropColumn(
                name: "group_id",
                table: "movies");

            migrationBuilder.DropColumn(
                name: "image_type",
                table: "movies");
        }
    }
}
