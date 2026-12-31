using System;
using BusBuddy.Core.Data;
using BusBuddy.Core.MultiTenancy;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BusBuddy.Core.Migrations
{
    [DbContext(typeof(BusBuddyDbContext))]
    [Migration("20261231001840_BlazorTenancyAndIdentity")]
    public partial class BlazorTenancyAndIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Vehicles",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "TripEvents",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "StudentSchoolTransfers",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Students",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "StudentDeletionLogs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "SchoolCalendar",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Schedules",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "RouteStops",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Routes",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "RouteRiderExceptions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "RouteAssignments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "PickupStops",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Maintenance",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Guardians",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Fuel",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Families",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "DutyEvents",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "DriverTrainingRecords",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Drivers",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Destinations",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "AIInsights",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "ActivityLogs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    DisplayName = table.Column<string>(type: "text", nullable: true),
                    InviteAcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, defaultValue: ""),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, defaultValue: ""),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: ""),
                    TimeZoneId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, defaultValue: ""),
                    MapCenterLatitude = table.Column<double>(type: "double precision", nullable: false),
                    MapCenterLongitude = table.Column<double>(type: "double precision", nullable: false),
                    MapZoom = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenants", x => x.Id);
                });

            // Raw SQL — InsertData fails at apply time because the prior migration model has no Tenants entity.
            if (MigrationSql.IsNpgsql(migrationBuilder))
            {
                migrationBuilder.Sql(
                    $"""
                    INSERT INTO "Tenants" ("Id", "Slug", "Name", "Status", "TimeZoneId", "MapCenterLatitude", "MapCenterLongitude", "MapZoom")
                    VALUES ('{TenantIds.LamarRe2}', 'lamar-re2', 'Lamar School District RE-2', 'Active', 'America/Denver', 38.085, -102.621, 12);
                    """);
            }
            else
            {
                migrationBuilder.Sql(
                    $"""
                    INSERT INTO [Tenants] ([Id], [Slug], [Name], [Status], [TimeZoneId], [MapCenterLatitude], [MapCenterLongitude], [MapZoom])
                    VALUES ('{TenantIds.LamarRe2}', N'lamar-re2', N'Lamar School District RE-2', N'Active', N'America/Denver', 38.085, -102.621, 12);
                    """);
            }

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    ProviderKey = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<string>(type: "text", nullable: false, defaultValue: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    RoleId = table.Column<string>(type: "text", nullable: false, defaultValue: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    LoginProvider = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    Name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TenantMemberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false, defaultValue: ""),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantMemberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantMemberships_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TenantMemberships_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserInvites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false, defaultValue: ""),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    Token = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false, defaultValue: ""),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserInvites", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserInvites_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Drivers",
                keyColumn: "DriverID",
                keyValue: 1,
                column: "TenantId",
                value: TenantIds.LamarRe2);

            migrationBuilder.UpdateData(
                table: "Drivers",
                keyColumn: "DriverID",
                keyValue: 2,
                column: "TenantId",
                value: TenantIds.LamarRe2);

            migrationBuilder.UpdateData(
                table: "Vehicles",
                keyColumn: "VehicleId",
                keyValue: 1,
                column: "TenantId",
                value: TenantIds.LamarRe2);

            migrationBuilder.UpdateData(
                table: "Vehicles",
                keyColumn: "VehicleId",
                keyValue: 2,
                column: "TenantId",
                value: TenantIds.LamarRe2);

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_TenantId",
                table: "Vehicles",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TripEvents_TenantId",
                table: "TripEvents",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSchoolTransfers_TenantId",
                table: "StudentSchoolTransfers",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Students_TenantId",
                table: "Students",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentDeletionLogs_TenantId",
                table: "StudentDeletionLogs",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolCalendar_TenantId",
                table: "SchoolCalendar",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_TenantId",
                table: "Schedules",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteStops_TenantId",
                table: "RouteStops",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Routes_TenantId",
                table: "Routes",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteRiderExceptions_TenantId",
                table: "RouteRiderExceptions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteAssignments_TenantId",
                table: "RouteAssignments",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PickupStops_TenantId",
                table: "PickupStops",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Maintenance_TenantId",
                table: "Maintenance",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Guardians_TenantId",
                table: "Guardians",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Fuel_TenantId",
                table: "Fuel",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Families_TenantId",
                table: "Families",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_DutyEvents_TenantId",
                table: "DutyEvents",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverTrainingRecords_TenantId",
                table: "DriverTrainingRecords",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Drivers_TenantId",
                table: "Drivers",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Destinations_TenantId",
                table: "Destinations",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AIInsights_TenantId",
                table: "AIInsights",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_TenantId",
                table: "ActivityLogs",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TenantMemberships_TenantId",
                table: "TenantMemberships",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TenantMemberships_UserId_TenantId",
                table: "TenantMemberships",
                columns: new[] { "UserId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Slug",
                table: "Tenants",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserInvites_TenantId",
                table: "UserInvites",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_UserInvites_Token",
                table: "UserInvites",
                column: "Token",
                unique: true);

            if (MigrationSql.IsNpgsql(migrationBuilder))
            {
                var lamar = TenantIds.LamarRe2;
                foreach (var table in new[]
                         {
                             "Vehicles", "TripEvents", "StudentSchoolTransfers", "Students", "StudentDeletionLogs",
                             "SchoolCalendar", "Schedules", "RouteStops", "Routes", "RouteRiderExceptions",
                             "RouteAssignments", "PickupStops", "Maintenance", "Guardians", "Fuel", "Families",
                             "Drivers", "DriverTrainingRecords", "DutyEvents", "Destinations", "ActivityLogs", "AIInsights",
                         })
                {
                    migrationBuilder.Sql(
                        $"""UPDATE "{table}" SET "TenantId" = '{lamar}' WHERE "TenantId" = '00000000-0000-0000-0000-000000000000';""");
                }
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "TenantMemberships");

            migrationBuilder.DropTable(
                name: "UserInvites");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_TenantId",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_TripEvents_TenantId",
                table: "TripEvents");

            migrationBuilder.DropIndex(
                name: "IX_StudentSchoolTransfers_TenantId",
                table: "StudentSchoolTransfers");

            migrationBuilder.DropIndex(
                name: "IX_Students_TenantId",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_StudentDeletionLogs_TenantId",
                table: "StudentDeletionLogs");

            migrationBuilder.DropIndex(
                name: "IX_SchoolCalendar_TenantId",
                table: "SchoolCalendar");

            migrationBuilder.DropIndex(
                name: "IX_Schedules_TenantId",
                table: "Schedules");

            migrationBuilder.DropIndex(
                name: "IX_RouteStops_TenantId",
                table: "RouteStops");

            migrationBuilder.DropIndex(
                name: "IX_Routes_TenantId",
                table: "Routes");

            migrationBuilder.DropIndex(
                name: "IX_RouteRiderExceptions_TenantId",
                table: "RouteRiderExceptions");

            migrationBuilder.DropIndex(
                name: "IX_RouteAssignments_TenantId",
                table: "RouteAssignments");

            migrationBuilder.DropIndex(
                name: "IX_PickupStops_TenantId",
                table: "PickupStops");

            migrationBuilder.DropIndex(
                name: "IX_Maintenance_TenantId",
                table: "Maintenance");

            migrationBuilder.DropIndex(
                name: "IX_Guardians_TenantId",
                table: "Guardians");

            migrationBuilder.DropIndex(
                name: "IX_Fuel_TenantId",
                table: "Fuel");

            migrationBuilder.DropIndex(
                name: "IX_Families_TenantId",
                table: "Families");

            migrationBuilder.DropIndex(
                name: "IX_DutyEvents_TenantId",
                table: "DutyEvents");

            migrationBuilder.DropIndex(
                name: "IX_DriverTrainingRecords_TenantId",
                table: "DriverTrainingRecords");

            migrationBuilder.DropIndex(
                name: "IX_Drivers_TenantId",
                table: "Drivers");

            migrationBuilder.DropIndex(
                name: "IX_Destinations_TenantId",
                table: "Destinations");

            migrationBuilder.DropIndex(
                name: "IX_AIInsights_TenantId",
                table: "AIInsights");

            migrationBuilder.DropIndex(
                name: "IX_ActivityLogs_TenantId",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "TripEvents");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "StudentSchoolTransfers");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "StudentDeletionLogs");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "SchoolCalendar");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Schedules");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "RouteStops");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Routes");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "RouteRiderExceptions");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "RouteAssignments");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "PickupStops");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Maintenance");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Guardians");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Fuel");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "DutyEvents");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "DriverTrainingRecords");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Destinations");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "AIInsights");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "ActivityLogs");
        }
    }
}
