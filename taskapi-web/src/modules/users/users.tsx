import { useEffect, useMemo, useState } from 'react'
import type { HTMLAttributes } from 'react'
import { CrownOutlined, EllipsisOutlined, ReloadOutlined } from '@ant-design/icons'
import { App, Button, Dropdown, Table, Tag } from 'antd'
import type { MenuProps, TableColumnsType, TableProps } from 'antd'
import { useTranslation } from 'react-i18next'
import { usePermissions } from '../../context/permissions-context'
import type { RoleSummary, UserFilters, UserItem } from '../../types/user'
import { useSessionCheck } from '../../context/use-session-check'
import { pickQuery, queryNumber, useQueryState } from '../../context/use-query-state'
import { formatDate } from '../../utils/date'
import { getErrorKey, isForbidden } from '../../utils/errors'
import { getUsers } from '../../utils/users'
import { setAdmin } from '../../utils/roles'
import { useCurrentUsername } from '../../context/current-user'
import { EmptyState, Filter, NoticeStack, Page, Panel, TagList, UserLabel } from '../../components'
import { roleLabel } from '../../common/role-labels'
import { AdminRoleId } from '../../types/role'
import UserDetail from './user-detail'
import './styles/index.css'

type FilterValues = {
  username?: string
  roleId?: number
  createdFrom?: string
  createdTo?: string
}

const sortKeys = ['username', 'createdAt'] as const
const sortOrders = ['ascend', 'descend'] as const
const pageSizes = ['10', '20', '50'] as const

type RowProps = HTMLAttributes<HTMLTableRowElement> & { menu?: MenuProps }

/** Tablo satırı: sağ tıkta satırın menüsü (… düğmesiyle aynı) açılır. */
function ContextRow({ menu, ...props }: RowProps) {
  if (!menu) return <tr {...props} />

  return (
    <Dropdown menu={menu} trigger={['contextMenu']}>
      <tr {...props} />
    </Dropdown>
  )
}

