import type { ReactNode } from 'react'
import UserAvatar from '../user-avatar/user-avatar'
import './styles/index.css'

type UserLabelProps = {
  name: string
  size?: 'sm' | 'md' | 'lg'
  tags?: ReactNode
}

export default function UserLabel({ name, size = 'sm', tags }: UserLabelProps) {
  return (
    <span className="user-label">
      <UserAvatar name={name} size={size} />
      <span className="user-label__name">{name}</span>
      {tags && <span className="user-label__tags">{tags}</span>}
    </span>
  )
}
