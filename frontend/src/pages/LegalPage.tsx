import { useTranslation } from 'react-i18next';
import { useSeo } from '../seo';

/**
 * Yasal metinler (dil dosyasında: legal.kvkk, legal.terms). Sürüm kodları backend'deki ConsentVersions ile aynıdır;
 * kullanıcının hangi sürümü onayladığı user_consents tablosuna yazılır.
 * Metinler taslaktır ve yayına alınmadan önce avukat onayından geçmelidir.
 */
const versions = { kvkk: 'KVKK-2026-11', terms: 'KULLANIM-2026-11' } as const;

type Section = { heading: string; body: string };

export default function LegalPage({ doc }: { doc: keyof typeof versions }) {
  const { t } = useTranslation();
  useSeo({ page: doc });
  const sections = t(`legal.${doc}.sections`, { returnObjects: true }) as Section[];

  return (
    <article className="narrow wide card legal">
      <h1>{t(`legal.${doc}.title`)}</h1>
      <p className="muted small">{t('legal.version', { version: versions[doc] })}</p>
      {sections.map((s) => (
        <section key={s.heading}>
          <h3>{s.heading}</h3>
          <p>{s.body}</p>
        </section>
      ))}
    </article>
  );
}
