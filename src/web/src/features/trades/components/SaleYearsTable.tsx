import LockIcon from '@mui/icons-material/Lock';
import Button from '@mui/material/Button';
import Paper from '@mui/material/Paper';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tooltip from '@mui/material/Tooltip';
import type { SaleYearResponse } from '../../../api/generated/client';
import { formatMoney } from '../../../lib/format';
import type { SaleChange } from '../api/useSales';

interface SaleYearsTableProps {
  years: SaleYearResponse[];
  selectedYear?: number;
  isSaving: boolean;
  onSelect: (year?: number) => void;
  onChange: (change: SaleChange) => void;
}

/** Each year's profit, how much of it is approved, and its lock. */
export function SaleYearsTable({
  years,
  selectedYear,
  isSaving,
  onSelect,
  onChange,
}: SaleYearsTableProps) {
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table size="small">
        <TableHead>
          <TableRow>
            <TableCell>Year</TableCell>
            <TableCell align="right">Profit or loss</TableCell>
            <TableCell align="right">Approved</TableCell>
            <TableCell align="right">To review again</TableCell>
            <TableCell />
          </TableRow>
        </TableHead>
        <TableBody>
          {years.map((item) => (
            <TableRow key={item.year} selected={item.year === selectedYear}>
              <TableCell>
                <Button
                  size="small"
                  endIcon={item.isLocked ? <LockIcon titleAccess="Locked" /> : undefined}
                  onClick={() => {
                    onSelect(item.year === selectedYear ? undefined : item.year);
                  }}
                >
                  {item.year}
                </Button>
              </TableCell>
              <TableCell
                align="right"
                sx={{ color: item.profitGbp < 0 ? 'error.main' : 'success.main' }}
              >
                {formatMoney(item.profitGbp, 'GBP')}
              </TableCell>
              <TableCell align="right">
                {item.approvedCount} of {item.saleCount}
              </TableCell>
              <TableCell align="right">{item.needsReviewCount || ''}</TableCell>
              <TableCell align="right">
                {!item.isLocked && item.approvedCount < item.saleCount && (
                  <Button
                    size="small"
                    disabled={isSaving}
                    onClick={() => {
                      onChange({ kind: 'approveAll', year: item.year });
                    }}
                  >
                    Approve all
                  </Button>
                )}
                {item.isLocked ? (
                  <Button
                    size="small"
                    disabled={isSaving}
                    onClick={() => {
                      onChange({ kind: 'unlock', year: item.year });
                    }}
                  >
                    Unlock
                  </Button>
                ) : (
                  <Tooltip title={item.lockProblem ?? ''}>
                    {/* A disabled button has no hover, so the span shows the tooltip. */}
                    <span>
                      <Button
                        size="small"
                        disabled={isSaving || Boolean(item.lockProblem)}
                        onClick={() => {
                          onChange({ kind: 'lock', year: item.year });
                        }}
                      >
                        Lock
                      </Button>
                    </span>
                  </Tooltip>
                )}
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
