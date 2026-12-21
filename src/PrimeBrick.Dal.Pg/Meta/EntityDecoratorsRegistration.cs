// EntityDecoratorsRegistration.cs — class-B hand-written shell (D-CS6):
// the registration half of the entity metadata assembly chain, mirror of the
// reference decorator bodies. The reference decorators execute this logic at
// class-definition time against the META WeakMap; here the same registration
// semantics run against the converted machinery's store through the partial
// seam — consumed two ways, never duplicated:
//
//   - the reflection loader (EntityMetaLoader) reads authored attributes;
//   - the conformance testee bridge materializes declaration documents into
//     attribute instances — the exact mirror of the reference fixture calling
//     the decorator functions imperatively.
//
// Method bodies mirror the reference decorator bodies statement-by-statement,
// validation texts byte-exact (the oracle measures refusal outcomes as
// contract — 41 of 66 derivation cases are refusals). The Reflect.defineMetadata
// lines of the reference bodies are engine bindings with no mirror need: C#
// consumers read the same facts through the converted readers (GetTableName,
// GetPrimaryKeyColumn) — the exclusion rationale of the decorator factories
// covers them verbatim.
//
// Coverage grows failure-driven with the oracle families (batch-12 ledger):
// this file carries exactly the families proven by the measured cases.

using System;

namespace PrimeBrick.Dal.Pg;

public static partial class EntityDecorators
{
    // ——— registration seam ————————————————————————————————————————
    // The converted EnsureMeta/TouchColumn are private statics of this same
    // class; the partial shell exposes them internally so the registration
    // core accumulates through the IDENTICAL primitives the reference bodies
    // use — never a parallel store, never a parallel shape.

    internal static ClassEntityMeta EnsureMetaForRegistration(global::System.Type ctor) => EnsureMeta(ctor);

    internal static ColumnRegistration TouchColumnForRegistration(global::System.Type ctor, string key) => TouchColumn(ctor, key);

    // ——— property-level registration ———————————————————————————————

    /// <summary>Mirror of the `@Key(opts?)` decorator body.</summary>
    public static void RegisterKey(global::System.Type ctor, string propertyKey, KeyAttribute? attr = null)
    {
        var col = TouchColumnForRegistration(ctor, propertyKey);
        col.isKey = true;
        col.nullable = false;
        col.keyGenerated = attr?.GeneratedOpt ?? col.keyGenerated ?? "identity";
        if (attr?.DefaultSqlOpt is not null) col.defaultSql = attr.DefaultSqlOpt;
    }

    /// <summary>Mirror of the `@Column(sqlName)` / `@Column(opts)` decorator
    /// body. The string overload and the options form unify exactly: the
    /// positional sqlName is the `{sqlName}` options form with identical
    /// outcome (reference-verified: the validation passes on sqlName alone
    /// and the remaining conditional copies are all absent).</summary>
    public static void RegisterColumn(global::System.Type ctor, string propertyKey, ColumnAttribute attr)
    {
        var col = TouchColumnForRegistration(ctor, propertyKey);

        if (
            attr.SqlNameOpt is null &&
            attr.PgTypeOpt is null &&
            attr.LengthOpt is null &&
            attr.PrecisionOpt is null &&
            attr.ScaleOpt is null &&
            attr.NullableOpt is null &&
            attr.DefaultSqlOpt is null &&
            attr.DefaultOpt is null &&
            attr.JsTypeOpt is null &&
            attr.CastInJoinOpt is null &&
            attr.WriteModeOpt is null
        )
        {
            throw new TypeError(
                "@Column({ … }) requires at least one of: sqlName, pgType, length, precision/scale, nullable, defaultSql, default, jsType, castInJoin, writeMode"
            );
        }
        if (attr.SqlNameOpt is not null) col.sqlName = attr.SqlNameOpt;
        if (attr.PgTypeOpt is not null) col.pgType = attr.PgTypeOpt;
        if (attr.LengthOpt is not null) col.length = attr.LengthOpt;
        if (attr.PrecisionOpt is not null) col.precision = attr.PrecisionOpt;
        if (attr.ScaleOpt is not null) col.scale = attr.ScaleOpt;
        if (attr.NullableOpt is not null)
        {
            col.nullable = attr.NullableOpt;
            col.nullableAuthored = true;
        }
        if (attr.DefaultOpt is not null && attr.DefaultSqlOpt is not null)
        {
            throw new TypeError(
                "@Column({ … }): 'default' (ColumnDefault enum) and 'defaultSql' (raw) are mutually exclusive"
            );
        }
        if (attr.DefaultOpt is not null) col.defaultSql = attr.DefaultOpt;
        if (attr.DefaultSqlOpt is not null) col.defaultSql = attr.DefaultSqlOpt;
        if (attr.JsTypeOpt is not null) col.jsType = attr.JsTypeOpt;
        if (attr.CastInJoinOpt is not null) col.castInJoin = attr.CastInJoinOpt;
        if (attr.WriteModeOpt is not null && attr.WriteModeOpt != "full") col.writeMode = attr.WriteModeOpt;
    }

