// FieldSealMirror — hand-written native shell (class B, CS-W03 round-15 wave-G).
// The engine-binding crypto seam of the reference crypto/field-seal.ts:
// `node:crypto` synchronous AES-256-GCM has no convertible mirror shape — the
// operations bind System.Security.Cryptography.AesGcm here, thin, zero logic
// beyond the reference crypto semantics. The envelope grammar is NEVER
// redefined here: it lives in the converted PrimeBrick.Core FieldCiphertext
// module as pure data, exactly like in the reference.
//
// Behavioral contract (measured against the reference, byte-exact):
// - random 12-byte iv per seal — same plaintext+key never repeats ciphertext;
// - the subject is embedded in the envelope AND bound into the GCM AAD —
//   a transplanted or tampered subject self-defeats authentication;
// - authentication failure is NEVER a wrong plaintext: it throws
//   FieldIntegrityViolationError, always;
// - payload is base64url WITHOUT padding of iv‖ciphertext‖tag, matching the
//   node base64url encoding byte-exactly (the grammar tolerates padding on
//   parse for foreign producers, producers here never emit it).

using System;
using System.Security.Cryptography;
using System.Text;

namespace PrimeBrick.Dal.Pg.Native;

/// <summary>
/// The ciphertext failed GCM authentication — tampered, foreign, opened with
/// the wrong key, or transplanted under a different subject. NEVER a wrong
/// plaintext: rejection is the contract. Mirror of the reference error class.
/// </summary>
public sealed class FieldIntegrityViolationError : Exception
{
    /// <summary>Creates the error with its contractual message.</summary>
    public FieldIntegrityViolationError(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>
/// Static mirror of the reference sealFieldValue/openFieldValue operations —
/// conversion seam over BCL AesGcm, never business logic.
/// </summary>
public static class FieldSealMirror
{
    private const int IvBytes = 12;
    private const int TagBytes = 16;
    private const int DekBytes = 32;

    private static void CheckDek(byte[] dek)
    {
        if (dek.Length != DekBytes) throw new global::PrimeBrick.Core.FieldCiphertextFormatError("DEK must be 32 bytes");
    }

    /// <summary>base64url without padding — the node base64url encoding byte-exactly.</summary>
    private static string Base64UrlEncode(byte[] data)
    {
        return Convert.ToBase64String(data).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    /// <summary>base64url decode tolerating absent padding — the parse-side grammar contract.</summary>
    private static byte[] Base64UrlDecode(string text)
    {
        string b64 = text.Replace('-', '+').Replace('_', '/');
        switch (b64.Length % 4)
        {
            case 2: b64 += "=="; break;
            case 3: b64 += "="; break;
        }
        return Convert.FromBase64String(b64);
    }

    /// <summary>
    /// Seal a plaintext field value under the subject's DEK. Random 12-byte iv
    /// per seal. Mirror of the reference sealFieldValue — synchronous single
    /// path, never a promise, exactly like the reference sync binding.
    /// </summary>
    public static string SealFieldValue(byte[] dek, string subject, string plaintext)
    {
        CheckDek(dek);
        if (string.IsNullOrEmpty(subject) || subject.Contains(':'))
        {
            throw new global::PrimeBrick.Core.FieldCiphertextFormatError("subject must be non-empty and never contain ':'");
        }
        byte[] iv = RandomNumberGenerator.GetBytes(IvBytes);
        byte[] plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        byte[] ciphertext = new byte[plaintextBytes.Length];
        byte[] tag = new byte[TagBytes];
        byte[] aad = Encoding.UTF8.GetBytes(subject);
        using (var aes = new AesGcm(dek, TagBytes))
        {
            aes.Encrypt(iv, plaintextBytes, ciphertext, tag, aad);
        }
        byte[] payload = new byte[IvBytes + ciphertext.Length + TagBytes];
        Buffer.BlockCopy(iv, 0, payload, 0, IvBytes);
        Buffer.BlockCopy(ciphertext, 0, payload, IvBytes, ciphertext.Length);
        Buffer.BlockCopy(tag, 0, payload, IvBytes + ciphertext.Length, TagBytes);
        return global::PrimeBrick.Core.FieldCiphertext.Build(subject, Base64UrlEncode(payload));
    }

    /// <summary>
    /// Open a sealed field value. The envelope's own subject segment is bound
    /// into the GCM AAD — a transplanted or tampered subject self-defeats.
    /// Authentication failure ALWAYS throws FieldIntegrityViolationError.
    /// </summary>
    public static string OpenFieldValue(byte[] dek, string value)
    {
        CheckDek(dek);
        var parsed = global::PrimeBrick.Core.FieldCiphertext.Parse(value);
        byte[] raw = Base64UrlDecode(parsed.payload);
        if (raw.Length < IvBytes + TagBytes)
        {
            throw new global::PrimeBrick.Core.FieldCiphertextFormatError("payload too short to be authentic");
        }
        byte[] iv = new byte[IvBytes];
        byte[] tag = new byte[TagBytes];
        byte[] ciphertext = new byte[raw.Length - IvBytes - TagBytes];
        Buffer.BlockCopy(raw, 0, iv, 0, IvBytes);
        Buffer.BlockCopy(raw, IvBytes, ciphertext, 0, ciphertext.Length);
        Buffer.BlockCopy(raw, raw.Length - TagBytes, tag, 0, TagBytes);
        byte[] plaintext = new byte[ciphertext.Length];
        byte[] aad = Encoding.UTF8.GetBytes(parsed.subject);
        try
        {
            using (var aes = new AesGcm(dek, TagBytes))
            {
                aes.Decrypt(iv, ciphertext, tag, plaintext, aad);
            }
        }
        catch (CryptographicException err)
        {
            throw new FieldIntegrityViolationError("field ciphertext integrity violation", err);
        }
        return Encoding.UTF8.GetString(plaintext);
    }
}
