import { useState } from 'react';
import { useTranslation } from 'react-i18next';

/** "05321234567" → "0532 123 45 67". Kullanıcı nasıl yazarsa yazsın ekranda okunur biçimde görünür. */
export function formatPhone(raw: string): string {
  let d = raw.replace(/\D/g, '');
  if (d.startsWith('90')) d = d.slice(2);
  if (d.startsWith('0')) d = d.slice(1);
  d = d.slice(0, 10);
  const parts = [d.slice(0, 3), d.slice(3, 6), d.slice(6, 8), d.slice(8, 10)].filter(Boolean);
  return parts.length ? '0' + parts.join(' ') : '';
}

export const isValidPhone = (formatted: string) => /^05\d{9}$/.test(formatted.replace(/\s/g, ''));

export function PhoneInput({ value, onChange, autoFocus }: { value: string; onChange: (v: string) => void; autoFocus?: boolean }) {
  const { t } = useTranslation();
  return (
    <input
      type="tel"
      inputMode="numeric"
      autoComplete="tel-national"
      placeholder={t('auth.phone_placeholder')}
      value={value}
      autoFocus={autoFocus}
      onChange={(e) => onChange(formatPhone(e.target.value))}
      required
    />
  );
}

export function PasswordInput({
  value,
  onChange,
  autoComplete,
}: {
  value: string;
  onChange: (v: string) => void;
  autoComplete: 'current-password' | 'new-password';
}) {
  const { t } = useTranslation();
  const [visible, setVisible] = useState(false);
  return (
    <div className="password-input">
      <input
        type={visible ? 'text' : 'password'}
        value={value}
        autoComplete={autoComplete}
        onChange={(e) => onChange(e.target.value)}
        required
      />
      <button type="button" className="link" onClick={() => setVisible((v) => !v)}>
        {visible ? t('auth.hide') : t('auth.show')}
      </button>
    </div>
  );
}

/** Backend'deki StrongPassword kuralının aynısı; kullanıcı formu göndermeden eksikleri görür. */
export const passwordRules = [
  { key: 'auth.rules.length', test: (p: string) => p.length >= 8 },
  { key: 'auth.rules.letter', test: (p: string) => /\p{L}/u.test(p) },
  { key: 'auth.rules.digit', test: (p: string) => /\d/.test(p) },
];

export const isStrongPassword = (p: string) => passwordRules.every((r) => r.test(p));

export function PasswordChecklist({ password }: { password: string }) {
  const { t } = useTranslation();
  return (
    <ul className="checklist">
      {passwordRules.map((r) => (
        <li key={r.key} className={r.test(password) ? 'ok' : ''}>
          {r.test(password) ? '✓' : '○'} {t(r.key)}
        </li>
      ))}
    </ul>
  );
}
