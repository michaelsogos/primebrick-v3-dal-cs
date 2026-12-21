// EntityAttributes.cs — class-C native declaration shells (D-CS6, batch-12).
// The C# mirror of the reference TypeScript decorator declarations: passive
// data carriers, zero logic. The reference decorators execute registration
// at class-definition time; C# attributes are declarative — the reflection
// loader (EntityMetaLoader) performs the registration through the converted
// machinery's seam. Every attribute mirrors the reference option shape with
// verbatim semantics:
//
//   - TS optional fields mirror as presence-tracked properties: attribute
//     property types cannot be nullable in C#, so every optional field
//     carries a nullable backing field the setter populates — "unset" IS
//     the mirror of "undefined", and the registration core reads only the
//     internal raw accessors, never the public getters.
//   - Field names mirror the reference option names verbatim-semantics
//     (PascalCase per C# convention: sqlName → SqlName, pgType → PgType).
//
// Coverage grows failure-driven with the oracle families (batch-12 ledger):
// this file carries exactly the families whose registration core exists.

using System;

namespace PrimeBrick.Dal.Pg;

/// <summary>
/// Class-level entity declaration — mirror of `@Entity(tableName?, schema?)`.
/// Positional tableName mirrors the reference positional overload; absence
/// mirrors `tableName ?? ctor.name` (the registration substitutes the type name).
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class EntityAttribute : Attribute
{
    /// <summary>Parameterless form — the table name falls back to the type name.</summary>
    public EntityAttribute() { }

    /// <summary>Positional table-name form, mirror of `@Entity("table_name")`.</summary>
    /// <param name="tableName">The SQL table name, verbatim.</param>
    public EntityAttribute(string tableName) { TableName = tableName; }

    /// <summary>The positional table name — null when unauthored.</summary>
    public string? TableName { get; }

    /// <summary>Mirror of `EntityOptions.schema`.</summary>
    public string? Schema { get; set; }
}

/// <summary>
/// Property-level primary-key declaration — mirror of `@Key(opts?)`.
/// `generated` defaults to "identity" inside the registration, exactly like
/// the reference body (`opts?.generated ?? col.keyGenerated ?? "identity"`).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class KeyAttribute : Attribute
{
    private string? _generated;
    private string? _defaultSql;

    /// <summary>Mirror of `KeyOptions.generated` — "identity" | "manual".</summary>
    public string? Generated { get => _generated; set => _generated = value; }

    /// <summary>Mirror of `KeyOptions.defaultSql`.</summary>
    public string? DefaultSql { get => _defaultSql; set => _defaultSql = value; }

    internal string? GeneratedOpt => _generated;
    internal string? DefaultSqlOpt => _defaultSql;
}

