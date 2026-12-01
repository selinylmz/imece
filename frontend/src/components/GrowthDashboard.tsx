import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { growthApi, type FirmLeadRow, type LeadStatus, type WaitlistRow } from '../api/growth';
import { formatDate, formatMoney } from '../format';
import { usePlatform } from '../platform';
import { ErrorBox } from './ui';

const leadStatusLabel: Record<LeadStatus, string> = {
  New: 'Yeni',
  Contacted: 'Görüşüldü',
  Matched: 'Üreticilere dağıtıldı',
  Completed: 'Tamamlandı',
  Lost: 'Kaybedildi',
};

const pct = (part: number, whole: number) => (whole > 0 ? `%${Math.round((part / whole) * 100)}` : '–');

/**
 * Ön kayıt döneminin karar ekranı: talep var mı, hangi kanal ucuza getiriyor, firmalar gerçekten iş veriyor mu?
 */
export default function GrowthDashboard() {
  const summary = useQuery({ queryKey: ['growth-summary'], queryFn: growthApi.summary });
  const leads = useQuery({ queryKey: ['growth-leads'], queryFn: growthApi.leads });
  const waitlist = useQuery({ queryKey: ['growth-waitlist'], queryFn: growthApi.waitlist });
  const { smsEnabled } = usePlatform();

  if (summary.isPending) return <p className="muted">Yükleniyor…</p>;
  if (summary.isError) return <ErrorBox error={summary.error} />;
  const s = summary.data;

  return (
    <div className="growth">
      <div className={s.preLaunch ? 'hint' : 'banner'}>
        {s.preLaunch
          ? 'Ön kayıt modu AÇIK: ilanlar "örnek" olarak görünüyor; üyelik ve başvuru kapalı.'
          : 'Ön kayıt modu KAPALI: platform tam çalışıyor.'}
      </div>

      <section className="kpis">
        <Kpi label="Ziyaretçi" value={s.visitors} />
        <Kpi label="Üretici ön kaydı" value={s.waitlistTotal} sub={`Ziyaretçinin ${pct(s.waitlistTotal, s.visitors)}'i`} />
        {smsEnabled && (
          <Kpi
            label="Telefonunu doğrulayan"
            value={s.waitlistVerified}
            sub={`Ön kaydın ${pct(s.waitlistVerified, s.waitlistTotal)}'i`}
          />
        )}
        <Kpi label="Haftalık üretim kapasitesi" value={`${s.weeklyHoursTotal.toLocaleString('tr-TR')} saat`} sub="Beyan edilen" />
        <Kpi label="Firma talebi" value={s.leadsTotal} sub={`${s.leadsInProgress} süreçte · ${s.leadsCompleted} tamamlandı`} />
        <Kpi
          label="Talep edilen iş"
          value={`${s.leadQuantityTotal.toLocaleString('tr-TR')} adet`}
          sub={s.leadValueTotal > 0 ? `≈ ${formatMoney(s.leadValueTotal)}` : 'Fiyat belirtilmedi'}
        />
      </section>

      <section className="card">
        <h3>Son 14 gün: günlük ön kayıt</h3>
        <DailyBars daily={s.daily} />
      </section>

      <section className="card">
        <h3>Kanal bazında huni</h3>
        <p className="muted small">
          Kaynak, reklam bağlantısındaki <code>utm_source</code> değeridir. Reklam harcamasını kanal başına kayıt
          sayısına bölerek kayıt başına maliyeti hesaplayabilirsin.
        </p>
        <table className="table">
          <thead>
            <tr>
              <th>Kaynak</th>
              <th className="num">Ziyaretçi</th>
              <th className="num">Ön kayıt</th>
              <th className="num">Dönüşüm</th>
              <th className="num">Doğrulanan</th>
              <th className="num">Firma talebi</th>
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
                  Henüz veri yok.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </section>

      <div className="two-up">
        <section className="card">
          <h3>Üreticiler: şehir</h3>
          <HBars rows={s.cities} />
        </section>
        <section className="card">
          <h3>Üreticiler: iş türü</h3>
          <HBars rows={s.categories} />
        </section>
      </div>

      <section>
        <h2>Firma talepleri</h2>
        <ErrorBox error={leads.error} />
        {leads.data?.length === 0 && <p className="muted">Henüz firma talebi yok.</p>}
        <div className="stack">
          {leads.data?.map((l) => (
            <LeadCard key={l.id} lead={l} onChanged={() => (leads.refetch(), summary.refetch())} />
          ))}
        </div>
      </section>

      <section>
        <div className="section-row">
          <h2>Üretici ön kayıtları</h2>
          {waitlist.data && waitlist.data.length > 0 && (
            <button className="secondary small" onClick={() => downloadCsv(waitlist.data!)}>
              CSV indir
            </button>
          )}
        </div>
        <ErrorBox error={waitlist.error} />
        <table className="table">
          <thead>
            <tr>
              <th>Ad</th>
              <th>Telefon</th>
              <th>Şehir</th>
              <th>İş türleri</th>
              <th className="num">Saat/hafta</th>
              <th>Kaynak</th>
              <th>Tarih</th>
            </tr>
          </thead>
          <tbody>
            {waitlist.data?.map((w) => (
              <tr key={w.id}>
                <td>{w.fullName}</td>
                <td>
                  0{w.phoneNumber} {w.phoneVerified && <span className="badge good">doğrulandı</span>}
                </td>
                <td>{w.city}</td>
                <td>{w.categories.replaceAll(',', ', ')}</td>
                <td className="num">{w.weeklyHours}</td>
                <td>{w.source ?? '(doğrudan)'}</td>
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
      <span className="kpi-value">{typeof value === 'number' ? value.toLocaleString('tr-TR') : value}</span>
      {sub && <span className="kpi-sub">{sub}</span>}
    </div>
  );
}

/** Tek seri, tek renk: legend gerekmez, başlık seriyi adlandırır. Her çubukta üzerine gelince değer görünür. */
function DailyBars({ daily }: { daily: { date: string; visitors: number; waitlist: number; leads: number }[] }) {
  const max = Math.max(1, ...daily.map((d) => d.waitlist));
  const short = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'short' });
  return (
    <div className="daily" role="img" aria-label="Son 14 günün günlük ön kayıt sayıları">
      {daily.map((d) => {
        const label = `${short.format(new Date(d.date))}: ${d.waitlist} ön kayıt, ${d.visitors} ziyaretçi, ${d.leads} firma talebi`;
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

function HBars({ rows }: { rows: { name: string; count: number }[] }) {
  if (rows.length === 0) return <p className="muted small">Henüz veri yok.</p>;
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
  const [status, setStatus] = useState<LeadStatus>(l.status);
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);

  return (
    <article className="card lead">
      <header>
        <div>
          <h3>
            {l.companyName} · {l.quantity.toLocaleString('tr-TR')} adet {l.category.toLocaleLowerCase('tr-TR')}
          </h3>
          <p className="muted small">
            {l.contactName} · <a href={`tel:+90${l.phoneNumber}`}>0{l.phoneNumber}</a> · {l.city} · {formatDate(l.createdAt)}
            {l.source && ` · kaynak: ${l.source}`}
          </p>
        </div>
        <span className={`badge ${l.status === 'Completed' ? 'good' : l.status === 'Lost' ? 'neutral' : 'info'}`}>
          {leadStatusLabel[l.status]}
        </span>
      </header>
      <p>{l.productDescription}</p>
      <dl className="facts">
        {l.targetUnitPrice != null && (
          <div>
            <dt>Birim fiyat</dt>
            <dd>{formatMoney(l.targetUnitPrice)}</dd>
          </div>
        )}
        {l.estimatedValue != null && (
          <div>
            <dt>Tahmini büyüklük</dt>
            <dd>{formatMoney(l.estimatedValue)}</dd>
          </div>
        )}
        {l.neededBy && (
          <div>
            <dt>İstenen tarih</dt>
            <dd>{formatDate(l.neededBy)}</dd>
          </div>
        )}
      </dl>
      {l.notes && <p className="muted small">Not: {l.notes}</p>}
      {l.adminNote && <p className="hint small">Son not: {l.adminNote}</p>}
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
          {Object.entries(leadStatusLabel).map(([k, v]) => (
            <option key={k} value={k}>
              {v}
            </option>
          ))}
        </select>
        <input placeholder="Not (örn: 3 üreticiye dağıtıldı)" value={note} onChange={(e) => setNote(e.target.value)} />
        <button disabled={busy}>Kaydet</button>
        <ErrorBox error={error} />
      </form>
    </article>
  );
}

function downloadCsv(rows: WaitlistRow[]) {
  const header = ['Ad', 'Telefon', 'Şehir', 'İş türleri', 'Saat/hafta', 'Doğrulandı', 'Kaynak', 'Kampanya', 'Tarih'];
  const esc = (v: string | number | boolean | null) => `"${String(v ?? '').replaceAll('"', '""')}"`;
  const lines = rows.map((w) =>
    [w.fullName, `0${w.phoneNumber}`, w.city, w.categories, w.weeklyHours, w.phoneVerified ? 'evet' : 'hayır',
      w.source, w.campaign, w.createdAt.slice(0, 10)].map(esc).join(';'),
  );
  // BOM + noktalı virgül: Türkçe Excel dosyayı doğru açar.
  const blob = new Blob(['﻿' + [header.map(esc).join(';'), ...lines].join('\r\n')], { type: 'text/csv;charset=utf-8' });
  const a = document.createElement('a');
  a.href = URL.createObjectURL(blob);
  a.download = `on-kayitlar-${new Date().toISOString().slice(0, 10)}.csv`;
  a.click();
  URL.revokeObjectURL(a.href);
}
