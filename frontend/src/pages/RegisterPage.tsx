import { useState, type ChangeEvent, type FormEvent } from 'react';
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router-dom';
import { authApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { isStrongPassword, PasswordChecklist, PasswordInput } from '../components/auth/AuthInputs';
import PhoneVerificationStep, { type VerifiedPhone } from '../components/auth/PhoneVerificationStep';
import { ErrorBox, Field } from '../components/ui';
import { usePlatform } from '../platform';

type Kind = 'worker' | 'firm';

/**
 * Üç adımlı kayıt:
 *   1) Hesap türü + telefon → SMS kodu
 *   2) Kodu doğrula (numara gerçekten bu kişinin)
 *   3) Bilgiler + şifre + KVKK / kullanım sözleşmesi onayı
 */
export default function RegisterPage() {
  const { user, signIn } = useAuth();
  const navigate = useNavigate();
  // Landing'deki "İş vermek istiyorum" butonu /kayit?tur=firma ile gelir.
  const [params] = useSearchParams();
  const [kind, setKind] = useState<Kind>(params.get('tur') === 'firma' ? 'firm' : 'worker');
  const [verified, setVerified] = useState<VerifiedPhone | null>(null);
  const { preLaunch } = usePlatform();

  if (user) return <Navigate to="/" replace />;
  // Ön kayıt döneminde üyelik kapalıdır; ziyaretçi doğru forma yönlendirilir.
  if (preLaunch) return <Navigate to={kind === 'firm' ? '/firma-talep' : '/on-kayit'} replace />;

  return (
    <div className="narrow">
      <h1>Kayıt ol</h1>
      <ol className="steps">
        <li className={!verified ? 'active' : 'done'}>Telefon doğrulama</li>
        <li className={verified ? 'active' : ''}>Hesap bilgileri</li>
      </ol>

      {!verified && (
        <>
          <div className="tabs">
            <button className={kind === 'worker' ? '' : 'secondary'} onClick={() => setKind('worker')}>
              Evden üretici
            </button>
            <button className={kind === 'firm' ? '' : 'secondary'} onClick={() => setKind('firm')}>
              Firma / atölye
            </button>
          </div>
          <p className="muted small">
            {kind === 'worker'
              ? 'Evde iş imkanı: parça başı iş alıp ödemenizi güvenle almak için.'
              : 'Ek kapasite bulmak ve işlerinizi doğrulanmış üreticilere dağıtmak için. Firma hesapları yönetici onayından sonra ilan açabilir.'}
          </p>
          <div className="card">
            <PhoneVerificationStep purpose="Registration" onVerified={setVerified} />
          </div>
          <p className="muted">
            Zaten hesabın var mı? <Link to="/giris">Giriş yap</Link>
          </p>
        </>
      )}

      {verified && (
        <DetailsForm
          kind={kind}
          verified={verified}
          onRestart={() => setVerified(null)}
          onDone={(r) => {
            signIn(r);
            navigate('/', { replace: true });
          }}
        />
      )}
    </div>
  );
}

function DetailsForm({
  kind,
  verified,
  onRestart,
  onDone,
}: {
  kind: Kind;
  verified: VerifiedPhone;
  onRestart: () => void;
  onDone: (r: Awaited<ReturnType<typeof authApi.login>>) => void;
}) {
  const [form, setForm] = useState({
    fullName: '',
    city: '',
    nationalId: '',
    birthDate: '',
    iban: 'TR',
    companyName: '',
    taxNumber: '',
  });
  const [password, setPassword] = useState('');
  const [acceptTerms, setAcceptTerms] = useState(false);
  const [acceptKvkk, setAcceptKvkk] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  const set = (k: keyof typeof form) => (e: ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [k]: e.target.value }));

  const canSubmit = isStrongPassword(password) && acceptTerms && acceptKvkk && !busy;

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    const common = {
      verificationId: verified.verificationId,
      phoneNumber: verified.phoneNumber,
      password,
      fullName: form.fullName,
      city: form.city,
      acceptTerms,
      acceptKvkk,
    };
    try {
      onDone(
        kind === 'worker'
          ? await authApi.registerWorker({
              ...common,
              nationalId: form.nationalId,
              birthDate: form.birthDate,
              iban: form.iban,
            })
          : await authApi.registerFirm({ ...common, companyName: form.companyName, taxNumber: form.taxNumber }),
      );
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="card form" onSubmit={submit}>
      <p className="hint">
        ✓ {verified.phoneNumber} doğrulandı.{' '}
        <button type="button" className="link" onClick={onRestart}>
          Değiştir
        </button>
      </p>

      <Field label={kind === 'worker' ? 'Ad soyad' : 'Yetkili kişi ad soyad'}>
        <input value={form.fullName} onChange={set('fullName')} autoComplete="name" required />
      </Field>

      {kind === 'worker' ? (
        <>
          <Field label="T.C. kimlik no" hint="Kimlik numaranız saklanmaz; yalnızca tek yönlü özeti tutulur.">
            <input value={form.nationalId} onChange={set('nationalId')} inputMode="numeric" maxLength={11} required />
          </Field>
          <Field label="Doğum tarihi" hint="18 yaşından küçükler kayıt olamaz.">
            <input type="date" value={form.birthDate} onChange={set('birthDate')} required />
          </Field>
          <Field label="IBAN" hint="Ödemeleriniz bu hesaba yapılır; şifrelenerek saklanır.">
            <input value={form.iban} onChange={set('iban')} autoComplete="off" required />
          </Field>
        </>
      ) : (
        <>
          <Field label="Firma unvanı">
            <input value={form.companyName} onChange={set('companyName')} autoComplete="organization" required />
          </Field>
          <Field label="Vergi numarası">
            <input value={form.taxNumber} onChange={set('taxNumber')} inputMode="numeric" maxLength={10} required />
          </Field>
        </>
      )}

      <Field label="Şehir">
        <input value={form.city} onChange={set('city')} autoComplete="address-level2" />
      </Field>

      <Field label="Şifre">
        <PasswordInput value={password} onChange={setPassword} autoComplete="new-password" />
      </Field>
      <PasswordChecklist password={password} />

      <label className="check">
        <input type="checkbox" checked={acceptTerms} onChange={(e) => setAcceptTerms(e.target.checked)} />
        <span>
          <Link to="/kullanim-sozlesmesi" target="_blank">
            Platform kullanım sözleşmesini
          </Link>{' '}
          okudum ve kabul ediyorum.
        </span>
      </label>
      <label className="check">
        <input type="checkbox" checked={acceptKvkk} onChange={(e) => setAcceptKvkk(e.target.checked)} />
        <span>
          <Link to="/kvkk" target="_blank">
            KVKK aydınlatma metnini
          </Link>{' '}
          okudum; kişisel verilerimin bu metinde açıklanan amaçlarla işlenmesini kabul ediyorum.
        </span>
      </label>

      <ErrorBox error={error} />
      <button disabled={!canSubmit}>{busy ? 'Hesap oluşturuluyor…' : 'Hesabı oluştur'}</button>
    </form>
  );
}
