namespace Imece.Domain.Users;

/// <summary>
/// T.C. kimlik numarasının algoritmik doğrulaması. Gerçek kişi doğrulaması (NVİ KPS)
/// altyapı katmanında ayrı bir servis ile yapılır.
/// </summary>
public static class TurkishNationalId
{
    public static bool IsValid(string? value)
    {
        if (value is null || value.Length != 11 || !value.All(char.IsDigit) || value[0] == '0')
            return false;

        var d = value.Select(c => c - '0').ToArray();
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];

        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        if (d[9] != tenth) return false;

        var eleventh = d.Take(10).Sum() % 10;
        return d[10] == eleventh;
    }
}
