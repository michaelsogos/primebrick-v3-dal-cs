// ConnectionSession — hand-written native shell (class B, CS-W02 MG1).
// The on-connect session contract of the Dal pool, mirrored from the
// reference handler (dal.ts on-connect): one concatenated SET chain —
// search_path = unique(schemas…, public) with public always last;
// statement_timeout only when defined and non-zero; application_name
// single-quote-escaped. The python port (schema_domain.py
// configure_connection_session) is the byte-exact behavioral precedent.

using System.Collections.Generic;
using System.Linq;
using Npgsql;

namespace PrimeBrick.Dal.Pg;

/// <summary>
/// The on-connect session contract, applied to an open Npgsql connection.
/// standards-exempt: driver-layer seam — this module IS the connection
/// wrapper the raw-query rule protects consumers from bypassing.
/// </summary>
public static class ConnectionSession
{
    /// <summary>
    /// Apply the session contract: search_path (unique schemas with public
    /// always last), statement_timeout (only when defined and non-zero),
    /// application_name (single-quote-escaped) — one concatenated SET chain,
    /// exactly like the reference pool handler.
    /// </summary>
    public static void Configure(
        NpgsqlConnection conn,
        IReadOnlyList<string>? schemas,
        long? statementTimeoutMs = null,
        string? applicationName = null)
    {
        var statements = new List<string>();
        if (schemas is not null && schemas.Count > 0)
        {
            var seen = new List<string>();
            foreach (var s in schemas.Concat(new[] { "public" }))
            {
                if (!seen.Contains(s)) seen.Add(s);
            }
            // no quoting: validated idents are lowercase-safe by construction
            // (domain validation enforces ^[a-z_][a-z0-9_]*$ before this runs).
            statements.Add($"SET search_path TO {string.Join(", ", seen)}");
        }
        if (statementTimeoutMs is not null && statementTimeoutMs != 0)
        {
            statements.Add($"SET statement_timeout TO {statementTimeoutMs}");
        }
        if (applicationName is not null && applicationName.Length > 0)
        {
            var escaped = applicationName.Replace("'", "''");
            statements.Add($"SET application_name TO '{escaped}'");
        }
        if (statements.Count > 0)
        {
            using var cmd = new NpgsqlCommand(string.Join("; ", statements), conn);
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>Read back a session setting on the same connection (SHOW).</summary>
    public static string? Show(NpgsqlConnection conn, string setting)
    {
        using var cmd = new NpgsqlCommand($"SHOW {setting}", conn);
        return cmd.ExecuteScalar()?.ToString();
    }
}
