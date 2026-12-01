import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { growthApi, type JoinWaitlistResponse } from '../api/growth';
import { isValidPhone, PhoneInput } from '../components/auth/AuthInputs';
import PhoneVerificationStep from '../components/auth/PhoneVerificationStep';
import { ErrorBox, Field } from '../components/ui';
import { usePlatform } from '../platform';
import { getAttribution } from '../tracking';

const hourOptions = [
  { value: 5, label: 'Haftada 5 saatten az' },
  { value: 10, label: '5–15 saat' },
  { value: 20, label: '15–25 saat' },
  { value: 35, label: '25 saatten fazla' },
];

/**
 * Üretici ön kaydı. Hesap açmaz; şifre, kimlik, IBAN sorulmaz.
 * Adımlar: bilgiler → (isteğe bağlı) SMS doğrulama → teşekkür + paylaş.
 */
export default function WaitlistPage() {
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
      <span className="eyebrow-inline">Evde iş imkanı · Ön kayıt</span>
      <h1>Evde iş imkanı açıldığında ilk sen haber al</h1>
      <p className="muted">
        imece açılış hazırlığında. Bölgende senin yapabileceğin bir iş açıldığında sana SMS veya WhatsApp ile haber vereceğiz. Ön kayıt
        ücretsizdir ve seni hiçbir şeye bağlamaz.
      </p>

      {step === 'form' && (
        <form className="card form" onSubmit={submit}>
          <Field label="Ad soyad">
            <input value={fullName} onChange={(e) => setFullName(e.target.value)} autoComplete="name" required />
          </Field>
          <Field label="Cep telefonu">
            <PhoneInput value={phone} onChange={setPhone} />
          </Field>
          <Field label="Şehir">
            <input value={city} onChange={(e) => setCity(e.target.value)} autoComplete="address-level2" required />
          </Field>

          <fieldset className="chips">
            <legend>Hangi işleri yapabilirsin?</legend>
            {categories.map((c) => (
              <button
                type="button"
                key={c}
                className={selected.includes(c) ? 'chip on' : 'chip'}
                aria-pressed={selected.includes(c)}
                onClick={() => toggle(c)}
              >
                {selected.includes(c) ? '✓ ' : ''}
                {c}
              </button>
            ))}
          </fieldset>

          <Field label="Haftada ne kadar zaman ayırabilirsin?">
            <select value={hours} onChange={(e) => setHours(Number(e.target.value))}>
              {hourOptions.map((o) => (
                <option key={o.value} value={o.value}>
                  {o.label}
                </option>
              ))}
            </select>
          </Field>

          <label className="check">
            <input type="checkbox" checked={kvkk} onChange={(e) => setKvkk(e.target.checked)} />
            <span>
              <Link to="/kvkk" target="_blank">
                KVKK aydınlatma metnini
              </Link>{' '}
              okudum; iş açıldığında benimle iletişime geçilmesini kabul ediyorum.
            </span>
          </label>

          <ErrorBox error={error} />
          <button disabled={busy || !kvkk || selected.length === 0 || !isValidPhone(phone)}>
            {busy ? 'Kaydediliyor…' : 'Ön kayıt ol'}
          </button>
        </form>
      )}

      {step === 'verify' && joined && (
        <div className="card">
          <h3>Son adım: numaranı doğrula</h3>
          <p className="muted small">İş açıldığında sana ulaşabilmemiz için numaranın doğru olduğundan emin olalım.</p>
          <PhoneVerificationStep
            purpose="Waitlist"
            initialPhone={phone}
            onVerified={async (v) => {
              await growthApi.confirmWaitlistPhone(joined.entryId, v.verificationId);
              setStep('done');
            }}
          />
          <button className="link small" onClick={() => setStep('done')}>
            Şimdilik geç
          </button>
        </div>
      )}
    </div>
  );
}

function ThankYou({ firstName, alreadyJoined }: { firstName: string; alreadyJoined?: boolean }) {
  const shareText = encodeURIComponent(
    `Evde iş imkanı: örgü, paketleme gibi parça başı işler için ön kayıt açılmış, ödeme işten önce güvenceye alınıyormuş: ${location.origin}/on-kayit`,
  );
  return (
    <div className="narrow center">
      <div className="big-check">✓</div>
      <h1>Teşekkürler{firstName ? `, ${firstName}` : ''}!</h1>
      <p>
        {alreadyJoined
          ? 'Zaten listedeydin; bilgilerini güncelledik.'
          : 'Ön kaydın alındı. Bölgende uygun bir iş açıldığında sana SMS veya WhatsApp ile haber vereceğiz.'}
      </p>
      <div className="card">
        <strong>Çevrende evden iş arayan var mı?</strong>
        <p className="muted small">Ne kadar çok üretici olursa, bölgene o kadar çabuk iş gelir.</p>
        <a className="button" href={`https://wa.me/?text=${shareText}`} target="_blank" rel="noreferrer">
          WhatsApp’ta paylaş
        </a>
      </div>
      <p>
        <Link to="/">Ana sayfaya dön</Link>
      </p>
    </div>
  );
}
