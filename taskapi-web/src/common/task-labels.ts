// Görev durumu ve önceliğinin çeviri anahtarları; dizin, TaskStates / TaskPriorities değeridir.
// Pano, kart, detay, form ve filtre aynı listeyi kullanır.
export const taskStateKeys = ['taskUi.todo', 'taskUi.inProgress', 'taskUi.completed'] as const
export const taskPriorityKeys = ['taskUi.low', 'taskUi.medium', 'taskUi.high'] as const

// Öncelik etiketlerinin AntD renk adları (detay penceresi).
export const taskPriorityTagColors = ['blue', 'gold', 'red'] as const
