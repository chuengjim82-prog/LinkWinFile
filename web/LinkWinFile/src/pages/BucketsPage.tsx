import { useCallback, useEffect, useState } from 'react'
import { Button, Form, Input, Modal, Space, Table, message } from 'antd'
import type { TableColumnsType } from 'antd'
import { api, ApiError } from '@/api/request'

interface Bucket {
  id: number
  bucketName?: string
  bindDomain?: string
  createTime?: string
}

interface Page<T> {
  total: number
  items: T[]
}

export default function BucketsPage() {
  const [loading, setLoading] = useState(false)
  const [keyword, setKeyword] = useState('')
  const [page, setPage] = useState(1)
  const [size, setSize] = useState(20)
  const [total, setTotal] = useState(0)
  const [rows, setRows] = useState<Bucket[]>([])
  const [open, setOpen] = useState(false)
  const [saving, setSaving] = useState(false)
  const [editing, setEditing] = useState<Bucket | null>(null)
  const [form] = Form.useForm<{ bucketName: string; bindDomain: string }>()

  const load = useCallback(async (nextPage = page, nextSize = size, nextKeyword = keyword) => {
    setLoading(true)
    try {
      const query = new URLSearchParams({
        page: String(nextPage),
        size: String(nextSize),
        keyword: nextKeyword
      })
      const data = await api<Page<Bucket>>(`/api/file/buckets?${query}`)
      setRows(data.items)
      setTotal(data.total)
    } catch (error) {
      message.error(error instanceof ApiError ? error.message : '加载存储桶失败')
    } finally {
      setLoading(false)
    }
  }, [keyword, page, size])

  useEffect(() => {
    void load()
  }, [load])

  function openCreate() {
    setEditing(null)
    form.setFieldsValue({ bucketName: '', bindDomain: '' })
    setOpen(true)
  }

  function openEdit(row: Bucket) {
    setEditing(row)
    form.setFieldsValue({ bucketName: row.bucketName ?? '', bindDomain: row.bindDomain ?? '' })
    setOpen(true)
  }

  async function save() {
    const values = await form.validateFields()
    setSaving(true)
    try {
      if (editing) {
        await api(`/api/file/buckets/${editing.id}`, { method: 'PUT', body: JSON.stringify(values) })
      } else {
        await api('/api/file/buckets', { method: 'POST', body: JSON.stringify(values) })
      }
      setOpen(false)
      message.success(editing ? '已保存' : '已创建')
      await load()
    } catch (error) {
      message.error(error instanceof ApiError ? error.message : '保存失败')
    } finally {
      setSaving(false)
    }
  }

  function remove(row: Bucket, purge: boolean) {
    Modal.confirm({
      title: purge ? '物理删除存储桶' : '停用存储桶',
      content: purge ? `将从数据库删除「${row.bucketName}」。桶内仍有文件时会拒绝。` : `将标记「${row.bucketName}」为已删除。`,
      okText: purge ? '删除' : '停用',
      okButtonProps: { danger: true },
      onOk: async () => {
        await api(`/api/file/buckets/${row.id}${purge ? '/purge' : ''}`, { method: 'DELETE' })
        message.success(purge ? '已删除' : '已停用')
        await load()
      }
    })
  }

  const columns: TableColumnsType<Bucket> = [
    { title: 'ID', dataIndex: 'id', width: 80 },
    { title: '存储桶名称', dataIndex: 'bucketName', ellipsis: true },
    { title: '绑定域名', dataIndex: 'bindDomain', ellipsis: true },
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
          <Button type="link" onClick={() => openEdit(row)}>编辑</Button>
          <Button type="link" onClick={() => remove(row, false)}>停用</Button>
          <Button type="link" danger onClick={() => remove(row, true)}>删除</Button>
        </Space>
      )
    }
  ]

  return (
    <>
      <div style={{ display: 'flex', gap: 8, padding: 12, background: 'var(--app-surface)' }}>
        <Input.Search
          allowClear
          placeholder="存储桶名称或绑定域名"
          style={{ width: 320 }}
          onSearch={(value) => {
            setKeyword(value)
            setPage(1)
          }}
        />
        <Button type="primary" onClick={openCreate}>添加存储桶</Button>
      </div>
      <Table
        rowKey="id"
        loading={loading}
        columns={columns}
        dataSource={rows}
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
        title={editing ? '编辑存储桶' : '添加存储桶'}
        open={open}
        confirmLoading={saving}
        onCancel={() => setOpen(false)}
        onOk={() => void save()}
        destroyOnHidden
      >
        <Form form={form} layout="vertical">
          <Form.Item name="bucketName" label="存储桶名称" rules={[{ required: true, min: 2, max: 50, message: '长度为 2 到 50 个字符' }]}>
            <Input />
          </Form.Item>
          <Form.Item name="bindDomain" label="绑定域名" rules={[{ required: true, max: 100, message: '请填写绑定域名' }]}>
            <Input placeholder="例如 files.example.com" />
          </Form.Item>
        </Form>
      </Modal>
    </>
  )
}
