import { useState, type ChangeEvent, type FormEvent, type MouseEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { listingApi, type CreateListingInput } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { ErrorBox, Field } from '../components/ui';
import { formatMoney } from '../format';

const inTwoWeeks = () => new Date(Date.now() + 14 * 864e5).toISOString().slice(0, 10);

export default function CreateListingPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [form, setForm] = useState({
    title: '',
    description: '',
    category: 'Örgü',
    city: '',
    recipeUrl: '',
    totalQuantity: '1000',
    unitPrice: '10',
    minPerWorker: '50',
    maxPerWorker: '200',
    deadline: inTwoWeeks(),
    qualityCriteria: '',
    shippingPayer: 'Firm',
    acceptanceDays: '5',
  });
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState(false);

  const set = (k: keyof typeof form) => (e: ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) =>
    setForm((f) => ({ ...f, [k]: e.target.value }));

  async function submit(e: FormEvent | MouseEvent<HTMLButtonElement>, publishNow: boolean) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    const body: CreateListingInput = {
      title: form.title,
      description: form.description,
      category: form.category,
      city: form.city || null,
      recipeUrl: form.recipeUrl || null,
      imageUrl: null,
      totalQuantity: Number(form.totalQuantity),
      unitPrice: Number(form.unitPrice),
      minPerWorker: Number(form.minPerWorker),
      maxPerWorker: Number(form.maxPerWorker),
      deadline: form.deadline,
      qualityCriteria: form.qualityCriteria,
      shippingPayer: form.shippingPayer as 'Firm' | 'Worker',
      acceptanceDays: Number(form.acceptanceDays),
      publishNow,
    };
    try {
      const { id } = await listingApi.create(body);
      navigate(`/firma/ilanlar/${id}`);
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  const total = Number(form.totalQuantity) * Number(form.unitPrice);

  return (
    <div className="narrow wide">
      <h1>Yeni ilan</h1>
      {!user?.isApproved && <div className="banner">Hesabınız onaylanmadan ilan oluşturamazsınız.</div>}
      <form className="card form two-col" onSubmit={(e) => submit(e, true)}>
        <Field label="Başlık">
          <input value={form.title} onChange={set('title')} required />
        </Field>
        <Field label="Kategori">
          <select value={form.category} onChange={set('category')}>
            {['Örgü', 'Paketleme', 'Organizasyon', 'Tekstil', 'Montaj', 'El sanatı'].map((c) => (
              <option key={c}>{c}</option>
            ))}
          </select>
        </Field>
        <Field label="Açıklama">
          <textarea value={form.description} onChange={set('description')} rows={4} required />
        </Field>
        <Field label="Kalite kriteri" hint="Kabul / red bu metne göre yapılır ve sözleşmeye girer.">
          <textarea value={form.qualityCriteria} onChange={set('qualityCriteria')} rows={4} required />
        </Field>
        <Field label="Toplam adet">
          <input type="number" value={form.totalQuantity} onChange={set('totalQuantity')} min={1} required />
        </Field>
        <Field label="Birim fiyat (TL)">
          <input type="number" step="0.01" value={form.unitPrice} onChange={set('unitPrice')} min={0.01} required />
        </Field>
        <Field label="Kişi başı en az">
          <input type="number" value={form.minPerWorker} onChange={set('minPerWorker')} min={1} required />
        </Field>
        <Field label="Kişi başı en fazla">
          <input type="number" value={form.maxPerWorker} onChange={set('maxPerWorker')} min={1} required />
        </Field>
        <Field label="Teslim tarihi">
          <input type="date" value={form.deadline} onChange={set('deadline')} required />
        </Field>
        <Field label="Kabul süresi (gün)" hint="Süre dolunca parti otomatik kabul edilir.">
          <input type="number" value={form.acceptanceDays} onChange={set('acceptanceDays')} min={1} max={14} />
        </Field>
        <Field label="Kargo ücretini kim öder?">
          <select value={form.shippingPayer} onChange={set('shippingPayer')}>
            <option value="Firm">Firma</option>
            <option value="Worker">Üretici</option>
          </select>
        </Field>
        <Field label="Şehir (isteğe bağlı)">
          <input value={form.city} onChange={set('city')} />
        </Field>
        <Field label="Tarif / reçete bağlantısı (isteğe bağlı)">
          <input value={form.recipeUrl} onChange={set('recipeUrl')} />
        </Field>

        <div className="summary">
          İş bedeli: <strong>{formatMoney(total || 0)}</strong>. Ödeme, her işçi için sözleşme imzalandıktan sonra
          platform komisyonuyla birlikte bloke edilir.
        </div>
        <ErrorBox error={error} />
        <div className="row">
          <button disabled={busy}>Yayınla</button>
          <button type="button" className="secondary" disabled={busy} onClick={(e) => submit(e, false)}>
            Taslak kaydet
          </button>
        </div>
      </form>
    </div>
  );
}
