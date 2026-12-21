// CryptoHasherMirror — hand-written native shell (class B, CS-W03 batch-12).
// The engine-binding hash seam of the reference: `new Bun.CryptoHasher(algo)`
// is a Bun-native primitive with no .NET mirror shape. The converted code
// uses exactly one fluent surface — constructor(algorithm) → Update(text)
// chainable → Digest("hex") finalizing — mirrored here over
// System.Security.Cryptography incremental hashing. Bounded by the reference
// usage: sha256 is the only algorithm, hex the only encoding, utf8 the only
// text encoding — anything else throws loudly, never approximates.

using System;
using System.Security.Cryptography;
using System.Text;

namespace PrimeBrick.Dal.Pg.Native;

/// <summary>
/// Fluent-chain mirror of the Bun.CryptoHasher engine primitive over
/// System.Security.Cryptography — conversion seam, never business logic.
/// </summary>
public sealed class CryptoHasherMirror : IDisposable
{
    private readonly IncrementalHash _inner;
    private bool _digested;

    /// <summary>Create the incremental hasher for the algorithm — sha256 only in the bounded table.</summary>
    public CryptoHasherMirror(string algorithm)
    {
        if (algorithm != "sha256") throw new NotSupportedException($"CryptoHasherMirror: algorithm '{algorithm}' outside the bounded table (sha256 only)");
        _inner = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    }

    /// <summary>Append utf8 text to the hash input — chainable, exactly like the reference fluent surface.</summary>
    public CryptoHasherMirror Update(string data)
    {
        if (_digested) throw new InvalidOperationException("CryptoHasherMirror: Update after Digest — the reference primitive finalizes on digest");
        _inner.AppendData(Encoding.UTF8.GetBytes(data));
        return this;
    }

    /// <summary>Finalize and render — hex lowercase, the exact reference rendering.</summary>
    public string Digest(string encoding)
    {
        if (encoding != "hex") throw new NotSupportedException($"CryptoHasherMirror: encoding '{encoding}' outside the bounded table (hex only)");
        if (_digested) throw new InvalidOperationException("CryptoHasherMirror: double Digest — the reference primitive finalizes once");
        _digested = true;
        return Convert.ToHexString(_inner.GetHashAndReset()).ToLowerInvariant();
    }

    /// <summary>Release the incremental hasher native state.</summary>
    public void Dispose() => _inner.Dispose();
}