export default function UsersPage() {
  const { t, i18n } = useTranslation()
  const sessionLost = useSessionCheck()
  const { permissions, refresh } = usePermissions()
  const { modal, message } = App.useApp()
  const currentUsername = useCurrentUsername()
  const [users, setUsers] = useState<UserItem[]>([])
  const [knownRoles, setKnownRoles] = useState<RoleSummary[]>([])
  const [loading, setLoading] = useState(true)
  const [reload, setReload] = useState(0)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [selectedId, setSelectedId] = useState<number | null>(null)

  const language = i18n.resolvedLanguage ?? 'tr'
  const [query, setQuery] = useQueryState()
  const sortKey = pickQuery(query.sort, sortKeys, 'createdAt')
  const sortOrder = pickQuery(query.order, sortOrders, sortKey === 'createdAt' ? 'descend' : 'ascend')
  const page = queryNumber(query.page) ?? 1
  const pageSize = pickQuery(query.size, pageSizes, '10')

  // Sunucu süzgeci adresten türetilir; yenileme ve Geri aynı listeyi getirir.
  const filters = useMemo<UserFilters>(() => {
    try {
      return {
        username: query.username || undefined,
        roleId: queryNumber(query.roleId),
        createdFrom: query.createdFrom ? new Date(`${query.createdFrom}T00:00:00.000`).toISOString() : undefined,
        createdTo: query.createdTo ? new Date(`${query.createdTo}T23:59:59.999`).toISOString() : undefined,
      }
    } catch {
      return {}
    }
  }, [query.username, query.roleId, query.createdFrom, query.createdTo])

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    async function load() {
      setLoading(true)
      setErrorKey(null)

      try {
        const result = await getUsers(filters, controller.signal)
        if (!active) return

        setUsers(result)
        setKnownRoles(current => {
          const roles = new Map(current.map(role => [role.id, role]))

          for (const user of result) {
            for (const role of user.roles) roles.set(role.id, role)
          }

          return [...roles.values()].sort((left, right) => left.id - right.id)
        })
      } catch (error) {
        if (!active) return

        if (sessionLost()) return

        if (isForbidden(error)) refresh()

        setUsers([])
        setErrorKey(getErrorKey(error))
      } finally {
        if (active) setLoading(false)
      }
    }

    void load()

    return () => {
      active = false
      controller.abort()
    }
  }, [filters, reload, sessionLost, refresh])

  function applyFilters(values: FilterValues) {
    setQuery({
      username: String(values.username ?? '').trim(),
      roleId: values.roleId,
      createdFrom: values.createdFrom,
      createdTo: values.createdTo,
      page: undefined,
    })
  }

  const handleTableChange: TableProps<UserItem>['onChange'] = (pagination, _filters, sorter) => {
    const active = Array.isArray(sorter) ? sorter[0] : sorter
    const key = active?.order ? String(active.columnKey) : undefined

    setQuery({
      sort: key,
      order: key ? active.order : undefined,
      page: pagination.current && pagination.current > 1 ? pagination.current : undefined,
      size: pagination.pageSize && pagination.pageSize !== 10 ? pagination.pageSize : undefined,
    })
  }

  // Admin yetkisini yalnız ana admin verir/alır; ana admin ve kendi hesabı değiştirilemez.
  const canChangeAdmin = permissions?.isMainAdmin === true

  function adminLocked(user: UserItem) {
    return !canChangeAdmin || user.isMainAdmin || user.username === currentUsername
  }

  function confirmAdminChange(user: UserItem) {
    if (adminLocked(user)) return
    const next = !user.isAdmin

    modal.confirm({
      title: t(next ? 'roles.makeAdmin' : 'roles.revokeAdmin'),
      content: t(next ? 'roles.confirmMakeAdmin' : 'roles.confirmRevokeAdmin', { name: user.username }),
      okText: t(next ? 'roles.makeAdmin' : 'roles.revokeAdmin'),
      okButtonProps: { danger: !next },
      cancelText: t('taskUi.cancel'),
      async onOk() {
        try {
          await setAdmin(user.id, next)
          void message.success(t(next ? 'roles.adminGranted' : 'roles.adminRevoked'))
          setReload(current => current + 1)
        } catch (error) {
          if (sessionLost()) return
          if (isForbidden(error)) refresh()
          setErrorKey(getErrorKey(error, 'errors.userRolesChanged'))
        }
      },
    })
  }

  function rowMenu(user: UserItem): MenuProps {
    return {
      items: [
        {
          key: 'detail',
          label: t('users.detailTitle'),
          onClick: () => setSelectedId(user.id),
        },
        ...(canChangeAdmin ? [
          { type: 'divider' as const },
          {
            key: 'admin',
            icon: <CrownOutlined />,
            danger: user.isAdmin,
            disabled: adminLocked(user),
            label: t(user.isAdmin ? 'roles.revokeAdmin' : 'roles.makeAdmin'),
            onClick: () => confirmAdminChange(user),
          },
        ] : []),
      ],
    }
  }

  // Detay paneli listedeki güncel kullanıcıyı gösterir; rol değişince liste yenilenir, panel de güncellenir.
  const selectedUser = users.find(user => user.id === selectedId) ?? null

  const columns: TableColumnsType<UserItem> = [
    {
      key: 'username',
      title: t('username'),
      sorter: (a, b) => a.username.localeCompare(b.username, language),
      sortOrder: sortKey === 'username' ? sortOrder : null,
      render: (_, user) => (
        <UserLabel
          name={user.username}
          tags={user.isMainAdmin
            ? <Tag color="gold">{t('users.mainAdmin')}</Tag>
            : user.isAdmin && <Tag color="blue">{t('users.admin')}</Tag>}
        />
      ),
    },
    {
      key: 'roles',
      title: t('users.roles'),
      render: (_, user) => (
        <TagList
          items={user.roles
            .filter(role => role.id !== AdminRoleId)
            .map(role => ({ key: role.id, label: roleLabel(role.name, t) }))}
          emptyText={t('users.noRoles')}
        />
      ),
    },
    {
      key: 'createdAt',
      title: t('users.createdAt'),
      sorter: (a, b) => a.createdAt.localeCompare(b.createdAt),
      sortOrder: sortKey === 'createdAt' ? sortOrder : null,
      sortDirections: ['descend', 'ascend'],
      render: (_, user) => formatDate(user.createdAt, language),
    },
    {
      key: 'menu',
      width: 56,
      align: 'right',
      render: (_, user) => (
        <Dropdown menu={rowMenu(user)} trigger={['click']} placement="bottomRight">
          <Button
            type="text"
            icon={<EllipsisOutlined />}
            className="users__menu"
            aria-label={t('users.rowMenu', { name: user.username })}
            onClick={event => event.stopPropagation()}
            onKeyDown={event => event.stopPropagation()}
          />
        </Dropdown>
      ),
    },
  ]

  return (
    <Page
      title={t('users.title')}
      description={loading ? undefined : t('users.count', { count: users.length })}
      actions={
        <Button icon={<ReloadOutlined />} disabled={loading} onClick={() => setReload(current => current + 1)}>
          {t('taskUi.refresh')}
        </Button>
      }
    >
      <NoticeStack notices={[errorKey && { type: 'error', title: t(errorKey) }]} />

      <Filter
        module="users"
        options={{ roleId: knownRoles.map(role => ({ value: role.id, label: roleLabel(role.name, t) })) }}
        initialValues={query}
        onApply={values => applyFilters(values as FilterValues)}
        onClear={() => setQuery({ username: '', roleId: '', createdFrom: '', createdTo: '', page: '' })}
      />

      <Panel flush>
        <Table<UserItem>
          rowKey="id"
          size="middle"
          columns={columns}
          dataSource={users}
          loading={loading}
          scroll={{ x: true }}
          locale={{ emptyText: <EmptyState compact title={t('users.empty')} /> }}
          rowClassName={() => 'users__row'}
          onChange={handleTableChange}
          pagination={{ current: page, pageSize: Number(pageSize), showSizeChanger: true, pageSizeOptions: [10, 20, 50], showTotal: total => t('users.count', { count: total }) }}
          components={{ body: { row: ContextRow } }}
          onRow={user => ({
            onClick: () => setSelectedId(user.id),
            menu: rowMenu(user),
            onKeyDown: event => { if (event.key === 'Enter') setSelectedId(user.id) },
            tabIndex: 0,
            'aria-label': t('users.openDetail', { name: user.username }),
          }) as RowProps}
        />
      </Panel>

      {selectedUser && (
        <UserDetail
          user={selectedUser}
          onClose={() => setSelectedId(null)}
          onChanged={() => setReload(current => current + 1)}
        />
      )}
    </Page>
  )
}
