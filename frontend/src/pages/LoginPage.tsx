import { useState, type FormEvent } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom';
import { authApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { formatPhone, PasswordInput, PhoneInput } from '../components/auth/AuthInputs';
import { ErrorBox, Field } from '../components/ui';

const demoAccounts = [
  { label: 'Firma', phone: '5000000001', password: 'Firma123!' },
  { label: 'İşçi (Ayşe)', phone: '5000000002', password: 'Isci1234!' },
  { label: 'İşçi (Fatma)', phone: '5000000004', password: 'Isci1234!' },
  { label: 'Yönetici', phone: '5000000000', password: 'Admin123!' },
];

export default function LoginPage() {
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
      <h1>Giriş yap</h1>
      {state?.expired && <div className="hint">Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.</div>}
      {state?.passwordReset && <div className="hint">Şifreniz güncellendi. Yeni şifrenizle giriş yapabilirsiniz.</div>}

      <form className="card form" onSubmit={submit}>
        <Field label="Cep telefonu">
          <PhoneInput value={phone} onChange={setPhone} autoFocus />
        </Field>
        <Field label="Şifre">
          <PasswordInput value={password} onChange={setPassword} autoComplete="current-password" />
        </Field>
        <div className="row between">
          <span />
          <Link to="/sifremi-unuttum" className="small">
            Şifremi unuttum
          </Link>
        </div>
        <ErrorBox error={error} />
        <button disabled={busy}>{busy ? 'Giriş yapılıyor…' : 'Giriş yap'}</button>
        <p className="muted">
          Evde iş imkanı mı arıyorsun? <Link to="/kayit">Kayıt ol</Link>
        </p>
      </form>

      <div className="card demo">
        <strong>Demo hesapları</strong>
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
              {d.label}
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}