    /// <summary>Mirror of the `@Unique()` / `@Unique(indexName, orderPriority)`
    /// decorator body. Repeatable in the reference across multiple declarations
    /// of the same property — each call merges-or-pushes its membership.</summary>
    public static void RegisterUnique(global::System.Type ctor, string propertyKey, UniqueAttribute? attr = null)
    {
        var col = TouchColumnForRegistration(ctor, propertyKey);
        col.isUnique = true;
        // Unique columns default to NOT NULL, but an explicit
        // @Column({ nullable: true }) wins (reference comment verbatim) —
        // the ordering-sensitive copy reads the CURRENT registration state.
        if (col.nullable is null) col.nullable = false;
        if (attr?.IndexNameOpt is not null)
        {
            col.uniques ??= new global::System.Collections.Generic.List<UniqueMembershipFrame>();
            UniqueMembershipFrame? existing = null;
            foreach (var u in col.uniques)
            {
                if (u.name == attr.IndexNameOpt) { existing = u; break; }
            }
            if (existing is not null) existing.order = attr.OrderPriorityOpt ?? 0;
            else
            {
                col.uniques.Add(new UniqueMembershipFrame { name = attr.IndexNameOpt, order = attr.OrderPriorityOpt ?? 0 });
            }
        }
    }

    /// <summary>Mirror of the `@ReasonOf(parentField)` decorator body —
    /// validation texts byte-exact, the oracle measures refusals.</summary>
    public static void RegisterReasonOf(global::System.Type ctor, string propertyKey, ReasonOfAttribute attr)
    {
        var where = $"{ctor.Name}.{propertyKey}";
        if (attr.ParentField is null || attr.ParentField.Trim() == "")
        {
            throw new TypeError($"{where}: @ReasonOf requires the parent field property name");
        }
        if (attr.ParentField == propertyKey)
        {
            throw new TypeError($"{where}: @ReasonOf cannot bind the column to itself");
        }
        TouchColumnForRegistration(ctor, propertyKey).reasonOf = attr.ParentField;
    }

    /// <summary>Mirror of the `@IanaOf(instantField)` decorator body.</summary>
    public static void RegisterIanaOf(global::System.Type ctor, string propertyKey, IanaOfAttribute attr)
    {
        var where = $"{ctor.Name}.{propertyKey}";
        if (attr.InstantField is null || attr.InstantField.Trim() == "")
        {
            throw new TypeError($"{where}: @IanaOf requires the instant partner property name");
        }
        if (attr.InstantField == propertyKey)
        {
            throw new TypeError($"{where}: @IanaOf cannot bind the column to itself");
        }
        TouchColumnForRegistration(ctor, propertyKey).ianaOf = attr.InstantField;
    }

    /// <summary>Mirror of the `@Ref(entity)` decorator body.</summary>
    public static void RegisterRef(global::System.Type ctor, string propertyKey, RefAttribute attr)
    {
        TouchColumnForRegistration(ctor, propertyKey).refEntity = attr.Entity;
    }

    /// <summary>Mirror of the `@OwnershipEdge(entity)` decorator body.</summary>
    public static void RegisterOwnershipEdge(global::System.Type ctor, string propertyKey, OwnershipEdgeAttribute attr)
    {
        TouchColumnForRegistration(ctor, propertyKey).ownershipEdge = attr.Entity;
    }

    /// <summary>Mirror of the `@CloneField(what?)` decorator body — the type
    /// defaults to CLONED_FROM, nullable is forced true, only the CLONED_FROM
    /// type sets the isClone flag.</summary>
    public static void RegisterCloneField(global::System.Type ctor, string propertyKey, CloneFieldAttribute? attr = null)
    {
        var col = TouchColumnForRegistration(ctor, propertyKey);
        var type = attr?.WhatOpt ?? CloneFieldType.CLONED_FROM;
        col.cloneType = type;
        col.nullable = true;
        if (type == CloneFieldType.CLONED_FROM) col.isClone = true;
    }

    /// <summary>Mirror of the `@DeletableField(what?)` decorator body.</summary>
    public static void RegisterDeletableField(global::System.Type ctor, string propertyKey, DeletableFieldAttribute? attr = null)
    {
        var col = TouchColumnForRegistration(ctor, propertyKey);
        col.isDeletable = true;
        col.deletableType = attr?.WhatOpt ?? DeletableFieldType.DELETED_AT;
        col.nullable = true;
    }

    /// <summary>Mirror of the `@FieldSecured(opts?)` decorator body — each flag
    /// copies only when strictly true, exactly like the reference.</summary>
    public static void RegisterFieldSecured(global::System.Type ctor, string propertyKey, FieldSecuredAttribute? attr = null)
    {
        var col = TouchColumnForRegistration(ctor, propertyKey);
        col.fieldSecured = true;
        if (attr?.HotOpt is true) col.securedHot = true;
        if (attr?.PersonalDataOpt is true) col.personalData = true;
    }

    /// <summary>Mirror of the `@AuditableField(what)` decorator body.</summary>
    public static void RegisterAuditableField(global::System.Type ctor, string propertyKey, AuditableFieldAttribute attr)
    {
        var col = TouchColumnForRegistration(ctor, propertyKey);
        col.isAuditable = true;
        col.auditableType = attr.What;
    }

    // ——— class-level registration ——————————————————————————————————

    /// <summary>Mirror of the `@Entity(tableName?, schemaOrOptions?)` decorator
    /// body. The reference falls back to `ctor.name` — the mirror reads
    /// <c>Type.Name</c>, the same simple class name the reference
    /// constructor carries.</summary>
    public static void RegisterEntity(global::System.Type ctor, EntityAttribute attr)
    {
        var m = EnsureMetaForRegistration(ctor);
        m.tableName = attr.TableName ?? ctor.Name;
        if (attr.Schema is not null) m.tableSchema = attr.Schema;
    }
}
