using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;

namespace Aiursoft.CorpHome.Services;

public sealed record ContactChallenge(string Salt, int Difficulty, string Token);

public interface IContactChallengeService
{
    ContactChallenge CreateChallenge();
    bool Validate(string? token, string? solution, string? honeypot);
}

public sealed class ContactChallengeService(
    IDataProtectionProvider dataProtectionProvider,
    IMemoryCache memoryCache,
    TimeProvider? timeProvider = null) : IContactChallengeService
{
    public const int DefaultDifficultyBits = 14;
    private static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(15);

    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("Aiursoft.CorpHome.ContactChallenge.v1");
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public ContactChallenge CreateChallenge()
    {
        var salt = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        var nonceId = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(12));
        var expiresAt = _timeProvider.GetUtcNow().Add(ChallengeLifetime).ToUnixTimeSeconds();
        var payload = string.Create(CultureInfo.InvariantCulture, $"{salt}|{DefaultDifficultyBits}|{expiresAt}|{nonceId}");
        var token = _protector.Protect(payload);
        return new ContactChallenge(salt, DefaultDifficultyBits, token);
    }

    public bool Validate(string? token, string? solution, string? honeypot)
    {
        if (!string.IsNullOrWhiteSpace(honeypot))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(solution) || solution.Length > 32)
        {
            return false;
        }

        string payload;
        try
        {
            payload = _protector.Unprotect(token);
        }
        catch (CryptographicException)
        {
            return false;
        }

        var parts = payload.Split('|');
        if (parts.Length != 4 ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var difficulty) ||
            !long.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var expiresAt))
        {
            return false;
        }

        var now = _timeProvider.GetUtcNow().ToUnixTimeSeconds();
        if (expiresAt < now || difficulty is < 1 or > 24)
        {
            return false;
        }

        var salt = parts[0];
        var nonceId = parts[3];
        if (!VerifySolution(salt, difficulty, solution))
        {
            return false;
        }

        var cacheKey = $"contact-challenge-used:{nonceId}";
        if (memoryCache.TryGetValue(cacheKey, out _))
        {
            return false;
        }

        var ttlSeconds = Math.Max(60, expiresAt - now + 60);
        memoryCache.Set(cacheKey, true, TimeSpan.FromSeconds(ttlSeconds));
        return true;
    }

    public static bool VerifySolution(string salt, int difficultyBits, string solution)
    {
        var input = Encoding.UTF8.GetBytes($"{salt}:{solution}");
        var hash = SHA256.HashData(input);
        return HasLeadingZeroBits(hash, difficultyBits);
    }

    public static bool HasLeadingZeroBits(ReadOnlySpan<byte> hash, int difficultyBits)
    {
        var fullBytes = difficultyBits / 8;
        var remainingBits = difficultyBits % 8;
        if (fullBytes > hash.Length)
        {
            return false;
        }

        for (var i = 0; i < fullBytes; i++)
        {
            if (hash[i] != 0)
            {
                return false;
            }
        }

        if (remainingBits > 0)
        {
            if (fullBytes >= hash.Length)
            {
                return false;
            }

            var mask = (byte)(0xFF << (8 - remainingBits));
            if ((hash[fullBytes] & mask) != 0)
            {
                return false;
            }
        }

        return true;
    }

    public static string Solve(string salt, int difficultyBits)
    {
        for (long i = 0; i < 10_000_000; i++)
        {
            var candidate = i.ToString(CultureInfo.InvariantCulture);
            if (VerifySolution(salt, difficultyBits, candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Failed to solve proof-of-work challenge within iteration limit.");
    }
}
