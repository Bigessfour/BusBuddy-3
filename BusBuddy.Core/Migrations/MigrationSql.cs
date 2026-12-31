using Microsoft.EntityFrameworkCore.Migrations;

namespace BusBuddy.Core.Migrations;

/// <summary>
/// Provider-specific SQL fragments so one migration chain can apply on SQL Server and Postgres.
/// </summary>
public static class MigrationSql
{
    public static bool IsNpgsql(MigrationBuilder builder) =>
        string.Equals(
            builder.ActiveProvider,
            "Npgsql.EntityFrameworkCore.PostgreSQL",
            StringComparison.Ordinal);

    public static string BoolType(MigrationBuilder builder) =>
        IsNpgsql(builder) ? "boolean" : "bit";

    public static string DateTimeType(MigrationBuilder builder) =>
        IsNpgsql(builder) ? "timestamp with time zone" : "datetime2";

    /// <summary>EF maps <see cref="TimeSpan"/> to Postgres interval; SQL Server uses time.</summary>
    public static string TimeSpanType(MigrationBuilder builder) =>
        IsNpgsql(builder) ? "interval" : "time";

    public static string IntType(MigrationBuilder builder) =>
        IsNpgsql(builder) ? "integer" : "int";

    public static string StringType(MigrationBuilder builder, int? maxLength = null)
    {
        if (IsNpgsql(builder))
        {
            return maxLength is null or < 1 ? "text" : $"character varying({maxLength})";
        }

        return maxLength is null or < 1 ? "nvarchar(max)" : $"nvarchar({maxLength})";
    }

    public static string UtcNow(MigrationBuilder builder) =>
        IsNpgsql(builder) ? "CURRENT_TIMESTAMP" : "GETUTCDATE()";

    public static string NotNullFilter(MigrationBuilder builder, string column) =>
        IsNpgsql(builder) ? $"\"{column}\" IS NOT NULL" : $"[{column}] IS NOT NULL";

    /// <summary>
    /// Add <c>TenantId</c> when the table exists (e.g. <c>AIInsights</c> is optional on some databases).
    /// </summary>
    public static void NpgsqlAddTenantIdColumnIfTableExists(MigrationBuilder builder, string table)
    {
        builder.Sql(
            $"""
             DO $bb$ BEGIN
               IF to_regclass('public."{table}"') IS NOT NULL AND NOT EXISTS (
                 SELECT 1 FROM information_schema.columns
                 WHERE table_schema = 'public' AND table_name = '{table}' AND column_name = 'TenantId'
               ) THEN
                 ALTER TABLE "{table}" ADD COLUMN "TenantId" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
               END IF;
             END $bb$;
             """);
    }

    public static void NpgsqlCreateIndexIfTableExists(
        MigrationBuilder builder,
        string indexName,
        string table,
        string column)
    {
        builder.Sql(
            $"""
             DO $bb$ BEGIN
               IF to_regclass('public."{table}"') IS NOT NULL THEN
                 CREATE INDEX IF NOT EXISTS "{indexName}" ON "{table}" ("{column}");
               END IF;
             END $bb$;
             """);
    }

    public static void NpgsqlBackfillTenantIdColumns(MigrationBuilder builder, Guid tenantId, params string[] tables)
    {
        var arrayElements = string.Join(", ", tables.Select(t => $"'{t}'"));
        builder.Sql(
            $"""
             DO $bb$
             DECLARE t text;
             BEGIN
               FOREACH t IN ARRAY ARRAY[{arrayElements}]
               LOOP
                 IF to_regclass('public.' || quote_ident(t)) IS NOT NULL THEN
                   EXECUTE format(
                     'UPDATE %I SET "TenantId" = %L::uuid WHERE "TenantId" = %L::uuid',
                     t, '{tenantId}', '00000000-0000-0000-0000-000000000000');
                 END IF;
               END LOOP;
             END $bb$;
             """);
    }

    public static void NpgsqlDropIndexIfTableExists(MigrationBuilder builder, string indexName, string table)
    {
        builder.Sql(
            $"""
             DO $bb$ BEGIN
               IF to_regclass('public."{table}"') IS NOT NULL THEN
                 DROP INDEX IF EXISTS "{indexName}";
               END IF;
             END $bb$;
             """);
    }

    public static void NpgsqlDropColumnIfTableExists(MigrationBuilder builder, string table, string column)
    {
        builder.Sql(
            $"""
             DO $bb$ BEGIN
               IF to_regclass('public."{table}"') IS NOT NULL AND EXISTS (
                 SELECT 1 FROM information_schema.columns
                 WHERE table_schema = 'public' AND table_name = '{table}' AND column_name = '{column}'
               ) THEN
                 ALTER TABLE "{table}" DROP COLUMN "{column}";
               END IF;
             END $bb$;
             """);
    }
}
