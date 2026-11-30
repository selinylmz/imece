namespace Imece.Application.Common;

public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} bulunamadı ({key}).");

/// <summary>Kimlik doğrulanamadı (hatalı şifre, geçersiz oturum). HTTP 401.</summary>
public sealed class UnauthorizedException(string message) : Exception(message);

/// <summary>Kimlik doğru ama bu işleme yetkisi yok. HTTP 403.</summary>
public sealed class ForbiddenException(string message = "Bu işlem için yetkiniz yok.") : Exception(message);

public sealed class ConflictException(string message) : Exception(message);

/// <summary>Hesap geçici olarak kilitli. HTTP 423.</summary>
public sealed class AccountLockedException(string message) : Exception(message);

/// <summary>Kullanıcı başına sınır aşıldı (örn. çok sık SMS kodu istemek). HTTP 429.</summary>
public sealed class TooManyRequestsException(string message) : Exception(message);
