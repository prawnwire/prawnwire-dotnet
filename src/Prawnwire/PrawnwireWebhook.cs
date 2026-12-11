using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Prawnwire;

/// <summary>Verifying the signature of a webhook Prawnwire sends to your endpoint.</summary>
public static class PrawnwireWebhook
{
    /// <summary>The header that carries the signature.</summary>
    public const string SignatureHeader = "Prawnwire-Signature";

    /// <summary>
    /// Checks the <c>Prawnwire-Signature</c> header of a delivery. True only for a genuine, fresh one; bad input gives
    /// false and nothing is thrown.
    /// </summary>
    /// <param name="payload">The request body exactly as received, before any JSON parsing.</param>
    /// <param name="signatureHeader">The header value: <c>t=&lt;unix seconds&gt;,v1=&lt;hex&gt;</c>.</param>
    /// <param name="secret">The endpoint's secret, <c>whsec_...</c>.</param>
    /// <param name="toleranceSeconds">How far the signed time may be from now, either way, inclusive.</param>
    /// <param name="now">The current Unix time in seconds; the clock when null. For tests.</param>
    public static bool VerifySignature(
        string? payload, string? signatureHeader, string? secret, int toleranceSeconds = 300, long? now = null) =>
        payload is not null &&
        VerifySignature(Encoding.UTF8.GetBytes(payload), signatureHeader, secret, toleranceSeconds, now);

    /// <inheritdoc cref="VerifySignature(string, string, string, int, long?)" />
    public static bool VerifySignature(
        ReadOnlySpan<byte> payload, string? signatureHeader, string? secret, int toleranceSeconds = 300, long? now = null)
    {
        if (signatureHeader is null || string.IsNullOrEmpty(secret))
        {
            return false;
        }

        string? timestamp = null;
        string? signature = null;
        foreach (var part in signatureHeader.Split(','))
        {
            var pair = part.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair is ["t", var t])
            {
                timestamp ??= t;
            }
            else if (pair is ["v1", var v1])
            {
                signature ??= v1;
            }
        }

        if (signature is null || signature.Length % 2 != 0 || !signature.All(char.IsAsciiHexDigit) ||
            !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var signedAt) ||
            Math.Abs((now ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds()) - signedAt) > toleranceSeconds)
        {
            return false;
        }

        byte[] signed = [.. Encoding.UTF8.GetBytes(timestamp + "."), .. payload];
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed);
        return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature));
    }
}
