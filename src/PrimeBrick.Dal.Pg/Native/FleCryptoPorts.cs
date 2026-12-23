// FleCryptoPorts — hand-written native shells (class B, CS-W03 round-15).
// The field-level-encryption contract seam of the reference: the crypto
// modules (crypto/field-key-custody.ts, crypto/field-write-path.ts) are NOT
// conversion targets — the .NET FLE subsystem arrives with native driver
// work, exactly like the QueryStream seam decision (ledgered round-14).
// These declarations are the thinnest possible shell: pure contract types,
// zero logic, faithful mirrors of the reference shapes so the converted
// Repository surface compiles without approximation. Nothing here carries
// business logic — the custody resolution itself is a runtime port the
// consumer injects, in the reference exactly like in the mirror.

namespace PrimeBrick.Dal.Pg;

/// <summary>
/// Input carrier of <see cref="FieldKeyCustodyPort.ResolveDek"/> — verbatim
/// member names mirroring the reference input shape (D-CS5).
/// </summary>
public sealed class ResolveDekInput
{
    /// <summary>Wire field schema.</summary>
    public string schema = null!;
    /// <summary>Wire field subject.</summary>
    public string subject = null!;
    /// <summary>The reference execute callback — sql plus parameters, rows back.</summary>
    public global::System.Func<string, object?[], global::System.Threading.Tasks.Task<ResolveDekRows>> execute = null!;
}

/// <summary>Rows carrier of the execute callback result — the reference `{ rows: unknown[] }` shape.</summary>
public sealed class ResolveDekRows
{
    /// <summary>Wire field rows.</summary>
    public object?[] rows = null!;
}

/// <summary>
/// Mirror of the reference FieldKeyCustodyPort contract — get-or-create the
/// subject's DEK. The same call serves create and update: get-or-create
/// returns the row-lifetime key when present and legitimately mints on first
/// secured touch of a pre-existing row. Contract only — implementations are
/// consumer-injected exactly like in the reference.
/// </summary>
public interface FieldKeyCustodyPort
{
    /// <summary>Get-or-create the subject's DEK — byte[] mirrors the reference Uint8Array key material.</summary>
    global::System.Threading.Tasks.Task<byte[]> ResolveDek(ResolveDekInput input);
}

/// <summary>
/// Mirror of the reference SecuredWriteValue data shape — one secured field
/// held aside for the ext write path. Verbatim member names (D-CS5).
/// </summary>
public sealed class SecuredWriteValue
{
    /// <summary>Wire field propertyKey.</summary>
    public string propertyKey = null!;
    /// <summary>Wire field sqlName.</summary>
    public string sqlName = null!;
    /// <summary>The raw payload value — string to seal, null to clear.</summary>
    public object? value;
}
