import { useEffect, useRef, useState, type ChangeEvent, type DragEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { errorMessage } from '../api/client';
import { fileApi } from '../api/endpoints';
import { ACCEPTED_TYPES, imageUrl, MAX_IMAGES, prepareImage, UnsupportedImageError } from '../images';

type Item = {
  key: string;
  /** Sunucudaki kimlik; yükleme bitene kadar boş. */
  id?: string;
  /** Önizleme: yeni seçilen dosya için tarayıcıdaki geçici adres, mevcut görsel için sunucu adresi. */
  src: string;
  progress: number;
  error?: string;
};

let seq = 0;
const fromIds = (ids: string[]): Item[] => ids.map((id) => ({ key: id, id, src: imageUrl(id), progress: 1 }));

/**
 * İlan görseli seçici. Görseller seçildiği anda küçültülüp yüklenir; form kaydedilirken yalnızca kimlikleri gönderilir.
 * Böylece büyük bir formun gönderimi tek bir yavaş istekte takılmaz ve her görselin ilerlemesi ayrı görünür.
 * İlk görsel kapaktır; "Kapak yap" ile sıra değiştirilebilir.
 */
export default function ImagePicker({
  initialIds = [],
  onChange,
  onBusyChange,
}: {
  initialIds?: string[];
  onChange: (ids: string[]) => void;
  onBusyChange?: (busy: boolean) => void;
}) {
  const { t } = useTranslation();
  const [items, setItems] = useState<Item[]>(() => fromIds(initialIds));
  const [dragging, setDragging] = useState(false);
  const input = useRef<HTMLInputElement>(null);

  const busy = items.some((i) => !i.id && !i.error);
  useEffect(() => onBusyChange?.(busy), [busy, onBusyChange]);
  const ids = items.filter((i) => i.id).map((i) => i.id!).join(',');
  useEffect(() => onChange(ids ? ids.split(',') : []), [ids, onChange]);

  // Tarayıcıdaki geçici önizleme adreslerini sayfadan çıkınca bırak.
  const objectUrls = useRef(new Set<string>());
  useEffect(() => () => objectUrls.current.forEach((u) => URL.revokeObjectURL(u)), []);

  const update = (key: string, patch: Partial<Item>) =>
    setItems((all) => all.map((i) => (i.key === key ? { ...i, ...patch } : i)));

  async function upload(file: File, key: string) {
    try {
      const prepared = await prepareImage(file);
      const { id } = await fileApi.uploadListingImage(prepared, (p) => update(key, { progress: p }));
      update(key, { id, progress: 1 });
    } catch (err) {
      update(key, { error: err instanceof UnsupportedImageError ? t('images.unsupported') : errorMessage(err) });
    }
  }

  function add(files: FileList | null) {
    if (!files?.length) return;
    const room = MAX_IMAGES - items.filter((i) => !i.error).length;
    const chosen = Array.from(files).slice(0, Math.max(0, room));
    const added = chosen.map((file) => {
      const src = URL.createObjectURL(file);
      objectUrls.current.add(src);
      return { key: `new-${++seq}`, src, progress: 0, file };
    });
    setItems((all) => [...all, ...added.map(({ file: _f, ...item }) => item)]);
    added.forEach(({ file, key }) => upload(file, key));
  }

  function remove(key: string) {
    setItems((all) => all.filter((i) => i.key !== key));
  }

  function makeCover(key: string) {
    setItems((all) => [...all.filter((i) => i.key === key), ...all.filter((i) => i.key !== key)]);
  }

  const onDrop = (e: DragEvent) => {
    e.preventDefault();
    setDragging(false);
    add(e.dataTransfer.files);
  };

  const full = items.filter((i) => !i.error).length >= MAX_IMAGES;

  return (
    <div className="image-picker">
      <ul className="thumbs">
        {items.map((item, index) => (
          <li key={item.key} className={item.error ? 'failed' : undefined}>
            <img src={item.src} alt={t('images.preview_alt', { n: index + 1 })} />
            {index === 0 && item.id && <span className="cover-badge">{t('images.cover')}</span>}
            {!item.id && !item.error && (
              <div className="uploading" aria-live="polite">
                <span style={{ width: `${Math.round(item.progress * 100)}%` }} />
                <small>{t('images.uploading')}</small>
              </div>
            )}
            {item.error && <div className="thumb-error">{item.error}</div>}
            <div className="thumb-actions">
              {index > 0 && item.id && (
                <button type="button" className="secondary small" onClick={() => makeCover(item.key)}>
                  {t('images.make_cover')}
                </button>
              )}
              <button type="button" className="secondary small" onClick={() => remove(item.key)}
                aria-label={t('images.remove')} title={t('images.remove')}>
                ×
              </button>
            </div>
          </li>
        ))}
        {!full && (
          <li>
            <button
              type="button"
              className={`add-image${dragging ? ' dragging' : ''}`}
              onClick={() => input.current?.click()}
              onDragOver={(e) => {
                e.preventDefault();
                setDragging(true);
              }}
              onDragLeave={() => setDragging(false)}
              onDrop={onDrop}
            >
              <span aria-hidden>＋</span>
              {t('images.add')}
            </button>
          </li>
        )}
      </ul>
      <input
        ref={input}
        type="file"
        accept={ACCEPTED_TYPES}
        multiple
        hidden
        onChange={(e: ChangeEvent<HTMLInputElement>) => {
          add(e.target.files);
          e.target.value = ''; // aynı dosya tekrar seçilebilsin
        }}
      />
      <small className="muted">{t('images.hint', { max: MAX_IMAGES })}</small>
    </div>
  );
}