/// <summary>
/// Property-level column declaration — mirror of `@Column(sqlName)` and
/// `@Column(opts)`. The positional string overload mirrors the reference
/// string form; the named properties mirror `ColumnOptions` field-by-field
/// with presence tracking (unset = undefined, never a fabricated default).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class ColumnAttribute : Attribute
{
    private string? _sqlName;
    private string? _pgType;
    private int? _length;
    private int? _precision;
    private int? _scale;
    private bool? _nullable;
    private string? _defaultSql;
    private string? _default;
    private string? _jsType;
    private string? _castInJoin;
    private string? _writeMode;

    /// <summary>Options-object form — mirror of `@Column({ … })`.</summary>
    public ColumnAttribute() { }

    /// <summary>Mirror of the `@Column(sqlName)` string overload.</summary>
    /// <param name="sqlName">The SQL column name, verbatim.</param>
    public ColumnAttribute(string sqlName) { _sqlName = sqlName; }

    /// <summary>Mirror of `ColumnOptions.sqlName`.</summary>
    public string? SqlName { get => _sqlName; set => _sqlName = value; }

    /// <summary>Mirror of `ColumnOptions.pgType`.</summary>
    public string? PgType { get => _pgType; set => _pgType = value; }

    /// <summary>Mirror of `ColumnOptions.length`. The public getter returns 0
    /// when unauthored — registration never reads it (presence semantics live
    /// in the internal raw accessor).</summary>
    public int Length { get => _length ?? 0; set => _length = value; }

    /// <summary>Mirror of `ColumnOptions.precision` — same presence caveat as Length.</summary>
    public int Precision { get => _precision ?? 0; set => _precision = value; }

    /// <summary>Mirror of `ColumnOptions.scale` — same presence caveat as Length.</summary>
    public int Scale { get => _scale ?? 0; set => _scale = value; }

    /// <summary>Mirror of `ColumnOptions.nullable`. The public getter returns false
    /// when unauthored — registration never reads it.</summary>
    public bool Nullable { get => _nullable ?? false; set => _nullable = value; }

    /// <summary>Mirror of `ColumnOptions.defaultSql` (raw SQL DEFAULT expression).</summary>
    public string? DefaultSql { get => _defaultSql; set => _defaultSql = value; }

    /// <summary>Mirror of `ColumnOptions.default` — the ColumnDefault constant
    /// value (attributes cannot carry the reference enum object; the string
    /// constant carries the same bytes and the registration copies verbatim).</summary>
    public string? Default { get => _default; set => _default = value; }

    /// <summary>Mirror of `ColumnOptions.jsType`.</summary>
    public string? JsType { get => _jsType; set => _jsType = value; }

    /// <summary>Mirror of `ColumnOptions.castInJoin`.</summary>
    public string? CastInJoin { get => _castInJoin; set => _castInJoin = value; }

    /// <summary>Mirror of `ColumnOptions.writeMode`.</summary>
    public string? WriteMode { get => _writeMode; set => _writeMode = value; }

    // internal raw accessors — the registration core reads ONLY these:
    // null mirrors undefined, presence semantics are never approximated.
    internal string? SqlNameOpt => _sqlName;
    internal string? PgTypeOpt => _pgType;
    internal int? LengthOpt => _length;
    internal int? PrecisionOpt => _precision;
    internal int? ScaleOpt => _scale;
    internal bool? NullableOpt => _nullable;
    internal string? DefaultSqlOpt => _defaultSql;
    internal string? DefaultOpt => _default;
    internal string? JsTypeOpt => _jsType;
    internal string? CastInJoinOpt => _castInJoin;
    internal string? WriteModeOpt => _writeMode;
}

/// <summary>
/// Property-level uniqueness declaration — mirror of `@Unique()` and
/// `@Unique(indexName, orderPriority)`. Grouped uniques carry the index
/// name and order as constructor arguments (both positional in the reference).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class UniqueAttribute : Attribute
{
    private readonly string? _indexName;
    private readonly int? _orderPriority;

    /// <summary>Bare form — mirror of `@Unique()`: single-column uniqueness,
    /// never a group membership.</summary>
    public UniqueAttribute() { }

    /// <summary>Mirror of the grouped form `@Unique(indexName, orderPriority)` —
    /// the reference carries both positionally. `orderPriority` is optional in
    /// the reference body (`orderPriority ?? 0`): absent and zero produce
    /// identical registrations, so the constructor form loses no semantics.</summary>
    /// <param name="indexName">The shared unique-index name.</param>
    /// <param name="orderPriority">Column position within the group.</param>
    public UniqueAttribute(string indexName, int orderPriority)
    {
        _indexName = indexName;
        _orderPriority = orderPriority;
    }

    /// <summary>The group index name — null on the bare form.</summary>
    public string? IndexName => _indexName;

    /// <summary>The group order — 0 when unauthored (semantically identical,
    /// see the constructor remark).</summary>
    public int OrderPriority => _orderPriority ?? 0;

    internal string? IndexNameOpt => _indexName;
    internal int? OrderPriorityOpt => _orderPriority;
}

/// <summary>
/// Property-level reason-companion binding — mirror of `@ReasonOf(parentField)`:
/// binds the reason column to its parent deletable field. Validation semantics
/// (non-empty, never self-binding) live in the registration core.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class ReasonOfAttribute : Attribute
{
    /// <summary>Mirror of the positional `@ReasonOf(parentField)`.</summary>
    /// <param name="parentField">The parent field property name, verbatim.</param>
    public ReasonOfAttribute(string parentField) { ParentField = parentField; }

    /// <summary>The parent field property name.</summary>
    public string ParentField { get; }
}

