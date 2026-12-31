import { ReminderPlan } from '../../../api/generated/client';

export const REMINDER_PLANS: Record<ReminderPlan, string> = {
  [ReminderPlan.Sell]: 'Sell',
  [ReminderPlan.SellHalf]: 'Sell half',
  [ReminderPlan.Keep]: 'Keep',
  [ReminderPlan.Wait]: 'Wait',
  [ReminderPlan.Gamble]: 'Gamble',
  [ReminderPlan.NotDecided]: 'Not decided',
};
