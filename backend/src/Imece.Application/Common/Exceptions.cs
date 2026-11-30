namespace Imece.Application.Common;

public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} bulunamadı ({key}).");

public sealed class ForbiddenException(string message = "Bu işlem için yetkiniz yok.") : Exception(message);

public sealed class ConflictException(string message) : Exception(message);