/// <summary>
/// Property-level iana-timezone binding — mirror of `@IanaOf(instantField)`:
/// binds the timezone column to its instant partner. Validation semantics live
/// in the registration core.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class IanaOfAttribute : Attribute
{
    /// <summary>Mirror of the positional `@IanaOf(instantField)`.</summary>
    /// <param name="instantField">The instant partner property name, verbatim.</param>
    public IanaOfAttribute(string instantField) { InstantField = instantField; }

    /// <summary>The instant partner property name.</summary>
    public string InstantField { get; }
}

/// <summary>
/// Property-level ref-dictionary binding — mirror of `@Ref(entity)`.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class RefAttribute : Attribute
{
    /// <summary>Mirror of the positional `@Ref(entity)`.</summary>
    /// <param name="entity">The ref entity name, verbatim.</param>
    public RefAttribute(string entity) { Entity = entity; }

    /// <summary>The ref entity name.</summary>
    public string Entity { get; }
}

/// <summary>
/// Property-level ownership-edge binding — mirror of `@OwnershipEdge(entity)`.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class OwnershipEdgeAttribute : Attribute
{
    /// <summary>Mirror of the positional `@OwnershipEdge(entity)`.</summary>
    /// <param name="entity">The owned entity name, verbatim.</param>
    public OwnershipEdgeAttribute(string entity) { Entity = entity; }

    /// <summary>The owned entity name.</summary>
    public string Entity { get; }
}

/// <summary>
/// Property-level clone-field declaration — mirror of `@CloneField(what?)`.
/// The type falls back to CLONED_FROM inside the registration, exactly like
/// the reference body (`what ?? CloneFieldType.CLONED_FROM`).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class CloneFieldAttribute : Attribute
{
    private readonly string? _what;

    /// <summary>Bare form — the type defaults in the registration.</summary>
    public CloneFieldAttribute() { }

    /// <summary>Typed form — the CloneFieldType constant value.</summary>
    /// <param name="what">The clone field type constant, verbatim.</param>
    public CloneFieldAttribute(string what) { _what = what; }

    /// <summary>The declared clone type — null on the bare form.</summary>
    public string? What => _what;

    internal string? WhatOpt => _what;
}

/// <summary>
/// Property-level deletable-field declaration — mirror of `@DeletableField(what?)`.
/// The type falls back to DELETED_AT inside the registration.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class DeletableFieldAttribute : Attribute
{
    private readonly string? _what;

    /// <summary>Bare form — the type defaults in the registration.</summary>
    public DeletableFieldAttribute() { }

    /// <summary>Typed form — the DeletableFieldType constant value.</summary>
    /// <param name="what">The deletable field type constant, verbatim.</param>
    public DeletableFieldAttribute(string what) { _what = what; }

    /// <summary>The declared deletable type — null on the bare form.</summary>
    public string? What => _what;

    internal string? WhatOpt => _what;
}

/// <summary>
/// Property-level field-security declaration — mirror of
/// `@FieldSecured({hot?, personal_data?})`. Presence mirrors exactly: the
/// reference copies each flag only when strictly true.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class FieldSecuredAttribute : Attribute
{
    private bool? _hot;
    private bool? _personalData;

    /// <summary>Mirror of `hot` — hot-cache eligibility of the secured value.</summary>
    public bool Hot { get => _hot ?? false; set => _hot = value; }

    /// <summary>Mirror of `personal_data`.</summary>
    public bool PersonalData { get => _personalData ?? false; set => _personalData = value; }

    internal bool? HotOpt => _hot;
    internal bool? PersonalDataOpt => _personalData;
}

/// <summary>
/// Property-level auditable-field declaration — mirror of `@AuditableField(what)`.
/// The type is mandatory in the reference (positional argument).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class AuditableFieldAttribute : Attribute
{
    /// <summary>Mirror of the positional `@AuditableField(what)`.</summary>
    /// <param name="what">The AuditableFieldType constant value, verbatim.</param>
    public AuditableFieldAttribute(string what) { What = what; }

    /// <summary>The auditable field type constant.</summary>
    public string What { get; }
}
