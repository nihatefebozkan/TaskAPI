import LanguageSelect from '../language-select/language-select'
import './styles/index.css'

export default function AppHeader() {
  return (
    <header className="app-header">
      <LanguageSelect />
    </header>
  )
}
