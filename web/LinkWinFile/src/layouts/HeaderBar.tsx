import { Breadcrumb, Button } from 'antd'
import { MenuFoldOutlined, MenuOutlined, MenuUnfoldOutlined } from '@ant-design/icons'
import type { BreadcrumbProps } from 'antd'
import ThemeSwitch from '@/components/ThemeSwitch'
import styles from './HeaderBar.module.css'

export default function HeaderBar({
  mobile,
  navigationOpen,
  onOpenNavigation,
  collapsed = false,
  onToggleCollapsed,
  breadcrumb
}: {
  mobile: boolean
  navigationOpen: boolean
  onOpenNavigation: () => void
  collapsed?: boolean
  onToggleCollapsed?: () => void
  breadcrumb?: BreadcrumbProps['items']
}) {
  return (
    <header className={styles.header}>
      <div className={styles.identity}>
        {mobile ? (
          <Button
            type="text"
            icon={<MenuOutlined />}
            onClick={onOpenNavigation}
            className={styles.menuButton}
            aria-label="打开导航菜单"
            aria-expanded={navigationOpen}
          />
        ) : (
          <Button
            type="text"
            icon={collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
            onClick={onToggleCollapsed}
            className={styles.collapseButton}
            aria-label={collapsed ? '展开菜单' : '收起菜单'}
          />
        )}
        {breadcrumb && breadcrumb.length > 0 && (
          <Breadcrumb className={mobile ? styles.breadcrumb : styles.pageCrumb} items={breadcrumb} />
        )}
      </div>
      <div className={styles.actions}>
        <ThemeSwitch compactOnNarrow />
      </div>
    </header>
  )
}
