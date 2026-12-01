import { useEffect, useState, type FormEvent } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { authApi } from '../../api/endpoints';
import type { SendCodeResponse, VerificationPurpose } from '../../api/types';
import { ErrorBox, Field } from '../ui';
import { isValidPhone, PhoneInput } from './AuthInputs';

export interface VerifiedPhone {
  verificationId: string;
  phoneNumber: string;
}

/**
 * Kayıt, şifre sıfırlama ve ön kayıtta ortak iki adım:
 *   1) numarayı al → SMS kodu gönder
 *   2) 6 haneli kodu al → doğrula
 * Başarılı olunca üst bileşene verificationId verir; sonraki istek (kayıt / yeni şifre) bunu kullanır.
 */
export default function PhoneVerificationStep({
  purpose,
  onVerified,
  initialPhone = '',
}: {
  purpose: VerificationPurpose;
  onVerified: (v: VerifiedPhone) => void;
  /** Numara önceki adımda alındıysa tekrar sorulmaz. */
  initialPhone?: string;
}) {
  const { t } = useTranslation();
  const [phone, setPhone] = useState(initialPhone);
  const [sent, setSent] = useState<SendCodeResponse | null>(null);
  const [code, setCode] = useState('');
  const [secondsLeft, setSecondsLeft] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);

  // "Tekrar gönder" için geri sayım
  useEffect(() => {
    if (secondsLeft <= 0) return;
    const timer = setTimeout(() => setSecondsLeft((s) => s - 1), 1000);
    return () => clearTimeout(timer);
  }, [secondsLeft]);

  async function sendCode() {
    setBusy(true);
    setError(null);
    try {
      const r = await authApi.sendCode(phone, purpose);
      setSent(r);
      setCode('');
      setSecondsLeft(r.resendAfterSeconds);
    } catch (e) {
      setError(e);
    } finally {
      setBusy(false);
    }
  }

  async function verify(e: FormEvent) {
    e.preventDefault();
    if (!sent) return;
    setBusy(true);
    setError(null);
    try {
      await authApi.verifyCode(sent.verificationId, code);
      onVerified({ verificationId: sent.verificationId, phoneNumber: phone });
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  if (!sent) {
    return (
      <form
        className="form"
        onSubmit={(e) => {
          e.preventDefault();
          sendCode();
        }}
      >
        <Field label={t('auth.phone')} hint={t('auth.verify.phone_hint')}>
          <PhoneInput value={phone} onChange={setPhone} autoFocus />
        </Field>
        <ErrorBox error={error} />
        <button disabled={busy || !isValidPhone(phone)}>{busy ? t('common.sending') : t('auth.verify.send_code')}</button>
      </form>
    );
  }

  return (
    <form className="form" onSubmit={verify}>
      <p>
        <Trans i18nKey="auth.verify.enter_code" values={{ phone: `0${sent.maskedPhone}` }} components={{ strong: <strong /> }} />{' '}
        <button type="button" className="link" onClick={() => setSent(null)}>
          {t('auth.verify.change_number')}
        </button>
      </p>
      {sent.devCode && (
        <p className="hint">
          {t('auth.verify.dev_code')} <code>{sent.devCode}</code>
        </p>
      )}
      <input
        className="otp"
        inputMode="numeric"
        autoComplete="one-time-code"
        maxLength={6}
        placeholder="______"
        value={code}
        autoFocus
        onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
      />
      <ErrorBox error={error} />
      <button disabled={busy || code.length !== 6}>{busy ? t('auth.verify.verifying') : t('auth.verify.verify')}</button>
      <p className="muted small">
        {t('auth.verify.no_code')}{' '}
        {secondsLeft > 0 ? (
          t('auth.verify.resend_in', { seconds: secondsLeft })
        ) : (
          <button type="button" className="link" onClick={sendCode} disabled={busy}>
            {t('auth.verify.resend')}
          </button>
        )}
      </p>
    </form>
  );
}
