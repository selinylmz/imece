import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { imageUrl } from '../images';

/** Kategori görseli yoksa kartta gösterilecek simge (kategori anahtarları veritabanındaki değerlerdir). */
export const categoryIcons: Record<string, string> = {
  'Örgü': '🧶',
  Paketleme: '📦',
  Organizasyon: '🎀',
  Tekstil: '🧵',
  Montaj: '🔩',
  'El sanatı': '✂️',
};

/** İlan kartının üstündeki kapak görseli; görsel yoksa kategori simgeli sade bir alan. */
export function ListingCover({ imageIds, title, category }: { imageIds: string[]; title: string; category: string }) {
  const { t } = useTranslation();
  const cover = imageIds[0];
  return (
    <div className="listing-cover">
      {cover ? (
        <img src={imageUrl(cover)} alt={t('images.cover_alt', { title })} loading="lazy" decoding="async" />
      ) : (
        <span className="cover-placeholder" aria-hidden>
          {categoryIcons[category] ?? '🧺'}
        </span>
      )}
      {imageIds.length > 1 && <span className="cover-count">{t('images.count', { count: imageIds.length })}</span>}
    </div>
  );
}

/** İlan detayındaki galeri: büyük görsel + küçük resimler. Büyük görsele tıklayınca tam boyutu yeni sekmede açılır. */
export function ListingGallery({
  imageIds,
  title,
  credits = {},
}: {
  imageIds: string[];
  title: string;
  credits?: Record<string, { credit: string; sourceUrl: string | null }>;
}) {
  const { t } = useTranslation();
  const [active, setActive] = useState(0);
  if (imageIds.length === 0) return null;
  const current = imageIds[Math.min(active, imageIds.length - 1)];
  const credit = credits[current];

  return (
    <div className="gallery">
      <a href={imageUrl(current)} target="_blank" rel="noreferrer" className="gallery-main">
        <img src={imageUrl(current)} alt={t('images.gallery_alt', { title, n: active + 1 })} />
      </a>
      {credit && (
        <p className="image-credit">
          {t('images.credit')}{' '}
          {credit.sourceUrl ? (
            <a href={credit.sourceUrl} target="_blank" rel="noreferrer">
              {credit.credit}
            </a>
          ) : (
            credit.credit
          )}
        </p>
      )}
      {imageIds.length > 1 && (
        <div className="gallery-thumbs" role="tablist">
          {imageIds.map((id, i) => (
            <button
              key={id}
              type="button"
              role="tab"
              aria-selected={i === active}
              className={i === active ? 'active' : undefined}
              onClick={() => setActive(i)}
              aria-label={t('images.show', { n: i + 1 })}
            >
              <img src={imageUrl(id)} alt="" loading="lazy" />
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
