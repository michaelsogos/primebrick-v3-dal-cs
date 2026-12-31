// SequenceCounterEntity.cs — class-C native declaration shell (D-CS6, wave-2m).
// The verbatim mirror of the reference dal-v3 src/entities/sequence-counter-entity.ts:
// the machine state of a persisted sequence (`sequence_counters` table) — NOT a
// domain entity, rows exist only to be claimed atomically inside a consumer's
// transaction. The reference decorator execution is declarative here: the
// reflection loader (EntityMetaLoader) performs the registration. The Auditable
// mixin columns are flattened verbatim — the reference prototype-chain merge
// produces exactly this column set.

namespace PrimeBrick.Dal.Pg;

/// <summary>
/// Mirror of `@Entity("sequence_counters", { events: false })` + `@UniqueIndex({name})`.
/// Identity = (sequence_uuid, period_key, partition_key); counter is NEXT-TO-EMIT.
/// </summary>
[Entity("sequence_counters", EventsDisabled = true)]
[UniqueIndex("sequence_counters_identity")]
public sealed class SequenceCounterEntity
{
    /// <summary>Mirror of `@Key() @Column({pgType:"uuid"}) uuid`.</summary>
    [Key]
    [Column(PgType = "uuid")]
    public string uuid = null!;

    /// <summary>→ sequences.uuid of the owning definition (same module schema).</summary>
    [Unique("sequence_counters_identity", 0)]
    [Column(PgType = "uuid", Nullable = false)]
    public string sequence_uuid = null!;

    /// <summary>Period identity from derivePeriodKey — '' for period-free patterns.</summary>
    [Unique("sequence_counters_identity", 1)]
    [Column(PgType = "varchar", Length = 64, Nullable = false, DefaultSql = "''")]
    public string period_key = null!;

    /// <summary>Sezionale tuple sez\x1fsez2\x1fsez3 — ''…'' when partition-free.</summary>
    [Unique("sequence_counters_identity", 2)]
    [Column(PgType = "varchar", Length = 255, Nullable = false, DefaultSql = "''")]
    public string partition_key = null!;

    /// <summary>NEXT-TO-EMIT counter — claimed ranges bump it atomically.</summary>
    [Column(Nullable = false, JsType = "bigint")]
    public global::System.Numerics.BigInteger counter;

    /// <summary>Instant of the last claim (attribution, overwritten).</summary>
    [Column(Nullable = true, JsType = "instant")]
    public global::System.DateTimeOffset? last_alloc_at;

    /// <summary>Actor of the last claim (attribution, overwritten).</summary>
    [Column(PgType = "varchar", Length = 100, Nullable = true)]
    public string? last_alloc_by;

    /// <summary>Codes taken by the last claim (attribution, overwritten).</summary>
    [Column(Nullable = true, JsType = "bigint")]
    public global::System.Numerics.BigInteger? last_alloc_count;

    // — Auditable mixin columns, flattened verbatim from entity-base.ts —

    /// <summary>Mirror of `@AuditableField(CREATED_AT) created_at`.</summary>
    [AuditableField("CREATED_AT")]
    public global::System.DateTimeOffset created_at;

    /// <summary>Mirror of `@AuditableField(CREATED_BY) @Ref("user_profile") created_by`.</summary>
    [AuditableField("CREATED_BY")]
    [Ref("user_profile")]
    public string created_by = null!;

    /// <summary>Mirror of `@AuditableField(UPDATED_AT) updated_at`.</summary>
    [AuditableField("UPDATED_AT")]
    public global::System.DateTimeOffset updated_at;

    /// <summary>Mirror of `@AuditableField(UPDATED_BY) @Ref("user_profile") updated_by`.</summary>
    [AuditableField("UPDATED_BY")]
    [Ref("user_profile")]
    public string updated_by = null!;

    /// <summary>Mirror of `@AuditableField(VERSION) version` (optimistic-lock column).</summary>
    [AuditableField("VERSION")]
    public global::System.Numerics.BigInteger version;
}
