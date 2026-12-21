// EntityMetaLoader.cs — class-B hand-written shell (D-CS6, batch-12): the
// reflection-time loader. Reads the native attribute declarations off an
// entity type and performs the registration through the converted machinery's
// seam — the C# mirror of what the TypeScript engine does implicitly when the
// decorator functions execute at class-definition time.
//
// Ordering is canonical, never reflection-accidental: the reference fixture
// (and the TS decorator evaluation order) apply property-level facets before
// class-level declarations and @Entity last — the loader reproduces that
// order family-by-family so ordering-sensitive semantics (authored nullability
// winning over @Key's NOT NULL, unique-group merge-or-push) cannot drift.
// Within one property the family order mirrors the reference fixture's
// materialization order exactly — the single shared scenario path the census
// measures.
//
// v1 mechanism is reflection at startup, cached downstream by the derivation
// machinery itself (D-CS8) — source generators are later hardening, never a
// semantic difference.

using System;
using System.Reflection;

namespace PrimeBrick.Dal.Pg.Meta;

/// <summary>
/// The reflection loader — thin by construction: it reads declarations and
/// delegates every semantic to the registration core, whose bodies mirror the
/// reference decorator bodies. Zero business logic here.
/// </summary>
public static class EntityMetaLoader
{
    /// <summary>
    /// Materialize the attribute declarations of <paramref name="type"/> into
    /// the converted metadata store. Idempotent across repeat loads of the
    /// same type: registration writes are get-or-create accumulations, exactly
    /// like the reference decorator executions.
    /// </summary>
    public static void LoadEntityType(global::System.Type type)
    {
        // property-level facets in the fixture-canonical family order —
        // enumeration order across members is semantically irrelevant because
        // every facet accumulates into its own column registration.
        foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (member is not PropertyInfo && member is not FieldInfo) continue;
            var propertyKey = member.Name;

            // calculated is the FIRST family in the fixture-canonical order —
            // before key/column — the reference materialization applies it
            // first so a later physical registration can only conflict by
            // deliberate authoring (the refusal case measures exactly that).
            var calculated = member.GetCustomAttribute<CalculatedAttribute>();
            if (calculated is not null) EntityDecorators.RegisterCalculated(type, propertyKey, calculated);

            var key = member.GetCustomAttribute<KeyAttribute>();
            if (key is not null) EntityDecorators.RegisterKey(type, propertyKey, key);

            var column = member.GetCustomAttribute<ColumnAttribute>();
            if (column is not null) EntityDecorators.RegisterColumn(type, propertyKey, column);

            // Unique is AllowMultiple — grouped memberships merge-or-push
            // per attribute, exactly like repeat decorator application.
            foreach (var unique in member.GetCustomAttributes<UniqueAttribute>())
            {
                EntityDecorators.RegisterUnique(type, propertyKey, unique);
            }

            // round-1 families in the fixture-canonical order — field-secured,
            // iana, ref, auditable, clone, deletable, ownership, reason. The
            // order across families is contract (the fixture materializes in
            // this exact sequence); within each the bodies are order-free.
            var fieldSecured = member.GetCustomAttribute<FieldSecuredAttribute>();
            if (fieldSecured is not null) EntityDecorators.RegisterFieldSecured(type, propertyKey, fieldSecured);

            var ianaOf = member.GetCustomAttribute<IanaOfAttribute>();
            if (ianaOf is not null) EntityDecorators.RegisterIanaOf(type, propertyKey, ianaOf);

            var refAttr = member.GetCustomAttribute<RefAttribute>();
            if (refAttr is not null) EntityDecorators.RegisterRef(type, propertyKey, refAttr);

            var auditable = member.GetCustomAttribute<AuditableFieldAttribute>();
            if (auditable is not null) EntityDecorators.RegisterAuditableField(type, propertyKey, auditable);

            var clone = member.GetCustomAttribute<CloneFieldAttribute>();
            if (clone is not null) EntityDecorators.RegisterCloneField(type, propertyKey, clone);

            var deletable = member.GetCustomAttribute<DeletableFieldAttribute>();
            if (deletable is not null) EntityDecorators.RegisterDeletableField(type, propertyKey, deletable);

            var ownership = member.GetCustomAttribute<OwnershipEdgeAttribute>();
            if (ownership is not null) EntityDecorators.RegisterOwnershipEdge(type, propertyKey, ownership);

            var partition = member.GetCustomAttribute<PartitionAttribute>();
            if (partition is not null) EntityDecorators.RegisterPartition(type, propertyKey, partition);

            var retention = member.GetCustomAttribute<RetentionAttribute>();
            if (retention is not null) EntityDecorators.RegisterRetention(type, propertyKey, retention);

            var index = member.GetCustomAttribute<IndexAttribute>();
            if (index is not null) EntityDecorators.RegisterIndex(type, propertyKey, index);

            var reasonOf = member.GetCustomAttribute<ReasonOfAttribute>();
            if (reasonOf is not null) EntityDecorators.RegisterReasonOf(type, propertyKey, reasonOf);
        }

        // class-level declarations after all property-level facets — unique
        // indexes repeatable, audit-trail, then @Entity last, the reference
        // evaluation order.
        foreach (var uniqueIndex in type.GetCustomAttributes<UniqueIndexAttribute>())
        {
            EntityDecorators.RegisterUniqueIndex(type, uniqueIndex);
        }

        var auditTrail = type.GetCustomAttribute<AuditTrailAttribute>();
        if (auditTrail is not null) EntityDecorators.RegisterAuditTrail(type, auditTrail);

        var entity = type.GetCustomAttribute<EntityAttribute>();
        if (entity is not null) EntityDecorators.RegisterEntity(type, entity);
    }
}
