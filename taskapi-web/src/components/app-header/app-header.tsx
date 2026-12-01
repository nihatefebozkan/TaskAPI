import LanguageSelect from '../language-select/language-select'
import ThemeSelect from '../theme-select/theme-select'
import './styles/index.css'

export default function AppHeader() {
  return (
    <header className="app-header">
      <ThemeSelect />
      <LanguageSelect />
    </header>
  )
}
