// Queryable — hand-written native shell (class B, CS-W03 MG2 batch-13).
// The driver-boundary seam of the converted Repository, mirror of the
// reference structural type (repository.ts:98 — `Queryable = Pick<Pool,
// "query"> | Pick<PoolClient, "query">`). The reference discriminates pool
// from client by duck-typing (`typeof x.release !== "function"`) because
// JavaScript objects are shape-bags: a missing member reads undefined.
// The honest C# mirror of that reality is ONE seam interface carrying the
// union of the duck-typed surface — query on both, connect on pools,
// release on clients — where a member the underlying object does not
// implement throws exactly like the undefined-call TypeError of the
// reference. The recording fake of the testee implements the full surface
// trivially; the live Npgsql wrapper (write-path era) implements query for
// real and inherits the loud defaults where the contract does not reach.

using System.Collections.Generic;
using System.Threading.Tasks;

namespace PrimeBrick.Dal.Pg;

/// <summary>
/// One executed statement's result shape — the mirror of the node-pg result
/// contract as the converted code consumes it: `rows` always present (empty
/// when the statement returns nothing), `rowCount` nullable exactly like the
/// driver (null whenever the command carries no count). Row elements are the
/// ext-json object tree — the hydration machinery reads them as
/// ExtJsonObject, never as typed entities.
/// standards-exempt: driver-layer seam — verbatim lowercase members mirror
/// the reference contract surface the conversion emits against.
/// </summary>
public sealed class QueryResult
{
    /// <summary>The result rows — always present, empty when none. Elements non-nullable: an SQL row is never null (columns may be, rows never — wave-2w census, the reference `any[]` mirror exact).</summary>
    public List<object> rows { get; set; } = new List<object>();

    /// <summary>The affected-row count — null when the command carries none.</summary>
    public long? rowCount { get; set; }
}

/// <summary>
/// The driver-boundary seam — anything the Repository can issue statements
/// against. `query` is the only member every implementation honors; `connect`
/// and `release` exist because the reference duck-types them on the same
/// value, and the conversion emits those references verbatim. The default
/// implementations throw the exact mirror of the reference undefined-call —
/// a seam member the object does not carry is a contract violation, never a
/// silent no-op.
/// standards-exempt: driver-layer seam — verbatim lowercase members mirror
/// the reference contract surface.
/// </summary>
public interface Queryable
{
    /// <summary>Execute one statement, returning the wire-shaped result.
    /// The params seam is IEnumerable-widened (round-15 wave-G inc-7): the
    /// reference passes plain JS arrays, whose mirror materializes as List
    /// at the converted map-chain positions — the array-typed seam rejected
    /// them all (16 CS1503 measured). Arrays and lists both satisfy the
    /// enumeration contract; the driver consumes the params by single
    /// enumeration, never by index — exactness unaffected, the SQL
    /// transcript is untouched either way.</summary>
    Task<QueryResult> query(string text, global::System.Collections.Generic.IEnumerable<object?>? @params = null);

    /// <summary>Pool-only in the reference — check out a connection.</summary>
    Task<PoolClient> connect() =>
        throw new System.InvalidOperationException("queryable seam: connect called on a non-pool implementation — the reference undefined-call mirror");

    /// <summary>Client-only in the reference — return the connection.</summary>
    void release() =>
        throw new System.InvalidOperationException("queryable seam: release called on a non-client implementation — the reference undefined-call mirror");

    /// <summary>Stream rows lazily one-by-one — the createStream mirror
    /// (streaming.ts, driver-seam excluded by MG2). In the reference the
    /// stream requires a dedicated client and yields rows cursor-paced; the
    /// mirror contract is the same lazy pull-based single-pass enumeration —
    /// IAsyncEnumerable is the structural mirror of the AsyncIterable the
    /// reference returns. Rows are the ext-json object tree exactly like the
    /// query seam. Implementations without streaming throw — the reference
    /// undefined-call mirror, same doctrine as connect/release.</summary>
    global::System.Collections.Generic.IAsyncEnumerable<global::PrimeBrick.Core.ExtJsonObject> stream(string text, global::System.Collections.Generic.IEnumerable<object?>? @params = null) =>
        throw new System.InvalidOperationException("queryable seam: stream called on an implementation without streaming — the reference undefined-call mirror");
}

/// <summary>
/// A checked-out connection — the reference PoolClient shape. Same query
/// surface plus a release that means something; the interface inherits the
/// seam verbatim and implementations override what they honor.
/// standards-exempt: driver-layer seam.
/// </summary>
public interface PoolClient : Queryable
{
}

/// <summary>
/// The release-neutralized client wrapper — the exact mirror of the
/// reference monkey-patch `Object.assign(client, { release: () => {} })`
/// (repository.ts getClient): when the repository is bound to an
/// already-checked-out client (never a pool), the client must survive every
/// consumer's finally-release — the transaction boundary belongs to the
/// caller, never to the repository. JS patches the method in place; the
/// static mirror decorates instead: every member delegates to the inner
/// client verbatim except release, which no-ops. Behavioral exactness is
/// measured, not assumed — zero reference sites call this.db.release()
/// directly, so wrapping at the getClient return propagates the
/// neutralization to every consumer exactly like the in-place patch does.
/// standards-exempt: driver-layer seam.
/// </summary>
public sealed class NoReleasePoolClient : PoolClient
{
    private readonly PoolClient inner;

    /// <summary>Wraps the checked-out client whose release must be neutralized
    /// — the reference receives the already-bound client and patches it in
    /// place; the mirror decorates at the same boundary.</summary>
    public NoReleasePoolClient(PoolClient inner)
    {
        this.inner = inner;
    }

    /// <summary>Delegates verbatim — the wrapper is transparent for every
    /// member except release, exactly like the reference in-place patch
    /// touches nothing else.</summary>
    public Task<QueryResult> query(string text, global::System.Collections.Generic.IEnumerable<object?>? @params = null) =>
        this.inner.query(text, @params);

    /// <summary>Delegates verbatim — streaming through a wrapped client must
    /// survive: the reference patched object streams through the same inner
    /// connection, the mirror does the same by delegation.</summary>
    public global::System.Collections.Generic.IAsyncEnumerable<global::PrimeBrick.Core.ExtJsonObject> stream(string text, global::System.Collections.Generic.IEnumerable<object?>? @params = null) =>
        this.inner.stream(text, @params);

    /// <summary>Neutralized by construction — the mirror of the reference
    /// no-op arrow `release: () => {}` the patch assigns over the real
    /// method. The transaction boundary belongs to the caller that checked
    /// the client out, never to the repository consuming it.</summary>
    public void release()
    {
        // neutralized by construction — the reference no-op arrow mirror.
    }
}
