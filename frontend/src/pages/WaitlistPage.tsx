import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Trans, useTranslation } from 'react-i18next';
import { growthApi, type JoinWaitlistResponse } from '../api/growth';
import { isValidPhone, PhoneInput } from '../components/auth/AuthInputs';
import PhoneVerificationStep from '../components/auth/PhoneVerificationStep';
import { ErrorBox, Field } from '../components/ui';
import { usePlatform } from '../platform';
import { getAttribution } from '../tracking';
import { useSeo } from '../seo';

// Değerler sunucuya giden saat sayısıdır; ekrandaki etiketler dil dosyasında (waitlist.hours_options.*).
const hourOptions = [5, 10, 20, 35];

/**
 * Üretici ön kaydı. Hesap açmaz; şifre, kimlik, IBAN sorulmaz.
 * Adımlar: bilgiler → (isteğe bağlı) SMS doğrulama → teşekkür + paylaş.
 */
export default function WaitlistPage() {
  const { t } = useTranslation();
  useSeo({ page: 'waitlist' });
  const { categories, smsEnabled } = usePlatform();
  const [params] = useSearchParams();
  const preselected = params.get('kategori');

  const [fullName, setFullName] = useState('');
  const [phone, setPhone] = useState('');
  const [city, setCity] = useState('');
  const [selected, setSelected] = useState<string[]>(preselected ? [preselected] : []);
  const [hours, setHours] = useState(10);
  const [kvkk, setKvkk] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [joined, setJoined] = useState<JoinWaitlistResponse | null>(null);
  const [step, setStep] = useState<'form' | 'verify' | 'done'>('form');

  const toggle = (c: string) => setSelected((s) => (s.includes(c) ? s.filter((x) => x !== c) : [...s, c]));

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const r = await growthApi.joinWaitlist({
        fullName,
        phoneNumber: phone,
        city,
        categories: selected,
        weeklyHours: hours,
        interestedListingId: params.get('ilan'),
        acceptKvkk: kvkk,
        attribution: getAttribution(),
      });
      setJoined(r);
      // SMS sağlayıcısı yoksa doğrulama adımı atlanır; ön kayıt yine de tamamdır.
      setStep(r.phoneVerified || !smsEnabled ? 'done' : 'verify');
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  if (step === 'done') return <ThankYou firstName={fullName.split(' ')[0]} alreadyJoined={joined?.alreadyJoined} />;

  return (
    <div className="narrow">
      <span className="eyebrow-inline">{t('waitlist.eyebrow')}</span>
      <h1>{t('waitlist.title')}</h1>
      <p className="muted">{t('waitlist.intro')}</p>

      {step === 'form' && (
        <form className="card form" onSubmit={submit}>
          <Field label={t('waitlist.full_name')}>
            <input value={fullName} onChange={(e) => setFullName(e.target.value)} autoComplete="name" required />
          </Field>
          <Field label={t('auth.phone')}>
            <PhoneInput value={phone} onChange={setPhone} />
          </Field>
          <Field label={t('waitlist.city')}>
            <input value={city} onChange={(e) => setCity(e.target.value)} autoComplete="address-level2" required />
          </Field>

          <fieldset className="chips">
            <legend>{t('waitlist.categories')}</legend>
            {categories.map((c) => (
              <button
                type="button"
                key={c}
                className={selected.includes(c) ? 'chip on' : 'chip'}
                aria-pressed={selected.includes(c)}
                onClick={() => toggle(c)}
              >
                {selected.includes(c) ? '✓ ' : ''}
                {t(`category.${c}`, { defaultValue: c })}
              </button>
            ))}
          </fieldset>

          <Field label={t('waitlist.hours')}>
            <select value={hours} onChange={(e) => setHours(Number(e.target.value))}>
              {hourOptions.map((h) => (
                <option key={h} value={h}>
                  {t(`waitlist.hours_options.${h}`)}
                </option>
              ))}
            </select>
          </Field>

          <label className="check">
            <input type="checkbox" checked={kvkk} onChange={(e) => setKvkk(e.target.checked)} />
            <span>
              <Trans i18nKey="waitlist.kvkk" components={{ lnk: <Link to="/kvkk" target="_blank" /> }} />
            </span>
          </label>

          <ErrorBox error={error} />
          <button disabled={busy || !kvkk || selected.length === 0 || !isValidPhone(phone)}>
            {busy ? t('common.saving') : t('waitlist.submit')}
          </button>
        </form>
      )}

      {step === 'verify' && joined && (
        <div className="card">
          <h3>{t('waitlist.verify_title')}</h3>
          <p className="muted small">{t('waitlist.verify_body')}</p>
          <PhoneVerificationStep
            purpose="Waitlist"
            initialPhone={phone}
            onVerified={async (v) => {
              await growthApi.confirmWaitlistPhone(joined.entryId, v.verificationId);
              setStep('done');
            }}
          />
          <button className="link small" onClick={() => setStep('done')}>
            {t('waitlist.skip')}
          </button>
        </div>
      )}
    </div>
  );
}

function ThankYou({ firstName, alreadyJoined }: { firstName: string; alreadyJoined?: boolean }) {
  const { t } = useTranslation();
  const shareText = encodeURIComponent(t('waitlist.share_text', { url: `${location.origin}/on-kayit` }));
  return (
    <div className="narrow center">
      <div className="big-check">✓</div>
      <h1>{firstName ? t('waitlist.thanks_named', { name: firstName }) : t('waitlist.thanks')}</h1>
      <p>{alreadyJoined ? t('waitlist.already') : t('waitlist.received')}</p>
      <div className="card">
        <strong>{t('waitlist.share_title')}</strong>
        <p className="muted small">{t('waitlist.share_body')}</p>
        <a className="button" href={`https://wa.me/?text=${shareText}`} target="_blank" rel="noreferrer">
          {t('waitlist.share_button')}
        </a>
      </div>
      <p>
        <Link to="/">{t('common.back_home')}</Link>
      </p>
    </div>
  );
}
