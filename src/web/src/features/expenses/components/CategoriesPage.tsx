import CallMergeIcon from '@mui/icons-material/CallMerge';
import DeleteIcon from '@mui/icons-material/Delete';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardActions from '@mui/material/CardActions';
import CardHeader from '@mui/material/CardHeader';
import IconButton from '@mui/material/IconButton';
import List from '@mui/material/List';
import ListItem from '@mui/material/ListItem';
import ListItemText from '@mui/material/ListItemText';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { getErrorMessage } from '../../../api/getErrorMessage';
import type { CategoryGroupResponse, CategoryResponse } from '../../../api/generated/client';
import { LoadingScreen } from '../../../components/LoadingScreen';
import { useCategories, useChangeCategories } from '../api/useCategories';
import { CategoryDialog } from './CategoryDialog';
import { CategoryGroupDialog } from './CategoryGroupDialog';
import { EditAndMoveButtons } from './EditAndMoveButtons';
import { JoinCategoryDialog } from './JoinCategoryDialog';

type OpenDialog =
  | { kind: 'group'; group?: CategoryGroupResponse }
  | { kind: 'category'; groupId: string; category?: CategoryResponse }
  | { kind: 'join'; category: CategoryResponse };

/** A copy of the list with one item in another place. */
function moveItem<T>(items: T[], index: number, toIndex: number): T[] {
  const others = items.filter((_, i) => i !== index);
  return [...others.slice(0, toIndex), ...items.slice(index, index + 1), ...others.slice(toIndex)];
}

/** What the money is for. The user's own list, in the order of the Month and Year screens. */
export function CategoriesPage() {
  const { data: groups, isPending } = useCategories();
  const change = useChangeCategories();
  const [dialog, setDialog] = useState<OpenDialog | null>(null);

  if (isPending) {
    return <LoadingScreen />;
  }

  const closeDialog = () => {
    setDialog(null);
  };
  const saveOrder = (ordered: CategoryGroupResponse[]) => {
    change.mutate({
      kind: 'saveOrder',
      groups: ordered.map(({ id, categories }) => ({
        id,
        categoryIds: categories.map((c) => c.id),
      })),
    });
  };

  return (
    <Stack spacing={3}>
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography variant="h4" component="h1">
          Categories
        </Typography>
        <Button
          variant="contained"
          onClick={() => {
            setDialog({ kind: 'group' });
          }}
        >
          Add group
        </Button>
      </Stack>

      {!groups && <Alert severity="error">The categories can’t be loaded. Please try again.</Alert>}
      {change.error && <Alert severity="error">{getErrorMessage(change.error)}</Alert>}
      {groups?.length === 0 && (
        <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
          <Typography color="text.secondary">
            Start with a list of common categories. You can change all of them later.
          </Typography>
          <Button
            variant="outlined"
            loading={change.isPending}
            onClick={() => {
              change.mutate({ kind: 'addDefaults' });
            }}
          >
            Add the default list
          </Button>
        </Stack>
      )}
      <Box
        sx={{
          display: 'grid',
          gap: 2,
          alignItems: 'start',
          gridTemplateColumns: 'repeat(auto-fill, minmax(min(100%, 340px), 1fr))',
        }}
      >
        {groups?.map((group, groupIndex) => (
          <Card key={group.id} variant="outlined">
            <CardHeader
              title={group.name}
              slotProps={{ title: { variant: 'h6', component: 'h2' } }}
              action={
                <>
                  {group.categories.length === 0 && (
                    <IconButton
                      size="small"
                      aria-label={`Delete ${group.name}`}
                      disabled={change.isPending}
                      onClick={() => {
                        change.mutate({ kind: 'deleteGroup', id: group.id });
                      }}
                    >
                      <DeleteIcon fontSize="small" />
                    </IconButton>
                  )}
                  <EditAndMoveButtons
                    name={group.name}
                    index={groupIndex}
                    count={groups.length}
                    isSaving={change.isPending}
                    onMove={(toIndex) => {
                      saveOrder(moveItem(groups, groupIndex, toIndex));
                    }}
                    onEdit={() => {
                      setDialog({ kind: 'group', group });
                    }}
                  />
                </>
              }
            />
            <List dense disablePadding>
              {group.categories.map((category, index) => (
                <ListItem key={category.id} divider>
                  <ListItemText primary={category.name} />
                  <IconButton
                    size="small"
                    aria-label={`Join ${category.name}`}
                    title="Join with another category"
                    onClick={() => {
                      setDialog({ kind: 'join', category });
                    }}
                  >
                    <CallMergeIcon fontSize="small" />
                  </IconButton>
                  <EditAndMoveButtons
                    name={category.name}
                    index={index}
                    count={group.categories.length}
                    isSaving={change.isPending}
                    onMove={(toIndex) => {
                      const categories = moveItem(group.categories, index, toIndex);
                      saveOrder(groups.map((g) => (g === group ? { ...g, categories } : g)));
                    }}
                    onEdit={() => {
                      setDialog({ kind: 'category', groupId: group.id, category });
                    }}
                  />
                </ListItem>
              ))}
            </List>
            <CardActions>
              <Button
                onClick={() => {
                  setDialog({ kind: 'category', groupId: group.id });
                }}
              >
                Add category
              </Button>
            </CardActions>
          </Card>
        ))}
      </Box>

      {dialog?.kind === 'group' && (
        <CategoryGroupDialog group={dialog.group} onClose={closeDialog} />
      )}
      {dialog?.kind === 'join' && (
        <JoinCategoryDialog
          groups={groups ?? []}
          category={dialog.category}
          onClose={closeDialog}
        />
      )}
      {dialog?.kind === 'category' && (
        <CategoryDialog
          groups={groups ?? []}
          groupId={dialog.groupId}
          category={dialog.category}
          onClose={closeDialog}
        />
      )}
    </Stack>
  );
}
