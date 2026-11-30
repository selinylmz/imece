-- Sözleşme servisi kendi şemasına sahiptir (database-per-service, aynı PostgreSQL sunucusunda).

CREATE TABLE contracts (
    id               UUID PRIMARY KEY,
    assignment_id    UUID         NOT NULL UNIQUE,
    firm_user_id     UUID         NOT NULL,
    worker_user_id   UUID         NOT NULL,
    template_version VARCHAR(30)  NOT NULL,
    content          TEXT         NOT NULL,
    content_hash     VARCHAR(64)     NOT NULL,
    status           VARCHAR(30)  NOT NULL,
    created_at       TIMESTAMPTZ  NOT NULL,
    firm_signed_at   TIMESTAMPTZ,
    worker_signed_at TIMESTAMPTZ,
    completed_at     TIMESTAMPTZ,
    version          BIGINT       NOT NULL DEFAULT 0
);

CREATE INDEX ix_contracts_firm ON contracts (firm_user_id);
CREATE INDEX ix_contracts_worker ON contracts (worker_user_id);

CREATE TABLE otp_challenges (
    id           UUID PRIMARY KEY,
    contract_id  UUID         NOT NULL REFERENCES contracts (id),
    user_id      UUID         NOT NULL,
    code_hash    VARCHAR(64)     NOT NULL,
    expires_at   TIMESTAMPTZ  NOT NULL,
    attempts     INT          NOT NULL DEFAULT 0,
    consumed_at  TIMESTAMPTZ,
    created_at   TIMESTAMPTZ  NOT NULL
);

CREATE INDEX ix_otp_contract_user ON otp_challenges (contract_id, user_id, created_at DESC);

-- İmza kanıt kaydı: yalnızca eklenebilir (append-only). Güncelleme ve silme veritabanı seviyesinde engellenir.
CREATE TABLE signature_evidence (
    id               UUID PRIMARY KEY,
    contract_id      UUID         NOT NULL REFERENCES contracts (id),
    user_id          UUID         NOT NULL,
    party            VARCHAR(10)  NOT NULL,
    signed_at        TIMESTAMPTZ  NOT NULL,
    ip_address       VARCHAR(64),
    user_agent       VARCHAR(500),
    content_hash     VARCHAR(64)     NOT NULL,
    template_version VARCHAR(30)  NOT NULL,
    otp_challenge_id UUID         NOT NULL REFERENCES otp_challenges (id),
    UNIQUE (contract_id, party)
);

CREATE FUNCTION prevent_evidence_mutation() RETURNS trigger AS $$
BEGIN
    RAISE EXCEPTION 'signature_evidence kayıtları değiştirilemez veya silinemez';
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_signature_evidence_immutable
    BEFORE UPDATE OR DELETE ON signature_evidence
    FOR EACH ROW EXECUTE FUNCTION prevent_evidence_mutation();
