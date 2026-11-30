import { TeamOutlined } from '@ant-design/icons'
import { Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import EmptyState from '../empty-state/empty-state'
import UserAvatar from '../user-avatar/user-avatar'
import './styles/index.css'

type Member = {
  userId: number
  username: string
  isManager?: boolean
}

export default function MemberList({ members }: { members: Member[] }) {
  const { t } = useTranslation()

  if (members.length === 0) {
    return <EmptyState compact icon={<TeamOutlined />} title={t('projects.noMembers')} />
  }

  // Yönetici her zaman en üstte, diğerleri ada göre.
  const sorted = [...members].sort((a, b) =>
    Number(b.isManager ?? false) - Number(a.isManager ?? false) || a.username.localeCompare(b.username))

  return (
    <ul className="member-list">
      {sorted.map(member => (
        <li key={member.userId} className="member-list__item">
          <UserAvatar name={member.username} size="md" />
          <span className="member-list__name">{member.username}</span>
          {member.isManager && <Tag color="gold">{t('projects.managerTag')}</Tag>}
        </li>
      ))}
    </ul>
  )
}
