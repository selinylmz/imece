import { useState, type ChangeEvent, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { Trans, useTranslation } from 'react-i18next';
import { growthApi } from '../api/growth';
import { isValidPhone, PhoneInput } from '../components/auth/AuthInputs';
import { ErrorBox, Field } from '../components/ui';
import { formatMoney } from '../format';
import { usePlatform } from '../platform';
import { getAttribution } from '../tracking';
import { useSeo } from '../seo';

/**
 * Firma talep formu ("işini anlat, sana üretici bulalım").
 * Ön kayıt döneminde bu talepler elle karşılanır; her tamamlanan talep, platformun gerçek iş taşıyabildiğinin kanıtıdır.
 */
export default function FirmLeadPage() {
  const { t } = useTranslation();
  useSeo({ page: 'firm_lead' });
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
  const f = (key: string) => t(`lead_form.${key}`);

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
        <h1>{f('done_title')}</h1>
        <p>{f('done_body')}</p>
        <p>
          <Link to="/">{t('common.back_home')}</Link>
        </p>
      </div>
    );
  }

  return (
    <div className="narrow wide">
      <span className="eyebrow-inline">{f('eyebrow')}</span>
      <h1>{f('title')}</h1>
      <p className="muted">{f('intro')}</p>

      <form className="card form two-col" onSubmit={submit}>
        <Field label={f('company')}>
          <input value={form.companyName} onChange={set('companyName')} autoComplete="organization" required />
        </Field>
        <Field label={f('contact')}>
          <input value={form.contactName} onChange={set('contactName')} autoComplete="name" required />
        </Field>
        <Field label={t('auth.phone')}>
          <PhoneInput value={phone} onChange={setPhone} />
        </Field>
        <Field label={f('city')}>
          <input value={form.city} onChange={set('city')} required />
        </Field>
        <Field label={f('category')}>
          <select value={form.category} onChange={set('category')} required>
            <option value="" disabled>
              {f('select')}
            </option>
            {categories.map((c) => (
              <option key={c} value={c}>
                {t(`category.${c}`, { defaultValue: c })}
              </option>
            ))}
          </select>
        </Field>
        <Field label={f('needed_by')} hint={t('common.optional')}>
          <input type="date" value={form.neededBy} onChange={set('neededBy')} />
        </Field>
        <Field label={f('description')} hint={f('description_hint')}>
          <textarea value={form.productDescription} onChange={set('productDescription')} rows={4} required />
        </Field>
        <Field label={f('notes')} hint={f('notes_hint')}>
          <textarea value={form.notes} onChange={set('notes')} rows={4} />
        </Field>
        <Field label={f('quantity')}>
          <input type="number" min={1} value={form.quantity} onChange={set('quantity')} required />
        </Field>
        <Field label={f('target_price')} hint={t('common.optional')}>
          <input type="number" min={0.01} step="0.01" value={form.targetUnitPrice} onChange={set('targetUnitPrice')} />
        </Field>

        {total > 0 && (
          <div className="summary">
            <Trans i18nKey="lead_form.estimate" values={{ amount: formatMoney(total) }} components={{ strong: <strong /> }} />
          </div>
        )}

        <label className="check full">
          <input type="checkbox" checked={kvkk} onChange={(e) => setKvkk(e.target.checked)} />
          <span>
            <Trans i18nKey="lead_form.kvkk" components={{ lnk: <Link to="/kvkk" target="_blank" /> }} />
          </span>
        </label>
        <ErrorBox error={error} />
        <div className="row">
          <button disabled={busy || !kvkk || !isValidPhone(phone)}>{busy ? t('common.sending') : f('submit')}</button>
        </div>
      </form>
    </div>
  );
}
