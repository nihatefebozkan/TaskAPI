import type { ReactNode } from 'react'
import './styles/index.css'

/** İlişkili form alanlarını (ör. başlangıç–bitiş) geniş pencerede yan yana, dar ekranda alt alta dizer. */
export default function FormRow({ children }: { children: ReactNode }) {
  return <div className="form-row">{children}</div>
}
