import { Navigate, Route, Routes } from 'react-router-dom'
import { Shell } from '@/layouts/Shell'
import BucketsPage from '@/pages/BucketsPage'
import FilesPage from '@/pages/FilesPage'

export function App() {
  return (
    <Shell>
      <Routes>
        <Route path="/" element={<Navigate to="/buckets" replace />} />
        <Route path="/buckets" element={<BucketsPage />} />
        <Route path="/files" element={<FilesPage />} />
        <Route path="*" element={<Navigate to="/buckets" replace />} />
      </Routes>
    </Shell>
  )
}
