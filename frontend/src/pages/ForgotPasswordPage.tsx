import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { authApi } from '../api/endpoints';
import { isStrongPassword, PasswordChecklist, PasswordInput } from '../components/auth/AuthInputs';
import PhoneVerificationStep, { type VerifiedPhone } from '../components/auth/PhoneVerificationStep';
import { ErrorBox, Field } from '../components/ui';

/** Şifremi unuttum: telefonu SMS ile doğrula → yeni şifre belirle. Tüm açık oturumlar kapatılır. */
export default function ForgotPasswordPage() {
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
      <h1>Şifremi unuttum</h1>
      <div className="card">
        {!verified ? (
          <PhoneVerificationStep purpose="PasswordReset" onVerified={setVerified} />
        ) : (
          <form className="form" onSubmit={submit}>
            <p className="hint">✓ {verified.phoneNumber} doğrulandı. Yeni şifrenizi belirleyin.</p>
            <Field label="Yeni şifre">
              <PasswordInput value={password} onChange={setPassword} autoComplete="new-password" />
            </Field>
            <PasswordChecklist password={password} />
            <p className="muted small">Şifreniz değişince diğer cihazlardaki oturumlarınız da kapatılır.</p>
            <ErrorBox error={error} />
            <button disabled={busy || !isStrongPassword(password)}>{busy ? 'Kaydediliyor…' : 'Şifreyi güncelle'}</button>
          </form>
        )}
      </div>
      <p className="muted">
        <Link to="/giris">Girişe dön</Link>
      </p>
    </div>
  );
}
