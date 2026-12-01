import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Trans, useTranslation } from 'react-i18next';
import type { TFunction } from 'i18next';
import { growthApi, type FirmLeadRow, type LeadStatus, type WaitlistRow } from '../api/growth';
import { formatDate, formatMoney, formatNumber } from '../format';
import { locale } from '../i18n';
import { usePlatform } from '../platform';
import { ErrorBox } from './ui';

const leadStatuses: LeadStatus[] = ['New', 'Contacted', 'Matched', 'Completed', 'Lost'];

const pct = (part: number, whole: number) => (whole > 0 ? `%${Math.round((part / whole) * 100)}` : '–');

/**
 * Ön kayıt döneminin karar ekranı: talep var mı, hangi kanal ucuza getiriyor, firmalar gerçekten iş veriyor mu?
 */
export default function GrowthDashboard() {
  const { t } = useTranslation();
  const summary = useQuery({ queryKey: ['growth-summary'], queryFn: growthApi.summary });
  const leads = useQuery({ queryKey: ['growth-leads'], queryFn: growthApi.leads });
  const waitlist = useQuery({ queryKey: ['growth-waitlist'], queryFn: growthApi.waitlist });
  const { smsEnabled } = usePlatform();

  if (summary.isPending) return <p className="muted">{t('common.loading')}</p>;
  if (summary.isError) return <ErrorBox error={summary.error} />;
  const s = summary.data;
  const g = (key: string, opts: Record<string, unknown> = {}) => t(`growth.${key}`, opts);

  return (
    <div className="growth">
      <div className={s.preLaunch ? 'hint' : 'banner'}>{s.preLaunch ? g('mode_on') : g('mode_off')}</div>

      <section className="kpis">
        <Kpi label={g('kpi.visitors')} value={s.visitors} />
        <Kpi
          label={g('kpi.waitlist')}
          value={s.waitlistTotal}
          sub={g('kpi.waitlist_sub', { pct: pct(s.waitlistTotal, s.visitors) })}
        />
        {smsEnabled && (
          <Kpi
            label={g('kpi.verified')}
            value={s.waitlistVerified}
            sub={g('kpi.verified_sub', { pct: pct(s.waitlistVerified, s.waitlistTotal) })}
          />
        )}
        <Kpi
          label={g('kpi.capacity')}
          value={g('kpi.capacity_value', { hours: formatNumber(s.weeklyHoursTotal) })}
          sub={g('kpi.capacity_sub')}
        />
        <Kpi
          label={g('kpi.leads')}
          value={s.leadsTotal}
          sub={g('kpi.leads_sub', { progress: s.leadsInProgress, completed: s.leadsCompleted })}
        />
        <Kpi
          label={g('kpi.demand')}
          value={g('kpi.demand_value', { quantity: formatNumber(s.leadQuantityTotal) })}
          sub={s.leadValueTotal > 0 ? g('kpi.demand_sub', { amount: formatMoney(s.leadValueTotal) }) : g('kpi.no_price')}
        />
      </section>

      <section className="card">
        <h3>{g('daily_title')}</h3>
        <DailyBars daily={s.daily} t={t} />
      </section>

      <section className="card">
        <h3>{g('funnel_title')}</h3>
        <p className="muted small">
          <Trans i18nKey="growth.funnel_hint" components={{ code: <code /> }} />
        </p>
        <table className="table">
          <thead>
            <tr>
              <th>{g('col_source')}</th>
              <th className="num">{g('col_visitors')}</th>
              <th className="num">{g('col_waitlist')}</th>
              <th className="num">{g('col_conversion')}</th>
              <th className="num">{g('col_verified')}</th>
              <th className="num">{g('col_leads')}</th>
            </tr>
          </thead>
          <tbody>
            {s.sources.map((r) => (
              <tr key={r.source}>
                <td>{r.source}</td>
                <td className="num">{r.visitors}</td>
                <td className="num">{r.waitlist}</td>
                <td className="num">{pct(r.waitlist, r.visitors)}</td>
                <td className="num">{r.verified}</td>
                <td className="num">{r.leads}</td>
              </tr>
            ))}
            {s.sources.length === 0 && (
              <tr>
                <td colSpan={6} className="muted">
                  {t('common.no_data')}
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </section>

      <div className="two-up">
        <section className="card">
          <h3>{g('cities')}</h3>
          <HBars rows={s.cities} empty={t('common.no_data')} />
        </section>
        <section className="card">
          <h3>{g('categories')}</h3>
          <HBars
            rows={s.categories.map((c) => ({ ...c, name: t(`category.${c.name}`, { defaultValue: c.name }) }))}
            empty={t('common.no_data')}
          />
        </section>
      </div>

      <section>
        <h2>{g('leads_title')}</h2>
        <ErrorBox error={leads.error} />
        {leads.data?.length === 0 && <p className="muted">{g('no_leads')}</p>}
        <div className="stack">
          {leads.data?.map((l) => (
            <LeadCard key={l.id} lead={l} onChanged={() => (leads.refetch(), summary.refetch())} />
          ))}
        </div>
      </section>

      <section>
        <div className="section-row">
          <h2>{g('waitlist_title')}</h2>
          {waitlist.data && waitlist.data.length > 0 && (
            <button className="secondary small" onClick={() => downloadCsv(waitlist.data!, t)}>
              {g('download_csv')}
            </button>
          )}
        </div>
        <ErrorBox error={waitlist.error} />
        <table className="table">
          <thead>
            <tr>
              <th>{g('col_name')}</th>
              <th>{g('col_phone')}</th>
              <th>{g('col_city')}</th>
              <th>{g('col_categories')}</th>
              <th className="num">{g('col_hours')}</th>
              <th>{g('col_source')}</th>
              <th>{g('col_date')}</th>
            </tr>
          </thead>
          <tbody>
            {waitlist.data?.map((w) => (
              <tr key={w.id}>
                <td>{w.fullName}</td>
                <td>
                  0{w.phoneNumber} {w.phoneVerified && <span className="badge good">{g('verified_badge')}</span>}
                </td>
                <td>{w.city}</td>
                <td>
                  {w.categories
                    .split(',')
                    .map((c) => t(`category.${c}`, { defaultValue: c }))
                    .join(', ')}
                </td>
                <td className="num">{w.weeklyHours}</td>
                <td>{w.source ?? t('common.direct')}</td>
                <td>{formatDate(w.createdAt)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </div>
  );
}

function Kpi({ label, value, sub }: { label: string; value: number | string; sub?: string }) {
  return (
    <div className="kpi">
      <span className="kpi-label">{label}</span>
      <span className="kpi-value">{typeof value === 'number' ? formatNumber(value) : value}</span>
      {sub && <span className="kpi-sub">{sub}</span>}
    </div>
  );
}

/** Tek seri, tek renk: legend gerekmez, başlık seriyi adlandırır. Her çubukta üzerine gelince değer görünür. */
function DailyBars({
  daily,
  t,
}: {
  daily: { date: string; visitors: number; waitlist: number; leads: number }[];
  t: TFunction;
}) {
  const max = Math.max(1, ...daily.map((d) => d.waitlist));
  const short = new Intl.DateTimeFormat(locale(), { day: 'numeric', month: 'short' });
  return (
    <div className="daily" role="img" aria-label={t('growth.daily_aria')}>
      {daily.map((d) => {
        const label = t('growth.daily_tooltip', {
          date: short.format(new Date(d.date)),
          waitlist: d.waitlist,
          visitors: d.visitors,
          leads: d.leads,
        });
        return (
          <div key={d.date} className="daily-col" title={label} tabIndex={0} aria-label={label}>
            <span className="daily-value">{d.waitlist > 0 ? d.waitlist : ''}</span>
            <span className="daily-bar" style={{ height: `${(d.waitlist / max) * 100}%` }} />
            <span className="daily-date">{short.format(new Date(d.date))}</span>
          </div>
        );
      })}
    </div>
  );
}

function HBars({ rows, empty }: { rows: { name: string; count: number }[]; empty: string }) {
  if (rows.length === 0) return <p className="muted small">{empty}</p>;
  const max = Math.max(...rows.map((r) => r.count));
  return (
    <ul className="hbars">
      {rows.map((r) => (
        <li key={r.name}>
          <span className="hbar-name">{r.name}</span>
          <span className="hbar-track">
            <span className="hbar-fill" style={{ width: `${(r.count / max) * 100}%` }} />
          </span>
          <span className="hbar-value">{r.count}</span>
        </li>
      ))}
    </ul>
  );
}

function LeadCard({ lead: l, onChanged }: { lead: FirmLeadRow; onChanged: () => void }) {
  const { t } = useTranslation();
  const [status, setStatus] = useState<LeadStatus>(l.status);
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const category = t(`category.${l.category}`, { defaultValue: l.category });

  return (
    <article className="card lead">
      <header>
        <div>
          <h3>
            {t('growth.lead_title', {
              company: l.companyName,
              quantity: formatNumber(l.quantity),
              category: category.toLocaleLowerCase(locale()),
            })}
          </h3>
          <p className="muted small">
            {l.contactName} · <a href={`tel:+90${l.phoneNumber}`}>0{l.phoneNumber}</a> · {l.city} · {formatDate(l.createdAt)}
            {l.source && t('growth.lead_source', { source: l.source })}
          </p>
        </div>
        <span className={`badge ${l.status === 'Completed' ? 'good' : l.status === 'Lost' ? 'neutral' : 'info'}`}>
          {t(`status.lead.${l.status}`)}
        </span>
      </header>
      <p>{l.productDescription}</p>
      <dl className="facts">
        {l.targetUnitPrice != null && (
          <div>
            <dt>{t('growth.unit_price')}</dt>
            <dd>{formatMoney(l.targetUnitPrice)}</dd>
          </div>
        )}
        {l.estimatedValue != null && (
          <div>
            <dt>{t('growth.estimated')}</dt>
            <dd>{formatMoney(l.estimatedValue)}</dd>
          </div>
        )}
        {l.neededBy && (
          <div>
            <dt>{t('growth.needed_by')}</dt>
            <dd>{formatDate(l.neededBy)}</dd>
          </div>
        )}
      </dl>
      {l.notes && <p className="muted small">{t('growth.note', { note: l.notes })}</p>}
      {l.adminNote && <p className="hint small">{t('growth.last_note', { note: l.adminNote })}</p>}
      <form
        className="inline-action"
        onSubmit={async (e) => {
          e.preventDefault();
          setBusy(true);
          setError(null);
          try {
            await growthApi.setLeadStatus(l.id, status, note);
            setNote('');
            onChanged();
          } catch (err) {
            setError(err);
          } finally {
            setBusy(false);
          }
        }}
      >
        <select value={status} onChange={(e) => setStatus(e.target.value as LeadStatus)}>
          {leadStatuses.map((s) => (
            <option key={s} value={s}>
              {t(`status.lead.${s}`)}
            </option>
          ))}
        </select>
        <input placeholder={t('growth.note_placeholder')} value={note} onChange={(e) => setNote(e.target.value)} />
        <button disabled={busy}>{t('common.save')}</button>
        <ErrorBox error={error} />
      </form>
    </article>
  );
}

function downloadCsv(rows: WaitlistRow[], t: TFunction) {
  const c = (key: string) => t(`growth.csv.${key}`);
  const header = ['name', 'phone', 'city', 'categories', 'hours', 'verified', 'source', 'campaign', 'date'].map(c);
  const esc = (v: string | number | boolean | null) => `"${String(v ?? '').replaceAll('"', '""')}"`;
  const lines = rows.map((w) =>
    [w.fullName, `0${w.phoneNumber}`, w.city, w.categories, w.weeklyHours, w.phoneVerified ? c('yes') : c('no'),
      w.source, w.campaign, w.createdAt.slice(0, 10)].map(esc).join(';'),
  );
  // BOM + noktalı virgül: Türkçe Excel dosyayı doğru açar.
  const blob = new Blob(['﻿' + [header.map(esc).join(';'), ...lines].join('\r\n')], { type: 'text/csv;charset=utf-8' });
  const a = document.createElement('a');
  a.href = URL.createObjectURL(blob);
  a.download = `${c('file_name')}-${new Date().toISOString().slice(0, 10)}.csv`;
  a.click();
  URL.revokeObjectURL(a.href);
}
