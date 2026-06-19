using FuelFlow.API.Features.Auth.VerifyChallenge;
using FuelFlow.Features.Auth.SharedModels;
using FuelFlow.Infrastructure.Caching;
using FuelFlow.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace FuelFlow.Features.Auth.VerifyChallenge;

public sealed class VerifyChallengeCommandHandler
{
    private readonly ApplicationDbContext _context;
    private readonly ICacheService _cacheService;
    private readonly ILogger<VerifyChallengeCommandHandler> _logger;

    public VerifyChallengeCommandHandler(
        ApplicationDbContext context,
        ICacheService cacheService,
        ILogger<VerifyChallengeCommandHandler> logger)
    {
        _context = context;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<VerifyChallengeResponse> HandleAsync(
        VerifyChallengeCommand command,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Verifying challenge for device {DeviceId}",
            command.DeviceId);

        // 1. Check if challenge exists in cache
        var cacheKey = $"challenge:{command.DeviceId}";
        var storedChallenge = await _cacheService.GetAsync(cacheKey, cancellationToken);

        if (string.IsNullOrEmpty(storedChallenge))
        {
            _logger.LogWarning(
                "Challenge not found or expired for device {DeviceId}",
                command.DeviceId);

            return new VerifyChallengeResponse
            {
                IsValid = false,
                Error = "Challenge not found or expired"
            };
        }

        // 2. Verify challenge matches
        if (storedChallenge != command.Challenge)
        {
            _logger.LogWarning(
                "Challenge mismatch for device {DeviceId}",
                command.DeviceId);

            return new VerifyChallengeResponse
            {
                IsValid = false,
                Error = "Invalid challenge"
            };
        }

        // 3. Get device and public key
        var device = await _context.Devices
            .FirstOrDefaultAsync(
                d => d.DeviceId == command.DeviceId && d.Status == DeviceStatus.Active,
                cancellationToken);

        if (device == null)
        {
            _logger.LogWarning(
                "Device {DeviceId} not found or not active",
                command.DeviceId);

            return new VerifyChallengeResponse
            {
                IsValid = false,
                Error = "Device not found or revoked"
            };
        }

        // 4. Verify signature using public key
        bool isSignatureValid = VerifySignature(
            command.Challenge,
            command.Signature,
            device.PublicKey);

        if (!isSignatureValid)
        {
            _logger.LogWarning(
                "Invalid signature for device {DeviceId}",
                command.DeviceId);

            return new VerifyChallengeResponse
            {
                IsValid = false,
                Error = "Invalid signature"
            };
        }

        // 5. Challenge verified - remove from cache
        await _cacheService.RemoveAsync(cacheKey, cancellationToken);

        // 6. Update device last seen
        device.LastSeenAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Challenge verified successfully for device {DeviceId}, user {UserId}",
            command.DeviceId,
            device.UserId);

        return new VerifyChallengeResponse
        {
            IsValid = true,
            UserId = device.UserId
        };
    }

    private bool VerifySignature(string challenge, string signatureBase64, string publicKeyPem)
    {
        try
        {
            var challengeBytes = Encoding.UTF8.GetBytes(challenge);
            var signatureBytes = Convert.FromBase64String(signatureBase64);

            // Import RSA public key from PEM format
            using var rsa = RSA.Create();
            rsa.ImportFromPem(publicKeyPem);

            // Verify signature using SHA256
            return rsa.VerifyData(
                challengeBytes,
                signatureBytes,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error verifying signature: {Message}",
                ex.Message);
            return false;
        }
    }
}
