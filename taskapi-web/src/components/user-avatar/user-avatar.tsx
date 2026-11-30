import { useTranslation } from 'react-i18next'
import { useAvatarUrl } from '../../context/avatar'
import './styles/index.css'

type UserAvatarProps = {
  name: string
  size?: 'sm' | 'md' | 'lg' | 'xl'
  className?: string
}

// Büyük harf kuralı dile göre: Türkçede "i" -> "İ", İngilizcede "I".
function getInitials(name: string, language: string) {
  return name.trim().slice(0, 2).toLocaleUpperCase(language)
}

/** Profil resmi varsa resim, yoksa baş harfler. */
export default function UserAvatar({ name, size = 'md', className }: UserAvatarProps) {
  const { i18n } = useTranslation()
  const src = useAvatarUrl(name)

  return (
    <span
      aria-hidden="true"
      className={'user-avatar user-avatar--' + size + (src ? ' user-avatar--image' : '') + (className ? ' ' + className : '')}
    >
      {src ? <img src={src} alt="" /> : getInitials(name, i18n.resolvedLanguage ?? 'tr')}
    </span>
  )
}
