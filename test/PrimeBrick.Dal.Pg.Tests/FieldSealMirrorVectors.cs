// FieldSealMirrorVectors — the golden fle-crypto conformance of the native
// shell: the vectors are frozen REAL TypeScript reference outputs
// (fabric-spec golden/fle-crypto/vectors.json, extract-fle-crypto.ts), so
// byte-exact decryption here is the strongest cross-language interop proof
// possible. Lane-internal verification — the fabric harness publication is
// the separate conformance step, ledgered in the wave plan.

using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using PrimeBrick.Dal.Pg.Native;
using Xunit;

namespace PrimeBrick.Dal.Pg.Tests;

public class FieldSealMirrorVectors
{
    private static string FindVectorsPath([System.Runtime.CompilerServices.CallerFilePath] string sourcePath = "")
    {
        // CS-W63 artifact-shadow: the assembly no longer lives inside the repo
        // tree — bin/obj are redirected into the linux-native volume, so anchoring
        // the ancestor scan on AppContext.BaseDirectory walks up inside the volume
        // and never finds the fabric-spec checkout. The compile-time embedded
        // source path always points inside the checkout, whatever artifact
        // geometry the build uses.
        var dir = new DirectoryInfo(Path.GetDirectoryName(sourcePath)!);
        for (var depth = 0; depth < 10 && dir is not null; depth++, dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "primebrick-v3-fabric-spec", "golden", "fle-crypto", "vectors.json");
            if (File.Exists(candidate)) return candidate;
            // one level deeper: the lane layout carries the repos one step
            // under the workspace-position root (machine and lane alike)
            foreach (var sub in new[] { Path.Combine("_lanes", "cs") })
            {
                var laneCandidate = Path.Combine(dir.FullName, sub, "primebrick-v3-fabric-spec", "golden", "fle-crypto", "vectors.json");
                if (File.Exists(laneCandidate)) return laneCandidate;
            }
        }
        throw new FileNotFoundException("golden/fle-crypto/vectors.json not found walking up from the test assembly — the fabric-spec checkout is the oracle source, never a copy");
    }

    private static JsonDocument LoadVectors()
    {
        return JsonDocument.Parse(File.ReadAllText(FindVectorsPath()));
    }

    private static byte[] HexToBytes(string hex)
    {
        return Convert.FromHexString(hex);
    }

    [Xunit.Fact]
    public void OpenFrozenVectorsDecryptByteExact()
    {
        using var doc = LoadVectors();
        var cases = doc.RootElement.GetProperty("open_frozen");
        foreach (var c in cases.EnumerateArray())
        {
            var key = HexToBytes(c.GetProperty("key_hex").GetString()!);
            var wire = c.GetProperty("wire").GetString()!;
            var expected = c.GetProperty("plaintext").GetString()!;
            var id = c.GetProperty("id").GetString()!;
            var opened = FieldSealMirror.OpenFieldValue(key, wire);
            Xunit.Assert.Equal(expected, opened);
            _ = id;
        }
        Xunit.Assert.Equal(6, cases.GetArrayLength());
    }

    [Xunit.Fact]
    public void SealInteropVectorsRoundtripAndGrammar()
    {
        using var doc = LoadVectors();
        var cases = doc.RootElement.GetProperty("seal_interop");
        foreach (var c in cases.EnumerateArray())
        {
            var key = HexToBytes(c.GetProperty("key_hex").GetString()!);
            var subject = c.GetProperty("subject").GetString()!;
            var plaintext = c.GetProperty("plaintext").GetString()!;
            var wire = FieldSealMirror.SealFieldValue(key, subject, plaintext);
            // the frozen grammar conformance — parseable, self-describing
            Xunit.Assert.True(global::PrimeBrick.Core.FieldCiphertext.IsFieldCiphertext(wire), $"sealed wire violates the frozen grammar: {wire}");
            var parsed = global::PrimeBrick.Core.FieldCiphertext.Parse(wire);
            Xunit.Assert.Equal(subject, parsed.subject);
            // random-iv freshness: two seals of the same input never repeat
            var wire2 = FieldSealMirror.SealFieldValue(key, subject, plaintext);
            Xunit.Assert.NotEqual(wire, wire2);
            // roundtrip opens to the exact plaintext
            Xunit.Assert.Equal(plaintext, FieldSealMirror.OpenFieldValue(key, wire));
        }
        Xunit.Assert.Equal(6, cases.GetArrayLength());
    }

    [Xunit.Fact]
    public void NegativeVectorsThrowTheContractedError()
    {
        using var doc = LoadVectors();
        var cases = doc.RootElement.GetProperty("neg");
        foreach (var c in cases.EnumerateArray())
        {
            var key = HexToBytes(c.GetProperty("key_hex").GetString()!);
            var op = c.GetProperty("op").GetString()!;
            var errorName = c.GetProperty("error").GetString()!;
            var id = c.GetProperty("id").GetString()!;
            Type expectedType = errorName switch
            {
                "FieldIntegrityViolationError" => typeof(FieldIntegrityViolationError),
                "FieldCiphertextFormatError" => typeof(global::PrimeBrick.Core.FieldCiphertextFormatError),
                var other => throw new InvalidOperationException($"unknown error contract {other} in {id}"),
            };
            Action act = op switch
            {
                "open" => () => FieldSealMirror.OpenFieldValue(key, c.GetProperty("wire").GetString()!),
                "seal" => () => FieldSealMirror.SealFieldValue(key, c.GetProperty("subject").GetString()!, c.GetProperty("plaintext").GetString() ?? ""),
                var other => throw new InvalidOperationException($"unknown op {other} in {id}"),
            };
            var thrown = Xunit.Assert.ThrowsAny<Exception>(act);
            Xunit.Assert.True(expectedType.IsInstanceOfType(thrown), $"{id}: expected {expectedType.Name}, got {thrown.GetType().Name}");
        }
        Xunit.Assert.Equal(9, cases.GetArrayLength());
    }
}
