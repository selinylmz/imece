import { useTranslation } from 'react-i18next';
import { languages } from '../i18n';

/** TR / EN düğmesi. Seçim tarayıcıda saklanır; sayfadaki bütün metinler anında değişir. */
export default function LanguageSwitcher() {
  const { i18n } = useTranslation();
  return (
    <div className="lang-switch" role="group" aria-label="Dil / Language">
      {languages.map((l) => (
        <button
          key={l.code}
          type="button"
          lang={l.code}
          title={l.name}
          aria-pressed={i18n.language === l.code}
          className={i18n.language === l.code ? 'on' : ''}
          onClick={() => i18n.changeLanguage(l.code)}
        >
          {l.label}
        </button>
      ))}
    </div>
  );
}
