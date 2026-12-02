import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { authApi } from '../api/endpoints';
import { isStrongPassword, PasswordChecklist, PasswordInput } from '../components/auth/AuthInputs';
import PhoneVerificationStep, { type VerifiedPhone } from '../components/auth/PhoneVerificationStep';
import { ErrorBox, Field } from '../components/ui';
import { useSeo } from '../seo';

/** Şifremi unuttum: telefonu SMS ile doğrula → yeni şifre belirle. Tüm açık oturumlar kapatılır. */
export default function ForgotPasswordPage() {
  const { t } = useTranslation();
  useSeo({ page: 'forgot', noindex: true });
  const navigate = useNavigate();
  const [verified, setVerified] = useState<VerifiedPhone | null>(null);
  const [password, setPassword] = useState('');
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!verified) return;
    setBusy(true);
    setError(null);
    try {
      await authApi.resetPassword(verified.verificationId, verified.phoneNumber, password);
      navigate('/giris', { replace: true, state: { passwordReset: true } });
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="narrow">
      <h1>{t('auth.forgot.title')}</h1>
      <div className="card">
        {!verified ? (
          <PhoneVerificationStep purpose="PasswordReset" onVerified={setVerified} />
        ) : (
          <form className="form" onSubmit={submit}>
            <p className="hint">{t('auth.forgot.verified', { phone: verified.phoneNumber })}</p>
            <Field label={t('auth.new_password')}>
              <PasswordInput value={password} onChange={setPassword} autoComplete="new-password" />
            </Field>
            <PasswordChecklist password={password} />
            <p className="muted small">{t('auth.forgot.sessions_note')}</p>
            <ErrorBox error={error} />
            <button disabled={busy || !isStrongPassword(password)}>
              {busy ? t('common.saving') : t('auth.forgot.submit')}
            </button>
          </form>
        )}
      </div>
      <p className="muted">
        <Link to="/giris">{t('auth.forgot.back')}</Link>
      </p>
    </div>
  );
}
