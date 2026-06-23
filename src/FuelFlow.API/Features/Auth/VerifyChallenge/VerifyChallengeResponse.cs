namespace FuelFlow.API.Features.Auth.VerifyChallenge
{
    public sealed class VerifyChallengeResponse
    {
        public bool IsValid { get; set; }
        public Guid? UserId { get; set; }
        public string? Error { get; set; }
    }
}
