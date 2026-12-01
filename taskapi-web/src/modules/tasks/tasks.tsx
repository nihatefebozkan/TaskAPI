import { useEffect, useMemo, useRef, useState } from 'react'
import {
    ArrowLeftOutlined, CalendarOutlined, DeleteOutlined, FlagOutlined, FolderOpenOutlined, PlusOutlined,
    ReloadOutlined, SettingOutlined, TeamOutlined, UserOutlined,
} from '@ant-design/icons'
import { Alert, App, Button, Form, Tabs } from 'antd'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate, useParams } from 'react-router'
import { ApiError } from '../../utils/api'
import { useProjectChanges } from '../../context/notifications-context'
import { useSessionCheck } from '../../context/use-session-check'
import { useHotkeys } from '../../context/use-hotkeys'
import { queryNumber, useQueryState } from '../../context/use-query-state'
import { TaskPriorities, TaskStates } from '../../types/task'
import { ProjectPermissions } from '../../types/project'
import type { ProjectColumn, ProjectItem, ProjectMember } from '../../types/project'
import type { TaskFilters, TaskInput, TaskItem, TaskState } from '../../types/task'
import { getProject, getProjectColumns, getProjectMembers } from '../../utils/projects'
import { getLabels, setTaskLabels } from '../../utils/labels'
import type { ProjectLabel } from '../../types/comment'
import { dayEndToApi, dayStartToApi, formatDate, formatDay, parseDate, toLocalDay } from '../../utils/date'
import { createTask, deleteTask, getTask, getTasks, releaseTask, takeTask, taskCode, updateTask } from '../../utils/tasks'
import { getErrorKey as toErrorKey } from '../../utils/errors'
import { taskPriorityKeys, taskStateKeys } from '../../common/task-labels'
import { useCurrentUser } from '../../context/current-user'
import type { FilterValues } from '../../components/filter/filter'
import { Dialog, EmptyState, Filter, MemberList, NoticeStack, Page, StatBar, TaskAttachments, TaskBoard, TaskComments, TaskDetail, TaskForm, TaskSubTasks } from '../../components'
import type { StatItem } from '../../components'
import DeletedTasks from './deleted-tasks'
import ProjectSettings from '../projects/project-settings'
import ProjectMembers from '../projects/project-members'
import ProjectContributions from '../projects/project-contributions'
import ProjectSummaryView from './project-summary'
import ProjectSources from './project-sources'
import SourceUpdateNotice from './source-update-notice'
import TaskCommits from './task-commits'
import './styles/index.css'

type TasksPageProps = {
    onSessionExpired: () => void
}

type View = 'create' | 'edit' | 'details' | null

// Panoda sunucuya gitmeden uygulanan süzgeçler.
type BoardView = {
    search?: string
    assignee?: 'me' | 'unassigned' | number
}

// Görev ekranında eşzamanlı değişiklik (CONFLICT) "görev değişti" olarak anlatılır.
function getErrorKey(error: unknown) {
    return toErrorKey(error, 'errors.taskChanged')
}

const dateFilterFields = [
    'startDateFrom', 'startDateTo', 'dueDateFrom', 'dueDateTo',
] as const

// Adresteki durum/öncelik değeri (0 geçerli) sayıya çevrilir.
function queryIndex(value: string | undefined) {
    const number = Number(value)
    return value !== undefined && value !== '' && Number.isInteger(number) && number >= 0 ? number : undefined
}

function queryAssignee(value: string | undefined): BoardView['assignee'] {
    if (value === 'me' || value === 'unassigned') return value
    return queryNumber(value)
}

// Detay penceresi panodan açıldıysa kapatmak tarayıcıda bir adım geri gider.
type DetailHistoryState = { fromBoard?: boolean } | null

