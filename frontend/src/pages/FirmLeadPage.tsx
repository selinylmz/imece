import { useState, type ChangeEvent, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { growthApi } from '../api/growth';
import { isValidPhone, PhoneInput } from '../components/auth/AuthInputs';
import { ErrorBox, Field } from '../components/ui';
import { formatMoney } from '../format';
import { usePlatform } from '../platform';
import { getAttribution } from '../tracking';

/**
 * Firma talep formu ("işini anlat, sana üretici bulalım").
 * Ön kayıt döneminde bu talepler elle karşılanır; her tamamlanan talep, platformun gerçek iş taşıyabildiğinin kanıtıdır.
 */
export default function FirmLeadPage() {
  const { categories } = usePlatform();
  const [form, setForm] = useState({
    companyName: '',
    contactName: '',
    city: '',
    category: '',
    productDescription: '',
    quantity: '',
    targetUnitPrice: '',
    neededBy: '',
    notes: '',
  });
  const [phone, setPhone] = useState('');
  const [kvkk, setKvkk] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [done, setDone] = useState(false);

  const set = (k: keyof typeof form) => (e: ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) =>
    setForm((f) => ({ ...f, [k]: e.target.value }));

  const total = Number(form.quantity) * Number(form.targetUnitPrice);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await growthApi.submitLead({
        companyName: form.companyName,
        contactName: form.contactName,
        phoneNumber: phone,
        city: form.city,
        category: form.category,
        productDescription: form.productDescription,
        quantity: Number(form.quantity),
        targetUnitPrice: form.targetUnitPrice ? Number(form.targetUnitPrice) : null,
        neededBy: form.neededBy || null,
        notes: form.notes || null,
        acceptKvkk: kvkk,
        attribution: getAttribution(),
      });
      setDone(true);
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  if (done) {
    return (
      <div className="narrow center">
        <div className="big-check">✓</div>
        <h1>Talebiniz alındı</h1>
        <p>En geç 1 iş günü içinde sizi arayıp işin ayrıntılarını konuşacağız. Size uygun üreticileri biz bulacağız.</p>
        <p>
          <Link to="/">Ana sayfaya dön</Link>
        </p>
      </div>
    );
  }

  return (
    <div className="narrow wide">
      <span className="eyebrow-inline">Firmalar için</span>
      <h1>İşinizi anlatın, üreticiyi biz bulalım</h1>
      <p className="muted">
        Siparişiniz kapasitenizi mi aştı? Ürününüzü ve adedi yazın; demo, sözleşme, kalite kontrol ve ödeme güvencesiyle
        işinizi evde iş imkanı arayan doğrulanmış üreticilere dağıtalım. Talep bırakmak ücretsizdir ve sizi bağlamaz.
      </p>

      <form className="card form two-col" onSubmit={submit}>
        <Field label="Firma adı">
          <input value={form.companyName} onChange={set('companyName')} autoComplete="organization" required />
        </Field>
        <Field label="Yetkili ad soyad">
          <input value={form.contactName} onChange={set('contactName')} autoComplete="name" required />
        </Field>
        <Field label="Cep telefonu">
          <PhoneInput value={phone} onChange={setPhone} />
        </Field>
        <Field label="Şehir">
          <input value={form.city} onChange={set('city')} required />
        </Field>
        <Field label="İş türü">
          <select value={form.category} onChange={set('category')} required>
            <option value="" disabled>
              Seçin
            </option>
            {categories.map((c) => (
              <option key={c}>{c}</option>
            ))}
          </select>
        </Field>
        <Field label="Ne kadar acil?" hint="İsteğe bağlı">
          <input type="date" value={form.neededBy} onChange={set('neededBy')} />
        </Field>
        <Field label="Ürün / iş tanımı" hint="Örn: akrilik iplikle 0-6 ay bebek patiği, iplik ve tarif bizden.">
          <textarea value={form.productDescription} onChange={set('productDescription')} rows={4} required />
        </Field>
        <Field label="Notlar" hint="İsteğe bağlı: kalite beklentisi, kargo, numune vb.">
          <textarea value={form.notes} onChange={set('notes')} rows={4} />
        </Field>
        <Field label="Adet">
          <input type="number" min={1} value={form.quantity} onChange={set('quantity')} required />
        </Field>
        <Field label="Adet başı ödemeyi düşündüğünüz ücret (TL)" hint="İsteğe bağlı">
          <input type="number" min={0.01} step="0.01" value={form.targetUnitPrice} onChange={set('targetUnitPrice')} />
        </Field>

        {total > 0 && (
          <div className="summary">
            Tahmini iş büyüklüğü: <strong>{formatMoney(total)}</strong>
          </div>
        )}

        <label className="check full">
          <input type="checkbox" checked={kvkk} onChange={(e) => setKvkk(e.target.checked)} />
          <span>
            <Link to="/kvkk" target="_blank">
              KVKK aydınlatma metnini
            </Link>{' '}
            okudum; talebimle ilgili benimle iletişime geçilmesini kabul ediyorum.
          </span>
        </label>
        <ErrorBox error={error} />
        <div className="row">
          <button disabled={busy || !kvkk || !isValidPhone(phone)}>{busy ? 'Gönderiliyor…' : 'Talebi gönder'}</button>
        </div>
      </form>
    </div>
  );
}
