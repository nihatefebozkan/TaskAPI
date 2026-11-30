import { useEffect, useMemo, useRef, useState } from 'react'
import { CrownOutlined, DeleteOutlined, PlusOutlined, SafetyOutlined, SaveOutlined, TeamOutlined } from '@ant-design/icons'
import { Button, Input, Popconfirm, Segmented, Tag, Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import { usePermissions } from '../../context/permissions-context'
import { AdminRoleId, AppModules, PermissionLevels } from '../../types/role'
import type { PermissionLevel, RoleItem } from '../../types/role'
import { ApiError } from '../../utils/api'
import { useSessionCheck } from '../../context/use-session-check'
import { getErrorKey, isForbidden } from '../../utils/errors'
import { createRole, deleteRole, updateRole } from '../../utils/roles'
import { EmptyState, NoticeStack, Panel } from '../../components'
import { levelHintKeys, levelKeys, moduleKeys, moduleOrder, roleLabel } from '../../common/role-labels'
import './styles/index.css'

type SystemRolesProps = {
  roles: RoleItem[]
  loading: boolean
  onChanged: () => void
}

type Draft = {
  id: number | null
  name: string
  levels: Record<number, PermissionLevel>
}

function getLevel(role: RoleItem, module: number): PermissionLevel {
  return role.permissions.find(item => item.module === module)?.level ?? PermissionLevels.None
}

function toDraft(role: RoleItem | null): Draft {
  return {
    id: role?.id ?? null,
    name: role?.name ?? '',
    levels: Object.fromEntries(moduleOrder.map(module => [module, role ? getLevel(role, module) : PermissionLevels.None])),
  }
}

// Kullanıcılar modülünde Katkı seviyesi yok (kullanıcı yönetimi admin işi).
function levelsFor(module: number) {
  return levelKeys
    .map((key, value) => ({ key, value: value as PermissionLevel }))
    .filter(option => module !== AppModules.Users || option.value <= PermissionLevels.View)
}

/** Sistem rolleri: solda rol listesi, sağda seçili rolün yetkileri (yerinde düzenleme). */
export default function SystemRoles({ roles, loading, onChanged }: SystemRolesProps) {
  const { t } = useTranslation()
  const sessionLost = useSessionCheck()
  const { refresh } = usePermissions()
  const [selectedId, setSelectedId] = useState<number | 'new' | null>(null)
  const [draft, setDraft] = useState<Draft>(toDraft(null))
  const [busy, setBusy] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [successKey, setSuccessKey] = useState<string | null>(null)
  const mounted = useRef(false)

  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])

  // İlk yüklemede ya da seçili rol silinince ilk rol seçilir.
  const effectiveId = selectedId === 'new' || roles.some(role => role.id === selectedId)
    ? selectedId
    : roles[0]?.id ?? null
  const selected = typeof effectiveId === 'number' ? roles.find(role => role.id === effectiveId) ?? null : null
  const isNew = effectiveId === 'new'
  const readOnly = selected?.id === AdminRoleId

  const [draftFor, setDraftFor] = useState<number | 'new' | null>(null)
  if (draftFor !== effectiveId) {
    setDraftFor(effectiveId)
    setDraft(toDraft(isNew ? null : selected))
  }

  const original = useMemo(() => toDraft(isNew ? null : selected), [isNew, selected])
  const dirty = draft.name.trim() !== original.name ||
    moduleOrder.some(module => draft.levels[module] !== original.levels[module])
  const blocked = loading || busy

  async function run(action: () => Promise<void>, conflictKey: string) {
    if (busy) return
    setBusy(true)
    setErrorKey(null)
    setSuccessKey(null)

    try {
      await action()
    } catch (error) {
      if (!mounted.current || sessionLost()) return
      if (isForbidden(error)) refresh()
      setErrorKey(getErrorKey(error, conflictKey))
    } finally {
      if (mounted.current) setBusy(false)
    }
  }

  function save() {
    if (!draft.name.trim()) {
      setErrorKey('roles.nameRequired')
      return
    }

    void run(async () => {
      const input = {
        name: draft.name.trim(),
        permissions: moduleOrder.map(module => ({ module, level: draft.levels[module] ?? PermissionLevels.None })),
      }

      if (isNew) {
        const created = await createRole(input)
        if (!mounted.current) return
        setSelectedId(created.id)
        setSuccessKey('roles.created')
      } else if (selected) {
        await updateRole(selected.id, input)
        if (!mounted.current) return
        setSuccessKey('roles.updated')
      }

      setDraftFor(null)
      onChanged()
    }, 'errors.roleNameExists')
  }

  function remove(role: RoleItem) {
    void run(async () => {
      const deleted = await deleteRole(role.id)
      if (deleted !== true) throw new ApiError(502, 'INVALID_RESPONSE')
      if (!mounted.current) return
      setSelectedId(null)
      setSuccessKey('roles.deleted')
      onChanged()
    }, 'errors.roleChanged')
  }

  const deleteHint = selected
    ? selected.isSystem ? t('roles.systemLocked') : selected.userCount > 0 ? t('roles.inUse', { count: selected.userCount }) : null
    : null

  return (
    <div className="roles-layout">
      <Panel
        flush
        title={t('roles.definitions')}
        extra={
          <Button size="small" type="primary" icon={<PlusOutlined />} disabled={blocked} onClick={() => setSelectedId('new')}>
            {t('roles.newRole')}
          </Button>
        }
      >
        {loading && roles.length === 0 ? (
          <div className="roles-list roles-list--skeleton" aria-busy="true" />
        ) : roles.length === 0 ? (
          <EmptyState compact title={t('roles.empty')} />
        ) : (
          <ul className="roles-list" aria-label={t('roles.definitions')}>
            {isNew && (
              <li>
                <button type="button" className="roles-list__item roles-list__item--active" aria-current="true">
                  <span className="roles-list__icon" aria-hidden="true"><PlusOutlined /></span>
                  <span className="roles-list__name">{draft.name.trim() || t('roles.newRole')}</span>
                </button>
              </li>
            )}
            {roles.map(role => (
              <li key={role.id}>
                <button
                  type="button"
                  className={'roles-list__item' + (role.id === effectiveId ? ' roles-list__item--active' : '')}
                  aria-current={role.id === effectiveId ? 'true' : undefined}
                  onClick={() => setSelectedId(role.id)}
                >
                  <span className="roles-list__icon" aria-hidden="true">
                    {role.id === AdminRoleId ? <CrownOutlined /> : <SafetyOutlined />}
                  </span>
                  <span className="roles-list__name">
                    {roleLabel(role.name, t)}
                    {role.id === AdminRoleId && <Tag>{t('roles.system')}</Tag>}
                  </span>
                  <span className="roles-list__count" title={t('roles.userCountHint', { count: role.userCount })}>
                    <TeamOutlined /> {role.userCount}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </Panel>

      <Panel
        title={isNew ? t('roles.newRole') : selected ? roleLabel(selected.name, t) : t('roles.definitions')}
        description={selected && !isNew ? t('roles.userCountHint', { count: selected.userCount }) : t('roles.definitionsHint')}
        extra={!readOnly && (isNew || selected) && (
          <span className="roles-detail__actions">
            {selected && !isNew && (
              <Popconfirm
                title={t('roles.confirmDelete')}
                okText={t('taskUi.delete')}
                okButtonProps={{ danger: true }}
                cancelText={t('taskUi.cancel')}
                disabled={blocked || deleteHint !== null}
                onConfirm={() => remove(selected)}
              >
                <Tooltip title={deleteHint ?? t('taskUi.delete')}>
                  <Button danger type="text" icon={<DeleteOutlined />} disabled={blocked || deleteHint !== null} aria-label={t('taskUi.delete')} />
                </Tooltip>
              </Popconfirm>
            )}
            <Button disabled={blocked || !dirty} onClick={() => setDraft(original)}>
              {t('roles.discard')}
            </Button>
            <Button type="primary" icon={<SaveOutlined />} disabled={blocked || !dirty} loading={busy} onClick={save}>
              {t('taskUi.save')}
            </Button>
          </span>
        )}
      >
        <NoticeStack
          inset
          notices={[
            errorKey && { type: 'error', title: t(errorKey) },
            successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
            readOnly && { type: 'info', title: t('roles.adminLocked') },
          ]}
        />

        {!selected && !isNew ? (
          <EmptyState compact title={t('roles.selectRole')} />
        ) : (
          <div className="roles-detail">
            <label className="roles-detail__name">
              <span>{t('roles.name')}</span>
              <Input
                value={draft.name}
                maxLength={100}
                disabled={blocked || readOnly || (selected?.isSystem ?? false)}
                onChange={event => setDraft(current => ({ ...current, name: event.target.value }))}
              />
            </label>

            <div className="roles-matrix" role="table" aria-label={t('roles.permissionsTitle')}>
              <div className="roles-matrix__head" role="row">
                <span role="columnheader">{t('roles.module')}</span>
                <span role="columnheader">{t('roles.level')}</span>
              </div>
              {moduleOrder.map(module => {
                const level = draft.levels[module] ?? PermissionLevels.None
                return (
                  <div key={module} className="roles-matrix__row" role="row">
                    <span className="roles-matrix__module" role="rowheader">
                      <strong>{t(moduleKeys[module])}</strong>
                      <span className="roles-matrix__hint">{readOnly ? t('roles.fullAccessHint') : t(levelHintKeys[level])}</span>
                    </span>
                    <span role="cell">
                      {readOnly ? (
                        // Admin rolü bütün modüllerde sınırsızdır; kayıtlı seviyeler yanıltmasın diye gösterilmez.
                        <span className="roles-matrix__level">{t('roles.fullAccess')}</span>
                      ) : (
                        <Segmented<PermissionLevel>
                          value={level}
                          disabled={blocked}
                          options={levelsFor(module).map(option => ({ value: option.value, label: t(option.key) }))}
                          onChange={value => setDraft(current => ({ ...current, levels: { ...current.levels, [module]: value } }))}
                        />
                      )}
                    </span>
                  </div>
                )
              })}
            </div>

          </div>
        )}
      </Panel>
    </div>
  )
}
