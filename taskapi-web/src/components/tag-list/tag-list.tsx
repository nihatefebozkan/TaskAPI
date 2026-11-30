import { Tag } from 'antd'
import './styles/index.css'

type TagListProps = {
  items: { key: string | number; label: string; color?: string }[]
  emptyText: string
}

export default function TagList({ items, emptyText }: TagListProps) {
  if (items.length === 0) {
    return <span className="tag-list__empty">{emptyText}</span>
  }

  return (
    <span className="tag-list">
      {items.map(item => <Tag key={item.key} color={item.color}>{item.label}</Tag>)}
    </span>
  )
}
