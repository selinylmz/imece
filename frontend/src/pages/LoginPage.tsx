import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { authApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { ErrorBox, Field } from '../components/ui';

const demoAccounts = [
  { label: 'Firma', phone: '5000000001', password: 'Firma123!' },
  { label: 'İşçi (Ayşe)', phone: '5000000002', password: 'Isci1234!' },
  { label: 'İşçi (Fatma)', phone: '5000000004', password: 'Isci1234!' },
  { label: 'Yönetici', phone: '5000000000', password: 'Admin123!' },
];

export default function LoginPage() {
  const { signIn } = useAuth();
  const navigate = useNavigate();
  const [phone, setPhone] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      signIn(await authApi.login(phone, password));
      navigate('/');
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="narrow">
      <h1>Giriş yap</h1>
      <form className="card form" onSubmit={submit}>
        <Field label="Telefon" hint="5XXXXXXXXX">
          <input value={phone} onChange={(e) => setPhone(e.target.value)} inputMode="numeric" required />
        </Field>
        <Field label="Şifre">
          <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} required />
        </Field>
        <ErrorBox error={error} />
        <button disabled={busy}>{busy ? 'Giriş yapılıyor…' : 'Giriş yap'}</button>
        <p className="muted">
          Hesabın yok mu? <Link to="/kayit">Kayıt ol</Link>
        </p>
      </form>

      <div className="card demo">
        <strong>Demo hesapları</strong>
        <div className="demo-buttons">
          {demoAccounts.map((d) => (
            <button
              key={d.phone}
              className="secondary small"
              onClick={() => {
                setPhone(d.phone);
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
