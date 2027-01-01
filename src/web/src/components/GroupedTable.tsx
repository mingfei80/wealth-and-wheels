import KeyboardArrowDownIcon from '@mui/icons-material/KeyboardArrowDown';
import KeyboardArrowRightIcon from '@mui/icons-material/KeyboardArrowRight';
import Box from '@mui/material/Box';
import IconButton from '@mui/material/IconButton';
import Paper from '@mui/material/Paper';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableFooter from '@mui/material/TableFooter';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';
import { useState, type ReactNode } from 'react';

export interface TableColumn<T> {
  label: string;
  /** Shown instead of the label. */
  header?: ReactNode;
  isNumber?: boolean;
  /** Grey, for figures that are only there for information. */
  isQuiet?: boolean;
  render: (row: T) => ReactNode;
}

export type GroupedRow<T> = T & {
  key: string;
  name: string;
  /** Small text after the name. */
  info?: ReactNode;
  /** The lines below this one. Only called when the user opens it. */
  getRows?: () => GroupedRow<T>[];
  isOpenAtFirst?: boolean;
};

interface GroupedTableProps<T> {
  /** The header above the names. */
  nameLabel: string;
  columns: TableColumn<T>[];
  rows: GroupedRow<T>[];
  total: GroupedRow<T>;
  emptyText: string;
}

/** Lines that open to show the lines they are made of. Every level has the same columns, so it adds up to the line above. */
export function GroupedTable<T>({
  nameLabel,
  columns,
  rows,
  total,
  emptyText,
}: GroupedTableProps<T>) {
  return (
    <TableContainer component={Paper} variant="outlined">
      {/* Headers may wrap, figures never do. */}
      <Table
        size="small"
        sx={{ '& th, & td + td': { px: 1 }, '& td + td': { whiteSpace: 'nowrap' } }}
      >
        <TableHead>
          <TableRow>
            <TableCell>{nameLabel}</TableCell>
            {columns.map((column) => (
              <TableCell key={column.label} {...getCellProps(column)}>
                {column.header ?? column.label}
              </TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map((row) => (
            <Line key={row.key} row={row} columns={columns} level={0} />
          ))}
          {rows.length === 0 && (
            <TableRow>
              <TableCell colSpan={columns.length + 1} align="center">
                {emptyText}
              </TableCell>
            </TableRow>
          )}
        </TableBody>
        {rows.length > 0 && (
          <TableFooter>
            <TableRow sx={{ '& td': { fontWeight: 'bold', fontSize: 'body2.fontSize' } }}>
              <TableCell sx={{ px: 1 }}>{total.name}</TableCell>
              <Cells row={total} columns={columns} />
            </TableRow>
          </TableFooter>
        )}
      </Table>
    </TableContainer>
  );
}

interface LineProps<T> {
  row: GroupedRow<T>;
  columns: TableColumn<T>[];
  /** How deep the line is: 0 for the first level. */
  level: number;
}

function Line<T>({ row, columns, level }: LineProps<T>) {
  const [isOpen, setIsOpen] = useState(row.isOpenAtFirst ?? false);
  const { name, info, getRows } = row;

  return (
    <>
      <TableRow hover sx={{ bgcolor: level > 0 ? 'action.hover' : undefined }}>
        <TableCell sx={{ minWidth: 230, pl: 1 + level * 3, pr: 1 }}>
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
            {getRows ? (
              <IconButton
                size="small"
                aria-label={`Details of ${name}`}
                aria-expanded={isOpen}
                onClick={() => {
                  setIsOpen(!isOpen);
                }}
              >
                {isOpen ? <KeyboardArrowDownIcon /> : <KeyboardArrowRightIcon />}
              </IconButton>
            ) : (
              // On the first level, either every line opens or none does.
              level > 0 && <Box sx={{ width: 34, flexShrink: 0 }} />
            )}
            <span>
              {name}{' '}
              <Typography component="span" variant="caption" color="textSecondary">
                {info}
              </Typography>
            </span>
          </Box>
        </TableCell>
        <Cells row={row} columns={columns} />
      </TableRow>
      {isOpen &&
        getRows?.().map((child) => (
          <Line key={child.key} row={child} columns={columns} level={level + 1} />
        ))}
    </>
  );
}

function Cells<T>({ row, columns }: { row: T; columns: TableColumn<T>[] }) {
  return columns.map((column) => (
    <TableCell key={column.label} {...getCellProps(column)}>
      {column.render(row)}
    </TableCell>
  ));
}

function getCellProps<T>({ isNumber, isQuiet }: TableColumn<T>) {
  return {
    align: isNumber ? 'right' : 'left',
    sx: { color: isQuiet ? 'text.secondary' : undefined },
  } as const;
}
