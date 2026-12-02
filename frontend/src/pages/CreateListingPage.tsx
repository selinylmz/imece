import { useState, type ChangeEvent, type FormEvent, type MouseEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { Trans, useTranslation } from 'react-i18next';
import { listingApi, type CreateListingInput } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import ImagePicker from '../components/ImagePicker';
import { ErrorBox, Field } from '../components/ui';
import { formatMoney } from '../format';
import { usePlatform } from '../platform';

const inTwoWeeks = () => new Date(Date.now() + 14 * 864e5).toISOString().slice(0, 10);

export default function CreateListingPage() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const { categories } = usePlatform();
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
  const [imageIds, setImageIds] = useState<string[]>([]);
  const [uploading, setUploading] = useState(false);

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
      imageIds,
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
  const f = (key: string) => t(`firm.create.${key}`);

  return (
    <div className="narrow wide">
      <h1>{f('title')}</h1>
      {!user?.isApproved && <div className="banner">{f('not_approved')}</div>}
      <form className="card form two-col" onSubmit={(e) => submit(e, true)}>
        <Field label={f('field_title')}>
          <input value={form.title} onChange={set('title')} required />
        </Field>
        <Field label={f('category')}>
          <select value={form.category} onChange={set('category')}>
            {categories.map((c) => (
              <option key={c} value={c}>
                {t(`category.${c}`, { defaultValue: c })}
              </option>
            ))}
          </select>
        </Field>
        <Field label={f('description')}>
          <textarea value={form.description} onChange={set('description')} rows={4} required />
        </Field>
        <div className="field full">
          <span>{f('images')}</span>
          <small className="muted">{f('images_hint')}</small>
          <ImagePicker onChange={setImageIds} onBusyChange={setUploading} />
        </div>
        <Field label={f('quality')} hint={f('quality_hint')}>
          <textarea value={form.qualityCriteria} onChange={set('qualityCriteria')} rows={4} required />
        </Field>
        <Field label={f('total')}>
          <input type="number" value={form.totalQuantity} onChange={set('totalQuantity')} min={1} required />
        </Field>
        <Field label={f('unit_price')}>
          <input type="number" step="0.01" value={form.unitPrice} onChange={set('unitPrice')} min={0.01} required />
        </Field>
        <Field label={f('min_per_worker')}>
          <input type="number" value={form.minPerWorker} onChange={set('minPerWorker')} min={1} required />
        </Field>
        <Field label={f('max_per_worker')}>
          <input type="number" value={form.maxPerWorker} onChange={set('maxPerWorker')} min={1} required />
        </Field>
        <Field label={f('deadline')}>
          <input type="date" value={form.deadline} onChange={set('deadline')} required />
        </Field>
        <Field label={f('acceptance_days')} hint={f('acceptance_hint')}>
          <input type="number" value={form.acceptanceDays} onChange={set('acceptanceDays')} min={1} max={14} />
        </Field>
        <Field label={f('shipping')}>
          <select value={form.shippingPayer} onChange={set('shippingPayer')}>
            <option value="Firm">{f('shipping_firm')}</option>
            <option value="Worker">{f('shipping_worker')}</option>
          </select>
        </Field>
        <Field label={f('city')}>
          <input value={form.city} onChange={set('city')} />
        </Field>
        <Field label={f('recipe')}>
          <input value={form.recipeUrl} onChange={set('recipeUrl')} />
        </Field>

        <div className="summary">
          <Trans i18nKey="firm.create.summary" values={{ amount: formatMoney(total || 0) }} components={{ strong: <strong /> }} />
        </div>
        <ErrorBox error={error} />
        <div className="row">
          <button disabled={busy || uploading}>{uploading ? t('images.wait') : f('publish')}</button>
          <button type="button" className="secondary" disabled={busy || uploading} onClick={(e) => submit(e, false)}>
            {f('save_draft')}
          </button>
        </div>
      </form>
    </div>
  );
}
