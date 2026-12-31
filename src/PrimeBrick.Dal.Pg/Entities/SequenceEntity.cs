// SequenceEntity.cs — class-C native declaration shell (D-CS6, wave-2m).
// The verbatim mirror of the reference dal-v3 src/entities/sequence-entity.ts:
// one registry row per named sequence (`sequences` table). The Auditable and
// Deletable mixin columns are flattened verbatim — the reference prototype-chain
// merge produces exactly this column set. The reference seals the constructor
// against subclassing; the mirror shell is `sealed`, the same fact declaratively.

namespace PrimeBrick.Dal.Pg;

/// <summary>
/// Mirror of `@Entity("sequences")` + `@AuditTrail()` + the binding-key default
/// index (columns binding_key + default_from desc nulls-last, where deleted_at IS NULL).
/// </summary>
[Entity("sequences")]
[AuditTrail]
[Index(Name = "sequences_binding_key_default_from_idx", Where = "deleted_at IS NULL", Columns = new[] { "binding_key", "default_from" })]
public sealed class SequenceEntity
{
    /// <summary>Mirror of `@Key() @Column({pgType:"uuid"}) uuid`.</summary>
    [Key]
    [Column(PgType = "uuid")]
    public string uuid = null!;

    /// <summary>Operator-facing name — display data, never an identity.</summary>
    [Column(PgType = "varchar", Length = 100, Nullable = false)]
    public string name = null!;

    /// <summary>Authored pattern verbatim — {seq:W}, date tokens, {sez}/{sez2}/{sez3}.</summary>
    [Column(PgType = "text", Nullable = false)]
    public string pattern = null!;

    /// <summary>Signed increment per emitted code — non-zero by service validation.</summary>
    [Column(Nullable = false, JsType = "bigint", DefaultSql = "1")]
    public global::System.Numerics.BigInteger step;

    /// <summary>First next-to-emit value for a fresh (period, partition) counter.</summary>
    [Column(Nullable = false, JsType = "bigint", DefaultSql = "1")]
    public global::System.Numerics.BigInteger start;

    /// <summary>IANA zone for date tokens + period_key boundary.</summary>
    [Column(PgType = "varchar", Length = 100, Nullable = false, DefaultSql = "'UTC'")]
    public string tz = null!;

    /// <summary>i18n key for the explanatory description.</summary>
    [Column(PgType = "varchar", Length = 200, Nullable = true)]
    public string? description_key;

    /// <summary>Row-owned sezionale default — the pattern's {sez} slot.</summary>
    [Column(PgType = "varchar", Length = 200, Nullable = true)]
    public string? sez;

    /// <summary>Row-owned sezionale default — the pattern's {sez2} slot.</summary>
    [Column(PgType = "varchar", Length = 200, Nullable = true)]
    public string? sez2;

    /// <summary>Row-owned sezionale default — the pattern's {sez3} slot.</summary>
    [Column(PgType = "varchar", Length = 200, Nullable = true)]
    public string? sez3;

    /// <summary>Series identity for declared bindings — table.field form.</summary>
    [Column(PgType = "varchar", Length = 130, Nullable = true)]
    public string? binding_key;

    /// <summary>Revive spec — 'N (day|week|month|quarter|year)[s]' or '@at RFC3339'.</summary>
    [Column(PgType = "varchar", Length = 40, Nullable = true)]
    public string? revive_every;

    /// <summary>Overlap spec — 'N unit' or '@until RFC3339'.</summary>
    [Column(PgType = "varchar", Length = 40, Nullable = true)]
    public string? revive_grace;

    /// <summary>Which sez slot the period label advances at revive.</summary>
    [Column(PgType = "varchar", Length = 10, Nullable = true)]
    public string? revive_slot;

    /// <summary>Period boundary on the at axis — computed at create.</summary>
    [Column(PgType = "timestamptz", Nullable = true)]
    public global::System.DateTimeOffset? expire_at;

    /// <summary>Physical retirement instant — expire_at + revive_grace.</summary>
    [Column(PgType = "timestamptz", Nullable = true)]
    public global::System.DateTimeOffset? switch_at;

    /// <summary>When the row starts serving as the binding default.</summary>
    [Column(PgType = "timestamptz", Nullable = true)]
    public global::System.DateTimeOffset? default_from;

    /// <summary>Chain link to the retired predecessor — job idempotency.</summary>
    [Column(PgType = "uuid", Nullable = true)]
    public string? revived_from;

    /// <summary>When the revive actually ran — may lag expire_at.</summary>
    [Column(PgType = "timestamptz", Nullable = true)]
    public global::System.DateTimeOffset? revived_at;

    /// <summary>Who fired the revive — system/job actor today.</summary>
    [Column(PgType = "varchar", Length = 100, Nullable = true)]
    public string? revived_by;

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

    // — Deletable mixin columns, flattened verbatim from entity-base.ts —

    /// <summary>Mirror of `@DeletableField(DELETED_AT) deleted_at`.</summary>
    [DeletableField("DELETED_AT")]
    public global::System.DateTimeOffset? deleted_at;

    /// <summary>Mirror of `@DeletableField(DELETED_BY) @Ref("user_profile") deleted_by`.</summary>
    [DeletableField("DELETED_BY")]
    [Ref("user_profile")]
    public string? deleted_by;
}
