import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { listingApi } from '../api/endpoints';
import { formatDate, formatMoney } from '../format';
import { usePlatform } from '../platform';
import './landing.css';

type Audience = 'worker' | 'firm';

const steps: Record<Audience, { title: string; body: string }[]> = {
  worker: [
    { title: 'Ücretsiz kayıt ol', body: 'Telefonunu doğrula, IBAN’ını ekle. Kayıt ve kullanım tamamen ücretsiz.' },
    { title: 'Sana uygun işi seç', body: 'Örgü, paketleme, nikah şekeri… Kaç adet yapabileceğini sen belirlersin.' },
    { title: 'Demo gönder, sözleşmeyi imzala', body: 'Firma demonu onaylayınca adet atanır. Sözleşmeyi SMS koduyla telefondan imzalarsın.' },
    { title: 'Üret, kargola, ödemeni al', body: 'Ödemen sen başlamadan güvenceye alınır. Firma kabul edince hesabına geçer.' },
  ],
  firm: [
    { title: 'İlan aç', body: 'Toplam adet, birim fiyat, kalite kriteri ve teslim tarihi. Beş dakikada yayında.' },
    { title: 'Demoları değerlendir', body: 'Puanlı ve kimliği doğrulanmış üreticilerden gelen demoları onayla, adetleri dağıt.' },
    { title: 'Ödemeyi güvenceye al', body: 'Tutar lisanslı ödeme kuruluşunda bloke edilir. Malzemeyi kargolarsın, üretim başlar.' },
    { title: 'Kabul et, belgen hazır', body: 'Partiyi tamamen ya da kısmen kabul et; kabul edilmeyen adedin parası sana iade edilir.' },
  ],
};

const comparison = [
  ['Ödeme', 'Elden, güvencesiz', 'İşten önce bloke edilir, kabulde aktarılır'],
  ['Sözleşme', 'Yok, yorumlarda yazışma', 'Her iş için e-imzalı eser sözleşmesi'],
  ['Kalite', 'Demo fotoğrafı, söz', 'Demo onayı, gerekçeli kabul / kısmi kabul'],
  ['Anlaşmazlık', 'Grup yöneticisine şikayet', 'Para bloke kalır, platform arabulucu olur'],
  ['Güven', 'Tanımadığın profil', 'Kimlik doğrulama, karşılıklı puanlama'],
];

const categories = [
  { name: 'Örgü', icon: '🧶' },
  { name: 'Paketleme', icon: '📦' },
  { name: 'Organizasyon', icon: '🎀' },
  { name: 'Tekstil', icon: '🧵' },
  { name: 'Montaj', icon: '🔩' },
  { name: 'El sanatı', icon: '✂️' },
];

const faqs = [
  ['Üretici olarak ücret ödüyor muyum?', 'Hayır. Kayıt ve kullanım üreticiler için ücretsizdir. Platform komisyonunu firmalar öder.'],
  [
    'Ödememi ne zaman alırım?',
    'Firma, sen üretime başlamadan önce tutarı ödeme kuruluşunda bloke eder. Partiyi kabul ettiği anda kabul edilen adedin ücreti hesabına aktarılır. Firma süre içinde cevap vermezse parti otomatik kabul edilir.',
  ],
  ['Malzemeyi kim gönderiyor?', 'Firma. Malzemeler firmanın mülkiyetindedir ve sana emanet olarak gelir. Kargo ücretini kimin ödediği ilanda yazar.'],
  [
    'Ürünlerim reddedilirse ne olur?',
    'Firma red veya kısmi kabul için gerekçe yazmak zorundadır. İtiraz edersen tutar bloke kalır ve platform fotoğraflara bakarak karar verir.',
  ],
  ['Kimler üye olabilir?', '18 yaşını doldurmuş herkes üretici olarak; vergi numarası olan firmalar ise yönetici onayından sonra iş veren olarak üye olabilir.'],
  ['Bu bir iş sözleşmesi mi?', 'Hayır. Her iş, bağımsız çalışmaya dayanan bir eser sözleşmesidir (TBK 470). İşleri istediğin zaman, istediğin yerde yaparsın; her ilanı kabul ya da reddetme hakkın vardır.'],
];

