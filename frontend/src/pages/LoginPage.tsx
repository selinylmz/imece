import { useState, type FormEvent } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom';
import { Trans, useTranslation } from 'react-i18next';
import { authApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { formatPhone, PasswordInput, PhoneInput } from '../components/auth/AuthInputs';
import { ErrorBox, Field } from '../components/ui';
import { useSeo } from '../seo';

const demoAccounts = [
  { labelKey: 'auth.login.demo_firm', phone: '5000000001', password: 'Firma123!' },
  { labelKey: 'auth.login.demo_worker_1', phone: '5000000002', password: 'Isci1234!' },
  { labelKey: 'auth.login.demo_worker_2', phone: '5000000004', password: 'Isci1234!' },
  { labelKey: 'auth.login.demo_admin', phone: '5000000000', password: 'Admin123!' },
];

export default function LoginPage() {
  const { t } = useTranslation();
  useSeo({ page: 'login', noindex: true });
  const { user, signIn } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const state = location.state as { expired?: boolean; passwordReset?: boolean; from?: string } | null;

  const [phone, setPhone] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  if (user) return <Navigate to="/" replace />;

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      signIn(await authApi.login(phone, password));
      navigate(state?.from ?? '/', { replace: true });
    } catch (err) {
      setError(err);
      setPassword('');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="narrow">
      <h1>{t('auth.login.title')}</h1>
      {state?.expired && <div className="hint">{t('auth.login.expired')}</div>}
      {state?.passwordReset && <div className="hint">{t('auth.login.password_reset')}</div>}

      <form className="card form" onSubmit={submit}>
        <Field label={t('auth.phone')}>
          <PhoneInput value={phone} onChange={setPhone} autoFocus />
        </Field>
        <Field label={t('auth.password')}>
          <PasswordInput value={password} onChange={setPassword} autoComplete="current-password" />
        </Field>
        <div className="row between">
          <span />
          <Link to="/sifremi-unuttum" className="small">
            {t('auth.login.forgot')}
          </Link>
        </div>
        <ErrorBox error={error} />
        <button disabled={busy}>{busy ? t('auth.login.submitting') : t('auth.login.submit')}</button>
        <p className="muted">
          <Trans i18nKey="auth.login.no_account" components={{ lnk: <Link to="/kayit" /> }} />
        </p>
      </form>

      <div className="card demo">
        <strong>{t('auth.login.demo_title')}</strong>
        <div className="demo-buttons">
          {demoAccounts.map((d) => (
            <button
              key={d.phone}
              type="button"
              className="secondary small"
              onClick={() => {
                setPhone(formatPhone(d.phone));
                setPassword(d.password);
              }}
            >
              {t(d.labelKey)}
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}
