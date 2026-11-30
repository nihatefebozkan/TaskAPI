import { useState } from 'react'
import { Modal } from 'antd'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { focusPageSearch, useHotkeys } from '../../context/use-hotkeys'
import './styles/index.css'

const groups = [
  {
    title: 'shortcuts.general',
    items: [
      { keys: ['?'], label: 'shortcuts.help' },
      { keys: ['/'], label: 'shortcuts.search' },
      { keys: ['Esc'], label: 'shortcuts.close' },
    ],
  },
  {
    title: 'shortcuts.navigation',
    items: [
      { keys: ['g', 'd'], label: 'shortcuts.goDashboard' },
      { keys: ['g', 'p'], label: 'shortcuts.goProjects' },
      { keys: ['g', 'h'], label: 'shortcuts.goProfile' },
    ],
  },
  {
    title: 'shortcuts.pages',
    items: [
      { keys: ['n'], label: 'shortcuts.newItem' },
      { keys: ['r'], label: 'shortcuts.refresh' },
    ],
  },
]

/** Uygulama geneli kısayollar ve "?" ile açılan yardım penceresi. */
export default function KeyboardShortcuts() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)

  useHotkeys({
    '?': () => setOpen(true),
    '/': focusPageSearch,
    'g d': () => { void navigate('/dashboard') },
    'g p': () => { void navigate('/projects') },
    'g h': () => { void navigate('/profile') },
  })

  return (
    <Modal open={open} title={t('shortcuts.title')} footer={null} onCancel={() => setOpen(false)} width={460}>
      <div className="keyboard-shortcuts">
        {groups.map(group => (
          <section key={group.title}>
            <h3 className="keyboard-shortcuts__group">{t(group.title)}</h3>
            <dl className="keyboard-shortcuts__list">
              {group.items.map(item => (
                <div key={item.label} className="keyboard-shortcuts__row">
                  <dt>{t(item.label)}</dt>
                  <dd>
                    {item.keys.map((key, index) => (
                      <span key={key + index}>
                        {index > 0 && <span className="keyboard-shortcuts__then">{t('shortcuts.then')}</span>}
                        <kbd>{key}</kbd>
                      </span>
                    ))}
                  </dd>
                </div>
              ))}
            </dl>
          </section>
        ))}
      </div>
    </Modal>
  )
}
