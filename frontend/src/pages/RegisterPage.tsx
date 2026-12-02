import { useState, type ChangeEvent, type FormEvent } from 'react';
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router-dom';
import { Trans, useTranslation } from 'react-i18next';
import { authApi } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { isStrongPassword, PasswordChecklist, PasswordInput } from '../components/auth/AuthInputs';
import PhoneVerificationStep, { type VerifiedPhone } from '../components/auth/PhoneVerificationStep';
import { ErrorBox, Field } from '../components/ui';
import { usePlatform } from '../platform';
import { useSeo } from '../seo';

type Kind = 'worker' | 'firm';

/**
 * Üç adımlı kayıt:
 *   1) Hesap türü + telefon → SMS kodu
 *   2) Kodu doğrula (numara gerçekten bu kişinin)
 *   3) Bilgiler + şifre + KVKK / kullanım sözleşmesi onayı
 */
export default function RegisterPage() {
  const { t } = useTranslation();
  useSeo({ page: 'register', noindex: true });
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
      <h1>{t('auth.register.title')}</h1>
      <ol className="steps">
        <li className={!verified ? 'active' : 'done'}>{t('auth.register.step_phone')}</li>
        <li className={verified ? 'active' : ''}>{t('auth.register.step_details')}</li>
      </ol>

      {!verified && (
        <>
          <div className="tabs">
            <button className={kind === 'worker' ? '' : 'secondary'} onClick={() => setKind('worker')}>
              {t('auth.register.kind_worker')}
            </button>
            <button className={kind === 'firm' ? '' : 'secondary'} onClick={() => setKind('firm')}>
              {t('auth.register.kind_firm')}
            </button>
          </div>
          <p className="muted small">
            {kind === 'worker' ? t('auth.register.kind_worker_hint') : t('auth.register.kind_firm_hint')}
          </p>
          <div className="card">
            <PhoneVerificationStep purpose="Registration" onVerified={setVerified} />
          </div>
          <p className="muted">
            <Trans i18nKey="auth.register.have_account" components={{ lnk: <Link to="/giris" /> }} />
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
  const { t } = useTranslation();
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
        {t('auth.verify.verified', { phone: verified.phoneNumber })}{' '}
        <button type="button" className="link" onClick={onRestart}>
          {t('common.change')}
        </button>
      </p>

      <Field label={kind === 'worker' ? t('auth.register.full_name') : t('auth.register.contact_name')}>
        <input value={form.fullName} onChange={set('fullName')} autoComplete="name" required />
      </Field>

      {kind === 'worker' ? (
        <>
          <Field label={t('auth.register.national_id')} hint={t('auth.register.national_id_hint')}>
            <input value={form.nationalId} onChange={set('nationalId')} inputMode="numeric" maxLength={11} required />
          </Field>
          <Field label={t('auth.register.birth_date')} hint={t('auth.register.birth_date_hint')}>
            <input type="date" value={form.birthDate} onChange={set('birthDate')} required />
          </Field>
          <Field label={t('auth.register.iban')} hint={t('auth.register.iban_hint')}>
            <input value={form.iban} onChange={set('iban')} autoComplete="off" required />
          </Field>
        </>
      ) : (
        <>
          <Field label={t('auth.register.company_name')}>
            <input value={form.companyName} onChange={set('companyName')} autoComplete="organization" required />
          </Field>
          <Field label={t('auth.register.tax_number')}>
            <input value={form.taxNumber} onChange={set('taxNumber')} inputMode="numeric" maxLength={10} required />
          </Field>
        </>
      )}

      <Field label={t('auth.register.city')}>
        <input value={form.city} onChange={set('city')} autoComplete="address-level2" />
      </Field>

      <Field label={t('auth.password')}>
        <PasswordInput value={password} onChange={setPassword} autoComplete="new-password" />
      </Field>
      <PasswordChecklist password={password} />

      <label className="check">
        <input type="checkbox" checked={acceptTerms} onChange={(e) => setAcceptTerms(e.target.checked)} />
        <span>
          <Trans i18nKey="auth.register.accept_terms" components={{ lnk: <Link to="/kullanim-sozlesmesi" target="_blank" /> }} />
        </span>
      </label>
      <label className="check">
        <input type="checkbox" checked={acceptKvkk} onChange={(e) => setAcceptKvkk(e.target.checked)} />
        <span>
          <Trans i18nKey="auth.register.accept_kvkk" components={{ lnk: <Link to="/kvkk" target="_blank" /> }} />
        </span>
      </label>

      <ErrorBox error={error} />
      <button disabled={!canSubmit}>{busy ? t('auth.register.submitting') : t('auth.register.submit')}</button>
    </form>
  );
}
