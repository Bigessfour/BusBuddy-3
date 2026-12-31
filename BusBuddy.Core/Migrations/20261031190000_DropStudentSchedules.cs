using BusBuddy.Core.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BusBuddy.Core.Migrations;

/// <summary>
/// Originally dropped <c>StudentSchedules</c> (#109). Lamar RE-2 production retains the table;
/// migration id is kept so history matches databases that recorded it without executing a drop.
/// </summary>
[DbContext(typeof(BusBuddyDbContext))]
[Migration("20261031190000_DropStudentSchedules")]
public partial class DropStudentSchedules : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Intentional no-op: owner decision to keep StudentSchedules on live Postgres.
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentional no-op: do not drop or recreate the table from this migration.
    }
}