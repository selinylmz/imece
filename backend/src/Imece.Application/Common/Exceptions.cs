using Imece.Domain.Common;

namespace Imece.Application.Common;

/// <summary>
/// Uygulama hatalarının ortak tabanı. <see cref="Code"/> dilden bağımsız anahtardır; ön yüz kullanıcıya
/// gösterilecek metni bu koda göre seçili dilin dosyasından (tr.json, en.json) alır.
/// Mesaj, API'yi doğrudan kullananlar ve loglar içindir.
/// </summary>
public abstract class AppException(string message, string code, object? args) : Exception(message)
{
    public string Code { get; } = code;
    public IReadOnlyDictionary<string, object?> Args { get; } = ErrorArgs.From(args);
}

public sealed class NotFoundException(string resource, object key, string code = "not_found")
    : AppException($"{resource} bulunamadı ({key}).", code, null);

/// <summary>Kimlik doğrulanamadı (hatalı şifre, geçersiz oturum). HTTP 401.</summary>
public sealed class UnauthorizedException(string message, string code = "unauthorized", object? args = null)
    : AppException(message, code, args);

/// <summary>Kimlik doğru ama bu işleme yetkisi yok. HTTP 403.</summary>
public sealed class ForbiddenException(string message = "Bu işlem için yetkiniz yok.", string code = "forbidden", object? args = null)
    : AppException(message, code, args);

/// <summary>İstek geçersiz (örn. desteklenmeyen dosya türü, çok büyük dosya). HTTP 400.</summary>
public sealed class BadRequestException(string message, string code, object? args = null)
    : AppException(message, code, args);

public sealed class ConflictException(string message, string code = "conflict", object? args = null)
    : AppException(message, code, args);

/// <summary>Hesap geçici olarak kilitli. HTTP 423.</summary>
public sealed class AccountLockedException(string message, string code = "auth.locked", object? args = null)
    : AppException(message, code, args);

/// <summary>Kullanıcı başına sınır aşıldı (örn. çok sık SMS kodu istemek). HTTP 429.</summary>
public sealed class TooManyRequestsException(string message, string code = "too_many_requests", object? args = null)
    : AppException(message, code, args);
