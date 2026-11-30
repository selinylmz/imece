import { useState, type ChangeEvent, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { authApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { ErrorBox, Field } from '../components/ui';

type Kind = 'worker' | 'firm';

export default function RegisterPage() {
  const { signIn } = useAuth();
  const navigate = useNavigate();
  const [kind, setKind] = useState<Kind>('worker');
  const [form, setForm] = useState({
    phoneNumber: '',
    password: '',
    fullName: '',
    city: '',
    nationalId: '',
    birthDate: '',
    iban: 'TR',
    companyName: '',
    taxNumber: '',
  });
  const [kvkk, setKvkk] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  const set = (k: keyof typeof form) => (e: ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [k]: e.target.value }));

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const response =
        kind === 'worker'
          ? await authApi.registerWorker({
              phoneNumber: form.phoneNumber,
              password: form.password,
              fullName: form.fullName,
              nationalId: form.nationalId,
              birthDate: form.birthDate,
              city: form.city,
              iban: form.iban.replace(/\s/g, '').toUpperCase(),
            })
          : await authApi.registerFirm({
              phoneNumber: form.phoneNumber,
              password: form.password,
              fullName: form.fullName,
              companyName: form.companyName,
              taxNumber: form.taxNumber,
              city: form.city,
            });
      signIn(response);
      navigate('/');
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="narrow">
      <h1>Kayıt ol</h1>
      <div className="tabs">
        <button className={kind === 'worker' ? '' : 'secondary'} onClick={() => setKind('worker')}>
          Evden üretici
        </button>
        <button className={kind === 'firm' ? '' : 'secondary'} onClick={() => setKind('firm')}>
          Firma / atölye
        </button>
      </div>

      <form className="card form" onSubmit={submit}>
        <Field label="Ad soyad">
          <input value={form.fullName} onChange={set('fullName')} required />
        </Field>
        <Field label="Telefon" hint="5XXXXXXXXX">
          <input value={form.phoneNumber} onChange={set('phoneNumber')} inputMode="numeric" required />
        </Field>
        <Field label="Şifre" hint="En az 8 karakter">
          <input type="password" value={form.password} onChange={set('password')} minLength={8} required />
        </Field>
        <Field label="Şehir">
          <input value={form.city} onChange={set('city')} />
        </Field>

        {kind === 'worker' ? (
          <>
            <Field label="T.C. kimlik no" hint="Kimlik numaranız saklanmaz, yalnızca tek yönlü özeti tutulur.">
              <input value={form.nationalId} onChange={set('nationalId')} inputMode="numeric" maxLength={11} required />
            </Field>
            <Field label="Doğum tarihi" hint="18 yaşından küçükler kayıt olamaz.">
              <input type="date" value={form.birthDate} onChange={set('birthDate')} required />
            </Field>
            <Field label="IBAN" hint="Ödemeler bu hesaba yapılır; şifreli saklanır.">
              <input value={form.iban} onChange={set('iban')} required />
            </Field>
          </>
        ) : (
          <>
            <Field label="Firma unvanı">
              <input value={form.companyName} onChange={set('companyName')} required />
            </Field>
            <Field label="Vergi numarası">
              <input value={form.taxNumber} onChange={set('taxNumber')} inputMode="numeric" maxLength={10} required />
            </Field>
          </>
        )}

        <label className="check">
          <input type="checkbox" checked={kvkk} onChange={(e) => setKvkk(e.target.checked)} />
          <span>KVKK aydınlatma metnini ve platform kullanım sözleşmesini okudum, kabul ediyorum.</span>
        </label>

        <ErrorBox error={error} />
        <button disabled={busy || !kvkk}>{busy ? 'Kaydediliyor…' : 'Kayıt ol'}</button>
      </form>
    </div>
  );
}
