// Dosya seçimi ve boyut gösterimi (görev ekleri kullanır).

// Klasör seçiminde atlanan klasörler.
const skippedFolders = new Set(['node_modules', '.git', 'bin', 'obj', 'dist', 'build', '.vs', '.idea'])

export function formatBytes(bytes: number, language: string) {
  const units = ['B', 'KB', 'MB', 'GB']
  let value = bytes
  let unit = 0
  while (value >= 1024 && unit < units.length - 1) {
    value /= 1024
    unit += 1
  }
  return `${value.toLocaleString(language, { maximumFractionDigits: unit === 0 ? 0 : 1 })} ${units[unit]}`
}

/** Seçilen dosya ve klasör içindeki göreli yolu. */
export type SelectedFile = { file: File; path: string }

function skipped(path: string) {
  return path.split('/').slice(0, -1).some(part => skippedFolders.has(part))
}

/** Dosya kutusundan seçilenler (klasör seçiminde göreli yol, tek dosyada dosya adı). */
export function fromFileList(list: FileList): SelectedFile[] {
  return Array.from(list)
    .map(file => ({ file, path: (file.webkitRelativePath || file.name).replace(/\\/g, '/') }))
    .filter(item => !skipped(item.path))
}

/** Sürükle-bırak: klasörler gezilir, yollar korunur. hasFolder: bırakılanlar arasında klasör var mı. */
export async function fromDrop(transfer: DataTransfer): Promise<{ items: SelectedFile[]; hasFolder: boolean }> {
  const entries = Array.from(transfer.items)
    .map(item => item.webkitGetAsEntry?.())
    .filter((entry): entry is FileSystemEntry => !!entry)
  const items: SelectedFile[] = []

  async function walk(entry: FileSystemEntry, prefix: string): Promise<void> {
    const path = prefix ? `${prefix}/${entry.name}` : entry.name
    if (entry.isFile) {
      const file = await new Promise<File>((resolve, reject) => (entry as FileSystemFileEntry).file(resolve, reject))
      if (!skipped(path)) items.push({ file, path })
      return
    }
    if (skippedFolders.has(entry.name)) return

    const reader = (entry as FileSystemDirectoryEntry).createReader()
    // readEntries parça parça döner; boş dönene kadar okunur.
    for (;;) {
      const batch = await new Promise<FileSystemEntry[]>((resolve, reject) => reader.readEntries(resolve, reject))
      if (batch.length === 0) break
      for (const child of batch) await walk(child, path)
    }
  }

  for (const entry of entries) await walk(entry, '')
  return { items, hasFolder: entries.some(entry => entry.isDirectory) }
}
