import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import dayjs from 'dayjs'
import 'dayjs/locale/tr'
import 'dayjs/locale/en'
import tr from './tr'
import en from './en'

export const languages = [
    { value: 'tr', label: 'Türkçe' },
    { value: 'en', label: 'English' },
] as const

const languageKey = 'language'

// Seçilen dil tarayıcıda saklanır; sayfa yenilense de korunur.
function readLanguage() {
    try {
        return localStorage.getItem(languageKey) === 'en' ? 'en' : 'tr'
    } catch {
        return 'tr'
    }
}

void i18n.use(initReactI18next).init({
    lng: readLanguage(),
    fallbackLng: 'tr',
    supportedLngs: ['tr', 'en'],

    interpolation: {
        escapeValue: false,
    },

    resources: {
        tr: { translation: tr },
        en: { translation: en },
    },
})

// Tarih seçicilerin dili (ay/gün adları, haftanın ilk günü) uygulama diliyle aynı kalır.
// Dinleyici init'ten önce bağlanmadığı için ilk dil burada ayrıca verilir.
dayjs.locale(i18n.resolvedLanguage ?? 'tr')
i18n.on('languageChanged', language => {
    dayjs.locale(language === 'en' ? 'en' : 'tr')

    try {
        localStorage.setItem(languageKey, language)
    } catch {
        // Depolama engellenmişse dil yalnız bu oturumda geçerli olur.
    }
})

export default i18n