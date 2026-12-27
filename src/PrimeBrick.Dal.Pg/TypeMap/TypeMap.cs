// TypeMap.cs — pg type mapping shell (CS-W02 MG1), hand-written native
// module hash-ledgered per the user-ratified decision 2026-12-18
// (arch-polyglot-csharp-microservices.md ledger: "type-mapping SHELL-NATIVE
// ratificata"). The semantic template is the contract itself — the same
// transcription python performed in primebrick-v3-dal-py typemap.py,
// measured by the same golden vectors, never guessed:
//
//   driver  — pg wire text → driver-native value. numeric stays VERBATIM
//     STRING at this plane (scale preserved, never parsed); json/jsonb parse
//     with JS number semantics INCLUDING the float64 precision loss the
//     contract pins honestly; timestamp-without-tz interprets in the session
//     zone (Europe/Rome pinned).
//   hydrate — driver value → entity value, directed by pg_type. numeric
//     becomes decimal here (and only here); vector text becomes a Vector.
//   param   — entity value → pg parameter form. decimal drops its marker;
//     jsonb serialization coerces bigint through float64 (precision loss
//     pinned, never hidden).
//   wire    — entity value → ext-json wire form. decimal self-describes
//     with the trailing d; bytea degrades to an index-keyed object (the JS
//     serialization quirk the contract pins); vector erases to a plain array.
//
// Why shell and not conversion: the driver plane semantics live inside the
// node-pg library — no TypeScript source exists to convert — and the
// hydrate/param planes are thin dispatch over JavaScript-runtime behaviors
// (lenient Date parsing, JSON.stringify coercions) that have no convertible
// shape either. The oracle makes a future regeneration safe: the vectors
// prove equivalence, whenever the converter grows the capabilities.
//
// Value model (the fabric dynamic typing for this plane):
//   null, BigInteger (bigint), double (number), string, bool,
//   BigDecimal (decimal), DateTimeOffset (instant, always UTC),
//   byte[] (bytea), Vector, List<object?> (array),
//   ExtJsonObject (order-preserving object — the fabric representation).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using PrimeBrick.Core;
using PrimeBrick.Decimal;

namespace PrimeBrick.Dal.Pg;

/// <summary>
/// Mirrors the reference error vocabulary — the neg vectors compare the
/// rendered text, so the class name is part of the contract surface. The
/// harness protocol renders <c>{TypeName}: {Message}</c>, exactly like
/// python's <c>type(exc).__name__</c> rendering.
/// </summary>
public class DecimalError : Exception
{
    /// <summary>Create the contract-shaped decimal failure.</summary>
    public DecimalError(string message) : base(message) { }
}

/// <summary>
/// pgvector value — a distinct type, never a plain list: the wire plane
/// erases it to an array, but hydration must tell it apart from one.
/// </summary>
public sealed class Vector
{
    private readonly List<double> values;

    /// <summary>Create from component values — they must be finite.</summary>
    public Vector(IEnumerable<double> components)
    {
        values = new List<double>();
        foreach (var c in components)
        {
            if (double.IsNaN(c) || double.IsInfinity(c))
                throw new ArgumentException($"Vector components must be finite numbers, got {c}");
            values.Add(c);
        }
    }

    /// <summary>The component values, never mutated in place.</summary>
    public IReadOnlyList<double> Values => values;

    /// <summary>Parse the pgvector literal <c>[v1,v2,…]</c>.</summary>
    public static Vector FromText(string text)
    {
        var inner = text.Trim();
        if (!inner.StartsWith("[", StringComparison.Ordinal) || !inner.EndsWith("]", StringComparison.Ordinal))
            throw new FormatException($"vector literal must be bracketed: {text}");
        var body = inner.Substring(1, inner.Length - 2).Trim();
        if (body.Length == 0) return new Vector(Array.Empty<double>());
        return new Vector(body.Split(',').Select(p => double.Parse(p.Trim(), CultureInfo.InvariantCulture)));
    }

    /// <summary><c>[1,2,3]</c> — the pgvector text input/output literal.</summary>
    public string Literal() => "[" + string.Join(",", values.Select(TypeMap.PlainNumber)) + "]";

    /// <summary>The reference <c>toString</c> IS the literal — the override carries it exactly.</summary>
    public override string ToString() => Literal();

