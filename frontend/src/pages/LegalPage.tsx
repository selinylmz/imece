/**
 * Yasal metinler. Sürüm kodları backend'deki ConsentVersions ile aynıdır; kullanıcının hangi sürümü onayladığı
 * user_consents tablosuna yazılır. Metinler taslaktır ve yayına alınmadan önce avukat onayından geçmelidir.
 */
const documents = {
  kvkk: {
    title: 'KVKK Aydınlatma Metni',
    version: 'KVKK-2026-11',
    sections: [
      ['Veri sorumlusu', 'imece platformu, 6698 sayılı Kişisel Verilerin Korunması Kanunu kapsamında veri sorumlusudur.'],
      [
        'İşlenen veriler',
        'Ad soyad, cep telefonu, T.C. kimlik numarasının tek yönlü özeti, doğum tarihi, IBAN (şifreli), şehir; firmalar için unvan ve vergi numarası; işlem ve sözleşme onay kayıtları (zaman, IP adresi, cihaz bilgisi).',
      ],
      [
        'Amaç',
        'Üyelik oluşturma, kimlik ve yaş doğrulama, iş eşleştirme, eser sözleşmesinin kurulması ve ispatı, ödemelerin lisanslı ödeme kuruluşu aracılığıyla yapılması, yasal yükümlülüklerin yerine getirilmesi.',
      ],
      [
        'Aktarım',
        'Veriler yalnızca işin gerektirdiği ölçüde karşı tarafa (firma / üretici), ödeme kuruluşuna, SMS ve kargo hizmet sağlayıcılarına ve yetkili kamu kurumlarına aktarılır.',
      ],
      ['Saklama süresi', 'Üyelik süresince ve yasal zamanaşımı süreleri boyunca saklanır, ardından silinir veya anonimleştirilir.'],
      ['Haklarınız', 'KVKK madde 11 kapsamındaki başvurularınızı kvkk@imece.example adresine iletebilirsiniz.'],
    ],
  },
  terms: {
    title: 'Platform Kullanım Sözleşmesi',
    version: 'KULLANIM-2026-11',
    sections: [
      ['Taraflar ve konu', 'Bu sözleşme imece platformu ile üye arasında, platformun kullanım koşullarını düzenler.'],
      [
        'Platformun rolü',
        'imece aracı hizmet sağlayıcıdır. İş sözleşmeleri firma ile üretici arasında kurulur; platform bu sözleşmelerin tarafı değildir.',
      ],
      [
        'Bağımsız çalışma',
        'Üreticiler işleri kendi belirledikleri zaman ve yöntemle, bağımsız olarak yapar. Her ilanı kabul veya reddetme hakları vardır.',
      ],
      ['Ücretlendirme', 'Üretici üyelik ücretsizdir. Firmalardan tamamlanan işler üzerinden komisyon alınır.'],
      ['Yasaklar', '18 yaşından küçüklerin çalıştırılması ve sağlığa zararlı işler içeren ilanlar yasaktır.'],
    ],
  },
} as const;

export default function LegalPage({ doc }: { doc: keyof typeof documents }) {
  const d = documents[doc];
  return (
    <article className="narrow wide card legal">
      <h1>{d.title}</h1>
      <p className="muted small">Sürüm: {d.version} · Taslak metin</p>
      {d.sections.map(([heading, body]) => (
        <section key={heading}>
          <h3>{heading}</h3>
          <p>{body}</p>
        </section>
      ))}
    </article>
  );
}
