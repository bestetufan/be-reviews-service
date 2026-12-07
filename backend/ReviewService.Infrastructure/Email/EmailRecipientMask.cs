namespace ReviewService.Infrastructure.Email;

/// <summary>
/// Shortens an address before it reaches a log. The local part keeps only its
/// first character, so an operator can still match a message to a domain
/// without writing the full address down.
/// </summary>
public static class EmailRecipientMask
{
    public static string Mask(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return "(unknown)";
        }

        var trimmed = address.Trim();
        var at = trimmed.IndexOf('@');

        if (at <= 0 || at == trimmed.Length - 1)
        {
            return "***";
        }

        return $"{trimmed[0]}***{trimmed[at..]}";
    }
}
