using System.ComponentModel.DataAnnotations;

namespace Brobot.Shared.Requests;

public record DevLoginRequest
{
    [Required]
    public ulong DiscordUserId { get; init; }
}