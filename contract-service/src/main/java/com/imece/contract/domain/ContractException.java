package com.imece.contract.domain;

/** İş kuralı ihlali. HTTP katmanında 422 olarak döner. */
public class ContractException extends RuntimeException {

    private final String code;

    public ContractException(String code, String message) {
        super(message);
        this.code = code;
    }

    public String getCode() {
        return code;
    }
}
