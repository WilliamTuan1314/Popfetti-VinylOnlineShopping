using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Popfetti.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class DeleteVideoContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PreviewAudioUrl",
                table: "MusicVinyls");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PreviewAudioUrl",
                table: "MusicVinyls",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }
    }
}