    /// <summary>
    /// The union-dispatch factory — the exact mirror of the reference
    /// <c>Vector.from(v)</c> static (types/vector.ts): a Vector instance passes
    /// through by identity; a string parses leniently (bracketed or bare —
    /// the reference strips brackets only when present, never requires them);
    /// anything else is treated as the component sequence. Finite validation
    /// lives in the constructor exactly like the reference fromNumbers loop.
    /// </summary>
    public static Vector From(object? v)
    {
        if (v is Vector existing) return existing;
        if (v is string s)
        {
            var trimmed = s.Trim();
            var inner = trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal)
                ? trimmed.Substring(1, trimmed.Length - 2)
                : trimmed;
            if (inner.Trim().Length == 0) return new Vector(Array.Empty<double>());
            return new Vector(inner.Split(',').Select(part => double.Parse(part.Trim(), CultureInfo.InvariantCulture)));
        }
        if (v is System.Collections.IEnumerable seq)
            return new Vector(seq.Cast<object?>().Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture)));
        throw new ArgumentException($"Vector.From: unsupported component source {v?.GetType().FullName ?? "null"}");
    }

    /// <summary>Component-sequence construction — the reference <c>fromNumbers</c> mirror.</summary>
    public static Vector FromNumbers(IEnumerable<double> components) => new Vector(components);
}

/// <summary>
/// The pg type-mapping shell — three conversion planes plus the wire
/// degradation, transcribed from the contract. Static, allocation-light,
/// thread-safe by immutability.
/// </summary>
public static class TypeMap
{
    private static readonly TimeZoneInfo Rome = TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome");

