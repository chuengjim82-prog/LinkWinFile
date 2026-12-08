import { useState, type ReactNode } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Drawer, Layout, Menu } from 'antd'
import { CloudServerOutlined, FileOutlined } from '@ant-design/icons'
import useMediaQuery from '@/components/useMediaQuery'
import mark from '@/assets/lw-mark.png'
import HeaderBar from './HeaderBar'
import styles from './Shell.module.css'

const { Sider, Content } = Layout

const menus = [
  { key: '/buckets', title: '存储桶', icon: <CloudServerOutlined /> },
  { key: '/files', title: '文件', icon: <FileOutlined /> }
]

export function Shell({ children }: { children: ReactNode }) {
  const navigate = useNavigate()
  const location = useLocation()
  const [collapsed, setCollapsed] = useState(false)
  const isMobile = useMediaQuery('(max-width: 767px)')
  const [navOpen, setNavOpen] = useState(false)
  const current = menus.find((item) => location.pathname.startsWith(item.key))
  if (!current && location.pathname !== '/') return <Navigate to="/buckets" replace />

  const navigation = (
    <Menu
      className={styles.menu}
      mode="inline"
      inlineIndent={12}
      inlineCollapsed={!isMobile && collapsed}
      selectedKeys={[current?.key ?? '/buckets']}
      onClick={({ key }) => {
        void navigate(key)
        setNavOpen(false)
      }}
      items={menus.map((item) => ({ key: item.key, icon: item.icon, label: item.title }))}
    />
  )

  return (
    <Layout className={styles.layout}>
      <Layout className={styles.body}>
        {!isMobile && (
          <Sider className={styles.sider} width={220} collapsedWidth={56} collapsed={collapsed} trigger={null}>
            <Link className={styles.siderBrand} to="/buckets" aria-label={collapsed ? '文件服务' : undefined}>
              <img src={mark} alt="" />
              <span>文件服务</span>
            </Link>
            {navigation}
          </Sider>
        )}
        <Layout className={styles.main}>
          <HeaderBar
            mobile={isMobile}
            navigationOpen={navOpen}
            onOpenNavigation={() => setNavOpen(true)}
            collapsed={collapsed}
            onToggleCollapsed={() => setCollapsed((value) => !value)}
            breadcrumb={[{ title: '文件服务' }, { title: current?.title ?? '存储桶' }]}
          />
          <Content className={styles.content}>{children}</Content>
        </Layout>
      </Layout>
      <Drawer
        title="文件服务"
        placement="left"
        size="min(288px, calc(100vw - 32px))"
        open={isMobile && navOpen}
        onClose={() => setNavOpen(false)}
        classNames={{ body: styles.drawerBody }}
      >
        {isMobile && navigation}
      </Drawer>
    </Layout>
  )
}
