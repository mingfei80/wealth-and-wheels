import AccountBalanceIcon from '@mui/icons-material/AccountBalance';
import AccountBalanceWalletIcon from '@mui/icons-material/AccountBalanceWallet';
import BusinessIcon from '@mui/icons-material/Business';
import CalendarMonthIcon from '@mui/icons-material/CalendarMonth';
import CalendarViewMonthIcon from '@mui/icons-material/CalendarViewMonth';
import CallSplitIcon from '@mui/icons-material/CallSplit';
import CategoryIcon from '@mui/icons-material/Category';
import CreditCardIcon from '@mui/icons-material/CreditCard';
import EventNoteIcon from '@mui/icons-material/EventNote';
import HistoryIcon from '@mui/icons-material/History';
import InboxIcon from '@mui/icons-material/Inbox';
import MenuIcon from '@mui/icons-material/Menu';
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong';
import RuleIcon from '@mui/icons-material/Rule';
import SellIcon from '@mui/icons-material/Sell';
import ShowChartIcon from '@mui/icons-material/ShowChart';
import SwapHorizIcon from '@mui/icons-material/SwapHoriz';
import UploadFileIcon from '@mui/icons-material/UploadFile';
import AppBar from '@mui/material/AppBar';
import Badge from '@mui/material/Badge';
import Box from '@mui/material/Box';
import Drawer from '@mui/material/Drawer';
import IconButton from '@mui/material/IconButton';
import List from '@mui/material/List';
import ListItemButton from '@mui/material/ListItemButton';
import ListItemIcon from '@mui/material/ListItemIcon';
import ListItemText from '@mui/material/ListItemText';
import ListSubheader from '@mui/material/ListSubheader';
import Toolbar from '@mui/material/Toolbar';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { NavLink, Outlet } from 'react-router';
import { useDueReminderCount } from '../features/trades/api/useReminders';
import { DatabaseLabel } from './DatabaseLabel';
import { UserMenu } from './UserMenu';

const DRAWER_WIDTH = 220;

const REMINDERS_PATH = '/trades/reminders';

const NAV_SECTIONS = [
  {
    title: 'Trades',
    items: [
      { label: 'Summary', path: '/trades', icon: <ShowChartIcon /> },
      { label: 'Current', path: '/trades/current', icon: <AccountBalanceWalletIcon /> },
      { label: 'Reminders', path: REMINDERS_PATH, icon: <EventNoteIcon /> },
      { label: 'Transactions', path: '/trades/transactions', icon: <SwapHorizIcon /> },
      { label: 'Sales', path: '/trades/sales', icon: <SellIcon /> },
      { label: 'History', path: '/trades/history', icon: <HistoryIcon /> },
      { label: 'Import', path: '/trades/import', icon: <UploadFileIcon /> },
      { label: 'Companies', path: '/trades/companies', icon: <BusinessIcon /> },
      { label: 'Company events', path: '/trades/company-events', icon: <CallSplitIcon /> },
      { label: 'Accounts', path: '/trades/accounts', icon: <AccountBalanceIcon /> },
    ],
  },
  {
    title: 'Expenses',
    items: [
      { label: 'Month', path: '/expenses/month', icon: <CalendarMonthIcon /> },
      { label: 'Year', path: '/expenses/year', icon: <CalendarViewMonthIcon /> },
      { label: 'Payments', path: '/expenses/payments', icon: <ReceiptLongIcon /> },
      { label: 'To sort', path: '/expenses/to-sort', icon: <InboxIcon /> },
      { label: 'Categories', path: '/expenses/categories', icon: <CategoryIcon /> },
      { label: 'Shop rules', path: '/expenses/shop-rules', icon: <RuleIcon /> },
      { label: 'Import', path: '/expenses/import', icon: <UploadFileIcon /> },
      { label: 'Accounts', path: '/expenses/accounts', icon: <CreditCardIcon /> },
    ],
  },
];

/** Layout for every signed-in page: top bar, side navigation and the page content. */
export function AppShell() {
  const [isMenuOpen, setIsMenuOpen] = useState(false);
  const dueCount = useDueReminderCount();

  const navigation = (
    <>
      <Toolbar />
      {NAV_SECTIONS.map((section) => (
        <List
          key={section.title}
          dense
          subheader={<ListSubheader disableSticky>{section.title}</ListSubheader>}
        >
          {section.items.map((item) => (
            <ListItemButton
              key={item.path}
              component={NavLink}
              to={item.path}
              end
              onClick={() => {
                setIsMenuOpen(false);
              }}
              sx={{ '&.active': { bgcolor: 'action.selected' } }}
            >
              <ListItemIcon>
                <Badge color="error" badgeContent={item.path === REMINDERS_PATH ? dueCount : 0}>
                  {item.icon}
                </Badge>
              </ListItemIcon>
              <ListItemText primary={item.label} />
            </ListItemButton>
          ))}
        </List>
      ))}
    </>
  );

  return (
    <Box sx={{ display: 'flex' }}>
      <AppBar position="fixed" sx={{ zIndex: (theme) => theme.zIndex.drawer + 1 }}>
        <Toolbar>
          <IconButton
            color="inherit"
            edge="start"
            aria-label="Open navigation"
            onClick={() => {
              setIsMenuOpen(true);
            }}
            sx={{ mr: 2, display: { sm: 'none' } }}
          >
            <Badge color="error" badgeContent={dueCount}>
              <MenuIcon />
            </Badge>
          </IconButton>
          <Typography variant="h6" component="div" noWrap>
            Wealth and Wheels
          </Typography>
          <DatabaseLabel />
          <UserMenu />
        </Toolbar>
      </AppBar>

      <Box component="nav" sx={{ width: { sm: DRAWER_WIDTH }, flexShrink: { sm: 0 } }}>
        {/* Small screens: a drawer that slides in. Larger screens: always visible. */}
        <Drawer
          variant="temporary"
          open={isMenuOpen}
          onClose={() => {
            setIsMenuOpen(false);
          }}
          sx={{
            display: { xs: 'block', sm: 'none' },
            '& .MuiDrawer-paper': { width: DRAWER_WIDTH },
          }}
        >
          {navigation}
        </Drawer>
        <Drawer
          variant="permanent"
          open
          sx={{
            display: { xs: 'none', sm: 'block' },
            '& .MuiDrawer-paper': { width: DRAWER_WIDTH },
          }}
        >
          {navigation}
        </Drawer>
      </Box>

      <Box component="main" sx={{ flexGrow: 1, p: 3, minWidth: 0 }}>
        <Toolbar />
        <Outlet />
      </Box>
    </Box>
  );
}