export default function TasksPage({ onSessionExpired }: TasksPageProps) {
    const sessionLost = useSessionCheck(onSessionExpired)
    const { t, i18n } = useTranslation()
    const { modal } = App.useApp()
    const projectId = Number(useParams().projectId)
    const navigate = useNavigate()
    const location = useLocation()
    // Süzgeçler, arama ve açık görev (?task=) adreste tutulur: yenileme, Geri ve paylaşılan bağlantı aynı ekranı açar.
    const [query, setQuery] = useQueryState()
    const taskParam = queryNumber(query.task)

    const [editorForm] = Form.useForm<TaskInput>()
    const [tasks, setTasks] = useState<TaskItem[]>([])
    const [project, setProject] = useState<ProjectItem | null>(null)
    const [members, setMembers] = useState<ProjectMember[]>([])
    const [columns, setColumns] = useState<ProjectColumn[]>([])
    const [labels, setLabels] = useState<ProjectLabel[]>([])
    const labelFilter = queryNumber(query.label)
    // Proje sayfası sekmesi: Özet | Üyeler | Pano (adreste ?view=).
    const pageView = query.view === 'summary' || query.view === 'members' || query.view === 'sources' ? query.view : 'board'
    const boardView: BoardView = { search: query.q, assignee: queryAssignee(query.assignee) }
    const filterValues = {
        search: query.q,
        assignee: boardView.assignee,
        label: labelFilter,
        state: queryIndex(query.state),
        priority: queryIndex(query.priority),
        startDateFrom: query.startDateFrom,
        startDateTo: query.startDateTo,
        dueDateFrom: query.dueDateFrom,
        dueDateTo: query.dueDateTo,
    }
    // Sunucu süzgeci yalnız ilgili adres değerleri değişince yeniden kurulur (aramada istek gitmez).
    const filters = useMemo<TaskFilters>(() => {
        const next: TaskFilters = {
            state: queryIndex(query.state) as TaskFilters['state'],
            priority: queryIndex(query.priority) as TaskFilters['priority'],
        }
        const dates = {
            startDateFrom: query.startDateFrom,
            startDateTo: query.startDateTo,
            dueDateFrom: query.dueDateFrom,
            dueDateTo: query.dueDateTo,
        }

        for (const field of dateFilterFields) {
            const date = dates[field]
            if (!date) continue

            const time = field.endsWith('To') ? '23:59:59.999' : '00:00:00.000'
            const parsed = new Date(`${date}T${time}`)
            if (!Number.isNaN(parsed.getTime())) next[field] = parsed.toISOString()
        }

        return next
    }, [query.state, query.priority, query.startDateFrom, query.startDateTo, query.dueDateFrom, query.dueDateTo])
    const currentUser = useCurrentUser()
    const currentUsername = currentUser?.username ?? null
    const [loading, setLoading] = useState(true)
    const [busy, setBusy] = useState(false)
    const [reload, setReload] = useState(0)
    // Güncellemeyi aldım işaretlenince kaynak sekmesi ve proje uyarısı birlikte yenilenir.
    const [sourceKey, setSourceKey] = useState(0)
    const [view, setView] = useState<View>(null)
    const [selected, setSelected] = useState<TaskItem | null>(null)
    const [errorKey, setErrorKey] = useState<string | null>(null)
    const [editorErrorKey, setEditorErrorKey] = useState<string | null>(null)
    const [successKey, setSuccessKey] = useState<string | null>(null)
    const mounted = useRef(false)
    const actionRunning = useRef(false)

    const language = i18n.resolvedLanguage ?? 'tr'
    const blocked = loading || busy

    // Pano kısayolları: n = yeni görev, r = yenile ("/" ve "?" uygulama genelinde).
    useHotkeys({
        n: () => { if (!blocked && project && !project.isClosed) openCreate() },
        r: () => { if (!blocked) setReload(current => current + 1) },
    })
    const stateOptions = taskStateKeys.map((key, value) => ({ value, label: t(key) }))
    const priorityOptions = taskPriorityKeys.map((key, value) => ({ value, label: t(key) }))
    const [deletedOpen, setDeletedOpen] = useState(false)
    const [settingsOpen, setSettingsOpen] = useState(false)
    const canEditCompleted = project?.myPermissions.includes(ProjectPermissions.EditCompletedTask) === true
    const canManageDeleted = project?.myPermissions.includes(ProjectPermissions.ManageDeletedTasks) === true
    const completedLocked = view === 'edit' && selected?.state === TaskStates.Completed && !canEditCompleted
    const memberOptions = members.map(member => ({ value: member.userId, label: member.username }))
    const memberNames = Object.fromEntries(members.map(member => [member.userId, member.username]))
    const canSelectCandidates = project?.myPermissions.includes(ProjectPermissions.SelectCandidates) === true
    const assigneeOptions = project?.canManage ? memberOptions : undefined
    const candidateOptions = project?.canManage || (view === 'create' && canSelectCandidates)
        ? memberOptions
        : undefined

    useEffect(() => {
        mounted.current = true
        return () => { mounted.current = false }
    }, [])

    // Adresteki ?task= değişince (kart tıklaması, Geri/İleri, paylaşılan bağlantı) detay yüklenir.
    const openTaskRef = useRef<(id: number, mode: 'edit' | 'details') => Promise<void>>(async () => {})
    useEffect(() => { openTaskRef.current = openTask })
    useEffect(() => {
        if (taskParam !== undefined) void openTaskRef.current(taskParam, 'details')
    }, [taskParam])

    useEffect(() => {
        const controller = new AbortController()
        let active = true

        async function load() {
            setLoading(true)
            setErrorKey(null)

            try {
                if (!Number.isInteger(projectId) || projectId <= 0) throw new RangeError()

                const currentProject = await getProject(projectId)
                const [result, projectMembers, projectColumns, projectLabels] = await Promise.all([
                    getTasks(projectId, filters, controller.signal),
                    getProjectMembers(projectId, controller.signal),
                    getProjectColumns(projectId, controller.signal),
                    getLabels(projectId, controller.signal).catch(() => [] as ProjectLabel[]),
                ])
                if (!active) return

                setProject(currentProject)
                setColumns(projectColumns)
                setLabels(projectLabels)
                setMembers(projectMembers)
                setTasks(result)
            } catch (error) {
                if (!active) return

                if (sessionLost()) return

                setTasks([])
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
    }, [projectId, filters, reload, sessionLost])

    // Başka biri bu projede değişiklik yapınca pano kendiliğinden yenilenir.
    useProjectChanges(projectId, () => setReload(current => current + 1))

    async function runAction(action: () => Promise<void>, inEditor = false) {
        if (actionRunning.current) return

        actionRunning.current = true
        setBusy(true)
        setErrorKey(null)
        setEditorErrorKey(null)
        setSuccessKey(null)

        try {
            await action()
        } catch (error) {
            if (!mounted.current) return

            if (sessionLost()) return

            if (inEditor) setEditorErrorKey(getErrorKey(error))
            else setErrorKey(getErrorKey(error))
        } finally {
            actionRunning.current = false
            if (mounted.current) setBusy(false)
        }
    }

    function applyFilters(values: FilterValues) {
        // Arama ve kişi süzmesi yüklü görevlere anında uygulanır; diğerleri sunucu süzgecini değiştirir.
        setSuccessKey(null)
        setQuery({
            q: String(values.search ?? '').trim(),
            assignee: values.assignee,
            label: values.label,
            state: values.state,
            priority: values.priority,
            ...Object.fromEntries(dateFilterFields.map(field => [field, values[field]])),
        })
    }

    function clearFilters() {
        setSuccessKey(null)
        setQuery(Object.fromEntries(
            ['q', 'assignee', 'label', 'state', 'priority', ...dateFilterFields].map(key => [key, undefined]),
        ))
    }

    function showDetails(id: number) {
        if (id === taskParam) return
        setQuery({ task: id }, { push: true, state: { fromBoard: true } })
    }

    function closeDetails() {
        if ((location.state as DetailHistoryState)?.fromBoard) navigate(-1)
        else setQuery({ task: undefined })
    }

    function openCreate() {
        editorForm.resetFields()
        editorForm.setFieldsValue({
            state: TaskStates.Todo,
            priority: TaskPriorities.Medium,
        })

        setSelected(null)
        setEditorErrorKey(null)
        setErrorKey(null)
        setSuccessKey(null)
        setView('create')
    }

    function openTask(id: number, mode: 'edit' | 'details') {
        return runAction(async () => {
            let task: TaskItem
            try {
                task = await getTask(id)
            } catch (error) {
                // Olmayan ya da erişilemeyen görev bağlantısı: hata gösterilir, adres temizlenir.
                if (mode === 'details' && mounted.current) setQuery({ task: undefined })
                throw error
            }
            if (!mounted.current) return

            setSelected(task)

            if (mode === 'edit') {
                editorForm.resetFields()
                editorForm.setFieldsValue({
                    title: task.title ?? '',
                    description: task.description ?? '',
                    startDate: toLocalDay(task.startDate),
                    dueDate: toLocalDay(task.dueDate),
                    state: task.state,
                    priority: task.priority,
                    assigneeId: task.assigneeId,
                    candidateIds: task.candidateIds,
                })
            }

            setView(mode)
        })
    }

    // Açık alt görevi olan görev tamamlanmadan önce onay istenir (#15).
    function openSubTasks(task: TaskItem | null | undefined) {
        if (!task) return 0
        return Math.max(0, (task.subTaskCount ?? 0) - (task.subTaskDoneCount ?? 0))
    }

    function confirmComplete(task: TaskItem | null | undefined, proceed: () => void) {
        const open = openSubTasks(task)
        if (!task || task.state === TaskStates.Completed || open === 0) {
            proceed()
            return
        }
        modal.confirm({
            title: t('subtasks.completeConfirmTitle'),
            content: t('subtasks.completeConfirm', { count: open }),
            okText: t('subtasks.completeConfirmOk'),
            cancelText: t('taskUi.cancel'),
            onOk: proceed,
        })
    }

    function saveTask(values: TaskInput) {
        if (selected && values.state === TaskStates.Completed) {
            confirmComplete(selected, () => { void persistTask(values) })
            return
        }
        void persistTask(values)
    }

    function persistTask(values: TaskInput) {
        return runAction(async () => {
            const input: TaskInput = {
                ...values,
                startDate: dayStartToApi(values.startDate, {
                    original: selected?.startDate,
                    min: project ? parseDate(project.startDate) : undefined,
                }),
                dueDate: dayEndToApi(values.dueDate, {
                    original: selected?.dueDate,
                    max: project ? parseDate(project.endDate) : undefined,
                }),
                assigneeId: values.assigneeId ?? null,
                candidateIds: values.candidateIds ?? [],
            }

            if (selected) await updateTask(selected.id, input)
            else await createTask(projectId, input)

            if (!mounted.current) return

            setSuccessKey(selected ? 'taskUi.updated' : 'taskUi.created')
            setView(null)
            setReload((current) => current + 1)
        }, true)
    }

    function removeTask(id: number) {
        return runAction(async () => {
            const deleted = await deleteTask(id)
            if (deleted !== true) throw new ApiError(502, 'INVALID_RESPONSE')
            if (!mounted.current) return

            setSuccessKey('taskUi.deleted')
            setReload((current) => current + 1)
        })
    }
    function canMove(task: TaskItem, state: TaskState) {
        if (!task.canEdit) return false

        const hasCandidates = task.assigneeId === null && task.candidateIds.length > 0
        return !hasCandidates || state === TaskStates.Todo
    }

    function lockReason(task: TaskItem) {
        const waitsForCandidate = task.canEdit && task.assigneeId === null && task.candidateIds.length > 0
        return waitsForCandidate ? t('taskUi.candidateLocked') : null
    }

    // Durum menüsünden gelen istek: o türün ilk sütununa taşınır.
    function moveTaskToState(id: number, state: TaskState) {
        const column = columns.find(item => item.kind === state)
        if (column) moveTask(id, column)
    }

    function moveTask(id: number, column: ProjectColumn) {
        const task = tasks.find(item => item.id === id)
        if (!task || task.columnId === column.id || actionRunning.current) return

        if (column.kind === TaskStates.Completed) confirmComplete(task, () => applyMove(task, column))
        else applyMove(task, column)
    }

    function applyMove(task: TaskItem, column: ProjectColumn) {
        const id = task.id

        const state = column.kind
        const previous = tasks
        setTasks(current => current.map(item => item.id === id ? { ...item, state, columnId: column.id } : item))

        void runAction(async () => {
            try {
                const updated = await updateTask(id, {
                    title: task.title ?? '',
                    description: task.description ?? '',
                    startDate: task.startDate,
                    dueDate: task.dueDate,
                    state,
                    columnId: column.id,
                    priority: task.priority,
                    assigneeId: task.assigneeId,
                    candidateIds: task.candidateIds,
                })
                if (!mounted.current) return

                setTasks(current => current.map(item => item.id === id ? updated : item))
            } catch (error) {
                if (mounted.current) setTasks(previous)
                throw error
            }
        })
    }
    // Detaydan etiket değişikliği: pano anında güncellenir, sunucu yanıtı kesinleştirir.
    function changeLabels(id: number, labelIds: number[]) {
        const previous = tasks
        setTasks(current => current.map(item => item.id === id ? { ...item, labelIds } : item))

        void runAction(async () => {
            try {
                const saved = await setTaskLabels(id, labelIds)
                if (!mounted.current) return
                setTasks(current => current.map(item => item.id === id ? { ...item, labelIds: saved } : item))
            } catch (error) {
                if (mounted.current) setTasks(previous)
                throw error
            }
        })
    }

    function changeAssignment(id: number, action: 'take' | 'release') {
        return runAction(async () => {
            if (action === 'take') await takeTask(id)
            else await releaseTask(id)

            if (!mounted.current) return

            setSuccessKey(action === 'take' ? 'taskUi.taken' : 'taskUi.released')
            setReload((current) => current + 1)
        })
    }

    // Detay penceresi panodaki güncel görevi gösterir; durum değişince ya da yenilenince birlikte güncellenir.
    const detailTask = selected ? tasks.find(task => task.id === selected.id) ?? selected : null
    const searchText = boardView.search?.toLocaleLowerCase(language) ?? ''
    // "T-3", "t3", "#3" ya da "3" yazılırsa o numaralı görev de bulunur (T-30 değil).
    const searchNumber = /^(?:t-?|#)?(\d+)$/i.exec(searchText.trim())?.[1]
    const visibleTasks = tasks.filter(task => {
        if (searchText) {
            const haystack = ((task.title ?? '') + ' ' + (task.description ?? '')).toLocaleLowerCase(language)
            const numberMatch = searchNumber !== undefined && task.number === Number(searchNumber)
            if (!numberMatch && !haystack.includes(searchText)) return false
        }

        if (boardView.assignee === 'me') {
            const mine = currentUsername !== null && task.assigneeUsername === currentUsername
            // Bana özel: atandığım ya da aday olduğum görevler (tamamlananlar dahil).
            const myCandidacy = currentUser !== null && task.candidateIds.includes(currentUser.id)
            if (!mine && !myCandidacy) return false
        }
        if (boardView.assignee === 'unassigned' && task.assigneeId !== null) return false
        if (typeof boardView.assignee === 'number' && task.assigneeId !== boardView.assignee) return false
        if (labelFilter !== undefined && !(task.labelIds ?? []).includes(labelFilter)) return false

        return true
    })
    const assigneeFilterOptions = [
        // Bana atanan ya da adayı olup üstüne alabileceğim görevler.
        { value: 'me', label: t('taskUi.assignedToMe') },
        { value: 'unassigned', label: t('taskUi.unassigned') },
        ...memberOptions,
    ]

    const projectFacts: StatItem[] = project ? [
        { key: 'manager', icon: <UserOutlined />, label: t('projects.manager'), value: project.managerUsername },
        {
            key: 'members',
            icon: <TeamOutlined />,
            label: t('projects.members'),
            value: members.length,
            details: {
                title: t('projects.membersOf') + ' · ' + members.length,
                content: <MemberList members={members} />,
            },
        },
        {
            key: 'startDate',
            icon: <CalendarOutlined />,
            label: t('projects.startDate'),
            value: formatDay(project.startDate, language),
        },
        {
            key: 'endDate',
            icon: <FlagOutlined />,
            label: t('projects.endDate'),
            value: formatDay(project.endDate, language),
        },
    ] : []

    // Proje açılamadıysa boş pano yerine nedenini ve çıkış yolunu gösteren ekran.
    if (!project && !loading && errorKey) {
        const missing = errorKey === 'errors.projectNotFound' || errorKey === 'errors.notFound'
            || errorKey === 'errors.badRequest'

        return (
            <Page
                title={t(missing ? 'projects.notFoundTitle' : 'projects.loadFailedTitle')}
                breadcrumb={<Link to="/projects">{t('projects.title')}</Link>}
            >
                <EmptyState
                    bordered
                    icon={<FolderOpenOutlined />}
                    title={t(missing ? 'projects.notFoundHint' : errorKey)}
                    action={
                        <>
                            <Button type="primary" icon={<ArrowLeftOutlined />} onClick={() => navigate('/projects')}>
                                {t('projects.backToProjects')}
                            </Button>
                            {!missing && (
                                <Button icon={<ReloadOutlined />} onClick={() => setReload(current => current + 1)}>
                                    {t('taskUi.refresh')}
                                </Button>
                            )}
                        </>
                    }
                />
            </Page>
        )
    }

    return (
        <Page
            title={project?.name ?? '…'}
            breadcrumb={
                <>
                    <Link to="/projects">{t('projects.title')}</Link>
                    {' / '}
                    {project?.name ?? '…'}
                </>
            }
            actions={
                <>
                    <Button
                        icon={<ReloadOutlined />}
                        disabled={blocked}
                        onClick={() => setReload(current => current + 1)}
                    >
                        {t('taskUi.refresh')}
                    </Button>

                    {project?.canManage && (
                        <Button icon={<SettingOutlined />} disabled={blocked} onClick={() => setSettingsOpen(true)}>
                            {t('projects.settings')}
                        </Button>
                    )}

                    {canManageDeleted && (
                        <Button icon={<DeleteOutlined />} disabled={blocked} onClick={() => setDeletedOpen(true)}>
                            {t('taskUi.deletedTasks')}
                        </Button>
                    )}

                    {!project?.isClosed && (
                        <Button type="primary" icon={<PlusOutlined />} disabled={blocked || !project} onClick={openCreate}>
                            {t('taskUi.newTask')}
                        </Button>
                    )}
                </>
            }
        >
            <StatBar items={projectFacts} />

            {/* Kapalı proje salt okunurdur; yönetici ayarlardan yeniden açar (elle kapatıldıysa) ya da bitişi uzatır. */}
            {project?.isClosed && (
                <Alert
                    type="warning"
                    showIcon
                    title={t('projects.closedTitle')}
                    description={project.closedAt
                        ? t(project.canManage ? 'projects.closedManuallyManagerHint' : 'projects.closedManuallyMemberHint')
                        : t(project.canManage ? 'projects.closedManagerHint' : 'projects.closedMemberHint')}
                    action={project.canManage && (
                        <Button size="small" onClick={() => setSettingsOpen(true)}>
                            {t(project.closedAt ? 'projects.reopen' : 'projects.extend')}
                        </Button>
                    )}
                />
            )}

            {project && (
                <SourceUpdateNotice
                    projectId={project.id}
                    reloadKey={reload + sourceKey}
                    onOpenSources={() => setQuery({ view: 'sources', task: undefined })}
                    onAcknowledged={() => setSourceKey(current => current + 1)}
                />
            )}

            <Tabs
                className="tasks__view-tabs"
                activeKey={pageView}
                onChange={key => setQuery({ view: key === 'board' ? undefined : key })}
                items={[
                    { key: 'summary', label: t('projectSummary.tab') },
                    ...(project && !project.isPersonal ? [{ key: 'members', label: t('projects.members') }] : []),
                    { key: 'board', label: t('projectSummary.board') },
                    { key: 'sources', label: t('sources.tab') },
                ]}
            />

            <NoticeStack
                notices={[
                    errorKey && { type: 'error', title: t(errorKey) },
                    successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
                ]}
            />

            {pageView === 'summary' && project && (
                <ProjectSummaryView
                    projectId={project.id}
                    reloadKey={reload}
                    onOpenTask={id => showDetails(id)}
                />
            )}

            {pageView === 'members' && project && !project.isPersonal && (
                <>
                    <ProjectMembers
                        embedded
                        project={project}
                        onClose={() => navigate('/projects')}
                        onChanged={() => setReload(current => current + 1)}
                    />
                    <ProjectContributions projectId={project.id} reloadKey={reload} onOpenTask={id => showDetails(id)} />
                </>
            )}

            {pageView === 'sources' && project && (
                <ProjectSources
                    projectId={project.id}
                    isClosed={project.isClosed}
                    reloadKey={reload + sourceKey}
                    onAcknowledged={() => setSourceKey(current => current + 1)}
                />
            )}

            {pageView === 'board' && (<>
            <Filter
                module="tasks"
                options={{
                    state: stateOptions,
                    priority: priorityOptions,
                    assignee: assigneeFilterOptions,
                    label: labels.map(label => ({ value: label.id, label: label.name })),
                }}
                disabled={busy}
                initialValues={filterValues}
                onApply={applyFilters}
                onClear={clearFilters}
            />

            <TaskBoard
                columns={columns}
                tasks={visibleTasks}
                loading={loading}
                disabled={blocked}
                formatDueDate={(value) => formatDay(value, language)}
                memberNames={memberNames}
                labels={labels}
                canManage={project?.canManage === true}
                onDetails={showDetails}
                onEdit={(id) => { void openTask(id, 'edit') }}
                onDelete={removeTask}
                onTake={(id) => { void changeAssignment(id, 'take') }}
                onRelease={(id) => { void changeAssignment(id, 'release') }}
                canMove={canMove}
                lockReason={lockReason}
                onCreate={project && !project.isClosed ? openCreate : undefined}
                onMove={moveTask}
            />
            </>)}

            <Dialog
                open={view === 'create' || view === 'edit'}
                forceRender
                busy={busy}
                width={640}
                title={t(view === 'edit' ? 'taskUi.editTask' : 'taskUi.newTask')}
                description={view === 'edit' && selected ? taskCode(selected.number) + ' · ' + (selected.title ?? '') : project?.name ?? undefined}
                okText={t('taskUi.save')}
                cancelText={t('taskUi.cancel')}
                onOk={() => editorForm.submit()}
                onCancel={() => setView(null)}
            >
                <NoticeStack
                    inset
                    notices={[
                        editorErrorKey && { type: 'error', title: t(editorErrorKey) },
                        completedLocked && { type: 'info', title: t('taskUi.completedLocked') },
                    ]}
                />

                <TaskForm
                    form={editorForm}
                    disabled={busy}
                    showState={view === 'edit'}
                    locked={completedLocked}
                    stateOptions={stateOptions}
                    priorityOptions={priorityOptions}
                    assigneeOptions={assigneeOptions}
                    candidateOptions={candidateOptions}
                    projectStart={project ? parseDate(project.startDate) : undefined}
                    projectEnd={project ? parseDate(project.endDate) : undefined}
                    onFinish={saveTask}
                />
            </Dialog>

            <Dialog
                open={view === 'details' && detailTask !== null && detailTask.id === taskParam}
                width={1080}
                busy={busy}
                title={detailTask ? (project?.name ?? '') + ' / #' + detailTask.id : t('taskUi.details')}
                footer={null}
                onCancel={closeDetails}
            >
                {detailTask && (
                    <TaskDetail
                        task={detailTask}
                        busy={busy}
                        formatDate={value => formatDate(value, language)}
                        memberNames={memberNames}
                        releaseLabel={project?.canManage ? 'taskUi.unassign' : 'taskUi.release'}
                        canMove={canMove}
                        onMove={state => moveTaskToState(detailTask.id, state)}
                        columns={columns}
                        onMoveColumn={column => moveTask(detailTask.id, column)}
                        labels={labels}
                        onLabelsChange={ids => changeLabels(detailTask.id, ids)}
                        sections={
                            <>
                                <TaskSubTasks
                                    taskId={detailTask.id}
                                    canEdit={detailTask.canEdit}
                                    reloadKey={reload}
                                />
                                <TaskAttachments
                                    taskId={detailTask.id}
                                    readOnly={project?.isClosed === true}
                                    formatDate={value => formatDate(value, language)}
                                    reloadKey={reload}
                                />
                            </>
                        }
                        comments={
                            <TaskComments
                                taskId={detailTask.id}
                                readOnly={project?.isClosed === true}
                                formatDate={value => formatDate(value, language)}
                                reloadKey={reload}
                            />
                        }
                        extra={<TaskCommits taskId={detailTask.id} taskNumber={detailTask.number} reloadKey={reload} />}
                        onEdit={() => {
                            // Düzenleyiciye geçerken adres temizlenir; kapanınca pano kalır.
                            setQuery({ task: undefined })
                            void openTask(detailTask.id, 'edit')
                        }}
                        onDelete={() => {
                            closeDetails()
                            void removeTask(detailTask.id)
                        }}
                        onTake={() => { void changeAssignment(detailTask.id, 'take') }}
                        onRelease={() => { void changeAssignment(detailTask.id, 'release') }}
                    />
                )}
            </Dialog>

            {deletedOpen && (
                <DeletedTasks
                    projectId={projectId}
                    readOnly={project?.isClosed === true}
                    onClose={() => setDeletedOpen(false)}
                    onRestored={() => setReload(current => current + 1)}
                />
            )}

            {settingsOpen && project && (
                <ProjectSettings
                    project={project}
                    onClose={() => setSettingsOpen(false)}
                    onChanged={() => setReload(current => current + 1)}
                />
            )}
        </Page>
    )
}