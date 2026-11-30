import { useEffect, useRef, useState } from 'react'
import { LogoutOutlined, SearchOutlined, UserAddOutlined, UserDeleteOutlined } from '@ant-design/icons'
import { Button, Popconfirm, Select, Space, Spin, Table, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { useTranslation } from 'react-i18next'
import type { ProjectItem, ProjectMember } from '../../types/project'
import { useSessionCheck } from '../../context/use-session-check'
import { formatDate } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'
import {
  addProjectMember, getProjectMembers, leaveProject, removeProjectMember, searchProjectUsers, transferProjectManager,
} from '../../utils/projects'
import { Dialog, NoticeStack, UserLabel } from '../../components'
import './styles/index.css'

type ProjectMembersProps = {
  project: ProjectItem
  onClose: () => void
  onChanged: () => void
  /** true: proje ayarları sekmesinin içinde, pencere olmadan çizilir. */
  embedded?: boolean
}

export default function ProjectMembers({ project, onClose, onChanged, embedded = false }: ProjectMembersProps) {
  const { t, i18n } = useTranslation()
  const sessionLost = useSessionCheck()
  const [members, setMembers] = useState<ProjectMember[]>([])
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [options, setOptions] = useState<ProjectMember[]>([])
  const [searching, setSearching] = useState(false)
  const searchTimer = useRef<number | null>(null)
  const searchController = useRef<AbortController | null>(null)
  const [found, setFound] = useState<ProjectMember | null>(null)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [successKey, setSuccessKey] = useState<string | null>(null)
  const mounted = useRef(false)
  const actionRunning = useRef(false)

  const language = i18n.resolvedLanguage ?? 'tr'
  const blocked = loading || busy

  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    async function load() {
      setLoading(true)

      try {
        const result = await getProjectMembers(project.id, controller.signal)
        if (active) setMembers(result)
      } catch (error) {
        if (!active) return

        if (sessionLost()) return

        setMembers([])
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
  }, [project.id, sessionLost])

  async function runAction(action: () => Promise<void>) {
    if (actionRunning.current) return

    actionRunning.current = true
    setBusy(true)
    setErrorKey(null)
    setSuccessKey(null)

    try {
      await action()
    } catch (error) {
      if (!mounted.current) return

      if (sessionLost()) return

      setErrorKey(getErrorKey(error, 'errors.projectsChanged'))
    } finally {
      actionRunning.current = false
      if (mounted.current) setBusy(false)
    }
  }

  // Yazdıkça (300 ms bekleyerek) sunucuda adla arar; en az 2 karakter.
  function searchUsers(text: string) {
    if (searchTimer.current !== null) window.clearTimeout(searchTimer.current)
    searchController.current?.abort()

    const search = text.trim()
    if (search.length < 2) {
      setOptions([])
      setSearching(false)
      return
    }

    setSearching(true)
    searchTimer.current = window.setTimeout(() => {
      const controller = new AbortController()
      searchController.current = controller

      searchProjectUsers(project.id, search, controller.signal)
        .then(result => { if (mounted.current) setOptions(result) })
        .catch(() => { if (mounted.current && !controller.signal.aborted) setOptions([]) })
        .finally(() => { if (mounted.current && !controller.signal.aborted) setSearching(false) })
    }, 300)
  }

  function addMember() {
    if (!found) return

    return runAction(async () => {
      const result = await addProjectMember(project.id, found.userId)
      if (!mounted.current) return

      setMembers(result)
      setFound(null)
      setOptions([])
      setSuccessKey('projects.memberAdded')
    })
  }

  function transfer(member: ProjectMember) {
    return runAction(async () => {
      await transferProjectManager(project.id, member.userId)
      if (!mounted.current) return

      onChanged()
      // Ayarlar içinde yönetici devredilince pencere açık kalır; pano yetkileri yeniden yüklenir.
      if (!embedded) onClose()
    })
  }

  // Yönetici üyeyi çıkarır: üyenin görevleri atanmamışa döner, adaylıkları silinir.
  function remove(member: ProjectMember) {
    return runAction(async () => {
      const result = await removeProjectMember(project.id, member.userId)
      if (!mounted.current) return

      setMembers(result)
      setSuccessKey('projects.memberRemoved')
      onChanged()
    })
  }

  function leave() {
    return runAction(async () => {
      await leaveProject(project.id)
      if (!mounted.current) return

      onChanged()
      onClose()
    })
  }

  const columns: TableColumnsType<ProjectMember> = [
    {
      key: 'username',
      title: t('username'),
      render: (_, member) => (
        <UserLabel
          name={member.username}
          tags={member.isManager && <Tag color="gold">{t('projects.managerTag')}</Tag>}
        />
      ),
    },
    {
      key: 'addedAt',
      title: t('projects.addedAt'),
      render: (_, member) => member.addedAt ? formatDate(member.addedAt, language) : '—',
    },
    ...(project.canManage && !project.isClosed ? [{
      key: 'actions',
      title: t('taskUi.actions'),
      render: (_: unknown, member: ProjectMember) => member.isManager ? null : (
        <Space size={6} wrap>
          <Popconfirm
            title={t('projects.confirmTransfer')}
            okText={t('projects.transfer')}
            cancelText={t('taskUi.cancel')}
            disabled={blocked}
            onConfirm={() => { void transfer(member) }}
          >
            <Button size="small" disabled={blocked}>{t('projects.transfer')}</Button>
          </Popconfirm>
          <Popconfirm
            title={t('projects.confirmRemoveMember', { name: member.username })}
            description={t('projects.removeMemberHint')}
            okText={t('projects.removeMember')}
            okButtonProps={{ danger: true }}
            cancelText={t('taskUi.cancel')}
            disabled={blocked}
            onConfirm={() => { void remove(member) }}
          >
            <Button size="small" danger icon={<UserDeleteOutlined />} disabled={blocked}>
              {t('projects.removeMember')}
            </Button>
          </Popconfirm>
        </Space>
      ),
    }] : []),
  ]

  const content = (
    <>
      <NoticeStack
        inset
        notices={[
          errorKey && { type: 'error', title: t(errorKey) },
          successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
        ]}
      />

      {project.canManage && (
        <div className="project-members__add">
          <div className="project-members__add-title">{t('projects.addUser')}</div>

          <div className="project-members__add-row">
            <Select<number>
              showSearch
              allowClear
              className="project-members__user-search"
              aria-label={t('projects.searchUser')}
              placeholder={t('projects.searchUser')}
              suffixIcon={<SearchOutlined />}
              disabled={blocked}
              filterOption={false}
              value={found?.userId}
              notFoundContent={searching ? <Spin size="small" /> : t('projects.noUserFound')}
              options={options.map(user => ({
                value: user.userId,
                label: <UserLabel name={user.username} />,
              }))}
              onSearch={searchUsers}
              onChange={value => setFound(options.find(user => user.userId === value) ?? null)}
            />

            <Button type="primary" icon={<UserAddOutlined />} disabled={blocked || !found} onClick={() => { void addMember() }}>
              {t('projects.add')}
            </Button>
          </div>
        </div>
      )}

      <Table<ProjectMember>
        rowKey="userId"
        size="middle"
        columns={columns}
        dataSource={members}
        loading={loading}
        pagination={false}
        scroll={{ x: true }}
      />

      {project.isMember && (
        <div className="project-members__footer">
          <Popconfirm
            title={t('projects.confirmLeave')}
            okText={t('projects.leave')}
            cancelText={t('taskUi.cancel')}
            disabled={blocked}
            onConfirm={() => { void leave() }}
          >
            <Button danger icon={<LogoutOutlined />} disabled={blocked}>{t('projects.leave')}</Button>
          </Popconfirm>
        </div>
      )}
    </>
  )

  if (embedded) return <div className="project-members">{content}</div>

  return (
    <Dialog
      open
      busy={busy}
      width={720}
      title={t('projects.membersOf')}
      description={project.name ?? undefined}
      footer={null}
      onCancel={onClose}
    >
      {content}
    </Dialog>
  )
}
