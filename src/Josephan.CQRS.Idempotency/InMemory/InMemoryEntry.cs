namespace Josephan.CQRS.Idempotency.InMemory;

internal sealed record InMemoryEntry(
    ClaimStatus Status,        
    Guid ClaimToken,           
    string Fingerprint,        
    DateTimeOffset ExpiresAt,  
    byte[]? Response = null);  
