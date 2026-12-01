package com.imece.contract.web;

import com.imece.contract.domain.ContractException;
import com.imece.contract.service.ContractService.NotFoundException;
import org.springframework.http.HttpStatus;
import org.springframework.http.ProblemDetail;
import org.springframework.security.access.AccessDeniedException;
import org.springframework.web.bind.MethodArgumentNotValidException;
import org.springframework.web.bind.annotation.ExceptionHandler;
import org.springframework.web.bind.annotation.RestControllerAdvice;

/** .NET API ile aynı RFC 7807 ProblemDetails biçimi: ön yüz iki servisin hatasını aynı şekilde gösterir. */
@RestControllerAdvice
public class GlobalExceptionHandler {

    @ExceptionHandler(ContractException.class)
    ProblemDetail business(ContractException ex) {
        return problem(HttpStatus.UNPROCESSABLE_ENTITY, ex.getMessage(), ex.getCode());
    }

    @ExceptionHandler(NotFoundException.class)
    ProblemDetail notFound(NotFoundException ex) {
        return problem(HttpStatus.NOT_FOUND, ex.getMessage(), ex.getCode());
    }

    @ExceptionHandler(AccessDeniedException.class)
    ProblemDetail forbidden(AccessDeniedException ex) {
        return problem(HttpStatus.FORBIDDEN, ex.getMessage(), "contract.not_party");
    }

    @ExceptionHandler(MethodArgumentNotValidException.class)
    ProblemDetail validation(MethodArgumentNotValidException ex) {
        var message = ex.getBindingResult().getFieldErrors().stream()
                .map(e -> e.getDefaultMessage())
                .findFirst().orElse("Doğrulama hatası");
        return problem(HttpStatus.BAD_REQUEST, message, "validation.code_format");
    }

    private static ProblemDetail problem(HttpStatus status, String title, String code) {
        var p = ProblemDetail.forStatus(status);
        p.setTitle(title);
        p.setProperty("code", code);
        return p;
    }
}
