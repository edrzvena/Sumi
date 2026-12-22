using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sumi.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStrokeSamples : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "stroke_sample",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    writer = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    @char = table.Column<string>(name: "char", type: "character varying(8)", maxLength: 8, nullable: false),
                    expected = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    target_stroke = table.Column<int>(type: "integer", nullable: true),
                    input_device = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    raw_strokes = table.Column<string>(type: "jsonb", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stroke_sample", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stroke_sample_writer",
                table: "stroke_sample",
                column: "writer");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stroke_sample");
        }
    }
}