export default function LandingPage() {
  const [audience, setAudience] = useState<Audience>('worker');
  const listings = useQuery({ queryKey: ['landing-listings'], queryFn: () => listingApi.search({}) });
  const { preLaunch } = usePlatform();
  // Ön kayıt döneminde butonlar gerçek kayıt yerine ön kayıt ve firma talep formuna gider.
  const workerCta = preLaunch ? '/on-kayit' : '/kayit?tur=uretici';
  const firmCta = preLaunch ? '/firma-talep' : '/kayit?tur=firma';

  return (
    <div className="landing">
      {/* ---------- Açık ilanlar (gerçek veri) ---------- */}
      <section className="wrap listings-top">
        <div className="section-head">
          <div>
            <h2>{preLaunch ? 'Evde iş imkanı: örnek ilanlar' : 'Evde iş imkanı: şu an açık işler'}</h2>
            <p className="muted">{preLaunch ? 'Açılışta platformda bunlara benzer işler olacak.' : 'Platformdaki gerçek ilanlar.'}</p>
          </div>
          <Link to="/ilanlar">Tüm ilanları gör →</Link>
        </div>
        <div className="categories">
          {categories.map((c) => (
            <Link key={c.name} to="/ilanlar" className="category">
              <span>{c.icon}</span>
              {c.name}
            </Link>
          ))}
        </div>
        <div className="grid">
          {listings.data?.slice(0, 3).map((l) => (
            <Link key={l.id} to={`/ilanlar/${l.id}`} className="card listing">
              <span className="tag">{l.category}</span>
              {preLaunch && <span className="tag sample">Örnek ilan</span>}
              <h3>{l.title}</h3>
              <p className="muted small">{preLaunch ? 'Örnek firma' : l.firmName}</p>
              <div className="price">{formatMoney(l.unitPrice)} / adet</div>
              <div className="progress">
                <span style={{ width: `${(l.assignedQuantity / l.totalQuantity) * 100}%` }} />
              </div>
              <p className="muted small">
                {l.remainingQuantity} adet açık · Teslim {formatDate(l.deadline)}
              </p>
            </Link>
          ))}
          {listings.data?.length === 0 && <p className="muted">Şu an açık ilan yok. Yakında yeni işler eklenecek.</p>}
        </div>
      </section>

      {/* ---------- Hero ---------- */}
      <section className="hero">
        <div className="wrap hero-grid">
          <div>
            <span className="eyebrow">{preLaunch ? 'Atölyenin işi, evdeki emek · Ön kayıt açık' : 'Atölyenin işi, evdeki emek'}</span>
            <h1>
              Evde iş imkanı,
              <br />
              <em>ödemen güvencede.</em>
            </h1>
            <p className="lead">
              imece, evde iş imkanı arayanlara örgü, paketleme, nikah şekeri gibi parça başı işler sunar. Ödeme işten
              önce güvenceye alınır, her iş sözleşmeyle yapılır.
            </p>
            <div className="cta-row">
              <Link to={workerCta} className="button big">
                İş almak istiyorum
              </Link>
              <Link to={firmCta} className="button big secondary">
                İş vermek istiyorum
              </Link>
            </div>
            <p className="muted small">{preLaunch ? 'Ön kayıt ücretsizdir ve sizi hiçbir şeye bağlamaz' : 'Üretici üyeliği ücretsizdir · 18 yaş ve üzeri'}</p>
          </div>

          <div className="hero-visual" aria-hidden="true">
            <div className="mock listing-mock">
              <span className="tag">Örgü</span>
              <strong>Örgü bebek patiği</strong>
              <span className="muted small">Örnek Atölye · İstanbul</span>
              <div className="mock-price">18,00 ₺ / adet</div>
              <div className="progress">
                <span style={{ width: '61%' }} />
              </div>
              <span className="muted small">610 / 1000 adet atandı</span>
            </div>
            <div className="mock chip-mock pay">
              <span className="dot good" /> 1.980,00 ₺ ödeme güvencede
            </div>
            <div className="mock chip-mock sign">
              <span className="dot info" /> Sözleşme iki tarafça imzalandı
            </div>
          </div>
        </div>
      </section>

      {/* ---------- Vaatler ---------- */}
      <section className="wrap promises">
        <div>
          <span className="promise-icon">🔒</span>
          <h3>Ödeme işten önce bloke</h3>
          <p>Para lisanslı ödeme kuruluşunda bekler. Kabul edilen adet kadar üreticiye geçer, kalanı firmaya döner.</p>
        </div>
        <div>
          <span className="promise-icon">✍️</span>
          <h3>Her iş sözleşmeli</h3>
          <p>Adet, fiyat, teslim ve kalite kriteri e-imzalı eser sözleşmesine yazılır. Kimin neyi onayladığı kayıt altında.</p>
        </div>
        <div>
          <span className="promise-icon">⚖️</span>
          <h3>Anlaşmazlıkta hakem</h3>
          <p>Kısmi kabul ve red gerekçelidir. İtiraz olursa para bloke kalır, platform kanıtlara bakarak karar verir.</p>
        </div>
      </section>

      {/* ---------- Nasıl çalışır ---------- */}
      <section className="band" id="nasil-calisir">
        <div className="wrap">
          <h2>Evde iş imkanı nasıl çalışır?</h2>
          <div className="switch" role="tablist">
            <button role="tab" aria-selected={audience === 'worker'} onClick={() => setAudience('worker')}>
              Üreticiysen
            </button>
            <button role="tab" aria-selected={audience === 'firm'} onClick={() => setAudience('firm')}>
              Firmaysan
            </button>
          </div>
          <ol className="step-cards">
            {steps[audience].map((s, i) => (
              <li key={s.title}>
                <span className="step-no">{i + 1}</span>
                <h3>{s.title}</h3>
                <p>{s.body}</p>
              </li>
            ))}
          </ol>
        </div>
      </section>

      {/* ---------- Karşılaştırma ---------- */}
      <section className="band">
        <div className="wrap">
          <h2>Gruplarda evde iş imkanı aramaktan farkı ne?</h2>
          <p className="muted">Bu iş bugün sosyal medya gruplarında yürüyor. imece eksik olan güveni ekliyor.</p>
          <div className="compare">
            <div className="compare-row head">
              <span />
              <span>Sosyal medya grupları</span>
              <span>imece</span>
            </div>
            {comparison.map(([topic, before, after]) => (
              <div className="compare-row" key={topic}>
                <strong>{topic}</strong>
                <span className="before">{before}</span>
                <span className="after">✓ {after}</span>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* ---------- SSS ---------- */}
      <section className="wrap faq">
        <h2>Evde iş imkanı hakkında sık sorulan sorular</h2>
        {faqs.map(([q, a]) => (
          <details key={q}>
            <summary>{q}</summary>
            <p>{a}</p>
          </details>
        ))}
      </section>

      {/* ---------- Son çağrı ---------- */}
      <section className="final-cta">
        <div className="wrap">
          <h2>Evde iş imkanıyla kazanmaya ya da kapasiteni büyütmeye bugün başla.</h2>
          <div className="cta-row center">
            <Link to={workerCta} className="button big light">
              Üretici olarak katıl
            </Link>
            <Link to={firmCta} className="button big outline-light">
              Firma olarak katıl
            </Link>
          </div>
        </div>
      </section>
    </div>
  );
}