    /// <summary>positional shortest form for vector literals — 1.5 → '1.5', 2.0 → '2'.</summary>
    internal static string PlainNumber(double f)
    {
        if (f == Math.Floor(f) && !double.IsInfinity(f))
            return ((long)f).ToString(CultureInfo.InvariantCulture);
        return f.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Decimal constructor with the reference fail-closed vocabulary:
    /// non-finite inputs reject with the exact contractual error text —
    /// <c>Decimal cannot represent non-finite value: "NaN"</c> — the
    /// JSON.stringify-quoted input included verbatim.
    /// </summary>
    public static BigDecimal Dec(string input)
    {
        var s = input.TrimEnd('d');
        if (s is "NaN" or "Infinity" or "-Infinity")
            throw new DecimalError($"Decimal cannot represent non-finite value: \"{s}\"");
        try
        {
            return BigDecimal.Parse(s);
        }
        catch (Exception e) when (e is DecimalException or FormatException)
        {
            throw new DecimalError($"Decimal cannot parse value: \"{s}\"");
        }
    }

    // ─── JS number-to-string (shortest round-trip digits, positional or exponent)
    // Needed for the jsonb param coercion: float64 values render per JS
    // String() semantics — '9007199254740993000', never the exact-binary form.
    // Port of the python typemap.py algorithm, itself transcribed from the
    // contract: .NET shortest-roundtrip formatting produces the same digit
    // sequence python repr/JS String compute (Ryu-class shortest algorithms
    // in every runtime), only the positional/exponent SHAPES differ — and
    // the algorithm normalizes the shape itself.

    /// <summary>Render a double per JavaScript <c>String(n)</c> semantics.</summary>
    public static string JsNumberToString(double f)
    {
        if (double.IsNaN(f) || double.IsInfinity(f))
            throw new ArgumentException("non-finite number");
        if (f == 0) return "0";
        var sign = f < 0 ? "-" : "";
        // shortest round-trip digit sequence — .NET default formatting is
        // shortest-roundtrippable since .NET Core 3.0, exponent shape
        // "1.5E-07" or positional, both normalized below.
        var r = Math.Abs(f).ToString(CultureInfo.InvariantCulture);
        string mant;
        int exp10;
        var eIdx = r.IndexOf('E');
        if (eIdx >= 0)
        {
            mant = r.Substring(0, eIdx);
            exp10 = int.Parse(r.Substring(eIdx + 1), CultureInfo.InvariantCulture);
        }
        else
        {
            mant = r;
            exp10 = 0;
        }
        var digits = mant.Replace(".", "").TrimStart('0').TrimEnd('0');
        if (digits.Length == 0) digits = "0";
        int point;
        var dotIdx = mant.IndexOf('.');
        if (dotIdx >= 0)
        {
            var intPart = mant.Substring(0, dotIdx);
            if (intPart != "0")
            {
                point = intPart.Length;
            }
            else
            {
                var frac = mant.Substring(dotIdx + 1);
                var leading = frac.Length - frac.TrimStart('0').Length;
                point = -leading;
            }
        }
        else
        {
            point = mant.Length;
        }
        var decPos = point + exp10;
        var n = digits.Length;
        if (decPos <= 0)
        {
            if (decPos < -5)
                return sign + digits[0] + (n > 1 ? "." + digits.Substring(1) : "") + "e" + (decPos - 1).ToString(CultureInfo.InvariantCulture);
            return sign + "0." + new string('0', -decPos) + digits;
        }
        if (decPos >= n)
        {
            if (decPos > 21)
                return sign + digits[0] + (n > 1 ? "." + digits.Substring(1) : "") + "e+" + (decPos - 1).ToString(CultureInfo.InvariantCulture);
            return sign + digits + new string('0', decPos - n);
        }
        return sign + digits.Substring(0, decPos) + "." + digits.Substring(decPos);
    }

    // ─── driver plane: pg wire text → native ─────────────────────────────

    /// <summary>
    /// PG array literal <c>{a,b,"c d"}</c> → list, elements converted by
    /// <paramref name="elem"/>. Minimal honest parser: handles quoting and
    /// backslash escapes; the golden exercises the plain forms. NULL elements
    /// (unquoted) are preserved as null — the transform is not invoked for
    /// SQL NULL, mirroring postgres-array.
    /// </summary>
    internal static List<object?> ParsePgArray(string text, Func<string, object?> elem)
    {
        if (!text.StartsWith("{", StringComparison.Ordinal) || !text.EndsWith("}", StringComparison.Ordinal))
            throw new FormatException($"pg array literal must be braced: {text}");
        var body = text.Substring(1, text.Length - 2);
        var result = new List<object?>();
        if (body.Length == 0) return result;
        var items = new List<(string s, bool quoted)>();
        var cur = new StringBuilder();
        var inQ = false;
        var esc = false;
        var quoted = false;
        foreach (var ch in body)
        {
            if (esc) { cur.Append(ch); esc = false; }
            else if (ch == '\\' && inQ) { esc = true; }
            else if (ch == '"') { inQ = !inQ; quoted = true; }
            else if (ch == ',' && !inQ)
            {
                items.Add((cur.ToString(), quoted));
                cur.Clear();
                quoted = false;
            }
            else { cur.Append(ch); }
        }
        items.Add((cur.ToString(), quoted));
        foreach (var (s, q) in items)
            result.Add(s == "NULL" && !q ? null : elem(s));
        return result;
    }

    /// <summary>oid-directed wire parse — mirrors the ensureTypeParsers contract.</summary>
    public static object? DriverParse(int oid, string pgType, string wire, string? tz = null)
    {
        switch (oid)
        {
            case 20: // int8 → bigint
                return BigInteger.Parse(wire, CultureInfo.InvariantCulture);
            case 23: // int4 → number
            case 21: // int2 → number
            case 701: // float8
            case 700: // float4
                return double.Parse(wire, CultureInfo.InvariantCulture);
            case 1700: // numeric → verbatim string at the driver plane
                return wire;
            case 16: // boolean
                return wire == "t";
            case 25: // text
            case 2950: // uuid
            case 1082: // date
            case 1083: // time
                return wire;
            case 1184: // timestamptz → UTC instant — the wire carries its offset
                return ParseTimestamptz(wire);
            case 1114: // timestamp naive → interpreted in the session zone
            {
                var zone = tz is not null ? TimeZoneInfo.FindSystemTimeZoneById(tz) : Rome;
                var naive = DateTime.ParseExact(wire, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(naive, zone), TimeSpan.Zero);
            }
            case 3802: // jsonb — JS number semantics: every number is float64,
            case 114:  // precision loss included (the contract pins it honestly)
                return ParseJsonbWire(wire);
            case 17: // bytea hex format "\x…" → bytes
                if (!wire.StartsWith("\\x", StringComparison.Ordinal))
                    throw new FormatException($"bytea wire format not hex-prefixed: {wire.Substring(0, Math.Min(20, wire.Length))}");
                return Convert.FromHexString(wire.Substring(2));
            case 1009: // text[]
                return ParsePgArray(wire, s => s);
            case 1016: // int8[] → bigint elements
                return ParsePgArray(wire, s => (object?)BigInteger.Parse(s, CultureInfo.InvariantCulture));
            case 1231: // numeric[] → verbatim strings, same plane doctrine
                return ParsePgArray(wire, s => s);
            default:
                // unknown oid (extension types — pgvector included): verbatim string
                return wire;
        }
    }

    private static DateTimeOffset ParseTimestamptz(string wire)
    {
        // pg text output shape: "2025-03-15 10:30:00+02" — space separator,
        // hour-precision offset, optional fractional seconds.
        var m = System.Text.RegularExpressions.Regex.Match(
            wire, @"^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2}:\d{2}(?:\.\d+)?)([+-]\d{2}(?::?\d{2})?)$");
        if (!m.Success) throw new FormatException($"timestamptz wire shape unrecognized: {wire}");
        var dateTime = DateTime.ParseExact($"{m.Groups[1].Value} {m.Groups[2].Value}",
            "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var offsetText = m.Groups[3].Value.Replace(":", "");
        var hours = int.Parse(offsetText.Substring(0, 3), CultureInfo.InvariantCulture);
        var minutes = offsetText.Length > 3
            ? int.Parse(offsetText.Substring(3), CultureInfo.InvariantCulture) * Math.Sign(hours == 0 ? 1 : hours)
            : 0;
        var offset = new TimeSpan(hours, minutes, 0);
        return new DateTimeOffset(dateTime, offset).ToUniversalTime();
    }

    private static object? ParseJsonbWire(string wire)
    {
        // System.Text.Json is the BCL runtime facility here — never the
        // ext-json implementation under test (that surface is byte-exact
        // hand-controlled by doctrine); the jsonb COLUMN codec needs exactly
        // its float64 number semantics, precision loss included.
        using var doc = JsonDocument.Parse(wire);
        return JsonElementToValue(doc.RootElement);
    }

    private static object? JsonElementToValue(JsonElement el)
    {
        switch (el.ValueKind)
        {
            case JsonValueKind.Null: return null;
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            case JsonValueKind.Number: return el.GetDouble();
            case JsonValueKind.String: return el.GetString();
            case JsonValueKind.Array:
                var list = new List<object?>();
                foreach (var item in el.EnumerateArray()) list.Add(JsonElementToValue(item));
                return list;
            case JsonValueKind.Object:
                var obj = new ExtJsonObject();
                foreach (var prop in el.EnumerateObject()) obj[prop.Name] = JsonElementToValue(prop.Value);
                return obj;
            default: return null;
        }
    }

    // ─── hydrate plane: driver value → entity value, pg_type-directed ────

    /// <summary>Normalise a driver value into the entity-side type, pg_type-directed.</summary>
    public static object? Hydrate(string pgType, object? value)
    {
        if (value is null) return null;
        var baseType = pgType.ToLowerInvariant();
        switch (baseType)
        {
            case "numeric":
            case "decimal":
                if (value is BigDecimal) return value;
                return Dec(value is string s ? s : Convert.ToString(value, CultureInfo.InvariantCulture)!);
            case "bigint[]":
            case "int8[]":
                if (value is List<object?> arr)
                    return arr.Select(x => x is null ? null : (object?)ToBigInteger(x)).ToList();
                return value;
            case "numeric[]":
            case "decimal[]":
                if (value is List<object?> arrD)
                    return arrD.Select(x => x is null ? null : x is BigDecimal ? x : (object?)Dec(Convert.ToString(x, CultureInfo.InvariantCulture)!)).ToList();
                return value;
            case "timestamptz":
            case "timestamp":
                if (value is DateTimeOffset) return value;
                if (value is string ts)
                    return DateTimeOffset.Parse(ts, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime();
                return value;
            case "vector":
                if (value is Vector) return value;
                if (value is string vs) return Vector.FromText(vs);
                return value;
            default:
                return value;
        }
    }

    private static BigInteger ToBigInteger(object value) => value switch
    {
        BigInteger bi => bi,
        double d => new BigInteger(d),
        string s => BigInteger.Parse(s, CultureInfo.InvariantCulture),
        _ => new BigInteger(System.Convert.ToInt64(value, CultureInfo.InvariantCulture)),
    };

    // ─── param plane: entity value → pg parameter form ───────────────────

    /// <summary>Convert an entity value into its pg parameter form.</summary>
    public static object? ToParam(string pgType, object? value)
    {
        if (value is null) return null;
        var baseType = pgType.ToLowerInvariant();
        switch (baseType)
        {
            case "numeric":
            case "decimal":
                return value is BigDecimal bd ? bd.ToPG() : value;
            case "numeric[]":
            case "decimal[]":
                if (value is List<object?> arr)
                    return arr.Select(x => x is BigDecimal d ? (object?)d.ToPG() : x).ToList();
                return value;
            case "vector":
                return value is Vector v ? v.Literal() : value;
            case "jsonb":
            case "json":
                return JsonbDumps(JsonbCoerce(value));
            default:
                return value;
        }
    }

    private static object? JsonbCoerce(object? node)
    {
        // jsonb param serialization walks the object coercing every bigint
        // through float64 — the precision loss the contract pins, never hidden.
        switch (node)
        {
            case bool b: return b;
            case BigInteger bi: return (double)bi;
            case BigDecimal bd: return bd.ToDouble();
            case List<object?> list: return list.Select(JsonbCoerce).ToList();
            case ExtJsonObject obj:
                var outObj = new ExtJsonObject();
                foreach (var key in obj.Keys) outObj[key] = JsonbCoerce(obj.GetOrNull(key));
                return outObj;
            default: return node;
        }
    }

    private static string JsonbDumps(object? node)
    {
        // compact json with JS number rendering for floats — plain JSON by
        // contract: jsonb stores never carry ext-json tagged descriptors.
        switch (node)
        {
            case null: return "null";
            case bool b: return b ? "true" : "false";
            case double d: return JsNumberToString(d);
            case BigInteger bi: return bi.ToString(CultureInfo.InvariantCulture);
            case string s: return JsonbEscapeString(s);
            case List<object?> list:
                return "[" + string.Join(",", list.Select(JsonbDumps)) + "]";
            case ExtJsonObject obj:
                return "{" + string.Join(",", obj.Keys.Select(k => JsonbEscapeString(k) + ":" + JsonbDumps(obj.GetOrNull(k)))) + "}";
            default:
                throw new InvalidOperationException($"jsonb param cannot carry {node.GetType().Name}");
        }
    }

    private static string JsonbEscapeString(string s)
    {
        // JSON.stringify string semantics: quotes/backslash/control chars
        // escaped, everything else verbatim (ensure_ascii=false equivalence).
        var sb = new StringBuilder(s.Length + 2);
        sb.Append('"');
        foreach (var ch in s)
        {
            switch (ch)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                    else sb.Append(ch);
                    break;
            }
        }
        sb.Append('"');
        return sb.ToString();
    }

    // ─── wire plane: entity value → ext-json wire form ───────────────────

    /// <summary>
    /// The JSON-roundtrip degradation, replicated type by type from the
    /// contract — decimal self-describes, bytea degrades to an index-keyed
    /// object, vector erases to a plain array.
    /// </summary>
    public static object? ToWire(object? value)
    {
        switch (value)
        {
            case null: return null;
            case BigDecimal bd: return bd.ToWire();
            case Vector v: return v.Values.Select(x => (object?)x).ToList();
            case byte[] bytes:
                var obj = new ExtJsonObject();
                for (var i = 0; i < bytes.Length; i++) obj[i.ToString(CultureInfo.InvariantCulture)] = (double)bytes[i];
                return obj;
            case DateTimeOffset dto:
                return dto.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
            case List<object?> list: return list.Select(ToWire).ToList();
            case ExtJsonObject xo:
                var outObj = new ExtJsonObject();
                foreach (var key in xo.Keys) outObj[key] = ToWire(xo.GetOrNull(key));
                return outObj;
            default: return value;
        }
    }
}
