import { useState, type FormEvent, type ReactNode } from 'react';
import { errorMessage } from '../api/client';
import type { AssignmentStatus } from '../api/types';
import { useTranslation } from 'react-i18next';
import { assignmentStatusTone } from '../format';

export function StatusBadge({ status }: { status: AssignmentStatus }) {
  const { t } = useTranslation();
  return <span className={`badge ${assignmentStatusTone(status)}`}>{t(`status.assignment.${status}`)}</span>;
}

export function ErrorBox({ error }: { error: unknown }) {
  if (!error) return null;
  return <div className="error">{errorMessage(error)}</div>;
}

export function Field({ label, hint, children }: { label: string; hint?: string; children: ReactNode }) {
  return (
    <label className="field">
      <span>{label}</span>
      {children}
      {hint && <small className="muted">{hint}</small>}
    </label>
  );
}

/**
 * Tek bir metin / sayı girdisi isteyen satır içi aksiyon formu (kargo kodu, gerekçe, adet...).
 * Tüm durum geçişi butonları bunu kullanır; böylece her aksiyon aynı hata ve bekleme davranışını gösterir.
 */
export function InlineAction({
  label,
  placeholder,
  type = 'text',
  defaultValue = '',
  tone = 'primary',
  onSubmit,
}: {
  label: string;
  placeholder?: string;
  type?: 'text' | 'number';
  defaultValue?: string;
  tone?: 'primary' | 'secondary' | 'danger';
  onSubmit: (value: string) => Promise<unknown>;
}) {
  const [value, setValue] = useState(defaultValue);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await onSubmit(value);
      setValue(defaultValue);
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="inline-action" onSubmit={submit}>
      <input type={type} value={value} placeholder={placeholder} onChange={(e) => setValue(e.target.value)} required />
      <button className={tone} disabled={busy}>
        {busy ? '…' : label}
      </button>
      <ErrorBox error={error} />
    </form>
  );
}

export function ActionButton({
  label,
  tone = 'primary',
  confirm,
  onClick,
}: {
  label: string;
  tone?: 'primary' | 'secondary' | 'danger';
  confirm?: string;
  onClick: () => Promise<unknown>;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);

  return (
    <span className="action">
      <button
        className={tone}
        disabled={busy}
        onClick={async () => {
          if (confirm && !window.confirm(confirm)) return;
          setBusy(true);
          setError(null);
          try {
            await onClick();
          } catch (err) {
            setError(err);
          } finally {
            setBusy(false);
          }
        }}
      >
        {busy ? '…' : label}
      </button>
      <ErrorBox error={error} />
    </span>
  );
}

export function Stars({ value }: { value: number | null }) {
  const { t } = useTranslation();
  if (value == null) return <span className="muted">{t('common.no_rating')}</span>;
  return <span title={value.toFixed(2)}>★ {value.toFixed(1)}</span>;
}
