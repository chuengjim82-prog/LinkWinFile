import { useCallback, useEffect, useState } from 'react'
import { Button, Form, Input, InputNumber, Modal, Progress, Select, Space, Table, message } from 'antd'
import type { TableColumnsType } from 'antd'
import { api, ApiError } from '@/api/request'

interface Bucket {
  id: number
  bucketName?: string
}

interface FileRow {
  id: number
  bucketName?: string
  appName?: string
  areaName?: string
  ownerKey?: string
  ownerId?: number
  fileNameO?: string
  fileSize?: number
  fileType?: string
  fileUrl?: string
  createTime?: string
}

interface Page<T> {
  total: number
  items: T[]
}

interface UploadMeta {
  bucketName: string
  appName: string
  areaName: string
  ownerKey: string
  ownerId: number
}

const DIRECT_LIMIT = 8 * 1024 * 1024
const CHUNK_SIZE = 2 * 1024 * 1024

function formatSize(size?: number) {
  if (size == null) return ''
  if (size < 1024) return `${size} B`
  if (size < 1024 * 1024) return `${(size / 1024).toFixed(1)} KB`
  return `${(size / 1024 / 1024).toFixed(1)} MB`
}

export default function FilesPage() {
  const [loading, setLoading] = useState(false)
  const [buckets, setBuckets] = useState<Bucket[]>([])
  const [bucketId, setBucketId] = useState<number>()
  const [keyword, setKeyword] = useState('')
  const [page, setPage] = useState(1)
  const [size, setSize] = useState(20)
  const [total, setTotal] = useState(0)
  const [rows, setRows] = useState<FileRow[]>([])
  const [open, setOpen] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [percent, setPercent] = useState(0)
  const [file, setFile] = useState<File | null>(null)
  const [form] = Form.useForm<UploadMeta>()

  const load = useCallback(async (nextPage = page, nextSize = size, nextKeyword = keyword, nextBucket = bucketId) => {
    setLoading(true)
    try {
      const query = new URLSearchParams({ page: String(nextPage), size: String(nextSize), keyword: nextKeyword })
      if (nextBucket) query.set('bucketId', String(nextBucket))
      const data = await api<Page<FileRow>>(`/api/file/files?${query}`)
      setRows(data.items)
      setTotal(data.total)
    } catch (error) {
      message.error(error instanceof ApiError ? error.message : '加载文件失败')
    } finally {
      setLoading(false)
    }
  }, [bucketId, keyword, page, size])

  useEffect(() => {
    void api<Bucket[]>('/api/file/buckets/list').then(setBuckets).catch(() => setBuckets([]))
  }, [])

  useEffect(() => {
    void load()
  }, [load])

  async function uploadDirect(meta: UploadMeta, selected: File) {
    const body = new FormData()
    body.append('bucketName', meta.bucketName)
    body.append('appName', meta.appName)
    body.append('areaName', meta.areaName)
    body.append('ownerKey', meta.ownerKey)
    body.append('ownerId', String(meta.ownerId))
    body.append('file', selected)
    setPercent(40)
    await api('/api/file/files/upload', { method: 'POST', body })
    setPercent(100)
  }

  async function uploadChunked(meta: UploadMeta, selected: File) {
    const initiated = await api<{ sessionKey: string; chunkSize: number; totalChunks: number }>(
      '/api/file/uploads/initiate',
      {
        method: 'POST',
        body: JSON.stringify({
          ...meta,
          fileName: selected.name,
          fileSize: selected.size,
          fileType: selected.type,
          chunkSize: CHUNK_SIZE
        })
      }
    )
    try {
      for (let index = 0; index < initiated.totalChunks; index += 1) {
        const start = index * initiated.chunkSize
        const body = new FormData()
        body.append('sessionKey', initiated.sessionKey)
        body.append('partNumber', String(index + 1))
        body.append('chunk', selected.slice(start, start + initiated.chunkSize), selected.name)
        await api('/api/file/uploads/chunk', { method: 'POST', body })
        setPercent(Math.round(((index + 1) / initiated.totalChunks) * 100))
      }
      await api('/api/file/uploads/complete', {
        method: 'POST',
        body: JSON.stringify({ sessionKey: initiated.sessionKey })
      })
    } catch (error) {
      await api('/api/file/uploads/abort', {
        method: 'POST',
        body: JSON.stringify({ sessionKey: initiated.sessionKey })
      }).catch(() => undefined)
      throw error
    }
  }

  async function submit() {
    const values = await form.validateFields()
    if (!file) {
      message.warning('请选择文件')
      return
    }
    setUploading(true)
    setPercent(0)
    try {
      if (file.size > DIRECT_LIMIT) await uploadChunked(values, file)
      else await uploadDirect(values, file)
      message.success('上传完成')
      setOpen(false)
      setFile(null)
      await load()
    } catch (error) {
      message.error(error instanceof ApiError ? error.message : '上传失败')
    } finally {
      setUploading(false)
    }
  }

  function remove(row: FileRow) {
    Modal.confirm({
      title: '删除文件',
      content: `删除「${row.fileNameO}」的存储内容，并标记记录为已删除。`,
      okText: '删除',
      okButtonProps: { danger: true },
      onOk: async () => {
        await api(`/api/file/files/${row.id}/delete`, {
          method: 'POST',
          body: JSON.stringify({ deleterNic: '文件服务' })
        })
        message.success('已删除')
        await load()
      }
    })
  }

  async function download(row: FileRow) {
    const response = await fetch(`/api/file/files/${row.id}/content`)
    if (!response.ok) {
      message.error('下载失败')
      return
    }
    const blob = await response.blob()
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = row.fileNameO || 'file'
    link.click()
    URL.revokeObjectURL(url)
  }

  const columns: TableColumnsType<FileRow> = [
    { title: '原文件名', dataIndex: 'fileNameO', ellipsis: true },
    { title: '存储桶', dataIndex: 'bucketName', width: 140 },
    { title: '应用', dataIndex: 'appName', width: 120 },
    { title: '区域', dataIndex: 'areaName', width: 100 },
    { title: '归属', dataIndex: 'ownerKey', width: 120 },
    { title: '大小', dataIndex: 'fileSize', width: 100, render: formatSize },
    {
      title: '创建时间',
      dataIndex: 'createTime',
      width: 180,
      render: (value?: string) => (value ? new Date(value).toLocaleString('zh-CN') : '')
    },
    {
      title: '操作',
      width: 220,
      render: (_, row) => (
        <Space>
          <Button type="link" onClick={() => void download(row)}>下载</Button>
          <Button
            type="link"
            disabled={!row.fileUrl}
            onClick={() => {
              if (!row.fileUrl) return
              void navigator.clipboard.writeText(row.fileUrl)
              message.success('已复制访问地址')
            }}
          >
            复制地址
          </Button>
          <Button type="link" danger onClick={() => remove(row)}>删除</Button>
        </Space>
      )
    }
  ]

  return (
    <>
      <div style={{ display: 'flex', gap: 8, padding: 12, background: 'var(--app-surface)', flexWrap: 'wrap' }}>
        <Select
          allowClear
          placeholder="全部存储桶"
          style={{ width: 200 }}
          value={bucketId}
          options={buckets.map((item) => ({ value: item.id, label: item.bucketName }))}
          onChange={(value) => {
            setBucketId(value)
            setPage(1)
          }}
        />
        <Input.Search
          allowClear
          placeholder="文件名、应用、归属或存储桶"
          style={{ width: 320 }}
          onSearch={(value) => {
            setKeyword(value)
            setPage(1)
          }}
        />
        <Button type="primary" onClick={() => { setPercent(0); setFile(null); setOpen(true) }}>上传文件</Button>
      </div>
      <Table
        rowKey="id"
        loading={loading}
        columns={columns}
        dataSource={rows}
        scroll={{ x: 1100 }}
        pagination={{
          current: page,
          pageSize: size,
          total,
          showSizeChanger: true,
          onChange: (nextPage, nextSize) => {
            setPage(nextPage)
            setSize(nextSize)
          }
        }}
      />
      <Modal
        title="上传文件"
        open={open}
        confirmLoading={uploading}
        onCancel={() => { if (!uploading) setOpen(false) }}
        onOk={() => void submit()}
        destroyOnHidden
      >
        <Form form={form} layout="vertical" initialValues={{ appName: 'LinkWin', areaName: 'default', ownerKey: 'file', ownerId: 1 }}>
          <Form.Item name="bucketName" label="存储桶" rules={[{ required: true, message: '请选择存储桶' }]}>
            <Select options={buckets.map((item) => ({ value: item.bucketName, label: item.bucketName }))} />
          </Form.Item>
          <Form.Item name="appName" label="应用" rules={[{ required: true, max: 100 }]}><Input /></Form.Item>
          <Form.Item name="areaName" label="区域" rules={[{ required: true, max: 50 }]}><Input /></Form.Item>
          <Form.Item name="ownerKey" label="归属键" rules={[{ required: true, max: 100 }]}><Input /></Form.Item>
          <Form.Item name="ownerId" label="归属编号" rules={[{ required: true, type: 'number', min: 1 }]}>
            <InputNumber style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item label="文件" required>
            <input
              type="file"
              onChange={(event) => setFile(event.target.files?.[0] ?? null)}
            />
          </Form.Item>
          {uploading && <Progress percent={percent} />}
        </Form>
      </Modal>
    </>
  )
}
