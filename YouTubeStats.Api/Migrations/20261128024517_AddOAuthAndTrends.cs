using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YouTubeStats.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddOAuthAndTrends : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DiscoveryQuery",
                table: "Videos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DiscoveryRegion",
                table: "Videos",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "YouTubeAuthTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    YouTubeChannelId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ChannelTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProtectedRefreshToken = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProtectedAccessToken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AccessTokenExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Scopes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ConnectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YouTubeAuthTokens", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_YouTubeAuthTokens_YouTubeChannelId",
                table: "YouTubeAuthTokens",
                column: "YouTubeChannelId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "YouTubeAuthTokens");

            migrationBuilder.DropColumn(
                name: "DiscoveryQuery",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "DiscoveryRegion",
                table: "Videos");
        }
    }
}
