namespace Imece.Domain.Users;

/// <summary>
/// Türkiye cep telefonu numarası. Kullanıcı numarayı nasıl yazarsa yazsın
/// ("0532 123 45 67", "+90 532 123 4567", "5321234567") tek bir biçime (5XXXXXXXXX) çevrilir.
/// Böylece aynı numara iki farklı yazımla iki kez kayıt olamaz.
/// </summary>
public static class PhoneNumber
{
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        var digits = new string(input.Where(char.IsDigit).ToArray());
        if (digits.Length == 12 && digits.StartsWith("90")) digits = digits[2..];
        else if (digits.Length == 11 && digits.StartsWith('0')) digits = digits[1..];

        return digits.Length == 10 && digits[0] == '5' ? digits : null;
    }

    /// <summary>Loglarda ve ekranda numaranın tamamı gösterilmez: "532 *** ** 67".</summary>
    public static string Mask(string normalized) =>
        normalized.Length == 10 ? $"{normalized[..3]} *** ** {normalized[^2..]}" : "***";
}
